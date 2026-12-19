> Written by Codex (OpenAI) with web search for this project, 2026-12-19. The sources were not individually re-checked by the team.

# Feel the Math — VR design and performance guide

**Make the mathematics feel physically real.** Moving a line endpoint should immediately tilt the ramp, change the equation and produce a satisfying mechanical response. Riding the result should be memorable, optional and comfortable.

For the hackathon, prioritize three things above visual complexity:

1. Rock-solid frame rate and comfortable motion.
2. Responsive, predictable interaction.
3. An unmistakable connection between the mathematics and the physical world.

The numbers below are recommended starting settings for this app unless explicitly attributed to research. They require testing on actual PICO headsets.

---

## 1. Make the sled ride comfortable

### Understand what causes discomfort

**Vection** is the sensation of moving when your body is stationary. A descending sled creates particularly challenging visual motion because the eyes perceive acceleration and elevation changes that the inner ear cannot detect.

Meta recommends minimizing acceleration duration, controlling camera elevation, reducing peripheral motion and preserving consistent head tracking. [1][2]

There is **no universal safe maximum speed or acceleration**.

Controlled experiments provide useful context:

| Experimental motion | Mean discomfort onset |
|---|---:|
| Forward translation | ~1.2 m/s |
| Lateral translation | 0.597 m/s |
| Vertical translation | 0.395 m/s |
| Vertical acceleration | 0.311 m/s² |
| Pitch rotation | 14.6°/s |

These are experimental averages from moving visual fields, with substantial individual variation. They are not validated sled speed limits. [3][4]

### Recommended ride configuration

| Parameter | Starting setting |
|---|---|
| Ride duration | 5–8 seconds |
| Forward speed | 0.6–1.2 m/s |
| Vertical speed | ≤0.25 m/s |
| Visible sustained acceleration | Avoid |
| Camera pitch and roll | 0° artificial rotation |
| Camera shake and head bob | None |
| Start/end fade | 200–300 ms |
| Abort response | By the next rendered frame |
| Optional snap turning outside ride | 30° per press |

**Use constant velocity during the visible ride.** Establish speed beneath the opening fade and stop beneath the closing fade. Long cinematic acceleration curves prolong sensory conflict.

If acceleration must be visible for teaching purposes, test a gentle profile around **0.2 m/s²**, and offer a stationary alternative.

### Preserve the mathematics

Keep the tabletop ramp geometrically accurate. For the ride, calculate the descent angle using `atan(slope)`.

At a slope magnitude of 0.25, travelling horizontally at 1 m/s produces a vertical speed of 0.25 m/s. Use gentle slopes for the first-person demonstration.

For steeper slopes, offer a stationary spectator view of the ball and sled. Clearly distinguish controlled ride speed from physically simulated gravitational acceleration.

### Give the player a stable reference

Build a small sled cockpit:

- Two visible runners, a front lip and stationary handholds.
- A distant, level horizon.
- A ball visible ahead of the player.
- Sparse ground textures and distant scenery.

Keep the cockpit attached to the sled while preserving natural head movement. Avoid nearby trees, rapidly passing fence posts and textured ground rushing past the eyes.

### Improve the comfort tunnel

Fernandes and Feiner investigated dynamic field-of-view restriction using **80° and 90° minimum FOVs**, finding reduced discomfort under their experimental conditions. [5]

Start with:

- **Stationary:** completely clear peripheral vision.
- **Moving:** approximately 90° clear central diameter.
- **Extra comfort:** 80° clear diameter.
- **Feather:** 10–15° gradual darkening toward the edges.
- **Transition:** close over 300–500 ms and reopen over 500–800 ms.

Use a soft near-black edge reaching roughly 90% opacity. Implement this as a stereo-compatible overlay without changing the headset camera projection.

### Safety and accessibility

Default to a seated ride. Allow standing interaction elsewhere, with height recalibration.

