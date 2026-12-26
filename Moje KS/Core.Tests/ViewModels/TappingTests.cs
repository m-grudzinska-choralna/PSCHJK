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

/// <summary>Uczeń stuka rytm, a program pokazuje, co było za wcześnie, a co za późno.</summary>
[DisplayName("17. Wystukaj rytm")]
public sealed class TappingTests : IDisposable
{
    private readonly Storage _storage = new();
    private readonly Taps _browser = new();
    private readonly Student _student = new(4, DictationKind.Tapping);

    private DictationViewModel Screen => _student.Screen;

    private IReadOnlyList<StudyAnswer> Results => _student.Results.Get(StudyExercise.Get(DictationKind.Tapping, isRhythmOnly: false));

    private IReadOnlyList<double> Onsets => Screen.Tapping!.GetOnsets(Screen.Tempo)[0];

    private IReadOnlyList<SheetNote> Notes => Screen.Rows!.Cast<SheetBarsRow>().SelectMany(row => row.Bars).SelectMany(bar => bar.Notes).Where(note => !note.IsRest).ToList();

    public void Dispose()
    {
        _browser.Dispose();
        _storage.Dispose();
    }

    private async Task Tap(IEnumerable<double> times)
    {
        _browser.Tap(times);
        await Screen.TapCommand.ExecuteAsync(null);
    }

    // Uczeń, który gra równe ćwierćnuty, więc wszystko da się policzyć
    private void OpenEasy(string way = "z nut", int classNumber = 4)
    {
        var level = Ask.Own(classNumber, own =>
        {
            own.Metres = new List<string> { "4/4" };
            own.Rhythms = new List<string> { "4" };
            own.Features = new List<string>();
        });
        Screen.SelectedLevel = level;
        _student.Choose(way);
        Screen.SelectedBarCount = 4;
        Screen.Tempo = 60;
    }

    [Fact]
    public void Exercise_waits_for_the_pupil()
    {
        Assert.Equal((true, true, true, false), (Screen.IsTapping, Screen.IsPerforming, Screen.IsCompact, Screen.IsSinging));
        Assert.Equal(("Stukam", true, true, true), (Screen.TapText, Screen.IsTapMain, Screen.CanTap, Screen.AreNotesShown));
        Assert.Equal(("▶  Wzór", "Następne", Screen.Dictation!.Metre.ToString()), (Screen.PlayButtonText, Screen.NextButtonText, Screen.Details));
        Assert.Equal("Przejrzyj rytm i kliknij „Stukam”.", Screen.Message);
        Assert.Equal("Zacznij po dwóch taktach. Stukaj spacją albo w duże pole.", Screen.Comment);
        Assert.False(Screen.IsTonalityVisible || Screen.IsClefVisible || Screen.IsPulseVisible || Screen.IsRhythmAsMelodyVisible || Screen.IsSolmizationVisible || Screen.CanLookAgain || Screen.HasSingingStep);
        Assert.True(Screen.IsMetreVisible && Screen.IsBarCountVisible && Screen.HasSetting);
        var tile = Screen.Kinds.Single(item => item.Info.Kind == DictationKind.Tapping).Info;
        Assert.Equal(("Śpiewaj i stukaj", 1, StudyArea.Rhythm), (tile.Group.Title, tile.FromClass, tile.Area));
    }

    [Fact]
    public async Task Perfect_tapping_is_praised()
    {
        OpenEasy();
        await Tap(Onsets.Select(time => time + 0.03));
        Assert.Equal((true, MascotMood.Happy), (Screen.IsFinished, Screen.Mood));
        Assert.Equal("Brawo! Wszystkie uderzenia są w swoim miejscu. Gwiazdki: +3.", Screen.Message);
        Assert.Equal(string.Empty, Screen.Comment);
        Assert.All(Notes, note => Assert.Equal((" ", "#1F7A3D"), (note.Caption, note.Color)));
        var result = Assert.Single(Results);
        Assert.Equal((Onsets.Count, Onsets.Count), (result.Right, result.Total));

        // Dwa takty odliczania, puls do końca i chwila na ostatnie uderzenie
        Assert.All(Screen.LastScore!, tone => Assert.Equal(NoteTimbre.Xylophone, tone.Timbre));
        Assert.Equal((24, 24.4, true), (Screen.LastScore!.Count, Math.Round(_browser.Seconds, 3), _browser.IsPrepared));

        // Za drugim razem wynik się nie zapisuje
        Assert.Equal(("Stukam jeszcze raz", false), (Screen.TapText, Screen.IsTapMain));
        await Tap(Onsets);
        Assert.Equal("Brawo! Wszystkie uderzenia są w swoim miejscu. Gwiazdki: +1.", Screen.Message);
        Assert.Single(Results);
    }

