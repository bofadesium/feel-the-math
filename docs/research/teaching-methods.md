> Written by Codex (OpenAI) with web search for this project, 2026-12-19. The sources were not individually re-checked by the team.

# Feel the Math — Evidence-based teaching for calculus readiness

**Research report for the PICO VR hackathon team**

## Executive recommendation

The biggest opportunity is to teach students to **reason about how quantities change together** before introducing calculus notation.

The existing ramp, secant, tangent and graphing tools provide an excellent foundation for this. Turn them into experiments where students predict an outcome, physically investigate it, explain what happened and solve a fresh problem independently.

Three priorities stand out.

1. **Make mathematical relationships physically manipulable.** Let students experience what happens when two quantities change simultaneously.
2. **Require thinking before revealing answers.** Every important visualization should include a prediction or decision.
3. **Measure lasting understanding.** Use spaced practice and unfamiliar problems to distinguish understanding from memorized interactions.

VR should earn its place through meaningful interaction. Its educational advantage depends heavily on instructional design.

---

## 1. What students actually need before Calculus 1

### What predicts success?

Sadler and Sonnert (2018) studied **6,207 students across 133 US colleges**. Mastery of preparatory mathematics had more than twice the estimated influence of taking high-school calculus on subsequent college calculus performance. [1]

Carlson, Madison and West (2015) found a correlation of **r = 0.51** between their Calculus Concept Readiness assessment and Calculus 1 grades among 214 students. ACT mathematics scores correlated at approximately 0.36–0.38. [2]

These studies support strengthening prerequisite understanding. They do not establish a universal ranking of individual mathematical concepts. The priorities below combine predictive evidence, documented misconceptions and relevance to the existing app.

| Priority | Concept and common misconception | Research finding | Recommended VR activity |
|---|---|---|---|
| 1 | **Covariational reasoning.** Students understand that quantities increase together but struggle to describe how their rates change. | Carlson et al. (2002) found that even successful second-semester calculus students struggled to represent continuously changing rates. [3] | Fill differently shaped transparent bottles while predicting and drawing water height against volume. |
| 2 | **Slope as a ratio.** Students treat slope as visual steepness, vertical change alone or \(y/x\). | Thompson (1994) emphasized multiplicative relationships between quantities. Only 27% answered Carlson et al.'s ladder-slope question correctly. [2,4] | Change a fixed-length ramp's height. Display how its horizontal run changes simultaneously. |
| 3 | **Functions as processes and objects.** Students can substitute numbers but struggle to reason about an entire function. | Dubinsky's APOS framework describes progression from performing actions to conceiving processes and manipulating them as objects. [5] | Feed values through function machines, then physically connect entire machines to form compositions. |
| 4 | **Function notation.** Students confuse \(f(x+h)\) with \(f(x)+h\), or composition with multiplication. | Carlson, Oehrtman and Engelke (2010) identify a process understanding of functions as foundational. Only 37% correctly evaluated a tabular composition item in the later readiness study. [2,6] | Move an input marker by \(h\), then separately move the output by \(h\). Compare the resulting points. |
| 5 | **Average versus instantaneous rate.** Students interpret the derivative as a formula or assume it equals zero when two points coincide. | Covariational research connects understanding changing rates with the conceptual foundations of differentiation. [3,7] | Approach a point from both directions with secants. Compare smooth curves with a sharp corner. |
| 6 | **Algebra, exponentials and trigonometry.** Students confuse additive and multiplicative growth or radians with ordinary distance. | The readiness studies documented substantial weaknesses in function transformations and trigonometry. Only 21% solved a periodic-motion item correctly. [2] | Walk a marker around a unit circle and project its height onto a sine graph. Compare linear and exponential growth physically. |

### The most important curriculum change

Students should repeatedly progress through this sequence.

**Physical situation → changing quantities → graph → table → equation → prediction**

Oehrtman, Carlson and Thompson (2008) explain why coordinating these interpretations is foundational to coherent function understanding. [7]

The existing Unit 1 should therefore include a nonlinear physical situation before the formal derivative introduction.

---

## 2. Does VR actually improve mathematics learning?

