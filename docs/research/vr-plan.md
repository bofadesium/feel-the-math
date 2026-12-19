> Written by Codex (OpenAI) after reading the code, 2026-12-19. Claude reviewed it and changed the ride: speed grows with steepness (the developer chose this), within the VR guide's comfort limits.

# Feel the Math — VR experience and demo plan

**Make slope the signature experience.** The learner builds a line, rides it, draws another graph with their body, then discovers how a slope becomes a derivative. That gives the demo a coherent story and the product a recognizable identity.

The commissioned research report was missing after its heading. This plan uses prediction, linked physical and symbolic representations, immediate feedback and retrieval practice, consistent with the [IES learning practice guide](https://www.govinfo.gov/content/pkg/GOVPUB-ED1_600-PURL-LPS117059/pdf/GOVPUB-ED1_600-PURL-LPS117059.pdf#page=13).

## 1. Ride the slope

### Experience

Keep the existing tabletop ramp as the construction interface. Stop its endless ball reset. Once the learner builds a slope, offer **Ride**, **Watch** and **Edit**.

The transition from a miniature object to standing inside that same mathematical construction is the signature VR moment.

| Feature | Proposed design |
|---|---|
| Track | 2 m horizontal run, 1.2 m wide, floating above a quiet landscape |
| Vehicle | Open observation cart with low side rails, dashboard and a level floor |
| Ball | Bright yellow ball rolling independently on a parallel rail |
| Movement | Approximately 0.5 m/s along the track, gentle start and stop, roughly five seconds |
| Camera | Upright throughout, natural head tracking, no forced rotation, shaking or banking |
| Comfort | Optional soft peripheral vignette, stationary alternative, immediate abort |
| Return | Fade to black, restore original position, fade into the classroom |

Use a distant horizon, sparse scenery and substantial cart rails as stable visual references. Avoid rushing textures underneath the learner. Dynamic peripheral restriction has [experimental support for reducing VR sickness](https://www.cs.columbia.edu/2016/combating-vr-sickness/combating-vr-sickness.pdf#page=1), but comfort still requires headset testing.

### Teaching sequence

1. **Predict.** Build slope −¼. Ask how far the cart will descend over two horizontal metres. Commit to an answer before starting.
2. **Ride.** A horizontal ruler extends beside the track. Vertical markers measure the accumulated drop. The dashboard builds the fraction live, ending at `−0.5 / 2 = −¼`.
3. **Compare.** Build −½ and predict which ball finishes faster. Ride again with a translucent outline of the previous track.
4. **Explain.** At the bottom, show both triangles, ball finish times and the learner's predictions together. Ask which slope has twice the magnitude.
5. **Transfer.** Present a fresh pair of coordinates without the ramp. Have the learner calculate the slope independently.

Keep the cart's cruising speed constant. Let the ball accelerate using a scaled gravity model, `a = k × sin(|θ|)`. Show ball speed in m/s separately from the dimensionless slope. This preserves the physical intuition without accelerating the player's viewpoint.

### Special cases

| Slope | Experience |
|---|---|
| Negative | Travel downhill toward increasing x. |
| Positive | Show the ball rolling toward decreasing x. Clearly mark the direction of travel and the positive left-to-right slope. |
| Zero | Cart remains parked. The released ball stays still. Ask for the slope. |
| Undefined | Show a vertical rail and a falling ball from a stationary viewpoint. Highlight `run = 0`. |
| Very steep | Use the stationary demonstration. Retain the existing slope `2` challenge. |

Initially restrict rides to `0 < |m| ≤ 0.5`. Never simulate free fall. Both viewing modes receive identical learning checks and credit.

### Unity implementation

**`SlopeRampStep.cs`**

- Introduce phases `Build → Predict → Ready → Ride/Watch → Compare`.
- Preserve endpoint dragging, integer fractions and existing targets. Add the two comparison presets.
- Freeze the selected geometry during a ride.
- Reset `_matchedAt` when the learner moves off target. The current delayed completion can accept a slope they have already changed.

**New `SlopeRide.cs` and `SlopeRideMath.cs`**

- Build the track, cart, rails, markers and ball beneath `ctx.StepRoot`.
- Separate deterministic geometry and ball motion from rendering.
- Use `θ = atan(m)` and equal horizontal and vertical world scales.
- Place the ride in a separate virtual space, clear of the classroom floor and board.
- Drive the cart and ball analytically. Avoid Rigidbody-driven camera movement.

**`PlayerInput.cs`**

- Add a scripted movement mode that suspends `Walk()` and its classroom bounds.
- Save `Rig` position and rotation. Translate `Rig` along the cart path, preserving tracked head displacement.
- Leave `Head` and `TrackingSpace` untouched. Never pitch the rig.
- Derive cart movement from elapsed time to prevent accumulated drift.

**`FeelTheMathApp.cs` and `LessonModule.cs`**

- Add a step-level Back handler before normal navigation. Currently the app consumes Back before the lesson ticks.
- Lock normal navigation during movement. Replace the exam-specific locked-navigation hint with a step-provided hint.
- B immediately stops motion and fades home.
- Restore the rig, classroom visibility and input on completion, abort, `Exit`, tracking loss and application pause.
- Require an explicit start after every transition. Never resume interrupted movement automatically.

## 2. Ranked immersive moments

Ranking weighs teaching value, visual impact and implementation cost. Effort estimates assume reuse of the existing procedural drawing and input systems.

| Rank | Experience and interaction | Learning check | Files | Effort |
|---|---|---|---|---|
| **1** | **Squeeze the secant around you.** Expand the existing hill into a room-sized curve. Pull Q toward P using a floating handle. The connecting beam becomes the tangent, with a magnified inset for tiny gaps. | Predict the limiting slope, then identify why the secant approaches `1.2` at `x = 1.5`. | `SecantStep.cs`, new `SpatialHill.cs` | M |
| **2** | **Become the graph.** Follow a ghost position-time graph by moving, stopping and reversing. Your live trace overlays the target. | Match three segments and identify the negative, positive and zero velocities. | `MotionGraphStep.cs`, `CheckYourself.cs` | S |
| **3** | **Hold a line in space.** Grab the intercept to raise a luminous beam. Rotate its other handle to change slope. Two floating stars mark the target. | Hit both stars, then change only the intercept while preserving slope. | `LineMatchStep.cs` | M |
| **4** | **Stand inside the derivative.** Move sideways along a short x-axis. A tangent follows your position on the curve while a second ribbon draws its derivative. | Find a peak and valley, then identify the corresponding derivative zeros. | `TangentStep.cs` | M |
| **5** | **Build parallel and perpendicular bridges.** Anchor a beam at a supplied point and rotate it relative to an existing beam. Show the angle and slope triangles. | Construct one parallel and one perpendicular line. Test equal slopes and perpendicular direction vectors. | New `LineRelationsStep.cs`, `PrecalcModules.cs` | M |
| **6** | **Slice a solid open.** After spinning the existing solid, pull out a cross-sectional disk and stretch its radius. Show area and volume changing. | Predict that twice the radius gives four times the disk area. | `RevolutionStep.cs`, `CheckYourself.cs` | S |

The fifth activity fills the currently empty Pre-calc activity slot `(1, 2)`.

For every spatial interaction, retain pointer and stick controls for seated learners, small play spaces and editor testing. Avoid requiring backward physical walking.

## 3. Connect the grapher and student model

### Grapher

Add an **Explore in 3D** button after suitable activities.

| Lesson | Prefilled exploration |
|---|---|
| Ramp | `z = m*x + b`, initialized with the learner's slope and intercept |
| Line matching | The matched line and both target points |
| Secant | The existing hill, secant and tangent together |
| Derivative | A surface with changing steepness, using the existing slope probe |

Reuse `GraphEntry.Parse`, `SetParameter`, `GraphSpace.Render`, `TryTrace` and `GraphEntry.Slopes`.

Add a lesson preset constructor to `GrapherStep`, with separate temporary graph slots. Preserve the calculator's existing static `Saved` graphs. Return to the originating lesson with its previous state intact.

Remember that `GraphSpace.ToLocal()` maps mathematical **z to Unity height**. Use `z` for upright terrain and ramps.

### Student model

**Fix two integration issues before building personalization.**

- `ICourse` requires `CreateSmartPractice()` and `UnitPassChance()`, but the current `MasteryCourse` and concrete courses lack implementations. Restore these and verify compilation.
- `Learning/Course.cs` hardcodes `Unit.CourseKey = "calc1"`. Pre-calc questions therefore collide with Calculus 1 skills. The bundled model contains 60 skills, all belonging to Calculus 1.

Generate identifiers from the actual course ID. Guard `Tutor.RecordAnswer()` with `Model.KnowsSkill()`. Keep Calculus 1 history isolated and prevent resetting Pre-calc from clearing it.

For Pre-calc, initially use transparent first-attempt performance and missed-question review. Introduce trained estimates only when a compatible model exists.

Record one graded prediction or transfer answer per question through the existing assessment pipeline. Never award mastery for riding, grabbing or repeatedly guessing. Use the existing `SmartPractice.ReviewBelow` threshold to offer a relevant hands-on review before another question.

## 4. Demo video — 3 minutes 40 seconds

| Time | Shot |
|---|---|
| **0:00–0:12** | Cold open inside the descending cart. The ball rolls alongside. “What if you could feel the slope of a line?” |
| **0:12–0:32** | Cut to the classroom. Drag a line endpoint. The miniature ramp responds. Predict the drop. |
| **0:32–0:57** | Start the ride. Alternate headset footage with a side view showing the cart and growing rise/run triangle. Retain one uninterrupted descent. |
| **0:57–1:18** | Compare the steeper track. Freeze both triangles together. Show the ball finish times, then the flat and vertical cases. |
| **1:18–1:40** | Lift and rotate a glowing line through two stars. Reveal `y = mx + b`. |
| **1:40–2:00** | Learner moves and stops. Split-screen their body and the graph they generate. |
| **2:00–2:35** | Enter the giant hill. Squeeze the secant. Show `0.8 → 1.0 → 1.16 → 1.196` approaching `1.2`. |
| **2:35–2:57** | Open the same function in the grapher. Rotate it, change a parameter and probe its slope. |
| **2:57–3:15** | Spin a curve into a solid. Pull out a disk and double its radius. |
| **3:15–3:40** | Answer a real practice question. Show Calculus 1 Smart Practice and the course map. Close on “From feeling change to understanding calculus.” |

Capture actual headset interactions. Use an editor spectator camera for explanatory side shots. Keep the normal course accessible separately from the curated demo.

## 5. Build order

Each cell represents roughly one engineer-day. Engineer A owns shared runtime and demo integration. Engineer B owns independent activities, learning logic and tests.

| Day | Engineer A | Engineer B |
|---|---|---|
| 1 | Restore `MasteryCourse` interface methods and menu behavior | Course-specific question IDs, Tutor guards and model tests |
| 2 | Rig movement mode, abort handling and fades | `SlopeRideMath.cs`, geometry and timing tests |
| 3 | Cart, track and ball implementation | Motion graph matching challenge |
| 4 | Ramp prediction, comparison and stationary mode | Spatial line matching |
| 5 | PICO comfort testing and ride tuning | Spatial hill renderer |
| 6 | Grapher preset and return flow | Secant integration and limiting-slope check |
| 7 | Curated intro sequence, menu layout and review hooks | Parallel/perpendicular activity |
| 8 | Headset profiling, accessibility and input recovery | Spatial tangent activity |
| 9 | Demo capture tools and visual polish | Revolution cross-section and checks |
| 10 | Full device regression and video capture | Independent learning-flow testing and demo edit |

Engineer A registers all new activities in module files after handoff, avoiding concurrent edits.

**First release milestone, day 6.** A comfortable ride, motion matching, spatial lines, secant squeeze and connected grapher already form a compelling demonstration.

## 6. Risks and release criteria

| Risk | Release requirement |
|---|---|
| Motion sickness | Test seated and standing with first-time VR users. Stop immediately on discomfort. Keep Watch available throughout. No universal comfort guarantee. |
| Standalone performance | Sustain the app's 72 Hz target, approximately 13.9 ms per frame. Pool geometry, reuse materials, cache text and avoid mesh regeneration every frame. |
| Tracking and navigation | Test repeated rides, aborts, headset removal, recentering and returning to the menu. Verify no rig drift or stuck controls. |
| Mathematical misconceptions | Distinguish signed slope, physical steepness, velocity and speed. Verify every visual against its underlying calculation. |
| Scope | Finish one excellent connected journey before expanding additional units. Keep later activities independently removable. |

**Definition of done:** A new learner can complete the demo without coaching, explain why two ramps differ, solve an unfamiliar slope question and describe how a secant becomes a tangent.

*Review status: source and model metadata inspected read-only. Ride timings and secant values checked numerically. Unity compilation, headset performance and comfort remain unverified.*