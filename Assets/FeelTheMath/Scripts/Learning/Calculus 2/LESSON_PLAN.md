# Calculus 2: lesson plan

Calculus 2 follows the usual second-semester sequence (AP Calculus BC), in the six units of the outline we started
from. It works the same way as Calculus 1:

- **Mastery gates progress.** A unit opens only when you have mastered the one before it: 80% or more on its unit
  test. Unit 1 is open from the start, and Calculus 2 does not need Calculus 1 to be finished.
- **Inside a unit:**
  1. an overview;
  2. for each section, the idea and a worked example, then any hands-on step, then a practice question you must get
     right to go on (a hint after a wrong try, the answer after 3);
  3. short scored quizzes along the way, which don't count toward mastery;
  4. the unit test (one fresh question from every section, at least 8 questions), then a "where you are" summary.
- **Test out:** a **Test** button on the course map goes straight to a unit's test.
- **Course challenge:** a final exam that opens once all 6 units are mastered.
  - 18 questions, 3 from each unit, drawn fresh on every attempt.
  - 45 minutes, no feedback until you submit, 70% to pass.
  - Every answer is typed or spoken; there is no multiple choice. Answers are graded by meaning.

**In numbers:** 6 units, 42 sections, 7 hands-on steps (3 of them new), 243 questions (36 of them for the final
exam). 93 answers are checked by an independent computation in the tests.

All text is written for this app. The outline only sets the order and the topics.

## The hands-on steps

| Unit | Section | Step | What you do |
| --- | --- | --- | --- |
| 1 | Accumulation and Riemann sums | Blocks become an integral (from Calc 1) | Split blocks under a curve until their area closes in on the integral |
| 3 | Slope fields | Follow the slope field (from Calc 1) | Drop seeds in the slope field of dy/dx = x - y and watch the solutions bend |
| 4 | Straight-line motion | Speed is a slope (from Calc 1) | Walk, and watch your position and velocity graphs |
| 4 | The disc method | Spin a curve into a solid (from Calc 1) | Roll a curve around an axis and watch the discs add up to a volume |
| 5 | Parametric equations and dy/dx | **Throw it: a parametric path** (new) | Aim and throw a ball into a basket. Its path is x(t), y(t), with the velocity vector drawn on it; dy/dx = (dy/dt)/(dx/dt), and the top is where dy/dt = 0 |
| 6 | Convergent and divergent series | **Add it up: partial sums** (new) | Add terms one at a time. 1/2 + 1/4 + ... fills a unit square, while the harmonic series 1 + 1/2 + 1/3 + ... keeps climbing |
| 6 | Taylor and Maclaurin polynomials | **Build sin x from polynomials** (new) | Add Maclaurin terms and watch the polynomial hug sin x over a wider and wider stretch. Point to compare them at any x |

## Unit 1: Integrals review

A review of Calculus 1's integrals, because every later unit builds on them.

| # | Section | Outline topics | Quiz |
| --- | --- | --- | --- |
| 1 | Accumulation and Riemann sums | Accumulations of change; Riemann sums (left, right, midpoint, trapezoid; over/under) | |
| 2 | Sigma notation and the definite integral | Summation notation; Riemann sums in summation notation; integrals as limits of Riemann sums | Quiz 1 |
| 3 | The fundamental theorem and accumulation functions | FTC and accumulation functions; how accumulation functions behave | |
| 4 | Properties of definite integrals | Properties of definite integrals | Quiz 2 |
| 5 | Antiderivatives of common functions | Reverse power rule; indefinite integrals of common functions | |
| 6 | Definite integrals of common functions | FTC and definite integrals; definite integrals of common functions | |

Example exam questions: integral from 0 to 3 of (x^2 - 2x) dx; d/dx of the integral from 1 to x^3 of ln(t) dt.

## Unit 2: Integration techniques

| # | Section | Outline topics | Quiz |
| --- | --- | --- | --- |
| 1 | u-substitution | Integrating with u-substitution | |
| 2 | Long division and completing the square | Long division; completing the square (arctan forms) | Quiz 1 |
| 3 | Trigonometric identities | Half-angle identities, odd powers, tan^2 = sec^2 - 1 | |
| 4 | Trigonometric substitution | x = a sin, a tan, a sec | Quiz 2 |
| 5 | Integration by parts | Integration by parts, including twice | |
| 6 | Partial fractions | Linear partial fractions (cover-up method) | Quiz 3 |
| 7 | Improper integrals | Limits at infinity and at blow-ups; the p > 1 rule | |

