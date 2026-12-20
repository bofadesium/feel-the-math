# Smart practice: which questions to pick

Written by `evaluate_policy.py`. 500 simulated learners each worked through units 1 to 3, took a two-day
break, then did one smart-practice session of 20 questions. Each policy started from an exact copy of the
same learner. Scores are the learners' hidden true chance of a right typed answer, averaged over each unit's
sections (the expected unit-test score), right after the session.

| Policy | Mean true score, units 1-3 | Gain over no practice | Gain vs random (paired) | Weakest unit | Chance to pass a unit test |
| --- | --- | --- | --- | --- | --- |
| none | 0.569 ± 0.008 | +0.0000 | -0.0138 ± 0.0003 | 0.515 | 16.8% |
| random | 0.583 ± 0.008 | +0.0138 | +0.0000 ± 0.0000 | 0.529 | 18.1% |
| own-average | 0.582 ± 0.008 | +0.0135 | -0.0003 ± 0.0002 | 0.532 | 18.2% |
| model-weakest | 0.583 ± 0.008 | +0.0142 | +0.0004 ± 0.0002 | 0.531 | 18.5% |
| model-zone | 0.584 ± 0.008 | +0.0148 | +0.0010 ± 0.0001 | 0.530 | 18.4% |
| model-ready | 0.583 ± 0.008 | +0.0139 | +0.0001 ± 0.0002 | 0.530 | 18.5% |

Predicting the chance of passing each unit test (80%) from the model's estimates: mean error 0.073, correlation 0.868 with the hidden truth (mean predicted 15.3%, mean true 18.5%).

The model-zone policy gains 1.07x what random practice gains, and the
model-weakest policy 1.03x. The app uses model-weakest (the
section the model rates lowest, never three times running): it does as well as any policy here and is the easiest
for a learner to understand ("your weakest section"). When that estimate is very low, the app shows the section's
idea again before the question.

**What this shows honestly:** in this simulator, *which* section you practise matters much less than practising at
all: every policy gains about the same, and the model's picks beat random by well under one point. The model's real
value here is the estimate itself: it knows what a learner knows about twice as accurately as their own running
average (see report.md), and it predicts the chance of passing a unit test closely enough to tell a learner whether
to take the test now or practise first. Real learners may differ from the simulator; logging real answers (which
the app now does on the device) is how to find out.
