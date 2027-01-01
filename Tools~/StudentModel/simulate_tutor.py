"""
The simulated learners of simulate.py, studying Calculus 1 in story mode with Professor Quill, the tutor who asks
(Learning/Story/TutorSession.cs, made from the Socratic tutor skill).

Quill's rules are those of the app, ported line by line (class Quill below; `--self-test` checks the port on the cases
of TutorTests.cs): a placement of up to five questions from easy to hard, with nothing explained; a skill map with
levels from 0 to 5; one question at a time about the skill in focus; after a wrong typed answer a simpler question to
pick from, then the same question with a hint, and only then the explanation, with another question about the same idea
right behind it (a retest); every fourth question a skill from before, without warning (a review); doubts of right and
wrong answers to pick from; levels that go up only on two right answers, one of them from memory; and final questions,
one about every skill and one about all of them together.

What the learners do follows what the Socratic method rests on:

* Right after an explanation, learners can often repeat what they were just told, whether they keep it or not. An
  explanation gives a lift that fades within the hour, which is not hidden knowledge. A right answer then says less, and
  teaches less, than one recalled later (the testing effect).
* A hint shows the way with gaps, so the try after it is easier. The simpler question and its explanation help a little.
* Whoever guessed often gives up a right answer when Quill doubts it; whoever knew keeps it. Whoever holds a
  misconception keeps a wrong one.
* Who can't solve a question often says "I don't know", in the placement above all, where Quill asks for it.
* Learners follow story mode: some read the lesson first, some go straight to Quill, some use Quill for some topics
  only. After Quill's final come the two written exams of the topic, and then the next topic.

Every answer the app gives the student model is logged with its kind (TUTOR_KIND_NAMES). The lessons and the topic's
exams are logged as practice and exam, as the app does.

Run:  python3 simulate_tutor.py              (24,000 learners on 4 processes, about 20 minutes; writes data/sim_tutor.npz, 290 MB)
      python3 simulate_tutor.py --self-test  (the port of the tutor, on the cases of TutorTests.cs)
"""

from __future__ import annotations

import argparse
import math
import os

import numpy as np

import simulate as sim
import simulate_explain as se

HERE = os.path.dirname(os.path.abspath(__file__))

# Kinds of answer (AnswerSource in Learning/StudentModel.cs), after those of simulate.py and simulate_explain.py.
KIND_PLACEMENT, KIND_TUTOR, KIND_RETEST, KIND_REVIEW, KIND_STEP_BACK, KIND_HELPED, KIND_DOUBT, KIND_FINAL = range(7, 15)
TUTOR_KIND_NAMES = ["tutor placement", "tutor question", "tutor retest", "tutor review", "tutor simpler question",
                    "tutor second try", "tutor doubt", "tutor final"]
KIND_NAMES = se.KIND_NAMES + TUTOR_KIND_NAMES
assert len(se.KIND_NAMES) == KIND_PLACEMENT

HABITS = ["Quill, then the exams", "the lesson, then Quill", "Quill for some topics"]
HABIT_SHARE = [0.45, 0.30, 0.25]
GRADE = 70              # Calculus 1 is on the easy level of story mode: 70% passes an exam (Course.grade for others)
EXAM_QUESTIONS = 10     # StoryRules.ExamQuestions; 4 of the multiple-choice ones are about words, which the model doesn't know
TERMS_IN_CHOICE = 4

# ---------------------------------------------------------------- the tutor (TutorSession.cs)

PLACEMENT, FOCUS, RETEST, REVIEW, STEP_BACK, FINAL = range(6)   # TutorAsk
NEXT_QUESTION, PLACED, GRADED, DOUBT, STEPPED_BACK, BACK_TO_IT, HINT, RIGHT, TOLD = range(9)   # TutorTurn
PLACEMENT_QUESTIONS, REVIEW_EVERY = 5, 4
USUAL_GOAL, TOP = 4, 5
NORMAL, EASIER, HARDER = range(3)   # TutorPace


class Skill:
    """TutorSkill: the level, and the evidence since it last changed."""

    __slots__ = ("level", "own", "helped", "recalled", "typed", "defended", "missed")

    def __init__(self):
        self.level, self.own, self.helped, self.recalled, self.typed, self.defended, self.missed = 0, 0, 0, False, False, False, 0

    def clear(self):
        self.own = self.helped = 0
        self.recalled = self.typed = False


class Record:
    """TutorRecord: the skill map of a topic, which outlives every visit to the tutor."""

    def __init__(self, n: int):
        self.skills = [Skill() for _ in range(n)]
        self.placed = self.passed = False
        self.goal, self.pace, self.focus = USUAL_GOAL, NORMAL, 0

    @property
    def ready(self) -> bool:
        return self.placed and all(s.level >= self.goal for s in self.skills)

    def levels(self) -> list[int]:
        return [s.level for s in self.skills]


