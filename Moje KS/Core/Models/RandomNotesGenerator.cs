using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Odpowiednik KS2 „Losowe nuty” (Ekran generowanie/nuty i Arkusz.GetArkusz_generowanie_nuty).</summary>
public sealed class RandomNotesGenerator
{
    public const int MaxNoteCount = 10;

    private Ks2NoteElementGenerator? _treble;
    private Ks2NoteElementGenerator? _bass;
    private Ks2ScreenNavigator<SheetBarsRow>? _navigator;

    public Tonality Tonality { get; set; } = Tonality.CMajor;
    public int TrebleCount { get; set; } = 3;
    public int BassCount { get; set; } = 3;

    public SheetBarsRow? Current => _navigator?.Current;

    /// <summary>Zaczyna od nowa: zmiana zakresu, znaków lub wartości rytmicznych kasuje poprzednie ekrany.</summary>
    public void Reset(NoteRangeSettings settings)
    {
        _treble = CreateGenerator(settings, settings.TrebleFrom, settings.TrebleTo);
        _bass = CreateGenerator(settings, settings.BassFrom, settings.BassTo);
        _navigator = new Ks2ScreenNavigator<SheetBarsRow>(CreateScreen);
    }

    public void Next() => _navigator?.Next(showAnswers: false);

    public void Previous() => _navigator?.Previous(showAnswers: false);

    /// <summary>Dodaje nowy ekran na końcu, np. po zmianie tonacji lub liczby nut; do poprzednich nadal można wrócić.</summary>
    public void AddNew() => _navigator?.AddNew();

    private static Ks2NoteElementGenerator CreateGenerator(NoteRangeSettings settings, string from, string to)
    {
        var first = NoteRangeSettings.NoteNumber(from);
        var last = NoteRangeSettings.NoteNumber(to);
        return new Ks2NoteElementGenerator(
            Enumerable.Range(first, last - first + 1).ToList(), settings.SelectedChromaticSigns, settings.SelectedRhythmicValues);
    }

    private SheetBarsRow CreateScreen() =>
        new(Tonality, CreateBars(_treble!, TrebleCount, bass: false).Concat(CreateBars(_bass!, BassCount, bass: true)).ToList());

    private static IEnumerable<SheetBar> CreateBars(Ks2NoteElementGenerator generator, int count, bool bass) =>
        count == 0
            ? Array.Empty<SheetBar>()
            : SheetBuilder.CreateBars(
                bass, Enumerable.Range(0, count).Select(_ => new SheetNote(generator.DrawNextElement().Element)).ToList(), barLength: 1);
}
