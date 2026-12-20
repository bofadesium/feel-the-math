"""
Compares exported student models on the same held-out learners: the 600 simulated learners whose hidden knowledge
is logged (the truth_* arrays in a sim.npz). No model ever trains on them, whatever data set it was trained on.

  python3 compare.py old.json new.json [--data data/sim.npz]

For each model:
  * next-answer AUC and log-loss on those learners' answers;
  * mastery error: after every answer, |estimate - hidden truth| for every section already practised;
  * pass-chance error: at the end of each learner's record, the predicted chance of passing each started unit's
    test against the chance computed from the hidden truth.
"""

from __future__ import annotations

import argparse
import os

import numpy as np
from sklearn.metrics import roc_auc_score

import simulate as sim
from evaluate_policy import pass_chance
from model import load_json
from train import MAX_LEN, split_sequences

HERE = os.path.dirname(os.path.abspath(__file__))


def evaluate(path: str, seqs: list[dict], course: sim.Course) -> dict:
    nm, j = load_json(path)
    S = course.n_skills
    ps, ys, errs, est_all, tru_all = [], [], [], [], []
    pass_pred, pass_true = [], []
    for s in seqs:
        st = nm.new_state()
        seen = np.zeros(S, bool)
        n = min(len(s["skill"]), MAX_LEN)
        for t in range(n):
            truth = s["truth"][t].astype(np.float64)
            est = nm.mastery(st)
            if seen.any():
                errs.append(np.abs(est - truth)[seen].mean())
                est_all.extend(est[seen]); tru_all.extend(truth[seen])
            sk, q, y, g = int(s["skill"][t]), int(s["question"][t]), int(s["correct"][t]), float(s["gap"][t])
            ch = int(course.q_choices[q] > 0)
            ps.append(nm.p_next(st, sk, q, ch, g)); ys.append(y)
            nm.observe(st, sk, y, ch, g, int(s["kind"][t]))
            seen[sk] = True
        # Pass chance per started unit at the end (truth taken just before the last answer, close enough).
        m = nm.mastery(st)
        truth = s["truth"][n - 1].astype(np.float64)
        for u in range(1, 9):
            secs = course.section_skills[u]
            if seen[secs].any():
                pass_pred.append(pass_chance(m[secs])); pass_true.append(pass_chance(truth[secs]))
    ps, ys = np.array(ps), np.array(ys)
    pp, pt = np.array(pass_pred), np.array(pass_true)
    return {
        "name": os.path.basename(path),
        "hidden": j["hidden"],
        "auc": roc_auc_score(ys, ps),
        "logloss": float(-np.mean(ys * np.log(ps + 1e-9) + (1 - ys) * np.log(1 - ps + 1e-9))),
        "mastery_error": float(np.mean(errs)),
        "mastery_corr": float(np.corrcoef(est_all, tru_all)[0, 1]),
        "pass_error": float(np.mean(np.abs(pp - pt))),
        "pass_corr": float(np.corrcoef(pp, pt)[0, 1]),
        "train_learners": j.get("metrics", {}).get("trainLearners"),
    }


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("models", nargs="+")
    ap.add_argument("--data", default=os.path.join(HERE, "data", "sim.npz"))
    ap.add_argument("--labels", nargs="*", help="a description for each model, in the same order")
    ap.add_argument("--out", help="also write the table to this markdown file")
    a = ap.parse_args()
    course = sim.load_course()
    seqs = split_sequences(np.load(a.data), "truth_")
    head = f"{len(seqs)} held-out learners, {sum(len(s['skill']) for s in seqs)} answers"
    rows = ["| Model | Hidden units | Trained on (learners) | AUC | Log-loss | Mastery error | Mastery corr. | Pass-chance error | Pass-chance corr. |",
            "| --- | --- | --- | --- | --- | --- | --- | --- | --- |"]
    labels = a.labels or []
    for i, m in enumerate(a.models):
        r = evaluate(m, seqs, course)
        name = labels[i] if i < len(labels) else r["name"]
        rows.append(f"| {name} | {r['hidden']} | {r['train_learners']} | {r['auc']:.4f} | {r['logloss']:.4f} | "
                    f"{r['mastery_error']:.4f} | {r['mastery_corr']:.3f} | {r['pass_error']:.4f} | {r['pass_corr']:.3f} |")
    print(head)
    print("\n".join(rows))
    if a.out:
        with open(a.out, "w", encoding="utf-8") as f:
            f.write(f"""# Comparing student models

Written by `compare.py`. Every model below is scored on the same {head}: simulated learners whose hidden
knowledge is logged and that no model trains on, whatever data set it was trained on.

- **AUC** and **log-loss**: predicting each next answer (higher AUC and lower log-loss are better).
- **Mastery error**: after every answer, the mean gap between the model's estimate and the learner's real chance of a
  right typed answer, over every section already practised. **Mastery corr.** is the correlation of the two.
- **Pass-chance error**: at the end of each learner's record, the gap between the predicted chance of mastering each
  started unit's test (80%) and the chance computed from the hidden truth.

{chr(10).join(rows)}
""")
        print(f"wrote {a.out}")


if __name__ == "__main__":
    main()
