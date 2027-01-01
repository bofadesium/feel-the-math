"""
Simulated learners for Feel the Math's Calculus 1 course.

There is no log of real students using the app yet, so the student model is trained on learners simulated from
well-known findings in learning science, playing through the *real* course (data/course.json, exported from the C#
content by Tools~/CourseExport):

* Each learner has a hidden knowledge level k in [0, 1] for each of the 52 sections, plus a general ability,
  a learning rate, a forgetting rate and a slip rate (careless mistakes), all different per learner. Each also has
  uneven gaps: a per-section knack or handicap (about 1 section in 10 hides a misconception) and a per-section
  learning speed, so a learner can be strong overall and still stuck on one section.
* The chance of a right answer follows item response theory: it rises with k and ability and falls with the
  question's difficulty. Multiple choice can be guessed (1 in n); typed answers almost never can.
* Reading an idea, working an example, doing a hands-on 3D activity and getting feedback on an answer all raise k.
  How much depends on readiness: how well the learner knows the prerequisites (the section before, and the
  units this unit builds on). Learning also spills a little into nearby sections of the same unit.
* Between sessions, knowledge fades back toward what the learner knew before the course (forgetting curve).
* Learners follow the app's real flow: sections with practice, quizzes, unit tests with the 80% mastery gate,
  testing out of units they already know, review and retakes after a failed test, free "smart practice" on
  random started skills, the final exam, and dropping out.

Every answer the app would see is logged as one event: (skill, question, right or wrong, kind of question, days
since the last answer). The hidden truth (each learner's real chance of answering every skill) is logged alongside,
so the trained model can be checked against what the learner actually knows, not only against their answers.

Run:  python3 simulate.py            (48,000 learners on 4 processes, about 3 minutes; writes data/sim.npz, ~150 MB)
"""

from __future__ import annotations

import argparse
import json
import math
import os
from dataclasses import dataclass, field

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))

# Which units each unit builds on (AP Calculus AB order): derivatives need limits, integrals need derivatives, ...
UNIT_PREREQS = {1: [], 2: [1], 3: [2], 4: [2, 3], 5: [2, 3], 6: [1, 2, 3], 7: [3, 6], 8: [6]}
# Sections with a hands-on 3D activity in the app (unit, 0-based section): see Calc1CourseModules.Activities.
HANDS_ON = {(1, 0), (2, 0), (4, 1), (5, 2), (6, 1), (7, 1), (8, 5)}

# The course to simulate: Calculus 1 unless FTM_COURSE names another course of story mode (calc2, stats, ...), whose
# export is data/<id>/course.json. An environment variable, so that the worker processes get it too. For another course
# each unit builds on the one before, and no section counts as hands-on.
COURSE = os.environ.get("FTM_COURSE", "calc1")


def course_dir(course_id: str = COURSE) -> str:
    return os.path.join(HERE, "data") if course_id == "calc1" else os.path.join(HERE, "data", course_id)

KIND_PRACTICE, KIND_QUIZ, KIND_TEST, KIND_EXAM, KIND_SMART = 0, 1, 2, 3, 4
KIND_NAMES = ["practice", "quiz", "unit test", "exam", "smart practice"]

MASTERY = 0.8
EXAM_PER_UNIT = 3
TYPED_GUESS = 0.03
# Three rates set against real students' answers (real_data.py, report-real.md): with the first guesses, one answer said
# too little about the next (right after a wrong answer on the same skill: 0.55 simulated, 0.47 real; after a right one:
# 0.71 against 0.77). Learners' gaps on single skills are wider, careless slips rarer, and seeing the answer after a
# wrong try teaches no more than getting it right.
KNACK_SD = 1.2          # spread of the per-skill head start or handicap, in logits (was 0.7)
SLIP_BETA = (2, 60)     # careless mistakes per learner, mean 3% (was beta(2, 28), mean 7%)
WRONG_FEEDBACK = 0.10   # what the feedback after a wrong first answer teaches, as after a right one (was 0.18)


