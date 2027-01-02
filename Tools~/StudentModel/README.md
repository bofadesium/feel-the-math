# Student model: training pipeline

Feel the Math ships a small trained model that watches every answer in the Calculus 1 course and estimates what the
learner knows: for each of the 52 sections, the chance they would get a fresh typed question right. The app uses it
on the headset, offline, for:

- **Pass chance** on the course map: the chance of 80%+ on each unit test if taken now.
- **Smart practice** (menu): 10 questions at a time from the sections the model rates lowest, with the section's
  idea shown again when an estimate is very low, and each estimate shown before and after your answer.
- **What the model thinks you know**: a block per section, orange to green, at the start of smart practice.
- **Where you are** at the end of a unit: pass chance and the two weakest sections.
- **Teach the class**: the answer to "Do you understand it?" after you have explained a concept to the class.
- **Learn with Quill** (story mode, Calculus 1): where to start the skills the placement didn't ask about, which skill comes back
  for a review, whether a 4 is earned yet, and the chance of passing the final. The skill map shows each estimate.

## The model

Deep knowledge tracing (Piech et al., 2015) with a GRU of 64 units, plus per-section counts of right and wrong
answers (as in performance factors analysis, so one weak section stands out in a strong record) and the DKT+
regularisers (Yeung and Yeung, 2018) that keep a wrong answer from raising an estimate. Inputs per answer: skill,
right or wrong, multiple choice or typed, days since the last answer (for forgetting), and the kind of answer: practice,
quiz, unit test, exam, smart practice, an idea explained to the class, one explained again after a first try or a look at
the source, and the eight kinds of Professor Quill's (below). The output adds each question's difficulty, a bonus for
guessable multiple choice, and how much easier an answer of that kind is (with a hint, say). The mastery estimate leaves
that last term out, so help doesn't pass for knowledge. What one right or wrong answer adds to the counts also depends on
its kind. About 40,000 numbers, 400 KB of JSON, and well
under a millisecond per answer in C#.

`model.py` is the reference forward pass. `Assets/FeelTheMath/Scripts/Learning/StudentModel.cs` is the same
computation in C#; `StudentModelTests.MatchesThePythonReference` checks them against each other to 1e-4.

## Training data

