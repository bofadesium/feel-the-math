using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>Finds every playable <see cref="ILessonModule"/> and lists the planned ones.</summary>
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

        /// <summary>What comes after the first lesson. Each maps a math course to something you do with your body.</summary>
        public static readonly RoadmapEntry[] Roadmap =
        {
            new RoadmapEntry("Calculus 2", "Throw it: integrals of motion", "Throw a ball; its speed graph integrates into the arc you see."),
            new RoadmapEntry("Calculus 3", "Climb the surface: gradients", "Walk a hilly function; the steepest way up is the gradient."),
            new RoadmapEntry("Differential equations", "Circuits you can touch", "Charge a capacitor through a resistor and watch dV/dt = -V/RC fill up."),
            new RoadmapEntry("Linear algebra", "Matrices that move the room", "Grab basis vectors and warp space; then train a tiny neural net by hand."),
            new RoadmapEntry("Physics 1", "Springs and swings", "Pull a spring: Hooke's law, energy and simple harmonic motion."),
            new RoadmapEntry("Physics 2", "Fields around your hands", "Carry charges and see electric field lines bend."),
        };

        private static List<ILessonModule> Discover()
        {
            var found = new List<ILessonModule>();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
                foreach (var t in types)
                {
                    if (t.IsAbstract || !typeof(ILessonModule).IsAssignableFrom(t)) continue;
                    if (t.GetCustomAttribute<LessonModuleAttribute>() == null) continue;
                    if (t.GetConstructor(Type.EmptyTypes) == null) continue;
                    try { found.Add((ILessonModule)Activator.CreateInstance(t)); }
                    catch (Exception ex) { Debug.LogWarning($"[FeelTheMath] Could not create module {t.Name}: {ex.Message}"); }
                }
            }
            return found.OrderBy(m => m.Order).ThenBy(m => m.Title).ToList();
        }
    }
}
