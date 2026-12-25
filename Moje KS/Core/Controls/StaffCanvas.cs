using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <summary>
/// Rysuje pięciolinię z jedną nutą albo z kilkoma nutami i podpisami (<see cref="Notes"/>) według algorytmu KS2 (Rysowanie.RysujNute, RysujSymbol, RysujPodpisNuty).
/// Numer linii: linia 1 = dolna linia pięciolinii, linia 5 = górna.
/// </summary>
public sealed class StaffCanvas : Control
{
    private const double SignatureGapAfterAccidental = 0.3;
    private const double FirstNotePosition = 6;
    private const double NoteDistance = 7;
    private const double SignatureFontFactor = 1.7;
    private const double SignatureHeight = 2.4;
    private const double PointsToPixels = 96d / 72d;

    /// <summary>Główka bez laski: nuta w grupie rytmicznej ma laskę sięgającą do belki.</summary>
    internal const string NoteHead = "glowka";

    /// <summary>Średnica kropki przedłużającej nutę, w odstępach między liniami.</summary>
    internal const double DotSize = 0.42;

    /// <summary>Zasięg przenośnika oktawowego przed lewym brzegiem nuty i za nim, w odstępach między liniami.</summary>
    internal const double OctaveMarkBefore = 2;
    internal const double OctaveMarkAfter = 2.8;

    private static readonly IBrush SignatureBrush = new SolidColorBrush(Color.Parse("#1257A8")).ToImmutable();

    private static readonly Dictionary<string, Bitmap> Images = new();

    private sealed record ImageInfo(string File, double Factor, double Offset);

    private static readonly Dictionary<string, ImageInfo> ImageInfos = new()
    {
        ["klucz_g"] = new("klucz__g", 8, 7.3),
        ["klucz_f"] = new("klucz_f", 3.05, 5),
        ["cala_nuta"] = new("cala_nuta", 5.08, 4.44),
        ["polnuta_w_gore"] = new("polnuta_w_gore", 3.7, 3.2),
        ["cwiercnuta_w_gore"] = new("cwiercnuta_w_gore", 3.7, 3.2),
        ["osemka_w_gore"] = new("osemka_w_gore", 3.7, 3.2),
        ["szesnastka_w_gore"] = new("szesnastka_w_gore", 3.7, 3.2),
        ["polnuta_w_dol"] = new("polnuta_w_dol", 3.7, 0.5),
        ["cwiercnuta_w_dol"] = new("cwiercnuta_w_dol", 3.7, 0.5),
        ["osemka_w_dol"] = new("osemka_w_dol", 3.7, 0.5),
        ["szesnastka_w_dol"] = new("szesnastka_w_dol", 3.7, 0.5),

        // Nut krótszych od szesnastki nie ma w KS2; każda następna chorągiewka przedłuża laskę
        ["trzydziestodwojka_w_gore"] = new("trzydziestodwojka_w_gore", 4.447, 3.947),
        ["szescdziesiecioczworka_w_gore"] = new("szescdziesiecioczworka_w_gore", 5.195, 4.695),
        ["trzydziestodwojka_w_dol"] = new("trzydziestodwojka_w_dol", 4.451, 0.5),
        ["szescdziesiecioczworka_w_dol"] = new("szescdziesiecioczworka_w_dol", 5.202, 0.5),
        ["glowka_w_gore"] = new("glowka_w_gore", 0.997, 0.497),
        ["glowka_w_dol"] = new("glowka_w_dol", 1.005, 0.5),
        ["bemol"] = new("bemol", 2.4, 1.8),
        ["krzyzyk"] = new("krzyzyk", 2.4, 1.2),
        ["podwojny_bemol"] = new("podwojny_bemol", 2.4, 1.8),
        ["podwojny_krzyzyk"] = new("podwojny_krzyzyk", 1, 0.5),
        ["kasownik"] = new("kasownik", 2.4, 1.2),
        ["pauza_calonutowa_z_linia"] = new("pauza_calonutowa_z_linia", 0.75, 4),
        ["pauza_polnutowa_z_linia"] = new("pauza_polnutowa_z_linia", 0.75, 3.75),
        ["pauza_cwiercnutowa"] = new("pauza_cwiercnutowa", 2.9, 4.6),
        ["pauza_osemkowa"] = new("pauza_osemkowa", 1.8, 3.8),
        ["pauza_szesnastkowa"] = new("pauza_szesnastkowa", 2.8, 3.77),
        ["metrum_1"] = new("metrum_1", 2, 0),
        ["metrum_2"] = new("metrum_2", 2, 0),
        ["metrum_3"] = new("metrum_3", 2, 0),
        ["metrum_4"] = new("metrum_4", 2, 0),
        ["metrum_5"] = new("metrum_5", 2, 0),
        ["metrum_6"] = new("metrum_6", 2, 0),
        ["metrum_7"] = new("metrum_7", 2, 0),
        ["metrum_8"] = new("metrum_8", 2, 0),
        ["metrum_9"] = new("metrum_9", 2, 0)
    };

