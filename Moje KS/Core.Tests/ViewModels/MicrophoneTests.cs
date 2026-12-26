using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>Uczeń śpiewa do mikrofonu, a program pokazuje, co było za nisko, a co za wysoko. Ocenia się nadal sam.</summary>
[DisplayName("18b. Śpiew do mikrofonu")]
public sealed class MicrophoneTests : IDisposable
{
    private readonly Microphone _browser = new();
    private readonly Student _student = new(4, DictationKind.Singing);

    public MicrophoneTests() => Screen.Tempo = 60;

    public void Dispose() => _browser.Dispose();

    private DictationViewModel Screen => _student.Screen;

    private IReadOnlyList<SungNote> Melody => Screen.Singing!.CreateNotes(Screen.Tempo);

    private IReadOnlyList<StudyAnswer> Results => _student.Results.Get(StudyExercise.Get(DictationKind.Singing, isRhythmOnly: false));

    private string Comment => Screen.Comment.Replace('\u00A0', ' ');

    private IReadOnlyList<SheetNote> GetNotes(int row = 0) =>
        ((SheetBarsRow)Screen.Rows![row]).Bars.SelectMany(bar => bar.Notes).Where(note => !note.IsRest).ToList();

    private async Task Sing(Func<int, SungNote, double?> getKey)
    {
        _browser.Hear(Microphone.Sing(Melody, getKey));
        await Screen.SingToMicrophoneCommand.ExecuteAsync(null);
    }

    // Same ćwierćnuty, więc każdy dźwięk słychać wyraźnie
    private void OpenEasy(string way = "z nut", int bars = 4)
    {
        Screen.SelectedLevel = Ask.Own(5, own =>
        {
            own.Metres = new List<string> { "4/4" };
            own.Rhythms = new List<string> { "4" };
            own.Features = new List<string>();
        });
        _student.Choose(way);
        Screen.SelectedBarCount = bars;
        Screen.Tempo = 60;
    }

    [Fact]
    public async Task Clean_singing_is_praised_and_judged_by_the_pupil()
    {
        OpenEasy();
        Assert.Equal((true, "Śpiewam do mikrofonu", true), (Screen.CanUseMicrophone, Screen.MicrophoneText, Screen.IsIdle));
        var names = Screen.Dictation!.Bars.SelectMany(bar => bar).Where(note => !note.IsRest).Select(note => note.Note.LetterName).ToList();
        await Sing((_, note) => note.Key - 12);
        Assert.Equal("Brawo! Każdy dźwięk jest czysty. A jak Ty oceniasz swój śpiew?", Screen.Message);
        Assert.Equal((string.Empty, MascotMood.Happy, "▶  Wzór"), (Screen.Comment, Screen.Mood, Screen.PlayButtonText));
        Assert.Equal(names, GetNotes().Select(note => note.Caption));
        Assert.All(GetNotes(), note => Assert.Equal("#1F7A3D", note.Color));

        // Odliczanie i puls, tak jak bez mikrofonu, a na końcu chwila na spóźniony śpiew
        Assert.All(Screen.LastScore!, tone => Assert.Equal(NoteTimbre.Xylophone, tone.Timbre));
        Assert.Equal((24, 24.7, true), (Screen.LastScore!.Count, Math.Round(_browser.Seconds, 3), _browser.IsPrepared));

        // Zapisuje się tylko własna ocena
        Assert.True(Screen.IsRatingVisible && !Screen.IsHearing && !Screen.CanUseMicrophone);
        Assert.Empty(Results);
        Screen.Ratings[1].SelectCommand.Execute(null);
        Assert.Equal((0, 1), (Assert.Single(Results).Right, Results[0].Total));

        // Przy następnym śpiewie nie ma już kolorów
        Screen.MoveSingingCommand.Execute(null);
        Assert.True(Screen.CanUseMicrophone);
        Assert.All(GetNotes(), note => Assert.Null(note.Color));
    }

