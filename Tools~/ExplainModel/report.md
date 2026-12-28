# The explanation model: test results

Written by `train.py`. A point counts as heard when the model is at least 50% sure, or 20% for the one a student has just asked about.

Trained on 7262 sentences, 3832 short answers and 589 whole explanations written by a local language model, on 650 texts from `concepts.py`, `textbook.py` and `train.py`, and on 117 sentences that say the opposite of a misunderstanding because `train.py` took a "not" out of it or put one in: 10000 steps of 128 explanations. What it aimed at was 80% what 3 models trained before thought on average, and 20% the labels. The file is 1.30 MB.

"Typed" is the text as it was written. "Heard" is what Windows' own speech recognizer wrote down when a computer voice read the same text out, with all its mistakes.

| Tested on | Typed: precision | recall | F1 | Heard: precision | recall | F1 | Decisions |
|---|---|---|---|---|---|---|---|
| **Explanations, blind test: key ideas** | 85.1% | 80.8% | 0.829 | 76.7% | 71.8% | 0.742 | 190 |
| **Explanations, blind test: misunderstandings** | 66.7% | 62.5% | 0.645 | 70.0% | 43.8% | 0.538 | 96 |
| **Short answers, blind test: key ideas** | 80.0% | 82.1% | 0.810 | 78.4% | 74.4% | 0.763 | 383 |
| **Short answers, blind test: misunderstandings** | 88.9% | 53.3% | 0.667 | 66.7% | 40.0% | 0.500 | 192 |
| Explanations, test half: key ideas | 94.3% | 90.9% | 0.926 | 93.5% | 78.2% | 0.851 | 188 |
| Explanations, test half: misunderstandings | 84.6% | 73.3% | 0.786 | 87.5% | 46.7% | 0.609 | 96 |
| Short answers, test half: key ideas | 92.6% | 92.6% | 0.926 | 93.2% | 84.0% | 0.883 | 452 |
| Short answers, test half: misunderstandings | 100.0% | 43.8% | 0.609 | 100.0% | 43.8% | 0.609 | 226 |
| Explanations, dev half: key ideas | 92.0% | 88.5% | 0.902 | 91.8% | 86.5% | 0.891 | 188 |
| Explanations, dev half: misunderstandings | 100.0% | 91.7% | 0.957 | 100.0% | 91.7% | 0.957 | 96 |
| Short answers, dev half: key ideas | 97.8% | 92.7% | 0.952 | 94.7% | 75.0% | 0.837 | 572 |
| Short answers, dev half: misunderstandings | 100.0% | 75.0% | 0.857 | 94.1% | 57.1% | 0.711 | 286 |
| Made from sentences kept out of training: key ideas | 93.6% | 90.9% | 0.922 | 91.7% | 82.9% | 0.870 | 5107 |
| Made from sentences kept out of training: misunderstandings | 90.8% | 81.4% | 0.858 | 83.0% | 60.7% | 0.701 | 2671 |
| Made from sentences kept out of training: a misunderstanding put right | 84.8% | 86.4% | 0.856 | 77.3% | 77.3% | 0.773 | 1406 |

Short answers that say nothing ("I'd have to look that up"), and it heard nothing: 15 of 16 typed and 15 of 16 heard (test half); 19 of 19 typed and 17 of 19 heard (dev half).

The way a textbook says it (`data/textbook-test.json`, 43 sentences, typed, every point counted): precision 89.6%, recall 97.7%, F1 0.935. The agent that wrote `textbook.py` wrote these too, so some are close to what the model practised on.

What the class does with the short answers of the blind test. After a question about a misunderstanding, a "no" with a reason is enough (`says_no` in `explain.py`).

| A student asked about | Right answers accepted: typed | heard | Others refused: typed | heard |
|---|---|---|---|---|
| an idea that was missing | 28 of 32 | 27 of 32 | 31 of 32 | 29 of 32 |
| a misunderstanding | 12 of 16 | 2 of 16 | 15 of 16 | 14 of 16 |

The blind test was written by AI agents that had seen the points, what the source says about them, the misunderstandings and the questions, but none of the practice sentences. The table shows 144 of its 288 texts; the others were used to choose the settings, after an earlier model had been tested once on all of them. The shown half was looked at once more on the way. That showed that answers about a misunderstanding were the weak spot, which has been worked on since, so their row may look a little better than it is. More agents labelled the texts again without seeing the first labels, with the same result but for 6 doubtful marks, which don't count. They are all the same AI model, so this shows that the labels follow the definitions, not that people would judge the same.