Offer **Ride**, **Watch** and **Skip** with equal lesson credit. Teach B abort before movement begins. Abort should immediately stop artificial movement and fade back to the classroom.

Keep the demo under five minutes. PICO recommends breaks every 30 minutes and stopping immediately if discomfort occurs. [6]

---

## 2. Make interactions feel tangible

Use the interaction method that best matches each mathematical action.

| Activity | Preferred interaction |
|---|---|
| Line endpoints | Controller ray + trigger |
| Matching sliders | Ray constrained to slider axis |
| Secant approaching tangent | Grab and slide along curve |
| Graph cube | Direct grip and rotation |
| Distance-time graph | Physical walking, with seated alternative |
| Quiz and navigation | Ray + trigger |

Meta and Apple recommend distant interaction for frequently used controls and direct manipulation for appropriate nearby objects. Sustained reaching causes arm fatigue, often called *gorilla arm*. [7][8]

### Give every draggable object four states

| State | Feedback |
|---|---|
| Available | Visible handle and subtle outline |
| Hovered | 12% enlargement and brighter outline |
| Held | Solid highlight and short vibration |
| Released | Snap animation, click and confirmation |

Use shape changes alongside color so feedback remains accessible.

**Make grabbing forgiving.**

- Hit collider approximately **1.5×** the visible handle diameter.
- Capture the selected handle until trigger release, even when the ray slips away.
- Constrain dragging mathematically to the board plane.
- Snap within **0.08 graph units** of meaningful values.
- Release snapping beyond **0.14 units** to prevent jitter.
- Update the line, ramp and equation together in the same frame.

### Haptic starting values

| Event | Amplitude (0–1) | Duration |
|---|---:|---:|
| Grab | 0.25 | 25 ms |
| Grid snap | 0.15 | 15 ms |
| Correct match | 0.50 | 60 ms |
| Invalid action | Two 0.25 pulses | 35 ms each |

Test controller-specific behavior. Limit repeated snap feedback to approximately **8 events per second**.

### Reach and two-handed manipulation

Place frequently grabbed objects **40–50 cm ahead**, around elbow height or **20–35 cm below eye level**. Let users reposition the table.

For the graph cube:

- One grip rotates it around its center.
- Two grips rotate and scale it, constrained to **0.6–1.8×**.
- Releasing either grip must preserve the current transform.
- Provide an obvious Reset View button.

Keep one-handed operation fully functional.

---

## 3. Design readable world-space UI

PICO 4 provides approximately **20.6 pixels per degree (PPD)**. PICO 4 Ultra specifies 20.6 average and 22.5 central PPD. [9][10]

Microsoft's mixed-reality typography research suggests approximately 0.35–0.4° minimum legibility and 0.6–0.75° comfortable text at two meters. [11]

Use more generous sizing for mathematical notation.

### Recommended dimensions

| Element | Angular size | Physical size at 1.5 m |
|---|---:|---:|
| Smallest useful label | 0.6° | 16 mm |
| Body text | 0.8–1° | 21–26 mm |
| Equations | 1.2–1.5° | 31–39 mm |
| Heading | 1.6–2° | 42–52 mm |
| Button hit target | ≥3° | ≥79 mm |
| Button spacing | ≥0.6° | ≥16 mm |

At 20.6 PPD, a 1° character occupies approximately **21 display pixels** before rendering and optical losses.

Calculate actual visible character height using:

`height = 2 × distance × tan(angle / 2)`

Measure rendered glyphs in the headset. TextMeshPro font size alone cannot establish angular readability.

### Panel layout

- Main board **1.5–2 m away**, spanning approximately **40–50°** horizontally.
- Center primary content **5–10° below** neutral gaze.
- Keep instructions to **35–50 characters per line**, ideally three lines or fewer.
- Use dark, opaque panels with light text. Target **7:1 contrast**, using WCAG's enhanced contrast criterion as a reference. [12]
- Keep Back and Next consistently positioned at the bottom.
- Use a fixed world-space board with a manual recenter button. Avoid continuously chasing the player's head.

