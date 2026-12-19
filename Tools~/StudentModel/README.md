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

Deep knowledge tracing (Piech et al., 2015) with a GRU of 64 units, plus the DKT+ regularisers (Yeung and Yeung,
2018) that keep a wrong answer from raising an estimate. Inputs per answer: skill, right or wrong, multiple choice or
typed, and days since the last answer (for forgetting). The output adds each question's difficulty and a bonus for
guessable multiple choice. About 40,000 numbers, 400 KB of JSON, and well under a millisecond per answer in C#.

`model.py` is the reference forward pass. `Assets/FeelTheMath/Scripts/Learning/StudentModel.cs` is the same
computation in C#; `StudentModelTests.MatchesThePythonReference` checks them against each other to 1e-4.

## Training data

There are no logs of real learners using the app yet, so the model is trained on **simulated learners** playing
the real course (`simulate.py`). Each learner has hidden knowledge per section, a general ability, a learning rate,
a forgetting rate and a slip rate. Answers follow item response theory (multiple choice can be guessed, typed
answers can't). Ideas, worked examples, hands-on 3D steps and feedback raise knowledge, more so when the
prerequisites are known; knowledge fades between sessions. Learners follow the app's flow: practice, quizzes, unit
tests with the 80% gate, testing out, review and retakes, smart practice, the final exam, and dropping out.

The simulator also logs each learner's *hidden* knowledge, so the model is checked against what learners really
know, not only against their answers. See [report.md](report.md) and [policy-report.md](policy-report.md).

The answers the app records on the device (`Tutor`, saved with PlayerPrefs) use the same format, so real answers
can replace or extend the simulated ones later.

## Rebuild it

```
pip install -r requirements.txt
dotnet run --project "Tools~/CourseExport" -- "Tools~/StudentModel/data/course.json"   # after changing the course
cd "Tools~/StudentModel"
python3 simulate.py            # 12,000 learners, about 2 million answers, 1 minute
python3 train.py               # 16 epochs, about 4 minutes on 4 CPU cores; writes the model and report.md
python3 evaluate_policy.py     # compares ways of picking practice questions; writes policy-report.md
dotnet test "../MathsTests"    # from Tools~: checks the C# model matches and behaves sensibly
```

Changing the course (adding a section or question) needs a retrain: `ModelCoversEveryQuestionAndSection` fails until
then. A question the model doesn't know still works in the app, just without its own difficulty.
