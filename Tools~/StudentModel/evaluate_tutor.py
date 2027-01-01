"""
Compares the student model before and after it learned from lessons with Professor Quill, and Quill with and without it.
Writes report-tutor.md.

1. Both models follow 1,500 held-out learners of simulate_tutor.py, whom neither has seen. The model before gets their
   answers as the app recorded them until now: first tries only, as smart practice (the final as an exam), no doubts,
   nothing after a hint. The new one gets every answer with its kind. Both are compared with the learners' hidden knowledge.
2. New learners study with Quill twice, from the same start: once with the rules alone, once with the model as the app
   uses it (simulate_tutor.ModelPolicy), and with each use of the model alone.

  python3 evaluate_tutor.py data/before.json data/tutor-student-model.json
"""

from __future__ import annotations

import argparse
import math
import multiprocessing as mp
import os

import numpy as np

import simulate as sim
import simulate_tutor as stu
from model import load_json
from train_tutor import split

HERE = os.path.dirname(os.path.abspath(__file__))
MAX_LEN = 512
LEVEL_NAMES = ["new", "heard of it", "can follow", "with some help", "on your own", "could teach it"]   # TutorSkill.Names


def level_for(estimate: float) -> int:
    """TutorSession.LevelFor: where the model puts a skill that the placement didn't ask about."""
    return 2 if estimate >= stu.ModelPolicy.PLACE_TWO else 1 if estimate >= stu.ModelPolicy.PLACE_ONE else 0


def auc(y, p):
    y, p = np.asarray(y), np.asarray(p)
    order = np.argsort(p, kind="stable")
    ranks = np.empty(len(p))
    ranks[order] = np.arange(1, len(p) + 1)
    pos = y.sum()
    return float((ranks[y > 0].sum() - pos * (pos + 1) / 2) / (pos * (len(y) - pos)))


def as_recorded_before(kind: int) -> int | None:
    """What the app told the model about a tutor answer until now (TutorStep.Note), or None when it told nothing."""
    if kind in (stu.KIND_HELPED, stu.KIND_DOUBT):
        return None
    if kind == stu.KIND_FINAL:
        return sim.KIND_EXAM
    return sim.KIND_SMART if kind >= stu.KIND_PLACEMENT else kind


def follow(path, seqs, course, before: bool):
    """Runs a model over the learners. Per answer: the model's prediction (or nan), its estimate of the skill before and after, the truth."""
    nm, j = load_json(path)
    known = {q: i for i, q in enumerate(j["questions"])}
    nm.p["bq"] = np.append(nm.p["bq"], 0.0)
    q_index = [known.get(q, len(known)) for q in course.questions]
    out = []
    for s in seqs:
        st, gap, n = nm.new_state(), 0.0, min(len(s["skill"]), MAX_LEN)
        pred, est_before, est_after, errs = np.full(n, np.nan), np.zeros(n), np.zeros(n), np.full(n, np.nan)
        seen = np.zeros(course.n_skills, bool)
        for t in range(n):
            sk, q, y, kind, ch = int(s["skill"][t]), int(s["question"][t]), int(s["correct"][t]), int(s["kind"][t]), int(s["choice"][t])
            gap += float(s["gap"][t])
            k = as_recorded_before(kind) if before else kind
            est = nm.mastery(st)
            if seen.any():
                errs[t] = np.abs(est - s["truth"][t])[seen].mean()
            est_before[t] = est[sk]
            if k is not None:
                pred[t] = nm.p_next(st, sk, q_index[q], ch, gap, k if nm.K else 0)
                nm.observe(st, sk, y, ch, gap, k if nm.K else 0)
                gap = 0.0
                seen[sk] = True
            est_after[t] = nm.mastery(st)[sk]
        out.append({"pred": pred, "before": est_before, "after": est_after, "err": errs})
    return out


def held_out(data, course, limit):
    d = np.load(data)
    seqs = split(d, course, "truth_")[:limit]
    marks = d["truth_marks"]
    return seqs, marks[marks[:, 0] < len(seqs)]