class Exams:
    """StoryExams: draws questions, the ones asked least often first. It remembers them while the app runs."""

    def __init__(self, c: sim.Course, rng: np.random.Generator):
        self.c, self.rng, self.asked = c, rng, {}

    def typed(self, q: int) -> bool:
        return self.c.q_choices[q] == 0

    def remember(self, q: int) -> None:
        self.asked[q] = self.asked.get(q, 0) + 1

    def draw_for(self, skill: int, typed: bool, not_q: int | None = None) -> int:
        """One question of a section: of the kind asked for if it has one, else the other; the least asked, else any."""
        qs = [q for q in self.c.practice[skill] + self.c.pool[skill] if q != not_q]
        q = min(qs, key=lambda x: (self.typed(x) != typed, self.asked.get(x, 0), self.rng.random()))
        self.remember(q)
        return q

    def draw_whole(self, unit: int) -> int:
        q = min(self.c.exam_pool[unit], key=lambda x: (self.asked.get(x, 0), self.rng.random()))
        self.remember(q)
        return q

    def spread(self, pools: dict[int, list[int]], count: int) -> list[int]:
        """StoryExams.Spread: from every section in turn, so that an exam covers the topic."""
        queues = [sorted(qs, key=lambda x: (self.asked.get(x, 0), self.rng.random())) for qs in pools.values() if qs]
        self.rng.shuffle(queues)
        picked = []
        while len(picked) < count and any(queues):
            left = [q for q in queues if q]
            least = min(self.asked.get(q[0], 0) for q in left)
            for q in left:
                if len(picked) < count and self.asked.get(q[0], 0) == least:
                    picked.append(q.pop(0))
        for q in picked:
            self.remember(q)
        return picked


