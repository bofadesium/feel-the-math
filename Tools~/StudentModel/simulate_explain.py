"""
The simulated learners of simulate.py, most of whom also teach concepts to the class ("Teach the class" in the app).

What happens in front of the class follows the app (Learning/Explanation.cs), and is logged the way the app records it:

* For each of the four key ideas of a concept the learner either has it, or not. The chance follows their hidden
  knowledge of that section, like the chance of solving a typed question, with a talent for explaining of their own:
  some can solve it but not say it, and the other way round. Someone without an idea may hold a misunderstanding.
* They say only part of what they know unasked. The small model that listens misses some of what is said and now and
  then hears something nobody said: its rates are measured by Tools~/ExplainModel/train.py (data/rates.json there).
  It follows some learners better than others, and some of their ideas better than others, however often they say them.
* An idea that comes across is a right answer, a misunderstanding a wrong one. A student asks about each gap. The first
  answer to that counts, right or wrong; so does giving up, or going back to the source first (wrong). A misunderstanding
  is put right by the idea behind it, or by saying that it isn't so; then a student may still ask about that idea.
* Whoever doesn't have the idea mostly goes back to the source. They can nearly always repeat it right after reading it,
  but their hidden knowledge rises only a little. Coming across on a later try is logged as "explanation again".
* Instead of speaking or typing, some put the explanation together from ready sentences: logged like multiple choice.

Learners differ in when they explain: never, after a unit, in the middle of one, or before anything else, which is what
happens when somebody opens the lesson first. Some teach the same thing again straight away.

Run:  python simulate_explain.py            (48,000 learners on 4 processes, about 15 minutes; writes data/sim_explain.npz)
"""

from __future__ import annotations

import argparse
import json
import math
import os
import sys

import numpy as np

import simulate as sim

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(1, os.path.join(HERE, "..", "ExplainModel"))
from concepts import CONCEPTS  # noqa: E402

KIND_EXPLAIN, KIND_EXPLAIN_AGAIN = 5, 6
KIND_NAMES = sim.KIND_NAMES + ["explanation", "explanation again"]
HABITS = ["never explains", "after a unit", "in the middle of a unit", "starts with it"]
HABIT_SHARE = [0.25, 0.32, 0.13, 0.30]


def load_course() -> sim.Course:
    """
    The course, with an extra "question" after the real ones for every idea and misunderstanding. The model gets no
    weights for these; they are there so that its test sequence names them the way the app does.
    """
    c = sim.load_course()
    c.n_real = len(c.questions)
    c.ideas, c.wrong, c.fix = {}, {}, {}   # skill -> questions; misunderstanding -> the idea that puts it right
    q_skill, q_choices = list(c.q_skill), list(c.q_choices)
    for concept in CONCEPTS:
        skill = c.skills.index(concept["skill"])
        by_id = {}
        for kind, into in (("ideas", c.ideas), ("wrong", c.wrong)):
            into[skill] = []
            for p in concept[kind]:
                by_id[p["id"]] = len(c.questions)
                into[skill].append(len(c.questions))
                c.questions.append(f"explain.{concept['id']}.{p['id']}")
                q_skill.append(skill)
                q_choices.append(0)
        for p in concept["wrong"]:
            c.fix[by_id[p["id"]]] = by_id[p["fix"]]
    c.q_skill, c.q_choices = np.array(q_skill), np.array(q_choices)
    return c


def make_world(course: sim.Course, seed: int) -> sim.World:
    """The real questions are exactly as hard as in simulate.py. An idea is about as hard to say as a typed question to solve."""
    world = sim.World.make(sim.load_course(), np.random.default_rng(seed))
    extra = np.random.default_rng(seed + 100)
    more = [world.skill_difficulty[s] + 0.3 + extra.normal(0.0, 0.35) for s in course.q_skill[course.n_real:]]
    world.q_difficulty = np.concatenate([world.q_difficulty, more])
    return world