def model_rows(old, new, data, course, limit):
    seqs, marks = held_out(data, course, limit)
    runs = {"before, as the app recorded tutor answers until now": follow(old, seqs, course, before=True),
            "**new, every answer with its kind**": follow(new, seqs, course, before=False)}
    kinds = np.concatenate([s["kind"][:MAX_LEN] for s in seqs])
    ys = np.concatenate([s["correct"][:MAX_LEN] for s in seqs])
    recorded = np.array([as_recorded_before(int(k)) is not None for k in kinds])
    rows = [f"## {len(seqs)} held-out learners of Quill's, {len(kinds)} answers", "",
            "The error is the mean distance between the estimate and the learner's hidden chance of solving a fresh typed question, "
            "over every skill already practised, after every answer.", "",
            "| Model | Next-answer AUC, first tries | Next-answer AUC, every answer | Error on every skill practised |", "| --- | --- | --- | --- |"]
    res = {}
    for name, r in runs.items():
        pred = np.concatenate([x["pred"] for x in r])
        err = np.concatenate([x["err"] for x in r])
        every = "" if "before" in name else f"{auc(ys[~np.isnan(pred)], pred[~np.isnan(pred)]):.4f}"
        rows.append(f"| {name} | {auc(ys[recorded], pred[recorded]):.4f} | {every or 'not told'} | {np.nanmean(err):.4f} |")
        res[name] = r
    old_r, new_r = res.values()
    after_old = np.concatenate([x["after"] for x in old_r])
    after_new = np.concatenate([x["after"] for x in new_r])

    # Right after one answer of each kind: how far the estimate of that skill is from the hidden knowledge.
    nxt = np.concatenate([np.append(s["truth"][1:MAX_LEN], s["truth"][min(len(s["skill"]), MAX_LEN) - 1:min(len(s["skill"]), MAX_LEN)], 0)[
        np.arange(min(len(s["skill"]), MAX_LEN)), s["skill"][:MAX_LEN]] for s in seqs])
    rows += ["", "## Right after one answer of each kind", "",
             "The estimate of the answer's skill right after it, against the learner's hidden knowledge of that skill then: the mean "
             "error over all answers of the kind, and the mean estimate after a right one. The model before wasn't told about second "
             "tries and doubts at all, so there its estimate is the one from before them.", "",
             "| Kind | Answers | Error, model before | Error, new model | After a right one: model before | New model | Hidden knowledge |",
             "| --- | --- | --- | --- | --- | --- | --- |"]
    for k in (stu.KIND_PLACEMENT, stu.KIND_TUTOR, stu.KIND_RETEST, stu.KIND_REVIEW, stu.KIND_STEP_BACK, stu.KIND_HELPED, stu.KIND_DOUBT, stu.KIND_FINAL):
        m, r = kinds == k, (kinds == k) & (ys == 1)
        if r.sum() < 50:
            continue
        rows.append(f"| {stu.KIND_NAMES[k]} | {m.sum()} | {np.abs(after_old[m] - nxt[m]).mean():.3f} | {np.abs(after_new[m] - nxt[m]).mean():.3f} | "
                    f"{after_old[r].mean():.2f} | {after_new[r].mean():.2f} | {nxt[r].mean():.2f} |")

    # Quill's levels against hidden knowledge, and the new model at the same moments.
    col = {e: i for i, e in enumerate(stu.MARK_EVENTS)}
    starts = {s: np.concatenate([[0], np.cumsum([min(len(x["skill"]), MAX_LEN) for x in seqs])[:-1]])[s] for s in range(len(seqs))}
    rows += ["", "## What Quill's levels mean", "",
             "When Quill's rules give a skill a level: the learner's hidden knowledge of it then, and the new model's estimate.", "",
             "| Level | Times | Hidden knowledge | New model | Estimate under 60% |", "| --- | --- | --- | --- | --- |"]
    for level in range(1, 5):
        ix = [(int(li), int(at), int(u), int(a)) for li, at, u, ev, a, b in marks if ev == col["level"] and int(b) == level and at <= MAX_LEN]
        if len(ix) < 30:
            continue
        tr, est = [], []
        for li, at, u, a in ix:
            sk = course.section_skills[u][a]
            t = min(at, len(seqs[li]["skill"]), MAX_LEN) - 1
            tr.append(float(seqs[li]["truth"][min(t + 1, len(seqs[li]["skill"]) - 1)][sk]))
            est.append(new_r[li]["after"][t] if seqs[li]["skill"][t] == sk else np.nan)
        est = np.array(est)
        rows.append(f"| {level} ({LEVEL_NAMES[level]}) | {len(ix)} | "
                    f"{np.mean(tr):.2f} | {np.nanmean(est):.2f} | {np.nanmean(est < 0.6):.0%} |")

    return rows