### Evidence supporting embodied learning

Embodied cognition proposes that perception, movement and physical experience can contribute to abstract reasoning.

Novack, Congdon, Hemani-Lopez and Goldin-Meadow (2014) compared children learning mathematical equivalence through physical actions and gestures. Gesture supported generalization to unfamiliar problems better than direct object manipulation. [8]

This suggests an important design principle for Feel the Math. Students should eventually recreate mathematical relationships **without the original physical object**.

For example, after manipulating a ramp, students could use their controllers to indicate horizontal and vertical changes in empty space, then calculate the slope independently.

### Evidence for and against immersion

Effect sizes below are expressed in standard-deviation units. They describe different studies and outcomes, so direct comparisons require caution.

| Research | Finding | Implication |
|---|---|---|
| Wu, Yu & Gu (2020), meta-analysis of 35 studies | Headset-based immersive VR produced a small average learning advantage, **ES = 0.24**. [9] | Immersion can help, although the average benefit is modest. |
| Makransky, Terkildsen & Mayer (2019), university science experiment | VR increased presence, **d = 1.30**, but reduced learning, **d = 0.80**, and increased cognitive load, **d = 0.59**. [10] | An impressive simulation can interfere with learning. |
| Lee, Chen & Basu (2025), longitudinal VR study | Initial novelty interfered with learning. Information encoding improved with familiarity. [11] | Teach controls before assessing mathematics. |
| Krohn et al. (2025), 109 university students studying multivariable functions | VR increased enjoyment and perceived competence without greater performance gains over tablets. [12] | Engagement and mathematical achievement require separate measurements. |

The final study is reported through a public research dataset. I could not verify a corresponding peer-reviewed publication.

### Design rules for PICO

- Keep the graph stationary while students manipulate mathematical objects.
- Introduce one new interaction at a time.
- Put labels beside the quantities they describe.
- Hide unnecessary panels, particles and decorative motion during reasoning.
- Offer seated interaction and controller-based alternatives.
- Fade visual scaffolding before independent assessment.
- Never grade controller precision as mathematical understanding.

The strongest VR opportunity is **coordinated physical movement with immediate mathematical consequences**. Ordinary typed algebra exercises can remain simple.

---

## 3. Evidence-based teaching methods and buildable features

**Evidence ratings** refer to the underlying teaching method. The proposed PICO implementations have not themselves been validated.

- **Strong** — substantial replicated or meta-analytic evidence.
- **Moderate** — promising evidence with important contextual limitations.
- **Weak** — indirect evidence or substantial uncertainty about this application.

**Effort** assumes reuse of existing Unity scenes, quizzes and graphing infrastructure. S means a small extension, M means a new interaction or substantial logic, and L means a larger system or scene.

| Method | Concrete implementation and assessment | Evidence | Effort |
|---|---|---|---|
| **Embodied gesture** | Students move one controller horizontally and another vertically to construct a slope. Remove the ramp and ask them to reproduce a specified ratio. Check signed changes within tolerance. | Moderate [8] | M |
| **Retrieval practice** | Begin each lesson with three short questions from memory. Hide formulas and sliders until submission. Record first-attempt correctness separately. | Strong generally, mixed specifically in mathematics [13,14] | S |
| **Spacing** | Revisit previously mastered skills after approximately 1, 3, 7 and 14 days. Generate different values and contexts. Measure delayed accuracy. | Strong [14,15] | S |
| **Interleaving** | Mix slope, intercept, average rate and function-value questions without announcing the required method. Check method selection and numerical answers. | Strong in school mathematics [16] | S |
| **Worked examples** | Animate a complete slope calculation beside the ramp. Highlight each geometric quantity as its corresponding equation term appears. Follow with an analogous problem. | Strong [17] | S |
| **Fading** | First demonstrate every step, then leave the division blank, then hide intermediate calculations, then remove the visual guide. Require independent completion. | Moderate [18] | S |
| **Predict–observe–explain** | Before moving a ramp or secant, students commit to a prediction. Reveal the actual result, then ask them to identify why it occurred. Check with a changed example. | Moderate [19] | S |
| **Productive failure** | Ask students to invent a way to calculate a moving object's speed at exactly two seconds. Let them try, then compare their approach with shrinking time intervals. Test a new motion. | Moderate [20] | M |
| **Self-explanation** | After an incorrect prediction, ask which quantities changed and why. Students assemble an explanation using selectable mathematical phrases. Check the reasoning and subsequent application. | Moderate [21] | S |
| **Linked representations** | Connect the physical ramp, graph, table and equation. Grabbing a point updates all four. Hide one representation and require students to reconstruct it. | Moderate [22] | M |
| **Explanatory feedback** | After a committed answer, highlight the specific misconception. For example, show that the student divided total coordinates instead of coordinate differences. Require a retry with new numbers. | Strong [23] | S |
| **Mastery learning** | Failed skills trigger a short alternative explanation and fresh assessment. Include delayed and unfamiliar questions before confirming durable mastery. | Strong for structured mastery programs [24] | S–M |
| **Knowledge tracing** | Use predicted weakness to choose the next diagnostic question. Confirm the prediction through actual performance and adjust practice accordingly. | Moderate for prediction, weak for this simulated model's educational impact [25] | M |
| **Cognitive-load management** | Add a short controller tutorial and a focus mode that reveals labels and controls progressively. Check successful interaction before starting mathematical assessment. | Moderate [10,11] | S |

