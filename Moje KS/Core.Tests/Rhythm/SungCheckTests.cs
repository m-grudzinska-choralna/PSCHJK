using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Rhythm;

/// <summary>Ocena śpiewu: oktawa, opóźnienie i drobne wahania głosu nie są błędem, a zły dźwięk nim jest.</summary>
[DisplayName("18b. Śpiew do mikrofonu: ocena")]
public sealed class SungCheckTests
{
    // „Wlazł kotek na płotek”, a na końcu dźwięk połączony łukiem przez dwie nuty
    private static readonly int[] Keys = { 67, 64, 64, 65, 62, 62, 60, 64, 67 };
    private static readonly double[] Lengths = { 0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 0.25, 0.25, 1 };

    private static IReadOnlyList<SungNote> CreateNotes(double tempo = 60) => Keys
        .Select((key, index) => new SungNote((4 + Lengths.Take(index).Sum()) * 60 / tempo, Lengths[index] * 60 / tempo, key))
        .ToList();

    private static string Draw(SungCheck check) => string.Concat(check.Marks.Select(mark => mark switch
    {
        SungMark.Good => '+',
        SungMark.Low => '<',
        SungMark.High => '>',
        _ => '.'
    }));

    private static SungCheck Check(Func<int, SungNote, double?> getKey, double delay = 0.1, double tempo = 60)
    {
        var notes = CreateNotes(tempo);
        return SungCheck.Create(notes, Microphone.Sing(notes, getKey, delay));
    }

    [Theory]
    [InlineData(-0.15)]
    [InlineData(0)]
    [InlineData(0.1)]
    [InlineData(0.35)]
    [InlineData(0.55)]
    public void Late_or_early_voice_in_any_octave_is_good(double delay)
    {
        foreach (var octaves in new[] { -12, 0, 12 })
        {
            foreach (var tempo in new[] { 60, 100 })
            {
                var check = Check((_, note) => note.Key + octaves, delay, tempo);
                Assert.Equal(("+++++++++", 0, true, false, 9), (Draw(check), check.Shift, check.IsPerfect, check.IsSilent, check.Good));
            }
        }
    }

    // Ćwierć tonu w obie strony to jeszcze czysty dźwięk, a prawie półton już nie
    [Theory]
    [InlineData(0.5, '+')]
    [InlineData(-0.5, '+')]
    [InlineData(0.7, '>')]
    [InlineData(-0.7, '<')]
    [InlineData(5, '>')]
    [InlineData(-5, '<')]
    public void One_wrong_sound_is_shown(double change, char mark)
    {
        var check = Check((index, note) => note.Key + (index == 3 ? change : 0));
        Assert.Equal($"+++{mark}+++++", Draw(check));
        Assert.Equal((mark == '+', mark == '+' ? 9 : 8), (check.IsPerfect, check.Good));
    }

    [Fact]
    public void Missing_sound_is_not_a_wrong_one()
    {
        var check = Check((index, note) => index == 4 ? null : note.Key);
        Assert.Equal(("++++.++++", 0), (Draw(check), check.Shift));
        Assert.False(check.IsPerfect || check.IsSilent);

        // Trzy dźwięki z dziewięciu to już śpiew, a dwa mogą być pulsem z głośnika
        Assert.Equal((false, true), (Check((index, note) => index is 0 or 3 or 8 ? note.Key : null).IsSilent, Check((index, note) => index is 0 or 8 ? note.Key : null).IsSilent));
        Assert.Equal((true, "........."), (Check((_, _) => null).IsSilent, Draw(Check((_, _) => null))));
    }

