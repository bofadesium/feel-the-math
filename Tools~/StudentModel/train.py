"""
Trains the student model on the simulated learners and exports it for the app.

  python3 train.py                       # the shipped settings: trains, evaluates, writes the model and a report
  python3 train.py --epochs 2 --quick    # a fast smoke run

Outputs:
  Assets/FeelTheMath/Resources/StudentModel/calc1-student-model.json   weights the app loads (plus golden test values)
  Tools~/StudentModel/report.md                                        accuracy against baselines and hidden truth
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
from sklearn.linear_model import LogisticRegression
from sklearn.metrics import roc_auc_score

import simulate as sim
from model import NumpyModel

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
MODEL_OUT = os.path.join(REPO, "Assets", "FeelTheMath", "Resources", "StudentModel", "calc1-student-model.json")
REPORT_OUT = os.path.join(HERE, "report.md")

MAX_LEN = 512


# ---------------------------------------------------------------------------------------------- data


def split_sequences(d: dict, prefix: str = "") -> list[dict]:
    lengths = d[prefix + "lengths"]
    starts = np.concatenate([[0], np.cumsum(lengths)[:-1]])
    keys = ["skill", "question", "correct", "kind", "gap", "p_true"] + (["truth"] if (prefix + "truth") in d else [])
    arrays = {k: np.asarray(d[prefix + k]) for k in keys}   # read each array from the .npz once
    return [{k: arrays[k][s:s + n] for k in keys} for s, n in zip(starts, lengths)]


def batchify(seqs: list[dict], q_choices: np.ndarray, S: int, B: int | None = None):
    """Pads to the longest sequence (capped, rounded up to 64 so few shapes compile) and to B rows. The state
    before answer t predicts answer t; the first answer is predicted from the empty start state."""
    T = min(MAX_LEN, -(-max(len(s["skill"]) for s in seqs) // 64) * 64)
    B = B or len(seqs)
    inp_idx = np.zeros((B, T), np.int32)       # 2*skill + correct of answer t (input)
    inp_choice = np.zeros((B, T), np.float32)
    inp_gap = np.zeros((B, T), np.float32)
    inp_kind = np.zeros((B, T), np.int32)      # practice, quiz, unit test, exam, smart practice (simulate.KIND_*)
    tgt_skill = np.zeros((B, T), np.int32)     # answer t (target), predicted from the state after answers < t
    tgt_q = np.zeros((B, T), np.int32)
    tgt_choice = np.zeros((B, T), np.float32)
    tgt_gap = np.zeros((B, T), np.float32)
    tgt_y = np.zeros((B, T), np.float32)
    tgt_p = np.zeros((B, T), np.float32)       # the simulator's true chance of that answer being right
    mask = np.zeros((B, T), np.float32)
    has_truth = all("truth" in s for s in seqs)
    S_all = seqs[0]["truth"].shape[1] if has_truth else 0
    tgt_truth = np.zeros((B, T, S_all), np.float32)   # hidden knowledge just before answer t (simulation only)
    for b, s in enumerate(seqs):
        n = min(T, len(s["skill"]))
        sk, q, y, g = s["skill"][:n], s["question"][:n], s["correct"][:n], s["gap"][:n]
        ch = (q_choices[q] > 0).astype(np.float32)
        lg = np.log1p(g)
        inp_idx[b, :n] = 2 * sk + y
        inp_choice[b, :n] = ch
        inp_gap[b, :n] = lg
        inp_kind[b, :n] = s["kind"][:n]
        tgt_skill[b, :n], tgt_q[b, :n], tgt_choice[b, :n], tgt_gap[b, :n], tgt_y[b, :n] = sk, q, ch, lg, y
        tgt_p[b, :n] = s["p_true"][:n]
        if has_truth:
            tgt_truth[b, :n] = s["truth"][:n]
        mask[b, :n] = 1
    return dict(inp_idx=inp_idx, inp_choice=inp_choice, inp_gap=inp_gap, inp_kind=inp_kind, tgt_skill=tgt_skill, tgt_q=tgt_q,
                tgt_choice=tgt_choice, tgt_gap=tgt_gap, tgt_y=tgt_y, tgt_p=tgt_p, mask=mask,
                **({"tgt_truth": tgt_truth} if has_truth else {}))


# ---------------------------------------------------------------------------------------------- model


def init_params(key, S: int, Q: int, H: int, kinds: int = 0):
    I = 2 * S + 2 + kinds
    k1, k2, k3 = jax.random.split(key, 3)
    return {
        "Wx": jax.random.normal(k1, (I, 3 * H)) * (1.0 / math.sqrt(4)),
        "Wh": jax.random.normal(k2, (H, 3 * H)) * (1.0 / math.sqrt(H)),
        "bx": jnp.zeros(3 * H), "bh": jnp.zeros(3 * H),
        "Wo": jax.random.normal(k3, (H, S)) * (1.0 / math.sqrt(H)),
        "bo": jnp.zeros(S), "bq": jnp.zeros(Q), "g": jnp.zeros(S), "c_choice": jnp.zeros(1),
        "wr": jnp.full(S, 0.3), "ww": jnp.full(S, -0.3),
    }


def gru_inputs(p, batch, S):
    """Wx @ x for every step, using that x is one-hot plus two numbers (no dense one-hot matrix needed)."""
    Wx = p["Wx"]
    g = Wx[batch["inp_idx"]] + batch["inp_choice"][..., None] * Wx[2 * S] + batch["inp_gap"][..., None] * Wx[2 * S + 1] + p["bx"]
    if Wx.shape[0] > 2 * S + 2:   # optional one-hot of the kind of question (practice, quiz, unit test, exam, smart practice)
        g = g + Wx[2 * S + 2 + batch["inp_kind"]]
    return g


def forward(p, batch, S):
    H = p["Wh"].shape[0]
    gx = gru_inputs(p, batch, S)                  # (B, T, 3H)
    B = gx.shape[0]

    def cell(h, gxt):
        gh = h @ p["Wh"] + p["bh"]
        r = jax.nn.sigmoid(gxt[:, :H] + gh[:, :H])
        z = jax.nn.sigmoid(gxt[:, H:2 * H] + gh[:, H:2 * H])
        n = jnp.tanh(gxt[:, 2 * H:] + r * gh[:, 2 * H:])
        h2 = (1 - z) * n + z * h
        return h2, h2

    h0 = jnp.zeros((B, H))
    _, hs = jax.lax.scan(cell, h0, jnp.swapaxes(gx, 0, 1))
    hs = jnp.swapaxes(hs, 0, 1)                   # state after answer t
    prev = jnp.concatenate([h0[:, None, :], hs[:, :-1, :]], axis=1)   # state before answer t
    # Plain counts of right and wrong answers per skill (as in performance factors analysis), so one weak section
    # stands out even when the rest of the learner's record is strong.
    oh = jax.nn.one_hot(batch["tgt_skill"], S) * batch["mask"][..., None]
    y = batch["tgt_y"][..., None]
    r_post, w_post = jnp.cumsum(oh * y, axis=1), jnp.cumsum(oh * (1 - y), axis=1)
    r_pre, w_pre = r_post - oh * y, w_post - oh * (1 - y)
    skill_logits = prev @ p["Wo"] + p["bo"] + p["wr"] * jnp.log1p(r_pre) + p["ww"] * jnp.log1p(w_pre)   # (B, T, S)
    z = jnp.take_along_axis(skill_logits, batch["tgt_skill"][..., None], axis=-1)[..., 0]
    z = z + p["bq"][batch["tgt_q"]] + p["c_choice"][0] * batch["tgt_choice"] + p["g"][batch["tgt_skill"]] * batch["tgt_gap"]
    # DKT+ (Yeung and Yeung, 2018): the state *after* an answer should also agree with that answer (reconstruction),
    # which stops plain DKT's habit of raising a skill's estimate after a wrong answer.
    post_logits = hs @ p["Wo"] + p["bo"] + p["wr"] * jnp.log1p(r_post) + p["ww"] * jnp.log1p(w_post)
    z_rec = jnp.take_along_axis(post_logits, batch["tgt_skill"][..., None], axis=-1)[..., 0]
    z_rec = z_rec + p["bq"][batch["tgt_q"]] + p["c_choice"][0] * batch["tgt_choice"]
    return z, skill_logits, z_rec, post_logits


def make_fns(S, l2_q, lam_r=0.1, lam_w1=0.003, lam_w2=3.0, soft=False, truth_weight=0.0):
    def loss_fn(p, batch):
        z, skill_logits, z_rec, post = forward(p, batch, S)
        # Soft targets: the simulator knows the true chance of each answer being right. Cross-entropy against that
        # chance has the same expected gradient as against the 0/1 outcome, with far less noise.
        y, m = (batch["tgt_p"] if soft else batch["tgt_y"]), batch["mask"]
        n = m.sum()
        bce = (optax.sigmoid_binary_cross_entropy(z, y) * m).sum() / n
        rec = (optax.sigmoid_binary_cross_entropy(z_rec, y) * m).sum() / n
        # Waviness: estimates shouldn't jump around from one answer to the next.
        pr = jax.nn.sigmoid(post)
        dm = (m[:, 1:] * m[:, :-1])[..., None]
        diff = (pr[:, 1:] - pr[:, :-1]) * dm
        w1 = jnp.abs(diff).sum() / (dm.sum() * S + 1e-9)
        w2 = (diff ** 2).sum() / (dm.sum() * S + 1e-9)
        loss = bce + lam_r * rec + lam_w1 * w1 + lam_w2 * w2 + l2_q * jnp.mean(p["bq"] ** 2)
        if truth_weight > 0 and "tgt_truth" in batch:
            # Privileged information: in simulation we know what the learner really knows, so the mastery estimates
            # (every skill, before every answer) are also trained straight against it.
            tt = jnp.clip(batch["tgt_truth"], 1e-4, 1 - 1e-4)   # padding is 0; keep the log finite
            # Cross-entropy minus the truth's own entropy (a KL divergence): 0 when the estimate is exactly right.
            ce = optax.sigmoid_binary_cross_entropy(skill_logits, tt) - optax.sigmoid_binary_cross_entropy(jnp.log(tt / (1 - tt)), tt)
            loss = loss + truth_weight * (ce * m[..., None]).sum() / (n * S)
        return loss

    @jax.jit
    def predict(p, batch):
        z, sl, _, _ = forward(p, batch, S)
        return jax.nn.sigmoid(z), jax.nn.sigmoid(sl)

    return loss_fn, predict


# ---------------------------------------------------------------------------------------------- baselines


def pfa_features(seqs, S, Q, q_choices):
    """Performance factors analysis: per-skill prior right / wrong counts, plus question and choice indicators."""
    rows, ys = [], []
    for s in seqs:
        right = np.zeros(S); wrong = np.zeros(S)
        for sk, q, y in zip(s["skill"], s["question"], s["correct"]):
            rows.append((sk, q, math.log1p(right[sk]), math.log1p(wrong[sk]), float(q_choices[q] > 0)))
            ys.append(y)
            if y: right[sk] += 1
            else: wrong[sk] += 1
    rows = np.array(rows)
    n = len(rows)
    sk = rows[:, 0].astype(int); q = rows[:, 1].astype(int)
    # One-hot skill (S), skill x right (S), skill x wrong (S), one-hot question (Q), is choice (1)
    X = np.zeros((n, 3 * S + Q + 1), np.float32)
    X[np.arange(n), sk] = 1
    X[np.arange(n), S + sk] = rows[:, 2]
    X[np.arange(n), 2 * S + sk] = rows[:, 3]
    X[np.arange(n), 3 * S + q] = 1
    X[:, -1] = rows[:, 4]
    return X, np.array(ys)


# ---------------------------------------------------------------------------------------------- main


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--data", default=os.path.join(HERE, "data", "sim.npz"))
    ap.add_argument("--hidden", type=int, default=64)
    ap.add_argument("--epochs", type=int, default=12)
    ap.add_argument("--batch", type=int, default=128)
    ap.add_argument("--lr", type=float, default=4e-3)
    ap.add_argument("--seed", type=int, default=0)
    ap.add_argument("--quick", action="store_true", help="use 1500 learners")
    ap.add_argument("--lam-r", type=float, default=0.1, help="DKT+ reconstruction weight")
    ap.add_argument("--lam-w1", type=float, default=0.003, help="DKT+ waviness (L1) weight")
    ap.add_argument("--lam-w2", type=float, default=0.3, help="DKT+ waviness (L2) weight")
    ap.add_argument("--out", default=MODEL_OUT)
    ap.add_argument("--report", default=REPORT_OUT)
    ap.add_argument("--kind-input", action="store_true", help="also tell the model what kind of question each answer was")
    ap.add_argument("--soft-targets", action=argparse.BooleanOptionalAction, default=True,
                    help="train on the simulator's true chance of each answer instead of the 0/1 outcome")
    ap.add_argument("--truth-weight", type=float, default=1.0,
                    help="also train the mastery estimates against the learners' hidden knowledge (when the data has it: simulate.py --train-truth)")
    a = ap.parse_args()

    course = sim.load_course()
    S, Q = course.n_skills, len(course.questions)
    d = np.load(a.data)
    seqs = split_sequences(d)
    truth_seqs = split_sequences(d, "truth_")
    rng = np.random.default_rng(a.seed)
    rng.shuffle(seqs)
    if a.quick:
        seqs = seqs[:1500]
    n_test = max(1, len(seqs) // 10)
    n_val = max(1, len(seqs) // 20)
    test, val, train = seqs[:n_test], seqs[n_test:n_test + n_val], seqs[n_test + n_val:]
    print(f"{len(train)} train, {len(val)} validation, {len(test)} test learners; {S} skills, {Q} questions")

    # Bucket by length so padding stays small.
    def by_length(data):
        return sorted(range(len(data)), key=lambda i: len(data[i]["skill"]))

    def batches(data, shuffle):
        order = by_length(data)
        chunks = [order[i:i + a.batch] for i in range(0, len(order), a.batch)]
        if shuffle:
            rng.shuffle(chunks)
        for c in chunks:
            yield batchify([data[i] for i in c], course.q_choices, S, a.batch)

    loss_fn, predict = make_fns(S, l2_q=0.02, lam_r=a.lam_r, lam_w1=a.lam_w1, lam_w2=a.lam_w2, soft=a.soft_targets,
                                truth_weight=a.truth_weight)
    kinds = len(sim.KIND_NAMES) if a.kind_input else 0
    params = init_params(jax.random.PRNGKey(a.seed), S, Q, a.hidden, kinds)
    steps_per_epoch = math.ceil(len(train) / a.batch)
    sched = optax.cosine_decay_schedule(a.lr, steps_per_epoch * a.epochs, alpha=0.05)
    opt = optax.chain(optax.clip_by_global_norm(1.0), optax.adamw(sched, weight_decay=1e-4))
    state = opt.init(params)

    @jax.jit
    def train_step(p, s, batch):
        l, g = jax.value_and_grad(loss_fn)(p, batch)
        u, s = opt.update(g, s, p)
        return optax.apply_updates(p, u), s, l

    def evaluate(p, data):
        ps, ys = [], []
        for b in batches(data, False):
            pr, _ = predict(p, b)
            m = b["mask"] > 0
            ps.append(np.asarray(pr)[m]); ys.append(b["tgt_y"][m])
        ps, ys = np.concatenate(ps), np.concatenate(ys)
        ll = -np.mean(ys * np.log(ps + 1e-9) + (1 - ys) * np.log(1 - ps + 1e-9))
        return roc_auc_score(ys, ps), ll, ps, ys

    best, best_params = -1, params
    t0 = time.time()
    for ep in range(a.epochs):
        losses = []
        for b in batches(train, True):
            params, state, l = train_step(params, state, b)
            losses.append(float(l))
        auc, ll, _, _ = evaluate(params, val)
        print(f"epoch {ep + 1}/{a.epochs}  train loss {np.mean(losses):.4f}  val AUC {auc:.4f}  val log-loss {ll:.4f}  ({time.time() - t0:.0f}s)")
        if auc > best:
            best, best_params = auc, jax.tree_util.tree_map(np.asarray, params)
    params = best_params

    # ------------------------------------------------------------------ test against baselines
    auc, ll, ps, ys = evaluate(params, test)
    test = [test[i] for i in by_length(test)]   # the order evaluate() returns answers in
    # The best any model could do: the simulator's true chance of each answer.
    p_true = np.concatenate([s["p_true"][:MAX_LEN] for s in test])
    auc_oracle = roc_auc_score(ys, p_true)
    # Baseline 1: each question's rate of right answers in the training data.
    q_right = np.ones(Q); q_n = np.full(Q, 2.0)
    for s in train:
        np.add.at(q_right, s["question"], s["correct"]); np.add.at(q_n, s["question"], 1)
    pq = np.concatenate([(q_right / q_n)[s["question"][:MAX_LEN]] for s in test])
    auc_q = roc_auc_score(ys, pq)
    # Baseline 2: performance factors analysis (logistic regression on right / wrong counts per skill).
    Xtr, ytr = pfa_features(train[:4000], S, Q, course.q_choices)
    Xte, yte = pfa_features([{k: v[:MAX_LEN] for k, v in s.items()} for s in test], S, Q, course.q_choices)
    pfa = LogisticRegression(max_iter=400, C=1.0).fit(Xtr, ytr)
    auc_pfa = roc_auc_score(yte, pfa.predict_proba(Xte)[:, 1])
    print(f"test AUC: model {auc:.4f}, PFA {auc_pfa:.4f}, question difficulty only {auc_q:.4f}, true probabilities (ceiling) {auc_oracle:.4f}")

    # ------------------------------------------------------------------ mastery estimate vs hidden truth
    nm = NumpyModel(params, S)
    errs, trues, ests, errs_naive = [], [], [], []
    calib_bins = np.zeros((10, 3))
    for s in truth_seqs:
        st = nm.new_state()
        right = np.zeros(S); seen = np.zeros(S)
        for t in range(min(len(s["skill"]), MAX_LEN)):
            truth = s["truth"][t].astype(np.float64)
            est = nm.mastery(st)
            started = seen > 0
            if started.any():
                errs.append(np.abs(est - truth)[started].mean())
                # Naive estimate: the learner's own rate of right answers on that skill so far.
                naive = (right + 0.5) / (seen + 1)
                errs_naive.append(np.abs(naive - truth)[started].mean())
                trues.extend(truth[started]); ests.extend(est[started])
            sk, q, y = int(s["skill"][t]), int(s["question"][t]), int(s["correct"][t])
            pn = nm.p_next(st, sk, q, int(course.q_choices[q] > 0), float(s["gap"][t]))
            b = min(9, int(pn * 10)); calib_bins[b] += (1, pn, y)
            nm.observe(st, sk, y, int(course.q_choices[q] > 0), float(s["gap"][t]), int(s["kind"][t]))
            seen[sk] += 1; right[sk] += y
    corr = float(np.corrcoef(trues, ests)[0, 1])
    mae, mae_naive = float(np.mean(errs)), float(np.mean(errs_naive))
    print(f"mastery vs hidden truth (skills already practised): mean error {mae:.3f} (own-answer average: {mae_naive:.3f}), correlation {corr:.3f}")

    # ------------------------------------------------------------------ export
    golden = make_golden(nm, truth_seqs[0], course)
    export(params, course, a.hidden, golden, a.out,
           {"testAuc": round(auc, 4), "pfaAuc": round(auc_pfa, 4), "ceilingAuc": round(auc_oracle, 4),
            "masteryError": round(mae, 4), "masteryCorrelation": round(corr, 4), "trainLearners": len(train)})
    write_report(a, len(train), len(val), len(test), d, auc, ll, auc_pfa, auc_q, auc_oracle, mae, mae_naive, corr, calib_bins)
    print(f"wrote {os.path.relpath(a.out, REPO)} and {os.path.relpath(a.report, REPO)}")


def make_golden(nm: NumpyModel, seq: dict, course: sim.Course, n: int = 25) -> dict:
    """A short answer sequence with the reference outputs, so the C# tests can check they match this code."""
    st = nm.new_state()
    steps = []
    for t in range(min(n, len(seq["skill"]))):
        sk, q, y, g = int(seq["skill"][t]), int(seq["question"][t]), int(seq["correct"][t]), float(seq["gap"][t])
        kind = int(seq["kind"][t])
        ch = int(course.q_choices[q] > 0)
        p = nm.p_next(st, sk, q, ch, g)
        nm.observe(st, sk, y, ch, g, kind)
        steps.append({"skill": course.skills[sk], "question": course.questions[q], "correct": bool(y), "choice": bool(ch),
                      "gapDays": round(g, 6), "kind": sim.KIND_NAMES[kind], "pBefore": round(p, 6)})
    return {"answers": steps, "masteryAfter": [round(float(v), 6) for v in nm.mastery(st)]}


