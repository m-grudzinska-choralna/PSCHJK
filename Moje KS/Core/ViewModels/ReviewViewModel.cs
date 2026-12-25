using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Kafelek z odpowiedzią.</summary>
public partial class ReviewChoice : ObservableObject
{
    private readonly Action<ReviewChoice> _select;

    public ReviewChoice(ReviewAnswer answer, bool isCorrect, Action<ReviewChoice> select)
    {
        Answer = answer;
        IsCorrect = isCorrect;
        _select = select;
    }

    public ReviewAnswer Answer { get; }
    public bool IsCorrect { get; }

    /// <summary>
    /// Nazwy z dwóch słów (np. „pauza ósemkowa”) zajmują dwa wiersze, a dłuższe opisy trzy, żeby zmieścić się na kafelku. Symbol „dur 6”
    /// zostaje w jednym.
    /// </summary>
    public IReadOnlyList<string> TitleLines => Answer.Title.Length > LongTitle ? TextLines.Wrap(Answer.Title, 3)
        : Answer.Title.Split(' ', 2) is [_, { } second] && char.IsLetter(second[0]) ? TextLines.Wrap(Answer.Title, 2)
        : new[] { Answer.Title };

    private const int LongTitle = 22;

    public bool HasSheet => Answer.Sheet is not null;

    public bool HasSubtitle => Answer.Subtitle.Length > 0;
    public bool HasFirstLowLine => Answer.LowLines >= 1;
    public bool HasSecondLowLine => Answer.LowLines >= 2;

    [ObservableProperty]
    private bool _isHighlighted;

    [ObservableProperty]
    private bool _isMistake;

    [ObservableProperty]
    private bool _isFaded;

    [RelayCommand]
    private void Select() => _select(this);
}

/// <summary>Miejsce na naklejkę w albumie.</summary>
public sealed record StickerSlot(string Code, string Name, int Count)
{
    public bool IsCollected => Count > 0;
    public bool HasMany => Count > 1;
}

/// <summary>Nauka z sową: pytania z kafelkami, powtórki w rosnących odstępach, gwiazdki i naklejki.</summary>
public partial class ReviewViewModel : ViewModelBase
{
    private const int StarsPerSticker = 10;
    private const int StarsForMastered = 3;

    private static readonly string[] Praises = { "Brawo!", "Świetnie!", "Super!", "Doskonale!", "Tak jest!" };
    private static readonly string[] Comforts = { "Nic nie szkodzi.", "Prawie!", "Spokojnie, to trudne.", "Tak się uczymy." };

    private readonly Random _random = new();
    private readonly ReviewProgress _progress;
    private readonly StudyResults _results;
    private readonly Queue<Sticker> _rewards = new();
    private ReviewSession? _session;
    private ReviewKind _kind;
    private bool _hasAnswered;

    // Po „Ćwicz dalej” pytania nie kończą się razem z planem na dziś
    private bool _isPracticing;

    /// <param name="results">Wyniki do ekranu „Co już umiem”.</param>
    public ReviewViewModel(StudyResults? results = null)
    {
        _results = results ?? new StudyResults();
        _progress = ReviewProgress.Load();
        _stars = _progress.Stars;
        _album = CreateAlbum();
    }