@dataclass
class Course:
    """The course as the simulator and the model see it: skills (sections, then one exam skill per unit) and questions."""

    skills: list[str]                       # skill keys, in model order
    skill_unit: np.ndarray                  # unit number of each skill
    skill_section: np.ndarray               # section index, -1 for an exam skill
    section_skills: dict[int, list[int]]    # unit -> skill indices of its sections
    exam_skill: dict[int, int]              # unit -> skill index of its exam questions
    questions: list[str]                    # question ids, in model order
    q_skill: np.ndarray
    q_choices: np.ndarray                   # 0 for typed
    practice: dict[int, list[int]]          # section skill -> practice question indices
    pool: dict[int, list[int]]              # section skill -> quiz/test pool question indices
    exam_pool: dict[int, list[int]]         # unit -> exam question indices
    quiz_after: dict[int, list[int]]
    titles: list[str]
    course_id: str = "calc1"
    units: list[int] = field(default_factory=lambda: list(range(1, 9)))
    prereqs: dict[int, list[int]] = field(default_factory=lambda: dict(UNIT_PREREQS))
    hands_on: set = field(default_factory=lambda: set(HANDS_ON))
    grade: int = 70                         # story mode's grade for the course's exams

    @property
    def n_skills(self) -> int:
        return len(self.skills)

    @property
    def n_section_skills(self) -> int:
        return sum(len(v) for v in self.section_skills.values())


def load_course(path: str | None = None) -> Course:
    path = path or os.path.join(course_dir(), "course.json")
    with open(path, encoding="utf-8") as f:
        c = json.load(f)
    skills, skill_unit, skill_section, titles = [], [], [], []
    section_skills, exam_skill = {}, {}
    questions, q_skill, q_choices = [], [], []
    practice, pool, exam_pool, quiz_after = {}, {}, {}, {}

    def add_q(q, s):
        questions.append(q["id"]); q_skill.append(s); q_choices.append(0 if q["typed"] else q["choices"])
        return len(questions) - 1

    for u in c["units"]:
        n = u["number"]
        quiz_after[n] = list(u["quizAfter"])
        section_skills[n] = []
        for s in u["sections"]:
            idx = len(skills)
            skills.append(s["key"]); skill_unit.append(n); skill_section.append(s["index"]); titles.append(s["title"])
            section_skills[n].append(idx)
    for u in c["units"]:   # exam skills after all section skills, so section skills are 0..51
        n = u["number"]
        idx = len(skills)
        skills.append(u["exam"]["key"]); skill_unit.append(n); skill_section.append(-1); titles.append(f"Unit {n} mixed review")
        exam_skill[n] = idx
    for u in c["units"]:
        n = u["number"]
        for s, idx in zip(u["sections"], section_skills[n]):
            practice[idx] = [add_q(q, idx) for q in s["practice"]]
            pool[idx] = [add_q(q, idx) for q in s["pool"]]
        exam_pool[n] = [add_q(q, exam_skill[n]) for q in u["exam"]["questions"]]
    units = sorted(section_skills)
    calc1 = c.get("id", "calc1") == "calc1"
    prereqs = UNIT_PREREQS if calc1 else {u: ([units[i - 1]] if i else []) for i, u in enumerate(units)}
    return Course(skills, np.array(skill_unit), np.array(skill_section), section_skills, exam_skill,
                  questions, np.array(q_skill), np.array(q_choices), practice, pool, exam_pool, quiz_after, titles,
                  c.get("id", "calc1"), units, prereqs, HANDS_ON if calc1 else set(), int(c.get("grade", 70)))


@dataclass
class World:
    """Fixed facts about the course content: how hard each skill and question really is."""

    skill_difficulty: np.ndarray
    q_difficulty: np.ndarray

    @staticmethod
    def make(course: Course, rng: np.random.Generator) -> "World":
        sd = rng.normal(0.0, 0.45, course.n_skills)
        # Later units are a little harder on average; the exam skills are harder still.
        sd += 0.06 * (course.skill_unit - np.mean(course.units))
        sd[course.skill_section < 0] += 0.35
        qd = sd[course.q_skill] + rng.normal(0.0, 0.35, len(course.questions)) + np.where(course.q_choices == 0, 0.3, 0.0)
        return World(sd, qd)


