# Student model with Professor Quill

Written by `evaluate_tutor.py`. All learners are simulated (`simulate_tutor.py`); no model has seen the ones used here.

## 1500 held-out learners of Quill's, 527792 answers

The error is the mean distance between the estimate and the learner's hidden chance of solving a fresh typed question, over every skill already practised, after every answer.

| Model | Next-answer AUC, first tries | Next-answer AUC, every answer | Error on every skill practised |
| --- | --- | --- | --- |
| before, as the app recorded tutor answers until now | 0.6610 | not told | 0.1077 |
| **new, every answer with its kind** | 0.6823 | 0.6722 | 0.0976 |

## Right after one answer of each kind

The estimate of the answer's skill right after it, against the learner's hidden knowledge of that skill then: the mean error over all answers of the kind, and the mean estimate after a right one. The model before wasn't told about second tries and doubts at all, so there its estimate is the one from before them.

| Kind | Answers | Error, model before | Error, new model | After a right one: model before | New model | Hidden knowledge |
| --- | --- | --- | --- | --- | --- | --- |
| tutor placement | 15654 | 0.152 | 0.139 | 0.60 | 0.58 | 0.59 |
| tutor question | 142268 | 0.117 | 0.106 | 0.60 | 0.59 | 0.59 |
| tutor retest | 32815 | 0.121 | 0.108 | 0.54 | 0.55 | 0.51 |
| tutor review | 38523 | 0.101 | 0.090 | 0.67 | 0.68 | 0.68 |
| tutor simpler question | 36483 | 0.116 | 0.100 | 0.54 | 0.51 | 0.52 |
| tutor second try | 58369 | 0.118 | 0.099 | 0.52 | 0.52 | 0.51 |
| tutor doubt | 70426 | 0.114 | 0.105 | 0.55 | 0.55 | 0.55 |
| tutor final | 37390 | 0.088 | 0.078 | 0.70 | 0.69 | 0.68 |

## What Quill's levels mean

When Quill's rules give a skill a level: the learner's hidden knowledge of it then, and the new model's estimate.

| Level | Times | Hidden knowledge | New model | Estimate under 60% |
| --- | --- | --- | --- | --- |
| 1 (heard of it) | 2203 | 0.43 | 0.44 | 87% |
| 2 (can follow) | 6060 | 0.47 | 0.48 | 81% |
| 3 (with some help) | 19482 | 0.56 | 0.57 | 60% |
| 4 (on your own) | 27583 | 0.64 | 0.64 | 38% |

## Skills the placement doesn't ask about

After the placement, a skill it didn't ask about gets a level: one less than the lower neighbour by the rules, or where the new model puts it (2 from 60%, 1 from 35%, else 0). The learners' hidden knowledge of those skills:

| Start level | By the rules | Hidden knowledge | By the model | Hidden knowledge |
| --- | --- | --- | --- | --- |
| 0 | 4500 | 0.41 | 1686 | 0.25 |
| 1 | 1536 | 0.60 | 2787 | 0.44 |
| 2 | 335 | 0.70 | 1898 | 0.70 |

Correlation with hidden knowledge: 0.37 for the rules, **0.65 for the model**.

## Quill with and without the model: 1200 new learners, each studied every way from the same start

Per topic studied with Quill. A final is Quill's last questions (one typed question per skill and one about all of them, 70% to pass); the written exams of the topic come after it either way. Hidden knowledge is the mean chance on a fresh typed question of the topic's skills.

| Quill | Topics | First final passed | Finals per topic | Answers until the final is passed | Hidden knowledge at the first final |
| --- | --- | --- | --- | --- | --- |
| Quill by the rules alone | 2948 | 39% | 2.87 | 186 | 0.639 |
| **Quill with the model (the app)** | 2710 | 46% | 2.30 | 217 | 0.673 |
| only: unasked skills placed by the model | 2899 | 39% | 2.77 | 181 | 0.643 |
| only: the review the model rates lowest | 2891 | 40% | 2.80 | 187 | 0.641 |
| only: a 4 waits for the model | 2712 | 46% | 2.29 | 203 | 0.676 |
| only: once more before an unlikely final | 2844 | 40% | 2.71 | 187 | 0.645 |
