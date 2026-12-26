# Student model with explanations

Written by `train_torch.py --compare-only`. All learners are simulated (`simulate_explain.py`), and no model has seen the ones used here. Errors are mean distances to the learner's hidden chance of solving a typed question. The bands are those of the verdict: below 50%, below 70%, and above; what the app says is also held back by what the class has heard.

## 1500 held-out learners, 4155 explanations

| Model | Next-answer AUC | Error on every section practised | Error on the concept just explained | The same, nothing else answered before | Estimate in the right band |
| --- | --- | --- | --- | --- | --- |
| shipped before, without the explanations | 0.6835 | 0.1125 | 0.1641 | 0.2348 | 51.6% |
| shipped before, with each idea as an ordinary answer | 0.6815 | 0.1122 | 0.1457 | 0.2205 | 53.9% |
| **with explanations** | 0.6852 | 0.1076 | 0.1308 | 0.1769 | 58.7% |

## 600 held-out learners who never explain anything (those of comparison.md)

| Model | Next-answer AUC | Error on every section practised |
| --- | --- | --- |
| shipped before | 0.6862 | 0.1056 |
| **with explanations** | 0.6872 | 0.1046 |

## Is the estimate right after an explanation?

| The model says | Explanations | Mean estimate | Their hidden knowledge |
| --- | --- | --- | --- |
| 20% to 30% | 86 | 0.27 | 0.28 |
| 30% to 40% | 263 | 0.35 | 0.35 |
| 40% to 50% | 472 | 0.45 | 0.44 |
| 50% to 60% | 721 | 0.55 | 0.55 |
| 60% to 70% | 1008 | 0.65 | 0.65 |
| 70% to 80% | 1057 | 0.75 | 0.76 |
| 80% to 90% | 494 | 0.84 | 0.83 |
| 90% to 100% | 47 | 0.92 | 0.92 |

## Somebody who opens the lesson first

What the model makes of a first explanation when it knows nothing else about the learner.

| Ideas said unasked | In | Learners | The model's estimate | Their hidden knowledge |
| --- | --- | --- | --- | --- |
| 0 of 4 | own words | 72 | 0.36 | 0.41 |
| 1 of 4 | own words | 108 | 0.48 | 0.48 |
| 2 of 4 | own words | 72 | 0.58 | 0.56 |
| 3 of 4 | own words | 26 | 0.66 | 0.66 |
| 0 of 4 | ready sentences | 16 | 0.32 | 0.35 |
| 1 of 4 | ready sentences | 34 | 0.37 | 0.31 |
| 2 of 4 | ready sentences | 39 | 0.45 | 0.46 |
| 3 of 4 | ready sentences | 45 | 0.57 | 0.56 |
| 4 of 4 | ready sentences | 28 | 0.59 | 0.63 |
