using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <summary>Miejsce kliknięte w takcie, do którego można wpisywać nuty.</summary>
public sealed record SheetPlace(int BarIndex, int NoteNumber);

/// <summary>
/// Arkusz z tekstem, pięcioliniami i taktami według KS2 (RysunekArkusza, RysunekWierszaNutowego).
/// Położenia są liczone w odstępach między liniami pięciolinii, a wysokość arkusza wynika z jego wierszy.
/// </summary>
public sealed class SheetCanvas : Control
{
    // KS2 Parametry.GrafikaNut, UkladArkusza i Panel
    private const double GapBeforeFirst = 1;
    private const double GapAfterClef = 0.3;
    private const double GapAfterKeySigns = 2;
    private const double GapAfterAccidental = 0.3;
    private const double GapAfterNote = 2.5;
    private const double GapAfterBarLine = 2.5;
    private const double GapAboveStaff = 6;
    private const double StaffHeight = 4;
    private const double SideMargin = 10;
    private const double MinSpacing = 6;

    // Zwarty arkusz nie maleje bardziej z braku wysokości, bo można go przewinąć
    private const double MinSpacingInViewport = 8;
    private const double LineThickness = 0.09;

    // Takty wypełnione według metrum; za całą nutą i półnutą odstęp jest taki sam jak w KS2
    private const double GapBeforeMetre = 0.4;
    private const double GapAfterMetreBarLine = 1.6;
    private const double MinGapBeforeBarLine = 1.2;
    private const double GapBeforeLineEnd = 1;
    private const double GapBeforeDot = 0.25;
    private const double GapAfterDot = 0.5;
    private const double MinGapAfterFlag = 0.5;
    private const double GapBetweenCaptions = 0.4;

    private const double PointsToPixels = 96d / 72d;
    private const double TextSizeFactor = 21.3 / 33 * PointsToPixels;
    private const double SignatureSize = 1.1 * PointsToPixels;

    // Jak w KS2 skala wynika z najdłuższej gamy (ais-moll melodyczna), więc nie zmienia się między tonacjami
    private static readonly Lazy<(double Width, double Height)> ScaleReference = new(() =>
        MeasureReference(tonality => tonality.CreateScale(ScaleVariant.Melodic, octave: 3)));

    // W edytorze KS2 mierzy 13 najniższych nut
    private static readonly Lazy<(double Width, double Height)> EditorReference = new(() =>
        MeasureReference(_ => Enumerable.Repeat(new MusicNote(0), 13).ToList()));

    public static readonly StyledProperty<IReadOnlyList<SheetRow>?> RowsProperty =
        AvaloniaProperty.Register<SheetCanvas, IReadOnlyList<SheetRow>?>(nameof(Rows));

    public static readonly StyledProperty<bool> ShowNamesProperty =
        AvaloniaProperty.Register<SheetCanvas, bool>(nameof(ShowNames));

    /// <summary>Przy wyłączonych nutach zostaje na nie miejsce, a podpisy są nadal widoczne.</summary>
    public static readonly StyledProperty<bool> ShowNotesProperty =
        AvaloniaProperty.Register<SheetCanvas, bool>(nameof(ShowNotes), true);

    /// <summary>Wysokość widocznej części arkusza; w niskim oknie ogranicza skalę.</summary>
    public static readonly StyledProperty<double> ViewportHeightProperty =
        AvaloniaProperty.Register<SheetCanvas, double>(nameof(ViewportHeight));

    /// <summary>Skala edytora KS2; arkusz jest mniejszy, żeby pod nim zmieściła się klawiatura.</summary>
    public static readonly StyledProperty<bool> UseEditorScaleProperty =
        AvaloniaProperty.Register<SheetCanvas, bool>(nameof(UseEditorScale));

    /// <summary>
    /// Włącza podświetlanie nut pod kursorem i wybieranie ich kliknięciem. Dostaje <see cref="SheetNote.Index"/> albo null po
    /// kliknięciu obok nut.
    /// </summary>
    public static readonly StyledProperty<ICommand?> SelectNoteCommandProperty =
        AvaloniaProperty.Register<SheetCanvas, ICommand?>(nameof(SelectNoteCommand));

    /// <summary>
    /// Stała odległość między liniami w pikselach zamiast skali KS2. Arkusz jest wtedy zwarty, z miejscem na podpisy tylko wtedy,
    /// gdy jakieś są, i nie szerszy, niż trzeba. Zero oznacza skalę KS2.
    /// </summary>
    public static readonly StyledProperty<double> FixedSpacingProperty =
        AvaloniaProperty.Register<SheetCanvas, double>(nameof(FixedSpacing));

    /// <summary>Włącza wpisywanie nut kliknięciem w takt z numerem. Dostaje <see cref="SheetPlace"/>.</summary>
    public static readonly StyledProperty<ICommand?> PlaceNoteCommandProperty =
        AvaloniaProperty.Register<SheetCanvas, ICommand?>(nameof(PlaceNoteCommand));

    /// <summary>Włącza klikanie między nutami. Dostaje <see cref="SheetGap.Index"/>.</summary>
    public static readonly StyledProperty<ICommand?> SelectGapCommandProperty =
        AvaloniaProperty.Register<SheetCanvas, ICommand?>(nameof(SelectGapCommand));

    private readonly List<(int Index, Rect Area)> _gapAreas = new();
    private int? _hoveredGap;

    // Takty i miejsca, do których można wpisywać nuty. Top to wysokość górnej linii, a Center środek miejsca na nutę
    private readonly List<(int Index, Rect Area, double Top, bool Bass, bool IsRhythmOnly, double? Center)> _barAreas = new();
    private (double X, double Line, double Top)? _hoveredPlace;

    // Dla tych nut i tej szerokości są policzone miejsca taktów
    private (IReadOnlyList<SheetRow>? Rows, double Width) _drawn;

    private const double SelectionMargin = 0.35;
    private const double BlankWidth = 2.2;
    private static readonly IBrush WrongBrush = new SolidColorBrush(Color.Parse("#FFD6D6")).ToImmutable();
    private static readonly IBrush HoverBrush = new SolidColorBrush(Color.Parse("#DCE8FA"));
    private static readonly IBrush ActiveBrush = new SolidColorBrush(Color.Parse("#C8DEFF"));
    private static readonly IPen ActivePen = new Pen(new SolidColorBrush(Color.Parse("#1257A8")), 2);
    private static readonly IBrush PlaceBrush = new SolidColorBrush(Color.Parse("#7FA6D8")).ToImmutable();
    private static readonly IPen BlankPen = new Pen(PlaceBrush, 2, new DashStyle(new[] { 2d, 2 }, 0)).ToImmutable();
    private static readonly IBrush BarNumberBrush = new SolidColorBrush(Color.Parse("#5B6B85")).ToImmutable();
    private static readonly Cursor HandCursor = new(StandardCursorType.Hand);

    // Położenia narysowanych nut, które można wybrać
    private readonly List<(int Index, Rect Area)> _noteAreas = new();
    private int? _hoveredIndex;

    // Ten sam kolor to ten sam pędzel, po czym belki poznają nuty jednego koloru
    private static readonly Dictionary<string, IBrush> NoteBrushes = new();

    public SheetCanvas() => Tapped += OnTapped;

    static SheetCanvas()
    {
        AffectsMeasure<SheetCanvas>(
            RowsProperty, ShowNamesProperty, ViewportHeightProperty, UseEditorScaleProperty, FixedSpacingProperty, PlaceNoteCommandProperty, SelectGapCommandProperty);
        AffectsRender<SheetCanvas>(
            RowsProperty, ShowNamesProperty, ShowNotesProperty, ViewportHeightProperty, UseEditorScaleProperty, SelectNoteCommandProperty,
            FixedSpacingProperty, PlaceNoteCommandProperty, SelectGapCommandProperty);
    }

