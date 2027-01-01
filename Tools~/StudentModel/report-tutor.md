# Student model with Professor Quill

Written by `evaluate_tutor.py`. All learners are simulated (`simulate_tutor.py`); no model has seen the ones used here.

## 1500 held-out learners of Quill's, 518399 answers

The error is the mean distance between the estimate and the learner's hidden chance of solving a fresh typed question, over every skill already practised, after every answer.

| Model | Next-answer AUC, first tries | Next-answer AUC, every answer | Error on every skill practised |
| --- | --- | --- | --- |
| before, as the app recorded tutor answers until now | 0.6824 | not told | 0.1280 |
| **new, every answer with its kind** | 0.7054 | 0.6958 | 0.1090 |

## Right after one answer of each kind

The estimate of the answer's skill right after it, against the learner's hidden knowledge of that skill then: the mean error over all answers of the kind, and the mean estimate after a right one. The model before wasn't told about second tries and doubts at all, so there its estimate is the one from before them.

| Kind | Answers | Error, model before | Error, new model | After a right one: model before | New model | Hidden knowledge |
| --- | --- | --- | --- | --- | --- | --- |
| tutor placement | 15281 | 0.176 | 0.164 | 0.64 | 0.62 | 0.63 |
| tutor question | 138036 | 0.146 | 0.115 | 0.62 | 0.58 | 0.58 |
| tutor retest | 36616 | 0.160 | 0.109 | 0.55 | 0.51 | 0.47 |
| tutor review | 37443 | 0.120 | 0.099 | 0.69 | 0.71 | 0.72 |
| tutor simpler question | 37942 | 0.147 | 0.101 | 0.54 | 0.46 | 0.47 |
| tutor second try | 63167 | 0.151 | 0.100 | 0.52 | 0.48 | 0.47 |
| tutor doubt | 67933 | 0.143 | 0.113 | 0.57 | 0.53 | 0.53 |
| tutor final | 33544 | 0.107 | 0.084 | 0.71 | 0.71 | 0.70 |

## What Quill's levels mean

When Quill's rules give a skill a level: the learner's hidden knowledge of it then, and the new model's estimate.

| Level | Times | Hidden knowledge | New model | Estimate under 60% |
| --- | --- | --- | --- | --- |
| 1 (heard of it) | 2419 | 0.35 | 0.38 | 92% |
| 2 (can follow) | 6257 | 0.41 | 0.43 | 86% |
| 3 (with some help) | 19198 | 0.55 | 0.55 | 60% |
| 4 (on your own) | 25672 | 0.64 | 0.63 | 41% |

## Skills the placement doesn't ask about

After the placement, a skill it didn't ask about gets a level: one less than the lower neighbour by the rules, or where the new model puts it (2 from 60%, 1 from 35%, else 0). The learners' hidden knowledge of those skills:

| Start level | By the rules | Hidden knowledge | By the model | Hidden knowledge |
| --- | --- | --- | --- | --- |
| 0 | 4204 | 0.43 | 1575 | 0.27 |
| 1 | 1635 | 0.60 | 2865 | 0.46 |
| 2 | 363 | 0.68 | 1762 | 0.72 |

Correlation with hidden knowledge: 0.30 for the rules, **0.57 for the model**.

## Quill with and without the model: 3200 new learners, each studied every way from the same start

Per topic studied with Quill. A final is Quill's last questions (one typed question per skill and one about all of them, 70% to pass); the written exams of the topic come after it either way. Hidden knowledge is the mean chance on a fresh typed question of the topic's skills.

| Quill | Topics | First final passed | Finals per topic | Answers until the final is passed | Hidden knowledge at the first final |
| --- | --- | --- | --- | --- | --- |
| Quill by the rules alone | 7646 | 43% | 2.66 | 185 | 0.652 |
| **Quill with the model (the app)** | 7187 | 47% | 2.26 | 206 | 0.675 |
| the same, and the model picks the reviews (off in the app) | 6505 | 51% | 2.03 | 211 | 0.693 |
| only: unasked skills placed by the model | 7498 | 42% | 2.69 | 187 | 0.651 |
| only: the review the model rates lowest | 7178 | 48% | 2.25 | 193 | 0.678 |
| only: a 4 waits for the model | 7152 | 47% | 2.29 | 198 | 0.674 |
| only: once more before an unlikely final | 7318 | 44% | 2.54 | 189 | 0.658 |