def export(params, course: sim.Course, H: int, golden: dict, path: str, metrics: dict) -> None:
    def flat(a):
        return [float(f"{v:.6g}") for v in np.asarray(a, dtype=np.float64).ravel()]

    j = {
        "format": "feelthemath-dkt-gru-2",
        "about": "Calculus 1 student model (deep knowledge tracing, GRU). Trained by Tools~/StudentModel/train.py on simulated learners; see report.md there.",
        "hidden": H,
        "kindInputs": int(np.asarray(params["Wx"]).shape[0] - 2 * course.n_skills - 2),
        "kinds": sim.KIND_NAMES,
        "skills": course.skills,
        "skillTitles": course.titles,
        "questions": course.questions,
        "metrics": metrics,
        "Wx": flat(params["Wx"]), "Wh": flat(params["Wh"]), "bx": flat(params["bx"]), "bh": flat(params["bh"]),
        "Wo": flat(params["Wo"]), "bo": flat(params["bo"]), "bq": flat(params["bq"]), "g": flat(params["g"]),
        "wr": flat(params["wr"]), "ww": flat(params["ww"]),
        "cChoice": float(np.asarray(params["c_choice"])[0]),
        "golden": golden,
    }
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(j, f, separators=(",", ":"))


def write_report(a, n_train, n_val, n_test, d, auc, ll, auc_pfa, auc_q, auc_oracle, mae, mae_naive, corr, calib) -> None:
    rows = []
    for i in range(10):
        n, ps, ys = calib[i]
        if n > 0:
            rows.append(f"| {i / 10:.1f}–{(i + 1) / 10:.1f} | {int(n)} | {ps / n:.2f} | {ys / n:.2f} |")
    how = []
    if a.soft_targets:
        how.append("against the simulator's true chance of each answer (soft targets) rather than the 0/1 outcome")
    if a.truth_weight > 0 and "truth" in d:
        how.append(f"with its mastery estimates also trained against the learners' hidden knowledge (weight {a.truth_weight})")
    how_text = (" It was trained " + ", and ".join(how) + ".") if how else ""
    text = f"""# Student model report

Written by `train.py`. The model is a GRU deep-knowledge-tracing network ({a.hidden} hidden units, plus per-skill right
and wrong counts and the DKT+ regularisers) trained on {n_train} simulated learners ({int(d['lengths'].sum())} answers
in the whole data set), {a.epochs} epochs.{how_text} Validation used {n_val} learners and the test {n_test} learners
that the model never saw. For a comparison of the models tried, on one fixed set of held-out learners, see
[comparison.md](comparison.md).

## Predicting the next answer (test learners)

AUC is the chance that the model rates a right answer above a wrong one (0.5 is guessing, 1.0 is perfect).

| Model | AUC |
| --- | --- |
| **This model (GRU knowledge tracing)** | **{auc:.4f}** |
| Performance factors analysis (logistic regression on per-skill right / wrong counts) | {auc_pfa:.4f} |
| Question difficulty only | {auc_q:.4f} |
| Ceiling: the simulator's true chance of each answer | {auc_oracle:.4f} |

Test log-loss: {ll:.4f}. Answers are noisy (guesses and slips), so even the true probabilities can't reach 1.0.

## Mastery estimates against what the learner really knows

The simulator knows each learner's hidden chance of answering a fresh typed question on every skill. For held-out
learners, after every answer, the model's mastery estimate for every skill they have practised was compared with
that hidden truth:

| Estimate | Mean error |
| --- | --- |
| **This model** | **{mae:.3f}** |
| The learner's own average on that skill so far | {mae_naive:.3f} |

Correlation between the model's estimate and the truth: **{corr:.3f}**.

## Calibration (held-out learners)

When the model says "70%", about 70% of those answers should be right.

| Predicted | Answers | Mean predicted | Actually right |
| --- | --- | --- | --- |
{chr(10).join(rows)}
"""
    with open(a.report, "w", encoding="utf-8") as f:
        f.write(text)


if __name__ == "__main__":
    main()