Give negative signs, decimal points, exponents and fraction bars particular attention. Use sufficiently thick graph lines, approximately **0.15–0.25°** wide.

For spoken answers, show the recognized expression and allow correction before submission. Keep keyboard entry available.

---

## 4. Add inexpensive polish through sound and motion

Spatial audio makes interactions easier to locate and reinforces the feeling that objects occupy physical space. [13]

| Event | Suggested effect |
|---|---|
| Endpoint selected | Soft magnetic click |
| Endpoint crosses integer | Quiet wooden tick |
| Ramp changes angle | Short mechanical hinge sound |
| Ball moves | Localized rolling loop, pitch follows speed |
| Sled moves | Gentle wind that increases with speed |
| Correct solution | Two-note resolution and brief glow |
| Incorrect solution | Soft muted tap with helpful explanation |

Use three slightly different samples for repeated clicks, with approximately **±4% pitch variation**.

Start visual feedback on the next frame, schedule sound and haptics immediately, and aim for perceived confirmation within **50 ms**.

Use **100–180 ms** UI animations. Add contact shadows beneath the ball and cube. A short glow travelling from the equation to the ramp can communicate their relationship.

Avoid camera shake, constant controller vibration and large particle celebrations.

---

## 5. Build a four-minute demo

| Time | Experience |
|---|---|
| 0:00–0:20 | Calibrate height and grab a glowing endpoint |
| 0:20–1:00 | Change slope and watch the ramp respond |
| 1:00–1:30 | Predict which slope makes the ball move faster |
| 1:30–1:50 | Choose Ride or Watch |
| 1:50–2:40 | Squeeze a secant toward a tangent |
| 2:40–3:25 | Grab and rotate the 3D graph |
| 3:25–4:00 | Answer a transfer question and reveal the result |

Keep walking and extended quizzes available as additional lessons.

Start inside the classroom with one actionable instruction: **“Point at the glowing dot and hold the trigger.”**

Reveal subsequent controls when needed. After **5 seconds** of inactivity, demonstrate the intended action with a ghost hand or animated ray.

### Recording the hackathon video

Use a separate spectator camera in the laptop build:

- **1080p, 60 fps**, 16:9.
- **65–75° vertical camera FOV**.
- Smooth position and rotation over **100–200 ms**.
- Remove artificial camera roll.
- Show an external angle during the sled descent.
- Cut between first-person manipulation, the physical player and the mathematical result.

Never smooth the actual headset camera. Avoid rendering an extra spectator camera on standalone hardware unless profiling confirms sufficient capacity.

---

## 6. Standalone PICO performance budget

PICO 4 supports 72/90 Hz. PICO 4 Ultra specifies 90 Hz. [9][10]

### Initial project budgets

These are engineering targets for this relatively simple application, not manufacturer limits.

| Metric | PICO 4 | PICO 4 Ultra |
|---|---:|---:|
| Target refresh | 72 Hz, then test 90 | 90 Hz |
| Frame deadline | 13.89 ms | 11.11 ms |
| CPU and GPU time, each | ≤11 ms | ≤9 ms |
| Visible draw calls | ≤100 | ≤150 |
| Visible triangles | ≤150,000 | ≤250,000 |
| Steady-state GC allocations | 0 B/frame | 0 B/frame |

Optimize against the original PICO 4 first. A stable 72 Hz experience is preferable to frequently missing 90 Hz deadlines.

### Unity 6 URP settings

Unity's untethered XR guidance recommends Vulkan, Forward rendering, MSAA and avoiding expensive screen-space effects. [14]