class Talk:
    """
    The rules of Learning/Explanation.cs: what was heard in front of the class becomes answers for the student model and
    the next gap to ask about. Ideas and misunderstandings are question numbers; `answers` holds (question, right, kind).
    """

    MAX_TRIES = 3   # answers in a row that the class can't follow, before it moves on

    def __init__(self, ideas: list[int], wrong: list[int], fix: dict[int, int]):
        self.ideas, self.wrong, self.fix = ideas, wrong, fix
        self.open, self.mixups = set(ideas), set()   # not said yet; said, and not put right yet
        self.passed, self.graded = set(), set()      # the class has moved on; had a first answer
        self.only_named = set()                      # misunderstandings put right in the same breath
        self.read, self.just_read = set(), False     # went back to the source for these; and hasn't answered since
        self.tries = 0
        self.asked, self.answers = None, []

    def grade(self, q: int, right: bool, kind: int = KIND_EXPLAIN) -> None:
        if q not in self.graded:
            self.graded.add(q)
            self.answers.append((q, right, kind))

    def next_gap(self) -> None:
        """The biggest gap first: something wrong comes before something missing."""
        self.just_read = False
        self.tries = 0
        self.asked = next((q for q in self.wrong + self.ideas if (q in self.mixups or q in self.open) and q not in self.passed), None)

    def put_right(self, q: int, heard: set[int], picked: bool) -> bool:
        """They said what is true instead of the misunderstanding, whether or not they named that too (or picked its sentence)."""
        return self.fix[q] in heard and not (picked and q in heard)

    def finish(self, heard: set[int], picked: bool = False) -> None:
        """The first explanation, in their own words or picked from the ready sentences."""
        for q in self.ideas + self.wrong:
            if q in heard and q in self.fix:
                self.mixups.add(q)
                if self.put_right(q, heard, picked):   # a student asks, and the answer counts
                    self.only_named.add(q)
                else:
                    self.grade(q, False)
            elif q in heard:
                self.open.remove(q)
                self.grade(q, True)
        self.next_gap()

    def reply(self, heard: set[int], picked: bool = False, denied: bool = False) -> bool:
        """An answer to the question about the gap; `denied`: it says that the misunderstanding isn't so. Returns whether that closed it."""
        asked, just_read, slipped = self.asked, self.just_read, False
        self.just_read = False
        self.tries += 1
        for q in self.ideas + self.wrong:
            if q == asked:
                continue
            if q in self.passed and q in self.mixups and self.put_right(q, heard, picked):   # later than asked, but still
                self.mixups.remove(q)
                self.answers.append((q, True, KIND_EXPLAIN_AGAIN))
            elif q in self.fix and q in heard and q not in self.mixups and not self.put_right(q, heard, picked):
                self.mixups.add(q)
                self.passed.discard(q)
                self.graded.discard(q)
                self.grade(q, False)
                slipped = True
            elif q in self.open and q in heard:
                self.open.remove(q)
                if q in self.graded:
                    self.answers.append((q, True, KIND_EXPLAIN_AGAIN))
                else:   # the source for a misunderstanding has just told them the idea behind it
                    self.grade(q, True, KIND_EXPLAIN_AGAIN if asked in self.read and q == self.fix.get(asked) else KIND_EXPLAIN)
        right = denied or self.put_right(asked, heard, picked) if asked in self.fix else asked in heard
        if right:
            (self.mixups if asked in self.fix else self.open).remove(asked)
        # The first answer counts, right or wrong. After that, closing the gap counts, and not managing it right after reading.
        if asked not in self.graded:
            self.grade(asked, right)
        elif right or just_read:
            self.answers.append((asked, right, KIND_EXPLAIN_AGAIN))
        if not right and self.tries >= self.MAX_TRIES:
            self.passed.add(asked)
        if right or slipped or asked in self.passed:
            self.next_gap()
        return right

    def review(self) -> None:
        """Back to the source. An idea they hadn't tried to explain yet counts as not known."""
        self.tries = 0
        if self.asked is not None:
            self.grade(self.asked, False)
            self.read.add(self.asked)
            self.just_read = True

    def end(self) -> None:
        """The learner stops here. What a student is asking about counts as not known; a misunderstanding they only named, to say what is true instead, is none."""
        self.mixups -= self.only_named - self.graded
        if self.asked is not None and (self.asked in self.mixups or self.asked not in self.fix):
            self.grade(self.asked, False)


