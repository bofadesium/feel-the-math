# Testing Feel the Math

No headset needed. These steps install the release APK in the official PICO Emulator and walk through the
6-minute lesson.

## 1. Set up the emulator

1. Install the PICO CLI and the PICO Emulator as described at <https://picospaceprogram.com> (PICO Emulator 6.x).
2. Start the emulator and check that it shows up:
   ```
   adb devices
   ```

## 2. Install the app

1. Download `FeelTheMath.apk` from the latest release of this repository.
2. Install and launch it:
   ```
   adb install -r FeelTheMath.apk
   adb shell monkey -p com.bofadesium.feelthemath -c android.intent.category.LAUNCHER 1
   ```
   or open **Feel the Math** from the emulator's app library.

## 3. Walk through the lesson

The app opens on a menu board. Point the controller ray at **Calculus 1: Calculus in your body** and pull the trigger.
A panel on your left shows what to do in each step; the **Next** button turns green when you've done it.

| Step | What to do | What you should see |
| --- | --- | --- |
| Welcome | Press Next (A / Space) | The controls |
| Speed is a slope | Walk (left stick / W and S) toward the board, stop, walk back | Top graph draws your distance live; the orange tangent tilts with your speed; bottom graph plots the speed |
| The slope at a point | Hold the trigger on the top graph and drag left / right (or right stick) | Tangent line and rise/run triangle follow the point; the slope curve is drawn below; at 70% explored the true derivative appears for comparison |
| Blocks become an integral | Pull the trigger (or right stick up) to split the blocks | Blocks stack up under the curve; the total area list on the right closes in on the true area |
| Spin a curve into a solid | Point at the curve in front of you, hold the trigger and drag up / down (or right stick / Q, E) | The curve rolls around the white axis and sweeps a purple solid; volume so far fills toward the full solid |
| Check yourself (after each of the four steps above) | Point at an answer and pull the trigger (or press 1 / 2 / 3). In the flat-tangent check, point at the curve itself | A wrong answer explains why and greys out; the right one turns green with the reason, and the readout says how many tries it took |
| What you just felt | Press Finish | Back to the menu |

## 4. Optional: run the math tests

```
dotnet test "Tools~/MathsTests"
```

Expected: all tests pass (derivatives, Riemann sums, Simpson's rule, volumes of revolution, speed from samples).