### Particularly relevant quantitative findings

- **Worked examples:** Barbieri et al. (2023) found an average mathematics learning benefit of **g = 0.48** across 55 studies. [17]
- **Spacing:** Murray, Horner and Göbel (2025) found **g = 0.28** for spaced mathematics practice. Their retrieval-versus-restudy estimate was **g = 0.18**, with uncertainty including zero. [14]
- **Calculus-specific spacing:** Lyle et al. (2022) found that spreading practice across quizzes improved end-of-semester retention despite initially reducing practice performance. [15]
- **Interleaving:** Rohrer et al. (2020) found one-month test scores of **61% versus 38%**, \(d=0.83\), in a randomized study involving 54 seventh-grade classes. [16]
- **Productive failure:** Sinha and Kapur (2021) found **g = 0.36** favoring problem solving followed by instruction across 53 studies. [20]
- **Feedback:** Van der Kleij et al. (2015) reported larger effects for explanatory feedback (**0.49**) than correctness-only feedback (**0.05**). [23]

Use immediate explanatory feedback after meaningful attempts during practice. During readiness exams, withhold instructional assistance until submission.

Avoid requiring explanations after every worked example. The mathematics worked-example meta-analysis found that adding explanation prompts sometimes reduced the benefit. Reserve them for consequential decisions and misconceptions.

---

## 4. Ranked top eight features to build next

Rankings balance educational evidence, visual demonstration value, relevance to calculus and implementation effort.

| Rank | Feature | Evidence | VR value | Effort |
|---|---|---|---|---|
| **1** | Predict before manipulating | Moderate | High | S |
| **2** | Linked ramp, graph, equation and table | Moderate | Very high | M |
| **3** | Fixed-length ramp misconception challenge | Moderate | Very high | S |
| **4** | Animated worked examples with fading | Strong | High | S |
| **5** | Two-sided secants and the sharp-corner challenge | Moderate | Very high | S–M |
| **6** | Spaced, mixed smart practice | Strong | Medium | S–M |
| **7** | Interactive bottle-filling experiment | Moderate | Very high | M |
| **8** | Function machines and composition | Moderate | High | M |

### 1. Predict before manipulating

Add a reusable prediction panel to existing activities.

> If the horizontal distance doubles while the vertical distance stays the same, what happens to the slope?

Students commit to an answer, perform the movement and compare their prediction with reality.

This single reusable feature improves almost every existing lesson.

### 2. Linked mathematical representations

Integrate the graphing calculator directly into guided lessons.

When students tilt the ramp, simultaneously update:

- The physical triangle.
- The graph of \(y=mx+b\).
- A small coordinate table.
- The calculation \(m=\frac{\Delta y}{\Delta x}\).

Use consistent colors for corresponding quantities. Then hide the equation and ask students to reconstruct it.

### 3. Fixed-length ramp challenge

