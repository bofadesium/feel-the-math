# Student model report

Written by `train.py`. The model is a GRU deep-knowledge-tracing network (64 hidden units, plus per-skill right and wrong counts and the DKT+ regularisers) trained on
10200 simulated learners (1811920 answers in the whole data set), 16 epochs.
Validation used 600 learners and the test 1200 learners that the model never saw.

## Predicting the next answer (test learners)

AUC is the chance that the model rates a right answer above a wrong one (0.5 is guessing, 1.0 is perfect).

| Model | AUC |
| --- | --- |
| **This model (GRU knowledge tracing)** | **0.6708** |
| Performance factors analysis (logistic regression on per-skill right / wrong counts) | 0.6571 |
| Question difficulty only | 0.6037 |
| Ceiling: the simulator's true chance of each answer | 0.7513 |

Test log-loss: 0.6021. Answers are noisy (guesses and slips), so even the true probabilities can't reach 1.0.

## Mastery estimates against what the learner really knows

The simulator knows each learner's hidden chance of answering a fresh typed question on every skill. For held-out
learners, after every answer, the model's mastery estimate for every skill they have practised was compared with
that hidden truth:

| Estimate | Mean error |
| --- | --- |
| **This model** | **0.130** |
| The learner's own average on that skill so far | 0.141 |

Correlation between the model's estimate and the truth: **0.571**.

## Calibration (held-out learners)

When the model says "70%", about 70% of those answers should be right.

| Predicted | Answers | Mean predicted | Actually right |
| --- | --- | --- | --- |
| 0.0–0.1 | 74 | 0.07 | 0.35 |
| 0.1–0.2 | 388 | 0.16 | 0.42 |
| 0.2–0.3 | 1475 | 0.26 | 0.36 |
| 0.3–0.4 | 4164 | 0.36 | 0.39 |
| 0.4–0.5 | 8735 | 0.46 | 0.46 |
| 0.5–0.6 | 14379 | 0.55 | 0.57 |
| 0.6–0.7 | 20077 | 0.65 | 0.66 |
| 0.7–0.8 | 24212 | 0.75 | 0.75 |
| 0.8–0.9 | 16456 | 0.84 | 0.83 |
| 0.9–1.0 | 2656 | 0.93 | 0.88 |
