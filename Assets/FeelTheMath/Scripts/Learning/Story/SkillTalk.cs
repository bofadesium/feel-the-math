using System;
using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning.Story
{
    /// <summary>Which word or question of a topic the learner explains to the class to show that they could teach a section.</summary>
    public static class SkillTalk
    {
        // One entry for each section of the topic, in order: "p0" is the first prompt of its TopicTalk, "t0" its first term.
        private static readonly Dictionary<string, string> Table = new Dictionary<string, string>
        {
            ["precalc.u1"] = "t0 t1 p0 t4 t5 p1", ["precalc.u2"] = "p0 t1 p1 p2 p3", ["precalc.u3"] = "t0 p0 p3 p2 p1",
            ["precalc.u4"] = "p0 t3 t4 p1 t7", ["precalc.u5"] = "p0 t5 p1 t6 p3", ["precalc.u6"] = "p1 p0 p2 p3 t7",
            ["stats.u1"] = "p0 p1 t5 t6 p3", ["stats.u2"] = "p0 p1 t3 p2 t7", ["stats.u3"] = "p0 t2 t3 p1 p2",
            ["stats.u4"] = "p0 p1 t4 t5 t6", ["stats.u5"] = "p2 t4 t5 p1 t7", ["stats.u6"] = "p0 p1 t3 p3 t6",
            ["calc1.u1"] = "p0 t0 t1 p1 t6 t2 t5 p3", ["calc1.u2"] = "p0 t1 t2 t4 t7 p1 t6", ["calc1.u3"] = "p0 t2 p1 p3 t0 t6",
            ["calc1.u4"] = "t0 p2 p0 p3 p1", ["calc1.u5"] = "p3 t0 t1 p0 t5 p1 p2", ["calc1.u6"] = "p3 p0 t7 p1 t0 t2 t4 t6",
            ["calc1.u7"] = "p0 t4 p1 t3 p3", ["calc1.u8"] = "p2 p0 t1 t3 p1 p3",
            ["calc2.u1"] = "p1 t2 t4 t6 t3 p0", ["calc2.u2"] = "t0 t5 p2 t7 p0 t2 p1", ["calc2.u3"] = "t3 t6 p0 t2 p3 p1",
            ["calc2.u4"] = "t5 t6 p3 t7 t4 t2 p0 p1", ["calc2.u5"] = "p0 t7 t3 t2 p1 p3 t4", ["calc2.u6"] = "p0 p2 t3 t1 t4 t7 p1 t5",
            ["calc3.u1"] = "t0 p0 t4 p1 p3", ["calc3.u2"] = "p3 p0 t4 p1 t7", ["calc3.u3"] = "p0 t3 p3 p1 t5",
            ["calc3.u4"] = "p0 t2 t3 p1 p3", ["calc3.u5"] = "p0 t2 p1 t4 p3", ["calc3.u6"] = "p0 p2 t4 t5 p1",
            ["linalg1.u1"] = "p0 p1 t2 t5 p3", ["linalg1.u2"] = "t0 p0 t5 t3 t6", ["linalg1.u3"] = "p0 t3 p1 p3 t0",
            ["linalg1.u4"] = "p0 t5 t6 p1 t4", ["linalg1.u5"] = "t0 p0 t4 p1 t6",
            ["linalg2.u1"] = "p0 p1 t4 t3 t6", ["linalg2.u2"] = "p0 t1 p2 p1 p3", ["linalg2.u3"] = "t0 p0 p1 t4 t5",
            ["linalg2.u4"] = "p1 t2 p0 t1 p3", ["linalg2.u5"] = "p0 t2 t4 p1 p2",
            ["ode.u1"] = "p0 p1 t5 t6 t7", ["ode.u2"] = "p0 p2 p1 t5 p3", ["ode.u3"] = "p0 p2 p1 t5 t2",
            ["ode.u4"] = "p0 t3 p1 t7 p2", ["ode.u5"] = "t0 p1 p0 t2 p3", ["ode.u6"] = "t0 p0 p1 t5 t6",
            ["em.u1"] = "p3 p0 p1 t4 p2", ["em.u2"] = "p0 p2 p1 t4 p3", ["em.u3"] = "t1 p2 p1 p0 t7",
            ["em.u4"] = "t1 p0 p1 t4 p3", ["em.u5"] = "t0 p0 p1 t5 t6", ["em.u6"] = "p1 p0 t4 p3 p2",
        };

        public static OralPrompt For(StoryTopic topic, int section)
        {
            string code = Table[topic.Key].Split(' ')[section];
            int i = code[1] - '0';
            if (code[0] == 'p') return topic.Talk.Prompts[i];
            return StoryExams.AsPrompt(topic, topic.Talk.Terms[i]);
        }
    }
}