    // Ktoś, kto zaczął od złego dźwięku, ale dalej śpiewa dobrze, ma dostać jedną radę, a nie dziewięć błędów
    [Theory]
    [InlineData(-2)]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(-5)]
    public void Whole_melody_in_another_key_is_recognized(int shift)
    {
        var check = Check((_, note) => note.Key + shift);
        Assert.Equal(("+++++++++", shift, false), (Draw(check), check.Shift, check.IsPerfect));
        var mistaken = Check((index, note) => note.Key + shift + (index == 5 ? 2 : 0));
        Assert.Equal(("+++++>+++", shift), (Draw(mistaken), mistaken.Shift));
    }

    [Fact]
    public void A_few_mistakes_do_not_change_the_key()
    {
        // Trzy z dziewięciu za wysoko o cały ton
        var check = Check((index, note) => note.Key + (index is 0 or 1 or 2 ? 2 : 0));
        Assert.Equal((">>>++++++", 0), (Draw(check), check.Shift));

        // Nawet pierwsza połowa melodii to za mało
        check = Check((index, note) => note.Key + (index < 5 ? 2 : 0));
        Assert.Equal((">>>>>++++", 0), (Draw(check), check.Shift));
    }

    [Fact]
    public void Pupil_may_look_for_the_sound()
    {
        // Ostatnia nuta przez pierwsze pół sekundy jest za nisko, a potem już dobra
        var notes = CreateNotes();
        var voice = Microphone.Sing(notes, (_, note) => note.Key).Select(pitch => pitch.Time - 0.1 - notes[^1].Start is >= 0 and < 0.5 ? pitch with { Key = pitch.Key - 2 } : pitch);
        Assert.Equal("+++++++++", Draw(SungCheck.Create(notes, voice.ToList())));
    }

    [Fact]
    public void Voice_may_slide_and_shake()
    {
        var notes = CreateNotes();
        var voice = Microphone.Sing(notes, (_, note) => note.Key, delay: 0)
            .Select(pitch =>
            {
                // Wejście od dołu w pierwszej ósmej sekundy, a potem wibrato
                var since = pitch.Time - notes.Last(note => note.Start <= pitch.Time + 0.001).Start;
                return pitch with { Key = pitch.Key + (since < 0.06 ? -2 + since / 0.03 : 0.4 * Math.Sin(pitch.Time * 35)) };
            })
            .ToList();
        Assert.Equal("+++++++++", Draw(SungCheck.Create(notes, voice)));
    }

    [Fact]
    public void Quiet_sounds_and_single_mistakes_of_the_microphone_do_not_count()
    {
        var notes = CreateNotes();
        var voice = Microphone.Sing(notes, (index, note) => index == 2 ? null : note.Key).ToList();

        // W przerwie słychać z głośnika cichy puls, a co piąty pomiar jest zły
        var pulse = Microphone.Sing(notes.Skip(2).Take(1), (_, _) => 84).Select(pitch => pitch with { Loudness = 0.005 });
        var noisy = voice.Select((pitch, index) => index % 5 == 0 ? pitch with { Key = pitch.Key + 7 } : pitch).Concat(pulse).OrderBy(pitch => pitch.Time).ToList();
        Assert.Equal("++.++++++", Draw(SungCheck.Create(notes, noisy)));
    }

    [Fact]
    public void Repeated_sound_does_not_confuse_the_delay()
    {
        var notes = Enumerable.Range(0, 4).Select(index => new SungNote(4 + index * 0.5, 0.5, 67)).ToList();

        // Krótkie dźwięki pasują do wielu opóźnień
        foreach (var (delay, length) in new[] { (0.1, 0.35), (0.32, 0.14) })
        {
            var voice = Microphone.Sing(notes, (_, note) => note.Key, delay).Where(pitch => (pitch.Time - delay + 0.001) % 0.5 < length).ToList();
            Assert.Equal("++++", Draw(SungCheck.Create(notes, voice)));
        }
    }

    // Mikrofon nie rozdziela dobrze bardzo krótkich nut, więc przy nich wystarcza sąsiedni dźwięk
    [Fact]
    public void Very_short_notes_are_judged_gently()
    {
        var slow = Check((index, note) => note.Key + (index == 6 ? 1 : 0), tempo: 60);
        var fast = Check((index, note) => note.Key + (index == 6 ? 1 : 0), tempo: 100);
        Assert.Equal(("++++++>++", "+++++++++"), (Draw(slow), Draw(fast)));
        Assert.Equal("++++++>++", Draw(Check((index, note) => note.Key + (index == 6 ? 2 : 0), tempo: 100)));
    }

    // ---- Melodia ----

    // Czas w ćwierćnutach: dwa takty odliczania, a nuty pod łukiem to jeden dźwięk
    [Theory]
    [InlineData("4/4", "4 8 8 2 | p4 4 4 4~ | 1", "8 9 9.5 10 13 14 15", 20)]
    [InlineData("2/4", "4 | 8 8 4 | 4", "3 4 4.5 5 6", 7)]
    [InlineData("6/8", "4 8 8 8 8 | 4. 4.~ | 2.", "6 7 7.5 8 8.5 9 10.5", 15)]
    public void Notes_start_after_the_count_in(string metre, string text, string starts, double end)
    {
        var melody = Score.CreateDictation(metre, text, isRhythmOnly: false);
        var task = new SingingTask(melody, melody, SingingTask.FromNotes);
        foreach (var tempo in new[] { 60, 90 })
        {
            var notes = task.CreateNotes(tempo);
            Assert.Equal(starts, string.Join(" ", notes.Select(note => FormattableString.Invariant($"{Math.Round(note.Start * tempo / 60, 3)}"))));
            Assert.Equal(end, (notes[^1].Start + notes[^1].Seconds) * tempo / 60, 3);
            Assert.Equal(end, DictationPlayback.GetSeconds(melody, tempo) * tempo / 60, 3);
            Assert.All(notes, note => Assert.Equal(melody.Bars[^1][^1].Note.MidiKey, note.Key));
        }
    }

    [Fact]
    public void Marks_are_shown_in_the_notes()
    {
        var melody = Score.CreateDictation("4/4", "p4 4 4 4 | 4 4 4 4~ | 1", isRhythmOnly: false);
        var marks = new[] { SungMark.Good, SungMark.Low, SungMark.High, SungMark.Missed, SungMark.Good, SungMark.Good, SungMark.Low };
        var notes = SingingTask.CreateRow(melody, note => note.LetterName, new SungCheck(marks, 0)).Bars.SelectMany(bar => bar.Notes).ToList();
        Assert.Equal(" h ↑ ↓ × h h ↑ ↑".Replace(" ", "|"), string.Concat(notes.Skip(1).Select(note => $"|{note.Caption}")));
        Assert.Equal((" ", null), (notes[0].Caption, notes[0].Color));
        Assert.Equal("+---++--", string.Concat(notes.Skip(1).Select(note => note.Color == "#1F7A3D" ? '+' : note.Color == EarSheet.Wrong ? '-' : '?')));

        // Bez mikrofonu nuty są zwykłe, a przed wzorem nie mają też nazw
        Assert.All(SingingTask.CreateRow(melody, getName: null).Bars.SelectMany(bar => bar.Notes), note => Assert.Equal((" ", null), (note.Caption, note.Color)));
    }

    // ---- Mikrofon ----

    [Fact]
    public async Task Browser_lines_become_pitches()
    {
        using var browser = new Microphone { Lines = "8.1000 60.25 0.1200\n8.1200 59.90 0.0500" };
        Assert.Equal(new VoicePitch[] { new(8.1, 60.25, 0.12), new(8.12, 59.9, 0.05) }, await Record());
        Assert.Equal((true, 3d), (browser.IsPrepared, browser.Seconds));
        browser.Lines = string.Empty;
        Assert.Empty(await Record());
        foreach (var (line, failure) in new (string?, VoiceFailure)[]
            { ("refused", VoiceFailure.Refused), ("missing", VoiceFailure.Missing), ("failed", VoiceFailure.Failed), (null, VoiceFailure.Failed) })
        {
            browser.Lines = line;
            Assert.Equal(failure, (await Assert.ThrowsAsync<VoiceRecorderException>(Record)).Failure);
        }

        static Task<IReadOnlyList<VoicePitch>> Record() =>
            VoiceRecorder.RecordAsync(new[] { new NoteSound.ScoreTone(0, 71, 0.1) }, 3, CancellationToken.None);
    }
}