def unasked_rows(new, data, course, limit):
    """Unasked placement skills: the new model's estimate right after the placement, and the rules' levels."""
    seqs, marks = held_out(data, course, limit)
    nm, j = load_json(new)
    col = {e: i for i, e in enumerate(stu.MARK_EVENTS)}
    by_learner = {}
    for li, at, u, ev, a, b in marks:
        if ev == col["start"] and b < 10 and at <= MAX_LEN:
            by_learner.setdefault(int(li), []).append((int(at), int(u), int(a), int(b)))
    rule, model, truth = [], [], []
    for li, items in by_learner.items():
        s = seqs[li]
        st, gap, t = nm.new_state(), 0.0, 0
        for at, u, a, b in sorted(items):
            while t < at:
                gap += float(s["gap"][t])
                nm.observe(st, int(s["skill"][t]), int(s["correct"][t]), int(s["choice"][t]), gap, int(s["kind"][t]))
                gap, t = 0.0, t + 1
            sk = course.section_skills[u][a]
            rule.append(b)
            model.append(level_for(nm.mastery(st)[sk]))
            truth.append(float(s["truth"][min(at, len(s["skill"]) - 1)][sk]))
    rule, model, truth = np.array(rule), np.array(model), np.array(truth)
    rows = []
    for level in range(3):
        r, m = rule == level, model == level
        rows.append(f"| {level} | {r.sum()} | {truth[r].mean() if r.any() else float('nan'):.2f} | {m.sum()} | {truth[m].mean() if m.any() else float('nan'):.2f} |")
    cr, cm = np.corrcoef(rule, truth)[0, 1], np.corrcoef(model, truth)[0, 1]
    rows += ["", f"Correlation with hidden knowledge: {cr:.2f} for the rules, **{cm:.2f} for the model**."]
    return rows


# ---------------------------------------------------------------- Quill with and without the model

class Tracker:
    """The new model following one simulated learner, answer by answer, as Tutor does in the app."""

    def __init__(self, nm, course, q_index):
        self.nm, self.c, self.q_index = nm, course, q_index
        self.st, self._m = nm.new_state(), None

    def observe(self, s, q, correct, gap, kind):
        self.nm.observe(self.st, s, correct, int(self.c.q_choices[q] > 0), gap, kind)
        self._m = None

    def mastery(self, skill):
        if self._m is None:
            self._m = self.nm.mastery(self.st)
        return float(self._m[skill])


def _policy_chunk(job):
    n, seed, model_path, use = job
    course = sim.load_course()
    world = sim.World.make(course, np.random.default_rng(7))
    nm, j = load_json(model_path) if model_path else (None, None)
    rng = np.random.default_rng(seed)
    rows = []
    for i in range(n):
        habit = int(rng.choice(len(stu.HABITS), p=stu.HABIT_SHARE))
        L = stu.make_learner(course, rng)
        lrng = np.random.default_rng([seed, i])
        tracker = Tracker(nm, course, None) if nm is not None else None
        factory = (lambda p: stu.ModelPolicy(tracker.mastery, **use)) if tracker else None
        p = stu.Pupil(course, world, L, lrng, True, habit=habit, policy_factory=factory, observer=tracker.observe if tracker else None)
        p.run()
        rows.append(summarise(p, course))
    return rows


def summarise(p, course):
    """Per topic with Quill: answers until its final was passed, finals, the first final passed, hidden knowledge at the finals."""
    lg, out = p.log, []
    truth = np.stack(lg.truth) if lg.truth else np.zeros((0, course.n_skills))
    first_at = {}
    for at, unit, ev, a, b in p.marks:
        if ev == "placed":
            first_at.setdefault(unit, at)
    finals = {}
    for at, unit, ev, a, b in p.marks:
        if ev == "final":
            finals.setdefault(unit, []).append((at, a))
    for unit, fs in finals.items():
        secs = course.section_skills[unit]
        passed_at = next((at for at, ok in fs if ok), None)
        t0 = first_at.get(unit, 0)
        k_first = float(truth[min(fs[0][0], len(truth) - 1)][secs].mean()) if len(truth) else np.nan
        out.append({"unit": unit, "finals": len(fs), "first": fs[0][1], "passed": passed_at is not None,
                    "answers": (passed_at - t0) if passed_at is not None else np.nan, "knowledge_first": k_first})
    held = sum(1 for m in p.marks if m[2] == "held")
    return {"topics": out, "quit": p.quit, "answers": len(lg.skill), "held": held,
            "units_passed": sum(1 for r in p.records.values() if r.passed)}


