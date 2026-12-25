using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace KsztalcenieSluchu.Models;

/// <summary>Wynik jednego pytania, jednego interwału łańcuszka albo całego dyktanda.</summary>
public sealed class StudyAnswer
{
    public DateOnly Day { get; set; }

    /// <summary>To, o co pytał program, np. „kwarta czysta”; w dyktandach null.</summary>
    public string? Asked { get; set; }

    /// <summary>Zła odpowiedź; null, gdy była dobra.</summary>
    public string? Given { get; set; }

    /// <summary>Ile było dobrze z <see cref="Total"/>: w pytaniu 0 albo 1, w dyktandzie liczba nut.</summary>
    public int Right { get; set; }

    public int Total { get; set; }

    /// <summary>Błędy w rytmie, w dyktandach, w których zapisuje się i rytm, i wysokość.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int RhythmMistakes { get; set; }

    /// <summary>Błędy w wysokości dźwięków w tych samych dyktandach.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int PitchMistakes { get; set; }

    /// <summary>Nazwy grup rytmicznych zapisanych z błędem.</summary>
    public List<string>? MissedRhythms { get; set; }

    /// <summary>Odpowiedź na jedno pytanie.</summary>
    /// <param name="given">Null, gdy odpowiedź jest dobra.</param>
    public static StudyAnswer Create(string asked, string? given) => new() { Asked = asked, Given = given, Right = given is null ? 1 : 0, Total = 1 };

    /// <summary>Zła odpowiedź na jedno pytanie.</summary>
    /// <param name="given">Pusta albo taka sama jak <paramref name="asked"/> nie mówi, co uczeń z czym pomylił, więc nie trafia do wyniku.</param>
    public static StudyAnswer CreateMistake(string asked, string given) =>
        new() { Asked = asked, Given = given.Length == 0 || given == asked ? null : given, Total = 1 };
}

/// <summary>Wynik całego próbnego testu CEA.</summary>
public sealed class ExamResult
{
    public DateOnly Day { get; set; }
    public int Points { get; set; }
    public int MaxPoints { get; set; }
}

/// <summary>Ostatnie odpowiedzi ucznia w każdym ćwiczeniu, zapisywane między uruchomieniami.</summary>
public sealed class StudyResults
{
    public const string Key = "moje-ks-wyniki";

    /// <summary>Tyle najnowszych wpisów zostaje w każdym ćwiczeniu; do podsumowania starszych nie trzeba.</summary>
    public const int Limit = 60;

    /// <summary>Kod ćwiczenia i odpowiedzi od najstarszej.</summary>
    public Dictionary<string, List<StudyAnswer>> Exercises { get; set; } = new();

    /// <summary>Wyniki próbnych testów CEA od najstarszego.</summary>
    public List<ExamResult> Exams { get; set; } = new();

    // Z „init” generator JSON ustawiałby tu null przy każdym wczytaniu
    [JsonIgnore]
    public Func<DateOnly> Today { get; set; } = () => DateOnly.FromDateTime(DateTime.Now);

    /// <summary>Przeglądarka nie pozwoliła zapisać ostatniej odpowiedzi.</summary>
    [JsonIgnore]
    public bool IsSaveFailing { get; private set; }

    public static StudyResults Load() => StoredJson.Read(Key, ResultsJsonContext.Compact.StudyResults, results => results.IsValid) ?? new StudyResults();

    [JsonIgnore]
    public bool IsValid => Exercises is not null && Exercises.Values.All(answers =>
        answers is not null && answers.All(answer => answer is { Total: > 0, Right: >= 0 } && answer.Right <= answer.Total))
        && Exams is not null && Exams.All(exam => exam is { MaxPoints: > 0, Points: >= 0 } && exam.Points <= exam.MaxPoints);

    [JsonIgnore]
    public int Count => Exercises.Values.Sum(answers => answers.Count);

    public IReadOnlyList<StudyAnswer> Get(StudyExercise exercise) =>
        Exercises.GetValueOrDefault(exercise.Code) ?? (IReadOnlyList<StudyAnswer>)Array.Empty<StudyAnswer>();

    /// <summary>Dopisuje dzisiejsze odpowiedzi i od razu je zapisuje.</summary>
    public void Add(StudyExercise exercise, params StudyAnswer[] answers)
    {
        // Dyktando bez żadnej nuty do wpisania niczego by nie mówiło
        var counted = answers.Where(answer => answer.Total > 0).ToList();
        if (counted.Count == 0)
        {
            return;
        }

        if (!Exercises.TryGetValue(exercise.Code, out var list))
        {
            Exercises[exercise.Code] = list = new List<StudyAnswer>();
        }

        foreach (var answer in counted)
        {
            answer.Day = Today();
            list.Add(answer);
        }

        list.RemoveRange(0, Math.Max(0, list.Count - Limit));
        Save();
    }

    /// <summary>Dopisuje dzisiejszy wynik próbnego testu.</summary>
    public void AddExam(int points, int maxPoints)
    {
        Exams.Add(new ExamResult { Day = Today(), Points = points, MaxPoints = maxPoints });
        Exams.RemoveRange(0, Math.Max(0, Exams.Count - Limit));
        Save();
    }

    /// <summary>Zamienia wszystkie wyniki na podane, np. z pliku.</summary>
    public void Replace(StudyResults other)
    {
        Exercises = other.Exercises;
        Exams = other.Exams;
        Save();
    }

    // Bez miejsca zapisu wyniki są do zamknięcia programu; w Windows i w testach go nie ma
    private void Save() => IsSaveFailing = !StoredJson.Write(Key, this, ResultsJsonContext.Compact.StudyResults) && ReviewStorage.Write is not null;
}

/// <summary>Plik, w którym uczeń przenosi wyniki, gwiazdki i naklejki na inne urządzenie.</summary>
public sealed class ResultsFile
{
    private const string ProgramName = "Moje KS";
    private const int CurrentVersion = 1;

    public string Program { get; set; } = string.Empty;
    public int Version { get; set; }

    /// <summary>Dzień zapisania.</summary>
    public DateOnly Saved { get; set; }

    public StudyResults Results { get; set; } = new();
    public ReviewProgress Review { get; set; } = new();

    public static string Create(StudyResults results, ReviewProgress review) => JsonSerializer.Serialize(
        new ResultsFile { Program = ProgramName, Version = CurrentVersion, Saved = results.Today(), Results = results, Review = review },
        ResultsJsonContext.Readable.ResultsFile);

    /// <summary>Null, gdy to nie jest plik z wynikami albo zapisała go nowsza wersja programu.</summary>
    public static ResultsFile? Parse(string text) => StoredJson.Parse(
        text, ResultsJsonContext.Compact.ResultsFile,
        file => file is { Program: ProgramName, Version: CurrentVersion, Results.IsValid: true, Review.IsValid: true });
}

// Generator kodu, bo w przeglądarce serializacja przez refleksję jest wyłączona
[JsonSerializable(typeof(StudyResults))]
[JsonSerializable(typeof(ResultsFile))]
internal sealed partial class ResultsJsonContext : JsonSerializerContext
{
    public static ResultsJsonContext Compact { get; } = new(CreateOptions(isIndented: false));

    /// <summary>Plik ma być czytelny także dla nauczyciela.</summary>
    public static ResultsJsonContext Readable { get; } = new(CreateOptions(isIndented: true));

    private static JsonSerializerOptions CreateOptions(bool isIndented) => new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        WriteIndented = isIndented
    };
}