| Setting | Starting value |
|---|---|
| Graphics API | Vulkan |
| Rendering path | Forward |
| Stereo | Multiview / Single Pass |
| MSAA | 2×, test 4× for graph clarity |
| Render scale | 1.0, test 0.9 if GPU-bound |
| Fixed foveated rendering | Low, then test Medium |
| HDR, SSAO, bloom, motion blur | Off |
| Opaque/depth textures | Off unless required |
| Lighting | Baked or unlit |
| Real-time shadows | Off initially |
| SRP Batcher | On |

PICO documents multiview rendering and fixed foveated rendering support. [15][16] Check peripheral equation readability before increasing foveation.

### Optimize the mathematics

- Use shared materials and reuse `LineRenderer` objects.
- A straight line needs **2 vertices**. Start curves at **64–128 samples**.
- Update graph geometry only when parameters change.
- Combine static grid lines into one mesh.
- Reuse position arrays and avoid per-frame object creation.
- Use TextMeshPro SDF atlases containing all required mathematical symbols.
- Separate frequently changing labels from static canvases.
- Avoid updating unchanged text every frame.

Profile the busiest scene during active dragging and riding. Run a **15-minute repeated demo** to expose thermal throttling. Use Unity Profiler and PICO Metrics HUD. [17]

The laptop emulator can validate lesson logic and interaction flow. Headset comfort, stereo readability and sustained performance require hardware testing.

---

## 7. Make immersion improve learning

Research supports a measured approach.

- **Wu, Yu and Gu (2020)** analyzed 35 studies and found a small overall learning advantage for immersive VR, with an effect size of 0.24. [18]
- **Makransky et al. (2019)** found greater presence but lower learning and higher cognitive load in an immersive science simulation. [19]
- **Parong and Mayer (2018)** found that segmenting a VR lesson and asking students to summarize improved test performance. [20]
- Research on seductive details shows that interesting but irrelevant material can interfere with learning. [21]

### Apply this directly

Use a repeating learning sequence:

**Predict → Manipulate → Observe → Explain**

Before riding, ask which slope produces the faster descent. Afterward, present a different graph and ask the student to explain their prediction.

For the tangent lesson, keep the changing secant, shrinking horizontal difference and numerical slope visible together. Prevent division by zero as the points converge.

For the walking graph, distinguish distance travelled from displacement. Walking backward should not decrease cumulative distance.

### Examples worth studying

- **Prisms Math** grounds mathematical ideas in physical problems before connecting them to symbolic representations. Borrow its progression from experience to equation. [22]
- **Calcflow** lets learners manipulate vectors and explore calculus geometrically. Borrow its direct spatial manipulation and immediate visual feedback. [23]

Judge learning through a new problem the student has never seen, alongside enjoyment and presence.

---

## 8. Prioritized top 15 checklist

| # | Change | Why | Target |
|---:|---|---|---|
| 1 | Stabilize headset performance | Prevent judder | 72/90 Hz sustained |
| 2 | Add Ride, Watch and Skip | Accommodate motion sensitivity | 3 equivalent paths |
| 3 | Make B abort immediate | Restore control | ≤1 frame |
| 4 | Remove artificial camera rotation | Reduce sensory conflict | 0° pitch/roll |
| 5 | Limit sled motion | Reduce intense vection | ≤1.2 m/s forward, ≤0.25 m/s vertical |
| 6 | Tune dynamic vignette | Reduce peripheral motion | 80–90° aperture |
| 7 | Add sled cockpit and horizon | Provide stable visual references | 2 visible runners |
| 8 | Synchronize line, ramp and equation | Make causality obvious | Same frame |
| 9 | Enlarge interactive targets | Reduce missed selections | ≥3° collider |
| 10 | Increase mathematical text size | Improve readability | ≥1.2° equations |
| 11 | Add hover, grab and snap feedback | Make controls discoverable | ≤50 ms |
| 12 | Calibrate interaction height | Reduce arm fatigue | 40–50 cm reach |
| 13 | Add prediction and explanation | Strengthen understanding | 1 of each per concept |
| 14 | Record a stabilized spectator view | Make the demo understandable | 1080p60 |
| 15 | Test with first-time users | Find real usability failures | ≥5 users, first grab within 15 seconds |

