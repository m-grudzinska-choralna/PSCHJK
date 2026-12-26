using System;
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
/// <param name="Metre">Metrum taktów wypełnionych według wartości rytmicznych. Bez niego wszystkie nuty mają jednakowe odstępy.</param>
/// <param name="IsRhythmOnly">Sam rytm na jednej linii, bez klucza. Nuty muszą leżeć na środkowej linii.</param>
public sealed record SheetBarsRow(Tonality Tonality, IReadOnlyList<SheetBar> Bars, Metre? Metre = null, bool IsRhythmOnly = false) : SheetRow
{
    /// <summary>Tworzy z następnym wierszem dwugłos: takty obu głosów stoją jeden pod drugim. Tylko w taktach z metrum.</summary>
    public bool IsJoinedToNext { get; init; }

    /// <summary>
    /// Nuty, na które zwarty arkusz zostawia miejsce, zanim się pojawią: najniższa i najwyższa z zakresu. Jest wtedy też miejsce
    /// na podpisy, a nie ma go na numery taktów. Dzięki temu nic się nie przesuwa podczas pisania.
    /// </summary>
    public IReadOnlyList<MusicNote> ReservedNotes { get; init; } = Array.Empty<MusicNote>();

    /// <summary>Uczeń może wpisać triolę, więc zwarty arkusz zostawia miejsce na jej cyfrę.</summary>
    public bool ReservesTriplets { get; init; }
}

/// <summary>Krótki przykład nutowy, w którym widać jeden znak.</summary>
/// <param name="Code">Kod z <see cref="MusicSign"/>.</param>
/// <param name="Caption">Podpis pod przykładem; pusty przed odpowiedzią.</param>
public sealed record SheetSignRow(string Code, string Caption = "") : SheetRow;

/// <summary>Akordy w całych nutach na dwóch pięcioliniach: bas w kluczu basowym, a wyższe głosy w wiolinowym.</summary>
public sealed record SheetChordsRow(Tonality Tonality, IReadOnlyList<SheetChord> Chords) : SheetRow;

/// <param name="Upper">Głosy górnej pięciolinii, od najniższego.</param>
/// <param name="Caption">Oznaczenie funkcji, np. „°T” albo „D7”, pod akordem.</param>
public sealed record SheetChord(MusicNote Bass, IReadOnlyList<MusicNote> Upper, string Caption);

/// <summary>
/// Pięciolinia z miejscami o stałej szerokości. W każdym stoi nuta albo kilka nut jedna nad drugą, więc wpisywanie nut i znaków
/// niczego nie przesuwa.
/// </summary>
/// <param name="Range">Najniższa i najwyższa nuta, na którą zostaje miejsce. Zależy od nich wysokość pięciolinii.</param>
public sealed record SheetSlotsRow(Tonality Tonality, bool Bass, IReadOnlyList<SheetSlot> Slots, (int From, int To) Range) : SheetRow
{
    /// <summary>Kolor znaków przykluczowych; null to czarny.</summary>
    public string? KeySignColor { get; init; }

    /// <summary>
    /// Za kluczem jest miejsce na tyle znaków, choćby stało ich mniej: uczeń dopiero je dopisze albo następne pytanie ma inną tonację.
    /// </summary>
    public int KeySignSpace { get; init; }

    /// <summary>Metrum za znakami przykluczowymi; null, gdy zapis nie jest podzielony na takty.</summary>
    public Metre? Metre { get; init; }

    /// <summary>Pod pięciolinią jest miejsce na podpisy.</summary>
    public bool HasCaptions { get; init; } = true;

    /// <summary>Miejsce w systemie z dwiema pięcioliniami. Zaraz za górną musi być dolna.</summary>
    public SheetGrandStaff Staff { get; init; }
}

public enum SheetGrandStaff
{
    None,
    Upper,
    Lower
}

/// <param name="Notes">Od najniższej.</param>
/// <param name="Width">Szerokość w odstępach między liniami; główki stoją na środku.</param>
/// <param name="Caption">Podpis pod miejscem, np. „T” albo „e¹”.</param>
public sealed record SheetSlot(IReadOnlyList<SheetNote> Notes, double Width, string Caption = "")
{
    /// <summary>Numer miejsca, w którym można stawiać nuty.</summary>
    public int? Index { get; init; }

    /// <summary>Kolor tła, np. „#FFF4D1”.</summary>
    public string? Background { get; init; }

    /// <summary>Kolor podpisu; null to czarny.</summary>
    public string? CaptionColor { get; init; }

    /// <summary>Szerokość, pod której środkiem stoi podpis, gdy obejmuje on też następne miejsca. Null oznacza samo to miejsce.</summary>
    public double? CaptionWidth { get; init; }

