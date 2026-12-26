# The explanation model: test results

Written by `train.py`. A point counts as heard when the model is at least 50% sure, or 20% for the one a student has just asked about.

Trained on 7263 sentences, 3832 short answers and 589 whole explanations written by a local language model, on 519 texts from `concepts.py` and `train.py`, and on 117 sentences that say the opposite of a misunderstanding because `train.py` took a "not" out of it or put one in: 10000 steps of 128 explanations. What it aimed at was 80% what 6 models trained before thought on average, and 20% the labels. The file is 1.29 MB.

"Typed" is the text as it was written. "Heard" is what Windows' own speech recognizer wrote down when a computer voice read the same text out, with all its mistakes.

| Tested on | Typed: precision | recall | F1 | Heard: precision | recall | F1 | Decisions |
|---|---|---|---|---|---|---|---|
| **Explanations, blind test: key ideas** | 83.1% | 69.2% | 0.755 | 79.4% | 64.1% | 0.709 | 190 |
| **Explanations, blind test: misunderstandings** | 62.5% | 62.5% | 0.625 | 77.8% | 43.8% | 0.560 | 96 |
| **Short answers, blind test: key ideas** | 77.5% | 79.5% | 0.785 | 84.8% | 71.8% | 0.778 | 383 |
| **Short answers, blind test: misunderstandings** | 87.5% | 46.7% | 0.609 | 71.4% | 33.3% | 0.455 | 192 |
| Explanations, test half: key ideas | 92.3% | 87.3% | 0.897 | 89.1% | 74.5% | 0.812 | 188 |
| Explanations, test half: misunderstandings | 90.9% | 66.7% | 0.769 | 85.7% | 40.0% | 0.545 | 96 |
| Short answers, test half: key ideas | 95.1% | 96.3% | 0.957 | 94.6% | 86.4% | 0.903 | 452 |
| Short answers, test half: misunderstandings | 100.0% | 43.8% | 0.609 | 100.0% | 37.5% | 0.545 | 226 |
| Explanations, dev half: key ideas | 97.9% | 88.5% | 0.929 | 97.8% | 84.6% | 0.907 | 188 |
| Explanations, dev half: misunderstandings | 91.7% | 91.7% | 0.917 | 100.0% | 100.0% | 1.000 | 96 |
| Short answers, dev half: key ideas | 97.7% | 87.5% | 0.923 | 94.8% | 76.0% | 0.844 | 572 |
| Short answers, dev half: misunderstandings | 100.0% | 78.6% | 0.880 | 100.0% | 57.1% | 0.727 | 286 |
| Made from sentences kept out of training: key ideas | 94.4% | 91.4% | 0.929 | 94.1% | 79.9% | 0.864 | 5085 |
| Made from sentences kept out of training: misunderstandings | 94.7% | 82.2% | 0.880 | 87.9% | 61.8% | 0.726 | 2663 |
| Made from sentences kept out of training: a misunderstanding put right | 88.1% | 87.3% | 0.877 | 85.9% | 77.3% | 0.813 | 1307 |

Short answers that say nothing ("I'd have to look that up"), and it heard nothing: 15 of 16 typed and 15 of 16 heard (test half); 19 of 19 typed and 18 of 19 heard (dev half).

What the class does with the short answers of the blind test. After a question about a misunderstanding, a "no" with a reason is enough (`says_no` in `explain.py`).

| A student asked about | Right answers accepted: typed | heard | Others refused: typed | heard |
|---|---|---|---|---|
| an idea that was missing | 28 of 32 | 26 of 32 | 27 of 32 | 30 of 32 |
| a misunderstanding | 13 of 16 | 3 of 16 | 15 of 16 | 16 of 16 |

The blind test was written by AI agents that had seen the points, what the source says about them, the misunderstandings and the questions, but none of the practice sentences. The table shows 144 of its 288 texts; the others were used to choose the settings, after an earlier model had been tested once on all of them. The shown half was looked at once more on the way. That showed that answers about a misunderstanding were the weak spot, which has been worked on since, so their row may look a little better than it is. More agents labelled the texts again without seeing the first labels, with the same result but for 6 doubtful marks, which don't count. They are all the same AI model, so this shows that the labels follow the definitions, not that people would judge the same.

The other explanations and answers were written by hand for this project, by an AI agent. The dev half was used to choose the settings, the test half wasn't. What was made from sentences kept out of training was looked at, too. None of the texts here comes from a real learner.