    [Fact]
    public async Task Mistakes_have_arrows()
    {
        OpenEasy(bars: 8);
        var count = Melody.Count;
        await Sing((index, note) => index switch { 3 => note.Key - 1, 6 => note.Key + 2, 9 => null, _ => note.Key });
        Assert.Equal($"Bardzo dobrze! Czyste dźwięki: {count - 3} z {count}. Posłuchaj wzoru. Jak poszło?", Screen.Message);
        Assert.Equal(("↑ śpiewaj wyżej, ↓ śpiewaj niżej, × nie słychać.", MascotMood.Happy), (Comment, Screen.Mood));
        Assert.Equal(("↑", "↓", "×"), (GetNotes()[3].Caption, GetNotes()[6].Caption, GetNotes()[9].Caption));
        Assert.Equal(new[] { 3, 6, 9 }, Enumerable.Range(0, count).Where(index => GetNotes()[index].Color == EarSheet.Wrong));

        // Zmiana nazw nie gubi oceny
        Screen.UseSolmization = true;
        Assert.Equal(new[] { 3, 6, 9 }, Enumerable.Range(0, count).Where(index => GetNotes()[index].Color == EarSheet.Wrong));

        // Wzór też nie
        Screen.TogglePlaybackCommand.Execute(null);
        Screen.StopPlayback();
        Assert.Equal("↑", GetNotes()[3].Caption);
        Screen.NextCommand.Execute(null);
        Assert.All(GetNotes(), note => Assert.Null(note.Color));
    }

    [Fact]
    public async Task Many_mistakes_lead_to_the_pattern()
    {
        OpenEasy();
        var count = Melody.Count;
        await Sing((index, note) => note.Key + (index % 3 == 1 ? 2 : 0));
        var good = Enumerable.Range(0, count).Count(index => index % 3 != 1);
        Assert.Equal($"Czyste dźwięki: {good} z {count}. Posłuchaj wzoru i porównaj. Jak poszło?", Screen.Message);
        Assert.Equal(("↓ śpiewaj niżej.", MascotMood.Asking), (Comment, Screen.Mood));
    }

    [Theory]
    [InlineData(-3, "nisko")]
    [InlineData(3, "wysoko")]
    public async Task Wrong_first_sound_gives_one_piece_of_advice(int shift, string direction)
    {
        OpenEasy();
        await Sing((_, note) => note.Key + shift);
        Assert.Equal("Zaczyna się od innego dźwięku. Posłuchaj wzoru i porównaj. Jak poszło?", Screen.Message);
        Assert.Equal(($"Cała melodia jest za {direction}. Przed śpiewem kliknij „Pierwszy dźwięk”.", MascotMood.Asking), (Comment, Screen.Mood));
        Assert.All(GetNotes(), note => Assert.Equal("#1F7A3D", note.Color));
    }

    [Fact]
    public async Task Other_key_is_checked_in_the_sung_key()
    {
        OpenEasy("w innej tonacji");
        var task = Screen.Singing!;
        await Sing((_, note) => note.Key);
        Assert.StartsWith("Brawo!", Screen.Message);
        Assert.All(new[] { 0, 1 }, row => Assert.All(GetNotes(row), note => Assert.Equal("#1F7A3D", note.Color)));

        // Kto śpiewa tak, jak jest w nutach, ten się dowiaduje, że to nie ta tonacja
        Screen.Ratings[0].SelectCommand.Execute(null);
        Screen.MoveSingingCommand.Execute(null);
        var shift = task.Written.Bars[0][0].Note.MidiKey - task.Sung.Bars[0][0].Note.MidiKey;
        await Sing((_, note) => note.Key + shift);
        Assert.Equal($"To była tonacja z nut, a melodia ma być w {task.Sung.Tonality}.", Comment);
    }