class Quill:
    """
    TutorSession.cs, line by line: one visit to the tutor (a new one each time the learner comes back; the record stays).
    `policy` is what the app does with the student model (see ModelPolicy); None is the rules alone.
    """

    def __init__(self, c: sim.Course, unit: int, record: Record, exams: Exams, rng: np.random.Generator, policy=None):
        self.c, self.unit, self.rec, self.exams, self.rng, self.policy = c, unit, record, exams, rng, policy
        self.secs = c.section_skills[unit]
        self.list, self.answers = [], []
        self.seen, self.introduced = {}, set()
        self.main = self.main_ask = None
        self.wrong = self.count = 0
        self.explained_at, self.explained = -10, -1
        self.retest = self.excused = self.again = False
        self.question, self.ask, self.section, self.hint = None, None, -1, False
        self.mine = self.other = self.level_before = 0
        self.review_first = -1    # with the model: a skill to see again before the final
        self.held = False         # with the model: a 4 held back for one more question

    # ------------------------------------------------ helpers

    @property
    def skills(self) -> list[Skill]:
        return self.rec.skills

    def is_typed(self, q: int) -> bool:
        return self.c.q_choices[q] == 0

    def has(self, section: int, typed: bool) -> bool:
        s = self.secs[section]
        return any(self.is_typed(q) == typed for q in self.c.practice[s] + self.c.pool[s])

    def skill_of(self, section: int) -> int:
        """The model's skill of a section of this topic; -1 is the whole topic (the exam skill)."""
        return self.c.exam_skill[self.unit] if section < 0 else self.secs[section]

    @property
    def answer_kind(self) -> int:
        """TutorSession.AnswerKind: how the student model is told about the answer to the question on the board."""
        if self.ask == PLACEMENT:
            return KIND_PLACEMENT
        if self.ask == FINAL:
            return KIND_FINAL
        if self.ask == STEP_BACK:
            return KIND_STEP_BACK
        if self.hint or self.again:
            return KIND_HELPED
        return KIND_RETEST if self.ask == RETEST else KIND_REVIEW if self.ask == REVIEW else KIND_TUTOR

    # ------------------------------------------------ where to start

    @staticmethod
    def probes(n: int) -> list[int]:
        m = min(PLACEMENT_QUESTIONS, n)
        return [0 if m == 1 else int(round(i * (n - 1.0) / (m - 1))) for i in range(m)]   # round() is C#'s Math.Round

    def start_placement(self) -> None:
        self.begin(PLACEMENT, [(s, self.exams.draw_for(self.secs[s], typed=i >= 2)) for i, s in enumerate(self.probes(len(self.secs)))])

    def begin(self, ask: int, questions: list[tuple[int, int]]) -> None:
        self.list, self.answers, self.ask, self.again = list(questions), [], ask, False
        self.show(self.list[0])

    def show(self, item: tuple[int, int]) -> None:
        self.section, self.question = item
        self.hint = False

    def listed(self, right: bool, known: bool = True) -> int:
        self.answers.append(right)
        if self.ask == PLACEMENT:
            self.skills[self.section].level = (3 if self.is_typed(self.question) else 2) if right else 1 if known else 0
        if len(self.answers) < len(self.list):
            self.show(self.list[len(self.answers)])
            return NEXT_QUESTION
        if self.ask == PLACEMENT:
            self.place()
            return PLACED
        self.grade()
        return GRADED

    def place(self) -> None:
        asked = [i for i, _ in self.list]
        for i in range(len(self.skills)):
            if i not in asked:
                rule = max(0, min(self.skills[max(a for a in asked if a < i)].level, self.skills[min(a for a in asked if a > i)].level) - 1)
                guess = self.policy.placed(self, i) if self.policy else None
                self.skills[i].level = rule if guess is None else guess
        self.rec.placed = True
        self.rec.focus = self.suggested

    @property
    def suggested(self) -> int:
        below = [i for i, s in enumerate(self.skills) if s.level < self.rec.goal]
        if self.policy is not None and below and self.policy.SUGGEST is not None:   # an experiment, off in the app
            est = {i: self.policy.mastery(self.skill_of(i)) for i in below}
            return max(below, key=est.get) if self.policy.SUGGEST == "high" else min(below, key=est.get)
        return below[0] if below else 0

    def focus_on(self, skill: int) -> None:
        self.rec.focus = skill
        self.retest = False

    # ------------------------------------------------ one question at a time

    def introduction(self) -> bool:
        f = self.rec.focus
        if self.retest or self.skills[f].level > 0 or f in self.introduced:
            return False
        self.introduced.add(f)
        self.explained_now(f)
        return True

    def explained_now(self, skill: int) -> None:
        self.explained, self.explained_at = skill, self.count

    def next(self) -> None:
        self.count += 1
        self.wrong, self.excused, self.hint, self.main, self.again, self.held = 0, False, False, None, False, False
        before = self.question
        if self.retest:
            self.retest, self.ask = False, RETEST
        else:
            due = self.count % REVIEW_EVERY == 0
            if self.policy is not None and self.review_first < 0:   # the model can bring a review early (TutorSession.SlippingBefore)
                due = self.policy.review_due(self, due)
            review = self.review_first if self.review_first >= 0 else self.to_review() if due else -1
            if review >= 0:
                self.last_review = self.count
            self.review_first = -1
            self.ask = REVIEW if review >= 0 else FOCUS
            if self.skills[self.rec.focus].level >= self.rec.goal:
                self.rec.focus = self.suggested
            self.section = review if review >= 0 else self.rec.focus
        self.seen[self.section] = self.count
        typed = (not self.is_typed(before)) if self.ask == RETEST and before is not None else self.wants_typed(self.skills[self.section])
        self.question = self.exams.draw_for(self.secs[self.section], typed, before)
        self.level_before = self.skills[self.section].level

    def wants_typed(self, s: Skill) -> bool:
        if s.level >= USUAL_GOAL:
            return self.ask == REVIEW
        if s.level == 3:
            return not s.typed
        return self.rec.pace == HARDER or self.rec.pace == NORMAL and s.level == 2

    def to_review(self) -> int:
        cands = [i for i in range(len(self.skills)) if i != self.rec.focus and self.skills[i].level >= 3]
        if not cands:
            return -1
        if self.policy:
            pick = self.policy.review(self, cands)
            if pick is not None:
                return pick
        return min(cands, key=lambda i: self.seen.get(i, 0))   # OrderBy is stable: the first of the least recent

    def pick(self, choice: int, n_choices: int) -> int:
        right = choice == 0
        if self.ask in (PLACEMENT, FINAL):
            return self.listed(right)
        if self.ask == STEP_BACK:
            return BACK_TO_IT
        doubt = not right or self.rec.pace == HARDER or self.skills[self.section].level >= 3 or self.rng.integers(2) == 0
        if not doubt:
            return self.right(own=True)
        self.mine, self.other = choice, (1 + int(self.rng.integers(n_choices - 1)) if right else 0)
        return DOUBT

    def decide(self, stay: bool) -> int:
        was_right = self.mine == 0
        if was_right != stay:
            return self.tell()
        if was_right:
            self.skills[self.section].defended = True
        return self.right(own=was_right)

    def typed_answer(self, right: bool) -> int:
        if self.ask in (PLACEMENT, FINAL):
            return self.listed(right)
        if right:
            return self.right(own=self.wrong == 0)
        return self.narrower()

    def dont_know(self) -> int:
        if self.ask in (PLACEMENT, FINAL):
            return self.listed(False, known=False)
        if self.ask == STEP_BACK:
            return BACK_TO_IT
        return self.narrower() if self.is_typed(self.question) else self.tell()

    def narrower(self) -> int:
        self.wrong += 1
        if self.wrong == 1:
            simple = self.exams.draw_for(self.secs[self.section], typed=False, not_q=self.question)
            if not self.is_typed(simple):
                self.main, self.main_ask = self.question, self.ask
                self.question, self.ask = simple, STEP_BACK
                return STEPPED_BACK
            self.wrong += 1
        if self.wrong > 2:
            return self.tell()
        self.hint = True
        return HINT

    def back_to_it(self) -> None:
        self.question, self.ask, self.main, self.again = self.main, self.main_ask, None, True

    def just_tell_me(self) -> int:
        if self.ask == STEP_BACK:
            self.back_to_it()
        self.excused = True
        return self.tell()

    def tell(self) -> int:
        s = self.skills[self.section]
        self.level_before = s.level
        if not self.excused:
            s.missed += 1
            if self.ask == REVIEW or self.ask == RETEST and s.level > 1:
                s.level -= 1
            s.clear()
            s.defended = False
        if self.ask == REVIEW:
            self.rec.focus = self.section
        self.explained_now(self.section)
        self.retest = True
        return TOLD

    def right(self, own: bool) -> int:
        s = self.skills[self.section]
        self.level_before = s.level
        if own:
            s.own += 1
        else:
            s.helped += 1
        if own and not (self.explained == self.section and self.count - self.explained_at < 2):
            s.recalled = True
        if own and self.is_typed(self.question):
            s.typed = True
        if own and s.level >= USUAL_GOAL and not self.has(self.section, typed=False):
            s.defended = True
        self.raise_level(s)
        return RIGHT

    def raise_level(self, s: Skill) -> None:
        # Experiment (off in the app): where the model is very sure, one right answer from memory counts for two.
        fast = self.policy is not None and s.own >= 1 and s.recalled and self.policy.fast(self, self.section)
        need = 1 if fast else 2
        if s.level >= USUAL_GOAL or s.own + s.helped < need or not s.recalled:
            return
        if s.level == 3:
            if s.own < need or not s.typed and self.has(self.section, typed=True):
                return
            if self.policy and not self.policy.sure(self, self.section, s):
                self.held = True
                return
            s.level = 4
        else:
            s.level = 3 if s.own >= need else s.level + 1
        s.clear()

    # ------------------------------------------------ the final

    def start_final(self) -> None:
        self.begin(FINAL, [(i, self.exams.draw_for(self.secs[i], typed=True)) for i in range(len(self.skills))] + [(-1, self.exams.draw_whole(self.unit))])

    @property
    def final_right(self) -> int:
        return sum(self.answers)

    @property
    def final_passed(self) -> bool:
        return len(self.answers) == len(self.list) and self.final_right * 100 >= self.c.grade * len(self.list)

    def grade(self) -> None:
        if self.final_passed:
            self.rec.passed = True
        else:
            for (section, _), right in zip(self.list, self.answers):
                if not right and section >= 0:
                    s = self.skills[section]
                    s.level = USUAL_GOAL - 1
                    s.missed += 1
                    s.clear()
        self.rec.focus = self.suggested


