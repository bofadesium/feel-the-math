"""
Does the trained model actually help? Compares ways of choosing "smart practice" questions on simulated learners.

Each learner works through units 1 to 3 (ideas, hands-on steps, practice and quizzes), takes a two-day break, then
does one smart-practice session of N questions. Every policy starts from an exact copy of the same learner, so the
only difference is which questions it picks. Afterwards we read the learner's hidden knowledge: their true chance
of a right typed answer on every section of units 1 to 3, and their expected unit-test scores.

Policies:
  none          no practice session (the break only)
  random        a random section from the units started
  own-average   the section with the lowest share of right answers so far (no model)
  model-weakest the section the model rates lowest
  model-zone    the section whose model estimate is closest to a target (default 0.55), never one under 0.2
                (questions that are hard, but not out of reach), weighted to prefer weaker sections

  python3 evaluate_policy.py --learners 400 --questions 15
"""

from __future__ import annotations

import argparse
import copy
import os

import numpy as np

import simulate as sim
from model import load_json

HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_MODEL = os.path.join(HERE, "..", "..", "Assets", "FeelTheMath", "Resources", "StudentModel", "calc1-student-model.json")


class Tracker:
    """Follows one learner's answers: the model state and plain right / wrong counts."""

    def __init__(self, nm, course):
        self.nm, self.c = nm, course
        self.st = nm.new_state()
        self.right = np.zeros(course.n_skills)
        self.seen = np.zeros(course.n_skills)
        self.recent: list[int] = []

    def __call__(self, skill, q, correct, gap, kind):
        ch = int(self.c.q_choices[q] > 0)
        self.nm.observe(self.st, skill, correct, ch, gap, kind)
        self.right[skill] += correct
        self.seen[skill] += 1
        self.recent = (self.recent + [q])[-4:]


def pick_skill(policy, tracker: Tracker, candidates: list[int], rng, target: float, last_skills: list[int]) -> int:
    if policy == "random":
        return int(rng.choice(candidates))
    if policy == "own-average":
        rate = (tracker.right[candidates] + 0.5) / (tracker.seen[candidates] + 1)
        return candidates[int(np.argmin(rate + rng.uniform(0, 1e-3, len(candidates))))]
    m = tracker.nm.mastery(tracker.st)[candidates]
    # Don't hammer one section: the same section as the last two picks is penalised.
    penalty = np.array([0.25 * last_skills[-2:].count(s) for s in candidates])
    if policy == "model-weakest":
        return candidates[int(np.argmin(m + penalty))]
    if policy == "model-zone":
        score = np.abs(m - target) + 0.35 * m + penalty + np.where(m < 0.2, 1.0, 0.0)
        return candidates[int(np.argmin(score))]
    if policy == "model-ready":
        allm = tracker.nm.mastery(tracker.st)
        c = tracker.c
        value = []
        for s, ms in zip(candidates, m):
            unit, sec = int(c.skill_unit[s]), int(c.skill_section[s])
            pre = ([allm[s - 1]] if sec > 0 else []) + [float(np.mean(allm[c.section_skills[u]])) for u in sim.UNIT_PREREQS[unit]]
            ready = 0.35 + 0.65 * (float(np.mean(pre)) if pre else 1.0)
            value.append((1 - ms) * ready)
        return candidates[int(np.argmax(np.array(value) - penalty))]
    raise ValueError(policy)


def pick_question(course, skill: int, recent: list[int], rng) -> int:
    qs = course.pool[skill] + course.practice[skill]
    fresh = [q for q in qs if q not in recent] or qs
    return int(rng.choice(fresh))


def pass_chance(probs: np.ndarray, minimum: int = 8) -> float:
    """Chance of 80%+ on a unit test with one question per section (topped up to 8 by repeating sections)."""
    ps = list(probs)
    i = 0
    while len(ps) < minimum:
        ps.append(probs[i % len(probs)]); i += 1
    dist = np.zeros(len(ps) + 1); dist[0] = 1.0
    for p in ps:   # Poisson-binomial: the number right
        dist[1:] = dist[1:] * (1 - p) + dist[:-1] * p
        dist[0] *= (1 - p)
    need = int(np.ceil(sim.MASTERY * len(ps) - 1e-9))
    return float(dist[need:].sum())


def unit_pass(course, world, L, units) -> list[float]:
    probs = sim.true_skill_probs(course, world, L)
    return [pass_chance(probs[course.section_skills[u]]) for u in units]


