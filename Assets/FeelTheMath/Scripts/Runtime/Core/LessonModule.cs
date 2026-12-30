using System;
using System.Collections.Generic;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>
    /// A self-contained lesson (for example "Calculus in your body" or, later, "Circuits as ODEs").
    /// Add a new module by writing a class that implements this interface and marking it with
    /// <see cref="LessonModuleAttribute"/>; <see cref="ModuleCatalog"/> finds it and lists it in the menu.
    /// </summary>
    public interface ILessonModule
    {
        /// <summary>Stable id, such as "calc1.intro".</summary>
        string Id { get; }
        string Title { get; }
        /// <summary>Course family shown in the menu, such as "Calculus 1" or "Physics 1".</summary>
        string Subject { get; }
        /// <summary>One sentence for the menu.</summary>
        string Summary { get; }
        /// <summary>Menu order; lower first.</summary>
        int Order { get; }
        /// <summary>Fresh steps each time the lesson starts.</summary>
        IReadOnlyList<LessonStep> CreateSteps();
    }

    /// <summary>A lesson that was opened from another page: Back on its first step, and Finish on its last one, lead there and not to the menu.</summary>
    public interface ILeadsBack
    {
        void Leave();
    }

    /// <summary>Marks a playable module so the catalog discovers it.</summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class LessonModuleAttribute : Attribute { }

    /// <summary>
    /// One beat of a lesson: an interaction with a clear goal. The runner calls Enter, then Tick every frame,
    /// then Exit. Anything a step spawns should go under <see cref="LessonContext.StepRoot"/>, which the runner
    /// clears between steps.
    /// </summary>
    public abstract class LessonStep
    {
        public abstract string Title { get; }
        /// <summary>What to do, in plain words. Shown on the instruction panel.</summary>
        public abstract string Instructions { get; }
        /// <summary>Live numbers or feedback, refreshed every frame.</summary>
        public virtual string Readout => string.Empty;
        /// <summary>True once the learner has done the thing; the Next button lights up.</summary>
        public bool Completed { get; protected set; }

        /// <summary>When true, Next stays disabled until <see cref="Completed"/>: practice must be answered correctly, a test finished.</summary>
        public virtual bool RequiredToContinue => false;

        /// <summary>When true, Back and Next are both disabled (an exam in progress has its own buttons).</summary>
        public virtual bool LocksNavigation => false;

        /// <summary>True while answers count toward a score; the boards that keep earlier pages are blank then.</summary>
        public virtual bool IsTest => LocksNavigation;

        /// <summary>The step may use the A button / Enter itself (for example "next question"). Return true if it did.</summary>
        public virtual bool OnNextPressed() => false;

        /// <summary>
        /// B pressed: return true if the step used it (for example, to stop a ride). In the PICO Emulator the PC's space bar
        /// is B, so a step that would lose the learner's work keeps B to itself and says how to leave (<see cref="BackGuard"/>).
        /// </summary>
        public virtual bool OnBackPressed() => false;

        /// <summary>A hint above the panel's buttons while this step is on, or null for the usual one.</summary>
        public virtual string Hint => null;

        /// <summary>The step that Back leads to, for lessons whose steps are picked from a list; -1 for the one before.</summary>
        public virtual int BackTo => -1;

        /// <summary>What the round stick does on a phone, which has no other. Most steps need none.</summary>
        public virtual Thumbstick Thumbstick => Thumbstick.None;

        /// <summary>
        /// On a phone the camera frames the board and every 3D object of the step by itself. A step that knows better adds the
        /// world points that must stay in the picture beside the board, and returns true.
        /// </summary>
        public virtual bool PhonePoints(LessonContext ctx, List<Vector3> points) => false;

        public virtual void Enter(LessonContext ctx) { }
        public virtual void Tick(LessonContext ctx, float dt) { }
        public virtual void Exit(LessonContext ctx) { }
    }

    /// <summary>
    /// Keeps B from throwing work away. The space bar is B in the PICO Emulator, and whoever types an answer there presses it
    /// after every word. B then only says how to leave; the Back button on the panel still leaves at once.
    /// </summary>
    public sealed class BackGuard
    {
        public const float Seconds = 6;
        private float _until = -1;

        /// <summary>Call it from <see cref="LessonStep.OnBackPressed"/>, with whether there is anything to lose.</summary>
        public bool Holds(bool somethingToLose)
        {
            _until = somethingToLose ? Time.time + Seconds : -1;
            return somethingToLose;
        }

        /// <summary>For <see cref="LessonStep.Hint"/>: what to say for a few seconds after B, else null.</summary>
        public string Hint(string whatIsLost) => Time.time < _until ? $"Leaving loses {whatIsLost}. Point at Back to leave." : null;
    }

    /// <summary>A step that only shows text (intro, recap).</summary>
    public sealed class TextStep : LessonStep
    {
        private readonly string _title, _body;
        public TextStep(string title, string body) { _title = title; _body = body; Completed = true; }
        public override string Title => _title;
        public override string Instructions => _body;
    }

    /// <summary>Everything a step may use: input, the board, materials, and a root to spawn under.</summary>
    public sealed class LessonContext
    {
        public PlayerInput Input;
        public Palette Palette;
        public Board Board;
        public InstructionPanel Panel;
        public SlidingBoards Pages;
        public Transform Stage;
        public Transform StepRoot;
        public Transform Head;
        public float Time;
        /// <summary>The phone's screen, or null in the headset.</summary>
        public PhoneView Phone;
        /// <summary>The room's lamps, or null when the room could not be drawn.</summary>
        public RoomLights Room;
        /// <summary>Turns the room round the learner: true to look at the class from in front of it, false for the board. Leaving a step turns it back.</summary>
        public Action<bool> FaceClass;

        /// <summary>Furthest a 3D object may be placed toward the board (stage z), so it never sinks into it.</summary>
        public float MaxFrontZ = 2.0f;
        /// <summary>Furthest to the right a 3D object may be placed (stage x): the board with the previous page starts there.</summary>
        public float MaxRightX = 0.6f;

        /// <summary>
        /// A point <paramref name="distance"/> metres in front of where the learner stands now (facing the board), at
        /// <paramref name="height"/> above the floor, for 3D objects that are not on the board. Follows the learner
        /// if they walked during an earlier step, but never goes past <see cref="MaxFrontZ"/> and <see cref="MaxRightX"/>.
        /// </summary>
        public Vector3 InFront(float distance, float height)
        {
            Vector3 at = Head != null ? Stage.InverseTransformPoint(Head.position) : Vector3.zero;
            return Stage.TransformPoint(new Vector3(Mathf.Min(at.x, MaxRightX), height, Mathf.Min(at.z + distance, MaxFrontZ)));
        }

        private readonly List<GameObject> _hidden = new List<GameObject>();

        /// <summary>
        /// False hides the lecture hall, the view outside and all that stands in them, except the lights, for a step that
        /// takes the learner somewhere else: call it before building that place. True brings back what was hidden.
        /// </summary>
        public void ShowRoom(bool show)
        {
            if (show)
            {
                foreach (var part in _hidden) if (part != null) part.SetActive(true);
                _hidden.Clear();
                return;
            }
            foreach (var parent in new[] { Stage, StepRoot })
            foreach (Transform part in parent)
            {
                if (part == StepRoot || !part.gameObject.activeSelf || part.GetComponentInChildren<Light>() != null) continue;
                part.gameObject.SetActive(false);
                _hidden.Add(part.gameObject);
            }
        }
    }

    /// <summary>
    /// A course made of units that unlock in order (mastery-based), plus a final exam. Mark the class with
    /// <see cref="CourseAttribute"/>; the menu shows it as a course map.
    /// </summary>
    public interface ICourse
    {
        string Id { get; }
        string Title { get; }
        /// <summary>One line under the course title on the menu.</summary>
        string Tagline { get; }
        /// <summary>Menu order; lower first (Pre-calculus comes before Calculus 1).</summary>
        int Order { get; }
        /// <summary>Name of the final exam as it is written in a sentence, such as "course challenge".</summary>
        string ChallengeName { get; }
        /// <summary>Units still to be built, shown as "coming soon" rows on the course map.</summary>
        IReadOnlyList<string> PlannedUnits { get; }
        Learning.CourseProgress Progress { get; }
        int UnitCount { get; }
        /// <summary>Short unit name that fits a menu button.</summary>
        string UnitLabel(int unit);
        /// <summary>The whole unit: ideas, practice, quizzes and the unit test.</summary>
        ILessonModule CreateUnit(int unit);
        /// <summary>Only the unit test, to test out of a unit you already know.</summary>
        ILessonModule CreateUnitTest(int unit);
        /// <summary>The cumulative final exam.</summary>
        ILessonModule CreateChallenge();
        /// <summary>True when the trained student model covers this course, so pass chances and smart practice are shown.</summary>
        bool HasStudentModel { get; }
        /// <summary>Questions picked by the student model from your weakest sections (see <see cref="Tutor"/>), or null without the model.</summary>
        ILessonModule CreateSmartPractice();
        /// <summary>The student model's chance that you would master this unit's test now, or -1 before you've answered anything in it.</summary>
        double UnitPassChance(int unit);
    }

    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class CourseAttribute : Attribute { }

    /// <summary>A planned module that is not playable yet; listed in the menu so the roadmap is visible.</summary>
    public readonly struct RoadmapEntry
    {
        public readonly string Subject, Title, Hook;
        public RoadmapEntry(string subject, string title, string hook) { Subject = subject; Title = title; Hook = hook; }
    }
}