## With the recognizer that is in the app

When this model was trained, the app still used the speech recognizer of the device, if there was one, and Windows' stood in for it. Now it brings its own (Vosk with its small English model). Of the words of the blind test, read out by the same computer voices, it gets 5.8% wrong; Windows' gets 24.6% wrong. The same texts as above, as the app hears them:

| Blind test | Precision | Recall | F1 |
|---|---|---|---|
| Explanations: key ideas | 84.1% | 67.9% | 0.752 |
| Explanations: misunderstandings | 64.3% | 56.2% | 0.600 |
| Short answers: key ideas | 77.5% | 79.5% | 0.785 |
| Short answers: misunderstandings | 85.7% | 40.0% | 0.545 |

| A student asked about | Right answers accepted | Others refused |
|---|---|---|
| an idea that was missing | 28 of 32 | 27 of 32 |
| a misunderstanding | 12 of 16 | 14 of 16 |

## Every point, on explanations made from sentences kept out of training

These 1500 explanations are put together from few sentences: each point is made by only 3 to 25 different texts. So a point can look much better or worse here than it is.

| Concept | Point | Different texts | Typed: precision | recall | F1 | Heard: precision | recall | F1 |
|---|---|---|---|---|---|---|---|---|
| Limits | You get closer and closer to a point | 22 | 96.6% | 91.8% | 0.941 | 83.6% | 83.6% | 0.836 |
| Limits | The outputs settle on one value | 25 | 85.2% | 85.2% | 0.852 | 88.1% | 68.5% | 0.771 |
| Limits | The value at the point itself doesn't matter | 17 | 100.0% | 59.6% | 0.747 | 100.0% | 57.9% | 0.733 |
| Limits | Both sides have to agree | 19 | 98.0% | 100.0% | 0.990 | 100.0% | 92.0% | 0.958 |
| Limits | Mistake: A limit is just the value at the point | 16 | 94.1% | 61.5% | 0.744 | 88.9% | 30.8% | 0.457 |
| Limits | Mistake: A limit is a wall the function can't pass | 6 | 100.0% | 100.0% | 1.000 | 100.0% | 93.8% | 0.968 |
| Derivatives | How fast something changes at one instant | 24 | 100.0% | 97.6% | 0.988 | 100.0% | 81.0% | 0.895 |
| Derivatives | It is the steepness of the curve there | 13 | 95.5% | 100.0% | 0.977 | 95.5% | 100.0% | 0.977 |
| Derivatives | Measure over a smaller and smaller step | 14 | 100.0% | 100.0% | 1.000 | 90.0% | 85.7% | 0.878 |
| Derivatives | Those speeds close in on one number | 13 | 93.5% | 100.0% | 0.967 | 100.0% | 89.7% | 0.945 |
| Derivatives | Mistake: A derivative is the average speed | 8 | 100.0% | 100.0% | 1.000 | 66.7% | 100.0% | 0.800 |
| Derivatives | Mistake: A derivative is the total amount | 3 | 100.0% | 83.3% | 0.909 | 100.0% | 100.0% | 1.000 |
| The chain rule | One thing depends on another, which depends on a third | 20 | 95.1% | 84.8% | 0.897 | 96.4% | 58.7% | 0.730 |
| The chain rule | Multiply the rates | 20 | 100.0% | 81.6% | 0.899 | 100.0% | 81.6% | 0.899 |
| The chain rule | Work from the outside in, one layer at a time | 15 | 92.6% | 98.0% | 0.952 | 95.5% | 82.4% | 0.884 |
| The chain rule | A small change passes along the chain | 16 | 100.0% | 100.0% | 1.000 | 97.4% | 95.0% | 0.962 |
| The chain rule | Mistake: You add the rates | 10 | 100.0% | 100.0% | 1.000 | 100.0% | 33.3% | 0.500 |
| The chain rule | Mistake: Only the outside matters | 13 | 83.3% | 83.3% | 0.833 | 80.0% | 66.7% | 0.727 |
| Implicit differentiation | The two quantities are tangled together | 13 | 73.0% | 90.0% | 0.806 | 76.7% | 76.7% | 0.767 |
| Implicit differentiation | When one moves, the other must move too | 13 | 85.7% | 76.9% | 0.811 | 80.6% | 74.4% | 0.773 |
| Implicit differentiation | Both sides change by the same amount | 13 | 100.0% | 73.5% | 0.847 | 100.0% | 55.9% | 0.717 |
| Implicit differentiation | Then work out the slope you wanted | 12 | 100.0% | 100.0% | 1.000 | 100.0% | 96.4% | 0.982 |
| Implicit differentiation | Mistake: Treat y as a fixed number | 7 | 80.0% | 66.7% | 0.727 | 80.0% | 66.7% | 0.727 |
| Implicit differentiation | Mistake: You always have to get y alone first | 10 | 75.0% | 85.7% | 0.800 | 75.0% | 85.7% | 0.800 |
| Highest and lowest points | At a top or a bottom it is flat for a moment | 14 | 93.0% | 76.9% | 0.842 | 88.4% | 73.1% | 0.800 |
| Highest and lowest points | It changes from going up to going down | 9 | 98.0% | 86.0% | 0.916 | 96.9% | 54.4% | 0.697 |
| Highest and lowest points | Not every flat spot is a top or a bottom | 12 | 78.0% | 100.0% | 0.877 | 68.6% | 75.0% | 0.716 |
| Highest and lowest points | Check the ends as well | 21 | 100.0% | 98.4% | 0.992 | 100.0% | 64.1% | 0.781 |
| Highest and lowest points | Mistake: Every flat spot is a top or a bottom | 8 | 100.0% | 100.0% | 1.000 | 100.0% | 80.0% | 0.889 |
| Highest and lowest points | Mistake: The top is where it is steepest | 11 | 100.0% | 100.0% | 1.000 | 80.0% | 66.7% | 0.727 |
| Integrals | It adds up change into a total | 23 | 90.6% | 90.6% | 0.906 | 94.0% | 88.7% | 0.913 |
| Integrals | Cut it into small pieces | 16 | 100.0% | 100.0% | 1.000 | 100.0% | 100.0% | 1.000 |
| Integrals | Thinner pieces close in on the exact total | 11 | 100.0% | 88.9% | 0.941 | 96.6% | 77.8% | 0.862 |
| Integrals | It is the area under the graph | 16 | 93.5% | 100.0% | 0.967 | 92.5% | 84.5% | 0.883 |
| Integrals | Mistake: An integral is a steepness | 3 | 100.0% | 100.0% | 1.000 | 100.0% | 100.0% | 1.000 |
| Integrals | Mistake: Only the last value counts | 12 | 83.3% | 83.3% | 0.833 | 57.1% | 66.7% | 0.615 |
| The fundamental theorem | Derivatives and integrals undo each other | 20 | 94.1% | 100.0% | 0.970 | 93.5% | 89.6% | 0.915 |
| The fundamental theorem | The total is the end minus the start | 22 | 81.5% | 100.0% | 0.898 | 93.5% | 97.7% | 0.956 |
| The fundamental theorem | The total grows at the rate of the height | 13 | 97.3% | 100.0% | 0.986 | 100.0% | 72.2% | 0.839 |
| The fundamental theorem | Find something that changes at that rate | 8 | 100.0% | 97.4% | 0.987 | 100.0% | 76.9% | 0.870 |
| The fundamental theorem | Mistake: Derivative and integral are the same thing | 3 | 0.0% | 0.0% | 0.000 | 0.0% | 0.0% | 0.000 |
| The fundamental theorem | Mistake: Add the start and the end | 14 | 100.0% | 80.0% | 0.889 | 100.0% | 60.0% | 0.750 |
| Substitution | Give the messy inside a simple name | 24 | 100.0% | 100.0% | 1.000 | 100.0% | 94.6% | 0.972 |
| Substitution | It is the chain rule backwards | 20 | 90.2% | 97.4% | 0.937 | 92.3% | 94.7% | 0.935 |
| Substitution | The step size has to be converted too | 22 | 100.0% | 78.7% | 0.881 | 100.0% | 75.4% | 0.860 |
| Substitution | Change back, or change the ends too | 15 | 97.4% | 95.0% | 0.962 | 100.0% | 95.0% | 0.974 |
| Substitution | Mistake: Swapping the letter is enough | 7 | 100.0% | 44.4% | 0.615 | 100.0% | 33.3% | 0.500 |
| Substitution | Mistake: Any piece can be the new name | 9 | 100.0% | 75.0% | 0.857 | 100.0% | 50.0% | 0.667 |