Keep the ramp length constant while doubling its vertical height.

Ask whether the slope becomes less than twice, exactly twice or more than twice its original value.

The correct answer is **more than twice**, because the horizontal run also decreases.

Show the original triangle as a transparent overlay. This recreates the reasoning challenge that only 27% answered correctly in Carlson et al.'s study. [2]

### 4. Worked examples that disappear

Reuse each guided lesson in four modes.

1. Watch a complete demonstration.
2. Complete the final step.
3. Complete several missing steps.
4. Solve independently.

Advance according to unaided performance.

### 5. The graph where the derivative fails

Use the existing secant activity with two functions.

\[
f(x)=x^2 \qquad g(x)=|x|
\]

Students approach zero from both sides.

For the parabola, both slopes approach zero. For the absolute-value graph, the slopes approach \(-1\) and \(+1\).

Ask students whether a unique derivative exists and why.

This prevents the misconception that every sufficiently small secant automatically produces a derivative.

### 6. Spaced smart practice

Create a five-question return session containing:

- Two overdue skills.
- Two currently weak skills.
- One unfamiliar application.

Use the existing student model to prioritize candidates. Include previously mastered skills so students must retain them.

### 7. Fill the bottle

Students pour virtual water into a transparent container and sketch the expected height-versus-volume graph.

A wide section produces slower height growth. A narrow section produces faster growth.

Compare their sketch with the generated graph. Assess direction, relative steepness and changes in steepness.

This is the strongest candidate for a distinctive new VR demonstration grounded directly in calculus-education research.

### 8. Function machines

Let students physically connect two machines.

\[
f(x)=2x+1,\qquad g(x)=x^2
\]

Send a numbered object through each machine, reverse their order and predict the result.

Students then solve an unfamiliar composition using only function notation.

---

## 5. Integrating the grapher and student model

### Make the grapher part of the curriculum

Add a **guided grapher mode** that accepts lesson-specific functions, permitted sliders, initial camera positions and assessment targets.

Use it for slope, transformations, composition, exponential growth, trigonometry and secants. Keep single-variable graphs aligned to a readable plane. Enable full 3D manipulation when depth contributes to understanding.

Every guided graph should support a prediction, manipulation and independent check.

### Treat knowledge tracing as a recommendation system

The current GRU was trained on simulated learners. Its pass probabilities are therefore **unvalidated estimates for real university students**.

Gervet et al. (2020) found that simpler prediction models can outperform deep knowledge tracing under some dataset conditions. [25]

For the hackathon:

- Track skills more precisely than entire units.
- Separate assisted attempts from independent answers.
- Record misconceptions, hints and time since practice.
- Let the model recommend practice.
- Base mastery decisions on demonstrated performance.

Display “Recommended practice” and supporting evidence to students. Label simulated pass probabilities clearly until calibrated against real outcomes.

---

## 6. How to demonstrate that students actually learn

For the demo, show a student making an incorrect prediction, discovering the mathematical relationship and successfully solving a different problem independently.

For a subsequent university pilot, compare VR against an equivalent interactive desktop lesson with matched content and practice time.

Measure:

- Pre-test and immediate post-test accuracy.
- Retention after seven days.
- Transfer to unfamiliar, conventional calculus problems.
- Misconception correction.
- Cognitive load and engagement.
- Agreement between model predictions and actual outcomes.

**The primary success metric should be delayed, independent mathematical performance outside VR.**

---

## Sources

