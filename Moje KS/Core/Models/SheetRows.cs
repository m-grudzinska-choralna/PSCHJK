using System.Collections.Generic;

namespace KsztalcenieSluchu.Models;

public abstract record SheetRow;

/// <summary>Wiersz tekstu; wysokość jest podana w odstępach między liniami pięciolinii. Pusty tekst to odstęp.</summary>
public sealed record SheetTextRow(string Text, double Size) : SheetRow;

/// <summary>Pięciolinia z kluczami (każdy ze znakami przykluczowymi) i nutami.</summary>
/// <param name="Semitones">Indeksy nut, od których do następnej nuty prowadzi dziubek półtonowy.</param>
/// <param name="Brackets">Indeksy pierwszej i ostatniej nuty pod klamrą tetrachordu.</param>
public sealed record SheetStaffRow(
    Tonality Tonality,
    IReadOnlyList<bool> BassClefs,
    IReadOnlyList<MusicNote> Notes,
    IReadOnlyList<int> Semitones,
    IReadOnlyList<(int First, int Last)> Brackets) : SheetRow;

/// <summary>Takty rysowane jeden za drugim; za długi system jest dzielony na kreskach taktowych, a klucz się powtarza.</summary>
public sealed record SheetBarsRow(Tonality Tonality, IReadOnlyList<SheetBar> Bars) : SheetRow;

/// <param name="StartsClef">Przed taktem stoi klucz, nawet jeśli nie zaczyna on linii.</param>
public sealed record SheetBar(bool Bass, IReadOnlyList<SheetNote> Notes, bool StartsClef, SheetBarLine EndLine);

public enum SheetBarLine
{
    None,
    Single,
    Final
}

/// <param name="Caption">Podpis zamiast nazwy nuty; pusty oznacza brak podpisu.</param>
/// <param name="IsVisible">Ukryta nuta zostawia puste miejsce, a jej podpis jest nadal widoczny.</param>
/// <param name="IsHighlighted">Nuta narysowana na czerwono, np. spoza zakresu.</param>
public sealed record SheetNote(MusicNote Note, string? Caption = null, bool IsVisible = true, bool IsHighlighted = false);