    public static readonly StyledProperty<string> ClefProperty =
        AvaloniaProperty.Register<StaffCanvas, string>(nameof(Clef), "wiolinowy");

    public static readonly StyledProperty<string> NoteProperty =
        AvaloniaProperty.Register<StaffCanvas, string>(nameof(Note), "C4");

    public static readonly StyledProperty<string> AnswerProperty =
        AvaloniaProperty.Register<StaffCanvas, string>(nameof(Answer), "C4");

    public static readonly StyledProperty<string> AccidentalProperty =
        AvaloniaProperty.Register<StaffCanvas, string>(nameof(Accidental), "none");

    /// <summary>Znak chromatyczny obowiązujący dla tej nuty przed jej narysowaniem (nazwy KS2: brak, bemol, krzyzyk, podwojny_bemol, podwojny_krzyzyk).</summary>
    public static readonly StyledProperty<string> PreviousAccidentalProperty =
        AvaloniaProperty.Register<StaffCanvas, string>(nameof(PreviousAccidental), "brak");

    public static readonly StyledProperty<string> RhythmProperty =
        AvaloniaProperty.Register<StaffCanvas, string>(nameof(Rhythm), "cala_nuta");

    public static readonly StyledProperty<bool> ShowAnswersProperty =
        AvaloniaProperty.Register<StaffCanvas, bool>(nameof(ShowAnswers));

    public static readonly StyledProperty<NoteNameMode> NameModeProperty =
        AvaloniaProperty.Register<StaffCanvas, NoteNameMode>(nameof(NameMode));

    /// <summary>Nuty rysowane jedna za drugą, podpisane przy włączonym <see cref="ShowAnswers"/>. Zastępują <see cref="Note"/>.</summary>
    public static readonly StyledProperty<IReadOnlyList<MusicNote>?> NotesProperty =
        AvaloniaProperty.Register<StaffCanvas, IReadOnlyList<MusicNote>?>(nameof(Notes));

    public string Clef
    {
        get => GetValue(ClefProperty);
        set => SetValue(ClefProperty, value);
    }

    public string Note
    {
        get => GetValue(NoteProperty);
        set => SetValue(NoteProperty, value);
    }

    public string Answer
    {
        get => GetValue(AnswerProperty);
        set => SetValue(AnswerProperty, value);
    }

    public string Accidental
    {
        get => GetValue(AccidentalProperty);
        set => SetValue(AccidentalProperty, value);
    }

    public string PreviousAccidental
    {
        get => GetValue(PreviousAccidentalProperty);
        set => SetValue(PreviousAccidentalProperty, value);
    }

    public string Rhythm
    {
        get => GetValue(RhythmProperty);
        set => SetValue(RhythmProperty, value);
    }

    public bool ShowAnswers
    {
        get => GetValue(ShowAnswersProperty);
        set => SetValue(ShowAnswersProperty, value);
    }

    public NoteNameMode NameMode
    {
        get => GetValue(NameModeProperty);
        set => SetValue(NameModeProperty, value);
    }

    public IReadOnlyList<MusicNote>? Notes
    {
        get => GetValue(NotesProperty);
        set => SetValue(NotesProperty, value);
    }

    public StaffCanvas()
    {
        AffectsRender<StaffCanvas>(
            ClefProperty,
            NoteProperty,
            AnswerProperty,
            AccidentalProperty,
            PreviousAccidentalProperty,
            RhythmProperty,
            ShowAnswersProperty,
            NameModeProperty,
            NotesProperty);
        ClipToBounds = true;
        MinHeight = 260;
    }