1. Sadler & Sonnert (2018). [The Path to College Calculus](https://eric.ed.gov/?id=EJ1178090). *Journal for Research in Mathematics Education*.
2. Carlson, Madison & West (2015). [A Study of Students’ Readiness to Learn Calculus](https://doi.org/10.1007/s40753-015-0013-y). *International Journal of Research in Undergraduate Mathematics Education*.
3. Carlson et al. (2002). [Applying Covariational Reasoning While Modeling Dynamic Events](https://doi.org/10.2307/4149958). *Journal for Research in Mathematics Education*.
4. Thompson (1994). [The Development of the Concept of Speed and Its Relationship to Concepts of Rate](https://pat-thompson.net/PDFversions/1994ConceptSpeedRate.pdf). SUNY Press.
5. Arnon, Dubinsky et al. (2014). [APOS Theory](https://doi.org/10.1007/978-1-4614-7966-6). Springer.
6. Carlson, Oehrtman & Engelke (2010). [The Precalculus Concept Assessment](https://doi.org/10.1080/07370001003676587). *Cognition and Instruction*.
7. Oehrtman, Carlson & Thompson (2008). [Foundational Reasoning Abilities That Promote Coherence in Students’ Function Understanding](https://pat-thompson.net/PDFversions/2008MAAFunctions.pdf). Mathematical Association of America.
8. Novack et al. (2014). [From Action to Abstraction](https://doi.org/10.1177/0956797613518351). *Psychological Science*.
9. Wu, Yu & Gu (2020). [Effectiveness of Immersive Virtual Reality Using Head-Mounted Displays](https://doi.org/10.1111/bjet.13023). *British Journal of Educational Technology*.
10. Makransky, Terkildsen & Mayer (2019). [Adding Immersive Virtual Reality to a Science Lab Simulation Causes More Presence but Less Learning](https://doi.org/10.1016/j.learninstruc.2017.12.007). *Learning and Instruction*.
11. Lee, Chen & Basu (2025). [From Novelty to Knowledge](https://doi.org/10.1109/TVCG.2025.3549897). *IEEE Transactions on Visualization and Computer Graphics*.
12. Krohn et al. (2025). [Virtual Reality Makes Mathematics More Fun](https://doi.org/10.5281/zenodo.17897266). Zenodo research dataset.
13. Yang et al. (2021). [Testing Boosts Classroom Learning](https://pubmed.ncbi.nlm.nih.gov/33683913/). *Psychological Bulletin*.
14. Murray, Horner & Göbel (2025). [Spacing and Retrieval Practice for Mathematics Learning](https://doi.org/10.1007/s10648-025-10035-1). *Educational Psychology Review*.
15. Lyle et al. (2022). [Spaced Retrieval Practice Imposes Desirable Difficulty in Calculus Learning](https://doi.org/10.1007/s10648-022-09677-2). *Educational Psychology Review*.
16. Rohrer et al. (2020). [A Randomized Controlled Trial of Interleaved Mathematics Practice](https://doi.org/10.1037/edu0000367). *Journal of Educational Psychology*.
17. Barbieri et al. (2023). [A Meta-analysis of the Worked Examples Effect on Mathematics Performance](https://doi.org/10.1007/s10648-023-09745-1). *Educational Psychology Review*.
18. Atkinson, Renkl & Merrill (2003). [Transitioning From Studying Examples to Solving Problems](https://doi.org/10.1037/0022-0663.95.4.774). *Journal of Educational Psychology*.
19. Crouch et al. (2004). [Classroom Demonstrations: Learning Tools or Entertainment?](https://doi.org/10.1119/1.1707018). *American Journal of Physics*.
20. Sinha & Kapur (2021). [When Problem Solving Followed by Instruction Works](https://doi.org/10.3102/00346543211019105). *Review of Educational Research*.
21. Rittle-Johnson, Loehr & Durkin (2017). [Promoting Self-Explanation to Improve Mathematics Learning](https://doi.org/10.1007/s11858-017-0834-z). *ZDM Mathematics Education*.
22. Liu, Ji & Guo (2026). [The Effectiveness of Multiple Representation Design in Mathematics Achievement](https://doi.org/10.1007/s10648-025-10109-0). *Educational Psychology Review*.
23. Van der Kleij, Feskens & Eggen (2015). [Effects of Feedback in a Computer-Based Learning Environment](https://doi.org/10.3102/0034654314564881). *Review of Educational Research*.
24. Kulik, Kulik & Bangert-Drowns (1990). [Effectiveness of Mastery Learning Programs](https://doi.org/10.3102/00346543060002265). *Review of Educational Research*.
25. Gervet et al. (2020). [When Is Deep Learning the Best Approach to Knowledge Tracing?](https://eric.ed.gov/?id=EJ1273917). *Journal of Educational Data Mining*.