    [Fact]
    public async Task Mistakes_are_shown_in_the_notes()
    {
        OpenEasy();
        Screen.SelectedBarCount = 8;
        var onsets = Onsets;
        Assert.True(onsets.Count >= 28);
        await Tap(onsets.Select((time, index) => index switch { 2 => time - 0.2, 5 => time + 0.2, _ => time }).Where((_, index) => index != 7).Append(onsets[9] + 0.5));
        Assert.Equal($"Bardzo dobrze! Trafione nuty: {onsets.Count - 3} z {onsets.Count}. Gwiazdki: +1.", Screen.Message);
        Assert.Equal("Zbędne uderzenia: 1. ← za wcześnie, → za późno, × brak uderzenia.", Screen.Comment.Replace('\u00A0', ' '));
        Assert.Equal(("←", "→", "×"), (Notes[2].Caption, Notes[5].Caption, Notes[7].Caption));
        Assert.Equal((onsets.Count - 3, onsets.Count + 1), (Results[0].Right, Results[0].Total));
    }

    [Fact]
    public async Task Weak_tapping_is_comforted()
    {
        OpenEasy();
        var onsets = Onsets;
        await Tap(onsets.Where((_, index) => index % 2 == 0));
        var good = (onsets.Count + 1) / 2;
        Assert.Equal($"Trafione nuty: {good} z {onsets.Count}. Posłuchaj wzoru i spróbuj jeszcze raz.", Screen.Message);
        Assert.Equal((MascotMood.Comforting, "× brak uderzenia."), (Screen.Mood, Screen.Comment.Replace('\u00A0', ' ')));
    }

    [Theory]
    [InlineData(0, 0.9, "Przyspieszasz. Słuchaj pulsu.")]
    [InlineData(0, 1.1, "Zwalniasz. Słuchaj pulsu.")]
    [InlineData(0.15, 1, "Cały czas trochę za późno. Kliknij „Dopasuj dźwięk”.")]
    [InlineData(-0.15, 1, "Cały czas trochę za wcześnie.")]
    public async Task Pupil_gets_one_piece_of_advice(double shift, double change, string advice)
    {
        OpenEasy();
        Screen.Tempo = 100;
        var onsets = Onsets;
        await Tap(onsets.Select(time => onsets[0] + (time - onsets[0]) * change + shift));
        Assert.StartsWith(advice, Screen.Comment);
        Assert.Equal(change == 1, Screen.Comment == advice);
    }

    [Fact]
    public async Task Pupil_can_hear_the_taps()
    {
        OpenEasy();
        var onsets = Onsets;
        await Tap(onsets.Select((time, index) => time + 0.1 + (index == 1 ? 0.2 : 0)));
        Assert.Equal("Moje uderzenia", Assert.Single(Screen.Fragments).Label);
        Screen.Tempo = 90;
        Screen.Fragments[0].PlayCommand.Execute(null);
        var taps = Screen.LastScore!.Where(tone => tone.Timbre is null).Select(tone => tone.Start).ToList();

        // Bez stałego przesunięcia, w tempie, w którym były zagrane
        Assert.Equal(onsets.Select((time, index) => Math.Round(time + (index == 1 ? 0.2 : 0), 3)), taps.Select(time => Math.Round(time, 3)));
        var pulse = Screen.LastScore!.Where(tone => tone.Timbre is not null).Select(tone => tone.Start).ToList();
        Assert.Equal((24, 23d), (pulse.Count, Math.Round(pulse.Max(), 3)));
        Screen.TogglePlaybackCommand.Execute(null);
        Screen.TogglePlaybackCommand.Execute(null);
        Assert.Equal(Onsets.Select(time => Math.Round(time, 3)), Screen.LastScore!.Where(tone => tone.Timbre is null).Select(tone => Math.Round(tone.Start, 3)));
        Screen.StopPlayback();
    }