The other explanations and answers were written by hand for this project, by an AI agent. The dev half was used to choose the settings, the test half wasn't. What was made from sentences kept out of training was looked at, too. None of the texts here comes from a real learner.

## With the recognizer that is in the app

When this model was trained, the app still used the speech recognizer of the device, if there was one, and Windows' stood in for it. Now it brings its own (Vosk with its small English model). Of the words of the blind test, read out by the same computer voices, it gets 5.8% wrong; Windows' gets 24.6% wrong. The same texts as above, as the app hears them:

| Blind test | Precision | Recall | F1 |
|---|---|---|---|
| Explanations: key ideas | 85.7% | 76.9% | 0.811 |
| Explanations: misunderstandings | 64.3% | 56.2% | 0.600 |
| Short answers: key ideas | 81.6% | 79.5% | 0.805 |
| Short answers: misunderstandings | 88.9% | 53.3% | 0.667 |

| A student asked about | Right answers accepted | Others refused |
|---|---|---|
| an idea that was missing | 27 of 32 | 31 of 32 |
| a misunderstanding | 12 of 16 | 15 of 16 |

## Every point, on explanations made from sentences kept out of training

These 1500 explanations are put together from few sentences: each point is made by only 3 to 25 different texts. So a point can look much better or worse here than it is.