# ---------------------------------------------------------------- what the app does with the model

class ModelPolicy:
    """
    Quill with the student model, as TutorSession.cs does it when the model covers the course. `mastery(skill)` is the
    model's estimate for a skill of the course (chance of solving a fresh typed question).

    * A skill the placement didn't ask about starts where the model puts it: 2 from PLACE_TWO up, 1 from PLACE_ONE,
      else 0 (the rules guess one less than the lower neighbour).
    * A review takes the skill from before that the model rates lowest, leaving out the one just reviewed.
    * A 4 ("on your own") also needs the model to agree: an estimate of at least FOUR_AT. If it doesn't, one more
      question, at most HOLD_AT_MOST times.
    * Before the final, the chance to pass it (one typed question per skill and one about all of them, at the topic's
      grade). Under FINAL_BELOW, the weakest skill gets one more review first (the learner may say no).
    """

    PLACE_ONE, PLACE_TWO, FOUR_AT, HOLD_AT_MOST, FINAL_BELOW = 0.35, 0.6, 0.6, 1, 0.5

    # review: the model picks the reviews (TutorSession.ModelPicksReviews), off in the app since the simulator's rates were
    # set against real answers: deeper knowledge, but fewer units passed (report-tutor.md).
    def __init__(self, mastery, place=True, review=False, four=True, final=True):
        self.mastery, self.use = mastery, {"place": place, "review": review, "four": four, "final": final}

    def placed(self, quill: Quill, section: int):
        if not self.use["place"]:
            return None
        m = self.mastery(quill.skill_of(section))
        if self.PLACE_THREE is not None and m >= self.PLACE_THREE:   # an experiment, off in the app
            return 3
        return 2 if m >= self.PLACE_TWO else 1 if m >= self.PLACE_ONE else 0

    def review(self, quill: Quill, cands: list[int]):
        if not self.use["review"]:
            return None
        fresh = [i for i in cands if quill.count - quill.seen.get(i, -100) >= 2 * REVIEW_EVERY] or cands
        return min(fresh, key=lambda i: (self.mastery(quill.skill_of(i)), quill.seen.get(i, 0)))

    SUGGEST = None   # an experiment: the next skill in focus is the one the model rates highest ("high") or lowest ("low")
    PLACE_THREE = None   # an experiment: an unasked skill starts at 3 from this estimate on
    FAST_AT = None   # an experiment: from this estimate on, one right answer from memory raises a level like two
    # Skip a review that is due when every skill from before is at least SKIP_REVIEW_AT (an experiment, off), and review
    # early (at least 2 questions after the last one) when one of them falls under EARLY_REVIEW_AT (as the app does).
    SKIP_REVIEW_AT, EARLY_REVIEW_AT = None, 0.45   # the app reviews early (TutorSession.EarlyReviewBelow), skips none

    def review_due(self, quill: Quill, due: bool) -> bool:
        if not self.use["review"] or self.SKIP_REVIEW_AT is None and self.EARLY_REVIEW_AT is None:
            return due
        cands = [i for i in range(len(quill.skills)) if i != quill.rec.focus and quill.skills[i].level >= 3]
        if not cands:
            return due
        low = min(self.mastery(quill.skill_of(i)) for i in cands)
        if due and self.SKIP_REVIEW_AT is not None and low >= self.SKIP_REVIEW_AT:
            return False
        if not due and self.EARLY_REVIEW_AT is not None and low < self.EARLY_REVIEW_AT and quill.count - getattr(quill, "last_review", -100) >= 2:
            return True
        return due

    def fast(self, quill: Quill, section: int) -> bool:
        return self.FAST_AT is not None and self.mastery(quill.skill_of(section)) >= self.FAST_AT

    def sure(self, quill: Quill, section: int, s: Skill) -> bool:
        return not self.use["four"] or s.own >= 2 + self.HOLD_AT_MOST or self.mastery(quill.skill_of(section)) >= self.FOUR_AT

    def final_chance(self, quill: Quill) -> float:
        ps = [self.mastery(quill.skill_of(i)) for i in range(len(quill.skills))] + [self.mastery(quill.skill_of(-1))]
        return pass_chance(ps, quill.c.grade)

    def before_final(self, quill: Quill) -> int:
        """The skill to see again before the final, or -1."""
        if not self.use["final"] or self.final_chance(quill) >= self.FINAL_BELOW:
            return -1
        return min(range(len(quill.skills)), key=lambda i: self.mastery(quill.skill_of(i)))


def pass_chance(ps: list[float], percent: int) -> float:
    """Chance of at least `percent`% right, one question per estimate (StudentModel.PassChance)."""
    dist = np.zeros(len(ps) + 1)
    dist[0] = 1.0
    for p in ps:
        dist[1:] = dist[1:] * (1 - p) + dist[:-1] * p
        dist[0] *= 1 - p
    need = math.ceil(percent / 100.0 * len(ps) - 1e-9)
    return float(dist[need:].sum())


# ---------------------------------------------------------------- the learners

LIFT, LIFT_MINUTES = 1.2, 12.0    # what an explanation adds for a while, in logits, and how fast it fades (minutes)
HINT_LIFT, AGAIN_LIFT = 1.1, 0.4  # the try with a hint, and the try after the simpler question


