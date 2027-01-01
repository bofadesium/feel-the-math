using System;
using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning.Phone
{
    /// <summary>
    /// The lessons are written for a headset: point with the controller, pull the trigger, push the stick. The phone version
    /// says the same thing for a finger on a screen. The lessons keep one text; this changes the words on their way to the board.
    /// </summary>
    public static class PhoneWords
    {
        /// <summary>From the headset's words to the phone's, tried in this order: whole sentences first, then what is left over.</summary>
        private static readonly (string headset, string phone)[] Pairs =
        {
            // The menu and the first page of a lesson.
            ("Point at a button and pull the trigger to press it. In the PICO Emulator, a mouse click is the trigger.",
             "Tap a button to press it. Pinch to zoom in, and drag with two fingers to look around."),
            ("Controls: point with the controller and hold the trigger to grab things on the board. A = Next, B = Back. The left stick walks.\n\n" +
             "In the PICO Emulator: the mouse points, a click is the trigger, Delete = A, Space = B, and W A S D walk.",
             "Controls: tap a button to press it, and drag things on the board with one finger. Pinch to zoom in, and drag with two fingers to look around.\n\n" +
             "Where you need to walk, a round stick appears at the bottom right."),
            ("Point at one and pull the trigger, or press Next", "Tap one, or press Next"),

            // Questions.
            ("Point at an answer and pull the trigger", "Tap an answer"),
            ("point at an answer and pull the trigger", "tap an answer"),
            ("Point at the keys and pull the trigger to type.", "Tap the keys to type."),
            ("Point at the curve and pull the trigger to answer.", "Tap the curve to answer."),
            ("Point at a spot on the curve", "Tap a spot on the curve"),
            ("Point at a peak", "Tap a peak"),
            ("Point at the relative maximum", "Tap the relative maximum"),
            (" A = next question. B = back to your skills.", " Next leads to the next question, and Back to your skills."),
            (" A = next question.", " Next leads to the next question."),
            ("then press A (or the button) for the question", "then press the button for the question"),
            ("Point at Back to leave.", "Tap Back to leave."),

            // Pre-calculus.
            ("Point at a yellow end of the line, hold the trigger and drag it (or use the right stick to move the right end).", "Drag a yellow end of the line with your finger."),
            ("Point at a slider, hold the trigger and drag (or use the right stick: left and right for m, up and down for b).", "Drag a slider with your finger."),
            ("(hold the trigger near a point; the right stick moves Q)", "with your finger"),
            ("Hold the trigger on the graph and slide Q toward P. Then keep holding it on P: Q creeps closer and closer, but never arrives (the right stick works too).",
             "Put a finger on the graph and slide Q toward P. Then keep it on P: Q creeps closer and closer, but never arrives."),
            ("Point and pull the trigger to press a button. During a ride, look down to see the track, and press B to stop.",
             "Tap a button to press it. During a ride, drag to look around, down to see the track, and tap Back to stop."),
            ("look down to see the track", "drag to look around"),
            ("Press B to stop", "Tap Back to stop"),
            ("B stops the ride", "Back stops the ride"),
            ("Move to the start distance. Press the trigger and wait for 3, 2, 1.", "Move to the start distance. Tap the board and wait for 3, 2, 1."),
            ("Walk if you have room, or push the left stick / W and S.", "Push the round stick up to walk to the board, and down to walk back."),
            ("Press the trigger", "Tap the board"),
            ("Press trigger to retry", "Tap the board to retry"),

            // Calculus.
            ("Walk toward the board, stop, then walk back (or push the left stick / W and S).", "Walk toward the board with the round stick, stop, then walk back."),
            ("Point at the top graph and hold the trigger, then drag left and right (or use the right stick).", "Put a finger on the top graph and drag left and right."),
            ("Hold the trigger on the graph and slide toward x = 1 (or use the right stick; it slows down near 1 so you can creep in).",
             "Put a finger on the graph and slide toward x = 1. Close to 1, use the round stick: it slows down there, so you can creep in."),
            ("Pull the trigger (or push the right stick up) to split every block in two. Stick down undoes.", "Tap the board to split every block in two."),
            ("Point at it, hold the trigger and drag up or down to roll it around the axis. Twisting your wrist or pushing the right stick works too.",
             "Put a finger on it and drag up or down to roll it around the axis."),
            ("Point anywhere on the field and pull the trigger to drop a starting point (or steer the yellow cursor with the right stick).", "Tap anywhere on the field to drop a starting point."),
            ("Aim: point on the board.", "Aim: drag on the board."),
            ("(Or use the right stick: left-right for angle, up-down for speed.) Pull the trigger to throw.", "Lift your finger to throw."),
            ("Pull the trigger (or push the right stick up) to add the next term", "Tap the board to add the next term"),
            ("Stick down takes one away.", "After the last one it starts over."),
            ("Point at the graph (or push the right stick left / right) to compare", "Drag along the graph to compare"),

            // The real world and story mode.
            ("Walk to the green gate and back. No room? Push the left stick, or hold W and S in the emulator.", "Walk to the green gate and back: push the round stick up and down."),
            ("(buttons, or right stick up and down)", "with the buttons"),
            ("Hold the trigger on the graph and slide to change the cut", "Slide a finger along the graph to change the cut"),
            ("Hold the trigger and draw, anything", "Draw with your finger, anything"),

            // The 3D grapher.
            ("The graph floats in front of you. Hold the trigger on it to turn it, or walk around it. Point at a surface to read it.",
             "Drag the graph to turn it, and pinch to zoom in. Tap a surface to read it."),
            ("Walk: left stick or W A S D\nDrop a ball: point, pull the trigger", "Walk: the round stick   Look: drag\nDrop a ball: tap the hill"),
            ("Back (B)", "Back"),

            // Teaching the class: on a phone the room turns by itself.
            ("Turn to the class and explain it as if nobody there", "Explain it as if nobody in the class"),
            ("Then turn round, or press Explain it again, and", "Then press Explain it again and"),
            ("press Begin and turn to the class.", "press Begin: the class is waiting."),
            ("To the class behind you, without", "To the class, without"),

            // Speech.
            ("free space on the headset", "free space on the phone"),
            ("This headset", "This phone"),
            ("this headset", "this phone"),
            ("the headset", "the phone"),

            // Whatever a new lesson says that is not in this list yet (the last Leftovers pairs).
            ("pull the trigger", "tap"),
            ("Pull the trigger", "Tap"),
            ("hold the trigger", "touch and hold"),
            ("Hold the trigger", "Touch and hold"),
            ("the right stick", "the round stick"),
            ("the left stick", "the round stick"),
        };

        private const int Leftovers = 6;

        /// <summary>The headset's sentences that have their own words here, for a test that looks for them in the lessons.</summary>
        public static IEnumerable<string> Sentences => Pairs.Take(Pairs.Length - Leftovers).Select(p => p.headset);

        /// <summary>One of these is in every sentence that needs other words. Most text on a board has none, and is left alone at once.</summary>
        private static readonly string[] Signs = { "rigger", "tick", "PICO", "eadset", "oint at ", "oint on ", " A ", "press B", "Press B", "B stops", "(B)", "look down", "urn to the class", "turn round", "class behind you" };

        /// <summary>The same text for someone with a phone in their hands.</summary>
        public static string For(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            bool any = false;
            foreach (var sign in Signs) if (text.IndexOf(sign, StringComparison.Ordinal) >= 0) { any = true; break; }
            if (!any) return text;
            foreach (var (headset, phone) in Pairs)
                if (text.IndexOf(headset, StringComparison.Ordinal) >= 0) text = text.Replace(headset, phone);
            return text;
        }
    }
}
