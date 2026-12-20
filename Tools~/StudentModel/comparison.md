# Comparing student models

Written by `compare.py`. Every model below is scored on the same 600 held-out learners, 92753 answers: simulated learners whose hidden
knowledge is logged and that no model trains on, whatever data set it was trained on.

- **AUC** and **log-loss**: predicting each next answer (higher AUC and lower log-loss are better).
- **Mastery error**: after every answer, the mean gap between the model's estimate and the learner's real chance of a
  right typed answer, over every section already practised. **Mastery corr.** is the correlation of the two.
- **Pass-chance error**: at the end of each learner's record, the gap between the predicted chance of mastering each
  started unit's test (80%) and the chance computed from the hidden truth.

| Model | Hidden units | Trained on (learners) | AUC | Log-loss | Mastery error | Mastery corr. | Pass-chance error | Pass-chance corr. |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| First model (0/1 answers only) | 64 | 10200 | 0.6767 | 0.5934 | 0.1298 | 0.571 | 0.1173 | 0.726 |
| 4x data | 64 | 40800 | 0.6799 | 0.5908 | 0.1301 | 0.575 | 0.1145 | 0.740 |
| 4x data, 128 units | 128 | 40800 | 0.6795 | 0.5910 | 0.1303 | 0.578 | 0.1114 | 0.748 |
| 4x data, soft targets | 64 | 40800 | 0.6869 | 0.5843 | 0.1076 | 0.710 | 0.0988 | 0.808 |
| 4x data, soft targets, question kind as input | 64 | 40800 | 0.6872 | 0.5841 | 0.1076 | 0.708 | 0.0992 | 0.808 |
| **4x data, soft targets, mastery trained on hidden knowledge (shipped)** | 64 | 40800 | 0.6862 | 0.5848 | 0.1056 | 0.729 | 0.0938 | 0.833 |
| The same at 128 units | 128 | 40800 | 0.6868 | 0.5844 | 0.1049 | 0.735 | 0.0904 | 0.843 |

The 128-unit version of the shipped recipe is a little better on every measure (most on the pass chance), but it is
2.6 times the size (1 MB of JSON) and 2.5 times the work per answer, which the headset pays when the app starts and
replays your saved answers. For gains this small the app keeps the 64-unit model; `python3 train.py --hidden 128`
builds the other one.