class Teacher(sim.Session):
    """A learner who also explains concepts to the class."""

    def __init__(self, *args, rates: dict, habit: int, **kwargs):
        super().__init__(*args, **kwargs)
        rng, n = self.rng, self.c.n_section_skills
        self.rates, self.habit = rates, habit
        self.words = rng.normal(0.0, 0.4) + rng.normal(0.0, 0.5, n)   # better or worse at saying it than at solving it
        self.talks = rng.beta(6, 4)                                   # how much of what they know they say unasked
        self.clear = rng.normal(0.0, 0.6) + rng.normal(0.0, 0.8, len(self.c.questions) - self.c.n_real)   # how well their wording of each idea is understood
        self.cards = rng.random() < 0.35                              # uses the ready sentences
        self.takes_all = rng.random() < 0.12                          # ... and simply picks nearly all of them
        self.card_answers: set[int] = set()
        self.logged_day = 0.0
        self.marks: list[tuple] = []

    # ---------------------------------------------------------------- the log

    def answer(self, q: int, kind: int, feedback: float = 1.0) -> bool:
        self.logged_day = self.L.day
        return super().answer(q, kind, feedback)

    def record(self, talk: Talk) -> None:
        """The new answers for the student model, as Tutor.RecordExplanation makes them."""
        L, lg = self.L, self.log
        for q, ok, kind in talk.answers:
            if self.cards:
                self.card_answers.add(len(lg.skill))
            lg.gap.append(L.day - self.logged_day if lg.skill else 0.0)
            self.logged_day = L.day
            lg.skill.append(int(self.c.q_skill[q])); lg.question.append(q); lg.correct.append(int(ok)); lg.kind.append(kind)
            lg.p_true.append(float(ok))   # not used: these answers teach the model only through the hidden knowledge
            if self.log_truth:
                lg.truth.append(sim.true_skill_probs(self.c, self.w, L))
        talk.answers.clear()

    def minutes(self, m: float) -> None:
        """Time passes; what is known fades as usual (hardly, within an explanation)."""
        self.L.day += self.rng.exponential(m / (24 * 60))
        self.fade()

    def fade(self) -> None:
        sim.forget(self.L, self.L.day - self.L.last_day)
        self.L.last_day = self.L.day

    # ---------------------------------------------------------------- explaining

    def follows(self, rate: float, q: int) -> float:
        """The chance that the listener hears this idea when this learner says it. Over all learners and ideas it is `rate`."""
        z = math.log(rate / (1.0 - rate)) * math.sqrt(1.0 + math.pi / 8.0) + self.clear[q - self.c.n_real]
        return 1.0 / (1.0 + math.exp(-z))

    def knows(self, q: int) -> float:
        """Chance that the learner can put this idea into words."""
        L, s = self.L, int(self.c.q_skill[q])
        z = 5.0 * (L.k[s] - 0.5) + 0.7 * L.ability + L.knack[s] + self.words[s] - self.w.q_difficulty[q]
        return (1.0 - L.slip) / (1.0 + math.exp(-z))

    def explain(self, skill: int, has: dict | None = None) -> dict:
        """
        One visit to the class. `has` says which ideas the learner has in mind when they teach the same concept again
        straight away. Returns what they have in mind at the end.
        """
        c, cards = self.c, self.cards
        ideas, wrong, fix = c.ideas[skill], c.wrong[skill], c.fix
        hit = lambda p: self.rng.random() < p
        self.fade()
        if has is None:
            has = {q: hit(self.knows(q)) for q in ideas}
        holds = {m: not has[fix[m]] and hit(0.4) for m in wrong}
        picks_wrong = lambda m: 0.8 if self.takes_all else 0.04 if has[fix[m]] else 0.25   # a ready sentence that sounds right

        # The first explanation: part of what they know, and of what they have wrong.
        self.minutes(2.0)
        if cards:
            heard = {q for q in ideas if hit(0.88 if has[q] else 0.9 if self.takes_all else 0.3)}
            heard |= {m for m in wrong if hit(0.6 if holds[m] else picks_wrong(m))}
        else:
            r = self.rates["explanation"]
            heard = {q for q in ideas if hit(self.follows(r["idea"], q) if has[q] and hit(self.talks) else r["idea imagined"])}
            heard |= {m for m in wrong if hit(self.follows(r["mistake"], m) if holds[m] and hit(0.6) else r["mistake imagined"])}
        talk = Talk(ideas, wrong, fix)
        talk.finish(heard, cards)
        self.record(talk)
        own, slips = len(ideas) - len(talk.open), len(talk.mixups)
        sim.learn(c, self.L, skill, 0.06)   # putting it into words teaches a little

        r, before, tries = self.rates["answer"], None, 0
        for turn in range(16):
            asked = talk.asked
            if asked is None:
                break
            tries = tries + 1 if asked == before else 0
            before, idea = asked, fix.get(asked, asked)   # for a misunderstanding: what is true instead
            if hit(0.15 if tries else 0.05) or turn == 15:   # "End here"
                talk.end()
                self.record(talk)
                break
            if hit(0.07 if has[idea] else 0.75 if tries else 0.6):   # back to the source
                talk.review()
                self.record(talk)
                self.minutes(1.5)
                sim.learn(c, self.L, skill, 0.3)
                has[idea] = has[idea] or hit(0.85)
                for m in wrong:
                    holds[m] = holds[m] and (fix[m] != idea or hit(0.15))
            self.minutes(1.0)
            heard, denied = set(), False
            for q in ideas:
                said = has[q] and hit(0.95 if q == idea else 0.12)
                if cards:
                    heard |= {q} if said or hit(0.9 if self.takes_all else 0.3 if q == idea else 0.03) else set()
                elif q == idea and asked in fix:
                    denied = hit(self.follows(r["correction"], q) if said else r["correction imagined"])
                    heard |= {q} if denied and hit(r["idea in a correction"]) else set()
                elif hit(self.follows(r["idea"], q) if said else r["idea imagined"] if q == idea else r["other idea imagined"]):
                    heard.add(q)
            for m in wrong:
                said = holds[m] and hit(0.5 if fix[m] == idea else 0.1)
                if cards:
                    heard |= {m} if said or hit(0.5 * picks_wrong(m)) else set()
                elif hit(self.follows(r["mistake"], m) if said else r["mistake imagined"]):
                    heard.add(m)
            talk.reply(heard, cards, denied)
            self.record(talk)
            sim.learn(c, self.L, skill, 0.06)
        truth = sim.true_skill_probs(c, self.w, self.L)[skill]
        self.marks.append((len(self.log.skill), skill, int(cards), own, slips, int(not talk.open and not talk.mixups), float(truth)))
        return has

    def teach(self, skill: int) -> None:
        """Explains a concept, perhaps more than once in a row, as one stretch of a session."""
        has = self.explain(skill)
        for _ in range(3):
            if self.rng.random() > 0.2:
                break
            self.minutes(1.0)
            has = self.explain(skill, has)
        for _ in range(4):
            if not self.quit:
                self._tick_time()

    # ---------------------------------------------------------------- when they do it

    def run(self) -> sim.Log:
        if self.habit == 3:
            concepts = list(self.c.ideas)
            for skill in self.rng.permutation(concepts)[: int(self.rng.integers(1, 5))]:
                if not self.quit:
                    self.teach(int(skill))
            if self.rng.random() < 0.5:   # and that was it
                return self.log
        return super().run()

    def work_through_unit(self, unit: int) -> None:
        """The flow of simulate.py; whoever explains in the middle of a unit does it right after the section."""
        c, rng = self.c, self.rng
        secs, first = c.section_skills[unit], 0
        for i, s in enumerate(secs):
            if self.quit:
                return
            self.study(s, (unit, i) in self.c.hands_on)
            for q in c.practice[s]:
                self.practice_until_right(q)
            if self.habit == 2 and s in c.ideas and not self.quit and rng.random() < 0.7:
                self.teach(s)
            if i in c.quiz_after[unit]:
                self.scored(self.draw(secs[first:i + 1], 3), sim.KIND_QUIZ)
                first = i + 1
        if self.habit in (1, 3):
            for s in c.ideas:
                at = int(c.skill_unit[s])
                if not self.quit and rng.random() < (0.6 if at == unit else 0.06 if at < unit else 0.0):
                    self.teach(s)


