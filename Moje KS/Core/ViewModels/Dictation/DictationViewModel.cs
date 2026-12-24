using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Dyktanda słuchowe: wybór rodzaju, słuchanie, zapis i sprawdzanie. Opcje są w drugiej części klasy.</summary>
public partial class DictationViewModel : ViewModelBase
{
    /// <summary>Wymagania dla klasy 6: „zapis po trzy- lub czterokrotnej prezentacji”.</summary>
    private const int MemoryPlays = 4;
    private const int SeriesLength = 10;
    private const int StarsForFirstTry = 3;

    private readonly Random _random = new();
    private readonly DictationGenerator _generator = new();
    private readonly HarmonyGenerator _harmonyGenerator = new();
    private readonly ReviewViewModel _review;
    private Dictation? _dictation;
    private DictationAnswer? _answer;
    private HarmonyQuestion? _question;
    private CancellationTokenSource? _playback;
    private int _checks;
    private int _questionNumber;
    private int _seriesCorrect;
    private bool _isLoading = true;

    /// <param name="review">Zbiera gwiazdki i naklejki, wspólne z „Nauką z sową”.</param>
    public DictationViewModel(ReviewViewModel review)
    {
        _review = review;
        Kinds = DictationKindInfo.All.Select(info => new DictationKindTile(info, Open)).ToList();
        InitializeOptions();
        _isLoading = false;
    }

    public IReadOnlyList<DictationKindTile> Kinds { get; }

    /// <summary>Wyłącza melodyjki po odpowiedzi i samoczynne granie pytań. Dyktanda grają zawsze, bo bez dźwięku nie mają sensu.</summary>
    public bool IsSoundEnabled { get; set; } = true;

    /// <summary>Ekran wyboru rodzaju dyktanda.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsExercise))]
    private bool _isGallery = true;