class Pupil(sim.Session):
    """A learner who studies Calculus 1 in story mode, with Professor Quill for some or all topics."""

    def __init__(self, *args, habit: int, policy_factory=None, **kwargs):
        super().__init__(*args, **kwargs)
        self.habit = habit
        self.policy_factory = policy_factory   # makes a ModelPolicy for this learner, or None for the rules alone
        rng = self.rng
        self.pace = int(rng.choice(3, p=[0.7, 0.15, 0.15]))
        self.says_dk = rng.beta(2, 3)          # how readily they say "I don't know" instead of guessing
        self.tells = rng.beta(1.2, 6)          # how often they press "Just tell me" when stuck
        self.lift = np.zeros(self.c.n_section_skills)
        self.lift_day = np.zeros(self.c.n_section_skills)
        self.exams = Exams(self.c, rng)
        self.broke = False
        self.marks: list[tuple] = []           # (answer index, unit, event, a, b) for the reports
        self.records: dict[int, Record] = {}

    # ------------------------------------------------ time

    def _tick_time(self) -> None:
        day = self.L.day
        super()._tick_time()
        if self.L.day - day > 0.2:   # a break: the app is started anew, and the tutor with it
            self.broke = True
            self.exams.asked.clear()

    # ------------------------------------------------ learning

    def tidy(self) -> None:
        """Knowledge stays between 0 and 1. A quick learner's step can be bigger than the whole gap, and would overshoot."""
        np.clip(self.L.k, 0.0, 1.0, out=self.L.k)

    def learn(self, skill: int, amount: float) -> None:
        sim.learn(self.c, self.L, skill, amount)
        self.tidy()

    def study(self, skill: int, hands_on: bool) -> None:
        super().study(skill, hands_on)
        self.tidy()

    def answer(self, q: int, kind: int, feedback: float = 1.0) -> bool:
        self.tidy()
        ok = super().answer(q, kind, feedback)
        self.tidy()
        return ok

    # ------------------------------------------------ answering

    def lift_now(self, skill: int) -> float:
        if skill >= self.c.n_section_skills:
            return 0.0
        return float(self.lift[skill] * math.exp(-(self.L.day - self.lift_day[skill]) * 24 * 60 / LIFT_MINUTES))

    def explained(self, skill: int, amount: float, lift: float = LIFT) -> None:
        """An explanation: it teaches a little for good, and lifts the next answers for a while."""
        self.learn(skill, amount)
        if skill < self.c.n_section_skills:
            self.lift[skill] = max(self.lift_now(skill), lift)
            self.lift_day[skill] = self.L.day

    def knows(self, q: int, extra: float = 0.0) -> float:
        """The skill term of sim.p_correct: the chance of really knowing the answer, with a lift for the moment."""
        c, L, s = self.c, self.L, int(self.c.q_skill[q])
        z = 5.0 * (sim.knowledge(c, L, s) - 0.5) + 0.7 * L.ability + sim.knack(c, L, s) - self.w.q_difficulty[q] + self.lift_now(s) + extra
        return 1.0 / (1.0 + math.exp(-z))

    def clock(self) -> float:
        """Days since the last logged answer, over which what was known fades. Once for every logged answer."""
        L = self.L
        gap = L.day - L.last_day if self.log.skill else 0.0
        self.tidy()
        sim.forget(L, L.day - L.last_day)
        L.last_day = L.day
        return gap

    def log_answer(self, q: int, ok: bool, kind: int, p: float, gap: float) -> None:
        L, lg = self.L, self.log
        s = int(self.c.q_skill[q])
        lg.skill.append(s); lg.question.append(q); lg.correct.append(int(ok)); lg.kind.append(kind); lg.gap.append(gap); lg.p_true.append(p)
        if self.log_truth:
            lg.truth.append(sim.true_skill_probs(self.c, self.w, L))
        if self.observer is not None:
            self.observer(s, q, int(ok), gap, kind)

    def attempt(self, q: int, kind: int, extra: float = 0.0, dk: float = 0.0) -> tuple[bool, bool, float]:
        """Answers question q (or says "I don't know"), logs it, and lets a little time pass. Returns (right, dont_know, knew)."""
        gap = self.clock()
        know = self.knows(q, extra)
        n = int(self.c.q_choices[q])
        guess = 1.0 / n if n > 0 else sim.TYPED_GUESS
        p = guess + (1.0 - guess - self.L.slip) * know
        p_dk = dk * self.says_dk * (1.0 - know) ** 2
        dont = self.rng.random() < p_dk
        ok = not dont and self.rng.random() < p
        self.log_answer(q, ok, kind, (1.0 - p_dk) * p, gap)
        self._tick_time()
        return ok, dont, know

    def stays(self, q: int, ok: bool, know: float) -> tuple[bool, float]:
        """Quill doubts the answer: does the learner stay with it? Returns the choice, and the chance of ending up right."""
        n = int(self.c.q_choices[q])
        guess, slip = 1.0 / n, self.L.slip
        p = guess + (1.0 - guess - slip) * know
        if ok:   # knew it, or guessed it
            knew = min(1.0, (1.0 - guess - slip) * know / p)
            p_stay = 0.93 * knew + 0.45 * (1.0 - knew)
            stay = self.rng.random() < p_stay
            return stay, p_stay
        knew = min(1.0, slip * know / max(1e-6, 1.0 - p))   # a slip
        holds = self.L.knack[int(self.c.q_skill[q])] < -1.2 * sim.KNACK_SD / 0.7 if int(self.c.q_skill[q]) < self.c.n_section_skills else False
        p_switch = 0.85 * knew + (0.2 if holds else 0.5) * (1.0 - knew)
        switch = self.rng.random() < p_switch
        return not switch, p_switch

    # ------------------------------------------------ a question with the tutor, up to its end

    def turn(self, t: Quill) -> int:
        """Answers the question on the board and everything that follows from it, up to Right or Told."""
        while not self.quit:
            q, kind = t.question, t.answer_kind
            if t.hint and self.rng.random() < self.tells:   # stuck: "Just tell me"
                self.explained(t.secs[t.section] if t.section >= 0 else t.skill_of(-1), 0.3)
                return t.just_tell_me()
            extra = HINT_LIFT if t.hint else AGAIN_LIFT if t.again else 0.0
            ok, dont, know = self.attempt(q, kind, extra, dk=0.6)
            skill = int(self.c.q_skill[q])
            if dont:
                r = t.dont_know()
            elif t.is_typed(q):
                r = t.typed_answer(ok)
            else:
                n = int(self.c.q_choices[q])
                r = t.pick(0 if ok else 1 + int(self.rng.integers(n - 1)), n)
            if r == DOUBT:
                stay, p_right = self.stays(q, ok, know)
                self.L.day += self.rng.exponential(0.3 / (24 * 60))   # thinks again
                self.log_answer(q, ok == stay, KIND_DOUBT, p_right, self.clock())
                self.learn(skill, 0.02)
                r = t.decide(stay)
            if r == STEPPED_BACK:
                self.learn(skill, 0.03)
                continue
            if r == BACK_TO_IT:   # the simpler question's answer and why
                self.explained(skill, 0.12, lift=0.5)
                t.back_to_it()
                continue
            if r == HINT:
                self.learn(skill, 0.05)
                continue
            if r == RIGHT:
                # Recalling it teaches more than repeating what was just explained (the testing effect).
                self.learn(skill, (0.10 if kind != KIND_HELPED else 0.06) * math.exp(-0.5 * self.lift_now(skill)))
                return r
            if r == TOLD:
                self.explained(skill, 0.3)
                return r
        return TOLD

    def placement(self, t: Quill) -> None:
        t.start_placement()
        r = NEXT_QUESTION
        while r == NEXT_QUESTION and not self.quit and not self.broke:   # who leaves in the middle starts it again
            q = t.question
            ok, dont, _ = self.attempt(q, KIND_PLACEMENT, dk=1.0)
            n = int(self.c.q_choices[q])
            r = t.dont_know() if dont else t.typed_answer(ok) if t.is_typed(q) else t.pick(0 if ok else 1, n)

    def final(self, t: Quill) -> None:
        t.start_final()
        r = NEXT_QUESTION
        while r == NEXT_QUESTION and not self.quit:
            q = t.question
            ok, dont, _ = self.attempt(q, KIND_FINAL, dk=0.2)
            n = int(self.c.q_choices[q])
            r = t.dont_know() if dont else t.typed_answer(ok) if t.is_typed(q) else t.pick(0 if ok else 1, n)
        if r == GRADED:   # the results show the answers
            for (section, q), right in zip(t.list, t.answers):
                if not right:
                    self.learn(int(self.c.q_skill[q]), 0.08)
            self.marks.append((len(self.log.skill), t.unit, "final", int(t.final_passed), t.final_right))

    # ------------------------------------------------ a visit to the tutor

    def visit(self, unit: int) -> None:
        """From the moment the learner opens "Learn with Quill" to a break, the final, or giving up."""
        rec = self.records.setdefault(unit, Record(len(self.c.section_skills[unit])))
        rec.pace = self.pace
        policy = self.policy_factory(self) if self.policy_factory else None
        t = Quill(self.c, unit, rec, self.exams, self.rng, policy)
        self.broke = False
        if not rec.placed:
            self.placement(t)
            if self.quit or not rec.placed:
                return
            self.marks.append((len(self.log.skill), unit, "placed", 0, 0))
            self.placement_marks(t)
            if self.rng.random() < 0.15:   # picks another skill on the map
                below = [i for i, s in enumerate(rec.skills) if s.level < rec.goal]
                if below:
                    t.focus_on(int(self.rng.choice(below)))
        asked_again = 0
        for _ in range(400):
            if self.quit or self.broke:
                return
            if rec.ready:
                if policy is not None and asked_again < 2:
                    again = policy.before_final(t)
                    if again >= 0 and self.rng.random() < 0.8:
                        asked_again += 1
                        t.review_first, t.retest = again, False   # TutorSession.ReviewFirst
                        t.next()
                        self.turn(t)
                        continue
                self.final(t)
                if rec.passed or self.quit:
                    return
                continue
            if t.introduction():
                self.explained(t.secs[rec.focus], 0.45, lift=0.8)   # a few sentences of the idea
            if self.rng.random() < 0.04:   # presses another skill on the map
                below = [i for i, s in enumerate(rec.skills) if s.level < rec.goal]
                if below:
                    t.focus_on(int(self.rng.choice(below)))
            t.next()
            before = t.skills[t.section].level
            r = self.turn(t)
            after = t.skills[t.section].level
            if after != before:
                self.marks.append((len(self.log.skill), unit, "level", t.section, after))
            if t.held:
                self.marks.append((len(self.log.skill), unit, "held", t.section, 0))

    def placement_marks(self, t: Quill) -> None:
        asked = {i for i, _ in t.list}
        for i, s in enumerate(t.skills):
            self.marks.append((len(self.log.skill), t.unit, "start", i, s.level + (10 if i in asked else 0)))

    # ------------------------------------------------ a topic of story mode

    def lesson(self, unit: int, sections=None) -> None:
        """The story lesson: the idea and the practice of each section (first tries logged as practice)."""
        for i, s in enumerate(self.c.section_skills[unit]):
            if self.quit:
                return
            if sections is not None and i not in sections:
                continue
            self.study(s, (unit, i) in self.c.hands_on)
            for q in self.c.practice[s]:
                self.practice_until_right(q)

    def written_exams(self, unit: int) -> tuple[bool, list[int]]:
        """The two written exams of the topic. Returns whether both passed, and the sections of the missed questions."""
        c, missed, passed = self.c, set(), True
        secs = c.section_skills[unit]
        choice = self.exams.spread({s: [q for q in c.pool[s] if c.q_choices[q] > 0] for s in secs}, EXAM_QUESTIONS - TERMS_IN_CHOICE)
        typed = self.exams.spread({**{s: [q for q in c.pool[s] if c.q_choices[q] == 0] for s in secs}, -1: list(c.exam_pool[unit])}, EXAM_QUESTIONS)
        for qs, words in ((choice, TERMS_IN_CHOICE), (typed, 0)):
            right = sum(self.rng.random() < 0.8 for _ in range(words))   # questions about words of the topic
            for q in qs:
                if self.quit:
                    return False, []
                ok, _, _ = self.attempt(q, sim.KIND_EXAM)
                right += ok
                if not ok and int(c.q_skill[q]) < c.n_section_skills:
                    missed.add(secs.index(int(c.q_skill[q])))
            passed &= right * 100 >= self.c.grade * (len(qs) + words)
        return passed, sorted(missed)

    def run(self) -> sim.Log:
        for unit in self.c.units:
            if self.quit:
                break
            quill = self.habit != 2 or self.rng.random() < 0.5
            if self.habit == 1 or not quill:
                self.lesson(unit)
            if quill:
                for _ in range(30):
                    if self.quit or self.records.get(unit, Record(0)).passed:
                        break
                    self.visit(unit)
            for attempt in range(6):
                if self.quit:
                    break
                passed, missed = self.written_exams(unit)
                if passed:
                    break
                self.lesson(unit, missed)   # the sections of the questions that went wrong
            else:
                self.quit = True
        return self.log