    // KS2 Nuta.NumerLinii
    internal static double LineNumber(int noteNumber, bool bass) =>
        bass ? (noteNumber - 23) / 2d + 6 : (noteNumber - 23) / 2d;

    // KS2 Nuta.NumerLiniiEfektywny
    internal static double EffectiveLineNumber(int noteNumber, bool bass, out int transfer)
    {
        var line = LineNumber(noteNumber, bass);
        transfer = 0;
        if (!bass && line >= 9.5)
        {
            line -= 3.5;
            transfer = 1;
        }

        if (bass && line <= -5)
        {
            line += 3.5;
            transfer = -1;
        }

        return line;
    }

    private static string ToKs2Sign(string accidental) => accidental switch
    {
        "flat" or "bemol" => "bemol",
        "sharp" or "krzyzyk" => "krzyzyk",
        "double-flat" or "podwojny_bemol" => "podwojny_bemol",
        "double-sharp" or "podwojny_krzyzyk" => "podwojny_krzyzyk",
        _ => "brak"
    };

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var bounds = Bounds;
        var isBassClef = Clef == "basowy";
        var notes = Notes;

        var supportedNotes = isBassClef ? NoteRangeSettings.BassNotes : NoteRangeSettings.TrebleNotes;
        var lowestNumber = NoteRangeSettings.NoteNumber(supportedNotes[0]);
        var highestNumber = NoteRangeSettings.NoteNumber(supportedNotes[^1]);

        var topLine = 5d;
        var bottomLine = 1d;
        var topTransfer = false;
        var bottomTransfer = false;
        for (var number = lowestNumber; number <= highestNumber; number++)
        {
            var supportedLine = EffectiveLineNumber(number, isBassClef, out var supportedTransfer);
            topTransfer |= supportedTransfer == 1;
            bottomTransfer |= supportedTransfer == -1;
            topLine = Math.Max(topLine, supportedLine + (supportedLine < 3 ? 3.2 : 0.5));
            bottomLine = Math.Min(bottomLine, supportedLine < 3 ? supportedLine - 0.5 : supportedLine - 3.2);
        }

        if (topTransfer)
        {
            topLine = Math.Max(topLine, 9.5 + 1.2);
        }

        if (bottomTransfer)
        {
            bottomLine = Math.Min(bottomLine, -4.5 - 1.3);
        }

        var clefInfo = ImageInfos[isBassClef ? "klucz_f" : "klucz_g"];
        topLine = Math.Max(topLine, clefInfo.Offset);
        bottomLine = Math.Min(bottomLine, clefInfo.Offset - clefInfo.Factor);

        // Miejsce na podpisy (KS2 wysokosc_podpisow_l): pod nutami w kluczu wiolinowym, nad nutami w basowym.
        // Rezerwowane także przed odpowiedzią, żeby pięciolinia nie zmieniała skali.
        var signatureLine = 0d;
        if (notes is not null)
        {
            if (isBassClef)
            {
                topLine += SignatureHeight;
                signatureLine = topLine;
            }
            else
            {
                signatureLine = bottomLine;
                bottomLine -= SignatureHeight;
            }
        }

        var topExtent = topLine - 3 + 0.3;
        var bottomExtent = 3 - bottomLine + 0.3;
        var spacing = Math.Max(6, Math.Min((bounds.Width - 40) / 18, bounds.Height / (topExtent + bottomExtent)));
        var centerY = topExtent * spacing + Math.Max(0, bounds.Height - (topExtent + bottomExtent) * spacing) / 2;
        var left = spacing * 0.2;
        var right = Math.Max(left + spacing * 10, bounds.Width - spacing * 0.2);
        var linePen = new Pen(Brushes.Black, Math.Max(1, spacing * 0.09));

        double LineY(double line) => centerY - (line - 3) * spacing;

        for (var line = 1; line <= 5; line++)
        {
            context.DrawLine(linePen, new Point(left, LineY(line)), new Point(right, LineY(line)));
        }

        DrawSymbol(context, clefInfo, left, LineY(clefInfo.Offset), spacing, out _);

