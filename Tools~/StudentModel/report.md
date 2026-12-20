# Student model report

Written by `train.py`. The model is a GRU deep-knowledge-tracing network (64 hidden units, plus per-skill right
and wrong counts and the DKT+ regularisers) trained on 40800 simulated learners (7244804 answers in the whole data
set), 16 epochs. It was trained against the simulator's true chance of each answer (soft targets) rather than the 0/1
outcome, and with its mastery estimates also trained against the learners' hidden knowledge (weight 1.0). Validation
used 2400 learners and the test 4800 learners that the model never saw. For a comparison of the models tried, on one
fixed set of held-out learners, see [comparison.md](comparison.md).

## Predicting the next answer (test learners)

AUC is the chance that the model rates a right answer above a wrong one (0.5 is guessing, 1.0 is perfect).

| Model | AUC |
| --- | --- |
| **This model (GRU knowledge tracing)** | **0.6834** |
| Performance factors analysis (logistic regression on per-skill right / wrong counts) | 0.6584 |
| Question difficulty only | 0.6061 |
| Ceiling: the simulator's true chance of each answer | 0.7519 |

Test log-loss: 0.5864. Answers are noisy (guesses and slips), so even the true probabilities can't reach 1.0.

## Mastery estimates against what the learner really knows

The simulator knows each learner's hidden chance of answering a fresh typed question on every skill. For held-out
learners, after every answer, the model's mastery estimate for every skill they have practised was compared with
that hidden truth:

| Estimate | Mean error |
| --- | --- |
| **This model** | **0.106** |
| The learner's own average on that skill so far | 0.141 |

Correlation between the model's estimate and the truth: **0.729**.

## Calibration (held-out learners)

When the model says "70%", about 70% of those answers should be right.

| Predicted | Answers | Mean predicted | Actually right |
| --- | --- | --- | --- |
| 0.1–0.2 | 81 | 0.18 | 0.11 |
| 0.2–0.3 | 1156 | 0.26 | 0.27 |
| 0.3–0.4 | 4082 | 0.36 | 0.37 |
| 0.4–0.5 | 8737 | 0.46 | 0.46 |
| 0.5–0.6 | 14853 | 0.55 | 0.56 |
| 0.6–0.7 | 21258 | 0.65 | 0.66 |
| 0.7–0.8 | 24548 | 0.75 | 0.76 |
| 0.8–0.9 | 16329 | 0.84 | 0.84 |
| 0.9–1.0 | 1572 | 0.92 | 0.93 |