There are no logs of real learners using the app yet, so the model is trained on **simulated learners** playing
the real course (`simulate.py`): 48,000 of them, about 7.2 million answers. Each learner has hidden knowledge per
section, a general ability, a learning rate, a forgetting rate and a slip rate, plus uneven gaps: a per-section knack
or handicap (about 1 section in 10 hides a misconception) and a per-section learning speed. Answers follow item
response theory (multiple choice can be guessed, typed answers can't). Ideas, worked examples, hands-on 3D steps
and feedback raise knowledge, more so when the prerequisites are known; knowledge fades between sessions. Learners
follow the app's flow: practice, quizzes, unit tests with the 80% gate, testing out, review and retakes, smart
practice, the final exam, and dropping out.

The simulator also logs each learner's *hidden* knowledge. 600 extra learners, always the same ones, are kept out of
all training and used to compare models against what learners really know, not only against their answers.

The answers the app records on the device (`Tutor`, saved with PlayerPrefs) use the same format as the simulator's
log, including where each answer was given (practice, quiz, unit test, exam or smart practice), so real answers can
replace or extend the simulated ones later.

## Real students' answers

Everything above is measured on simulated learners, so `real_data.py` checks the approach on a public log of real students
practising math: the ASSISTments 2009-2010 skill builder data (corrected version) from the ASSISTments TestBed
([data page](https://sites.google.com/site/assistmentsdata/home/2009-2010-assistment-data/skill-builder-data-2009-2010);
Feng, Heffernan and Koedinger, 2009), 4,027 middle-school students and 282,927 first answers on 149 skills. Its terms
don't allow passing the data on, so it isn't in this repository: download it and give its path (`--csv`). Results are in
[report-real.md](report-real.md).

Predicting the next answer of students left out of training (5 folds):

| Model | AUC |
| --- | --- |
| Each skill's rate of right answers | 0.629 |
| Bayesian knowledge tracing, per skill | 0.715 |
| Performance factors analysis (right and wrong counts per skill) | 0.723 |
| Plain deep knowledge tracing (GRU, 64 units) | 0.741 |
| **The app's kind of model** (GRU with counts, question difficulty, a multiple-choice term, DKT+) | **0.758** |
| Performance factors analysis with question difficulty and the multiple-choice term | 0.761 |

So on real answers the app's model beats plain knowledge tracing and the usual baselines clearly, and ties the simplest
model that knows how hard each question is: most of what it knows beyond plain DKT comes from the question difficulty and
the counts, not from the network. That is a fair result for a small network on 4,000 students; it also says that a real
log from the app, when there is one, could train a simpler model just as well.

The same data checked the simulator. With its first rates, one answer said too little about the next: on typed answers,
right after a wrong answer on the same skill the simulated learners were right 55% of the time (real students 47%), after a
right one 71% (77%). Three rates changed (`simulate.py`): per-skill gaps are wider (a spread of 1.2 logits, was 0.7),
careless slips rarer (3% on average, was 7%), and the feedback after a wrong first answer teaches as much as after a right
one, not nearly twice as much. That brings the two to 49% and 74%, with the rate of right answers and the first answer on a
skill unchanged. One difference is left: real students improve more from their first answer to their second (60% to 67%,
the simulator 61% to 64%), perhaps because a skill builder teaches right inside its questions, where the app teaches
before them. The populations differ (middle school against calculus), so the check is for rates of the wrong size, not
for matching numbers. The data has no times, so forgetting couldn't be checked.

The Calculus 1 model was retrained on learners simulated with the new rates. On 1,500 held-out learners of Quill's with
the new rates, its error against hidden knowledge is 0.109 against 0.121 for the model before (next-answer AUC 0.705
against 0.700); on learners with the old rates both are as good (0.099 against 0.098). The other eight courses' models
were retrained the same way, and their errors fell by 10% to 12% ([table](#every-course-of-story-mode)).

## Explanations

Since **Teach the class**, most simulated learners also explain concepts (`simulate_explain.py`): after a unit, in the
middle of one, or before anything else, as somebody does who opens that lesson first. A quarter never do. Each of a
concept's four key ideas is something the learner has or hasn't, depending on their hidden knowledge and on a talent for
explaining of their own. They say part of what they have, sometimes hold a common mix-up, answer the students' questions,
and go back to the source, which lets them repeat an idea without knowing much more than before. The rules that turn all
this into answers are those of `Assets/FeelTheMath/Scripts/Learning/Explanation.cs`. What the learners say is heard by a
listener that misses and imagines things as often as the app's real one does with texts that AI agents wrote to test it
([Tools~/ExplainModel](../ExplainModel/README.md), `data/rates.json`). It understands some learners, and some of their
ideas, better than others, however often they say them, because that is how the real one fails: it never gets some
wordings. After the last change to the app's listener, a model trained with that one came out no better on the same
held-out learners, so the one trained just before it stayed.

`train_torch.py` trains the model on these 48,000 learners and on the 48,000 who only take the course, with the losses
described below. The kind of answer is an input now.
Answers from explanations teach the model only through the learners' hidden knowledge, because which of them get recorded
depends on how they turned out. [report-explain.md](report-explain.md) compares the result with the model before it, on
learners that neither has seen.

| 1,500 learners, 4,155 explanations | Model before, told nothing about the explanations | Model before, each idea counted as an ordinary answer | With explanations |
| --- | --- | --- | --- |
| Error on the concept just explained | 0.164 | 0.146 | 0.131 |
| The same for somebody who starts with this lesson | 0.235 | 0.221 | 0.177 |
| Estimate in the right band (below 50%, below 70%, above) | 51.6% | 53.9% | 58.7% |

The errors are distances between the estimate and the learner's hidden chance of solving a typed question. The bands are
those of the app's "Not yet", "Almost there" and "Yes", but the app also holds a yes back while the class is missing
something. For learners who
never explain anything the model is as good as before: 0.105 on every section they practised, against 0.106.

How well somebody explains is a guess of this simulation: nobody has measured it yet. Real explanations may say more or
less about what a learner can do.

## Lessons with Professor Quill

**Learn with Quill** in story mode asks one question at a time (the Socratic tutor skill, `Learning/Story/TutorSession.cs`).
Until now the model heard only its first tries, as smart practice. Now every answer reaches it with its kind: the placement,
a question about the skill in focus, the **retest** right after an explanation, a **review** without warning, the **simpler
question**, the **second try** after it or with a hint, the answer kept or changed when Quill **doubts** it, and the
**final**.

`simulate_tutor.py` has 24,000 learners study Calculus 1 in story mode with Quill's rules, ported from the app
(`--self-test` checks the port against the cases of `TutorTests.cs`). What they do follows what the method rests on: right
after an explanation they can often repeat it, whether they keep it or not (a lift that fades within the hour, which isn't
knowledge); a hint makes the next try easier; whoever guessed often gives in to a doubt, whoever knew doesn't; and they say
"I don't know" when they can't. Some read the lesson first, some go straight to Quill, some use Quill for some topics only,
and the written exams of each topic follow. `train_tutor.py` (JAX, on the CPU) trains on them and on the 96,000 learners
from before.

Quill reads the model back where it covers the course (`ModelPolicy` in `simulate_tutor.py` has the same rules as the app):

- A skill the placement didn't ask about starts where the model puts it (2 from 60%, 1 from 35%, else 0), from all
  answers so far, rather than one under the lower of its neighbours.
- Only with `TutorSession.ModelPicksReviews` (off in the app since the rates were set against real answers, see below): a
  review takes the skill from before that the model rates lowest, rather than the one that waited longest, and it comes
  early, without waiting for every fourth question, when one of them drops under 45%.
- A 4 ("on your own") also needs an estimate of 60%: if not, one more right answer first, once.
- When every skill is at the goal, the model gives the chance of passing the final. Under 50%, it offers one more question
  about the weakest skill first.

[report-tutor.md](report-tutor.md) compares the model before (told about tutor answers as the app told it until now: first
tries only, as smart practice) with the new one on 1,500 held-out learners of Quill's, and Quill with and without the model
on 1,200 new learners who study every way from the same start:

| | Model before | New model |
| --- | --- | --- |
| Next-answer AUC, first tries | 0.661 | 0.682 |
| Error against hidden knowledge, every skill practised | 0.108 | 0.098 |
| Skills the placement didn't ask about: start level against hidden knowledge (correlation) | 0.37 (the rules) | 0.65 |

The error right after every kind of tutor answer is lower than before, and after a right answer the estimate is within 0.04
of the hidden knowledge for every kind. For learners who never meet Quill the new model is as good as before (on 600 held-out
learners of each group from before: AUC 0.687 and 0.685 both times, error 0.104 against 0.105 and 0.109 against 0.110).

Quill with the model, on 3,200 new learners who study every way from the same start:

| Quill | First final passed | Finals per topic | Knowledge at the first final | Topics passed per learner |
| --- | --- | --- | --- | --- |
| By the rules alone | 40% | 2.73 | 0.642 | 2.19 |
| With the model, a 4 held back up to twice | 47% | 2.24 | 0.674 | 2.08 |
| With the model, a 4 held back once | 44% | 2.42 | 0.661 | 2.14 |
| **The same, and early reviews (the app)** | 45% | 2.32 | 0.668 | 2.15 |

Almost all of the gain comes from the 4 that waits for the model. Every extra question costs, though: some learners give up
before the next topic. Holding a 4 back twice passed 5% fewer topics than the rules, once only 2%, so the app holds it once.
The placement and the reviews from the model change little there, though the placement is far closer to what learners know.

With the simulator's rates set against real answers (see [Real students' answers](#real-students-answers)), on 3,200 new
learners ([report-tutor.md](report-tutor.md)):

| Quill | Topics with a final | First final passed | Finals per topic | Knowledge at the first final |
| --- | --- | --- | --- | --- |
| By the rules alone | 7,646 | 43% | 2.66 | 0.652 |
| **With the model, the rules pick the reviews (the app)** | 7,187 | 47% | 2.26 | 0.675 |
| The same, and the model picks the reviews (early too) | 6,505 | 51% | 2.03 | 0.693 |

On these learners the model's reviews go deeper, but learners give up sooner: about 9% fewer topics reached a final, and
8% fewer units were passed (6,054 against 6,590). So the rules pick the reviews again (`TutorSession.ModelPicksReviews`,
off). The tables above and below are from the simulator's first rates.

Choosing which skill to review changed little, but choosing when did: reviewing early when a skill from before drops under
45% passed about 1.3 points more first finals, with about 0.1 fewer finals per topic and as many topics passed, on two
separate sets of 3,200 learners. Early at 55% went deeper but cost topics; skipping a review when everything is above 70%
or 80% changed nothing.

Letting the model start a skill the placement didn't ask about at 3, from 70% or 80%, changed nothing beyond the noise
(`ModelPolicy.PLACE_THREE`, off): only topics with more than five lessons have such skills.

Suggesting the next skill by the model, the one it rates highest or lowest, instead of the first below the goal in lesson
order, changed nothing beyond the noise (`ModelPolicy.SUGGEST`, off).

The same settings in harder courses, on 3,200 learners each: in Differential Equations (90% to pass) the model is better on
everything, topics passed too (1.10 against 1.08 per learner; first finals passed 16% against 13%). In Calculus 2 (80%) it
makes learners know more at the first final (0.68 against 0.66) with fewer finals (3.7 against 4.3 per topic), but 3 to 5%
fewer topics are passed, in two sets of learners. A lower bar for the 4 there (50%) halves both the gain and the cost, so the
app keeps one bar for every course.

One right answer rarely moves the chance to pass much: the final asks about every skill. On 160 held-out learners each of
Calculus 1, Calculus 2, Linear Algebra 1 and 2, with the chance under 50%, a right review answer left it no higher in whole
percent in 62 to 84% of cases. The simulated learners' true chance moves as little (0.001 to 0.002 on average, the model's
0.000 to 0.004), so the estimate isn't wrong, and the app explains it on the map instead of changing the number.

A fast track didn't help either: letting one right answer from memory raise a level where the model is at least 65%, 70%,
75%, 80%, 85% or 90% sure changed nothing beyond the noise (`ModelPolicy.FAST_AT`, off).

A model twice as wide (128 units, `--hidden 128`) came out a little better on the same held-out learners (AUC 0.684
against 0.682, error 0.096 against 0.098), but it is 2.6 times the size and work on the headset, so the 64-unit one ships.

The first round of training, without the count weights and without a loss on the skill being asked, trusted a right answer
right after an explanation too much (0.62 after a right retest, against 0.51 hidden knowledge) and wasn't shipped.

## Every course of story mode

Quill teaches all nine courses of story mode, so each of the other eight has a model of its own:
`Resources/StudentModel/<id>-student-model.json` (precalc, stats, calc2, calc3, linalg1, linalg2, ode, em). The app loads one
when a course first needs it, saves its answers apart from Calculus 1's, and Quill reads it as above. The course map's pass
chances and smart practice use it too.

Each is trained the same way, on that course: `FTM_COURSE=<id>` makes the simulators and the trainer use
`data/<id>/course.json` (exported with `dotnet run --project "Tools~/CourseExport" -- <path> <id>`), its units, and its grade in
story mode (70%, 80% or 90%). In those courses each unit builds on the one before, and no section counts as hands-on. 48,000
learners take the course and 24,000 study it with Quill (half as many gave every course a slightly worse model, by about
0.002 AUC and 0.002 error); nobody explains to the class there yet. On held-out learners of Quill's, against Quill's rules for
the skills the placement didn't ask about. All eight were retrained with the rates set against real answers; "was" is the
model before, on the same 1,500 learners with the new rates:

| Course | Next-answer AUC, first tries | Error against hidden knowledge | Placement: unasked skills against hidden knowledge |
| --- | --- | --- | --- |
| Calculus 2 (`calc2`) | 0.714 (was 0.708) | 0.099 (was 0.111) | 0.58 (0.30 by the rules) |
| Pre-calculus (`precalc`) | 0.709 (was 0.704) | 0.104 (was 0.117) | 0.55 (0.35 by the rules) |
| Statistics (`stats`) | 0.705 (was 0.700) | 0.101 (was 0.113) | asks about every skill |
| Calculus 3 (`calc3`) | 0.711 (was 0.707) | 0.097 (was 0.109) | asks about every skill |
| Linear Algebra 1 (`linalg1`) | 0.714 (was 0.710) | 0.096 (was 0.108) | asks about every skill |
| Linear Algebra 2 (`linalg2`) | 0.718 (was 0.713) | 0.089 (was 0.101) | asks about every skill |
| Differential Equations (`ode`) | 0.719 (was 0.715) | 0.089 (was 0.101) | asks about every skill |
| Applied Electromagnetism (`em`) | 0.719 (was 0.715) | 0.089 (was 0.101) | asks about every skill |

Topics with five lessons get a placement question about every skill, so there the model doesn't place anything. The
simulation knows only how a course is built (units, lessons, how many questions and of which kind), not what the questions
say, so courses built the same way get the same learners: the last two are such a pair.

## How it's trained, and what was tried

This is about the model before **Teach the class**. The present one uses the same settings, and is also told the kind of
answer.

Because the data is simulated, training can use what a real log can't show: the simulator's true chance of each
answer being right, and each learner's hidden knowledge. The shipped model is trained on both, in addition to the
right / wrong answers: cross-entropy against the true chance of each answer (soft targets, which have the same
expected gradient as the 0/1 outcome with far less noise), plus a second loss that pulls every section's mastery
estimate, before every answer, toward the learner's hidden knowledge.

The fuller training pass compared these on the 600 held-out learners ([comparison.md](comparison.md)):

| Change | Result |
| --- | --- |
| 4 times the data (12,000 to 48,000 learners) | About the same: AUC 0.677 to 0.680, mastery error unchanged |
| 128 hidden units instead of 64 | About the same |
| Soft targets (the true chance of each answer) | Clearly better: mastery error 0.130 to 0.108, pass-chance correlation 0.73 to 0.81 |
| Telling the model the kind of question (practice, quiz, test, ...) | No gain, so that model doesn't use it (`--kind-input`) |
| Also training mastery against hidden knowledge | Best: mastery error 0.106, correlation 0.73, pass-chance error 0.094, correlation 0.83 (shipped) |
| The same at 128 units | A little better again (pass-chance error 0.090, correlation 0.84), but 2.6 times the size and work, so not shipped |

[report.md](report.md) has that model's own test results and calibration, and
[policy-report.md](policy-report.md) compares ways of picking smart-practice questions.

## Rebuild it

```
pip install -r "Tools~/StudentModel/requirements.txt"
dotnet run --project "Tools~/CourseExport" -- "Tools~/StudentModel/data/course.json"   # after changing the course
cd "Tools~/StudentModel"
python3 simulate.py            # 48,000 learners with hidden knowledge, 4 processes, about 3 minutes (data/sim.npz, 150 MB)
python3 simulate_explain.py    # 48,000 more, most of whom also explain, 4 processes, about 15 minutes (data/sim_explain.npz, 150 MB)
python3 train_torch.py         # 16 epochs with PyTorch, a few minutes on a graphics card; writes data/explain-student-model.json
cp ../../Assets/FeelTheMath/Resources/StudentModel/calc1-student-model.json data/before.json
python3 train_torch.py --compare-only data/before.json data/explain-student-model.json   # writes report-explain.md
cp data/explain-student-model.json ../../Assets/FeelTheMath/Resources/StudentModel/calc1-student-model.json   # when it is better
python3 evaluate_policy.py     # compares ways of picking practice questions; writes policy-report.md
python3 simulate_tutor.py      # 24,000 learners who study with Quill, 4 processes, about 20 minutes (data/sim_tutor.npz, 290 MB)
python3 train_tutor.py         # all three groups, with JAX on the CPU, about 45 minutes; writes data/tutor-student-model.json
python3 evaluate_tutor.py data/before.json data/tutor-student-model.json   # writes report-tutor.md
python3 real_data.py --csv skill_builder_data_corrected.csv   # real students' answers (ASSISTments, not in the repo), about 25 minutes; writes report-real.md
dotnet test "../MathsTests"    # checks that the C# model matches and behaves sensibly
```

`simulate_explain.py` needs `../ExplainModel/data/rates.json`, which training the explanation model writes. The model before
**Teach the class**, and the experiments in the table above, learned only from the learners of `simulate.py`:

```
python3 train.py --epochs 16 --out data/course-only.json   # with JAX, about 15 minutes on 4 CPU cores; writes report.md, too
python3 compare.py data/course-only.json other.json --out comparison.md
```

Changing the course (adding a section or question) needs a retrain: `ModelCoversEveryQuestionAndSection` fails until
then. A question the model doesn't know still works in the app, just without its own difficulty.