def policy_rows(new, n, workers):
    variants = [("Quill by the rules alone", None, {}),
                ("**Quill with the model (the app)**", new, {"review": False}),
                ("the same, and the model picks the reviews (off in the app)", new, {}),
                ("only: unasked skills placed by the model", new, {"review": False, "four": False, "final": False}),
                ("only: the review the model rates lowest", new, {"place": False, "four": False, "final": False}),
                ("only: a 4 waits for the model", new, {"place": False, "review": False, "final": False}),
                ("only: once more before an unlikely final", new, {"place": False, "review": False, "four": False})]
    rows = [f"## Quill with and without the model: {n} new learners, each studied every way from the same start", "",
            "Per topic studied with Quill. A final is Quill's last questions (one typed question per skill and one about all of them, "
            "70% to pass); the written exams of the topic come after it either way. Hidden knowledge is the mean chance on a fresh typed "
            "question of the topic's skills.", "",
            "| Quill | Topics | First final passed | Finals per topic | Answers until the final is passed | Hidden knowledge at the first final |",
            "| --- | --- | --- | --- | --- | --- |"]
    sizes = [n // workers + (1 if i < n % workers else 0) for i in range(workers)]
    seeds = [1000 + i for i in range(workers)]
    for name, path, use in variants:
        with mp.Pool(workers) as pool:
            res = sum(pool.map(_policy_chunk, [(k, s, path, {**{"place": True, "review": True, "four": True, "final": True}, **use})
                                              for k, s in zip(sizes, seeds)]), [])
        topics = [t for r in res for t in r["topics"]]
        first = np.mean([t["first"] for t in topics])
        finals = np.mean([t["finals"] for t in topics])
        answers = np.nanmean([t["answers"] for t in topics])
        know = np.nanmean([t["knowledge_first"] for t in topics])
        rows.append(f"| {name} | {len(topics)} | {first:.0%} | {finals:.2f} | {answers:.0f} | {know:.3f} |")
        print(rows[-1], flush=True)
    return rows


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("old")
    ap.add_argument("new")
    ap.add_argument("--data", default=os.path.join(sim.course_dir(), "sim_tutor.npz"))
    ap.add_argument("--learners", type=int, default=1200, help="new learners for the comparison of Quill with and without the model")
    ap.add_argument("--workers", type=int, default=4)
    ap.add_argument("--held-out", type=int, default=1500, help="how many of the held-out learners to follow")
    ap.add_argument("--no-policy", action="store_true", help="only compare the models")
    ap.add_argument("--out", default=os.path.join(HERE, "report-tutor.md"))
    a = ap.parse_args()
    from train_tutor import course_for_model
    course = course_for_model()
    rows = model_rows(a.old, a.new, a.data, course, a.held_out)
    text = "\n".join(rows)
    print(text, flush=True)
    unasked = unasked_rows(a.new, a.data, course, a.held_out)
    rows += ["", "## Skills the placement doesn't ask about", "",
             "After the placement, a skill it didn't ask about gets a level: one less than the lower neighbour by the rules, or where "
             "the new model puts it (2 from 60%, 1 from 35%, else 0). The learners' hidden knowledge of those skills:", "",
             "| Start level | By the rules | Hidden knowledge | By the model | Hidden knowledge |", "| --- | --- | --- | --- | --- |"] + unasked
    print("\n".join(unasked), flush=True)
    if not a.no_policy:
        rows += [""] + policy_rows(a.new, a.learners, a.workers)
    text = ("# Student model with Professor Quill\n\nWritten by `evaluate_tutor.py`. All learners are simulated (`simulate_tutor.py`); "
            "no model has seen the ones used here.\n\n" + "\n".join(rows) + "\n")
    with open(a.out, "w", encoding="utf-8") as f:
        f.write(text)
    print(f"wrote {a.out}")


if __name__ == "__main__":
    main()
