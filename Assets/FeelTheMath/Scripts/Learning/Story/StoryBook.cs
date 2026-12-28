using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Learning.Calc1;
using FeelTheMath.Learning.Calc2;
using FeelTheMath.Learning.Calc3;
using FeelTheMath.Learning.Electromagnetism;
using FeelTheMath.Learning.LinearAlgebra;
using FeelTheMath.Learning.Odes;
using FeelTheMath.Learning.Precalc;
using FeelTheMath.Learning.Statistics;

namespace FeelTheMath.Learning.Story
{
    /// <summary>A difficulty: the grade every exam needs, how many failed exams a topic forgives, and its courses.</summary>
    public sealed class StoryLevel
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>The percentage that passes an exam.</summary>
        public int Grade { get; }
        /// <summary>How many failed exams a topic forgives. One more, and the topic starts over.</summary>
        public int Passes { get; }
        public IReadOnlyList<StoryCourse> Courses { get; }

        public StoryLevel(string id, string name, int grade, int passes, params StoryCourse[] courses)
        {
            Id = id; Name = name; Grade = grade; Passes = passes; Courses = courses;
            foreach (var c in courses) c.Level = this;
        }

        public int TopicCount => Courses.Sum(c => c.TopicCount);
    }

    /// <summary>A course in the story: it repairs one part of the observatory. Its topics are made when somebody opens it.</summary>
    public sealed class StoryCourse
    {
        private readonly Func<Course> _course;
        private readonly Func<TopicTalk[]> _talk;
        private StoryTopic[] _topics;

        public string Id { get; }
        public string Title { get; }
        /// <summary>The part of the observatory that it repairs, such as "the dome".</summary>
        public string Part { get; }
        /// <summary>What Professor Quill says when the course begins, and when its last topic is passed.</summary>
        public string Opening { get; }
        public string Ending { get; }
        public int TopicCount { get; }
        public StoryLevel Level { get; internal set; }

        public StoryCourse(string id, string title, int topics, string part, string opening, string ending, Func<Course> course, Func<TopicTalk[]> talk)
        {
            Id = id; Title = title; TopicCount = topics; Part = part; Opening = opening; Ending = ending; _course = course; _talk = talk;
        }

        public IReadOnlyList<StoryTopic> Topics
        {
            get
            {
                if (_topics != null) return _topics;
                var units = _course().Units;
                var talk = _talk();
                if (units.Count != talk.Length) throw new InvalidOperationException($"{Title} has {units.Count} units, but words for {talk.Length}.");
                return _topics = units.Select((u, i) => new StoryTopic(this, u, talk[i])).ToArray();
            }
        }
    }

    /// <summary>One topic: a unit of the course to study, and the three exams that lead to the next one.</summary>
    public sealed class StoryTopic
    {
        public StoryCourse Course { get; }
        public Unit Unit { get; }
        public TopicTalk Talk { get; }
        public int Number => Unit.Number;
        public string Title => Unit.ShortTitle;
        public StoryLevel Level => Course.Level;
        /// <summary>Stable id, such as "stats.u2".</summary>
        public string Key { get; }
        public StoryTopic Next => Number < Course.Topics.Count ? Course.Topics[Number] : null;

        public StoryTopic(StoryCourse course, Unit unit, TopicTalk talk)
        {
            Course = course; Unit = unit; Talk = talk;
            Key = $"{course.Id}.u{unit.Number}";
            for (int i = 0; i < talk.Prompts.Count; i++) talk.Prompts[i].Id = $"{Key}.say{i}";
            for (int i = 0; i < talk.Extra.Count; i++)
            {
                var q = talk.Extra[i];
                q.Unit = unit.Number; q.Skill = unit.Title; q.SkillKey = $"{Key}.story"; q.Id = $"{Key}.story.q{i}";
            }
        }
    }

    /// <summary>The story: an observatory that has been dark for years, and the nine courses that bring it back.</summary>
    public static class StoryBook
    {
        public const string Title = "The Dark Observatory";
        public const string Opening =
            "The observatory on the hill has been dark for thirty years. At the end of the term the town will tear it down, unless somebody gets it working again.\n\n" +
            "Everything in it runs on math. Professor Quill has the keys, and nine rooms full of broken things. You have the time.";
        public const string Ending =
            "The lamps are on, the dome turns, and the dishes listen. On the first clear night Professor Quill hands you the headphones: \"You first.\" " +
            "There it is, faint and steady: the first star this place has heard in thirty years.";

        private static StoryLevel[] _levels;
        public static IReadOnlyList<StoryLevel> Levels => _levels ??= new[]
        {
            new StoryLevel("easy", "Easy", grade: 70, passes: 5,
                new StoryCourse(PrecalcCourse.Id, "Pre-calculus", 6, "the tower",
                    "The tower comes first. Its ramp has crumbled, its stairs are gone, and nobody knows how high it was. Measure what is left, and we can build it again.",
                    "The tower stands. You can see it from the town.",
                    () => PrecalcCourse.Course, PrecalcTalk.Topics),
                new StoryCourse(StatisticsCourse.Id, "Statistics", 6, "the weather station",
                    "A telescope is no use under clouds. The weather station left us thirty years of messy notes. Find out what they really say, and which nights will be clear.",
                    "The weather station works. It says clear on Thursday, and how sure it is.",
                    () => StatisticsCourse.Course, StatisticsTalk.Topics),
                new StoryCourse(Calc1Course.Id, "Calculus 1", 8, "the dome",
                    "The dome has to turn with the sky, smoothly, and stop at the right spot. Its motor knows how fast. You have to know how far, and the other way round.",
                    "The dome turns without a sound, and stops where you tell it to.",
                    () => Calc1Course.Course, Calc1Talk.Topics)),
            new StoryLevel("medium", "Medium", grade: 80, passes: 4,
                new StoryCourse(Calc2Course.Id, "Calculus 2", 6, "the clock drive",
                    "The stars never stand still. The clock drive follows them along their curves, one tiny step after the other. It is the finest machine up here, and it is in pieces.",
                    "The clock drive ticks, and the stars stay still in the eyepiece.",
                    () => Calc2Course.Course, Calc2Talk.Topics),
                new StoryCourse(Calc3Course.Id, "Calculus 3", 6, "the mirror",
                    "The great mirror is a bowl of glass. Every spot on it slopes in its own direction, and all of them have to send their light to one point.",
                    "The mirror is ground and polished, and all its light meets in one point.",
                    () => Calc3Course.Course, Calc3Talk.Topics),
                new StoryCourse(LinearAlgebra1Course.Id, "Linear Algebra 1", 5, "the mount",
                    "The mount points the telescope. Three motors, three angles, one star: each motor moves everything a little, so you have to solve for all of them at once.",
                    "Give the mount a star, and it finds the way there.",
                    () => LinearAlgebra1Course.Course, LinearAlgebra1Talk.Topics)),
            new StoryLevel("hard", "Hard", grade: 90, passes: 3,
                new StoryCourse(LinearAlgebra2Course.Id, "Linear Algebra 2", 5, "the camera",
                    "A picture is a table of numbers, far too big and full of noise. The camera has to keep what matters in it and throw the rest away.",
                    "The first picture is sharp, and small enough to send down to the town.",
                    () => LinearAlgebra2Course.Course, LinearAlgebra2Talk.Topics),
                new StoryCourse(OdeCourse.Id, "Differential Equations", 6, "the dampers",
                    "When the wind blows, the whole telescope swings. Springs hold it and dampers calm it. Set them wrong, and it shakes itself apart.",
                    "The wind blows, and the telescope doesn't care.",
                    () => OdeCourse.Course, OdeTalk.Topics),
                new StoryCourse(ElectromagnetismCourse.Id, "Applied Electromagnetism", 6, "the lights and dishes",
                    "Now the power: lamps, motors, and the big dishes outside that listen to the sky. All of it is charges and fields. Bring it to life, and we can hear the stars.",
                    "The lights go on. Outside, the dishes turn toward the sky and listen.",
                    () => ElectromagnetismCourse.Course, ElectromagnetismTalk.Topics)),
        };

        public static IEnumerable<StoryCourse> Courses => Levels.SelectMany(l => l.Courses);
    }
}