def make_learner(course: sim.Course, rng: np.random.Generator, habit: int) -> sim.Learner:
    """Whoever starts by teaching has often had calculus before, anywhere from a little to a lot."""
    L = sim.make_learner(course, rng)
    if habit == 3 and rng.random() < 0.7:
        n = course.n_section_skills
        seen = rng.beta(2.0, 1.3) * np.clip(1.1 - 0.05 * course.skill_unit[:n], 0.05, 1.0)
        L.prior = np.clip(rng.normal(seen, 0.13), 0.0, 0.95)
        L.k = L.prior.copy()
    return L


MARKS = ["learner", "at", "skill", "cards", "own", "slips", "closed", "truth"]


def checker_rates() -> dict:
    """How often the checker hears what was said, and what wasn't, in a whole explanation and in a short answer."""
    with open(os.path.join(HERE, "..", "ExplainModel", "data", "rates.json"), encoding="utf-8") as f:
        return json.load(f)


def _chunk(job):
    n, world_seed, seed, with_truth, rates = job
    course = load_course()
    world = make_world(course, world_seed)
    rng = np.random.default_rng(seed)
    logs, marks, habits, choice = [], [], [], []
    for _ in range(n):
        habit = int(rng.choice(len(HABITS), p=HABIT_SHARE))
        t = Teacher(course, world, make_learner(course, rng, habit), rng, with_truth, rates=rates, habit=habit)
        lg = t.run()
        if len(lg.skill) >= 2:
            marks += [(len(logs),) + m for m in t.marks]
            choice.append(np.array([i in t.card_answers or course.q_choices[q] > 0 for i, q in enumerate(lg.question)], np.int8))
            logs.append(lg)
            habits.append(habit)
    out = sim.pack(logs, with_truth, course.n_skills)
    out["choice"], out["habit"] = np.concatenate(choice), np.array(habits, np.int8)
    out["marks"] = np.array(marks, dtype=np.float32).reshape(-1, len(MARKS))
    return out


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--students", type=int, default=48000)
    ap.add_argument("--truth-students", type=int, default=1500, help="extra held-out learners, for the report")
    ap.add_argument("--workers", type=int, default=4)
    ap.add_argument("--seed", type=int, default=7)
    ap.add_argument("--out", default=os.path.join(HERE, "data", "sim_explain.npz"))
    a = ap.parse_args()

    import multiprocessing as mp
    rates = checker_rates()
    seeds = np.random.SeedSequence(a.seed + 1).spawn(a.workers)
    sizes = [a.students // a.workers + (1 if i < a.students % a.workers else 0) for i in range(a.workers)]
    with mp.Pool(a.workers) as pool:
        packs = pool.map(_chunk, [(n, a.seed, s, True, rates) for n, s in zip(sizes, seeds)])
    data = sim.concat([{k: v for k, v in p.items() if k != "marks"} for p in packs])
    before = np.cumsum([0] + [len(p["lengths"]) for p in packs])
    data["marks"] = np.concatenate([p["marks"] + np.eye(1, len(MARKS), dtype=np.float32) * n for p, n in zip(packs, before)])
    truth = _chunk((a.truth_students, a.seed, a.seed + 2, True, rates))
    os.makedirs(os.path.dirname(a.out), exist_ok=True)
    np.savez_compressed(a.out, **data, **{f"truth_{k}": v for k, v in truth.items()})
    kinds = np.bincount(data["kind"], minlength=len(KIND_NAMES))
    print(f"{len(data['lengths'])} learners, {data['lengths'].sum()} answers, {data['correct'].mean():.1%} right.")
    print("  by kind: " + ", ".join(f"{KIND_NAMES[i]} {kinds[i]}" for i in range(len(KIND_NAMES))))
    print("  by habit: " + ", ".join(f"{h} {n}" for h, n in zip(HABITS, np.bincount(data["habit"], minlength=len(HABITS)))))


if __name__ == "__main__":
    main()