@dataclass
class Learner:
    ability: float
    learn_rate: float
    forget_rate: float      # per day
    slip: float
    prior: np.ndarray       # knowledge before the course, per section skill
    k: np.ndarray           # knowledge now, per section skill
    knack: np.ndarray       # per-section head start or handicap (a misconception, a gap), in logits
    learn_mult: np.ndarray  # per-section learning speed multiplier
    persistence: float      # chance of coming back for another session
    day: float = 0.0
    last_day: float = 0.0


def make_learner(course: Course, rng: np.random.Generator) -> Learner:
    n = course.n_section_skills
    background = rng.beta(1.3, 2.2)                      # how much calculus they have seen before
    unit_of = course.skill_unit[:n]
    seen_before = background * np.clip(1.15 - 0.16 * unit_of, 0.05, 1.0)
    prior = np.clip(rng.normal(seen_before, 0.12), 0.0, 0.95)
    return Learner(
        ability=float(rng.normal(0, 1)),
        learn_rate=float(np.exp(rng.normal(math.log(0.42), 0.4))),
        forget_rate=float(np.exp(rng.normal(math.log(0.04), 0.6))),
        slip=float(rng.beta(*SLIP_BETA)),
        prior=prior.copy(),
        k=prior.copy(),
        # Real learners have uneven gaps: some sections click, some hide a misconception.
        knack=rng.normal(0.0, KNACK_SD, n) - 1.0 * (rng.random(n) < 0.1),
        learn_mult=np.exp(rng.normal(0.0, 0.4, n)),
        persistence=float(rng.beta(14, 1.2)),
    )


def section_of_exam(course: Course, skill: int) -> list[int]:
    return course.section_skills[int(course.skill_unit[skill])]


def knack(course: Course, L: Learner, skill: int) -> float:
    if skill < course.n_section_skills:
        return float(L.knack[skill])
    return float(np.mean(L.knack[section_of_exam(course, skill)]))


def knowledge(course: Course, L: Learner, skill: int) -> float:
    """Hidden knowledge of any skill. An exam skill is the mean of its unit's sections, a little lower (mixed questions)."""
    if skill < course.n_section_skills:
        return float(L.k[skill])
    return float(np.mean(L.k[section_of_exam(course, skill)])) * 0.95


def p_correct(course: Course, world: World, L: Learner, q: int) -> float:
    s = int(course.q_skill[q])
    k = knowledge(course, L, s)
    n = int(course.q_choices[q])
    guess = 1.0 / n if n > 0 else TYPED_GUESS
    skill_term = 1.0 / (1.0 + math.exp(-(5.0 * (k - 0.5) + 0.7 * L.ability + knack(course, L, s) - world.q_difficulty[q])))
    return guess + (1.0 - guess - L.slip) * skill_term


def true_skill_probs(course: Course, world: World, L: Learner) -> np.ndarray:
    """The learner's real chance of answering a typed question of average difficulty, for every skill (vectorised)."""
    n = course.n_section_skills
    k = np.empty(course.n_skills)
    kn = np.empty(course.n_skills)
    k[:n] = L.k
    kn[:n] = L.knack
    for u, e in course.exam_skill.items():   # an exam skill: its unit's sections, a little lower (mixed questions)
        secs = course.section_skills[u]
        k[e] = float(np.mean(L.k[secs])) * 0.95
        kn[e] = float(np.mean(L.knack[secs]))
    d = world.skill_difficulty + 0.3
    z = 5.0 * (k - 0.5) + 0.7 * L.ability + kn - d
    return (TYPED_GUESS + (1 - TYPED_GUESS - L.slip) / (1 + np.exp(-z))).astype(np.float32)


def true_skill_probs_loop(course: Course, world: World, L: Learner) -> np.ndarray:
    """The same, one skill at a time (kept to check the vectorised version)."""
    out = np.empty(course.n_skills, dtype=np.float32)
    for s in range(course.n_skills):
        k = knowledge(course, L, s)
        d = world.skill_difficulty[s] + 0.3
        out[s] = TYPED_GUESS + (1 - TYPED_GUESS - L.slip) / (1 + math.exp(-(5.0 * (k - 0.5) + 0.7 * L.ability + knack(course, L, s) - d)))
    return out