    public bool IsExercise => !IsGallery;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(IsWriting), nameof(IsPuzzle), nameof(IsChoice), nameof(IsHarmony), nameof(IsScored), nameof(HasCheckButton),
        nameof(IsMaterialVisible), nameof(IsTonalityVisible), nameof(IsMetreVisible), nameof(IsBarCountVisible), nameof(IsFirstNoteVisible),
        nameof(IsRhythmAsMelodyVisible), nameof(IsVoiceVisible), nameof(IsSongVisible), nameof(IsWrittenSoundVisible), nameof(BassText))]
    private DictationKindInfo _kind = DictationKindInfo.All[0];

    public bool IsPuzzle => Kind.Kind == DictationKind.Puzzle;
    public bool IsChoice => Kind.Kind == DictationKind.Choice;
    public bool IsHarmony => Kind.Kind is DictationKind.Intervals or DictationKind.Chords;

    /// <summary>Dyktando zapisywane nutami.</summary>
    public bool IsWriting => !IsPuzzle && !IsChoice && !IsHarmony;

    /// <summary>Dyktando z melodią albo rytmem w taktach.</summary>
    public bool IsScored => !IsHarmony;

    public bool HasCheckButton => IsWriting || IsPuzzle;

    [ObservableProperty]
    private string _message = string.Empty;

    [ObservableProperty]
    private MascotMood _mood;

    /// <summary>Tonacja, metrum i liczba taktów albo postęp serii.</summary>
    [ObservableProperty]
    private string _details = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<SheetRow>? _rows;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSolution))]
    private IReadOnlyList<SheetRow>? _solutionRows;

    public bool HasSolution => SolutionRows is not null;

    [ObservableProperty]
    private IReadOnlyList<DictationFragment> _fragments = Array.Empty<DictationFragment>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayButtonText))]
    [NotifyCanExecuteChangedFor(nameof(TogglePlaybackCommand))]
    private bool _isPlaying;

    public string PlayButtonText => IsPlaying ? "■  Zatrzymaj" : IsHarmony ? "▶  Posłuchaj" : "▶  Całość";

    [ObservableProperty]
    private string _playsText = string.Empty;

    private int _plays;

    /// <summary>W dyktandzie pamięciowym słucha się najwyżej cztery razy, tylko przed pisaniem i zawsze w całości.</summary>
    private bool CanListen => Kind.Kind != DictationKind.Memory || IsFinished || (_plays < MemoryPlays && _answer?.IsStarted != true);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPaletteVisible), nameof(IsEditing), nameof(HasOwnPlayback))]
    [NotifyCanExecuteChangedFor(nameof(CheckCommand), nameof(ShowSolutionCommand), nameof(RemoveCommand), nameof(ClearCommand))]
    private bool _isFinished;

    public bool IsEditing => !IsFinished;
    public bool IsPaletteVisible => IsWriting && !IsFinished;

    /// <summary>Po sprawdzeniu można porównać swój zapis z dyktandem.</summary>
    public bool HasOwnPlayback => IsWriting && (_checks > 0 || IsFinished);

    public string NextButtonText => !IsHarmony ? "Następne" : _questionNumber >= SeriesLength ? "Nowa seria" : "Dalej";

    [ObservableProperty]
    private IReadOnlyList<DictationValueOption> _values = Array.Empty<DictationValueOption>();

    [ObservableProperty]
    private IReadOnlyList<DictationPitchOption> _pitches = Array.Empty<DictationPitchOption>();

    [ObservableProperty]
    private bool _areValuesVisible;

    [ObservableProperty]
    private bool _arePitchesVisible;

    /// <summary>Krzyżyk i bemol są potrzebne tylko w tonacjach molowych z podwyższonym VII stopniem.</summary>
    [ObservableProperty]
    private bool _areSignsVisible;

    [ObservableProperty]
    private IReadOnlyList<DictationCard> _pool = Array.Empty<DictationCard>();

    [ObservableProperty]
    private IReadOnlyList<DictationCard> _placed = Array.Empty<DictationCard>();

    [ObservableProperty]
    private IReadOnlyList<DictationCard> _choices = Array.Empty<DictationCard>();

    /// <summary>Wejście do działu: zawsze zaczyna się od wyboru rodzaju.</summary>
    [RelayCommand]
    public void ShowGallery()
    {
        StopPlayback();
        IsGallery = true;
    }

    private void Open(DictationKindInfo info)
    {
        _isLoading = true;
        Kind = info;
        PrepareKind();
        _isLoading = false;
        IsGallery = false;
        OnPropertyChanged(nameof(PlayButtonText));
        StartNew();
    }

    /// <summary>Nowe dyktando albo nowa seria pytań według opcji.</summary>
    private void StartNew()
    {
        if (_isLoading || IsGallery)
        {
            return;
        }

        StopPlayback();
        _checks = 0;
        _plays = 0;
        _isMarked = false;
        IsFinished = false;
        SolutionRows = null;
        Mood = MascotMood.Asking;
        if (IsHarmony)
        {
            _questionNumber = 0;
            _seriesCorrect = 0;
            _harmonyGenerator.Reset();
            ShowQuestion(play: false);
            return;
        }

        var dictation = _generator.Create(new DictationRequest(
            Kind.Kind, SelectedLevel, SelectedTonality?.Value, SelectedMetre?.Value, SelectedBarCount ?? SelectedLevel.DefaultBars, IsBass,
            Kind.Kind == DictationKind.Rhythm || (IsMaterialVisible && IsRhythmOnly), WritesUpper, SelectedSong?.Value));
        _dictation = dictation;
        CreateFragments(dictation);
        Details = (dictation.IsRhythmOnly ? string.Empty : $"{dictation.Tonality} · ") + $"{dictation.Metre} · {DescribeBars(dictation.Bars.Count)}";
        if (IsPuzzle)
        {
            StartPuzzle(dictation);
        }
        else if (IsChoice)
        {
            StartChoice(dictation);
        }
        else
        {
            StartWriting(dictation);
        }

        NotifyState();
    }

    private static string DescribeBars(int count) => count switch { 1 => "1 takt", 2 or 3 or 4 => $"{count} takty", _ => $"{count} taktów" };

    private void CreateFragments(Dictation dictation)
    {
        var count = dictation.Bars.Count;
        if (Kind.Kind == DictationKind.Memory)
        {
            Fragments = Array.Empty<DictationFragment>();
            return;
        }

        var length = count <= 3 ? 1 : 2;
        Fragments = Enumerable.Range(0, (count + length - 1) / length)
            .Select(index => (First: index * length, Count: Math.Min(length, count - index * length)))
            .Select(part => new DictationFragment(
                part.Count == 1 ? $"Takt {part.First + 1}" : $"Takty {part.First + 1}–{part.First + part.Count}", part.First, part.Count, PlayFragment))
            .ToList();
    }

    private void NotifyState()
    {
        PlaysText = Kind.Kind != DictationKind.Memory || IsFinished ? string.Empty
            : _answer?.IsStarted == true ? "Teraz piszesz z pamięci"
            : $"Zostało odsłuchań: {MemoryPlays - _plays}";
        OnPropertyChanged(nameof(NextButtonText));
        OnPropertyChanged(nameof(HasOwnPlayback));
        OnPropertyChanged(nameof(IsPaletteVisible));
        TogglePlaybackCommand.NotifyCanExecuteChanged();
        CheckCommand.NotifyCanExecuteChanged();
        ShowSolutionCommand.NotifyCanExecuteChanged();
        RemoveCommand.NotifyCanExecuteChanged();
        ClearCommand.NotifyCanExecuteChanged();
    }

    // ---- Słuchanie ----

    [RelayCommand(CanExecute = nameof(CanTogglePlayback), AllowConcurrentExecutions = true)]
    private async Task TogglePlayback()
    {
        if (IsPlaying)
        {
            StopPlayback();
            return;
        }

        if (IsHarmony)
        {
            await PlayQuestion();
        }
        else if (_dictation is { } dictation)
        {
            await PlayBars(0, dictation.Bars.Count);
        }
    }

    private bool CanTogglePlayback() => IsPlaying || CanListen;

    private async void PlayFragment(DictationFragment fragment) => await PlayBars(fragment.FirstBar, fragment.BarCount);

    private async Task PlayBars(int first, int count)
    {
        if (_dictation is not { } dictation || !CanListen)
        {
            return;
        }

        _plays++;
        NotifyState();
        var voices = new List<IReadOnlyList<IReadOnlyList<DictationNote>>> { dictation.Bars.Skip(first).Take(count).ToList() };
        if (dictation.GivenVoice is { } given)
        {
            voices.Add(given.Bars.Skip(first).Take(count).ToList());
        }

        await Play(DictationPlayback.Create(voices, dictation.Metre, Tempo, dictation.IsRhythmOnly && !RhythmAsMelody, HasCountIn, HasPulse));
    }

    /// <summary>Podaje tonację: rozłożony trójdźwięk toniczny i akord.</summary>
    [RelayCommand]
    private async Task PlayTonic()
    {
        if (_dictation is { } dictation)
        {
            await Play(DictationPlayback.CreateTonic(dictation.Tonality, dictation.Bass));
        }
    }

    [RelayCommand]
    private async Task PlayOwn()
    {
        if (_dictation is { } dictation && _answer is { } answer && answer.Notes.Any(bar => bar.Count > 0))
        {
            await Play(DictationPlayback.Create(
                new[] { answer.Notes }, dictation.Metre, Tempo, dictation.IsRhythmOnly, HasCountIn, HasPulse));
        }
    }

    private async Task Play(IReadOnlyList<NoteSound.ScoreTone> score)
    {
        StopPlayback();
        var playback = new CancellationTokenSource();
        _playback = playback;
        IsPlaying = true;
        try
        {
            await NoteSound.PlayScoreAsync(score, playback.Token);
        }
        catch (OperationCanceledException)
        {
            // Przerwane przez StopPlayback
        }
        finally
        {
            if (_playback == playback)
            {
                _playback = null;
                IsPlaying = false;
            }

            playback.Dispose();
        }
    }

    public void StopPlayback()
    {
        var playback = _playback;
        _playback = null;
        IsPlaying = false;
        playback?.Cancel();
    }

    // ---- Zapis nutami ----

    private void StartWriting(Dictation dictation)
    {
        var givesNote = GiveFirstNote && !dictation.IsRhythmOnly;
        _answer = Kind.Kind switch
        {
            DictationKind.Errors => DictationAnswer.CreateMistaken(dictation),
            DictationKind.Gaps => DictationAnswer.CreateWithGaps(dictation, ChooseGaps(dictation.Bars.Count)),
            _ => DictationAnswer.CreateEmpty(dictation, givesNote)
        };

        var rhythm = SelectedLevel.GetValues(dictation.Metre)
            .Concat(dictation.Bars.SelectMany(bar => bar).Select(note => note.IsRest ? -note.Duration : note.Duration))
            .Distinct()
            .OrderBy(value => value < 0)
            .ThenByDescending(Math.Abs);
        AreValuesVisible = Kind.Kind != DictationKind.Melody;
        ArePitchesVisible = !dictation.IsRhythmOnly;
        AreSignsVisible = ArePitchesVisible && !dictation.Tonality.IsMajor;
        Values = rhythm.Select((value, index) => new DictationValueOption(value, index + 1, SelectValue)).ToList();
        CreatePitches();
        SetCurrentValue(Values.FirstOrDefault(value => value is { Duration: 16, IsRest: false }) ?? Values[0]);
        Message = Kind.Kind switch
        {
            DictationKind.Rhythm => "Posłuchaj i zapisz rytm.",
            DictationKind.Melody => "Posłuchaj i zapisz wysokości dźwięków. Rytm wpisze się sam.",
            DictationKind.MelodyRhythm => "Posłuchaj i zapisz melodię razem z rytmem.",
            DictationKind.Memory => "Słuchaj i zapamiętaj. Gdy zaczniesz pisać, nie posłuchasz już drugi raz.",
            DictationKind.Gaps => "Posłuchaj i uzupełnij puste takty.",
            DictationKind.Errors => (_answer.GetWrongBars().Count is var count && count == 1
                ? "W jednym takcie jest błąd."
                : $"Błędy są w {count} taktach.") + " Kliknij złą nutę i popraw ją.",
            DictationKind.TwoVoices => dictation.GivenVoice!.IsUpper ? "Górny głos jest podany. Dopisz dolny." : "Dolny głos jest podany. Dopisz górny.",
            DictationKind.Song => $"Zapisz z pamięci: {dictation.Title}. Spróbuj najpierw bez słuchania.",
            _ => string.Empty
        };
        ShowAnswer();
    }

    // Na przemian podane i puste takty; w dwóch taktach pusty jest drugi
    private IReadOnlyCollection<int> ChooseGaps(int count) =>
        Enumerable.Range(0, count / 2).Select(pair => pair * 2 + (pair == 0 ? 1 : _random.Next(2))).ToHashSet();

    private (int From, int To) GetPitchRange(Dictation dictation)
    {
        var (from, to) = dictation.GivenVoice is { IsUpper: true } ? dictation.Bass ? (12, 23) : (20, 27)
            : dictation.GivenVoice is not null ? (27, 34)
            : SelectedLevel.GetRange(dictation.Bass);
        var numbers = dictation.Bars.Concat(dictation.Mistaken ?? dictation.Bars).SelectMany(bar => bar)
            .Where(note => !note.IsRest).Select(note => note.Note.Number).ToList();
        return (Math.Min(from, numbers.Min()), Math.Max(to, numbers.Max()));
    }

    private void CreatePitches()
    {
        if (_dictation is not { IsRhythmOnly: false } dictation)
        {
            Pitches = Array.Empty<DictationPitchOption>();
            return;
        }

        var (from, to) = GetPitchRange(dictation);
        var leading = DictationGenerator.GetLeadingNotes(dictation.Tonality, from, to).ToHashSet();
        Pitches = Enumerable.Range(from, to - from + 1)
            .SelectMany(number => leading.Contains(number)
                ? new[] { DictationGenerator.GetKeySign(dictation.Tonality, number), DictationGenerator.GetRaisedSign(dictation.Tonality, number) }
                    .Select(sign => new MusicNote(number, sign))
                : new[] { new MusicNote(number, DictationGenerator.GetKeySign(dictation.Tonality, number)) })
            .Select(note => new DictationPitchOption(note, UseSolmization, SelectPitch))
            .ToList();
    }

    private DictationValueOption? _currentValue;

    private void SetCurrentValue(DictationValueOption value)
    {
        _currentValue = value;
        ShowSelectedValue();
    }

    // Przy zaznaczonej nucie przyciski pokazują jej wartość. Pauza i sam rytm wpisują się od razu, więc nic nie zostaje wybrane.
    private void ShowSelectedValue()
    {
        var selected = _answer?.SelectedNote;
        foreach (var option in Values)
        {
            option.IsSelected = selected is not null
                ? option.Duration == selected.Duration && option.IsRest == selected.IsRest
                : ArePitchesVisible && option == _currentValue;
        }
    }

    private void SelectValue(DictationValueOption option)
    {
        if (!IsPaletteVisible || _answer is not { } answer || _dictation is not { } dictation)
        {
            return;
        }

        if (answer.SelectedNote is { } selected)
        {
            answer.ReplaceSelected(option.IsRest
                ? DictationNote.CreateRest(option.Duration, dictation.Bass)
                : selected.IsRest
                    ? CreateNote(answer.LastNote?.Note ?? Pitches.FirstOrDefault()?.Note ?? GetMiddleNote(dictation), option.Duration)
                    : selected.WithDuration(option.Duration));
            OnEdited();
        }
        else if (option.IsRest)
        {
            Add(DictationNote.CreateRest(option.Duration, dictation.Bass));
        }
        else if (dictation.IsRhythmOnly)
        {
            Add(CreateNote(GetMiddleNote(dictation), option.Duration));
        }
        else
        {
            SetCurrentValue(option);
        }
    }

    private static MusicNote GetMiddleNote(Dictation dictation) => new(dictation.Bass ? DictationNote.MiddleBass : DictationNote.MiddleTreble);

    private static DictationNote CreateNote(MusicNote note, int duration) => DictationNote.Create(note.Number, note.ChromaticSign, duration);

    private void SelectPitch(DictationPitchOption option) => EnterPitch(option.Note);

    private void EnterPitch(MusicNote note)
    {
        if (!IsPaletteVisible || _answer is not { } answer || _dictation is not { IsRhythmOnly: false })
        {
            return;
        }

        if (answer.SelectedNote is { } selected)
        {
            answer.ReplaceSelected(CreateNote(note, selected.Duration));
            PlayWritten(note);
            OnEdited();
            return;
        }

        var duration = Kind.Kind == DictationKind.Melody ? answer.NextGivenDuration : _currentValue?.Duration;
        if (duration is { } value && Add(CreateNote(note, value)))
        {
            PlayWritten(note);
        }
    }

    private bool Add(DictationNote note)
    {
        if (_answer is not { } answer)
        {
            return false;
        }

        if (answer.TargetBar is not { } bar)
        {
            ShowHint("Wszystkie takty są już pełne. Kliknij „Sprawdź” albo popraw wybraną nutę.");
            return false;
        }

        if (!answer.Add(note))
        {
            ShowHint($"Ta wartość nie zmieści się już w takcie {bar + 1}.");
            return false;
        }

        OnEdited();
        return true;
    }

    private void ShowHint(string text)
    {
        Mood = MascotMood.Comforting;
        Message = text;
    }

    private void PlayWritten(MusicNote note)
    {
        if (PlaysWritten && !IsPlaying)
        {
            NoteSound.Play(note);
        }
    }

    /// <summary>Kliknięcie w pusty takt wybiera go, a w zapisie z wysokościami od razu wpisuje nutę na tej linii.</summary>
    [RelayCommand]
    private void PlaceNote(SheetPlace? place)
    {
        if (place is null || !IsPaletteVisible || _answer is not { } answer || _dictation is not { } dictation)
        {
            return;
        }

        answer.Select(null);
        answer.ChooseBar(place.BarIndex);
        if (answer.TargetBar != place.BarIndex)
        {
            ShowHint($"Takt {place.BarIndex + 1} jest już pełny. Kliknij w nutę, żeby ją zmienić.");
            ShowAnswer();
            return;
        }

        if (dictation.IsRhythmOnly)
        {
            ShowAnswer();
            return;
        }

        var (from, to) = GetPitchRange(dictation);
        var number = Math.Clamp(place.NoteNumber, from - 1, to + 1);
        EnterPitch(new MusicNote(number, DictationGenerator.GetKeySign(dictation.Tonality, number)));
        ShowAnswer();
    }

    [RelayCommand]
    private void SelectNote(int? index)
    {
        if (IsPaletteVisible && _answer is { } answer)
        {
            answer.Select(index == answer.Selected ? null : index);
            ShowAnswer();
        }
    }

    [RelayCommand(CanExecute = nameof(CanRemove))]
    private void Remove()
    {
        if (IsWriting)
        {
            _answer?.Remove();
            OnEdited();
        }
        else if (Placed.Count > 0)
        {
            MoveCard(Placed[^1]);
        }
    }

    private bool CanRemove() => !IsFinished && (IsWriting ? _answer?.IsStarted == true : Placed.Count > 0);

    [RelayCommand(CanExecute = nameof(CanClear))]
    private void Clear()
    {
        if (IsWriting)
        {
            _answer?.Clear();
            OnEdited();
        }
        else
        {
            ClearCards();
            Pool = Pool.Concat(Placed).ToList();
            Placed = Array.Empty<DictationCard>();
            NotifyState();
        }
    }

    // Zapis z błędami bez podanych nut nie miałby czego poprawiać
    private bool CanClear() => CanRemove() && Kind.Kind != DictationKind.Errors;

    [RelayCommand]
    private void RaiseNote() => MoveNote(1, changeSign: true);

    [RelayCommand]
    private void LowerNote() => MoveNote(-1, changeSign: true);

    /// <summary>Przesuwa zaznaczoną nutę, a bez zaznaczenia ostatnią, o stopień albo o półton.</summary>
    public void MoveNote(int step, bool changeSign)
    {
        if (!IsPaletteVisible || _answer is not { } answer || _dictation is not { IsRhythmOnly: false } dictation)
        {
            return;
        }

        var hadSelection = answer.Selected is not null;
        if (!hadSelection)
        {
            answer.MoveSelection(-1);
        }

        if (answer.SelectedNote is { IsRest: false } note && Move(note.Note, step, changeSign, dictation) is { } moved)
        {
            answer.ReplaceSelected(CreateNote(moved, note.Duration));
            PlayWritten(moved);
        }

        if (!hadSelection)
        {
            answer.Select(null);
        }

        OnEdited();
    }

    private static MusicNote? Move(MusicNote note, int step, bool changeSign, Dictation dictation)
    {
        if (!changeSign)
        {
            var number = note.Number + step;
            var (lowest, highest) = dictation.Bass ? (5, 26) : (18, 40);
            return number < lowest || number > highest ? null : new MusicNote(number, DictationGenerator.GetKeySign(dictation.Tonality, number));
        }

        var signs = new[] { "double-flat", "flat", "none", "sharp", "double-sharp" };
        var index = Array.IndexOf(signs, note.ChromaticSign) + step;
        return index < 0 || index >= signs.Length ? null : new MusicNote(note.Number, signs[index]);
    }

    /// <summary>Litera z klawiatury: dźwięk o tej nazwie najbliższy poprzedniemu.</summary>
    public void EnterLetter(char letter)
    {
        var nearest = _answer?.SelectedNote is { IsRest: false } selected ? selected.Note.Number : _answer?.LastNote?.Note.Number;
        if (Pitches.Where(pitch => pitch.Note.BaseLetterName[0] == letter)
                .MinBy(pitch => Math.Abs(pitch.Note.Number - (nearest ?? DictationNote.MiddleTreble))) is { } option)
        {
            SelectPitch(option);
        }
    }

    public void SelectValueByKey(int key)
    {
        if (AreValuesVisible && Values.FirstOrDefault(value => value.Key == key) is { } option)
        {
            SelectValue(option);
        }
    }

    public void MoveSelection(int step)
    {
        if (IsPaletteVisible)
        {
            _answer?.MoveSelection(step);
            ShowAnswer();
        }
    }

    public bool HasSelection => IsPaletteVisible && _answer?.Selected is not null;

    private void OnEdited()
    {
        if (Mood != MascotMood.Asking)
        {
            Mood = MascotMood.Asking;
            Message = "Pisz dalej, a potem kliknij „Sprawdź”.";
        }

        _isMarked = false;
        ShowAnswer();
    }

    private bool _isMarked;

    private void ShowAnswer()
    {
        if (_answer is not { } answer || _dictation is not { } dictation)
        {
            return;
        }

        var written = new SheetBarsRow(
            dictation.IsRhythmOnly ? Tonality.CMajor : dictation.Tonality,
            answer.CreateSheet(isEditable: !IsFinished, isMarked: _isMarked), dictation.Metre, dictation.IsRhythmOnly);
        if (dictation.GivenVoice is { } given)
        {
            var row = DictationSheet.CreateRow(dictation.Tonality, dictation.Metre, given.Bass, isRhythmOnly: false, given.Bars);
            Rows = given.IsUpper
                ? new SheetRow[] { row with { IsJoinedToNext = true }, written }
                : new SheetRow[] { written with { IsJoinedToNext = true }, row };
        }
        else
        {
            Rows = new SheetRow[] { written };
        }

        ShowSelectedValue();
        NotifyState();
    }

    // ---- Układanka i wybór zapisu ----

    private void StartPuzzle(Dictation dictation)
    {
        // Takty w dobrej kolejności niczego by nie wymagały
        var order = Enumerable.Range(0, dictation.Bars.Count).ToList();
        IReadOnlyList<int> shuffled;
        do
        {
            shuffled = _generator.Shuffle(order);
        }
        while (shuffled.SequenceEqual(order));

        Pool = shuffled.Select(index =>
        {
            var row = DictationSheet.CreateRow(
                dictation.Tonality, dictation.Metre, dictation.Bass, dictation.IsRhythmOnly, new[] { dictation.Bars[index] });
            return new DictationCard(MoveCard)
            {
                Index = index,
                Rows = new SheetRow[] { row with { Bars = new[] { row.Bars[0] with { EndLine = SheetBarLine.Single } } } }
            };
        }).ToList();
        Placed = Array.Empty<DictationCard>();
        Message = "Posłuchaj i klikaj takty w takiej kolejności, w jakiej je słyszysz.";
    }

    private void MoveCard(DictationCard card)
    {
        if (IsFinished)
        {
            return;
        }

        ClearCards();
        if (Pool.Contains(card))
        {
            Pool = Pool.Where(item => item != card).ToList();
            Placed = Placed.Append(card).ToList();
        }
        else
        {
            Placed = Placed.Where(item => item != card).ToList();
            Pool = Pool.Append(card).ToList();
        }

        Mood = MascotMood.Asking;
        Message = Pool.Count > 0 ? "Który takt jest następny?" : "Gotowe? Kliknij „Sprawdź”. Kliknięty takt wraca na dół.";
        NotifyState();
    }

    private void ClearCards()
    {
        foreach (var card in Pool.Concat(Placed))
        {
            card.IsRight = card.IsMistake = false;
        }
    }

    private void StartChoice(Dictation dictation)
    {
        Choices = dictation.Variants.Select((bars, index) => new DictationCard(SelectVariant)
        {
            Index = index,
            Title = ((char)('A' + index)).ToString(),
            Rows = new SheetRow[] { DictationSheet.CreateRow(dictation.Tonality, dictation.Metre, dictation.Bass, dictation.IsRhythmOnly, bars) }
        }).ToList();
        Message = dictation.IsRhythmOnly ? "Posłuchaj. Który rytm słyszysz?" : "Posłuchaj. Którą melodię słyszysz?";
    }

    private void SelectVariant(DictationCard card)
    {
        if (IsFinished || _dictation is not { } dictation)
        {
            return;
        }

        var isCorrect = dictation.IsSame(dictation.Variants[card.Index]);
        foreach (var other in Choices)
        {
            other.IsRight = dictation.IsSame(dictation.Variants[other.Index]);
            other.IsMistake = other == card && !isCorrect;
            other.IsFaded = !other.IsRight && other != card;
        }

        IsFinished = true;
        if (isCorrect)
        {
            Praise("Brawo, to ten zapis!", 1);
        }
        else
        {
            Comfort($"To był zapis {Choices.First(item => item.IsRight).Title}. Posłuchaj jeszcze raz i porównaj.");
        }

        NotifyState();
    }

    // ---- Interwały i trójdźwięki ----

    private HarmonyPlayback _currentPlayback;

    private void ShowQuestion(bool play)
    {
        var answers = HarmonyToggles.Where(toggle => toggle.IsSelected).Select(toggle => toggle.Answer).ToList();
        IsFinished = false;
        SolutionRows = null;
        Mood = MascotMood.Asking;
        if (answers.Count < 2)
        {
            _question = null;
            Choices = Array.Empty<DictationCard>();
            Details = string.Empty;
            Message = "Wybierz w panelu „Opcje” co najmniej dwie pozycje.";
            NotifyState();
            return;
        }

        _questionNumber++;
        _question = _harmonyGenerator.Create(answers, IsBass);
        _currentPlayback = SelectedPlayback?.Value ?? (HarmonyPlayback)_random.Next(4);
        Choices = answers.Select((answer, index) => new DictationCard(SelectHarmony)
        {
            Index = index,
            Title = answer.Title,
            Description = answer.Description,
            Answer = answer
        }).ToList();
        ShowSeries();
        Message = Kind.Kind == DictationKind.Intervals ? "Jaki to interwał?" : "Jaki to akord?";
        NotifyState();
        if (play && IsSoundEnabled)
        {
            _ = PlayQuestion();
        }
    }

    private void ShowSeries()
    {
        var answered = IsFinished ? _questionNumber : _questionNumber - 1;
        Details = $"Przykład {_questionNumber} z {SeriesLength}" + (answered > 0 ? $" · dobrze: {_seriesCorrect} z {answered}" : string.Empty);
    }

    private Task PlayQuestion() =>
        _question is { } question ? Play(DictationPlayback.CreateHarmony(question.Notes, _currentPlayback)) : Task.CompletedTask;

    private void SelectHarmony(DictationCard card)
    {
        if (IsFinished || _question is not { } question)
        {
            return;
        }

        var isCorrect = card.Answer == question.Answer;
        foreach (var other in Choices)
        {
            other.IsRight = other.Answer == question.Answer;
            other.IsMistake = other == card && !isCorrect;
            other.IsFaded = !other.IsRight && other != card;
        }

        _seriesCorrect += isCorrect ? 1 : 0;
        IsFinished = true;
        ShowSeries();
        SolutionRows = CreateHarmonyRows(question);

        // Gwiazdki są za całą serię: jedna za każde trzy dobre odpowiedzi
        var stars = _questionNumber == SeriesLength ? _seriesCorrect / 3 : 0;
        var end = _questionNumber == SeriesLength ? $" Koniec serii: {_seriesCorrect} z {SeriesLength}." : string.Empty;
        if (isCorrect)
        {
            Praise($"Brawo! {question.Answer.Description}.{end}", stars);
        }
        else
        {
            Comfort($"To jest {question.Answer.Description}. Posłuchaj jeszcze raz.{end}", stars);
        }

        NotifyState();
    }

    private IReadOnlyList<SheetRow> CreateHarmonyRows(HarmonyQuestion question)
    {
        var isTogether = _currentPlayback == HarmonyPlayback.Together && question.Notes.Count == 2;
        var notes = isTogether
            ? SheetBuilder.CreateHarmonicIntervals(question.Notes, showLower: true, showUpper: true)
            : question.Notes.Select(note => new SheetNote(note, Caption: string.Empty)).ToList();
        return new SheetRow[] { new SheetBarsRow(Tonality.CMajor, SheetBuilder.CreateBars(IsBass, notes, barLength: notes.Count)) };
    }

    // ---- Sprawdzanie ----

    [RelayCommand(CanExecute = nameof(CanCheck))]
    private void Check()
    {
        StopPlayback();
        _checks++;
        if (IsPuzzle)
        {
            CheckPuzzle();
        }
        else
        {
            CheckWriting();
        }

        NotifyState();
    }

    private bool CanCheck() => !IsFinished && (IsPuzzle ? Pool.Count == 0 && Placed.Count > 0 : _answer?.IsStarted == true);

    private void CheckPuzzle()
    {
        var dictation = _dictation!;
        for (var index = 0; index < Placed.Count; index++)
        {
            Placed[index].IsRight = Placed[index].Index == index;
            Placed[index].IsMistake = !Placed[index].IsRight;
        }

        if (Placed.All(card => card.IsRight))
        {
            IsFinished = true;
            SolutionRows = CreateSolution(dictation);
            Praise("Brawo, wszystkie takty są na swoich miejscach!", _checks == 1 ? 2 : 1);
        }
        else
        {
            Comfort($"Na swoim miejscu: {Placed.Count(card => card.IsRight)} z {Placed.Count}. Posłuchaj jeszcze raz.");
        }
    }

    private void CheckWriting()
    {
        var answer = _answer!;
        answer.Select(null);
        var (correct, total) = answer.Check();
        _isMarked = true;
        if (answer.IsCorrect)
        {
            IsFinished = true;
            ShowAnswer();
            Praise(_checks == 1 ? "Brawo, bezbłędnie!" : "Brawo, wszystko poprawione!", _checks == 1 ? StarsForFirstTry : 1);
            return;
        }

        ShowAnswer();
        var wrong = answer.GetWrongBars();
        var bars = string.Join(", ", wrong.Select(index => (index + 1).ToString(CultureInfo.CurrentCulture)));
        Comfort($"Dobrze: {correct} z {total}. Popraw {(wrong.Count == 1 ? "takt" : "takty")}: {bars}.");
    }

    [RelayCommand(CanExecute = nameof(CanShowSolution))]
    private void ShowSolution()
    {
        if (_dictation is not { } dictation)
        {
            return;
        }

        StopPlayback();
        if (IsWriting)
        {
            _answer!.Select(null);
            _answer.Check();
            _isMarked = true;
        }

        IsFinished = true;
        SolutionRows = CreateSolution(dictation);
        ShowAnswer();
        Mood = MascotMood.Comforting;
        Message = "Posłuchaj i śledź zapis w nutach.";
        NotifyState();
    }

    private bool CanShowSolution() => !IsFinished && (IsWriting || IsPuzzle);

    private static IReadOnlyList<SheetRow> CreateSolution(Dictation dictation) => new SheetRow[]
    {
        DictationSheet.CreateRow(dictation.Tonality, dictation.Metre, dictation.Bass, dictation.IsRhythmOnly, dictation.Bars, offset: 0)
    };

    [RelayCommand]
    private void Next()
    {
        StopPlayback();
        if (IsHarmony && _question is not null && _questionNumber < SeriesLength)
        {
            // Bez odpowiedzi zostaje ten sam przykład
            if (IsFinished)
            {
                ShowQuestion(play: true);
            }

            return;
        }

        StartNew();
    }

    private void Praise(string text, int stars)
    {
        Mood = MascotMood.Happy;
        Message = text + AddStars(stars);
        PlayFeedback(isCorrect: true);
    }

    private void Comfort(string text, int stars = 0)
    {
        Mood = MascotMood.Comforting;
        Message = text + AddStars(stars);
        PlayFeedback(isCorrect: false);
    }

    private string AddStars(int stars)
    {
        if (stars == 0)
        {
            return string.Empty;
        }

        var hasSticker = _review.AddOutsideStars(stars);
        return $" Gwiazdki: +{stars}." + (hasSticker ? " Masz nową naklejkę w albumie sowy!" : string.Empty);
    }

    private void PlayFeedback(bool isCorrect)
    {
        if (IsSoundEnabled)
        {
            StopPlayback();

            // Składanie dźwięku chwilę trwa, więc najpierw pokazuje się wynik
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (!IsPlaying)
                {
                    NoteSound.PlayFeedback(isCorrect);
                }
            }, Avalonia.Threading.DispatcherPriority.Background);
        }
    }

    /// <summary>Enter: najpierw sprawdza, a po skończonym dyktandzie losuje następne.</summary>
    public void Confirm()
    {
        if (IsGallery)
        {
            return;
        }

        if (IsFinished)
        {
            Next();
        }
        else if (HasCheckButton && CanCheck())
        {
            Check();
        }
    }
}
