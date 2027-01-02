using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Story;

// Dumps a course as JSON: the skills the student model tracks and every question, with its kind.
// Arguments: the output path, and the course's id (calc1 when left out; any course of story mode, such as calc2 or stats).
string id = args.Length > 1 ? args[1] : "calc1";
var story = StoryBook.Courses.FirstOrDefault(c => c.Id == id) ?? throw new ArgumentException($"No course {id}. Story mode has: {string.Join(", ", StoryBook.Courses.Select(c => c.Id))}");
var courseUnits = story.Topics.Select(t => t.Unit).ToList();
var units = courseUnits.Select(u => new
{
    number = u.Number,
    title = u.Title,
    quizAfter = u.QuizAfter,
    sections = u.Sections.Select((s, i) => new
    {
        index = i,
        key = u.SectionKey(i),
        title = s.Title,
        practice = s.Practice.Select(Describe).ToArray(),
        pool = s.Pool.Select(Describe).ToArray(),
    }).ToArray(),
    exam = new { key = Unit.ExamSkillKey(u.Number, u.CourseKey), questions = u.ExamPool.Select(Describe).ToArray() },
}).ToArray();

string json = JsonSerializer.Serialize(new { id = story.Id, title = story.Title, grade = story.Level.Grade, units }, new JsonSerializerOptions { WriteIndented = true });
string path = args.Length > 0 ? args[0] : "course.json";
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
File.WriteAllText(path, json);
Console.WriteLine($"Wrote {path}: {units.Length} units, {units.Sum(u => u.sections.Length)} sections, {units.Sum(u => u.sections.Sum(x => x.practice.Length + x.pool.Length) + u.exam.questions.Length)} questions.");

static object Describe(Question q) => new
{
    id = q.Id,
    typed = q.IsTyped,
    choices = q.IsTyped ? 0 : q.Choices.Count,
    prompt = q.Prompt,
};
