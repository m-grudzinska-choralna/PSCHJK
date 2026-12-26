using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Rhythm;

/// <summary>Ocena uderzeń: stałe przesunięcie nie jest błędem, a każda nuta ma być w swoim miejscu względem pulsu.</summary>
[DisplayName("17. Wystukaj rytm: ocena uderzeń")]
public sealed class TapCheckTests
{
    private const double Tempo = 80;

    private static IReadOnlyList<double> GetOnsets(string metre, string text, double tempo = Tempo) =>
        new TapTask(Score.CreateDictation(metre, text), TapTask.FromNotes).GetOnsets(tempo)[0];

    private static TapCheck Check(IReadOnlyList<double> onsets, IEnumerable<double> taps) =>
        TapCheck.Create(new[] { onsets }, new[] { (IReadOnlyList<double>)taps.ToList() });

    private static string Draw(TapCheck check) => string.Concat(check.Marks[0].Select(mark => mark switch
    {
        TapMark.Good => '+',
        TapMark.Early => '<',
        TapMark.Late => '>',
        _ => '.'
    }));

    [Theory]
    [InlineData("4/4", "4 8 8 2 | 16 16 16 16 8. 16 4 4 | 1")]
    [InlineData("3/4", "8t 8t 8t 8 8 4 | 2.")]
    [InlineData("6/8", "4 8 8 8 8 | 4. 4")]
    [InlineData("2/4", "4 | 8 8 4 | 4")]
    public void Exact_taps_are_all_good(string metre, string text)
    {
        var onsets = GetOnsets(metre, text);
        foreach (var shift in new[] { -0.2, -0.05, 0, 0.05, 0.2 })
        {
            var check = Check(onsets, onsets.Select(time => time + shift));
            Assert.True(check.IsPerfect, $"{shift}: {Draw(check)}");
            Assert.Equal(shift, check.Shift, 2);
            Assert.Equal((0d, 0), (check.Drift, check.Extra));
            Assert.Equal((shift > 0.1, shift < -0.1, false, false), (check.IsAllLate, check.IsAllEarly, check.IsHurrying, check.IsSlowing));
        }
    }

    // Tak równo gra zwykły uczeń: odchylenia do 40 ms w obie strony
    [Fact]
    public void Small_unevenness_is_allowed()
    {
        var random = new Random(3);
        var onsets = GetOnsets("4/4", "4 8 8 2 | 16 16 16 16 8. 16 4 4 | 8 8 4 2 | 1");
        for (var attempt = 0; attempt < 50; attempt++)
        {
            var check = Check(onsets, onsets.Select(time => time + 0.03 + (random.NextDouble() - 0.5) * 0.08));
            Assert.True(check.IsPerfect && !check.IsHurrying && !check.IsSlowing, Draw(check));
        }
    }

    [Theory]
    [InlineData(-0.14, "++<++++")]
    [InlineData(0.14, "++>++++")]
    [InlineData(-0.2, "++<++++")]
    [InlineData(0.2, "++>++++")]
    [InlineData(-0.11, "+++++++")]
    [InlineData(0.11, "+++++++")]
    public void One_uneven_note_is_marked(double change, string marks)
    {
        var onsets = GetOnsets("4/4", "4 4 4 4 | 4 4 2");
        Assert.Equal(marks, Draw(Check(onsets, onsets.Select((time, index) => index == 2 ? time + change : time))));
    }

    [Fact]
    public void Missing_and_extra_taps_are_counted()
    {
        var onsets = GetOnsets("4/4", "4 4 4 4 | 4 4 2");
        var missing = Check(onsets, onsets.Where((_, index) => index != 3));
        Assert.Equal(("+++.+++", 0, 6, 7, 7), (Draw(missing), missing.Extra, missing.Good, missing.Notes, missing.Total));

        // Uderzenie w połowie drogi między ćwierćnutami i drugie zaraz po dobrym
        var extra = Check(onsets, onsets.Append(onsets[1] + 0.375).Append(onsets[5] + 0.2));
        Assert.Equal(("+++++++", 2, 7, 7, 9, false), (Draw(extra), extra.Extra, extra.Good, extra.Notes, extra.Total, extra.IsPerfect));

        Assert.Equal("......." , Draw(Check(onsets, Array.Empty<double>())));
        Assert.Equal(1, Check(onsets, onsets.Append(onsets[^1] + 0.6)).Extra);
    }

