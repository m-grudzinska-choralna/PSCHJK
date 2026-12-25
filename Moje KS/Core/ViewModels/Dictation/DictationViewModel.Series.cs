using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Serie pytań o to, co słychać albo widać: z odpowiedziami na kartach i ze wskazywaniem interwału w nutach.</summary>
public partial class DictationViewModel
{
    private readonly IntervalSearchGenerator _searches = new();
    private TopicExercise? _exercise;
    private EarQuestion? _question;
    private IntervalSearch? _search;
    private int? _markedNote;
    private int _questionNumber;
    private int _seriesCorrect;

    /// <summary>Pytanie razem z dobrą odpowiedzią. Ekran jej nie pokazuje, ale testy muszą ją znać.</summary>
    internal EarQuestion? Question => _question;

    /// <summary>Szukany interwał razem z miejscami, w których jest. Też tylko dla testów.</summary>
    internal IntervalSearch? Search => _search;

    private int SeriesLength => _exercise?.SeriesLength ?? 10;

    internal static TopicExercise CreateExercise(DictationKind kind) => kind switch
    {
        DictationKind.Intervals => new HarmonyExercise(isChords: false),
        DictationKind.Chords => new HarmonyExercise(isChords: true),
        DictationKind.Scales => new ScaleExercise(),
        DictationKind.Degrees => new DegreeExercise(),
        DictationKind.Functions => new FunctionExercise(),
        DictationKind.Cadences => new CadenceExercise(),
        DictationKind.MelodyFeatures => new MelodyFeatureExercise(),
        DictationKind.MelodyEnds => new MelodyEndsExercise(),
        DictationKind.Instruments => new InstrumentExercise(),
        DictationKind.WriteNotes => new WriteNotesExercise(),
        DictationKind.WriteScale => new WriteScaleExercise(),
        DictationKind.BuildInterval => new BuildIntervalExercise(),
        DictationKind.KeyChords => new KeyChordsExercise(),
        DictationKind.BuildChord => new BuildChordExercise(),
        DictationKind.ResolvedIntervals => new ResolvedIntervalsExercise(),
        DictationKind.ReadChords => new ReadChordsExercise(),
        DictationKind.ReadKeys => new ReadKeysExercise(),
        DictationKind.ReadFunctions => new ReadFunctionsExercise(),
        DictationKind.ReadScales => new ReadScalesExercise(),
        DictationKind.TrueOrFalse => new TrueOrFalseExercise(),
        DictationKind.WhichNotation => new WhichNotationExercise(),
        DictationKind.SoundOrder => new SoundOrderExercise(),
        DictationKind.SameOrDifferent => new SameOrDifferentExercise(),
        DictationKind.HowMany => new HowManyExercise(),
        DictationKind.Performance => new PerformanceExercise(),
        DictationKind.Signs => new SignsExercise(),
        DictationKind.Terms => new TermsExercise(),
        DictationKind.Dances => new DancesExercise(),
        DictationKind.Voices => new VoicesExercise(),
        DictationKind.EpochSounds => new EpochSoundsExercise(),
        DictationKind.Epochs => new EpochsExercise(),
        DictationKind.Works => new WorkExercise(),
        DictationKind.WorkElements => new WorkElementsExercise(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private void StartSeries()
    {
        _questionNumber = 0;
        _seriesCorrect = 0;
        _exercise?.Reset();
        _searches.Reset();
        ShowQuestion(play: false);
    }

    private List<string> GetSelectedTopics() => Topics.Where(topic => topic.IsSelected).Select(topic => topic.Topic.Code).ToList();

    private void ShowQuestion(bool play)
    {
        var topics = GetSelectedTopics();
        _question = null;
        _search = null;
        _task = null;
        _work = null;
        Comment = string.Empty;
        IsFinished = false;
        SolutionRows = null;
        Rows = null;
        Choices = Array.Empty<DictationCard>();
        Fragments = Array.Empty<DictationFragment>();
        Mood = MascotMood.Asking;
        if (FindObstacle(topics.Count) is { } obstacle)
        {
            Details = string.Empty;
            Message = obstacle;
            NotifyState();
            return;
        }

        if (!TryCreate(topics))
        {
            ShowNoMaterial();
            return;
        }

        _questionNumber++;
        ShowSeries();
        NotifyState();
        if (play && IsSoundEnabled && GetRecognitionScore() is { } score)
        {
            _ = PlayForRecognition(score);
        }
    }

    /// <summary>
    /// Układa pytanie. Własny zakres może nie dawać któregoś z tematów, np. oktawy kończącej melodię w jedynej tonacji, a talia tematów
    /// za każdym razem przechodzi dalej.
    /// </summary>
    private bool TryCreate(IReadOnlyList<string> topics)
    {
        for (var attempt = 0; attempt <= topics.Count; attempt++)
        {
            try
            {
                if (IsSearch)
                {
                    CreateSearch(topics);
                }
                else if (IsConstruction)
                {
                    CreateTask(topics);
                }
                else
                {
                    CreateQuestion(topics);
                }

                return true;
            }
            catch (NoMaterialException)
            {
                // Następny temat może się udać
            }
        }

        return false;
    }

    /// <summary>Powód, dla którego nie ma o co zapytać, albo null.</summary>
    private string? FindObstacle(int topicCount)
    {
        if (_exercise is { NeedsRecordings: true } && !SampledInstruments.IsLoaded)
        {
            return SampledInstruments.HasFailed
                ? "Nie udało się wczytać nagrań instrumentów. Odśwież stronę i spróbuj jeszcze raz."
                : "Wczytuję nagrania instrumentów. Zaraz zaczniemy!";
        }

        // Interwału w nutach można szukać także wtedy, gdy jest tylko jeden
        var needed = _exercise?.MinTopics ?? 1;
        return topicCount >= needed ? null
            : Topics.Count < needed ? NoMaterial
            : needed == 1 ? "Wybierz w panelu „Opcje” co najmniej jedną pozycję."
            : "Wybierz w panelu „Opcje” co najmniej dwie pozycje.";
    }

    // Bank brzmień wczytuje się po starcie aplikacji, więc uczeń może już czekać na pytanie
    private void OnRecordingsLoadingFinished()
    {
        if (IsExercise && _exercise is { NeedsRecordings: true } && _question is null)
        {
            StartNew();
        }
    }

    private void ShowSeries()
    {
        var answered = IsFinished ? _questionNumber : _questionNumber - 1;
        Details = $"Przykład {_questionNumber} z {SeriesLength}" + (answered > 0 ? $" · dobrze: {_seriesCorrect} z {answered}" : string.Empty);
    }

    /// <param name="explanation">Pełne zdanie z rozwiązaniem.</param>
    private void FinishQuestion(bool isCorrect, string explanation)
    {
        var (end, stars) = CloseQuestion(isCorrect);
        if (isCorrect)
        {
            Praise($"Brawo! {explanation}{end}", stars);
        }
        else
        {
            Comfort($"{explanation}{(IsReading ? string.Empty : " Posłuchaj jeszcze raz.")}{end}", stars);
        }

        // To, co uczeń czytał, od razu słychać
        if (IsReading && _question is { } question)
        {
            PlayResult(NoteSound.CreateFeedback(isCorrect), question.Score);
        }

        NotifyState();
    }

    /// <summary>Kończy pytanie, a po ostatnim podsumowuje serię.</summary>
    /// <returns>Podsumowanie i gwiazdki za całą serię: jedna za każde 30% dobrych odpowiedzi.</returns>
    private (string Text, int Stars) CloseQuestion(bool isCorrect)
    {
        _seriesCorrect += isCorrect ? 1 : 0;
        IsFinished = true;
        ShowSeries();
        return _questionNumber < SeriesLength
            ? (string.Empty, 0)
            : ($" Koniec serii: {_seriesCorrect} z {SeriesLength}.", _seriesCorrect * 10 / SeriesLength / 3);
    }

    // ---- Odpowiedzi na kartach ----

    /// <summary>Zapis, na który trzeba spojrzeć przed odpowiedzią.</summary>
    public bool IsSheetShown => _question?.Sheet is not null;

    /// <summary>Karty stoją pod nutami, a nie obok.</summary>
    public bool IsSheetWide => _question?.IsWide == true;

    /// <summary>Nagranie, które brzmiało w pytaniu; null przed odpowiedzią i wtedy, gdy gra sam program.</summary>
    public Recording? Source => IsFinished ? _question?.Source : null;

    public bool HasSource => Source is not null;

    private EarRequest CreateRequest(IReadOnlyList<string> topics) =>
        new(ExerciseLevel, topics, SelectedSetting?.Code, SelectedTonality?.Value, IsBass);

    private void CreateQuestion(IReadOnlyList<string> topics)
    {
        var question = ((EarExercise)_exercise!).Create(CreateRequest(topics));
        _question = question;
        _checks = 0;
        Rows = question.Sheet;
        Choices = question.Answers.Select((answer, index) => new DictationCard(SelectAnswer)
        {
            Index = index,
            Answer = answer,
            Title = answer.Title,
            Description = answer.Description,
            Rows = answer.Sheet
        }).ToList();
        Fragments = CreateFragments(question.Parts);
        Message = question.Text;
    }

    private IReadOnlyList<DictationFragment> CreateFragments(IEnumerable<EarPart> parts) =>
        parts.Select(part => new DictationFragment(part.Label, () => _ = PlayForRecognition(part.Score))).ToList();

    private void SelectAnswer(DictationCard card)
    {
        if (IsFinished || _question is not { } question)
        {
            return;
        }

        if (question.Order is not null)
        {
            PlaceCard(card);
            return;
        }

        var isCorrect = card.Answer == question.Correct;
        foreach (var other in Choices)
        {
            other.IsRight = other.Answer == question.Correct;
            other.IsMistake = other == card && !isCorrect;
            other.IsFaded = !other.IsRight && other != card;
        }

        Record(CreateAnswer(question.Asked, isCorrect ? null : card.Answer));
        ShowCaptions();
        if (question.Sheet is null)
        {
            SolutionRows = question.Solution;
        }
        else
        {
            Rows = question.Solution ?? question.Sheet;
        }

        Fragments = CreateFragments(question.Parts.Concat(question.SolutionParts));
        FinishQuestion(isCorrect, question.Explanation);
    }

    /// <param name="mistake">Karta wskazana zamiast dobrej; null, gdy odpowiedź jest dobra.</param>
    private static StudyAnswer CreateAnswer(string asked, EarAnswer? mistake) =>
        mistake is null ? StudyAnswer.Create(asked, null) : StudyAnswer.CreateMistake(asked, mistake.Name);

    /// <summary>Podpisuje nuty na kartach, gdy pytanie jest już skończone.</summary>
    private void ShowCaptions()
    {
        foreach (var card in Choices)
        {
            card.Rows = card.Answer?.Solution ?? card.Rows;
        }
    }

    // ---- Nauka z sową ----

    /// <summary>Dział „Nauki z sową” z materiałem tego ćwiczenia; null, gdy go nie ma.</summary>
    public ReviewKind? ReviewKind => (_exercise as ReadingExercise)?.Review;

    /// <summary>Karty z pozycji zaznaczonych w opcjach.</summary>
    public IReadOnlyList<ReviewCard> CreateReviewCards() => _exercise is ReadingExercise exercise
        ? exercise.CreateCards(CreateRequest(GetSelectedTopics()))
        : Array.Empty<ReviewCard>();

    // ---- Szukanie interwału w nutach ----

    private void CreateSearch(IReadOnlyList<string> topics)
    {
        var search = _searches.Create(ExerciseLevel, topics, IsBass);
        _search = search;
        _markedNote = null;
        Message = $"Znajdź w melodii: {search.TargetName} ({search.TargetSymbol}). Kliknij dwie sąsiednie nuty."
            + (search.Pairs.Count > 1 ? " Takich miejsc jest więcej, wystarczy jedno." : string.Empty);
        ShowSearch(chosen: null);
    }

    /// <param name="chosen">Pierwsza nuta wskazanej pary; null przed odpowiedzią.</param>
    private void ShowSearch(int? chosen)
    {
        if (_search is not { } search)
        {
            return;
        }

        var shown = chosen is { } first ? search.Pairs.Append(first).Distinct().ToList() : new List<int>();
        var row = EarSheet.CreateRow(search.Melody.Tonality, search.Melody.Metre, search.Melody.Bass, search.Melody.Bars, (note, index) =>
        {
            var isRight = chosen is not null && search.Pairs.Any(pair => index == pair || index == pair + 1);
            var isChosen = index == chosen || index == chosen + 1;
            return note with
            {
                Index = chosen is null ? index : null,
                IsActive = chosen is null && index == _markedNote,
                Color = isRight ? EarSheet.Right : isChosen ? EarSheet.Wrong : null,
                Caption = shown.Contains(index) ? search.Describe(index) : string.Empty,
                IsCaptionBetween = true
            };
        });
        Rows = new SheetRow[] { row with { ReservedNotes = GetRangeEnds(search.Melody.Bass) } };
    }

    /// <summary>Najniższa i najwyższa nuta ćwiczeń tej klasy.</summary>
    private IReadOnlyList<MusicNote> GetRangeEnds(bool bass)
    {
        var (from, to) = ExerciseLevel.GetRange(bass);
        return new[] { new MusicNote(from), new MusicNote(to) };
    }

    [RelayCommand]
    private void SelectMelodyNote(int? index)
    {
        if (!IsSearch || IsFinished || _search is not { } search)
        {
            return;
        }

        if (index is not { } clicked || _markedNote is not { } marked || Math.Abs(clicked - marked) != 1)
        {
            // Druga nuta musi stać obok, więc dalsza zaczyna wybór od nowa, a ta sama go cofa
            _markedNote = index == _markedNote ? null : index;
            ShowSearch(chosen: null);
            return;
        }

        var first = Math.Min(clicked, marked);
        var isCorrect = search.Pairs.Contains(first);
        Record(StudyAnswer.Create(search.TargetShortName, isCorrect ? null : search.DescribeFully(first)));
        ShowSearch(first);
        Fragments = new[]
        {
            new DictationFragment(
                "Szukany interwał",
                () => _ = PlayForRecognition(EarScore.CreateMelody(search.Notes.Skip(search.Pairs[0]).Take(2).Select(note => note.Note), step: 0.8, last: 1.2)))
        };
        FinishQuestion(isCorrect, isCorrect
            ? $"To {search.TargetName}."
            : $"Tu jest {search.DescribeFully(first)}. Zielone nuty to {search.TargetName}.");
    }
}
