"""
Trains the student model on learners who also explain concepts to the class (simulate_explain.py), and on as many who only
take the course (simulate.py), in PyTorch.

The network and the losses are those of train.py with its shipped settings (torch.nn.GRU is the same cell as model.py,
with its gates in the same order). Two things differ:

* The kind of answer is an input, so that an idea heard in an explanation can count differently from a quiz answer.
* Answers from explanations teach the model only through the learners' hidden knowledge. Which of them are logged depends
  on how they turn out (an idea is logged as right when it comes across), so "will the next one be right?" is no fair question.

  python train_torch.py                      # trains; writes data/explain-student-model.json
  python train_torch.py --compare-only ../../Assets/FeelTheMath/Resources/StudentModel/calc1-student-model.json data/explain-student-model.json
"""

from __future__ import annotations

import argparse
import json
import os
import time

import numpy as np
import torch

import simulate_explain as se
from model import NumpyModel, load_json

HERE = os.path.dirname(os.path.abspath(__file__))
MAX_LEN = 512
KINDS = len(se.KIND_NAMES)
DEVICE = "cuda" if torch.cuda.is_available() else "cpu"
KEYS = ["skill", "question", "correct", "kind", "gap", "p_true", "truth", "choice"]


def split(d, course, prefix=""):
    """One dictionary per learner. simulate.py's own data has no 'choice': there it depends on the question alone."""
    arrays = {k: d[prefix + k] for k in KEYS if prefix + k in d}
    if "choice" not in arrays:
        arrays["choice"] = (course.q_choices[arrays["question"]] > 0).astype(np.int8)
    lengths = d[prefix + "lengths"]
    starts = np.concatenate([[0], np.cumsum(lengths)[:-1]])
    return [{k: arrays[k][s:s + n] for k in KEYS} for s, n in zip(starts, lengths)]


def batchify(seqs):
    T, B, S = min(MAX_LEN, max(len(s["skill"]) for s in seqs)), len(seqs), seqs[0]["truth"].shape[1]
    b = {k: np.zeros((B, T), np.int64) for k in ("skill", "question", "kind", "y")}
    b.update({k: np.zeros((B, T), np.float32) for k in ("choice", "gap", "p", "mask")})
    b["truth"] = np.zeros((B, T, S), np.float32)
    for i, s in enumerate(seqs):
        n = min(T, len(s["skill"]))
        b["skill"][i, :n], b["question"][i, :n] = s["skill"][:n], s["question"][:n]
        b["kind"][i, :n], b["y"][i, :n], b["choice"][i, :n] = s["kind"][:n], s["correct"][:n], s["choice"][:n]
        b["gap"][i, :n] = np.log1p(s["gap"][:n])
        b["p"][i, :n], b["truth"][i, :n], b["mask"][i, :n] = s["p_true"][:n], s["truth"][:n], 1
    return {k: torch.from_numpy(v).to(DEVICE) for k, v in b.items()}


class Model(torch.nn.Module):
    def __init__(self, S, Q, H):
        super().__init__()
        self.S, self.H = S, H
        self.gru = torch.nn.GRU(2 * S + 2 + KINDS, H, batch_first=True)
        self.out = torch.nn.Linear(H, S)
        self.bq = torch.nn.Parameter(torch.zeros(Q))
        self.g = torch.nn.Parameter(torch.zeros(S))
        self.c_choice = torch.nn.Parameter(torch.zeros(1))
        self.wr = torch.nn.Parameter(torch.full((S,), 0.3))
        self.ww = torch.nn.Parameter(torch.full((S,), -0.3))

    def forward(self, b):
        S, one = self.S, torch.nn.functional.one_hot
        x = torch.cat([one(2 * b["skill"] + b["y"], 2 * S).float(), b["choice"][..., None], b["gap"][..., None],
                       one(b["kind"], KINDS).float()], dim=-1)
        hs, _ = self.gru(x)                                              # state after answer t
        prev = torch.cat([torch.zeros_like(hs[:, :1]), hs[:, :-1]], 1)   # state before answer t
        oh = one(b["skill"], S).float() * b["mask"][..., None]
        y = b["y"].float()[..., None]
        r, w = torch.cumsum(oh * y, 1), torch.cumsum(oh * (1 - y), 1)
        logits = self.out(prev) + self.wr * torch.log1p(r - oh * y) + self.ww * torch.log1p(w - oh * (1 - y))
        post = self.out(hs) + self.wr * torch.log1p(r) + self.ww * torch.log1p(w)
        at = b["skill"][..., None]
        extra = self.bq[b["question"]] + self.c_choice * b["choice"]
        z = logits.gather(-1, at)[..., 0] + extra + self.g[b["skill"]] * b["gap"]
        z_rec = post.gather(-1, at)[..., 0] + extra
        return z, logits, z_rec, post