    public IReadOnlyList<SheetRow>? Rows
    {
        get => GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    public bool ShowNames
    {
        get => GetValue(ShowNamesProperty);
        set => SetValue(ShowNamesProperty, value);
    }

    public bool ShowNotes
    {
        get => GetValue(ShowNotesProperty);
        set => SetValue(ShowNotesProperty, value);
    }

    /// <summary>Tyle najmniej może mieć odstęp między liniami, gdy nuty maleją, żeby zmieścić się w widocznej części.</summary>
    public double SmallestSpacing { get; set; } = MinSpacingInViewport;

    public double ViewportHeight
    {
        get => GetValue(ViewportHeightProperty);
        set => SetValue(ViewportHeightProperty, value);
    }

    public bool UseEditorScale
    {
        get => GetValue(UseEditorScaleProperty);
        set => SetValue(UseEditorScaleProperty, value);
    }

    public ICommand? SelectNoteCommand
    {
        get => GetValue(SelectNoteCommandProperty);
        set => SetValue(SelectNoteCommandProperty, value);
    }

    public double FixedSpacing
    {
        get => GetValue(FixedSpacingProperty);
        set => SetValue(FixedSpacingProperty, value);
    }

    public ICommand? PlaceNoteCommand
    {
        get => GetValue(PlaceNoteCommandProperty);
        set => SetValue(PlaceNoteCommandProperty, value);
    }

    public ICommand? SelectGapCommand
    {
        get => GetValue(SelectGapCommandProperty);
        set => SetValue(SelectGapCommandProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == RowsProperty)
        {
            // Pod kursorem może być już inna nuta; pokaże to następny ruch myszy
            SetHovered(null);
            SetHoveredGap(null);
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var position = e.GetPosition(this);
        var isTouch = e.Pointer.Type == PointerType.Touch;
        var note = isTouch ? null : FindNote(position);
        SetHovered(note);
        SetHoveredGap(isTouch ? null : FindGap(position));
        SetHoveredPlace(isTouch || note is not null || FindBar(position) is not { IsRhythmOnly: false } bar
            ? null
            : (bar.Center ?? position.X, ToLine(position.Y, bar.Top), bar.Top));
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        SetHovered(null);
        SetHoveredPlace(null);
        SetHoveredGap(null);
    }

    /// <summary>Miejsce taktu razem z jego numerem; null, gdy nie ma go na arkuszu.</summary>
    public Rect? FindBarArea(int index)
    {
        const double number = 20;
        UpdateAreas();

        foreach (var bar in _barAreas.Where(bar => bar.Index == index))
        {
            var top = Math.Max(0, bar.Area.Y - number);
            return new Rect(bar.Area.X, top, bar.Area.Width, bar.Area.Bottom - top);
        }

        return null;
    }

    // Tapped zamiast naciśnięcia, żeby przewijanie palcem nie zaznaczało nut
    private void OnTapped(object? sender, TappedEventArgs e)
    {
        var position = e.GetPosition(this);
        if (SelectGapCommand is { } select && FindGap(position) is { } gap)
        {
            select.Execute(gap);
            return;
        }

        var note = FindNote(position);
        if (note is null && PlaceNoteCommand is { } command && GetPlace(position) is { } place)
        {
            command.Execute(place);
            return;
        }

        SelectNoteCommand?.Execute(note);
    }

    /// <summary>Takt albo miejsce na nutę w podanym punkcie i numer nuty, która by tam stanęła.</summary>
    internal SheetPlace? GetPlace(Point position) => FindBar(position) is { } bar
        // KS2 Nuta.NumerLinii odwrotnie
        ? new SheetPlace(bar.Index, 23 + (int)Math.Round((ToLine(position.Y, bar.Top) - (bar.Bass ? 6 : 0)) * 2))
        : null;

    private void SetHoveredPlace((double X, double Line, double Top)? place)
    {
        if (_hoveredPlace != place)
        {
            _hoveredPlace = place;
            InvalidateVisual();
        }
    }

    private (int Index, Rect Area, double Top, bool Bass, bool IsRhythmOnly, double? Center)? FindBar(Point position)
    {
        foreach (var bar in _barAreas)
        {
            if (bar.Area.Contains(position))
            {
                return bar;
            }
        }

        return null;
    }

    /// <summary>Najbliższa linia albo pole.</summary>
    private double ToLine(double y, double top) => Math.Round((5 - (y - top) / GetSpacing(Bounds.Width)) * 2) / 2;

    private void SetHovered(int? index)
    {
        if (_hoveredIndex != index)
        {
            _hoveredIndex = index;
            Cursor = index is null ? null : HandCursor;
            InvalidateVisual();
        }
    }

    private void SetHoveredGap(int? index)
    {
        if (_hoveredGap != index)
        {
            _hoveredGap = index;
            Cursor = index is null ? null : HandCursor;
            InvalidateVisual();
        }
    }

    /// <summary>Narysowane miejsca między nutami.</summary>
    internal IReadOnlyList<(int Index, Rect Area)> GapAreas
    {
        get
        {
            UpdateAreas();
            return _gapAreas;
        }
    }

    /// <summary>Na zajętym komputerze ekran odświeża się później, a stare miejsca nie pasują do nowych nut.</summary>
    private void UpdateAreas()
    {
        if (_drawn != (Rows, Bounds.Width))
        {
            using var picture = new RenderTargetBitmap(new PixelSize(1, 1));
            using var context = picture.CreateDrawingContext();
            Render(context);
        }
    }

    /// <summary>Miejsce między nutami w podanym punkcie.</summary>
    internal int? FindGap(Point position) =>
        _gapAreas.Where(gap => gap.Area.Contains(position)).Select(gap => (int?)gap.Index).FirstOrDefault();

    /// <summary>Nuta w podanym miejscu, a w gęstym zapisie najbliższa z nich.</summary>
    private int? FindNote(Point position)
    {
        const double tolerance = 5;
        return _noteAreas
            .Where(note => note.Area.Inflate(tolerance).Contains(position))
            .OrderBy(note => Math.Abs(note.Area.Center.X - position.X))
            .Select(note => (int?)note.Index)
            .FirstOrDefault();
    }

    private readonly Dictionary<(FontFamily, string LetterName, int Octave), double> _captionWidths = new();

    /// <param name="Width">Szerokość znaku chromatycznego z nutą; podpis stoi pod jej środkiem.</param>
    private sealed record PlacedNote(SheetNote Item, bool Bass, string Sign, double X, double Width)
    {
        public bool IsRest => Item.IsRest;

        /// <summary>Kierunek laski ustalony dla nuty z taktu wypełnionego według metrum.</summary>
        public bool? StemUp { get; init; }

        /// <summary>Nuta w grupie rytmicznej, z belkami zamiast chorągiewek.</summary>
        public bool IsBeamed { get; init; }

        /// <summary>Prawy brzeg chorągiewki i kropki.</summary>
        public double End { get; init; }

        public string Rhythm => IsBeamed ? StaffCanvas.NoteHead : Item.Note.RhythmicValue.Name;
        public double Line => StaffCanvas.EffectiveLineNumber(Item.Note.Number, Bass, out _);

        /// <summary>Linie obejmujące pięciolinię i nutę z laską.</summary>
        public (double Bottom, double Top) GetVerticalRange()
        {
            const double head = 0.8;
            const double stem = 4;
            var isStemUp = StemUp ?? Line < 3;
            return (Math.Min(0.5, Line - (isStemUp ? head : stem)), Math.Max(5.5, Line + (isStemUp ? stem : head)));
        }
    }

    /// <summary>Łuk łączący części nuty przeciętej kreską taktową.</summary>
    private sealed record PlacedTie(SheetNote Item, double Start, double End, double Line, bool IsAbove)
    {
        public double Height => Math.Clamp(0.3 + 0.08 * (End - Start), 0.5, 1);
    }

    /// <summary>Cyfra 3 przy belce albo lasce nut trioli.</summary>
    /// <param name="X">Środek cyfry.</param>
    /// <param name="Top">Linia, na której cyfra się zaczyna.</param>
    private sealed record PlacedTriplet(SheetNote Item, double X, double Top);

    /// <summary>Interwał w zapisie harmonicznym; X i Width obejmują go razem ze znakami chromatycznymi.</summary>
    /// <param name="Single">Jedyna widoczna nuta. Ma własną laskę, żeby nie zdradzała położenia ukrytej.</param>
    private sealed record PlacedInterval(SheetNote Lower, SheetNote Upper, HarmonicInterval Drawing, PlacedNote? Single, double X, double Width);

    /// <summary>Takt między kreskami, zapamiętany dla tła, numeru i wpisywania nut.</summary>
    private sealed record PlacedBar(SheetBar Source, double Start, double End, bool IsBeginning);

    private sealed record StaffLayout(
        IReadOnlyList<(string Code, double Line, double X)> Symbols,
        IReadOnlyList<PlacedNote> Notes,
        IReadOnlyList<PlacedInterval> Intervals,
        IReadOnlyList<(double X, SheetBarLine Kind)> BarLines,
        IReadOnlyList<BeamGroup> BeamGroups,
        IReadOnlyList<PlacedTie> Ties,
        double End)
    {
        public IReadOnlyList<PlacedBar> Bars { get; init; } = Array.Empty<PlacedBar>();
        public IReadOnlyList<PlacedTriplet> Triplets { get; init; } = Array.Empty<PlacedTriplet>();
        public bool IsRhythmOnly { get; init; }

        /// <summary>Linie, do których sięgają laski, belki, łuki i cyfry trioli.</summary>
        public double Highest { get; init; } = 5;
        public double Lowest { get; init; } = 1;
    }

    /// <summary>Nuta ze znakiem do narysowania. Znak zależy od wcześniejszych nut taktu, ale nie od podziału na linie.</summary>
    private sealed record SignedNote(SheetNote Item, string Sign);

    /// <summary>Takt albo jego część, jeśli nie mieści się w jednej linii.</summary>
    private sealed record LineBar(SheetBar Source, IReadOnlyList<SignedNote> Notes, bool StartsClef, SheetBarLine EndLine)
    {
        public bool Bass => Source.Bass;
    }

    /// <summary>KS2 Arkusz.UstawWysokosciPodpisuIOdlegloscMiedzyWierszami: odstępy i wysokość podpisów wspólne dla całego arkusza.</summary>
    private sealed class VerticalExtent
    {
        /// <param name="lines">Linie taktów wypełnionych według metrum, w których trzeba zmieścić także laski, belki i łuki.</param>
        /// <param name="compactReserve">
        /// W zwartym arkuszu liczba odstępów zachowanych nad i pod pięciolinią, żeby wpisywanie nut jej nie przesuwało.
        /// Null oznacza odstępy KS2.
        /// </param>
        /// <param name="hasCaptions">Zwarty arkusz zostawia miejsce na podpisy tylko wtedy, gdy są potrzebne.</param>
        /// <param name="hasBarNumbers">Zwarty arkusz ma nad pięciolinią miejsce na numery taktów.</param>
        public VerticalExtent(
            IEnumerable<SheetRow> rows, IReadOnlyCollection<StaffLayout> lines, double? compactReserve = null, bool hasCaptions = false,
            bool hasBarNumbers = true)
        {
            var lowest = 0d;
            var highest = 4.5;
            foreach (var (note, bass) in rows.SelectMany(GetNotes))
            {
                var line = StaffCanvas.EffectiveLineNumber(note.Number, bass, out var transfer);
                line = transfer switch { 1 => 9.5, -1 => -4.5, _ => line };
                lowest = Math.Min(lowest, line);
                highest = Math.Max(highest, line);
            }

            // Laska może kończyć się bliżej podpisu niż główka, a nad pięciolinią odstęp rośnie dopiero przed podpisami poprzedniej linii
            var lowestStem = lines.Select(line => line.Lowest).DefaultIfEmpty(1).Min();
            var highestStem = lines.Select(line => line.Highest).DefaultIfEmpty(5).Max();
            if (compactReserve is { } reserve)
            {
                const double head = 0.6;
                const double captionGap = 0.5;
                const double captionHeight = 1.9;
                TopLine = Math.Max(5 + reserve, Math.Max(highest + head, highestStem));
                BottomLine = Math.Min(1 - reserve, Math.Min(rows.SelectMany(GetNotes)
                    .Select(item => StaffCanvas.EffectiveLineNumber(item.Item1.Number, item.Item2, out _) - head)
                    .DefaultIfEmpty(1).Min(), lowestStem));
                GapAboveFirst = GapAboveNext = TopLine - 5 + 0.5 + (hasBarNumbers ? BarNumberSize : 0);
                SignatureLine = BottomLine - captionGap;
                GapBelow = 1 - BottomLine + 0.6 + (hasCaptions ? captionGap + captionHeight : 0);
                return;
            }

            lowest = Math.Min(lowest, lowestStem + 0.7);

            SignatureLine = lowest - 1;
            GapBelow = 7 - lowest;
            GapAboveNext = Math.Max(highest - 3, highestStem - 7.7);
            GapAboveFirst = Math.Max(GapAboveStaff, Math.Max(highest - StaffHeight, highestStem - 4.7));
        }

        /// <summary>Najwyższa i najniższa linia z nutami w zwartym arkuszu.</summary>
        public double TopLine { get; } = 6;
        public double BottomLine { get; }

        public double SignatureLine { get; }
        public double GapBelow { get; }

        /// <summary>Odstęp nad pierwszą linią; większy niż w KS2 tylko wtedy, gdy ucięłoby to zbyt wysokie nuty.</summary>
        public double GapAboveFirst { get; }

        /// <summary>Odstęp nad drugą i kolejnymi liniami podzielonego systemu.</summary>
        public double GapAboveNext { get; }

        private static IEnumerable<(MusicNote, bool)> GetNotes(SheetRow row) => row switch
        {
            SheetStaffRow staff => staff.Notes.Select(note => (note, staff.BassClefs[^1])),
            SheetBarsRow bars => bars.Bars.SelectMany(bar => bar.Notes.Select(item => (item.Note, bar.Bass)))
                .Concat(bars.ReservedNotes.Select(note => (note, bars.Bars[0].Bass))),
            _ => Array.Empty<(MusicNote, bool)>()
        };
    }

    private const double BarNumberSize = 1.5;

    private IEnumerable<SheetBarsRow> BarRows => (Rows ?? Array.Empty<SheetRow>()).OfType<SheetBarsRow>();

    private bool ReservesSpace => BarRows.Any(row => row.ReservedNotes.Count > 0);

    private double? CompactReserve => FixedSpacing <= 0 ? null : PlaceNoteCommand is null && !ReservesSpace ? 0.8
        : BarRows.Any(row => row.ReservesTriplets) ? 2.6
        : 2.2;

    // Pusty podpis oznacza brak podpisu, a null nazwę nuty
    private bool HasCaptions => ShowNames
        && (ReservesSpace || BarRows.SelectMany(row => row.Bars).SelectMany(bar => bar.Notes).Any(note => note.Caption != string.Empty));

    // Odstęp między liniami w zwartym arkuszu, ustalany przy pomiarze
    private double _compactSpacing;

    protected override Size MeasureOverride(Size availableSize)
    {
        if (FixedSpacing > 0)
        {
            var rows = AlignVoices(Rows ?? Array.Empty<SheetRow>());
            var ends = GetLineEnds(rows, availableSize.Width, FixedSpacing);
            if (ends.Count == 0)
            {
                return default;
            }

            // Taktu bez metrum nie da się podzielić między linie, a mniejsze nuty są lepsze niż ucięte
            _compactSpacing = Math.Max(MinSpacing, Math.Min(FixedSpacing, (availableSize.Width - SideMargin) / ends.Max()));
            if (ViewportHeight > 0)
            {
                _compactSpacing = FitToViewport(rows, availableSize.Width, _compactSpacing);
            }

            var longest = GetLineEnds(rows, availableSize.Width, _compactSpacing).Max();
            var compactWidth = Math.Ceiling(Math.Min((longest + 1) * _compactSpacing + 2 * SideMargin, availableSize.Width));
            return new Size(compactWidth, Math.Ceiling(ProcessRows(null, compactWidth, _compactSpacing) * _compactSpacing));
        }

        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
        var spacing = GetSpacing(width);
        return new Size(width, ProcessRows(null, width, spacing) * spacing);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        _noteAreas.Clear();
        _gapAreas.Clear();
        _barAreas.Clear();
        _drawn = (Rows, Bounds.Width);
        if (SelectNoteCommand is not null || PlaceNoteCommand is not null)
        {
            // Bez tła mysz trafiałaby tylko w narysowane kreski
            context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        }

        ProcessRows(context, Bounds.Width, GetSpacing(Bounds.Width));
        if (_hoveredPlace is { } place)
        {
            DrawHoveredPlace(context, place);
        }
    }

    // Blada główka pokazuje, gdzie stanie nuta
    private void DrawHoveredPlace(DrawingContext context, (double X, double Line, double Top) place)
    {
        var spacing = GetSpacing(Bounds.Width);
        var halfWidth = StaffCanvas.GetSymbolWidth(StaffCanvas.GetNoteSymbol(StaffCanvas.NoteHead, stemUp: true)) * spacing / 2;
        double Y(double line) => LineY(place.Top, line, spacing);

        StaffCanvas.DrawSymbol(
            context, StaffCanvas.GetNoteSymbol(StaffCanvas.NoteHead, stemUp: true), place.X - halfWidth, place.Line, spacing, Y, PlaceBrush);
        StaffCanvas.DrawLedgerLines(
            context, place.Line, place.X - halfWidth, place.X + halfWidth, spacing, Y, new Pen(PlaceBrush, GetThickness(spacing)));
    }

    // Jak w KS2 to samo przejście liczy wysokość (bez kontekstu) i rysuje; zwraca wysokość w odstępach między liniami
    private static IEnumerable<StaffLayout> Interleave(IReadOnlyList<StaffLayout> upper, IReadOnlyList<StaffLayout> lower) =>
        Enumerable.Range(0, Math.Max(upper.Count, lower.Count)).SelectMany(index => upper.Skip(index).Take(1).Concat(lower.Skip(index).Take(1)));

    /// <summary>Wyrównuje szerokości taktów w wierszach dwugłosu.</summary>
    private IReadOnlyList<SheetRow> AlignVoices(IReadOnlyList<SheetRow> rows)
    {
        var aligned = rows.ToList();
        for (var index = 0; index + 1 < aligned.Count; index++)
        {
            if (aligned[index] is not SheetBarsRow { IsJoinedToNext: true } upper || aligned[index + 1] is not SheetBarsRow lower)
            {
                continue;
            }

            if (upper.IsRhythmOnly && lower.IsRhythmOnly)
            {
                (upper, lower) = AlignNotes(upper, lower);
            }

            var widths = GetBarWidths(upper).Zip(GetBarWidths(lower), Math.Max).ToList();
            aligned[index] = Widen(upper);
            aligned[index + 1] = Widen(lower);

            SheetBarsRow Widen(SheetBarsRow row) => row with
            {
                Bars = row.Bars.Select((bar, number) => number < widths.Count ? bar with { MinWidth = widths[number] } : bar).ToList()
            };
        }

        return aligned;
    }

    /// <summary>Gdzie stoją nuty kolejnych wierszy z taktami, w odstępach między liniami, gdyby wszystko mieściło się w jednej linii.</summary>
    internal IReadOnlyList<IReadOnlyList<double>> NotePlaces => AlignVoices(Rows ?? Array.Empty<SheetRow>()).OfType<SheetBarsRow>()
        .Select(row => (IReadOnlyList<double>)LayOut(row, ResolveSigns(row).ToList(), isFirstLine: true).Notes.Select(note => note.X).ToList())
        .ToList();

    // Dwa różne rytmy: nuta stoi tak daleko, żeby zmieściło się wszystko, co w obu głosach jest przed nią
    private (SheetBarsRow Upper, SheetBarsRow Lower) AlignNotes(SheetBarsRow upper, SheetBarsRow lower)
    {
        var voices = new[] { upper, lower }.Select(row => (Row: row, Starts: GetNoteStarts(row))).ToList();
        var bars = voices.Select(_ => new List<SheetBar>()).ToList();

        // Późniejsza nuta jednego głosu stoi zawsze dalej niż wcześniejsza drugiego
        const double step = 1;
        for (var bar = 0; bar < Math.Min(upper.Bars.Count, lower.Bars.Count); bar++)
        {
            var places = new Dictionary<int, double>();
            var last = -step;
            var notes = voices.SelectMany((voice, index) =>
            {
                var time = 0;
                return voice.Row.Bars[bar].Notes.Select((note, number) =>
                {
                    var start = time;
                    time += note.Note.Duration;
                    var width = number == 0 ? 0 : voice.Starts[bar][number] - voice.Starts[bar][number - 1];
                    return (Voice: index, Time: start, Width: width, Note: note);
                }).ToList();
            }).OrderBy(note => note.Time).ToList();
            var previous = new double[voices.Count];
            foreach (var group in notes.GroupBy(note => note.Time))
            {
                last = Math.Max(last + step, group.Max(note => previous[note.Voice] + note.Width));
                places[group.Key] = last;
                foreach (var note in group)
                {
                    previous[note.Voice] = places[group.Key];
                }
            }

            for (var voice = 0; voice < voices.Count; voice++)
            {
                bars[voice].Add(voices[voice].Row.Bars[bar] with
                {
                    Notes = notes.Where(note => note.Voice == voice).Select(note => note.Note with { Offset = places[note.Time] }).ToList()
                });
            }
        }

        return (upper with { Bars = bars[0] }, lower with { Bars = bars[1] });
    }

    private IReadOnlyList<IReadOnlyList<double>> GetNoteStarts(SheetBarsRow row)
    {
        var notes = new Queue<double>(LayOut(row, ResolveSigns(row).ToList(), isFirstLine: true).Notes.Select(note => note.X));
        return row.Bars.Select(bar => (IReadOnlyList<double>)bar.Notes.Select(_ => notes.Dequeue()).ToList()).ToList();
    }

    private IEnumerable<double> GetBarWidths(SheetBarsRow row) =>
        LayOut(row, ResolveSigns(row).ToList(), isFirstLine: true).Bars.Select(bar => bar.End - bar.Start);

    private double ProcessRows(DrawingContext? context, double width, double spacing)
    {
        var rows = AlignVoices(Rows ?? Array.Empty<SheetRow>());
        var lines = rows
            .Select(row => row is SheetBarsRow bars ? BreakIntoLines(bars, (width - SideMargin) / spacing - 1).ToList() : new List<StaffLayout>())
            .ToList();
        var extent = CreateExtent(rows, lines.SelectMany(line => line).ToList());
        var top = 0d;
        var upperStaff = 0d;
        for (var index = 0; index < rows.Count; index++)
        {
            switch (rows[index])
            {
                case SheetTextRow text:
                    if (context is not null && text.Text.Length > 0)
                    {
                        var formatted = CreateText(text.Text, text.Size * TextSizeFactor * spacing, FontWeight.Normal);
                        context.DrawText(formatted, new Point((width - formatted.Width) / 2, top * spacing));
                    }

                    top += text.Size;
                    break;

                case SheetStaffRow staff:
                    top += GapAboveStaff;
                    if (context is not null)
                    {
                        var layout = LayOut(staff);
                        DrawStaff(context, layout, top * spacing, extent.SignatureLine, spacing);
                        DrawMarks(context, staff, layout, top * spacing, spacing);
                    }

                    top += StaffHeight + extent.GapBelow;
                    break;

                case SheetChordsRow chords:
                    if (context is not null)
                    {
                        new GrandStaff(chords).Draw(context, SideMargin, top * spacing, spacing, TextElement.GetFontFamily(this));
                    }

                    top += GrandStaff.Height;
                    break;

                case SheetSlotsRow slots:
                    var slotStaff = new SlotStaff(slots);
                    if (context is not null)
                    {
                        slotStaff.Draw(
                            context, SideMargin, top * spacing, spacing, TextElement.GetFontFamily(this), note => note.Color is null ? null : GetBrush(note),
                            ActiveBrush, ActivePen, slots.Staff == SheetGrandStaff.Lower ? upperStaff : null);
                        upperStaff = (top + slotStaff.StaffTop) * spacing;
                        _barAreas.AddRange(slotStaff.GetPlaces(SideMargin, top * spacing, spacing)
                            .Select(place => (place.Index, place.Area, place.StaffTop, slots.Bass, false, (double?)place.Center)));
                    }

                    top += slotStaff.Height;
                    break;

                case SheetSignRow sign:
                    if (context is not null)
                    {
                        new SignStaff(sign).Draw(context, SideMargin, top * spacing, spacing, TextElement.GetFontFamily(this));
                    }

                    top += SignStaff.Height;
                    break;

                case SheetBarsRow bars:
                    var gapAbove = extent.GapAboveFirst;
                    IEnumerable<StaffLayout> staves = lines[index];
                    if (bars.IsJoinedToNext && index + 1 < rows.Count)
                    {
                        // Podzielony dwugłos: po linii górnego głosu od razu ta sama linia dolnego
                        staves = Interleave(lines[index], lines[index + 1]);
                        index++;
                    }

                    foreach (var line in staves)
                    {
                        top += gapAbove;
                        if (context is not null)
                        {
                            DrawBars(context, line, top * spacing, extent, spacing);
                            DrawStaff(context, line, top * spacing, extent.SignatureLine, spacing);
                        }

                        top += StaffHeight + extent.GapBelow;
                        gapAbove = extent.GapAboveNext;
                    }

                    break;
            }
        }

        return top;
    }

    private List<double> GetLineEnds(IReadOnlyList<SheetRow> rows, double width, double spacing) => rows
        .OfType<SheetBarsRow>()
        .SelectMany(row => BreakIntoLines(row, (width - SideMargin) / spacing - 1))
        .Select(line => line.End)
        .Concat(rows.OfType<SheetStaffRow>().Select(row => LayOut(row).End))
        .Concat(rows.OfType<SheetChordsRow>().Select(row => new GrandStaff(row).Width))
        .Concat(rows.OfType<SheetSlotsRow>().Select(row => new SlotStaff(row).Width))
        .Concat(rows.OfType<SheetSignRow>().Select(_ => SignStaff.Width))
        .ToList();

    private double FitToViewport(IReadOnlyList<SheetRow> rows, double width, double spacing)
    {
        const double step = 0.5;
        spacing = Math.Min(spacing, Math.Max(SmallestSpacing, ViewportHeight / GetCompactHeight(rows)));

        // Melodia albo gama podzielona na kilka linii maleje, aż będzie widać wszystkie
        while (spacing > SmallestSpacing && rows.Any(row => row is SheetBarsRow { Metre: not null } or SheetBarsRow { Bars.Count: > 1 })
            && ProcessRows(null, width, spacing) * spacing > ViewportHeight)
        {
            spacing = Math.Max(SmallestSpacing, spacing - step);
        }

        return spacing;
    }

    // Wysokość jednej linii bez nut, ale z miejscem na te, które pojawią się później. Dzięki temu wpisywanie nut nie zmienia skali
    private double GetCompactHeight(IReadOnlyCollection<SheetRow> rows)
    {
        if (rows.Any(row => row is SheetChordsRow))
        {
            return GrandStaff.Height;
        }

        if (rows.Any(row => row is SheetSignRow))
        {
            return SignStaff.Height;
        }

        if (rows.Any(row => row is SheetSlotsRow))
        {
            return rows.OfType<SheetSlotsRow>().Sum(row => new SlotStaff(row).Height);
        }

        var empty = rows.OfType<SheetBarsRow>()
            .Select(row => row with { Bars = row.Bars.Select(bar => bar with { Notes = Array.Empty<SheetNote>() }).ToList() });
        var extent = CreateExtent(empty, Array.Empty<StaffLayout>());
        return extent.GapAboveFirst + StaffHeight + extent.GapBelow;
    }

    private VerticalExtent CreateExtent(IEnumerable<SheetRow> rows, IReadOnlyCollection<StaffLayout> lines) =>
        new(rows, lines, CompactReserve, HasCaptions, hasBarNumbers: !ReservesSpace && SelectGapCommand is null);

    private static (double Width, double Height) MeasureReference(Func<Tonality, IReadOnlyList<MusicNote>> createNotes)
    {
        var tonality = Tonality.All.First(item => item.Name == "ais-moll");
        var row = new SheetStaffRow(tonality, new[] { true }, createNotes(tonality), new List<int>(), new List<(int, int)>());
        return (LayOut(row).End, GapAboveStaff + StaffHeight + new VerticalExtent(new[] { row }, Array.Empty<StaffLayout>()).GapBelow);
    }

    private double GetSpacing(double width)
    {
        if (FixedSpacing > 0)
        {
            // Ukryty arkusz jest rysowany, zanim się go zmierzy
            return _compactSpacing > 0 ? _compactSpacing : FixedSpacing;
        }

        var (referenceWidth, referenceHeight) = (UseEditorScale ? EditorReference : ScaleReference).Value;
        var spacing = (width - 2 * SideMargin) / referenceWidth;
        if (ViewportHeight > 0)
        {
            spacing = Math.Min(spacing, ViewportHeight / referenceHeight);
        }

        return Math.Max(MinSpacing, spacing);
    }

    // KS2 RysunekWierszaNutowego.Rysuj: linia kończy się na ostatniej kresce taktowej, która się mieści
    private IEnumerable<StaffLayout> BreakIntoLines(SheetBarsRow row, double availableWidth)
    {
        var bars = new LinkedList<LineBar>(ResolveSigns(row));
        for (var isFirstLine = true; bars.Count > 0; isFirstLine = false)
        {
            var line = new List<LineBar>();
            StaffLayout? layout = null;
            while (bars.First is { } next)
            {
                var bar = next.Value;
                line.Add(bar);
                var longer = LayOut(row, line, isFirstLine);
                if (!Fits(longer, availableWidth))
                {
                    var count = CountFittingNotes(row, bar, longer, isAlone: line.Count == 1, availableWidth);
                    if (count == 0)
                    {
                        break;
                    }

                    if (count < bar.Notes.Count)
                    {
                        var last = bar.Notes[count - 1];
                        line[^1] = bar with
                        {
                            Notes = bar.Notes.Take(count - 1).Append(last with { Item = last.Item with { BeamsToNext = 0 } }).ToList(),
                            EndLine = SheetBarLine.None
                        };
                        layout = LayOut(row, line, isFirstLine);
                        next.Value = bar with { Notes = bar.Notes.Skip(count).ToList(), StartsClef = false };
                        break;
                    }
                }

                layout = longer;
                bars.RemoveFirst();
            }

            yield return layout!;
        }
    }

    private static bool Fits(StaffLayout layout, double availableWidth) =>
        layout.BarLines.Count == 0 || layout.BarLines[^1].X <= availableWidth;

    /// <summary>
    /// Ile nut za długiego taktu zostaje w linii: żadna, gdy cały takt przechodzi do następnej, albo wszystkie, gdy nie da się go
    /// podzielić. Dzieli się tylko takt wypełniony według metrum i dłuższy niż cała linia, między grupami rytmicznymi.
    /// </summary>
    private int CountFittingNotes(SheetBarsRow row, LineBar bar, StaffLayout layout, bool isAlone, double availableWidth)
    {
        var canSplit = row.Metre is not null && bar.Notes.Count > 1;
        if (!isAlone && (!canSplit || Fits(LayOut(row, new[] { bar }, isFirstLine: false), availableWidth)))
        {
            return 0;
        }

        if (!canSplit)
        {
            // Zero oznaczałoby przeniesienie do następnej linii, a pusty takt też musi gdzieś stanąć
            return Math.Max(1, bar.Notes.Count);
        }

        var fitting = layout.Notes
            .Skip(layout.Notes.Count - bar.Notes.Count)
            .TakeWhile(note => note.End + GapBeforeLineEnd <= availableWidth)
            .Count();
        var counts = Enumerable.Range(1, Math.Clamp(fitting, 1, bar.Notes.Count - 1)).Reverse().ToList();
        var count = counts.FirstOrDefault(index => fitting > 0 && bar.Notes[index - 1].Item.BeamsToNext == 0);

        // Grupa dłuższa niż linia musi zostać przecięta, najlepiej między podgrupami
        return count > 0 || !isAlone ? count : counts.MinBy(index => bar.Notes[index - 1].Item.BeamsToNext);
    }

    private static IEnumerable<LineBar> ResolveSigns(SheetBarsRow row)
    {
        var accidentals = new Ks2AccidentalState(row.Tonality.KeySignFor);
        foreach (var bar in row.Bars)
        {
            accidentals.Reset();

            // Znak obowiązuje przez cały łuk, a po nim w nowym takcie trzeba go powtórzyć
            var notes = bar.Notes
                .Select(item => new SignedNote(
                    item, item.IsTiedFromPrevious || item.IsRest ? "brak" : accidentals.Resolve(item.Note.Number, item.Note.Ks2ChromaticSign)))
                .ToList();
            yield return new LineBar(bar, notes, bar.StartsClef, bar.EndLine);
        }
    }

    private static StaffLayout LayOut(SheetStaffRow row)
    {
        var builder = new StaffLayoutBuilder(row.Tonality);
        foreach (var bass in row.BassClefs)
        {
            builder.AddClef(bass);
        }

        var accidentals = new Ks2AccidentalState(row.Tonality.KeySignFor);
        foreach (var note in row.Notes)
        {
            builder.AddNote(new SignedNote(new SheetNote(note), accidentals.Resolve(note.Number, note.Ks2ChromaticSign)));
        }

        return builder.Build();
    }

    private StaffLayout LayOut(SheetBarsRow row, IReadOnlyList<LineBar> bars, bool isFirstLine)
    {
        var builder = new StaffLayoutBuilder(row.Tonality, row.IsRhythmOnly);
        for (var index = 0; index < bars.Count; index++)
        {
            var bar = bars[index];
            if (index == 0 || bar.StartsClef)
            {
                builder.AddClef(bar.Bass, index == 0 && isFirstLine ? row.Metre : null);
            }

            if (row.Metre is null)
            {
                for (var noteIndex = 0; noteIndex < bar.Notes.Count; noteIndex++)
                {
                    if (noteIndex + 1 < bar.Notes.Count && bar.Notes[noteIndex + 1].Item.IsWithPrevious)
                    {
                        builder.AddInterval(bar.Notes[noteIndex], bar.Notes[noteIndex + 1]);
                        noteIndex++;
                    }
                    else
                    {
                        builder.AddNote(bar.Notes[noteIndex]);
                    }
                }

                builder.AddBarLine(bar.EndLine, GapAfterBarLine);
            }
            else
            {
                builder.StartBar(bar.Source, isBeginning: bar.Notes.Count == bar.Source.Notes.Count
                    || ReferenceEquals(bar.Notes[0].Item, bar.Source.Notes[0]));
                builder.AddRhythmicNotes(bar.Notes, GetCaptionWidth);
                if (bar.EndLine != SheetBarLine.None)
                {
                    builder.AddFreeSpace(bar.Source.FreeSpace);
                }

                builder.AddBarLine(bar.EndLine, row.Metre.IsWritten ? GapAfterMetreBarLine : GapAfterBarLine);
            }
        }

        return builder.Build();
    }

    private double GetCaptionWidth(MusicNote note)
    {
        const double measuredSize = 100;
        var fontFamily = TextElement.GetFontFamily(this);
        var key = (fontFamily, note.LetterName, note.OctaveNumber);
        if (!_captionWidths.TryGetValue(key, out var width))
        {
            width = StaffCanvas.GetSignatureWidth(note, fontFamily, measuredSize) * SignatureSize / measuredSize;
            _captionWidths[key] = width;
        }

        return width;
    }

    /// <summary>Ustawia kolejne obiekty na pięciolinii z odstępami KS2.</summary>
    private sealed class StaffLayoutBuilder
    {
        private readonly Tonality _tonality;
        private readonly List<(string, double, double)> _symbols = new();
        private readonly List<PlacedNote> _notes = new();
        private readonly List<PlacedInterval> _intervals = new();
        private readonly List<(double, SheetBarLine)> _barLines = new();
        private readonly List<BeamGroup> _beamGroups = new();
        private readonly List<PlacedTriplet> _triplets = new();
        private double _position = GapBeforeFirst;
        private double _pendingGap;
        private double _captionEnd = double.NegativeInfinity;
        private double _highest = 5;
        private double _lowest = 1;
        private bool _bass;

        private readonly bool _isRhythmOnly;
        private readonly List<PlacedBar> _bars = new();
        private (SheetBar Source, double Start, bool IsBeginning)? _openBar;
        private double _firstNote;

        public StaffLayoutBuilder(Tonality tonality, bool isRhythmOnly = false)
        {
            _tonality = tonality;
            _isRhythmOnly = isRhythmOnly;
        }

        /// <summary>Zaczyna takt, który kończy najbliższe <see cref="AddBarLine"/>.</summary>
        /// <param name="isBeginning">False dla dalszego ciągu taktu z poprzedniej linii.</param>
        public void StartBar(SheetBar source, bool isBeginning) =>
            _openBar = (source, _bars.Count == 0 ? Math.Max(0, _position - 1.4) : _position, isBeginning);

        public void AddFreeSpace(double width) => _pendingGap += width;

        /// <param name="metre">Metrum zapisywane za kluczem i znakami przykluczowymi.</param>
        public void AddClef(bool bass, Metre? metre = null)
        {
            AddPendingGap();
            _bass = bass;
            if (_isRhythmOnly)
            {
                if (metre is { IsWritten: true })
                {
                    AddMetre(metre);
                }

                _position += GapAfterKeySigns;
                return;
            }

            var clef = bass ? "klucz_f" : "klucz_g";
            _symbols.Add((clef, 0, _position));
            _position += StaffCanvas.GetSymbolWidth(clef) + GapAfterClef;
            foreach (var letter in _tonality.KeySignLetters)
            {
                _symbols.Add((_tonality.KeySign, KeySignLine(letter, _tonality.KeySign, bass), _position));
                _position += StaffCanvas.GetSymbolWidth(_tonality.KeySign);
            }

            if (metre is { IsWritten: true })
            {
                AddMetre(metre);
            }

            _position += GapAfterKeySigns;
        }

        public void AddNote(SignedNote note)
        {
            AddPendingGap();
            var line = GetLine(note);
            var width = GetSignWidth(note.Sign)
                + StaffCanvas.GetSymbolWidth(StaffCanvas.GetNoteSymbol(note.Item.Note.RhythmicValue.Name, line));
            _notes.Add(new PlacedNote(note.Item, _bass, note.Sign, _position, width));
            _position += width;
            _pendingGap = GapAfterNote;
        }

        /// <summary>Dodaje dwie nuty stojące jedna nad drugą. Ukrycie którejś nie zmienia zajętego miejsca.</summary>
        public void AddInterval(SignedNote lower, SignedNote upper)
        {
            AddPendingGap();
            var drawing = new HarmonicInterval(lower.Item.Note, lower.Sign, upper.Item.Note, upper.Sign, _bass);
            PlacedNote? single = null;
            if (lower.Item.IsVisible != upper.Item.IsVisible)
            {
                var visible = lower.Item.IsVisible ? lower : upper;
                var width = GetSignWidth(visible.Sign)
                    + StaffCanvas.GetSymbolWidth(StaffCanvas.GetNoteSymbol(visible.Item.Note.RhythmicValue.Name, GetLine(visible)));
                var x = _position + Math.Max(0, drawing.HeadsStart - GetSignWidth(visible.Sign));
                single = new PlacedNote(visible.Item, _bass, visible.Sign, x, width);
            }

            _intervals.Add(new PlacedInterval(lower.Item, upper.Item, drawing, single, _position, drawing.Width));
            Include(new[] { drawing.StemEnd, drawing.SignsBottom });
            _position += drawing.Width;
            _pendingGap = GapAfterNote;
        }

        /// <summary>Dodaje nuty taktu wypełnionego według metrum: odstępy zależą od wartości, a grupy rytmiczne mają belki.</summary>
        public void AddRhythmicNotes(IReadOnlyList<SignedNote> notes, Func<MusicNote, double> getCaptionWidth)
        {
            for (var start = 0; start < notes.Count;)
            {
                if (notes[start].Item.IsRest)
                {
                    AddRest(notes[start].Item);
                    WidenGap(notes[start].Item);
                    start++;
                    continue;
                }

                var length = 1 + notes.Skip(start).TakeWhile(note => note.Item.BeamsToNext > 0).Count();
                var group = notes.Skip(start).Take(length).ToList();
                var stemUp = _isRhythmOnly || BeamGroup.IsStemUp(group.Select(GetLine).ToList());
                foreach (var note in group)
                {
                    AddRhythmicNote(note, stemUp, isBeamed: length > 1, getCaptionWidth);
                }

                if (length > 1)
                {
                    var beamGroup = new BeamGroup(
                        _notes.TakeLast(length)
                            .Select(note => new BeamedNote(note.Item, stemUp ? note.X + note.Width - BeamGroup.StemWidth : note.X + GetSignWidth(note.Sign), note.Line))
                            .ToList(),
                        stemUp);
                    _beamGroups.Add(beamGroup);
                    Include(beamGroup.StemEnds);
                    AddTriplet(group[0].Item, beamGroup.Middle, stemUp);
                }
                else
                {
                    var note = _notes[^1];
                    AddTriplet(note.Item, (GetHeadCenter(note), StaffCanvas.GetStemEnd(note.Rhythm, note.Line, stemUp)), stemUp);
                }

                WidenGap(group[^1].Item);
                start += length;
            }
        }

        // Miejsce na kreskę jest od początku, więc postawienie jej niczego nie przesuwa
        private void WidenGap(SheetNote item)
        {
            const double lineGap = 2.8;
            if (item.Gap is { Kind: SheetGapKind.Line })
            {
                _pendingGap = Math.Max(_pendingGap, lineGap);
            }
        }

        private void AddTriplet(SheetNote item, (double X, double Line) stemEnd, bool stemUp)
        {
            const double gap = 0.2;
            if (item.Note.IsTriplet)
            {
                var top = stemUp ? stemEnd.Line + gap + StaffCanvas.TripletHeight : stemEnd.Line - gap;
                _triplets.Add(new PlacedTriplet(item, stemEnd.X, top));
                Include(new[] { top, top - StaffCanvas.TripletHeight });
            }
        }

        private void AddRest(SheetNote item)
        {
            AddPendingGap();
            MoveToOffset(item);
            var width = item.IsBlank ? BlankWidth : StaffCanvas.GetSymbolWidth(StaffCanvas.GetRestSymbol(item.Note.RhythmicValue.Name));
            _notes.Add(new PlacedNote(item, _bass, "brak", _position, width) { StemUp = true, End = _position + width });
            _position += width;
            _pendingGap = GetGapAfter(item.Note.RhythmicValue);
        }

        // Dalszy ciąg taktu w następnej linii nie zaczyna się od jego pierwszej nuty
        private void MoveToOffset(SheetNote item)
        {
            if (_openBar is not { IsBeginning: true } bar)
            {
                return;
            }

            if (ReferenceEquals(item, bar.Source.Notes[0]))
            {
                _firstNote = _position;
            }

            _position = Math.Max(_position, _firstNote + item.Offset);
        }

        private void CloseBar()
        {
            if (_openBar is { } bar)
            {
                _bars.Add(new PlacedBar(bar.Source, bar.Start, _position, bar.IsBeginning));
                _openBar = null;
            }
        }

        public void AddBarLine(SheetBarLine kind, double gapAfter)
        {
            if (kind == SheetBarLine.None)
            {
                // Takt bez nut albo z dalszym ciągiem w następnej linii
                _position = _notes.Count == 0 ? _position : _notes[^1].End + GapBeforeLineEnd;
                CloseBar();
                return;
            }

            _pendingGap = Math.Max(_pendingGap, MinGapBeforeBarLine);
            AddPendingGap();
            if (_openBar is { IsBeginning: true } bar)
            {
                _position = Math.Max(_position, bar.Start + bar.Source.MinWidth);
            }

            CloseBar();
            _barLines.Add((_position, kind));
            _position += (kind == SheetBarLine.Final ? 10 : 2) * LineThickness;
            _pendingGap = gapAfter;
        }

        public StaffLayout Build()
        {
            var ties = CreateTies().ToList();
            Include(ties.Select(tie => tie.IsAbove ? tie.Line + tie.Height : tie.Line - tie.Height));
            return new StaffLayout(_symbols, _notes, _intervals, _barLines, _beamGroups, ties, _position)
            {
                Bars = _bars,
                Triplets = _triplets,
                IsRhythmOnly = _isRhythmOnly,
                Highest = _highest,
                Lowest = _lowest
            };
        }

        private void AddMetre(Metre metre)
        {
            _position += GapBeforeMetre;
            var beats = GetDigits(metre.Beats);
            var unit = GetDigits(metre.Unit);
            var width = Math.Max(beats.Sum(StaffCanvas.GetSymbolWidth), unit.Sum(StaffCanvas.GetSymbolWidth));
            AddDigits(beats, topLine: 5, width);
            AddDigits(unit, topLine: 3, width);
            _position += width;
        }

        private static IReadOnlyList<string> GetDigits(int number) =>
            number.ToString(CultureInfo.InvariantCulture).Select(digit => $"metrum_{digit}").ToList();

        private void AddDigits(IReadOnlyList<string> digits, double topLine, double width)
        {
            var x = _position + (width - digits.Sum(StaffCanvas.GetSymbolWidth)) / 2;
            foreach (var digit in digits)
            {
                _symbols.Add((digit, topLine, x));
                x += StaffCanvas.GetSymbolWidth(digit);
            }
        }

        private void AddRhythmicNote(SignedNote note, bool stemUp, bool isBeamed, Func<MusicNote, double> getCaptionWidth)
        {
            AddPendingGap();
            MoveToOffset(note.Item);
            var music = note.Item.Note;
            var value = music.RhythmicValue;
            var symbolWidth = StaffCanvas.GetSymbolWidth(StaffCanvas.GetNoteSymbol(isBeamed ? StaffCanvas.NoteHead : value.Name, stemUp));

            // Chorągiewka i kropka nie przesuwają podpisu, a następną nutę dopiero wtedy, gdy by na nią zachodziły
            var width = GetSignWidth(note.Sign)
                + (value.Flags > 0 ? StaffCanvas.GetSymbolWidth(StaffCanvas.GetNoteSymbol(StaffCanvas.NoteHead, stemUp)) : symbolWidth);

            // Miejsce na podpis zostaje też wtedy, gdy podpisy są wyłączone, żeby ich pokazanie nie przesuwało nut
            if (note.Item.Caption is null)
            {
                var captionWidth = getCaptionWidth(music);
                _position = Math.Max(_position, _captionEnd + GapBetweenCaptions + (captionWidth - width) / 2);
                _captionEnd = _position + (width + captionWidth) / 2;
            }

            var end = _position + GetSignWidth(note.Sign) + symbolWidth + (music.IsDotted ? GapBeforeDot + StaffCanvas.DotSize : 0);
            _notes.Add(new PlacedNote(note.Item, _bass, note.Sign, _position, width) { StemUp = stemUp, IsBeamed = isBeamed, End = end });
            if (!isBeamed && value.Duration < RhythmicValue.All[0].Duration)
            {
                Include(new[] { StaffCanvas.GetStemEnd(value.Name, GetLine(note), stemUp) });
            }

            _position += width;
            _pendingGap = Math.Max(GetGapAfter(value) + (music.IsDotted ? GapAfterDot : 0), end + MinGapAfterFlag - _position);
        }

        private static double GetGapAfter(RhythmicValue value) => value.Name switch
        {
            "cwiercnuta" => 2.1,
            "osemka" => 1.65,
            "szesnastka" => 1.35,
            "trzydziestodwojka" => 1.15,
            "szescdziesiecioczworka" => 1,
            _ => GapAfterNote
        };

        private IEnumerable<PlacedTie> CreateTies()
        {
            for (var index = 0; index < _notes.Count; index++)
            {
                var note = _notes[index];
                var next = index + 1 < _notes.Count ? _notes[index + 1] : null;
                if (index == 0 && note.Item.IsTiedFromPrevious)
                {
                    // Początek łuku został w poprzedniej linii
                    yield return CreateTie(note, GetHeadCenter(note) - 2, GetHeadCenter(note), note.StemUp == false);
                }

                if (note.Item.IsTiedToNext)
                {
                    // Łuk, którego druga nuta jest w następnej linii albo nie jest jeszcze wpisana, zostaje krótki
                    const double openLength = 3;
                    var end = next?.Item.IsTiedFromPrevious == true ? GetHeadCenter(next) : Math.Min(_position, GetHeadCenter(note) + openLength);
                    yield return CreateTie(note, GetHeadCenter(note), end, note.StemUp == false || next?.StemUp == false);
                }
            }
        }

        // Łuk zaczyna się i kończy tuż nad główką albo pod nią
        private static PlacedTie CreateTie(PlacedNote note, double start, double end, bool isAbove) =>
            new(note.Item, start + 0.2, end - 0.2, note.Line + (isAbove ? 0.75 : -0.75), isAbove);

        private static double GetHeadCenter(PlacedNote note) => note.X + (GetSignWidth(note.Sign) + note.Width) / 2;

        private double GetLine(SignedNote note) => StaffCanvas.EffectiveLineNumber(note.Item.Note.Number, _bass, out _);

        private static double GetSignWidth(string sign) => sign == "brak" ? 0 : StaffCanvas.GetSymbolWidth(sign) + GapAfterAccidental;

        private void Include(IEnumerable<double> lines)
        {
            foreach (var line in lines)
            {
                _highest = Math.Max(_highest, line);
                _lowest = Math.Min(_lowest, line);
            }
        }

        private void AddPendingGap()
        {
            _position += _pendingGap;
            _pendingGap = 0;
        }
    }

    // KS2 RysujZnakiPrzykluczowe: oktawa dwukreślna lub mała, a zbyt wysokie znaki o oktawę niżej
    internal static double KeySignLine(string letter, string sign, bool bass)
    {
        var number = Array.IndexOf(new[] { "c", "d", "e", "f", "g", "a", "h" }, letter) + (bass ? 16 : 30);
        var line = StaffCanvas.LineNumber(number, bass);
        var highest = (bass ? 4 : 5) + (sign == "krzyzyk" ? 0.5 : 0);
        return line > highest ? line - 3.5 : line;
    }

    // KS2 WysokoscLinii_system_a; top to wysokość górnej (piątej) linii
    private static double LineY(double top, double line, double spacing) => top + (5 - line) * spacing;

    /// <summary>Tła i numery taktów, a przy okazji miejsca, w które można klikać.</summary>
    private void DrawBars(DrawingContext context, StaffLayout layout, double top, VerticalExtent extent, double spacing)
    {
        double X(double position) => SideMargin + position * spacing;
        foreach (var bar in layout.Bars)
        {
            var area = new Rect(
                new Point(X(bar.Start), LineY(top, extent.TopLine, spacing)), new Point(X(bar.End), LineY(top, extent.BottomLine, spacing)));
            if (bar.Source.Background is { } background)
            {
                context.DrawRectangle(new SolidColorBrush(Color.Parse(background)), null, area, 6, 6);
            }

            if (bar is { IsBeginning: true, Source.Number: { } barNumber })
            {
                var number = new FormattedText(
                    barNumber.ToString(CultureInfo.InvariantCulture), CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                    new Typeface(TextElement.GetFontFamily(this), FontStyle.Normal, FontWeight.SemiBold), BarNumberSize * spacing, BarNumberBrush);
                context.DrawText(number, new Point(area.Left + 2, area.Top - number.Height));
            }

            if (bar.Source.Index is { } index)
            {
                _barAreas.Add((index, area, top, bar.Source.Bass, layout.IsRhythmOnly, null));
            }
        }
    }

    private static double GetThickness(double spacing) => Math.Max(1, spacing * LineThickness);

    // Podpis odległości stoi w połowie drogi do następnej nuty, a na końcu linii przy tej
    private static double GetCaptionCenter(StaffLayout layout, int index)
    {
        var placed = layout.Notes[index];
        var next = placed.Item.IsCaptionBetween && index + 1 < layout.Notes.Count ? layout.Notes[index + 1] : placed;
        return (placed.X + next.X + next.Width) / 2;
    }

    /// <summary>
    /// Podpisy odległości między szesnastkami maleją, żeby się nie stykały. Pojawiają się dopiero po odpowiedzi, więc nie mogą rozsunąć nut.
    /// </summary>
    private double GetBetweenCaptionScale(StaffLayout layout)
    {
        const double measuredSize = 100;
        var captions = Enumerable.Range(0, layout.Notes.Count)
            .Where(index => layout.Notes[index].Item is { IsCaptionBetween: true, Caption.Length: > 0 })
            .Select(index => (
                Center: GetCaptionCenter(layout, index),
                Width: CreateText(layout.Notes[index].Item.Caption!, measuredSize, FontWeight.Bold).Width * SignatureSize / measuredSize))
            .ToList();
        return captions
            .Zip(captions.Skip(1), (left, right) => (right.Center - left.Center - GapBetweenCaptions) / ((left.Width + right.Width) / 2))
            .Append(1)
            .Min();
    }

    private void DrawStaff(DrawingContext context, StaffLayout layout, double top, double signatureLine, double spacing)
    {
        var thickness = GetThickness(spacing);
        var linePen = new Pen(Brushes.Black, thickness);

        double X(double position) => SideMargin + position * spacing;
        double Y(double line) => LineY(top, line, spacing);

        void DrawCaption(string caption, double center, double scale = 1)
        {
            var text = CreateText(caption, SignatureSize * scale * spacing, FontWeight.Bold);
            context.DrawText(text, new Point(X(center) - text.Width / 2, Y(signatureLine)));
        }

        if (SelectNoteCommand is not null && ShowNotes)
        {
            foreach (var placed in layout.Notes)
            {
                if (placed.Item is not { IsVisible: true, Index: { } index })
                {
                    continue;
                }

                // Zaznaczenie nad wysoką nutą w pierwszej linii kończy się na brzegu arkusza, żeby było widać całą ramkę
                var (bottom, highest) = placed.Item.IsBlank ? (0.9, 5.1) : placed.GetVerticalRange();
                var area = new Rect(
                    new Point(X(placed.X - SelectionMargin), Math.Max(ActivePen.Thickness / 2, Y(highest))),
                    new Point(X(Math.Max(placed.End, placed.X + placed.Width) + SelectionMargin), Y(bottom)));
                _noteAreas.Add((index, area));
                if (placed.Item.IsActive || index == _hoveredIndex)
                {
                    context.DrawRectangle(
                        placed.Item.IsActive ? ActiveBrush : HoverBrush, placed.Item.IsActive ? ActivePen : null, area, 6, 6);
                }
            }
        }

        DrawGaps(context, layout, X, Y);
        for (var line = 1; line <= 5; line++)
        {
            if (line == 3 || !layout.IsRhythmOnly)
            {
                context.DrawLine(linePen, new Point(X(0), Y(line)), new Point(X(layout.End), Y(line)));
            }
        }

        foreach (var (code, line, x) in layout.Symbols)
        {
            StaffCanvas.DrawSymbol(context, code, X(x), line, spacing, Y);
        }

        var betweenScale = ShowNames ? GetBetweenCaptionScale(layout) : 1;
        for (var index = 0; index < layout.Notes.Count; index++)
        {
            var placed = layout.Notes[index];
            var (item, bass, sign, x, width) = placed;
            var note = item.Note;
            if (item.IsBlank)
            {
                var area = new Rect(new Point(X(x), Y(4.6)), new Point(X(x + width), Y(1.4)));
                context.DrawRectangle(Brushes.White, BlankPen, area, 6, 6);
                var text = new FormattedText(
                    "?", CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                    new Typeface(TextElement.GetFontFamily(this), FontStyle.Normal, FontWeight.Bold), 2 * spacing, PlaceBrush);
                context.DrawText(text, new Point(area.Center.X - text.Width / 2, area.Center.Y - text.Height / 2));
                continue;
            }

            if (placed.IsRest)
            {
                if (ShowNotes && item.IsVisible)
                {
                    StaffCanvas.DrawSymbol(
                        context, StaffCanvas.GetRestSymbol(note.RhythmicValue.Name), X(x), 0, spacing, Y, item.Color is null ? null : GetBrush(item));
                }

                continue;
            }

            if (ShowNotes && item.IsVisible)
            {
                StaffCanvas.DrawNote(
                    context, note.Number, sign, placed.Rhythm, bass, X(x), spacing, Y, linePen,
                    item.Color is null && !item.IsHighlighted ? null : GetBrush(item), placed.StemUp, drawOctaveMark: placed.StemUp is null);
                if (note.IsDotted)
                {
                    // Kropka nuty leżącej na linii stoi w polu nad nią
                    var isOnLine = placed.Line % 1 == 0;
                    StaffCanvas.DrawDot(
                        context, GetBrush(item), X(placed.End - StaffCanvas.DotSize), Y(placed.Line + (isOnLine ? 0.5 : 0)), spacing);
                }
            }

            if (ShowNames && item.Caption is { } caption)
            {
                DrawCaption(caption, GetCaptionCenter(layout, index), item.IsCaptionBetween ? betweenScale : 1);
            }
            else if (ShowNames)
            {
                StaffCanvas.DrawSignature(
                    context, note, NoteNameMode.Letter, TextElement.GetFontFamily(this), Brushes.Black,
                    X(x + width / 2), Y(signatureLine), SignatureSize * spacing, spacing);
            }
        }

        foreach (var interval in layout.Intervals)
        {
            if (ShowNotes && interval.Single is { } single)
            {
                StaffCanvas.DrawNote(
                    context, single.Item.Note.Number, single.Sign, single.Rhythm, single.Bass, X(single.X), spacing, Y, linePen);
            }
            else if (ShowNotes && interval.Lower.IsVisible)
            {
                interval.Drawing.Draw(context, X(interval.X), spacing, Y, linePen);
            }

            if (ShowNames)
            {
                DrawCaption(interval.Lower.Caption ?? string.Empty, interval.X + interval.Width / 2);
            }
        }

        if (ShowNotes && layout.Notes.All(note => note.Item.IsVisible))
        {
            foreach (var group in layout.BeamGroups)
            {
                group.Draw(context, GetBrush, X, Y);
            }

            foreach (var triplet in layout.Triplets)
            {
                StaffCanvas.DrawTriplet(context, GetBrush(triplet.Item), X(triplet.X), Y(triplet.Top), spacing);
            }

            foreach (var tie in layout.Ties)
            {
                DrawTie(context, GetBrush(tie.Item), tie, X, Y);
            }

            DrawOctaveMarks(context, layout, X, Y, spacing, linePen);
        }

        // KS2 RysujKreskeTaktowa
        foreach (var (x, kind) in layout.BarLines)
        {
            void DrawBar(double offset, double barWidth) => context.FillRectangle(
                Brushes.Black,
                layout.IsRhythmOnly
                    ? new Rect(X(x) + offset * thickness, Y(4.5), barWidth * thickness, 3 * spacing)
                    : new Rect(X(x) + offset * thickness, Y(5) - thickness / 2, barWidth * thickness, StaffHeight * spacing + thickness));

            DrawBar(0, 2);
            if (kind == SheetBarLine.Final)
            {
                DrawBar(4, 6);
            }
        }
    }

    /// <summary>Miejsca między nutami: kreski ucznia, a tam, gdzie można kliknąć, jasne ślady kreski albo belki.</summary>
    private void DrawGaps(DrawingContext context, StaffLayout layout, Func<double, double> toX, Func<double, double> toY)
    {
        for (var index = 0; index < layout.Notes.Count; index++)
        {
            var placed = layout.Notes[index];
            if (placed.Item.Gap is not { } gap)
            {
                continue;
            }

            var next = index + 1 < layout.Notes.Count ? layout.Notes[index + 1] : null;
            var (start, end) = (placed.X + placed.Width / 2, next is null ? layout.End : next.X + next.Width / 2);
            var area = new Rect(new Point(toX(start), toY(Math.Max(7, layout.Highest))), new Point(toX(end), toY(0.5)));
            var isActive = gap.Index is not null && SelectGapCommand is not null;
            if (isActive)
            {
                _gapAreas.Add((gap.Index!.Value, area));
            }

            if (gap.IsWrong || (isActive && gap.Index == _hoveredGap))
            {
                context.DrawRectangle(gap.IsWrong ? WrongBrush : HoverBrush, null, area, 6, 6);
            }

            if (gap.Kind == SheetGapKind.Line)
            {
                // Na końcu wiersza kreska stoi na jego brzegu
                var x = toX(next is null ? layout.End : (Math.Max(placed.End, placed.X + placed.Width) + next.X) / 2);
                if (gap.IsSet)
                {
                    context.DrawLine(new Pen(GetBrush(gap.Color), 3), new Point(x, toY(5)), new Point(x, toY(1)));
                }
                else if (isActive)
                {
                    context.DrawLine(BlankPen, new Point(x, toY(4.6)), new Point(x, toY(1.4)));
                }
            }
            else if (isActive && placed.Item.BeamsToNext == 0 && next is not null)
            {
                const double stemTop = 6.6;
                context.DrawLine(
                    BlankPen, new Point(toX(placed.X + placed.Width + 0.4), toY(stemTop)), new Point(toX(next.X + next.Width - 0.4), toY(stemTop)));
            }
        }
    }

    private static IBrush GetBrush(string? color) => GetBrush(new SheetNote(new MusicNote(0), Color: color));

    private static IBrush GetBrush(SheetNote note)
    {
        if (note.Color is not { } color)
        {
            return note.IsHighlighted ? Brushes.Red : Brushes.Black;
        }

        if (!NoteBrushes.TryGetValue(color, out var brush))
        {
            brush = new SolidColorBrush(Color.Parse(color)).ToImmutable();
            NoteBrushes[color] = brush;
        }

        return brush;
    }

    // Łuk jest najgrubszy pośrodku
    private static void DrawTie(DrawingContext context, IBrush brush, PlacedTie tie, Func<double, double> toX, Func<double, double> toY)
    {
        const double thickness = 0.2;
        var length = tie.End - tie.Start;
        Point ToPoint(double part, double height) => new(toX(tie.Start + part * length), toY(tie.Line + (tie.IsAbove ? height : -height)));

        // Krzywa Béziera sięga do trzech czwartych wysokości punktów sterujących
        var outer = tie.Height * 4 / 3;
        var inner = (tie.Height - thickness) * 4 / 3;
        var geometry = new StreamGeometry();
        using (var stream = geometry.Open())
        {
            stream.BeginFigure(ToPoint(0, 0), isFilled: true);
            stream.CubicBezierTo(ToPoint(0.2, outer), ToPoint(0.8, outer), ToPoint(1, 0));
            stream.CubicBezierTo(ToPoint(0.78, inner), ToPoint(0.22, inner), ToPoint(0, 0));
            stream.EndFigure(isClosed: true);
        }

        context.DrawGeometry(brush, null, geometry);
    }

    // Gęste nuty mają jeden wspólny przenośnik, bo osobne zachodziłyby na siebie. Nie sięga on sąsiednich nut, których nie dotyczy.
    private static void DrawOctaveMarks(
        DrawingContext context, StaffLayout layout, Func<double, double> toX, Func<double, double> toY, double spacing, IPen linePen)
    {
        const double markWidth = StaffCanvas.OctaveMarkBefore + StaffCanvas.OctaveMarkAfter;
        const double minGap = 0.3;
        int GetTransfer(PlacedNote note)
        {
            StaffCanvas.EffectiveLineNumber(note.Item.Note.Number, note.Bass, out var transfer);
            return transfer;
        }

        var notes = layout.Notes.Where(note => note.StemUp is not null).ToList();
        for (var index = 0; index < notes.Count; index++)
        {
            var transfer = GetTransfer(notes[index]);
            if (transfer == 0)
            {
                continue;
            }

            // Ósemka stoi przed nutą jak w KS2, a jeśli przeszkadza w tym poprzednia nuta, to dopiero przy niej
            var start = notes[index].X - StaffCanvas.OctaveMarkBefore;
            if (index > 0 && start < notes[index - 1].End + minGap)
            {
                start = notes[index].X;
            }

            while (index + 1 < notes.Count && GetTransfer(notes[index + 1]) == transfer && notes[index + 1].X - notes[index].X < markWidth)
            {
                index++;
            }

            var end = notes[index].X + StaffCanvas.OctaveMarkAfter;
            if (index + 1 < notes.Count)
            {
                end = Math.Min(end, notes[index + 1].X - minGap);
            }

            StaffCanvas.DrawOctaveMark(context, transfer, toX(start), toX(end), spacing, toY, linePen);
        }
    }

    private static void DrawMarks(DrawingContext context, SheetStaffRow row, StaffLayout layout, double top, double spacing)
    {
        var thickPen = new Pen(Brushes.Black, GetThickness(spacing) * 2);

        double X(double position) => SideMargin + position * spacing;
        double Y(double line) => LineY(top, line, spacing);

        // KS2 RysujDziubekPoltonowy
        foreach (var index in row.Semitones)
        {
            var note = layout.Notes[index];
            var start = note.X + note.Width - 1 / 3d;
            var end = layout.Notes[index + 1].X + 1 / 3d;
            var line = Math.Max(
                StaffCanvas.LineNumber(note.Item.Note.Number, note.Bass),
                StaffCanvas.LineNumber(layout.Notes[index + 1].Item.Note.Number, note.Bass)) - 1.4;
            var tip = new Point(X((start + end) / 2), Y(line - 1));
            DrawPolyline(context, thickPen, new Point(X(start), Y(line)), tip, new Point(X(end), Y(line)));
        }

        // KS2 RysujKlamreKwadratowa: oba końce przesunięte o pół szerokości ostatniej nuty
        foreach (var (first, last) in row.Brackets)
        {
            var half = layout.Notes[last].Width / 2;
            var start = X(layout.Notes[first].X + half);
            var end = X(layout.Notes[last].X + half);
            DrawPolyline(
                context, thickPen,
                new Point(start, Y(8.25)), new Point(start, Y(9)), new Point(end, Y(9)), new Point(end, Y(8.25)));
        }
    }

    private static void DrawPolyline(DrawingContext context, IPen pen, params Point[] points)
    {
        var geometry = new StreamGeometry();
        using (var stream = geometry.Open())
        {
            stream.BeginFigure(points[0], isFilled: false);
            foreach (var point in points.Skip(1))
            {
                stream.LineTo(point);
            }

            stream.EndFigure(isClosed: false);
        }

        context.DrawGeometry(null, pen, geometry);
    }

    private FormattedText CreateText(string text, double fontSize, FontWeight weight) => new(
        text,
        CultureInfo.CurrentCulture,
        FlowDirection.LeftToRight,
        new Typeface(TextElement.GetFontFamily(this), FontStyle.Normal, weight),
        fontSize,
        Brushes.Black);
}
