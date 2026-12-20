using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Calc1;

// Dumps Calculus 1 as JSON: the skills the student model tracks and every question, with its kind.
var course = Calc1Course.Build();
var units = course.Units.Select(u => new
{
    number = u.Number,
    title = u.Title,
    quizAfter = u.QuizAfter,
    sections = u.Sections.Select((s, i) => new
    {
        index = i,
        key = Unit.SectionSkillKey(u.Number, i),
        title = s.Title,
        practice = s.Practice.Select(Describe).ToArray(),
        pool = s.Pool.Select(Describe).ToArray(),
    }).ToArray(),
    exam = new { key = Unit.ExamSkillKey(u.Number), questions = u.ExamPool.Select(Describe).ToArray() },
}).ToArray();

string json = JsonSerializer.Serialize(new { id = course.Id, title = course.Title, units }, new JsonSerializerOptions { WriteIndented = true });
string path = args.Length > 0 ? args[0] : "course.json";
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
File.WriteAllText(path, json);
Console.WriteLine($"Wrote {path}: {units.Length} units, {units.Sum(u => u.sections.Length)} sections, {course.AllQuestions.Count()} questions.");

static object Describe(Question q) => new
{
    id = q.Id,
    typed = q.IsTyped,
    choices = q.IsTyped ? 0 : q.Choices.Count,
    prompt = q.Prompt,
};