def loss_fn(model, b, lam_r=0.1, lam_w1=0.003, lam_w2=0.3, l2_q=0.02):
    """The same terms as train.py with its shipped settings (soft targets, truth weight 1)."""
    z, logits, z_rec, post = model(b)
    bce = torch.nn.functional.binary_cross_entropy_with_logits
    m, n = b["mask"], b["mask"].sum()
    asked = m * (b["kind"] < se.KIND_EXPLAIN)
    n_asked = asked.sum().clamp(min=1)
    main = (bce(z, b["p"], reduction="none") * asked).sum() / n_asked
    rec = (bce(z_rec, b["p"], reduction="none") * asked).sum() / n_asked
    pr = torch.sigmoid(post)
    dm = (m[:, 1:] * m[:, :-1])[..., None]
    diff = (pr[:, 1:] - pr[:, :-1]) * dm
    denom = dm.sum() * model.S + 1e-9
    tt = b["truth"].clamp(1e-4, 1 - 1e-4)
    kl = bce(logits, tt, reduction="none") - bce(torch.logit(tt), tt, reduction="none")
    return (main + lam_r * rec + lam_w1 * diff.abs().sum() / denom + lam_w2 * (diff ** 2).sum() / denom
            + l2_q * (model.bq ** 2).mean() + (kl * m[..., None]).sum() / (n * model.S))


def weights(model: Model) -> dict:
    """The parameters under model.py's names."""
    n = lambda t: t.detach().cpu().double().numpy()
    g = model.gru
    return {
        "Wx": n(g.weight_ih_l0).T, "Wh": n(g.weight_hh_l0).T, "bx": n(g.bias_ih_l0), "bh": n(g.bias_hh_l0),
        "Wo": n(model.out.weight).T, "bo": n(model.out.bias), "bq": n(model.bq), "g": n(model.g),
        "wr": n(model.wr), "ww": n(model.ww), "c_choice": n(model.c_choice),
    }


def golden(nm: NumpyModel, seqs, course):
    """A short sequence with the outputs of model.py, for the C# test: one that has both kinds of explanation in it."""
    seq = next(s for s in seqs if 15 <= len(s["skill"]) and set(range(se.KIND_EXPLAIN, KINDS)) <= set(s["kind"][:40]) and s["kind"][0] < se.KIND_EXPLAIN)
    st, steps = nm.new_state(), []
    for t in range(min(40, len(seq["skill"]))):
        sk, q, y, g = int(seq["skill"][t]), int(seq["question"][t]), int(seq["correct"][t]), float(seq["gap"][t])
        kind, ch = int(seq["kind"][t]), int(seq["choice"][t])
        p = nm.p_next(st, sk, q, ch, g)
        nm.observe(st, sk, y, ch, g, kind)
        steps.append({"skill": course.skills[sk], "question": course.questions[q], "correct": bool(y), "choice": bool(ch),
                      "gapDays": round(g, 6), "kind": se.KIND_NAMES[kind], "pBefore": round(p, 6)})
    return {"answers": steps, "masteryAfter": [round(float(v), 6) for v in nm.mastery(st)]}


def export(p, course, H, gold, path, metrics):
    flat = lambda a: [float(f"{v:.6g}") for v in np.asarray(a, dtype=np.float64).ravel()]
    j = {"format": "feelthemath-dkt-gru-2",
         "about": "Calculus 1 student model (deep knowledge tracing, GRU), which also learns from ideas explained to the class. "
                  "Trained by Tools~/StudentModel/train_torch.py on simulated learners; see report-explain.md there.",
         "hidden": H, "kindInputs": KINDS, "kinds": se.KIND_NAMES, "skills": course.skills, "skillTitles": course.titles,
         "questions": course.questions, "metrics": metrics}
    for k in ("Wx", "Wh", "bx", "bh", "Wo", "bo", "bq", "g", "wr", "ww"):
        j[k] = flat(p[k])
    j["cChoice"] = float(p["c_choice"][0])
    j["golden"] = gold
    with open(path, "w", encoding="utf-8") as f:
        json.dump(j, f, separators=(",", ":"))


# ---------------------------------------------------------------- comparing models on held-out learners

def auc(y, p):
    order = np.argsort(p, kind="stable")
    ranks = np.empty(len(p))
    ranks[order] = np.arange(1, len(p) + 1)
    pos = y.sum()
    return float((ranks[y > 0].sum() - pos * (pos + 1) / 2) / (pos * (len(y) - pos)))