    [Fact]
    public async Task Silence_is_not_a_result()
    {
        await Tap(Array.Empty<double>());
        Assert.Equal((false, false), (Screen.IsFinished, Screen.IsRecording));
        Assert.Equal("Nie było uderzeń. Zacznij stukać po dwóch taktach odliczania.", Screen.Message);
        Assert.Empty(Results);

        _browser.Lines = null;
        await Screen.TapCommand.ExecuteAsync(null);
        Assert.Equal("Nie udało się włączyć dźwięku. Kliknij jeszcze raz.", Screen.Message);
        Assert.Equal((false, false), (Screen.IsFinished, Screen.IsRecording));
        await Tap(Onsets);
        Assert.Contains("+3", Screen.Message);
    }

    [Fact]
    public async Task Recording_can_be_stopped()
    {
        _browser.IsHeld = true;
        var tapping = await Start();
        Assert.Equal(("Przerwij", false, true, false), (Screen.TapText, Screen.IsTapMain, Screen.IsRecording, Screen.IsIdle));
        Assert.Equal("Dwa takty odliczania, a potem Ty!", Screen.Message);
        await Screen.TapCommand.ExecuteAsync(null);
        await tapping;
        Assert.Equal(("Stukam", false, "Przejrzyj rytm i kliknij „Stukam”."), (Screen.TapText, Screen.IsRecording, Screen.Message));

        // Wyjście i nowy rytm też przerywają, a spóźniony koniec niczego już nie zmienia
        tapping = await Start();
        var rhythm = Screen.Tapping;
        Screen.NextCommand.Execute(null);
        await tapping;
        Assert.NotSame(rhythm, Screen.Tapping);
        Assert.Equal((false, false, "Stukam"), (Screen.IsRecording, Screen.IsFinished, Screen.TapText));
        tapping = await Start();
        Screen.ShowGalleryCommand.Execute(null);
        await tapping;
        Assert.False(Screen.IsRecording);
        Assert.Empty(Results);

        async Task<Task> Start()
        {
            var count = _browser.Recordings;
            var task = Screen.TapCommand.ExecuteAsync(null);
            while (_browser.Recordings == count)
            {
                await Task.Delay(5);
            }

            return task;
        }
    }

    // ---- Sposoby ----

    [Fact]
    public async Task Rhythm_by_ear_is_shown_at_the_end()
    {
        OpenEasy("ze słuchu");
        Assert.Equal((false, "▶  Posłuchaj", "Posłuchaj rytmu i go powtórz. Nuty zobaczysz na końcu."), (Screen.AreNotesShown, Screen.PlayButtonText, Screen.Message));
        await Tap(Onsets);
        Assert.True(Screen.IsFinished && Screen.AreNotesShown);
    }

    [Fact]
    public async Task Rhythm_from_memory_disappears_when_tapping()
    {
        OpenEasy("z pamięci");
        Assert.Equal((true, "Naucz się rytmu na pamięć. Gdy zaczniesz stukać, nuty znikną."), (Screen.AreNotesShown, Screen.Message));
        var shown = new List<bool>();
        Screen.PropertyChanged += (_, change) => shown.AddRange(change.PropertyName == nameof(Screen.IsRecording) ? new[] { Screen.AreNotesShown } : Array.Empty<bool>());
        await Tap(Onsets);
        Assert.Equal(new[] { false, true }, shown);
        Assert.True(Screen.AreNotesShown);
    }

    [Fact]
    public async Task Two_hands_have_two_keys_and_two_pads()
    {
        Screen.SelectedLevel = Ask.Class(6);
        _student.Choose("na dwie ręce");
        Assert.Equal((true, "Prawa ręka (klawisz J)", 2), (Screen.HasTwoHands, Screen.RightPadText, Screen.Rows!.Count));
        Assert.Equal(("Górny rytm stuka prawa ręka, a dolny lewa.", 2), (Screen.Message, Screen.BarCounts.Count));
        Screen.GetPadMiddle = () => 600;
        var onsets = Screen.Tapping!.GetOnsets(Screen.Tempo);

        // Prawa ręka w pole, a lewa na klawiaturze
        _browser.Lines = Taps.Format(onsets[0].Select(time => (time, "@601")).Concat(onsets[1].Select(time => (time, "KeyF"))));
        await Screen.TapCommand.ExecuteAsync(null);
        Assert.StartsWith("Brawo!", Screen.Message);

        _browser.Lines = Taps.Format(onsets[0].Select(time => (time, "KeyF")).Concat(onsets[1].Select(time => (time, "@599"))));
        await Screen.TapCommand.ExecuteAsync(null);
        Assert.DoesNotContain("Brawo", Screen.Message);

        // Jedną ręką można stukać każdym klawiszem
        _student.Choose("z nut");
        Assert.Equal((false, "Stukaj tutaj albo spacją"), (Screen.HasTwoHands, Screen.RightPadText));
        _browser.Lines = Taps.Format(Onsets.Select((time, index) => (time, index % 2 == 0 ? "KeyF" : "@1")));
        await Screen.TapCommand.ExecuteAsync(null);
        Assert.StartsWith("Brawo!", Screen.Message);
    }