def unit_scores(course, world, L, units) -> list[float]:
    probs = sim.true_skill_probs(course, world, L)
    return [float(np.mean(probs[course.section_skills[u]])) for u in units]


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--model", default=DEFAULT_MODEL)
    ap.add_argument("--learners", type=int, default=400)
    ap.add_argument("--questions", type=int, default=15)
    ap.add_argument("--target", type=float, default=0.55)
    ap.add_argument("--seed", type=int, default=99)
    ap.add_argument("--report", default=os.path.join(HERE, "policy-report.md"))
    a = ap.parse_args()

    course = sim.load_course()
    world = sim.World.make(course, np.random.default_rng(7))   # the same world the model was trained in
    nm, _ = load_json(a.model)
    rng = np.random.default_rng(a.seed)
    units = [1, 2, 3]
    policies = ["none", "random", "own-average", "model-weakest", "model-zone", "model-ready"]
    results = {p: {"mean": [], "weakest": [], "mastery": []} for p in policies}
    readiness_pred, readiness_true = [], []

    for i in range(a.learners):
        L = sim.make_learner(course, rng)
        tracker = Tracker(nm, course)
        s = sim.Session(course, world, L, rng, log_truth=False, observer=tracker)
        s.started_units = set(units)
        s.persistence = 1.0
        L.persistence = 1.0
        for u in units:
            s.work_through_unit(u)
        L.day += 2.0
        candidates = [k for u in units for k in course.section_skills[u]]
        seed = int(rng.integers(1 << 30))
        for p in policies:
            L2, t2 = copy.deepcopy(L), copy.deepcopy(tracker)
            r2 = np.random.default_rng(seed)
            s2 = sim.Session(course, world, L2, r2, log_truth=False, observer=t2)
            s2.session_length = 10 ** 9
            last: list[int] = []
            if p != "none":
                for _ in range(a.questions):
                    sk = pick_skill(p, t2, candidates, r2, a.target, last)
                    last.append(sk)
                    s2.answer(pick_question(course, sk, t2.recent, r2), sim.KIND_SMART)
            else:
                sim.forget(L2, 0.0)
            # Read the hidden truth right after the session (forgetting from the break applied).
            sim.forget(L2, L2.day - L2.last_day)
            L2.last_day = L2.day
            sc = unit_scores(course, world, L2, units)
            results[p]["mean"].append(np.mean(sc))
            results[p]["weakest"].append(min(sc))
            true_pass = unit_pass(course, world, L2, units)
            results[p]["mastery"].append(np.mean(true_pass))
            if p == "model-weakest":
                # "Ready for the unit test?": the model's pass chance against the hidden truth.
                m = t2.nm.mastery(t2.st)
                readiness_pred.extend(pass_chance(m[course.section_skills[u]]) for u in units)
                readiness_true.extend(true_pass)

    base = np.mean(results["none"]["mean"])
    rnd = np.array(results["random"]["mean"])
    lines = ["| Policy | Mean true score, units 1-3 | Gain over no practice | Gain vs random (paired) | Weakest unit | Chance to pass a unit test |",
             "| --- | --- | --- | --- | --- | --- |"]
    for p in policies:
        r = results[p]
        m = np.mean(r["mean"])
        se = np.std(r["mean"]) / np.sqrt(len(r["mean"]))
        diff = np.array(r["mean"]) - rnd
        dse = np.std(diff) / np.sqrt(len(diff))
        lines.append(f"| {p} | {m:.3f} ± {se:.3f} | {m - base:+.4f} | {np.mean(diff):+.4f} ± {dse:.4f} | {np.mean(r['weakest']):.3f} | {np.mean(r['mastery']):.1%} |")
    table = "\n".join(lines)
    rp, rt = np.array(readiness_pred), np.array(readiness_true)
    ready_line = (f"Predicting the chance of passing each unit test (80%) from the model's estimates: mean error "
                  f"{np.mean(np.abs(rp - rt)):.3f}, correlation {np.corrcoef(rp, rt)[0, 1]:.3f} with the hidden truth "
                  f"(mean predicted {rp.mean():.1%}, mean true {rt.mean():.1%}).")
    print(ready_line)
    print(table)
    gain = {p: np.mean(results[p]["mean"]) - base for p in policies}
    text = f"""# Smart practice: which questions to pick

Written by `evaluate_policy.py`. {a.learners} simulated learners each worked through units 1 to 3, took a two-day
break, then did one smart-practice session of {a.questions} questions. Each policy started from an exact copy of the
same learner. Scores are the learners' hidden true chance of a right typed answer, averaged over each unit's
sections (the expected unit-test score), right after the session.

{table}

{ready_line}

The model-zone policy gains {gain['model-zone'] / max(1e-9, gain['random']):.2f}x what random practice gains, and the
model-weakest policy {gain['model-weakest'] / max(1e-9, gain['random']):.2f}x. The app uses model-weakest (the
section the model rates lowest, never three times running): it does as well as any policy here and is the easiest
for a learner to understand ("your weakest section"). When that estimate is very low, the app shows the section's
idea again before the question.

**What this shows honestly:** in this simulator, *which* section you practise matters much less than practising at
all: every policy gains about the same, and the model's picks beat random by well under one point. The model's real
value here is the estimate itself: it knows what a learner knows about twice as accurately as their own running
average (see report.md), and it predicts the chance of passing a unit test closely enough to tell a learner whether
to take the test now or practise first. Real learners may differ from the simulator; logging real answers (which
the app now does on the device) is how to find out.
"""
    with open(a.report, "w", encoding="utf-8") as f:
        f.write(text)
    print(f"wrote {os.path.relpath(a.report)}")


if __name__ == "__main__":
    main()