Antiderivatives are accepted with or without + C, and any answer that differs by a constant counts (sin^2(x)/2 and
-cos^2(x)/2 are both right for the integral of sin(x)cos(x)).

## Unit 3: Differential equations

| # | Section | Outline topics | Quiz |
| --- | --- | --- | --- |
| 1 | Differential equations and their solutions | Introduction; verifying solutions | |
| 2 | Slope fields (hands-on) | Sketching slope fields; reasoning with slope fields | Quiz 1 |
| 3 | Euler's method | Approximation with Euler's method | |
| 4 | Separation of variables | Separation of variables; particular solutions | Quiz 2 |
| 5 | Exponential models | Growth, decay, half-life, Newton's law of cooling | |
| 6 | Logistic models | Carrying capacity; fastest growth at L/2 | |

Typed solutions such as "3e^(2x)" are checked against a numerical (RK4) solution of the equation itself.

## Unit 4: Applications of integrals

| # | Section | Outline topics | Quiz |
| --- | --- | --- | --- |
| 1 | Average value of a function | Average value | |
| 2 | Straight-line motion (hands-on) | Displacement and distance from velocity | |
| 3 | Accumulation in context | Non-motion applications (flow, people, density) | Quiz 1 |
| 4 | Area between curves | Vertical strips; horizontal strips; curves crossing more than twice | |
| 5 | Volume with cross sections | Squares, rectangles, triangles and semicircles | Quiz 2 |
| 6 | The disc method (hands-on) | Discs around the axes and around other lines | |
| 7 | The washer method | Washers around the axes and around other lines | Quiz 3 |
| 8 | Arc length | Arc length of y = f(x) | |

## Unit 5: Parametric equations, polar coordinates, and vector-valued functions

| # | Section | Outline topics | Quiz |
| --- | --- | --- | --- |
| 1 | Parametric equations and dy/dx (hands-on: throw a ball) | Parametric equations intro | |
| 2 | Second derivatives of parametric equations | d^2y/dx^2 for parametric curves | |
| 3 | Arc length of parametric curves | Arc length as the integral of speed | Quiz 1 |
| 4 | Vector-valued functions and planar motion | Position, velocity, speed, acceleration | |
| 5 | Polar functions | Converting; polar curves; dy/dx in polar | Quiz 2 |
| 6 | Area of polar regions | One curve; between two curves | |
| 7 | Arc length of polar curves | Arc length in polar | |

## Unit 6: Series

| # | Section | Outline topics | Quiz |
| --- | --- | --- | --- |
| 1 | Convergent and divergent series (hands-on: partial sums) | Partial sums; nth-term test; telescoping series | |
| 2 | Geometric series | Infinite geometric series; repeating decimals | |
| 3 | The integral test and p-series | Integral test; harmonic series and p-series | Quiz 1 |
| 4 | Comparison tests | Direct and limit comparison | |
| 5 | Alternating series | Alternating series test; absolute vs conditional; error bound | Quiz 2 |
| 6 | The ratio test | Ratio test | |
| 7 | Taylor and Maclaurin polynomials (hands-on: build sin x) | Taylor polynomials; Lagrange error bound | Quiz 3 |
| 8 | Power series | Radius of convergence; functions as geometric series; Maclaurin series of e^x, sin x and cos x | |

## Left out, on purpose

- **Proof videos** (units 1 and 6): this app teaches by doing, not by watching proofs. The ideas they prove (the
  fundamental theorem, the p-series rule) are taught in their sections.
- **Calculator-active practice** (units 4 and 5): every question here has an exact answer you can type. A
  calculator mode could come later.

## Where it lives

- `Assets/FeelTheMath/Scripts/Learning/Calculus 2/`: this plan and the course content, as pure C#
  (`Calc2Course`, one file per unit). No Unity needed: `dotnet test "Tools~/MathsTests"` checks every question.
- `Assets/FeelTheMath/Scripts/Runtime/Lessons/Calculus 2/`: the course on the menu (`Calc2MasteryCourse`) and the
  three new hands-on steps.
- `Assets/FeelTheMath/Scripts/Runtime/Core/MasteryCourse.cs`: the unit and exam flow, now shared by both courses.

## Still to do

- Build the APK and play every unit and the new steps in the PICO Emulator. This session had no Unity Editor; the
  runtime code was type-checked against stand-ins for the Unity APIs.
- Try the new steps with each input: controller, mouse, and gaze with the keyboard.
