# Student model: training pipeline

Feel the Math ships a small trained model that watches every answer in the Calculus 1 course and estimates what the
learner knows: for each of the 52 sections, the chance they would get a fresh typed question right. The app uses it
on the headset, offline, for:

- **Pass chance** on the course map: the chance of 80%+ on each unit test if taken now.
- **Smart practice** (menu): 10 questions at a time from the sections the model rates lowest, with the section's
  idea shown again when an estimate is very low, and each estimate shown before and after your answer.
- **What the model thinks you know**: a block per section, orange to green, at the start of smart practice.
- **Where you are** at the end of a unit: pass chance and the two weakest sections.

## The model

Deep knowledge tracing (Piech et al., 2015) with a GRU of 64 units, plus per-section counts of right and wrong
answers (as in performance factors analysis, so one weak section stands out in a strong record) and the DKT+
regularisers (Yeung and Yeung, 2018) that keep a wrong answer from raising an estimate. Inputs per answer: skill,
right or wrong, multiple choice or typed, and days since the last answer (for forgetting). The output adds each
question's difficulty and a bonus for guessable multiple choice. About 40,000 numbers, 400 KB of JSON, and well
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

## How it's trained, and what was tried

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
| Telling the model the kind of question (practice, quiz, test, ...) | No gain, so the shipped model doesn't use it (`--kind-input`) |
| Also training mastery against hidden knowledge | Best: mastery error 0.106, correlation 0.73, pass-chance error 0.094, correlation 0.83 (shipped) |
| The same at 128 units | A little better again (pass-chance error 0.090, correlation 0.84), but 2.6 times the size and work, so not shipped |

[report.md](report.md) has the shipped model's own test results and calibration, and
[policy-report.md](policy-report.md) compares ways of picking smart-practice questions.

## Rebuild it

```
pip install -r requirements.txt
dotnet run --project "Tools~/CourseExport" -- "Tools~/StudentModel/data/course.json"   # after changing the course
cd "Tools~/StudentModel"
python3 simulate.py            # 48,000 learners with hidden knowledge, 4 processes, about 3 minutes (data/sim.npz, 150 MB)
python3 train.py               # the shipped settings, 16 epochs, about 15 minutes on 4 CPU cores; writes the model and report.md
python3 compare.py ../../Assets/FeelTheMath/Resources/StudentModel/calc1-student-model.json other.json --out comparison.md
python3 evaluate_policy.py     # compares ways of picking practice questions; writes policy-report.md
dotnet test "../MathsTests"    # from Tools~: checks the C# model matches and behaves sensibly
```

Changing the course (adding a section or question) needs a retrain: `ModelCoversEveryQuestionAndSection` fails until
then. A question the model doesn't know still works in the app, just without its own difficulty.