def readiness(course: Course, L: Learner, skill: int) -> float:
    unit = int(course.skill_unit[skill])
    sec = int(course.skill_section[skill])
    parts = []
    if sec > 0:
        parts.append(L.k[skill - 1])
    for pu in course.prereqs[unit]:
        parts.append(float(np.mean(L.k[course.section_skills[pu]])))
    if not parts:
        return 1.0
    return 0.35 + 0.65 * float(np.mean(parts))


def learn(course: Course, L: Learner, skill: int, amount: float) -> None:
    """Raise knowledge of a section skill (an exam skill spreads over its unit), with a little transfer to neighbours."""
    if skill >= course.n_section_skills:
        for s in section_of_exam(course, skill):
            learn(course, L, s, amount / 3)
        return
    gain = L.learn_rate * L.learn_mult[skill] * readiness(course, L, skill) * amount
    L.k[skill] += gain * (1.0 - L.k[skill])
    for s in course.section_skills[int(course.skill_unit[skill])]:
        if s != skill and abs(s - skill) == 1:
            L.k[s] += 0.15 * gain * (1.0 - L.k[s])


def forget(L: Learner, days: float) -> None:
    if days <= 0:
        return
    # Firmer knowledge fades more slowly.
    rate = L.forget_rate * days * (1.0 - 0.6 * L.k)
    L.k = L.prior + (L.k - L.prior) * np.exp(-rate)


@dataclass
class Log:
    skill: list[int] = field(default_factory=list)
    question: list[int] = field(default_factory=list)
    correct: list[int] = field(default_factory=list)
    kind: list[int] = field(default_factory=list)
    gap: list[float] = field(default_factory=list)      # days since the previous answer
    truth: list[np.ndarray] = field(default_factory=list)   # true per-skill probabilities just before this answer
    p_true: list[float] = field(default_factory=list)       # true chance of this exact answer being right


