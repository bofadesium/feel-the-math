using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>Finds every playable <see cref="ILessonModule"/> and <see cref="ICourse"/>, and lists the planned ones.</summary>
    public static class ModuleCatalog
    {
        private static List<ILessonModule> _modules;

        public static IReadOnlyList<ILessonModule> Modules
        {
            get
            {
                if (_modules == null) _modules = Discover();
                return _modules;
            }
        }

        private static List<ICourse> _courses;

        /// <summary>Every course marked with <see cref="CourseAttribute"/>.</summary>
        public static IReadOnlyList<ICourse> Courses
        {
            get
            {
                if (_courses == null) _courses = Create<ICourse, CourseAttribute>().OrderBy(c => c.Order).ThenBy(c => c.Title).ToList();
                return _courses;
            }
        }

        /// <summary>What comes after Calculus 1. Each maps a math course to something you do with your body.</summary>
        public static readonly RoadmapEntry[] Roadmap =
        {
            new RoadmapEntry("Calculus 2", "Throw it: integrals of motion", "Throw a ball; its speed graph integrates into the arc you see."),
            new RoadmapEntry("Calculus 3", "Climb the surface: gradients", "Walk a hilly function; the steepest way up is the gradient."),
            new RoadmapEntry("Differential equations", "Circuits you can touch", "Charge a capacitor through a resistor and watch dV/dt = -V/RC fill up."),
            new RoadmapEntry("Linear algebra", "Matrices that move the room", "Grab basis vectors and warp space; then train a tiny neural net by hand."),
            new RoadmapEntry("Physics 1", "Springs and swings", "Pull a spring: Hooke's law, energy and simple harmonic motion."),
            new RoadmapEntry("Physics 2", "Fields around your hands", "Carry charges and see electric field lines bend."),
        };

        private static List<ILessonModule> Discover() =>
            Create<ILessonModule, LessonModuleAttribute>().OrderBy(m => m.Order).ThenBy(m => m.Title).ToList();

        private static IEnumerable<T> Create<T, TAttribute>() where TAttribute : Attribute
        {
            var found = new List<T>();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
                foreach (var t in types)
                {
                    if (t.IsAbstract || !typeof(T).IsAssignableFrom(t)) continue;
                    if (t.GetCustomAttribute<TAttribute>() == null) continue;
                    if (t.GetConstructor(Type.EmptyTypes) == null) continue;
                    try { found.Add((T)Activator.CreateInstance(t)); }
                    catch (Exception ex) { Debug.LogWarning($"[FeelTheMath] Could not create {t.Name}: {ex.Message}"); }
                }
            }
            return found;
        }
    }
}