    // Dwa uderzenia blisko nuty: liczy się bliższe, niezależnie od kolejności
    [Theory]
    [InlineData(-0.15, 0.01)]
    [InlineData(0.01, 0.15)]
    public void Nearer_of_two_taps_counts(double first, double second)
    {
        var onsets = GetOnsets("4/4", "4 4 4 4 | 1");
        var check = Check(onsets, onsets.Where((_, index) => index != 2).Append(onsets[2] + first).Append(onsets[2] + second));
        Assert.Equal(("+++++", 1), (Draw(check), check.Extra));
    }

    [Theory]
    [InlineData("4/4", "4 4 4 4 | 1")]
    [InlineData("6/8", "8 8 8 4. | 2.")]
    public void Tapping_along_with_the_count_in_is_not_a_mistake(string metre, string text)
    {
        var onsets = GetOnsets(metre, text);
        var beat = Score.GetMetre(metre).Beat * DictationPlayback.GetUnit(Tempo);
        var check = Check(onsets, Enumerable.Range(1, 4).Select(index => onsets[0] - index * beat).Concat(onsets));
        Assert.True(check.IsPerfect, $"{Draw(check)} {check.Extra}");
    }

    // Rytmy, które dzieci mylą, muszą się różnić także wtedy, gdy wszystko jest trochę przesunięte
    [Theory]
    [InlineData("8. 16 8. 16 2 | 1", "8 8 8 8 2 | 1")]
    [InlineData("8 8 8 8 2 | 1", "8. 16 8. 16 2 | 1")]
    [InlineData("8 16 16 4 2 | 1", "8t 8t 8t 4 2 | 1")]
    [InlineData("16 16 8 4 2 | 1", "8 16 16 4 2 | 1")]
    [InlineData("8 4 8 2 | 1", "4 8 8 2 | 1")]
    [InlineData("4. 8 2 | 1", "4 4 2 | 1")]
    public void Similar_rhythms_are_told_apart(string expected, string played)
    {
        var onsets = GetOnsets("4/4", expected);
        foreach (var shift in new[] { -0.08, 0, 0.08 })
        {
            var check = Check(onsets, GetOnsets("4/4", played).Select(time => time + shift));
            Assert.False(check.IsPerfect, $"{shift}: {Draw(check)}");
            Assert.Equal(TapMark.Good, check.Marks[0][^1]);
        }
    }

    [Theory]
    [InlineData(0.9)]
    [InlineData(1.1)]
    public void Wrong_tempo_is_noticed(double change)
    {
        var onsets = GetOnsets("4/4", "4 4 4 4 | 4 4 4 4 | 4 4 2 | 1");
        var check = Check(onsets, onsets.Select(time => onsets[0] + (time - onsets[0]) * change));
        Assert.Equal((change < 1, change > 1), (check.IsHurrying, check.IsSlowing));
        Assert.Equal(change - 1, check.Drift, 1);

        // Początek jest jeszcze dobry, a potem uczeń rozchodzi się z pulsem
        Assert.Equal(TapMark.Good, check.Marks[0][0]);
        Assert.Equal(change < 1 ? TapMark.Early : TapMark.Late, check.Marks[0][^1]);
    }

    [Fact]
    public void A_few_stray_taps_give_no_advice()
    {
        var onsets = GetOnsets("4/4", "4 4 4 4 | 4 4 4 4 | 1");
        var check = Check(onsets, onsets.Take(3).Select(time => time + 0.2));
        Assert.Equal((0.2, false), (Math.Round(check.Shift, 2), check.IsAllLate));
    }

