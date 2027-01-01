"""
Checks the student model's approach on real students' answers, and the simulator against them.

Everything else in this folder is measured on simulated learners. This script takes a public log of real students
practising math (the ASSISTments 2009-2010 skill builder data, corrected version, https://sites.google.com/site/
assistmentsdata/home/2009-2010-assistment-data/skill-builder-data-2009-2010) and:

  1. trains the app's kind of model (a GRU with per-skill right / wrong counts, question difficulty, a multiple-choice
     term and the DKT+ regularisers) and the usual baselines on the same students, and compares them on students left
     out of training (5 folds);
  2. fits Bayesian knowledge tracing (guess, slip, learning rate per skill) to the real answers and to the simulator's
     answers the same way, and compares the two, with the learning curves and how much one answer says about the next.

The data's terms of use do not allow passing it on, so it is not in the repository: download it yourself and give its
path. Only totals are written (report-real.md).

  python3 real_data.py --csv ~/skill_builder_data_corrected.csv            # about 25 minutes on 4 cores
  python3 real_data.py --csv ... --folds 1 --epochs 4                      # a quick run
"""

from __future__ import annotations

import argparse
import json
import math
import os
import time

import jax
import jax.numpy as jnp
import numpy as np
import optax
import pandas as pd
import scipy.sparse as sp
from sklearn.linear_model import LogisticRegression
from sklearn.metrics import roc_auc_score

HERE = os.path.dirname(os.path.abspath(__file__))
REPORT_OUT = os.path.join(HERE, "report-real.md")


# ---------------------------------------------------------------------------------------------- data


def load_real(path: str) -> list[dict]:
    d = pd.read_csv(path, low_memory=False, encoding="latin1",
                    usecols=["order_id", "user_id", "problem_id", "skill_id", "correct", "answer_type", "original"])
    d = d[d.skill_id.notna()].drop_duplicates("order_id").sort_values(["user_id", "order_id"])
    d = d[d.correct.isin([0, 1])]
    d["skill"] = d.skill_id.astype(str).astype("category").cat.codes.astype(np.int32)
    d["question"] = d.problem_id.astype("category").cat.codes.astype(np.int32) + 1   # 0 is "a rare question"
    d["choice"] = d.answer_type.isin(["choose_1", "choose_n"]).astype(np.float32)
    seqs = []
    for _, g in d.groupby("user_id", sort=False):
        if len(g) < 2:
            continue
        seqs.append({"skill": g.skill.to_numpy(), "question": g.question.to_numpy(), "correct": g.correct.to_numpy().astype(np.int32),
                     "choice": g.choice.to_numpy(), "original": g.original.to_numpy()})
    return seqs


def load_sim(path: str, n: int, practice_only: bool = False) -> list[dict]:
    """The simulator's Calculus 1 learners (simulate.py's data/sim.npz), in the same form."""
    import simulate as sim
    course = sim.load_course()
    z = np.load(path)
    lengths = z["lengths"][:n]
    starts = np.concatenate([[0], np.cumsum(lengths)[:-1]])
    keys = {k: z[k][: int(lengths.sum())] for k in ["skill", "question", "correct", "kind"]}
    out = []
    for s, m in zip(starts, lengths):
        sl = slice(s, s + m)
        q = keys["question"][sl]
        e = {"skill": keys["skill"][sl].astype(np.int32), "question": q.astype(np.int32) + 1,
             "correct": keys["correct"][sl].astype(np.int32), "choice": (course.q_choices[q] > 0).astype(np.float32),
             "kind": keys["kind"][sl]}
        if practice_only:
            keep = e["kind"] == sim.KIND_PRACTICE
            e = {k: v[keep] for k, v in e.items()}
        out.append(e)
    return out


def rare_questions(train: list[dict], Q: int, min_n: int = 3) -> np.ndarray:
    """Questions seen fewer than min_n times in training share one difficulty (index 0), as unseen ones must."""
    n = np.zeros(Q, np.int64)
    for s in train:
        np.add.at(n, s["question"], 1)
    remap = np.arange(Q)
    remap[n < min_n] = 0
    return remap


# ---------------------------------------------------------------------------------------------- neural models


