using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Rozwiązywany zestaw zadań. Przykłady układają się dopiero wtedy, gdy są potrzebne, a mimo to zależą tylko od numeru zestawu: ten sam
/// numer daje zawsze te same przykłady.
/// </summary>
public sealed class ExamSession
{
    private readonly StudyLevel _level;
    private readonly ExamExample?[][] _examples;
    private readonly Func<ExamExample>[] _generators;

    /// <param name="number">Numer zestawu.</param>
    public ExamSession(ExamPlan plan, int number, StudyLevel level)
    {
        Plan = plan;
        _level = level;
        _examples = plan.Tasks.Select(task => new ExamExample?[task.Count]).ToArray();
        _generators = plan.Tasks.Select((task, index) => CreateGenerator(task, new Random(unchecked(number * 31 + index)))).ToArray();
    }

    public ExamPlan Plan { get; }

    /// <summary>Miejsce, w którym jest uczeń.</summary>
    public int TaskIndex { get; private set; }

    public int ExampleIndex { get; private set; }

    public ExamTask Task => Plan.Tasks[TaskIndex];

    public ExamExample Current => Get(TaskIndex, ExampleIndex);

    public bool IsLast => TaskIndex == Plan.Tasks.Count - 1 && ExampleIndex == Task.Count - 1;

    public int Points => Enumerable.Range(0, Plan.Tasks.Count).Sum(GetPoints);

    /// <summary>Przykład, do którego uczeń jeszcze nie doszedł, też się tu ułoży.</summary>
    public ExamExample Get(int task, int example)
    {
        // Talie ćwiczenia działają kolejno, więc wcześniejsze przykłady zadania muszą być gotowe
        for (var index = 0; index <= example; index++)
        {
            _examples[task][index] ??= _generators[task]();
        }

        return _examples[task][example]!;
    }

    /// <summary>Przykład albo null, gdy uczeń do niego nie doszedł.</summary>
    public ExamExample? Find(int task, int example) => _examples[task][example];

    public int GetPoints(int task) => _examples[task].Sum(example => example?.Points ?? 0);

    /// <summary>W teście do zadań bez dźwięku można wracać, a do słuchania nie.</summary>
    public bool CanGoTo(int task) => Plan.IsFree || task == TaskIndex || (!Task.IsListening && !Plan.Tasks[task].IsListening);

    public void GoTo(int task, int example = 0) => (TaskIndex, ExampleIndex) = (task, example);

    /// <summary>Następny przykład. Po ostatnim nic się nie zmienia.</summary>
    public void MoveNext()
    {
        if (ExampleIndex < Task.Count - 1)
        {
            ExampleIndex++;
        }
        else if (!IsLast)
        {
            GoTo(TaskIndex + 1);
        }
    }

    /// <summary>Przykłady z odpowiedzią, według ćwiczeń. Pominięte nic nie mówią o tym, co uczeń umie.</summary>
    public IEnumerable<(ExamTask Task, IReadOnlyList<StudyAnswer> Answers)> GetResults() => Plan.Tasks
        .Select((task, index) => (task, (IReadOnlyList<StudyAnswer>)_examples[index]
            .Where(example => example is { IsAnswered: true })
            .SelectMany(example => example!.CreateResults())
            .ToList()))
        .Where(item => item.Item2.Count > 0);

    // ---- Układanie przykładów ----

    private Func<ExamExample> CreateGenerator(ExamTask task, Random random)
    {
        if (task.Info.IsDictation)
        {
            var generator = new DictationGenerator(random);
            return () => CreateWriting(task, generator, random);
        }

        var exercise = TopicExercise.Create(task.Kind, random);
        var setting = task.Setting ?? exercise.GetSetting(_level)?.Default.Code;
        var topics = task.Topics ?? exercise.GetTopics(_level, setting).Where(topic => topic.IsSelected).Select(topic => topic.Code).ToList();
        var request = new EarRequest(_level, topics, setting, Tonality: null, Bass: false);
        return () => Retry(topics.Count, () => exercise switch
        {
            BuildExercise build => new BuildExample(task, build.Create(request)),
            BarExercise bars => new BarExample(task, bars.Create(request)),
            _ => new CardExample(task, ((EarExercise)exercise).Create(request))
        });
    }

    /// <summary>Własny zakres może nie dawać któregoś z tematów, a talia za każdym razem przechodzi do następnego.</summary>
    private static ExamExample Retry(int count, Func<ExamExample> create)
    {
        while (true)
        {
            try
            {
                return create();
            }
            catch (NoMaterialException) when (count-- > 0)
            {
                // Następny temat może się udać
            }
        }
    }

    private WritingExample CreateWriting(ExamTask task, DictationGenerator generator, Random random)
    {
        var isRhythmOnly = task.Kind == DictationKind.Rhythm;
        var dictation = generator.Create(new DictationRequest(
            task.Kind, _level, Tonality: null, Metre: null, _level.DefaultBars, Bass: false, isRhythmOnly, HasFeatures: true));
        return new WritingExample(task, dictation, DictationAnswer.Create(dictation, giveFirstNote: !isRhythmOnly, random));
    }
}