class Session:
    """One learner going through the app. Every graded first answer is logged, as the app does."""

    def __init__(self, course: Course, world: World, L: Learner, rng: np.random.Generator, log_truth: bool, observer=None):
        self.c, self.w, self.L, self.rng, self.log_truth = course, world, L, rng, log_truth
        self.observer = observer   # called with (skill, question, correct, gap_days, kind) after every logged answer
        self.log = Log()
        self.events_this_session = 0
        self.session_length = self._session_length()
        self.quit = False
        self.mastered: set[int] = set()

    def _session_length(self) -> int:
        return int(self.rng.integers(15, 60))

    def _tick_time(self) -> None:
        self.L.day += self.rng.exponential(1.5 / (24 * 60))   # ~1.5 minutes per answer
        self.events_this_session += 1
        if self.events_this_session >= self.session_length:
            if self.rng.random() > self.L.persistence:
                self.quit = True
                return
            self.L.day += float(self.rng.exponential(1.8)) + 0.3
            self.events_this_session = 0
            self.session_length = self._session_length()

    def answer(self, q: int, kind: int, feedback: float = 1.0) -> bool:
        """The learner answers question q; it is logged; feedback teaches."""
        L = self.L
        forget(L, L.day - L.last_day)
        gap = L.day - L.last_day if self.log.skill else 0.0
        L.last_day = L.day
        p = p_correct(self.c, self.w, L, q)
        ok = bool(self.rng.random() < p)
        s = int(self.c.q_skill[q])
        lg = self.log
        lg.skill.append(s); lg.question.append(q); lg.correct.append(int(ok)); lg.kind.append(kind); lg.gap.append(gap); lg.p_true.append(p)
        if self.log_truth:
            lg.truth.append(true_skill_probs(self.c, self.w, L))
        if self.observer is not None:
            self.observer(s, q, int(ok), gap, kind)
        # Seeing the right answer and the reason teaches.
        learn(self.c, L, s, feedback * (WRONG_FEEDBACK if not ok else 0.10))
        self._tick_time()
        return ok

    def study(self, skill: int, hands_on: bool) -> None:
        """Read the idea and the worked example (and do the hands-on 3D step if the section has one)."""
        learn(self.c, self.L, skill, 0.9 + (0.4 if hands_on else 0.0))
        self.L.day += self.rng.exponential(3.0 / (24 * 60))

    def practice_until_right(self, q: int) -> None:
        """Practice must be answered right to go on. Only the first try is logged; later tries still teach."""
        ok = self.answer(q, KIND_PRACTICE)
        tries = 1
        while not ok and tries < 6:
            tries += 1
            # A hint after a wrong try, the answer after three.
            p = p_correct(self.c, self.w, self.L, q) + (0.5 if tries > 3 else 0.15)
            ok = self.rng.random() < p
            learn(self.c, self.L, int(self.c.q_skill[q]), 0.1)

    def draw(self, sections: list[int], minimum: int) -> list[int]:
        picked = [int(self.rng.choice(self.c.pool[s])) for s in sections]
        spare = [q for s in sections for q in self.c.pool[s] if q not in picked]
        self.rng.shuffle(spare)
        for q in spare:
            if len(picked) >= minimum:
                break
            picked.append(q)
        return picked

    def scored(self, qs: list[int], kind: int) -> float:
        right = 0
        for q in qs:
            if self.quit:
                break
            right += self.answer(q, kind)
        return right / max(1, len(qs))

    def smart_practice(self, n: int) -> None:
        """Free practice on random skills the learner has started: exploration data for the model."""
        started = [s for u in self.c.units if self._started(u) for s in self.c.section_skills[u]]
        if not started:
            return
        for _ in range(n):
            if self.quit:
                return
            s = int(self.rng.choice(started))
            qs = self.c.pool[s] + self.c.practice[s]
            self.answer(int(self.rng.choice(qs)), KIND_SMART)

    def _started(self, unit: int) -> bool:
        return unit in self.started_units

    def run(self) -> Log:
        c, rng = self.c, self.rng
        self.started_units: set[int] = set()
        for unit in self.c.units:
            if self.quit:
                break
            self.started_units.add(unit)
            secs = c.section_skills[unit]
            # Learners who already know a unit often press "Test" to test out of it.
            known = float(np.mean(self.L.k[secs]))
            tested_out = False
            if known > 0.6 and rng.random() < 0.65:
                score = self.scored(self.draw(secs, 8), KIND_TEST)
                tested_out = score >= MASTERY
            if not tested_out and not self.quit:
                self.work_through_unit(unit)
            # Retake the unit test until mastered (review between attempts), or give up.
            attempts = 0
            while unit not in self.mastered and not self.quit:
                if tested_out:
                    self.mastered.add(unit)
                    break
                score = self.scored(self.draw(secs, 8), KIND_TEST)
                attempts += 1
                if score >= MASTERY:
                    self.mastered.add(unit)
                    break
                if attempts >= 6 or rng.random() > self.L.persistence:
                    self.quit = True
                    break
                self.review(unit)
            if rng.random() < 0.35 and not self.quit:
                self.smart_practice(int(rng.integers(4, 12)))
        if len(self.mastered) == len(self.c.units) and not self.quit:
            for _ in range(3):
                qs = [q for u in c.units for q in rng.permutation(c.exam_pool[u])[:EXAM_PER_UNIT]]
                if self.scored(qs, KIND_EXAM) >= 0.7 or self.quit:
                    break
                self.smart_practice(int(rng.integers(8, 20)))
        return self.log

    def work_through_unit(self, unit: int) -> None:
        c = self.c
        secs = c.section_skills[unit]
        quizzes = c.quiz_after[unit]
        first = 0
        for i, s in enumerate(secs):
            if self.quit:
                return
            self.study(s, (unit, i) in self.c.hands_on)
            for q in c.practice[s]:
                self.practice_until_right(q)
            if i in quizzes:
                self.scored(self.draw(secs[first:i + 1], 3), KIND_QUIZ)
                first = i + 1

    def review(self, unit: int) -> None:
        """After a failed unit test: re-read the weakest-feeling sections and practice them, or do smart practice."""
        c, rng = self.c, self.rng
        secs = c.section_skills[unit]
        if rng.random() < 0.5:
            # Learners sense roughly which sections they are weak in.
            noisy = self.L.k[secs] + rng.normal(0, 0.15, len(secs))
            for j in np.argsort(noisy)[: int(rng.integers(1, 4))]:
                s = secs[int(j)]
                self.study(s, False)
                for q in c.practice[s]:
                    if not self.quit:
                        self.practice_until_right(q)
        else:
            self.smart_practice(int(rng.integers(4, 10)))