        var position = left + spacing * FirstNotePosition;
        if (notes is null)
        {
            var noteNumber = NoteRangeSettings.NoteNumber(Note);
            if (noteNumber < 0)
            {
                noteNumber = NoteRangeSettings.NoteNumber("C4");
            }

            var sign = Ks2AccidentalState.Effective(ToKs2Sign(Accidental), ToKs2Sign(PreviousAccidental));
            DrawNote(context, noteNumber, sign, Rhythm, isBassClef, position, spacing, LineY, linePen);
            return;
        }

        var accidentals = new Ks2AccidentalState();
        foreach (var note in notes)
        {
            var sign = accidentals.Resolve(note.Number, note.Ks2ChromaticSign);
            var width = DrawNote(context, note.Number, sign, note.RhythmicValue.Name, isBassClef, position, spacing, LineY, linePen);
            if (ShowAnswers)
            {
                DrawSignature(
                    context, note, NameMode, TextElement.GetFontFamily(this), SignatureBrush,
                    position + width / 2, LineY(signatureLine), SignatureFontFactor * spacing, spacing);
            }

            position += spacing * NoteDistance;
        }
    }

    /// <summary>Kod symbolu nuty; laska w górę poniżej środkowej linii, od niej wzwyż w dół.</summary>
    internal static string GetNoteSymbol(string rhythm, double line) => GetNoteSymbol(rhythm, stemUp: line < 3);

    internal static string GetNoteSymbol(string rhythm, bool stemUp) =>
        rhythm == "cala_nuta" ? rhythm : rhythm + (stemUp ? "_w_gore" : "_w_dol");

    /// <summary>Linia, na której kończy się laska nuty z główką na podanej linii.</summary>
    internal static double GetStemEnd(string rhythm, double line, bool stemUp)
    {
        var info = ImageInfos[GetNoteSymbol(rhythm, stemUp)];
        return line + info.Offset - (stemUp ? 0 : info.Factor);
    }

    // KS2 RysunekWierszaNutowego.RysujNute; zwraca szerokość nuty ze znakiem chromatycznym. Kolor nie dotyczy linii dodanych.
    // Kierunek laski wynika z położenia nuty, chyba że narzuca go grupa rytmiczna.
    internal static double DrawNote(
        DrawingContext context,
        int noteNumber,
        string effectiveSign,
        string rhythm,
        bool isBassClef,
        double position,
        double spacing,
        Func<double, double> lineY,
        IPen linePen,
        IBrush? brush = null,
        bool? stemUp = null,
        bool drawOctaveMark = true)
    {
        var numberLine = EffectiveLineNumber(noteNumber, isBassClef, out var transfer);

        var signWidth = 0d;
        var gapAfterSign = 0d;
        if (effectiveSign != "brak")
        {
            DrawSymbol(context, ImageInfos[effectiveSign], position, lineY(numberLine + ImageInfos[effectiveSign].Offset), spacing, out signWidth, brush);
            gapAfterSign = SignatureGapAfterAccidental * spacing;
        }

        var noteInfo = ImageInfos[GetNoteSymbol(rhythm, stemUp ?? numberLine < 3)];
        var noteX = position + signWidth + gapAfterSign;
        DrawSymbol(context, noteInfo, noteX, lineY(numberLine + noteInfo.Offset), spacing, out var noteWidth, brush);
        var totalWidth = signWidth + gapAfterSign + noteWidth;

        DrawLedgerLines(context, numberLine, noteX, noteX + noteWidth, spacing, lineY, linePen);

        if (transfer != 0 && drawOctaveMark)
        {
            DrawOctaveMark(
                context, transfer, position - OctaveMarkBefore * spacing, position + OctaveMarkAfter * spacing, spacing, lineY, linePen);
        }

        return totalWidth;
    }

    /// <summary>Linie dodane dla główki na podanej linii, wystające poza jej brzegi.</summary>
    internal static void DrawLedgerLines(
        DrawingContext context, double noteLine, double left, double right, double spacing, Func<double, double> lineY, IPen linePen)
    {
        if (noteLine is > 0 and <= 5)
        {
            return;
        }

        var farthest = (int)(noteLine * 2) / 2;
        var extension = SignatureGapAfterAccidental * spacing;
        var (first, last) = noteLine > 5 ? (6, farthest) : (farthest, 0);
        for (var line = first; line <= last; line++)
        {
            context.DrawLine(linePen, new Point(left - extension, lineY(line)), new Point(right + extension, lineY(line)));
        }
    }

    /// <summary>Przenośnik oktawowy nad nutami (transfer 1) albo pod nutami (-1).</summary>
    internal static void DrawOctaveMark(
        DrawingContext context, int transfer, double start, double end, double spacing, Func<double, double> lineY, IPen linePen)
    {
        var y = transfer == 1 ? lineY(9.5) : lineY(-4.5);
        var eight = new FormattedText("8", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Arial"), spacing * PointsToPixels, Brushes.Black);
        context.DrawText(eight, new Point(start, transfer == 1 ? y - 0.4 * spacing : y - 1.1 * spacing));

        var thickness = Math.Max(1, spacing * 0.09);
        var dotted = new Pen(Brushes.Black, thickness, new DashStyle(new double[] { 1, 2 }, 0));
        context.DrawLine(dotted, new Point(start + 1.3 * spacing, y), new Point(end - 0.4 * spacing, y));
        context.DrawLine(linePen, new Point(end - 0.4 * spacing, y), new Point(end, y));
        context.DrawLine(linePen, new Point(end, y), new Point(end, y + 0.3 * spacing * transfer));
    }

    /// <summary>Kropka przedłużająca nutę; x to jej lewy brzeg.</summary>
    internal static void DrawDot(DrawingContext context, IBrush brush, double x, double centerY, double spacing)
    {
        var radius = DotSize / 2 * spacing;
        context.DrawEllipse(brush, null, new Point(x + radius, centerY), radius, radius);
    }

    /// <summary>Wysokość cyfry nad triolą, w odstępach między liniami.</summary>
    internal const double TripletHeight = 1.15;

    /// <summary>Cyfra 3 przy trioli; <paramref name="x"/> to jej środek.</summary>
    internal static void DrawTriplet(DrawingContext context, IBrush brush, double x, double top, double spacing)
    {
        var (image, _) = GetSymbolImage("metrum_3");
        var size = new Size(image.Size.Width / image.Size.Height, 1) * (TripletHeight * spacing);
        DrawTintedSymbol(context, "metrum_3", brush, new Point(x - size.Width / 2, top), size.Height);
    }

    // KS2 Rysowanie.RysujSymbol
    private static void DrawSymbol(DrawingContext context, ImageInfo info, double x, double y, double spacing, out double width, IBrush? brush = null)
    {
        var image = GetImage(info.File);
        var height = spacing * info.Factor;
        width = image.Size.Width * height / image.Size.Height;
        var target = new Rect(x, y, width, height);
        if (brush is null)
        {
            context.DrawImage(image, new Rect(image.Size), target);
        }
        else
        {
            DrawTinted(context, image, brush, target);
        }
    }

    /// <summary>Rysuje symbol o kodzie KS2 na wysokości podanej linii.</summary>
    internal static void DrawSymbol(
        DrawingContext context, string code, double x, double line, double spacing, Func<double, double> lineY, IBrush? brush = null) =>
        DrawSymbol(context, ImageInfos[code], x, lineY(line + ImageInfos[code].Offset), spacing, out _, brush);

    /// <summary>Kod symbolu pauzy o wartości podanej nuty; najkrótsza jest szesnastkowa.</summary>
    internal static string GetRestSymbol(string rhythm) => rhythm switch
    {
        "cala_nuta" => "pauza_calonutowa_z_linia",
        "polnuta" => "pauza_polnutowa_z_linia",
        "cwiercnuta" => "pauza_cwiercnutowa",
        "osemka" => "pauza_osemkowa",
        "szesnastka" => "pauza_szesnastkowa",
        _ => throw new ArgumentOutOfRangeException(nameof(rhythm))
    };

    /// <summary>Jak daleko symbol sięga nad i pod linię, na której stoi.</summary>
    internal static (double Above, double Below) GetSymbolReach(string code) =>
        (ImageInfos[code].Offset, ImageInfos[code].Factor - ImageInfos[code].Offset);

    /// <summary>Szerokość symbolu o kodzie KS2 w odstępach między liniami.</summary>
    internal static double GetSymbolWidth(string code)
    {
        var (image, factor) = GetSymbolImage(code);
        return image.Size.Width * factor / image.Size.Height;
    }

    /// <summary>Szerokość podpisu literowego z numerem oktawy.</summary>
    internal static double GetSignatureWidth(MusicNote note, FontFamily fontFamily, double fontSize)
    {
        var (first, second) = CreateSignatureTexts(note, NoteNameMode.Letter, fontFamily, Brushes.Black, fontSize);
        return first.Width + second.Width;
    }

    private static (FormattedText Name, FormattedText Octave) CreateSignatureTexts(
        MusicNote note, NoteNameMode nameMode, FontFamily fontFamily, IBrush brush, double fontSize)
    {
        var octave = note.OctaveNumber;
        var isLetter = nameMode == NoteNameMode.Letter;
        var letterName = octave > 2 ? note.LetterName : note.LetterName.ToUpperInvariant();
        return (
            CreateSignatureText(isLetter ? letterName : note.SolmizationName, fontFamily, brush, fontSize),
            CreateSignatureText(
                isLetter && octave >= 4 ? (octave - 3).ToString(CultureInfo.InvariantCulture) : string.Empty,
                fontFamily, brush, fontSize * 0.65));
    }

    private static FormattedText CreateSignatureText(string text, FontFamily fontFamily, IBrush brush, double fontSize) => new(
        text,
        CultureInfo.CurrentCulture,
        FlowDirection.LeftToRight,
        new Typeface(fontFamily, FontStyle.Normal, FontWeight.Bold),
        fontSize,
        brush);

    // KS2 Rysowanie.RysujPodpisNuty; nazwa pełna (tylko w tej wersji) ma oktawę w drugim wierszu
    internal static void DrawSignature(
        DrawingContext context,
        MusicNote note,
        NoteNameMode nameMode,
        FontFamily fontFamily,
        IBrush brush,
        double centerX,
        double y,
        double fontSize,
        double spacing)
    {
        if (nameMode == NoteNameMode.Full)
        {
            var name = CreateSignatureText(note.LetterName, fontFamily, brush, fontSize * 0.65);
            var octaveName = CreateSignatureText(note.Octave.NoteName, fontFamily, brush, fontSize * 0.5);
            context.DrawText(name, new Point(centerX - name.Width / 2, y));
            context.DrawText(octaveName, new Point(centerX - octaveName.Width / 2, y + name.Height));
            return;
        }

        var (first, second) = CreateSignatureTexts(note, nameMode, fontFamily, brush, fontSize);
        var startX = centerX - (first.Width + second.Width) / 2;
        context.DrawText(first, new Point(startX, y));
        context.DrawText(second, new Point(startX + first.Width, y));

        // Oktawa kontra: jedno podkreślenie, subkontra: dwa
        var underlinePen = new Pen(brush, Math.Max(1, spacing * 0.12));
        for (var line = 0; line < 2 - note.OctaveNumber; line++)
        {
            var lineY = y + first.Baseline + spacing * (0.25 + 0.3 * line);
            context.DrawLine(underlinePen, new Point(startX, lineY), new Point(startX + first.Width, lineY));
        }
    }

    /// <summary>Obrazek symbolu o kodzie KS2 i jego wysokość w odstępach między liniami.</summary>
    internal static (Bitmap Image, double Factor) GetSymbolImage(string code)
    {
        var info = ImageInfos[code];
        return (GetImage(info.File), info.Factor);
    }

    /// <summary>Rysuje symbol o podanej wysokości w wybranym kolorze.</summary>
    internal static void DrawTintedSymbol(DrawingContext context, string code, IBrush brush, Point topLeft, double height)
    {
        var (image, _) = GetSymbolImage(code);
        DrawTinted(context, image, brush, new Rect(topLeft, new Size(image.Size.Width * height / image.Size.Height, height)));
    }

    private static void DrawTinted(DrawingContext context, Bitmap image, IBrush brush, Rect target)
    {
        using (context.PushOpacityMask(new ImageBrush(image) { Stretch = Stretch.Fill }, target))
        {
            context.FillRectangle(brush, target);
        }
    }

    private static Bitmap GetImage(string file)
    {
        if (!Images.TryGetValue(file, out var image))
        {
            using var stream = AssetLoader.Open(new Uri($"avares://KsztalcenieSluchu.Core/Assets/{file}.png"));
            image = new Bitmap(stream);
            Images[file] = image;
        }

        return image;
    }
}