    [Fact]
    public void Number_of_bars_depends_on_the_way()
    {
        Screen.SelectedLevel = Ask.Class(6);
        Assert.Equal((4, 3), (Screen.SelectedBarCount, Screen.BarCounts.Count));
        _student.Choose("ze słuchu");
        Assert.Equal((2, 2), (Screen.SelectedBarCount, Screen.BarCounts.Count));
        _student.Choose("z pamięci");
        Assert.Equal((4, 3), (Screen.SelectedBarCount, Screen.BarCounts.Count));
        _student.Choose("na dwie ręce");
        Assert.Equal((4, 2), (Screen.SelectedBarCount, Screen.BarCounts.Count));
    }

    [Fact]
    public void Enter_starts_and_pads_light_up()
    {
        _browser.IsHeld = true;
        Screen.ShowTap(TapHand.Right, isDown: true);
        Assert.False(Screen.IsRightDown);
        Screen.Confirm();
        Assert.True(Screen.IsRecording);
        Screen.ShowTap(TapHand.Left, isDown: true);
        Assert.Equal((true, false), (Screen.IsRightDown, Screen.IsLeftDown));
        Screen.ShowTap(TapHand.Left, isDown: false);
        Assert.False(Screen.IsRightDown);
        Screen.StopPlayback();
        Screen.SelectedLevel = Ask.Class(6);
        _student.Choose("na dwie ręce");
        Screen.Confirm();
        Screen.ShowTap(TapHand.Left, isDown: true);
        Assert.Equal((false, true), (Screen.IsRightDown, Screen.IsLeftDown));
        Screen.StopPlayback();
        Assert.False(Screen.IsLeftDown);
    }

    // ---- Opóźnienie dźwięku ----

    [Fact]
    public async Task Sound_delay_is_measured_and_remembered()
    {
        OpenEasy();
        _browser.Tap(TapCalibration.CreateScore().Select(tone => tone.Start + 0.3));
        await Screen.MatchSoundCommand.ExecuteAsync(null);
        Assert.Equal(("Gotowe! Dźwięk jest dopasowany. Możesz stukać rytm.", MascotMood.Happy, 10d), (Screen.Message, Screen.Mood, _browser.Seconds));
        Assert.Equal((false, false), (Screen.IsFinished, Screen.IsRecording));

        // Uczeń słyszy wszystko o 0,3 sekundy później, więc i stuka później
        await Tap(Onsets.Select(time => time + 0.3));
        Assert.StartsWith("Brawo!", Screen.Message);
        Assert.Equal((string.Empty, 24.7), (Screen.Comment, Math.Round(_browser.Seconds, 3)));

        // Zostaje po ponownym uruchomieniu
        var again = new Student(4, DictationKind.Tapping);
        _browser.Tap(again.Screen.Tapping!.GetOnsets(again.Screen.Tempo)[0].Select(time => time + 0.3));
        await again.Screen.TapCommand.ExecuteAsync(null);
        Assert.StartsWith("Brawo!", again.Screen.Message);
    }

    [Fact]
    public async Task Uneven_taps_do_not_change_the_delay()
    {
        OpenEasy();
        _browser.Tap(TapCalibration.CreateScore().Take(4).Select(tone => tone.Start));
        await Screen.MatchSoundCommand.ExecuteAsync(null);
        Assert.Equal("Uderzenia były nierówne albo było ich za mało. Kliknij „Dopasuj dźwięk” jeszcze raz.", Screen.Message);
        await Tap(Onsets);
        Assert.StartsWith("Brawo!", Screen.Message);
        Assert.Equal(string.Empty, Screen.Comment);
    }

    [Fact]
    public void Too_small_own_range_is_explained()
    {
        Screen.SelectedLevel = Ask.Own(6, own =>
        {
            own.Metres = new List<string> { "3/8" };
            own.Rhythms = new List<string> { "4." };
        });
        _student.Choose("na dwie ręce");
        Assert.Equal((DictationViewModel.NoMaterial, false), (Screen.Message, Screen.CanTap));
        Screen.Confirm();
        Assert.False(Screen.IsRecording);
    }
}
