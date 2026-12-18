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

        public virtual void Enter(LessonContext ctx) { }
        public virtual void Tick(LessonContext ctx, float dt) { }
        public virtual void Exit(LessonContext ctx) { }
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
        public Transform Stage;
        public Transform StepRoot;
        public Transform Head;
        public float Time;

        /// <summary>Furthest a 3D object may be placed toward the board (stage z), so it never sinks into it.</summary>
        public float MaxFrontZ = 2.0f;

        /// <summary>
        /// A point <paramref name="distance"/> metres in front of where the learner stands now (facing the board), at
        /// <paramref name="height"/> above the floor, for 3D objects that are not on the board. Follows the learner
        /// if they walked during an earlier step, but never goes past <see cref="MaxFrontZ"/>.
        /// </summary>
        public Vector3 InFront(float distance, float height)
        {
            Vector3 at = Head != null ? Stage.InverseTransformPoint(Head.position) : Vector3.zero;
            return Stage.TransformPoint(new Vector3(at.x, height, Mathf.Min(at.z + distance, MaxFrontZ)));
        }
    }

    /// <summary>A planned module that is not playable yet; listed in the menu so the roadmap is visible.</summary>
    public readonly struct RoadmapEntry
    {
        public readonly string Subject, Title, Hook;
        public RoadmapEntry(string subject, string title, string hook) { Subject = subject; Title = title; Hook = hook; }
    }
}
