"""
Trains the student model on three groups of simulated learners, with JAX on the CPU: those who only take the course
(simulate.py), those who also explain concepts to the class (simulate_explain.py), and those who study with Professor
Quill in story mode (simulate_tutor.py).

The network and the losses are those of train_torch.py, which are train.py's shipped settings: soft targets (the true
chance of each answer), the learners' hidden knowledge as a second target, and the DKT+ terms. What is new:

* The 15 kinds of answer are an input: the 7 from before, and the tutor's 8 (placement, question, retest, review,
  simpler question, second try, doubt, final). An answer right after an explanation can so count for less than one
  from memory.
* A term per kind at the output, `bk`: how much easier an answer of that kind is than a fresh question of the same
  skill, as with a hint or right after an explanation. The mastery estimate (the chance on a fresh typed question)
  leaves it out, so help doesn't pass for knowledge. The kinds from before keep 0.
* Answers from explanations teach the model only through the hidden knowledge, as in train_torch.py.

  python3 train_tutor.py                  # about 45 minutes on 4 CPU cores; writes data/tutor-student-model.json
  python3 train_tutor.py --epochs 1 --quick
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

import simulate as sim
import simulate_explain as se
import simulate_tutor as stu
from model import NumpyModel

HERE = os.path.dirname(os.path.abspath(__file__))
MAX_LEN = 512
KINDS = len(stu.KIND_NAMES)
FIXED_KINDS = stu.KIND_PLACEMENT   # kinds 0-6 have no output term of their own
KEYS = ["skill", "question", "correct", "kind", "gap", "p_true", "truth", "choice"]


def course_for_model():
    """Calculus 1 with the ideas explained to the class as questions; any other course as it is (FTM_COURSE)."""
    return se.load_course() if sim.COURSE == "calc1" else sim.load_course()


def split(d, course, prefix=""):
    """One dictionary per learner. Only simulate_explain.py's data has 'choice'; elsewhere it follows the question."""
    arrays = {k: d[prefix + k] for k in KEYS if prefix + k in d}
    if "choice" not in arrays:
        arrays["choice"] = (course.q_choices[arrays["question"]] > 0).astype(np.int8)
    lengths = d[prefix + "lengths"]
    starts = np.concatenate([[0], np.cumsum(lengths)[:-1]])
    return [{k: arrays[k][s:s + n] for k in KEYS} for s, n in zip(starts, lengths)]