    [Fact]
    public async Task Melody_from_memory_is_hidden_while_singing()
    {
        OpenEasy("z pamięci");
        Assert.False(Screen.CanUseMicrophone);
        await Screen.SingToMicrophoneCommand.ExecuteAsync(null);
        Assert.Equal(0, _browser.Recordings);
        Screen.MoveSingingCommand.Execute(null);
        Assert.True(Screen.CanUseMicrophone);
        _browser.IsHeld = true;
        var singing = await Start();
        Assert.False(Screen.AreNotesShown);
        await Screen.SingToMicrophoneCommand.ExecuteAsync(null);
        await singing;
        _browser.IsHeld = false;
        await Sing((_, note) => note.Key);
        Assert.True(Screen.AreNotesShown && Screen.IsRatingVisible);
    }

    [Fact]
    public async Task Silence_and_problems_are_explained()
    {
        OpenEasy();
        await Sing((_, _) => null);
        Assert.Equal("Nie słychać śpiewu. Zaśpiewaj głośniej albo bliżej mikrofonu.", Screen.Message);
        foreach (var (line, message) in new (string?, string)[]
        {
            ("refused", "Przeglądarka nie ma zgody na mikrofon. Kliknij ikonę obok adresu strony i na niego pozwól."),
            ("missing", "Nie widać mikrofonu. Podłącz go albo śpiewaj z odliczaniem, bez mikrofonu."),
            ("failed", "Nie udało się włączyć mikrofonu. Kliknij jeszcze raz.")
        })
        {
            _browser.Lines = line;
            await Screen.SingToMicrophoneCommand.ExecuteAsync(null);
            Assert.Equal((message, string.Empty), (Screen.Message, Screen.Comment));
            Assert.Equal((false, true, true), (Screen.IsHearing, Screen.CanUseMicrophone, Screen.HasSingingStep));
        }

        // Potem działa jak zwykle
        await Sing((_, note) => note.Key);
        Assert.StartsWith("Brawo!", Screen.Message);
        Assert.Empty(Results);
    }

    [Fact]
    public async Task Singing_can_be_stopped()
    {
        OpenEasy();
        _browser.IsHeld = true;
        var singing = await Start();
        Assert.Equal(("Przerwij", true, true, false), (Screen.MicrophoneText, Screen.IsHearing, Screen.CanUseMicrophone, Screen.IsIdle));
        Assert.Equal("Pozwól na mikrofon, a po dwóch taktach stukania śpiewaj!", Screen.Message);
        Assert.Equal("Najlepiej w słuchawkach. Program słucha tylko teraz i niczego nie zapisuje.", Screen.Comment);
        await Screen.SingToMicrophoneCommand.ExecuteAsync(null);
        await singing;
        Assert.Equal(("Śpiewam do mikrofonu", false, "Przejrzyj nuty, posłuchaj tonacji i włącz odliczanie."), (Screen.MicrophoneText, Screen.IsHearing, Screen.Message));

        // Wzór, nowa melodia i wyjście też przerywają
        var actions = new Action[] { () => Screen.MoveSingingCommand.Execute(null), () => Screen.NextCommand.Execute(null), () => Screen.ShowGalleryCommand.Execute(null) };
        foreach (var action in actions)
        {
            singing = await Start();
            action();
            var message = Screen.Message;
            await singing;
            Assert.Equal((false, message), (Screen.IsHearing, Screen.Message));
            Screen.StopPlayback();
            if (action == actions[0])
            {
                Screen.NextCommand.Execute(null);
            }
        }

        Assert.Empty(Results);
    }

    [Fact]
    public void Without_a_microphone_nothing_changes()
    {
        _browser.IsAvailable = false;
        OpenEasy();
        Assert.False(Screen.CanUseMicrophone);
        Screen.SingToMicrophoneCommand.Execute(null);
        Assert.Equal((0, "Posłuchaj wzoru"), (_browser.Recordings, Screen.SingingStepText));
        _browser.IsAvailable = true;
        _student.Open(DictationKind.Tapping);
        Assert.False(Screen.CanUseMicrophone);
    }

    private async Task<Task> Start()
    {
        var count = _browser.Recordings;
        var task = Screen.SingToMicrophoneCommand.ExecuteAsync(null);
        while (_browser.Recordings == count)
        {
            await Task.Delay(5);
        }

        return task;
    }
}