**The highest-value improvement:** make dragging a single endpoint so responsive that a student immediately understands the relationship between slope, angle and physical motion.

---

## Sources

1. Meta, 2025. [Locomotion Best Practices](https://developers.meta.com/vr/design/locomotion-best-practices/).
2. Meta, 2025. [Locomotion Comfort and Usability](https://developers.meta.com/vr/design/locomotion-comfort-usability/).
3. Terenzi & Zaal, 2020. [Rotational and Translational Velocity and Acceleration Thresholds for the Onset of Cybersickness in Virtual Reality](https://ntrs.nasa.gov/citations/20200000787). NASA/AIAA.
4. Kim & Park, 2020. [The Onset Threshold of Cybersickness in Constant and Accelerating Optical Flow](https://doi.org/10.3390/app10217808). Applied Sciences.
5. Fernandes & Feiner, 2016. [Combating VR Sickness through Subtle Dynamic Field-of-View Modification](https://doi.org/10.1109/3DUI.2016.7460053). IEEE.
6. PICO, undated. [PICO Support FAQ — Dizziness and Discomfort](https://www.picoxr.com/global/support/faq).
7. Meta, 2026. [Hands UI Best Practices](https://developers.meta.com/vr/design/hands-ui-best-practices/).
8. Apple, 2023. [Design for Spatial Input](https://developer.apple.com/videos/play/wwdc2023/10073/). WWDC.
9. PICO, undated. [PICO 4 Product Specifications](https://www.picoxr.com/global/products/pico4/specs).
10. PICO, undated. [PICO 4 Ultra Specifications](https://www.picoxr.com/global/products/pico4-ultra/specs).
11. Microsoft, 2021. [Typography — Mixed Reality](https://learn.microsoft.com/en-us/windows/mixed-reality/design/typography).
12. W3C, 2023. [Web Content Accessibility Guidelines 2.2](https://www.w3.org/TR/2023/REC-WCAG22-20231005/).
13. Apple, 2023. [Explore Immersive Sound Design](https://developer.apple.com/videos/play/wwdc2023/10271/). WWDC.
14. Unity Technologies, Unity 6.0 manual, undated. [Optimize for Untethered XR Devices in URP](https://docs.unity3d.com/6000.0/Documentation/Manual/xr-untethered-device-optimization.html).
15. PICO Developer, undated. [Multiview Rendering](https://developer.picoxr.com/document/unity/multiview-rendering/).
16. PICO Developer, undated. [Hardware and Software Requirements](https://developer.picoxr.com/document/unity/hardware-and-software-requirements/).
17. PICO Developer, undated. [Metrics HUD](https://developer.picoxr.com/document/pico-unity-quickstart/metrics-hud/).
18. Wu, Yu & Gu, 2020. [Effectiveness of Immersive Virtual Reality Using Head-Mounted Displays on Learning Performance: A Meta-Analysis](https://doi.org/10.1111/bjet.13023). British Journal of Educational Technology.
19. Makransky, Terkildsen & Mayer, 2019. [Adding Immersive Virtual Reality to a Science Lab Simulation Causes More Presence but Less Learning](https://doi.org/10.1016/j.learninstruc.2017.12.007). Learning and Instruction.
20. Parong & Mayer, 2018. [Learning Science in Immersive Virtual Reality](https://doi.org/10.1037/edu0000241). Journal of Educational Psychology.
21. Sundararajan & Adesope, 2020. [Keep It Coherent: A Meta-Analysis of the Seductive Details Effect](https://eric.ed.gov/?id=EJ1263249). Educational Psychology Review.
22. Prisms of Reality, 2024. [A New Prism for Math Learning](https://www.prismsvr.com/post/a-new-prism-for-math-learning).
23. Nanome, 2016. [Calcflow](https://store.steampowered.com/app/547280/Calcflow/). Steam.