def batchify(seqs, S, B):
    """Padded to the longest sequence, rounded up to 64 (so that few shapes compile), and to B rows."""
    T = min(MAX_LEN, -(-max(len(s["skill"]) for s in seqs) // 64) * 64)
    b = {k: np.zeros((B, T), np.int32) for k in ("skill", "question", "kind", "y")}
    b.update({k: np.zeros((B, T), np.float32) for k in ("choice", "gap", "p", "mask")})
    b["truth"] = np.full((B, T, S), 0.5, np.float32)
    for i, s in enumerate(seqs):
        n = min(T, len(s["skill"]))
        b["skill"][i, :n], b["question"][i, :n] = s["skill"][:n], s["question"][:n]
        b["kind"][i, :n], b["y"][i, :n], b["choice"][i, :n] = s["kind"][:n], s["correct"][:n], s["choice"][:n]
        b["gap"][i, :n] = np.log1p(s["gap"][:n])
        b["p"][i, :n], b["truth"][i, :n], b["mask"][i, :n] = s["p_true"][:n], s["truth"][:n], 1
    return b


def init_params(key, S, Q, H):
    I = 2 * S + 2 + KINDS
    k1, k2, k3 = jax.random.split(key, 3)
    return {
        "Wx": jax.random.normal(k1, (I, 3 * H)) * 0.5, "Wh": jax.random.normal(k2, (H, 3 * H)) / math.sqrt(H),
        "bx": jnp.zeros(3 * H), "bh": jnp.zeros(3 * H),
        "Wo": jax.random.normal(k3, (H, S)) / math.sqrt(H), "bo": jnp.zeros(S),
        "bq": jnp.zeros(Q), "g": jnp.zeros(S), "c_choice": jnp.zeros(1),
        "wr": jnp.full(S, 0.3), "ww": jnp.full(S, -0.3), "bk": jnp.zeros(KINDS - FIXED_KINDS),
        "kr": jnp.zeros(KINDS - FIXED_KINDS), "kw": jnp.zeros(KINDS - FIXED_KINDS),
    }


def kind_terms(p):
    return jnp.concatenate([jnp.zeros(FIXED_KINDS), p["bk"]])


def count_weights(p):
    """How much one right (wrong) answer of each kind adds to the counts of its skill: 1 for the kinds from before,
    learned for the tutor's (a right answer with a hint may be worth less than one from memory)."""
    return (jnp.concatenate([jnp.ones(FIXED_KINDS), jnp.exp(p["kr"])]) if "kr" in p else jnp.ones(KINDS),
            jnp.concatenate([jnp.ones(FIXED_KINDS), jnp.exp(p["kw"])]) if "kw" in p else jnp.ones(KINDS))


def forward(p, b, S):
    H = p["Wh"].shape[0]
    Wx = p["Wx"]
    gx = Wx[2 * b["skill"] + b["y"]] + b["choice"][..., None] * Wx[2 * S] + b["gap"][..., None] * Wx[2 * S + 1] + Wx[2 * S + 2 + b["kind"]] + p["bx"]

    def cell(h, gxt):
        gh = h @ p["Wh"] + p["bh"]
        r = jax.nn.sigmoid(gxt[:, :H] + gh[:, :H])
        z = jax.nn.sigmoid(gxt[:, H:2 * H] + gh[:, H:2 * H])
        n = jnp.tanh(gxt[:, 2 * H:] + r * gh[:, 2 * H:])
        h2 = (1 - z) * n + z * h
        return h2, h2

    h0 = jnp.zeros((gx.shape[0], H))
    _, hs = jax.lax.scan(cell, h0, jnp.swapaxes(gx, 0, 1))
    hs = jnp.swapaxes(hs, 0, 1)                                        # state after answer t
    prev = jnp.concatenate([h0[:, None, :], hs[:, :-1, :]], axis=1)    # state before answer t
    cr, cw = count_weights(p)
    oh = jax.nn.one_hot(b["skill"], S) * b["mask"][..., None]
    y = b["y"].astype(jnp.float32)[..., None]
    add_r, add_w = oh * y * cr[b["kind"]][..., None], oh * (1 - y) * cw[b["kind"]][..., None]
    r, w = jnp.cumsum(add_r, 1), jnp.cumsum(add_w, 1)
    logits = prev @ p["Wo"] + p["bo"] + p["wr"] * jnp.log1p(r - add_r) + p["ww"] * jnp.log1p(w - add_w)
    post = hs @ p["Wo"] + p["bo"] + p["wr"] * jnp.log1p(r) + p["ww"] * jnp.log1p(w)
    at = b["skill"][..., None]
    extra = p["bq"][b["question"]] + p["c_choice"][0] * b["choice"] + kind_terms(p)[b["kind"]]
    z = jnp.take_along_axis(logits, at, -1)[..., 0] + extra + p["g"][b["skill"]] * b["gap"]
    z_rec = jnp.take_along_axis(post, at, -1)[..., 0] + extra
    return z, logits, z_rec, post


def make_loss(S, lam_r=0.1, lam_w1=0.003, lam_w2=0.3, l2_q=0.02, truth_weight=1.0, focus_weight=1.0):
    bce = optax.sigmoid_binary_cross_entropy

    def loss_fn(p, b):
        z, logits, z_rec, post = forward(p, b, S)
        m = b["mask"]
        asked = m * ((b["kind"] < se.KIND_EXPLAIN) | (b["kind"] >= FIXED_KINDS))   # not the ideas of an explanation
        n_asked = jnp.maximum(asked.sum(), 1.0)
        main = (bce(z, b["p"]) * asked).sum() / n_asked
        rec = (bce(z_rec, b["p"]) * asked).sum() / n_asked
        pr = jax.nn.sigmoid(post)
        dm = (m[:, 1:] * m[:, :-1])[..., None]
        diff = (pr[:, 1:] - pr[:, :-1]) * dm
        denom = dm.sum() * S + 1e-9
        tt = jnp.clip(b["truth"], 1e-4, 1 - 1e-4)
        kl = bce(logits, tt) - bce(jnp.log(tt / (1 - tt)), tt)
        # The skill about to be asked, once more on its own: right after an explanation, a right answer and the answers
        # that follow it for a while are easier than the skill is known, and the answers alone would pull its estimate up.
        kl_at = jnp.take_along_axis(kl, b["skill"][..., None], -1)[..., 0]
        return (main + lam_r * rec + lam_w1 * jnp.abs(diff).sum() / denom + lam_w2 * (diff ** 2).sum() / denom
                + l2_q * jnp.mean(p["bq"] ** 2) + truth_weight * (kl * m[..., None]).sum() / (m.sum() * S)
                + focus_weight * (kl_at * m).sum() / jnp.maximum(m.sum(), 1.0))

    return loss_fn


def numpy_params(p, course) -> dict:
    q = {k: np.asarray(v, dtype=np.float64) for k, v in p.items()}
    q["bk"] = np.concatenate([np.zeros(FIXED_KINDS), q["bk"]])
    for k in ("kr", "kw"):
        if k in q:
            q[k] = np.concatenate([np.ones(FIXED_KINDS), np.exp(q[k])])
    q["bq"][getattr(course, "n_real", len(course.questions)):] = 0.0   # ideas of an explanation have no difficulty of their own in the app
    return q


def golden(nm: NumpyModel, seqs, course):
    """The start of a held-out learner of Quill's, with the outputs of model.py, for the C# test."""
    seq = next(s for s in seqs if len(s["skill"]) >= 40 and len(set(s["kind"][:40].tolist()) & set(range(FIXED_KINDS, KINDS))) >= 6)
    st, steps = nm.new_state(), []
    for t in range(40):
        sk, q, y, g = int(seq["skill"][t]), int(seq["question"][t]), int(seq["correct"][t]), float(seq["gap"][t])
        kind, ch = int(seq["kind"][t]), int(seq["choice"][t])
        p = nm.p_next(st, sk, q, ch, g, kind)
        nm.observe(st, sk, y, ch, g, kind)
        steps.append({"skill": course.skills[sk], "question": course.questions[q], "correct": bool(y), "choice": bool(ch),
                      "gapDays": round(g, 6), "kind": stu.KIND_NAMES[kind], "pBefore": round(p, 6)})
    return {"answers": steps, "masteryAfter": [round(float(v), 6) for v in nm.mastery(st)]}


def export(p, course, H, gold, path, metrics):
    flat = lambda a: [float(f"{v:.6g}") for v in np.asarray(a, dtype=np.float64).ravel()]
    j = {"format": "feelthemath-dkt-gru-2",
         "about": "Calculus 1 student model (deep knowledge tracing, GRU). It also learns from ideas explained to the class and from "
                  "lessons with Professor Quill. Trained by Tools~/StudentModel/train_tutor.py on simulated learners; see report-tutor.md there.",
         "hidden": H, "kindInputs": KINDS, "kinds": stu.KIND_NAMES, "skills": course.skills, "skillTitles": course.titles,
         "questions": course.questions, "metrics": metrics}
    for k in ("Wx", "Wh", "bx", "bh", "Wo", "bo", "bq", "g", "wr", "ww", "bk"):
        j[k] = flat(p[k])
    if "kr" in p:   # what one right or wrong answer of each kind counts for
        j["countRight"], j["countWrong"] = flat(p["kr"]), flat(p["kw"])
    j["cChoice"] = float(p["c_choice"][0])
    j["golden"] = gold
    with open(path, "w", encoding="utf-8") as f:
        json.dump(j, f, separators=(",", ":"))


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--data", nargs="+", default=[os.path.join(sim.course_dir(), f) for f in (("sim.npz", "sim_explain.npz", "sim_tutor.npz") if sim.COURSE == "calc1" else ("sim.npz", "sim_tutor.npz"))])
    ap.add_argument("--hidden", type=int, default=64)
    ap.add_argument("--epochs", type=int, default=16)
    ap.add_argument("--batch", type=int, default=128)
    ap.add_argument("--lr", type=float, default=4e-3)
    ap.add_argument("--seed", type=int, default=0)
    ap.add_argument("--quick", action="store_true", help="3,000 learners of each group")
    ap.add_argument("--plain-counts", action="store_true", help="every answer counts 1 in the right / wrong counts (round 1)")
    ap.add_argument("--focus-weight", type=float, default=1.0, help="hidden knowledge of the skill about to be asked (0 in round 1)")
    ap.add_argument("--out", default=os.path.join(sim.course_dir(), "tutor-student-model.json"))
    a = ap.parse_args()

    course = course_for_model()
    S, Q = course.n_skills, len(course.questions)
    rng = np.random.default_rng(a.seed)
    seqs = []
    for path in a.data:
        part = split(np.load(path), course)
        if a.quick:
            part = [part[i] for i in rng.permutation(len(part))[:3000]]
        print(f"{os.path.basename(path)}: {len(part)} learners, {sum(len(s['skill']) for s in part)} answers", flush=True)
        seqs += part
    held_out = split(np.load(a.data[-1]), course, "truth_")
    rng.shuffle(seqs)
    n_val = len(seqs) // 20
    val, train = seqs[:n_val], seqs[n_val:]
    by_len = lambda data: sorted(range(len(data)), key=lambda i: len(data[i]["skill"]))
    chunks = [by_len(train)[i:i + a.batch] for i in range(0, len(train), a.batch)]
    val_chunks = [by_len(val)[i:i + a.batch] for i in range(0, len(val), a.batch)]

    loss_fn = make_loss(S, focus_weight=a.focus_weight)
    params = init_params(jax.random.PRNGKey(a.seed), S, Q, a.hidden)
    if a.plain_counts:
        del params["kr"], params["kw"]
    sched = optax.cosine_decay_schedule(a.lr, len(chunks) * a.epochs, alpha=0.05)
    opt = optax.chain(optax.clip_by_global_norm(1.0), optax.adamw(sched, weight_decay=1e-4))
    state = opt.init(params)

    @jax.jit
    def train_step(p, s, b):
        l, g = jax.value_and_grad(loss_fn)(p, b)
        u, s = opt.update(g, s, p)
        return optax.apply_updates(p, u), s, l

    val_loss = jax.jit(loss_fn)
    best, t0 = 1e9, time.time()
    for ep in range(a.epochs):
        losses = []
        for c in rng.permutation(len(chunks)):
            params, state, l = train_step(params, state, batchify([train[i] for i in chunks[c]], S, a.batch))
            losses.append(float(l))
        v = [(float(val_loss(params, batchify([val[i] for i in c], S, a.batch))), sum(min(MAX_LEN, len(val[i]["skill"])) for i in c)) for c in val_chunks]
        v = sum(l * n for l, n in v) / sum(n for _, n in v)
        print(f"epoch {ep + 1}/{a.epochs}  train {np.mean(losses):.4f}  val {v:.4f}  ({time.time() - t0:.0f}s)", flush=True)
        if v < best:   # the best so far goes to disk at once, so a stopped run still leaves a model
            best = v
            p = numpy_params(params, course)
            export(p, course, a.hidden, golden(NumpyModel(p, S), held_out, course), a.out,
                   {"trainLearners": len(train), "epochs": ep + 1})
    print(f"wrote {a.out}")


if __name__ == "__main__":
    main()