    [Fact]
    public void Each_hand_has_its_own_notes()
    {
        var right = GetOnsets("4/4", "4 8 8 4 4 | 1");
        var left = GetOnsets("4/4", "2 2 | 2 2");
        var check = TapCheck.Create(new[] { right, left }, new[] { right.Select(time => time + 0.1).ToList(), (IReadOnlyList<double>)left.Skip(1).Select(time => time + 0.1).ToList() });
        Assert.All(check.Marks[0], mark => Assert.Equal(TapMark.Good, mark));
        Assert.Equal(new[] { TapMark.Missed, TapMark.Good, TapMark.Good, TapMark.Good }, check.Marks[1]);
        Assert.Equal((9, 10), (check.Good, check.Total));

        // Zamienione ręce
        Assert.False(TapCheck.Create(new[] { right, left }, new[] { left, right }).IsPerfect);
    }

    // ---- Uderzenia z przeglądarki ----

    [Fact]
    public async Task Browser_lines_become_taps()
    {
        using var browser = new Taps { Lines = "1.5000 KeyF\n0.2500 @312.5\n2.0000 Space" };
        var score = new[] { new NoteSound.ScoreTone(0, 71, 0.1) };
        var taps = await TapRecorder.RecordAsync(score, 3, CancellationToken.None);
        Assert.Equal(new Tap[] { new(0.25, 312.5, null), new(1.5, null, "KeyF"), new(2, null, "Space") }, taps);
        Assert.Equal((true, 3d), (browser.IsPrepared, browser.Seconds));
        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(browser.Wav!, 0, 4));

        browser.Lines = string.Empty;
        Assert.Empty(await TapRecorder.RecordAsync(score, 3, CancellationToken.None));
        browser.Lines = null;
        await Assert.ThrowsAsync<TapRecorderException>(() => TapRecorder.RecordAsync(score, 3, CancellationToken.None));
    }

    [Theory]
    [InlineData("KeyF", TapHand.Left)]
    [InlineData("KeyA", TapHand.Left)]
    [InlineData("Digit3", TapHand.Left)]
    [InlineData("ArrowLeft", TapHand.Left)]
    [InlineData("KeyJ", TapHand.Right)]
    [InlineData("KeyH", TapHand.Right)]
    [InlineData("Space", TapHand.Right)]
    [InlineData("Digit8", TapHand.Right)]
    public void Keyboard_is_split_between_hands(string key, TapHand hand) => Assert.Equal(hand, new Tap(1, null, key).GetHand(500));

    [Fact]
    public void Clicks_are_split_at_the_border_of_pads()
    {
        Assert.Equal(TapHand.Left, new Tap(1, 499, null).GetHand(500));
        Assert.Equal(TapHand.Right, new Tap(1, 500, null).GetHand(500));
    }

    // ---- Dopasowanie dźwięku ----

    [Fact]
    public void Delay_is_found_from_even_taps()
    {
        var clicks = TapCalibration.CreateScore().Select(tone => tone.Start).ToList();
        Assert.Equal(TapCalibration.Seconds, clicks.Count, 3);
        foreach (var delay in new[] { -0.03, 0.02, 0.25, 0.4, 0.6 })
        {
            Assert.Equal(delay, TapCalibration.FindDelay(clicks.Select((time, index) => time + delay + (index % 2 == 0 ? 0.02 : -0.02)))!.Value, 1);
        }

        // Początek jeszcze nierówny, jedno uderzenie zgubione i jedno podwójne
        var taps = clicks.Select((time, index) => time + (index < 3 ? 0.4 : 0.1)).Where((_, index) => index != 5).Append(clicks[7] + 0.3);
        Assert.Equal(0.1, TapCalibration.FindDelay(taps)!.Value, 3);
        Assert.Null(TapCalibration.FindDelay(clicks.Take(6)));
        Assert.Null(TapCalibration.FindDelay(clicks.Select((time, index) => time + index % 4 * 0.12)));
    }
}