def follow(path, seqs, marks, course, listens=True):
    """
    Runs a model over the learners. Returns how well it predicts the course's questions, its mean error on every section
    already practised, and for every explanation its estimate before and after. listens=False hides the explanations from it.
    """
    nm, j = load_json(path)
    known = {q: i for i, q in enumerate(j["questions"])}
    nm.p["bq"] = np.append(nm.p["bq"], 0.0)   # for a question the model has no weight for
    q_index = [known.get(q, len(known)) for q in course.questions]
    ends = {}
    for row, m in enumerate(marks):
        ends.setdefault(int(m[0]), []).append((int(m[1]), row))
    ys, ps, errs, before, after = [], [], [], np.full(len(marks), np.nan), np.full(len(marks), np.nan)
    for i, s in enumerate(seqs):
        st, seen, todo, gap, prev = nm.new_state(), np.zeros(course.n_skills, bool), list(ends.get(i, [])), 0.0, None
        for t in range(min(len(s["skill"]), MAX_LEN)):
            sk, q, y, kind, ch = int(s["skill"][t]), int(s["question"][t]), int(s["correct"][t]), int(s["kind"][t]), int(s["choice"][t])
            gap += float(s["gap"][t])
            est = nm.mastery(st)
            if seen.any():
                errs.append(np.abs(est - s["truth"][t])[seen].mean())
            explained = kind >= se.KIND_EXPLAIN
            if not explained:
                ps.append(nm.p_next(st, sk, q_index[q], ch, gap)); ys.append(y)
            elif prev is None:
                prev = est
            if listens or not explained:
                nm.observe(st, sk, y, ch, gap, kind if nm.K else 0)
                gap = 0.0
            seen[sk] = True
            while todo and todo[0][0] == t + 1:
                row = todo.pop(0)[1]
                k = int(marks[row][2])
                before[row], after[row], prev = (est if prev is None else prev)[k], nm.mastery(st)[k], None
    return {"auc": auc(np.array(ys), np.array(ps)) if ys else float("nan"), "mastery": float(np.mean(errs)), "before": before, "after": after}


def band(v, almost, yes):
    return np.where(v >= yes, 2, np.where(v >= almost, 1, 0))