    public bool IsSoundEnabled { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StarsHint))]
    private int _stars;

    public string StarsHint
    {
        get
        {
            var left = StarsPerSticker - Stars % StarsPerSticker;
            var noun = left switch { 1 => "gwiazdka", 2 or 3 or 4 => "gwiazdki", _ => "gwiazdek" };
            return $"Do następnej naklejki: {left} {noun}";
        }
    }

    [ObservableProperty]
    private IReadOnlyList<StickerSlot> _album;

    [ObservableProperty]
    private bool _isAlbumOpen;

    /// <summary>Świeżo zdobyta naklejka pokazywana na wierzchu.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReward))]
    private Sticker? _reward;

    public bool HasReward => Reward is not null;

    [ObservableProperty]
    private string _message = string.Empty;

    [ObservableProperty]
    private MascotMood _mood;

    [ObservableProperty]
    private IReadOnlyList<ReviewChoice> _choices = Array.Empty<ReviewChoice>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SheetRows), nameof(Word))]
    private bool _isAnswered;

    [ObservableProperty]
    private bool _isFinished;

    /// <summary>W opcjach nie wybrano nic, o co można zapytać.</summary>
    [ObservableProperty]
    private bool _isEmpty;

    [ObservableProperty]
    private bool _isSaveFailing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(IsStaffQuestion), nameof(IsKeyQuestion), nameof(IsSymbolQuestion), nameof(IsSheetQuestion), nameof(KeyNote), nameof(SheetRows),
        nameof(Word))]
    private ReviewQuestion? _question;

    public bool IsStaffQuestion => Question is not null && _kind is ReviewKind.Notes or ReviewKind.Intervals;
    public bool IsKeyQuestion => Question is not null && _kind == ReviewKind.Keys;
    public bool IsSymbolQuestion => Question is not null && _kind == ReviewKind.Symbols;
    public bool IsSheetQuestion => Question?.Sheet is not null;
    public string? Word => IsAnswered ? Question?.Word?.Solved : Question?.Word?.Asked;
    public MusicNote? KeyNote => Question?.Notes.FirstOrDefault();

    /// <summary>Zapis z ćwiczenia, a po odpowiedzi ten sam z zaznaczonym rozwiązaniem.</summary>
    public IReadOnlyList<SheetRow>? SheetRows => IsAnswered ? Question?.Solution ?? Question?.Sheet : Question?.Sheet;

    [ObservableProperty]
    private string _clef = "wiolinowy";

    [ObservableProperty]
    private int _keyboardFrom;

    [ObservableProperty]
    private int _keyboardTo;

    [ObservableProperty]
    private NoteNameMode _nameMode;

    /// <summary>Zaczyna powtórki nut, klawiszy, interwałów albo symboli wybranych w opcjach.</summary>
    public void Reset(ReviewKind kind, IReadOnlyList<ReviewCard> cards, NoteRangeSettings range)
    {
        Clef = range.Clef;
        KeyboardFrom = range.KeyboardFromNumber;
        KeyboardTo = range.KeyboardToNumber;
        Reset(kind, cards);
    }

    /// <summary>Zaczyna powtórki materiału, którego karty same mają zapis nutowy.</summary>
    public void Reset(ReviewKind kind, IReadOnlyList<ReviewCard> cards)
    {
        _kind = kind;
        _hasAnswered = false;
        _isPracticing = false;
        Reward = null;
        IsAlbumOpen = false;
        Question = null;
        IsEmpty = cards.Count == 0;
        _session = new ReviewSession(_progress, cards);
        if (IsEmpty)
        {
            IsFinished = false;
            IsAnswered = false;
            Choices = Array.Empty<ReviewChoice>();
            Mood = MascotMood.Asking;
            Message = kind == ReviewKind.Intervals
                ? "Najpierw wybierz interwały w panelu „Opcje”."
                : "Najpierw wybierz coś do nauki w panelu „Opcje”.";
            return;
        }

        ShowNext();
    }

    public bool CanAdvance => HasReward || IsAlbumOpen || IsAnswered;

    /// <summary>Przejście dalej z klawiatury: zamyka naklejkę albo pokazuje następne pytanie.</summary>
    public void Advance()
    {
        if (HasReward)
        {
            CloseReward();
        }
        else if (IsAlbumOpen)
        {
            IsAlbumOpen = false;
        }
        else if (IsAnswered)
        {
            Next();
        }
    }

    /// <summary>Wybór kafelka klawiszem 1–4.</summary>
    public void SelectChoice(int index)
    {
        if (!HasReward && !IsAlbumOpen && index < Choices.Count)
        {
            Select(Choices[index]);
        }
    }

    [RelayCommand]
    private void Next()
    {
        ShowNext();
        ShowReward();
    }

    [RelayCommand]
    private void Continue()
    {
        _isPracticing = true;
        ShowNext();
    }

    [RelayCommand]
    private void CloseReward()
    {
        Reward = null;
        ShowReward();
    }

    [RelayCommand]
    private void ToggleAlbum() => IsAlbumOpen = !IsAlbumOpen;

    partial void OnNameModeChanged(NoteNameMode value)
    {
        if (Question is not null && !IsAnswered)
        {
            CreateChoices();
        }
    }

    private void ShowNext()
    {
        IsAnswered = false;
        var card = _session?.Next(_isPracticing);
        IsFinished = card is null;
        if (card is null)
        {
            Question = null;
            Choices = Array.Empty<ReviewChoice>();
            Finish();
            return;
        }

        Question = card.CreateQuestion();
        CreateChoices();
        Mood = MascotMood.Asking;
        Message = Question.Text ?? _kind switch
        {
            ReviewKind.Notes => "Jaka to nuta?",
            ReviewKind.Keys => "Jak nazywa się ten klawisz?",
            ReviewKind.Intervals => "Jaki to interwał?",
            _ => "Co to za znak?"
        };
    }

    private void CreateChoices()
    {
        if (_session?.Current is not { } card)
        {
            return;
        }

        // Nowe karty mają trzy kafelki, a znane cztery
        var correct = card.Answer(NameMode);
        Choices = card.CreateChoices(_session.IsCurrentNew ? 3 : 4, NameMode, _random)
            .Select(answer => new ReviewChoice(answer, answer == correct, Select))
            .ToList();
    }

    private void Select(ReviewChoice choice)
    {
        if (IsAnswered || _session is null || Question is null)
        {
            return;
        }

        IsAnswered = true;
        _hasAnswered = true;
        foreach (var other in Choices)
        {
            other.IsHighlighted = other.IsCorrect;
            other.IsMistake = other == choice && !choice.IsCorrect;
            other.IsFaded = !other.IsCorrect;
        }

        var isMastered = _session.Answer(choice.IsCorrect);
        var correct = Choices.First(item => item.IsCorrect).Answer;
        _results.Add(StudyExercise.Get(_kind), StudyAnswer.Create(GetName(correct), choice.IsCorrect ? null : GetName(choice.Answer)));
        if (choice.IsCorrect)
        {
            Mood = MascotMood.Happy;
            Message = isMastered
                ? $"Umiesz to już na pamięć! Dostajesz {1 + StarsForMastered} gwiazdki!"
                : Praises[_random.Next(Praises.Length)];
            AddStars(isMastered ? 1 + StarsForMastered : 1);
        }
        else
        {
            Mood = MascotMood.Comforting;
            Message = $"{Comforts[_random.Next(Comforts.Length)]} {Explain(correct)}";
        }

        Save();
        if (IsSoundEnabled)
        {
            // Składanie dźwięku chwilę trwa, więc najpierw pokazują się kolory kafelków
            Avalonia.Threading.Dispatcher.UIThread.Post(
                () => NoteSound.PlayFeedback(choice.IsCorrect), Avalonia.Threading.DispatcherPriority.Background);
        }
    }

    // Np. „moll 6 (molowy, I przewrót)”
    // Opis znaku albo słowa nie jest nazwą, więc po „To jest” nie byłby zdaniem
    private string Explain(ReviewAnswer correct) => StudyExercise.Get(_kind).ReviewSource?.Group == ExerciseGroup.Knowledge && Question?.Explanation is { } explanation
        ? explanation
        : $"To jest {Describe(correct)}.";

    private string Describe(ReviewAnswer answer) => answer.Name is null ? GetName(answer)
        : answer.Subtitle.Length == 0 ? answer.Title
        : $"{answer.Title} ({answer.Subtitle})";

    // Pełna nazwa, jeśli jest na kafelku, a w solmizacji nazwa razem ze znakiem. Podkreśleń w zwykłym tekście nie ma
    private string GetName(ReviewAnswer answer) => answer.Name ?? (answer.Subtitle.Length == 0
            ? answer.Title + answer.LowLines switch { 1 => " kontra", 2 => " subkontra", _ => string.Empty }
        : NameMode == NoteNameMode.Solmization ? $"{answer.Title} {answer.Subtitle}"
        : answer.Subtitle);

    private void Finish()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var days = (_session?.NextDue?.DayNumber ?? today.DayNumber + 1) - today.DayNumber;
        Mood = MascotMood.Happy;
        Message = "Na dziś wszystko umiesz! Sowa zaprasza " + (days <= 1 ? "jutro." : $"za {days} dni.");

        var kind = _kind.ToString();
        if (_hasAnswered && _progress.Finished.GetValueOrDefault(kind) != today)
        {
            _progress.Finished[kind] = today;
            AddSticker();
            Save();
        }
    }

    /// <summary>Postępy do zapisania w pliku.</summary>
    internal ReviewProgress Progress => _progress;

    public int CountMastered(ReviewKind kind) => _progress.CountMastered(kind);

    /// <summary>Zamienia gwiazdki, naklejki i powtórki na podane, np. z pliku.</summary>
    public void Replace(ReviewProgress progress)
    {
        _progress.Replace(progress);
        Stars = _progress.Stars;
        Album = CreateAlbum();
        Save();
    }

    /// <summary>Gwiazdki z innego ćwiczenia (dyktanda); zdobyta przy tym naklejka od razu trafia do albumu.</summary>
    /// <returns>Czy przybyła naklejka.</returns>
    public bool AddOutsideStars(int count)
    {
        var before = _rewards.Count;
        AddStars(count);
        Save();
        return _rewards.Count > before;
    }

    private void AddStars(int count)
    {
        var stickers = (Stars + count) / StarsPerSticker - Stars / StarsPerSticker;
        Stars += count;
        _progress.Stars = Stars;
        for (var index = 0; index < stickers; index++)
        {
            AddSticker();
        }
    }

    // Najpierw naklejki, których jest najmniej, więc album zapełnia się bez powtórek
    private void AddSticker()
    {
        var fewest = Sticker.All.Min(sticker => _progress.Stickers.GetValueOrDefault(sticker.Code));
        var candidates = Sticker.All.Where(sticker => _progress.Stickers.GetValueOrDefault(sticker.Code) == fewest).ToList();
        var won = candidates[_random.Next(candidates.Count)];
        _progress.Stickers[won.Code] = fewest + 1;
        _rewards.Enqueue(won);
        Album = CreateAlbum();
    }

    private void ShowReward()
    {
        if (Reward is null && _rewards.TryDequeue(out var sticker))
        {
            Reward = sticker;
        }
    }

    private IReadOnlyList<StickerSlot> CreateAlbum() => Sticker.All
        .Select(sticker => new StickerSlot(sticker.Code, sticker.Name, _progress.Stickers.GetValueOrDefault(sticker.Code)))
        .ToList();

    private void Save() => IsSaveFailing = !_progress.Save();
}