| Concept | Point | Different texts | Typed: precision | recall | F1 | Heard: precision | recall | F1 |
|---|---|---|---|---|---|---|---|---|
| Limits | You get closer and closer to a point | 22 | 92.2% | 90.4% | 0.913 | 92.0% | 88.5% | 0.902 |
| Limits | The outputs settle on one value | 25 | 96.4% | 94.6% | 0.955 | 92.9% | 69.6% | 0.796 |
| Limits | The value at the point itself doesn't matter | 17 | 87.8% | 67.9% | 0.766 | 86.8% | 62.3% | 0.725 |
| Limits | Both sides have to agree | 19 | 91.7% | 100.0% | 0.957 | 87.8% | 97.7% | 0.925 |
| Limits | Mistake: A limit is just the value at the point | 16 | 85.7% | 70.6% | 0.774 | 71.4% | 29.4% | 0.417 |
| Limits | Mistake: A limit is a wall the function can't pass | 6 | 100.0% | 90.9% | 0.952 | 100.0% | 90.9% | 0.952 |
| Derivatives | How fast something changes at one instant | 24 | 100.0% | 94.0% | 0.969 | 100.0% | 84.0% | 0.913 |
| Derivatives | It is the steepness of the curve there | 13 | 87.5% | 100.0% | 0.933 | 70.0% | 100.0% | 0.824 |
| Derivatives | Measure over a smaller and smaller step | 14 | 100.0% | 100.0% | 1.000 | 90.9% | 87.0% | 0.889 |
| Derivatives | Those speeds close in on one number | 13 | 95.2% | 100.0% | 0.976 | 100.0% | 95.0% | 0.974 |
| Derivatives | Mistake: A derivative is the average speed | 8 | 100.0% | 100.0% | 1.000 | 100.0% | 100.0% | 1.000 |
| Derivatives | Mistake: A derivative is the total amount | 3 | 100.0% | 100.0% | 1.000 | 100.0% | 100.0% | 1.000 |
| The chain rule | One thing depends on another, which depends on a third | 20 | 82.6% | 79.2% | 0.809 | 86.4% | 79.2% | 0.826 |
| The chain rule | Multiply the rates | 20 | 100.0% | 100.0% | 1.000 | 97.4% | 90.2% | 0.937 |
| The chain rule | Work from the outside in, one layer at a time | 15 | 97.5% | 92.9% | 0.951 | 97.1% | 78.6% | 0.868 |
| The chain rule | A small change passes along the chain | 16 | 100.0% | 96.9% | 0.984 | 100.0% | 87.5% | 0.933 |
| The chain rule | Mistake: You add the rates | 10 | 100.0% | 50.0% | 0.667 | 100.0% | 12.5% | 0.222 |
| The chain rule | Mistake: Only the outside matters | 13 | 100.0% | 83.3% | 0.909 | 100.0% | 50.0% | 0.667 |
| Implicit differentiation | The two quantities are tangled together | 13 | 82.6% | 88.4% | 0.854 | 79.5% | 81.4% | 0.805 |
| Implicit differentiation | When one moves, the other must move too | 13 | 73.7% | 65.1% | 0.691 | 69.2% | 62.8% | 0.659 |
| Implicit differentiation | Both sides change by the same amount | 13 | 94.4% | 81.0% | 0.872 | 97.0% | 76.2% | 0.853 |
| Implicit differentiation | Then work out the slope you wanted | 12 | 96.6% | 100.0% | 0.982 | 100.0% | 100.0% | 1.000 |
| Implicit differentiation | Mistake: Treat y as a fixed number | 7 | 81.8% | 75.0% | 0.783 | 83.3% | 41.7% | 0.556 |
| Implicit differentiation | Mistake: You always have to get y alone first | 10 | 90.9% | 90.9% | 0.909 | 62.5% | 90.9% | 0.741 |
| Highest and lowest points | At a top or a bottom it is flat for a moment | 14 | 97.3% | 76.6% | 0.857 | 100.0% | 80.9% | 0.894 |
| Highest and lowest points | It changes from going up to going down | 9 | 90.4% | 90.4% | 0.904 | 100.0% | 76.9% | 0.870 |
| Highest and lowest points | Not every flat spot is a top or a bottom | 12 | 100.0% | 97.3% | 0.986 | 100.0% | 75.7% | 0.862 |
| Highest and lowest points | Check the ends as well | 21 | 100.0% | 93.5% | 0.966 | 100.0% | 65.2% | 0.789 |
| Highest and lowest points | Mistake: Every flat spot is a top or a bottom | 8 | 100.0% | 100.0% | 1.000 | 75.0% | 37.5% | 0.500 |
| Highest and lowest points | Mistake: The top is where it is steepest | 11 | 75.0% | 100.0% | 0.857 | 71.4% | 83.3% | 0.769 |
| Integrals | It adds up change into a total | 23 | 88.9% | 82.1% | 0.853 | 90.6% | 74.4% | 0.817 |
| Integrals | Cut it into small pieces | 16 | 100.0% | 100.0% | 1.000 | 100.0% | 93.8% | 0.968 |
| Integrals | Thinner pieces close in on the exact total | 11 | 100.0% | 86.7% | 0.929 | 95.8% | 76.7% | 0.852 |
| Integrals | It is the area under the graph | 16 | 91.5% | 100.0% | 0.956 | 91.3% | 97.7% | 0.944 |
| Integrals | Mistake: An integral is a steepness | 3 | 100.0% | 100.0% | 1.000 | 100.0% | 66.7% | 0.800 |
| Integrals | Mistake: Only the last value counts | 12 | 87.5% | 100.0% | 0.933 | 77.8% | 100.0% | 0.875 |
| The fundamental theorem | Derivatives and integrals undo each other | 20 | 95.1% | 100.0% | 0.975 | 94.7% | 92.3% | 0.935 |
| The fundamental theorem | The total is the end minus the start | 22 | 82.0% | 93.2% | 0.872 | 77.8% | 95.5% | 0.857 |
| The fundamental theorem | The total grows at the rate of the height | 13 | 100.0% | 97.1% | 0.985 | 100.0% | 70.6% | 0.828 |
| The fundamental theorem | Find something that changes at that rate | 8 | 96.6% | 96.6% | 0.966 | 90.0% | 93.1% | 0.915 |
| The fundamental theorem | Mistake: Derivative and integral are the same thing | 3 | 40.0% | 100.0% | 0.571 | 40.0% | 100.0% | 0.571 |
| The fundamental theorem | Mistake: Add the start and the end | 14 | 91.7% | 84.6% | 0.880 | 90.0% | 69.2% | 0.783 |
| Substitution | Give the messy inside a simple name | 24 | 98.2% | 100.0% | 0.991 | 97.9% | 83.9% | 0.904 |
| Substitution | It is the chain rule backwards | 20 | 100.0% | 80.0% | 0.889 | 92.5% | 82.2% | 0.871 |
| Substitution | The step size has to be converted too | 22 | 93.3% | 93.3% | 0.933 | 91.7% | 91.7% | 0.917 |
| Substitution | Change back, or change the ends too | 15 | 91.3% | 89.4% | 0.903 | 89.1% | 87.2% | 0.882 |
| Substitution | Mistake: Swapping the letter is enough | 7 | 100.0% | 36.4% | 0.533 | 100.0% | 27.3% | 0.429 |
| Substitution | Mistake: Any piece can be the new name | 9 | 100.0% | 71.4% | 0.833 | 100.0% | 42.9% | 0.600 |