    /// <summary>Wartość nuty, najkrótsza to ćwierćnuta. Akordy i nuty bez rytmu są całe.</summary>
    public int Duration { get; init; } = RhythmicValue.Whole;

    public SheetBarLine EndLine { get; init; }
}

/// <param name="StartsClef">Przed taktem stoi klucz, nawet jeśli nie zaczyna on linii.</param>
public sealed record SheetBar(bool Bass, IReadOnlyList<SheetNote> Notes, bool StartsClef, SheetBarLine EndLine)
{
    /// <summary>Miejsce taktu, do którego można wpisywać nuty.</summary>
    public int? Index { get; init; }

    /// <summary>Numer pokazany nad taktem; przedtakt go nie ma.</summary>
    public int? Number { get; init; }

    /// <summary>Wolne miejsce na nuty, których jeszcze brakuje w takcie, w odstępach między liniami.</summary>
    public double FreeSpace { get; init; }

    /// <summary>Najmniejsza szerokość taktu bez kreski taktowej, w odstępach między liniami.</summary>
    public double MinWidth { get; init; }

    /// <summary>Kolor tła taktu, np. „#FFF4D1”.</summary>
    public string? Background { get; init; }
}

public enum SheetBarLine
{
    None,
    Single,
    Final
}

/// <param name="Caption">Podpis zamiast nazwy nuty; pusty oznacza brak podpisu.</param>
/// <param name="IsVisible">Ukryta nuta zostawia puste miejsce, a jej podpis jest nadal widoczny.</param>
/// <param name="IsHighlighted">Nuta narysowana na czerwono, np. spoza zakresu.</param>
/// <param name="BeamsToNext">
/// Liczba belek łączących nutę z następną w grupie rytmicznej; 0 na końcu grupy. Grupa nut trioli dostaje cyfrę 3.
/// </param>
/// <param name="HookLeft">Belka, której nie ma z czym połączyć, wystaje w lewo zamiast w prawo.</param>
/// <param name="IsTiedFromPrevious">Dalszy ciąg nuty, połączony z nią łukiem.</param>
/// <param name="IsTiedToNext">Nuta trwa dalej w następnej, połączonej łukiem.</param>
/// <param name="IsWithPrevious">Nuta brzmi razem z poprzednią, niższą, i stoi nad nią (zapis harmoniczny). Tylko w taktach bez metrum.</param>
/// <param name="Index">Numer nuty w edytorze, wspólny dla wszystkich jej części połączonych łukiem.</param>
/// <param name="IsActive">Nuta zaznaczona w edytorze.</param>
/// <param name="IsRest">Pauza o wartości nuty. Tylko w taktach z metrum.</param>
/// <param name="Color">Kolor nadany w edytorze, np. „#1E88E5”; ma pierwszeństwo przed wyróżnieniem. Null to kolor domyślny.</param>
/// <param name="IsCaptionBetween">Podpis dotyczy odległości do następnej nuty, więc stoi między nimi.</param>
public sealed record SheetNote(
    MusicNote Note,
    string? Caption = null,
    bool IsVisible = true,
    bool IsHighlighted = false,
    int BeamsToNext = 0,
    bool HookLeft = false,
    bool IsTiedFromPrevious = false,
    bool IsTiedToNext = false,
    bool IsWithPrevious = false,
    int? Index = null,
    bool IsActive = false,
    string? Color = null,
    bool IsRest = false,
    bool IsCaptionBetween = false)
{
    /// <summary>Miejsce za nutą, w którym uczeń stawia kreskę taktową albo zaczyna belkę. Tylko w taktach z metrum.</summary>
    public SheetGap? Gap { get; init; }

    /// <summary>Najbliższe miejsce od pierwszej nuty taktu, w odstępach między liniami. Dzięki temu równoczesne nuty dwóch głosów stoją pod sobą.</summary>
    public double Offset { get; init; }

    /// <summary>Zamiast nuty stoi ramka na wartość, której brakuje.</summary>
    public bool IsBlank { get; init; }
}

public enum SheetGapKind
{
    Line,
    Beam
}

/// <param name="Index">Numer miejsca do kliknięcia; null, gdy nie można go już zmienić.</param>
/// <param name="IsSet">Stoi kreska. Belkę do następnej nuty podaje <see cref="SheetNote.BeamsToNext"/>.</param>
public sealed record SheetGap(int? Index, SheetGapKind Kind, bool IsSet)
{
    /// <summary>Kolor kreski, np. „#1E88E5”.</summary>
    public string? Color { get; init; }

    /// <summary>Czerwone tło po sprawdzeniu.</summary>
    public bool IsWrong { get; init; }
}