def simulate(course: Course, world: World, n: int, seed: int, log_truth: bool):
    rng = np.random.default_rng(seed)
    logs, learners = [], []
    for _ in range(n):
        L = make_learner(course, rng)
        lg = Session(course, world, L, rng, log_truth).run()
        if len(lg.skill) >= 2:
            logs.append(lg)
            learners.append(L)
    return logs, learners


def pack(logs: list[Log], with_truth: bool, n_skills: int) -> dict[str, np.ndarray]:
    lengths = np.array([len(l.skill) for l in logs], dtype=np.int32)
    out = {
        "lengths": lengths,
        "skill": np.concatenate([l.skill for l in logs]).astype(np.int16),
        "question": np.concatenate([l.question for l in logs]).astype(np.int16),
        "correct": np.concatenate([l.correct for l in logs]).astype(np.int8),
        "kind": np.concatenate([l.kind for l in logs]).astype(np.int8),
        "gap": np.concatenate([l.gap for l in logs]).astype(np.float32),
        "p_true": np.concatenate([l.p_true for l in logs]).astype(np.float32),
    }
    if with_truth:
        out["truth"] = np.concatenate([np.stack(l.truth) for l in logs]).astype(np.float16)
    return out


def _chunk(job):
    """One worker's share of the learners (multiprocessing)."""
    n, world_seed, seed, with_truth = job
    course = load_course()
    world = World.make(course, np.random.default_rng(world_seed))
    logs, _ = simulate(course, world, n, seed, log_truth=with_truth)
    return pack(logs, with_truth, course.n_skills)


def concat(packs: list[dict]) -> dict:
    return {k: np.concatenate([p[k] for p in packs]) for k in packs[0]}


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--students", type=int, default=48000)
    ap.add_argument("--workers", type=int, default=min(4, os.cpu_count() or 1),
                    help="processes to simulate in; the learners depend on this number (the shipped model used 4)")
    ap.add_argument("--train-truth", action=argparse.BooleanOptionalAction, default=True,
                    help="also log the training learners' hidden knowledge, for train.py --truth-weight (about 120 bytes per answer)")
    ap.add_argument("--truth-students", type=int, default=600, help="extra held-out learners logged with their hidden knowledge")
    ap.add_argument("--seed", type=int, default=7)
    ap.add_argument("--out", default=os.path.join(course_dir(), "sim.npz"))
    a = ap.parse_args()

    course = load_course()
    world = World.make(course, np.random.default_rng(a.seed))
    if a.workers > 1:
        import multiprocessing as mp
        seeds = np.random.SeedSequence(a.seed + 1).spawn(a.workers)
        sizes = [a.students // a.workers + (1 if i < a.students % a.workers else 0) for i in range(a.workers)]
        with mp.Pool(a.workers) as pool:
            data = concat(pool.map(_chunk, [(n, a.seed, sd, a.train_truth) for n, sd in zip(sizes, seeds)]))
        n_logs = len(data["lengths"])
    else:
        logs, _ = simulate(course, world, a.students, a.seed + 1, log_truth=a.train_truth)
        data = pack(logs, a.train_truth, course.n_skills)
        n_logs = len(logs)
    # The held-out learners with hidden knowledge are always the same ones (same seed), so models trained on
    # different amounts of data are compared on the same learners.
    truth_logs, _ = simulate(course, world, a.truth_students, a.seed + 2, log_truth=True)
    truth = {f"truth_{k}": v for k, v in pack(truth_logs, True, course.n_skills).items()}
    os.makedirs(os.path.dirname(a.out), exist_ok=True)
    np.savez_compressed(a.out, **data, **truth, skill_difficulty=world.skill_difficulty, q_difficulty=world.q_difficulty)

    ev = data["lengths"].sum()
    kinds = np.bincount(data["kind"], minlength=5)
    print(f"{n_logs} learners, {ev} answers (median {int(np.median(data['lengths']))} per learner), "
          f"{data['correct'].mean():.1%} right.")
    print("  by kind: " + ", ".join(f"{KIND_NAMES[i]} {kinds[i]}" for i in range(5)))
    print(f"  plus {len(truth_logs)} held-out learners with hidden knowledge logged ({truth['truth_lengths'].sum()} answers).")


if __name__ == "__main__":
    main()