# ---------------------------------------------------------------- running it

MARK_EVENTS = ["placed", "start", "level", "held", "final"]


def make_learner(course: sim.Course, rng: np.random.Generator) -> sim.Learner:
    return sim.make_learner(course, rng)


def run_learners(course, world, n, seed, with_truth, policy_factory=None):
    rng = np.random.default_rng(seed)
    logs, marks, habits, pupils = [], [], [], []
    for _ in range(n):
        habit = int(rng.choice(len(HABITS), p=HABIT_SHARE))
        p = Pupil(course, world, make_learner(course, rng), rng, with_truth, habit=habit, policy_factory=policy_factory)
        lg = p.run()
        if len(lg.skill) >= 2:
            marks += [(len(logs), at, unit, MARK_EVENTS.index(ev), a, b) for at, unit, ev, a, b in p.marks]
            logs.append(lg)
            habits.append(habit)
            pupils.append(p)
    return logs, marks, habits, pupils


def _chunk(job):
    n, world_seed, seed, with_truth = job
    course = sim.load_course()
    world = sim.World.make(course, np.random.default_rng(world_seed))
    logs, marks, habits, _ = run_learners(course, world, n, seed, with_truth)
    out = sim.pack(logs, with_truth, course.n_skills)
    out["habit"] = np.array(habits, np.int8)
    out["marks"] = np.array(marks, dtype=np.float32).reshape(-1, 6)
    return out


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--students", type=int, default=24000)
    ap.add_argument("--truth-students", type=int, default=1500, help="extra held-out learners, for the report")
    ap.add_argument("--workers", type=int, default=4)
    ap.add_argument("--seed", type=int, default=7)
    ap.add_argument("--out", default=os.path.join(sim.course_dir(), "sim_tutor.npz"))
    ap.add_argument("--self-test", action="store_true")
    a = ap.parse_args()
    if a.self_test:
        self_test()
        return

    import multiprocessing as mp
    seeds = np.random.SeedSequence(a.seed + 3).spawn(a.workers)
    sizes = [a.students // a.workers + (1 if i < a.students % a.workers else 0) for i in range(a.workers)]
    with mp.Pool(a.workers) as pool:
        packs = pool.map(_chunk, [(n, a.seed, s, True) for n, s in zip(sizes, seeds)])
    data = sim.concat([{k: v for k, v in p.items() if k != "marks"} for p in packs])
    before = np.cumsum([0] + [len(p["lengths"]) for p in packs])
    data["marks"] = np.concatenate([p["marks"] + np.eye(1, 6, dtype=np.float32) * n for p, n in zip(packs, before)])
    truth = _chunk((a.truth_students, a.seed, a.seed + 4, True))
    os.makedirs(os.path.dirname(a.out), exist_ok=True)
    np.savez_compressed(a.out, **data, **{f"truth_{k}": v for k, v in truth.items()})
    kinds = np.bincount(data["kind"], minlength=len(KIND_NAMES))
    print(f"{len(data['lengths'])} learners, {data['lengths'].sum()} answers (median {int(np.median(data['lengths']))}), {data['correct'].mean():.1%} right.")
    print("  by kind: " + ", ".join(f"{KIND_NAMES[i]} {kinds[i]}" for i in range(len(KIND_NAMES)) if kinds[i]))
    print("  by habit: " + ", ".join(f"{h} {n}" for h, n in zip(HABITS, np.bincount(data["habit"], minlength=len(HABITS)))))
    m = data["marks"]
    finals = m[m[:, 3] == MARK_EVENTS.index("final")]
    print(f"  {int((m[:, 3] == 0).sum())} placements, {len(finals)} finals ({finals[:, 4].mean():.0%} passed)")


# ---------------------------------------------------------------- the port against TutorTests.cs

def self_test() -> None:
    c = sim.load_course()

    def session(unit=1, seed=1, rec=None, policy=None):
        rng = np.random.default_rng(seed)
        return Quill(c, unit, rec or Record(len(c.section_skills[unit])), Exams(c, rng), rng, policy)

    def answer(t: Quill, right: bool) -> int:
        q = t.question
        r = t.typed_answer(right) if t.is_typed(q) else t.pick(0 if right else 1, int(c.q_choices[q]))
        return t.decide(True) if r == DOUBT else r

    def place(t: Quill, *right):
        t.start_placement()
        i = 0
        while t.ask == PLACEMENT and not t.rec.placed:
            if right[i % len(right)]:
                answer(t, True)
            else:
                t.dont_know()
            i += 1

    def until(t: Quill, done, limit=200) -> int:
        n = 0
        while not done() and n < limit:
            t.next()
            assert answer(t, True) == RIGHT
            n += 1
        assert done(), "it never got there"
        return n

    # The placement: up to five questions from the first skill to the last; unasked skills one under the lower neighbour.
    for n in {len(v) for v in c.section_skills.values()}:
        p = Quill.probes(n)
        assert 3 <= len(p) <= 5 and p[0] == 0 and p[-1] == n - 1 and p == sorted(set(p)), (n, p)
    t = session(1)
    place(t, True)
    assert t.rec.levels() == [2, 1, 2, 1, 3, 3, 1, 2], t.rec.levels()   # ASkillThatWasNotAskedAboutCountsAsLessThanItsNeighbours

    # Levels take two right answers; right after an explanation is not from memory.
    t = session(1)
    place(t, False)
    assert t.rec.levels()[0] == 0
    assert t.introduction() and not t.introduction()
    t.next(); answer(t, True)
    assert t.skills[0].level == 0
    t.next(); answer(t, True)
    assert t.skills[0].level == 3 and t.level_before == 0

    t = session(1)
    place(t, False)
    t.next()
    assert t.just_tell_me() == TOLD
    t.next()
    assert t.ask == RETEST and t.section == 0 and t.answer_kind == KIND_RETEST
    answer(t, True)
    t.next(); assert t.just_tell_me() == TOLD
    t.next(); answer(t, True)
    assert t.skills[0].level == 0, "two right answers, and both right after an explanation"
    t.next(); answer(t, True)
    assert t.skills[0].level > 0

    # A wrong typed answer: a simpler question first, then a hint, and only the third time the answer.
    t = session(1)
    place(t, True)
    t.rec.pace = HARDER
    t.next()
    while not t.is_typed(t.question) or not t.has(t.section, typed=False):
        answer(t, True)
        t.next()
    q = t.question
    assert t.answer_kind == KIND_TUTOR
    assert t.typed_answer(False) == STEPPED_BACK and not t.is_typed(t.question) and t.answer_kind == KIND_STEP_BACK
    assert t.pick(0, 4) == BACK_TO_IT
    t.back_to_it()
    assert t.question == q and not t.hint and t.answer_kind == KIND_HELPED
    assert t.typed_answer(False) == HINT and t.hint and t.answer_kind == KIND_HELPED
    assert t.typed_answer(False) == TOLD, "only the third time"
    t.next()
    assert t.ask == RETEST and t.question != q

    # Skills from before come back, and a miss lowers them (SkillsFromBeforeComeBack_AndAMissLowersThem).
    t = session(2)
    place(t, True)
    for _ in range(3):
        t.next(); answer(t, True)
    t.next()
    assert t.ask == REVIEW and t.answer_kind == KIND_REVIEW
    skill, before = t.section, t.skills[t.section].level
    assert before >= 3 and skill != t.rec.focus
    r = t.dont_know()
    for _ in range(5):
        if r == TOLD:
            break
        if r == BACK_TO_IT:
            t.back_to_it()
        r = t.dont_know()
    assert r == TOLD and t.skills[skill].level == before - 1 and t.rec.focus == skill

    # Every topic can be learned to the end; a failed final brings the missed skills back to 3.
    for unit in c.units:
        t = session(unit)
        place(t, True, False)
        n = until(t, lambda: t.rec.ready)
        k = len(t.skills)
        assert 2 * k <= n <= 8 * k, (unit, n)
        t.start_final()
        assert len(t.list) == k + 1
        r = NEXT_QUESTION
        while r == NEXT_QUESTION:
            assert t.answer_kind == KIND_FINAL
            r = answer(t, True)
        assert r == GRADED and t.final_passed and t.rec.passed
    t = session(4)   # five sections, like the stats.u1 of the C# test
    place(t, True)
    until(t, lambda: t.rec.ready)
    t.start_final()
    for i in range(6):
        answer(t, i not in (1, 3))
    assert t.final_right == 4 and not t.final_passed and not t.rec.passed
    assert t.rec.levels() == [4, 3, 4, 3, 4] and t.rec.focus == 1

    # With the model: a 4 waits for the model, at most twice; unasked skills start where the model puts them.
    low = ModelPolicy(lambda s: 0.3)
    t = session(1, policy=low)
    place(t, True)
    assert t.rec.levels() == [2, 0, 2, 0, 3, 3, 0, 2], t.rec.levels()
    t.focus_on(4)
    holds = 0
    while t.skills[4].level < 4:
        t.next()
        if t.section != 4:
            answer(t, True)
            continue
        answer(t, True)
        holds += t.held
    assert holds == ModelPolicy.HOLD_AT_MOST, holds
    high = ModelPolicy(lambda s: 0.9)
    t = session(1, policy=high)
    place(t, True)
    assert t.rec.levels() == [2, 2, 2, 2, 3, 3, 2, 2], t.rec.levels()
    print("simulate_tutor.py: the port of TutorSession agrees with the cases of TutorTests.cs")


if __name__ == "__main__":
    main()