def compare(old, new, explain_data, plain_data, course, almost, yes):
    d = np.load(explain_data)
    seqs, marks = split(d, course, "truth_"), d["truth_marks"]
    col = {c: i for i, c in enumerate(se.MARKS)}
    truth = marks[:, col["truth"]]
    first = np.array([i == 0 or marks[i, 0] != marks[i - 1, 0] for i in range(len(marks))])
    fresh = first & (d["truth_habit"][marks[:, 0].astype(int)] == 3)
    runs = {"shipped before, without the explanations": follow(old, seqs, marks, course, listens=False),
            "shipped before, with each idea as an ordinary answer": follow(old, seqs, marks, course),
            "**with explanations**": follow(new, seqs, marks, course)}
    out = [f"## {len(seqs)} held-out learners, {len(marks)} explanations", "",
           "| Model | Next-answer AUC | Error on every section practised | Error on the concept just explained | The same, nothing else answered before | Estimate in the right band |",
           "| --- | --- | --- | --- | --- | --- |"]
    for name, r in runs.items():
        ok = ~np.isnan(r["after"])
        e = np.abs(r["after"] - truth)
        v = (band(r["after"], almost, yes) == band(truth, almost, yes))[ok].mean()
        out.append(f"| {name} | {r['auc']:.4f} | {r['mastery']:.4f} | {e[ok].mean():.4f} | {e[ok & fresh].mean():.4f} | {v:.1%} |")
    if plain_data:
        p = np.load(plain_data)
        plain, none = split(p, course, "truth_"), np.zeros((0, len(se.MARKS)))
        out += ["", f"## {len(plain)} held-out learners who never explain anything (those of comparison.md)", "",
                "| Model | Next-answer AUC | Error on every section practised |", "| --- | --- | --- |"]
        for name, path in (("shipped before", old), ("**with explanations**", new)):
            r = follow(path, plain, none, course)
            out.append(f"| {name} | {r['auc']:.4f} | {r['mastery']:.4f} |")
    r = runs["**with explanations**"]
    out += ["", "## Is the estimate right after an explanation?", "",
            "| The model says | Explanations | Mean estimate | Their hidden knowledge |", "| --- | --- | --- | --- |"]
    for lo in np.arange(0.0, 1.0, 0.1):
        m = (r["after"] >= lo) & (r["after"] < lo + 0.1)
        if m.sum() >= 20:
            out.append(f"| {lo:.0%} to {lo + 0.1:.0%} | {m.sum()} | {r['after'][m].mean():.2f} | {truth[m].mean():.2f} |")
    out += ["", "## Somebody who opens the lesson first", "",
            "What the model makes of a first explanation when it knows nothing else about the learner.", "",
            "| Ideas said unasked | In | Learners | The model's estimate | Their hidden knowledge |", "| --- | --- | --- | --- | --- |"]
    for cards in (0, 1):
        for own in range(5):
            m = fresh & (marks[:, col["own"]] == own) & (marks[:, col["cards"]] == cards)
            if m.sum() >= 8:
                out.append(f"| {own} of 4 | {'ready sentences' if cards else 'own words'} | {m.sum()} | {r['after'][m].mean():.2f} | {truth[m].mean():.2f} |")
    return out


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--data", default=os.path.join(HERE, "data", "sim_explain.npz"))
    ap.add_argument("--plain-data", default=os.path.join(HERE, "data", "sim.npz"), help="simulate.py's learners, who never explain anything")
    ap.add_argument("--hidden", type=int, default=64)
    ap.add_argument("--epochs", type=int, default=16)
    ap.add_argument("--batch", type=int, default=128)
    ap.add_argument("--lr", type=float, default=4e-3)
    ap.add_argument("--seed", type=int, default=0)
    ap.add_argument("--out", default=os.path.join(HERE, "data", "explain-student-model.json"))
    ap.add_argument("--report", default=os.path.join(HERE, "report-explain.md"))
    ap.add_argument("--almost", type=float, default=0.5, help="the verdicts' limits, as in Learning/Explanation.cs")
    ap.add_argument("--yes", type=float, default=0.7)
    ap.add_argument("--compare-only", nargs=2, metavar=("OLD", "NEW"))
    a = ap.parse_args()
    course = se.load_course()
    if a.compare_only:
        rows = compare(*a.compare_only, a.data, a.plain_data if os.path.exists(a.plain_data) else None, course, a.almost, a.yes)
        text = ("# Student model with explanations\n\nWritten by `train_torch.py --compare-only`. All learners are simulated "
                "(`simulate_explain.py`), and no model has seen the ones used here. Errors are mean distances to the learner's hidden chance of "
                f"solving a typed question. The bands are those of the verdict: below {a.almost:.0%}, below {a.yes:.0%}, and above; what the app "
                "says is also held back by what the class has heard.\n\n" + "\n".join(rows) + "\n")
        print(text)
        with open(a.report, "w", encoding="utf-8") as f:
            f.write(text)
        return

    torch.manual_seed(a.seed)
    rng = np.random.default_rng(a.seed)
    d = np.load(a.data)
    seqs = split(d, course) + split(np.load(a.plain_data), course)
    rng.shuffle(seqs)
    n_val = len(seqs) // 20
    val, train = seqs[:n_val], seqs[n_val:]
    by_len = lambda data: sorted(range(len(data)), key=lambda i: len(data[i]["skill"]))
    chunks = [by_len(train)[i:i + a.batch] for i in range(0, len(train), a.batch)]
    val_chunks = [by_len(val)[i:i + a.batch] for i in range(0, len(val), a.batch)]
    held_out = split(d, course, "truth_")
    model = Model(course.n_skills, len(course.questions), a.hidden).to(DEVICE)
    opt = torch.optim.AdamW(model.parameters(), lr=a.lr, weight_decay=1e-4)
    sched = torch.optim.lr_scheduler.CosineAnnealingLR(opt, len(chunks) * a.epochs, eta_min=a.lr * 0.05)
    best, t0 = 1e9, time.time()
    for ep in range(a.epochs):
        losses = []
        for c in rng.permutation(len(chunks)):
            loss = loss_fn(model, batchify([train[i] for i in chunks[c]]))
            opt.zero_grad()
            loss.backward()
            torch.nn.utils.clip_grad_norm_(model.parameters(), 1.0)
            opt.step()
            sched.step()
            losses.append(loss.item())
        with torch.no_grad():
            v = [(loss_fn(model, batchify([val[i] for i in c])).item(), sum(len(val[i]["skill"]) for i in c)) for c in val_chunks]
        v = sum(l * n for l, n in v) / sum(n for _, n in v)
        print(f"epoch {ep + 1}/{a.epochs}  train {np.mean(losses):.4f}  val {v:.4f}  ({time.time() - t0:.0f}s)", flush=True)
        if v < best:   # keep the best so far on disk, so a stopped run still leaves a model
            best = v
            p = weights(model)
            p["bq"][course.n_real:] = 0.0   # ideas have no difficulty of their own in the app
            export(p, course, a.hidden, golden(NumpyModel(p, course.n_skills), held_out, course), a.out,
                   {"trainLearners": len(train), "epochs": ep + 1})
    print(f"wrote {a.out}")


if __name__ == "__main__":
    main()