def batchify(seqs, S, remap, B, T_cap):
    T = min(T_cap, -(-max(len(s["skill"]) for s in seqs) // 64) * 64)
    z = lambda dt=np.float32: np.zeros((B, T), dt)
    b = {"inp_idx": z(np.int32), "inp_choice": z(), "tgt_skill": z(np.int32), "tgt_q": z(np.int32), "tgt_choice": z(),
         "tgt_y": z(), "mask": z()}
    for i, s in enumerate(seqs):
        n = min(T, len(s["skill"]))
        sk, y = s["skill"][:n], s["correct"][:n]
        b["inp_idx"][i, :n] = 2 * sk + y
        b["inp_choice"][i, :n] = s["choice"][:n]
        b["tgt_skill"][i, :n], b["tgt_y"][i, :n] = sk, y
        b["tgt_q"][i, :n] = remap[s["question"][:n]]
        b["tgt_choice"][i, :n] = s["choice"][:n]
        b["mask"][i, :n] = 1
    return b


def init_params(key, S, Q, H):
    k1, k2, k3 = jax.random.split(key, 3)
    return {"Wx": jax.random.normal(k1, (2 * S + 1, 3 * H)) * 0.5, "Wh": jax.random.normal(k2, (H, 3 * H)) / math.sqrt(H),
            "bx": jnp.zeros(3 * H), "bh": jnp.zeros(3 * H), "Wo": jax.random.normal(k3, (H, S)) / math.sqrt(H),
            "bo": jnp.zeros(S), "bq": jnp.zeros(Q), "c_choice": jnp.zeros(1), "wr": jnp.full(S, 0.3), "ww": jnp.full(S, -0.3)}


def forward(p, b, S, full: bool):
    """full: the app's model (counts, question difficulty, choice term). Otherwise plain DKT."""
    H = p["Wh"].shape[0]
    Wx = p["Wx"]
    gx = Wx[b["inp_idx"]] + p["bx"] + (b["inp_choice"][..., None] * Wx[2 * S] if full else 0.0)
    B = gx.shape[0]

    def cell(h, gxt):
        gh = h @ p["Wh"] + p["bh"]
        r = jax.nn.sigmoid(gxt[:, :H] + gh[:, :H])
        zz = jax.nn.sigmoid(gxt[:, H:2 * H] + gh[:, H:2 * H])
        n = jnp.tanh(gxt[:, 2 * H:] + r * gh[:, 2 * H:])
        h2 = (1 - zz) * n + zz * h
        return h2, h2

    h0 = jnp.zeros((B, H))
    _, hs = jax.lax.scan(cell, h0, jnp.swapaxes(gx, 0, 1))
    hs = jnp.swapaxes(hs, 0, 1)
    prev = jnp.concatenate([h0[:, None, :], hs[:, :-1, :]], axis=1)
    pre, post = prev @ p["Wo"] + p["bo"], hs @ p["Wo"] + p["bo"]
    if full:
        oh = jax.nn.one_hot(b["tgt_skill"], S) * b["mask"][..., None]
        y = b["tgt_y"][..., None]
        r_post, w_post = jnp.cumsum(oh * y, axis=1), jnp.cumsum(oh * (1 - y), axis=1)
        r_pre, w_pre = r_post - oh * y, w_post - oh * (1 - y)
        pre = pre + p["wr"] * jnp.log1p(r_pre) + p["ww"] * jnp.log1p(w_pre)
        post = post + p["wr"] * jnp.log1p(r_post) + p["ww"] * jnp.log1p(w_post)
    pick = lambda L: jnp.take_along_axis(L, b["tgt_skill"][..., None], axis=-1)[..., 0]
    z, z_rec = pick(pre), pick(post)
    if full:
        extra = p["bq"][b["tgt_q"]] + p["c_choice"][0] * b["tgt_choice"]
        z, z_rec = z + extra, z_rec + extra
    return z, z_rec, post


def make_loss(S, full, lam_r=0.1, lam_w1=0.003, lam_w2=0.3, l2_q=0.02):
    def loss_fn(p, b):
        z, z_rec, post = forward(p, b, S, full)
        y, m = b["tgt_y"], b["mask"]
        n = m.sum()
        loss = (optax.sigmoid_binary_cross_entropy(z, y) * m).sum() / n
        if full:   # DKT+ and a prior on question difficulty, as the app's model is trained
            loss = loss + lam_r * (optax.sigmoid_binary_cross_entropy(z_rec, y) * m).sum() / n
            pr = jax.nn.sigmoid(post)
            dm = (m[:, 1:] * m[:, :-1])[..., None]
            diff = (pr[:, 1:] - pr[:, :-1]) * dm
            loss = loss + lam_w1 * jnp.abs(diff).sum() / (dm.sum() * S + 1e-9) + lam_w2 * (diff ** 2).sum() / (dm.sum() * S + 1e-9)
            loss = loss + l2_q * jnp.mean(p["bq"] ** 2)
        return loss
    return loss_fn


def train_neural(train, val, test, S, Q, remap, full, a, seed):
    loss_fn = make_loss(S, full)
    order = lambda data: sorted(range(len(data)), key=lambda i: len(data[i]["skill"]))
    rng = np.random.default_rng(seed)

    def batches(data, shuffle):
        o = order(data)
        chunks = [o[i:i + a.batch] for i in range(0, len(o), a.batch)]
        if shuffle:
            rng.shuffle(chunks)
        for c in chunks:
            yield batchify([data[i] for i in c], S, remap, a.batch, a.max_len)

    p = init_params(jax.random.PRNGKey(seed), S, Q, a.hidden)
    steps = math.ceil(len(train) / a.batch) * a.epochs
    opt = optax.chain(optax.clip_by_global_norm(1.0), optax.adamw(optax.cosine_decay_schedule(a.lr, steps, 0.05), weight_decay=1e-4))
    st = opt.init(p)

    @jax.jit
    def step(p, st, b):
        l, g = jax.value_and_grad(loss_fn)(p, b)
        u, st = opt.update(g, st, p)
        return optax.apply_updates(p, u), st, l

    @jax.jit
    def pred(p, b):
        return jax.nn.sigmoid(forward(p, b, S, full)[0])

    def evaluate(p, data):
        ps, ys = [], []
        for b in batches(data, False):
            m = b["mask"] > 0
            ps.append(np.asarray(pred(p, b))[m]); ys.append(b["tgt_y"][m])
        return np.concatenate(ps), np.concatenate(ys)

    best, best_p = -1.0, p
    for ep in range(a.epochs):
        for b in batches(train, True):
            p, st, _ = step(p, st, b)
        ps, ys = evaluate(p, val)
        auc = roc_auc_score(ys, ps)
        if auc > best:
            best, best_p = auc, jax.tree_util.tree_map(np.asarray, p)
    # evaluate() returns answers in length order; the caller only needs the pooled answers, so that is fine.
    return evaluate(best_p, test), best_p


# ---------------------------------------------------------------------------------------------- baselines


def pfa_design(seqs, S, Q, remap, with_q):
    """Performance factors analysis: skill, and per-skill log counts of earlier right and wrong answers;
    optionally question difficulty and a multiple-choice term (as the app's model has)."""
    rows, cols, vals, ys = [], [], [], []
    r = 0
    for s in seqs:
        right = np.zeros(S); wrong = np.zeros(S)
        for sk, q, y, ch in zip(s["skill"], s["question"], s["correct"], s["choice"]):
            c = [sk, S + sk, 2 * S + sk]; v = [1.0, math.log1p(right[sk]), math.log1p(wrong[sk])]
            if with_q:
                c += [3 * S + remap[q], 3 * S + Q]; v += [1.0, float(ch)]
            rows += [r] * len(c); cols += c; vals += v; ys.append(y)
            r += 1
            if y: right[sk] += 1
            else: wrong[sk] += 1
    X = sp.csr_matrix((vals, (rows, cols)), shape=(r, 3 * S + Q + 1))
    return X, np.array(ys)


def bkt_fit(seqs, S, iters=300, forget=False):
    """Bayesian knowledge tracing per skill, fitted by gradient descent on the likelihood of every answer. Returns
    (prior, learn, guess, slip, forget) per skill, each in (0, 1); guess and slip are capped at 0.5 so that
    'knowing' means more likely right."""
    subs = [[] for _ in range(S)]
    for s in seqs:
        for k in np.unique(s["skill"]):
            subs[k].append(s["correct"][s["skill"] == k])
    # One padded matrix per skill would waste memory on long tails; cap each sub-sequence at 200 answers for fitting.
    T = 200
    N = sum(len(x) for x in subs)
    Y = np.zeros((N, T), np.float32); M = np.zeros((N, T), np.float32); K = np.zeros(N, np.int32)
    i = 0
    for k, lst in enumerate(subs):
        for y in lst:
            n = min(T, len(y)); Y[i, :n] = y[:n]; M[i, :n] = 1; K[i] = k; i += 1
    Y, M, K = jnp.asarray(Y), jnp.asarray(M), jnp.asarray(K)

    def unpack(th):
        s = jax.nn.sigmoid(th)
        return s[:, 0], s[:, 1], 0.5 * s[:, 2], 0.5 * s[:, 3], (s[:, 4] if forget else jnp.zeros(S))

    def nll(th):
        p0, lr, g, sl, f = unpack(th)
        p0, lr, g, sl, f = p0[K], lr[K], g[K], sl[K], f[K]

        def stepf(pk, t):
            y, m = t
            pc = jnp.clip(pk * (1 - sl) + (1 - pk) * g, 1e-4, 1 - 1e-4)
            ll = (y * jnp.log(pc) + (1 - y) * jnp.log(1 - pc)) * m
            post = jnp.clip(y * pk * (1 - sl) / pc + (1 - y) * pk * sl / (1 - pc), 0.0, 1.0)
            nxt = post * (1 - f) + (1 - post) * lr
            return jnp.where(m > 0, nxt, pk), ll

        _, lls = jax.lax.scan(stepf, p0, (Y.T, M.T))
        return -lls.sum() / M.sum()

    th = jnp.tile(jnp.array([0.0, -1.5, -1.0, -1.5, -3.0]), (S, 1))
    opt = optax.adam(0.05)
    st = opt.init(th)
    vg = jax.jit(jax.value_and_grad(nll))
    for _ in range(iters):
        l, g = vg(th)
        u, st = opt.update(jnp.nan_to_num(g), st)
        th = jnp.clip(optax.apply_updates(th, u), -8.0, 8.0)   # away from where sigmoid rounds to 0 or 1
    out = [np.asarray(x).copy() for x in unpack(th)]
    # A skill whose fit failed (too few answers) takes the median of the others.
    bad = np.zeros(S, bool)
    for x in out:
        bad |= ~np.isfinite(x)
    for x, default in zip(out, [0.5, 0.2, 0.2, 0.1, 0.0]):
        x[bad] = np.median(x[~bad]) if (~bad).any() else default
    return out, subs


def bkt_predict(seqs, params, S):
    p0, lr, g, sl, f = params
    ps, ys = [], []
    for s in seqs:
        pk = p0.copy()
        for k, y in zip(s["skill"], s["correct"]):
            pc = min(max(pk[k] * (1 - sl[k]) + (1 - pk[k]) * g[k], 1e-4), 1 - 1e-4)
            ps.append(pc); ys.append(y)
            post = min(1.0, pk[k] * (1 - sl[k]) / pc if y else pk[k] * sl[k] / (1 - pc))
            pk[k] = post * (1 - f[k]) + (1 - post) * lr[k]
    return np.array(ps), np.array(ys)


# ---------------------------------------------------------------------------------------------- what the data look like


def describe(seqs, n_subs_by_skill=None):
    """Numbers a simulator should reproduce: how often answers are right, how that changes with practice on a skill,
    and how much one answer on a skill says about the next answer on it."""
    curve_r = np.zeros(10); curve_n = np.zeros(10)
    after = np.zeros((2, 2))   # [previous wrong / right][next right count, total]
    total = right = 0
    for s in seqs:
        seen = {}
        last = {}
        for k, y in zip(s["skill"], s["correct"]):
            n = seen.get(k, 0)
            if n < 10:
                curve_r[n] += y; curve_n[n] += 1
            if k in last:
                after[last[k], 0] += y; after[last[k], 1] += 1
            seen[k] = n + 1; last[k] = int(y)
            total += 1; right += y
    return {"right": right / total, "curve": curve_r / np.maximum(curve_n, 1), "curve_n": curve_n,
            "after_wrong": after[0, 0] / after[0, 1], "after_right": after[1, 0] / after[1, 1],
            "per_learner": total / len(seqs)}


# ---------------------------------------------------------------------------------------------- main


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--csv", required=True, help="the ASSISTments 2009-2010 skill builder CSV (corrected version)")
    ap.add_argument("--sim", default=os.path.join(HERE, "data", "sim.npz"), help="simulate.py's output, to compare with")
    ap.add_argument("--sim-learners", type=int, default=2000)
    ap.add_argument("--folds", type=int, default=5)
    ap.add_argument("--epochs", type=int, default=12)
    ap.add_argument("--hidden", type=int, default=64)
    ap.add_argument("--batch", type=int, default=64)
    ap.add_argument("--lr", type=float, default=4e-3)
    ap.add_argument("--max-len", type=int, default=1024, help="answers per student used by the neural models")
    ap.add_argument("--report", default=REPORT_OUT)
    ap.add_argument("--sim-before", default=os.path.join(HERE, "data", "old", "sim.npz"),
                    help="the simulator's output before its rates were set against this data, if kept (a column of its own)")
    ap.add_argument("--skip-models", action="store_true",
                    help="only compare the simulator with the real data; the models' results come from the last run (report-real.json)")
    a = ap.parse_args()

    t0 = time.time()
    seqs = load_real(a.csv)
    for s in seqs:   # every model sees the same answers
        for k in s:
            s[k] = s[k][:a.max_len]
    S = int(max(s["skill"].max() for s in seqs)) + 1
    Q = int(max(s["question"].max() for s in seqs)) + 1
    n_ans = sum(len(s["skill"]) for s in seqs)
    print(f"real data: {len(seqs)} students, {n_ans} answers, {S} skills, {Q - 1} questions ({time.time() - t0:.0f}s)")

    names = ["Each skill's rate of right answers", "Bayesian knowledge tracing (per skill)", "Performance factors analysis",
             "PFA with question difficulty and a multiple-choice term", "Plain DKT (GRU, 64 units)",
             "The app's model (DKT+ with counts, question difficulty, choice term)"]
    res = {n: [] for n in names}
    cache = os.path.splitext(a.report)[0] + ".json"
    if a.skip_models and os.path.exists(cache):
        with open(cache) as f:
            res = json.load(f)
    if not a.skip_models:
        rng = np.random.default_rng(0)
        order = rng.permutation(len(seqs))
        folds = np.array_split(order, 5)
        for f in range(a.folds):
            test = [seqs[i] for i in folds[f]]
            rest = [seqs[i] for i in np.concatenate([folds[j] for j in range(5) if j != f])]
            n_val = len(rest) // 10
            val, train = rest[:n_val], rest[n_val:]
            remap = rare_questions(train, Q)

            def score(name, ps, ys):
                auc = roc_auc_score(ys, ps)
                ll = float(-np.mean(ys * np.log(ps + 1e-9) + (1 - ys) * np.log(1 - ps + 1e-9)))
                rmse = float(np.sqrt(np.mean((ps - ys) ** 2)))
                res[name].append((auc, ll, rmse))
                print(f"  fold {f + 1}  {name}: AUC {auc:.4f}  log-loss {ll:.4f}  RMSE {rmse:.4f}  ({time.time() - t0:.0f}s)")

            r_k = np.ones(S); n_k = np.full(S, 2.0)
            for s in train:
                np.add.at(r_k, s["skill"], s["correct"]); np.add.at(n_k, s["skill"], 1)
            ys = np.concatenate([s["correct"] for s in test])
            score(names[0], np.concatenate([(r_k / n_k)[s["skill"]] for s in test]), ys)
            bp, _ = bkt_fit(train, S)
            score(names[1], *bkt_predict(test, bp, S))
            for name, wq in [(names[2], False), (names[3], True)]:
                Xtr, ytr = pfa_design(train, S, Q, remap, wq)
                Xte, yte = pfa_design(test, S, Q, remap, wq)
                m = LogisticRegression(max_iter=1000, C=1.0).fit(Xtr, ytr)
                score(name, m.predict_proba(Xte)[:, 1], yte)
            for name, full in [(names[4], False), (names[5], True)]:
                (ps, ys2), _ = train_neural(train, val, test, S, Q, remap, full, a, seed=f)
                score(name, ps, ys2)
        with open(cache, "w") as f:
            json.dump(res, f, indent=1)

    # ------------------------------------------------------------------ the simulator against the real data
    typed = lambda xs: [{k: v[x["choice"] == 0] for k, v in x.items()} for x in xs]
    cols = {"Real students": (seqs, S)}
    for label, path in [("Simulator, first rates", a.sim_before), ("Simulator, rates set here", a.sim)]:
        if os.path.exists(path):
            xs = load_sim(path, a.sim_learners)
            cols[label] = (xs, int(max(x["skill"].max() for x in xs)) + 1)
    stats = {}
    for label, (xs, n_sk) in cols.items():
        stats[label] = {"all": describe(xs), "typed": describe(typed(xs)), "bkt": bkt_fit(typed(xs), n_sk)[0]}
        print(f"{label}: described ({time.time() - t0:.0f}s)")
    print(f"done in {time.time() - t0:.0f}s")
    write_report(a, len(seqs), n_ans, S, Q - 1, names, res, stats)


def write_report(a, n_students, n_ans, S, Q, names, res, stats):
    def q(x):
        x = np.asarray(x)
        return f"{np.median(x):.2f} ({np.percentile(x, 25):.2f}-{np.percentile(x, 75):.2f})"

    L = ["# The student model on real students' answers", "",
         "Generated by `real_data.py`. Data: the ASSISTments 2009-2010 skill builder data (corrected version) from the",
         "ASSISTments TestBed, [data page](https://sites.google.com/site/assistmentsdata/home/2009-2010-assistment-data/skill-builder-data-2009-2010),",
         "Feng, Heffernan and Koedinger (2009). The data itself is not in this repository: its terms do not allow passing it on.",
         "",
         f"{n_students} middle-school students, {n_ans} first answers (at most {a.max_len} per student), {S} skills, {Q} questions.", ""]
    if res.get(names[0]):
        L += [f"## Predicting the next answer ({len(res[names[0]])}-fold, students held out)", "",
              "| Model | AUC | Log-loss | RMSE |", "|---|---|---|---|"]
        for n in names:
            r = np.array(res[n])
            sd_ = lambda j: f" ± {r[:, j].std():.4f}" if len(r) > 1 else ""
            L.append(f"| {n} | {r[:, 0].mean():.4f}{sd_(0)} | {r[:, 1].mean():.4f}{sd_(1)} | {r[:, 2].mean():.4f}{sd_(2)} |")
        L.append("")
    labels = list(stats)
    head = "| | " + " | ".join(labels) + " |"
    rule = "|---" * (len(labels) + 1) + "|"
    L += ["## The simulator against the real data", "",
          "The simulator's columns are its Calculus 1 learners (all kinds of answer, the first "
          f"{a.sim_learners} learners of simulate.py's data). The populations differ (middle-school skill builders against",
          "a calculus course, where a lesson comes before the questions), so the check is for rates of the wrong size, not for",
          "matching numbers. Typed answers only (no multiple choice), which the real data has far more of:", "",
          head, rule]
    row = lambda name, f: L.append(f"| {name} | " + " | ".join(f(stats[c]) for c in labels) + " |")
    row("Answers right", lambda x: f"{x['typed']['right']:.2f}")
    row("First answer on a skill right", lambda x: f"{x['typed']['curve'][0]:.2f}")
    row("Right after a wrong answer on the skill", lambda x: f"{x['typed']['after_wrong']:.2f}")
    row("Right after a right answer on the skill", lambda x: f"{x['typed']['after_right']:.2f}")
    row("Difference (how much one answer says about the next)", lambda x: f"{x['typed']['after_right'] - x['typed']['after_wrong']:.2f}")
    L += ["", "Bayesian knowledge tracing fitted the same way to each (typed answers); median over skills, the middle half in brackets:", "", head, rule]
    for i, n in enumerate(["Known at the start", "Learn (per answer)", "Guess", "Slip"]):
        row(n, lambda x, i=i: q(x["bkt"][i]))
    L += ["", "All answers, multiple choice included:", "", head, rule]
    row("Answers right", lambda x: f"{x['all']['right']:.2f}")
    row("Right after a wrong answer on the skill", lambda x: f"{x['all']['after_wrong']:.2f}")
    row("Right after a right answer on the skill", lambda x: f"{x['all']['after_right']:.2f}")
    row("Answers per learner", lambda x: f"{x['all']['per_learner']:.0f}")
    L += ["", "Rate of right answers (typed) by how many answers the learner has already given on that skill:", "",
          "| Earlier answers on the skill | " + " | ".join(str(i) for i in range(8)) + " |", "|---" * 9 + "|"]
    for c in labels:
        L.append(f"| {c} | " + " | ".join(f"{x:.2f}" for x in stats[c]["typed"]["curve"][:8]) + " |")
    L.append("")
    with open(a.report, "w") as f:
        f.write("\n".join(L))
    print("\n".join(L))


if __name__ == "__main__":
    main()
