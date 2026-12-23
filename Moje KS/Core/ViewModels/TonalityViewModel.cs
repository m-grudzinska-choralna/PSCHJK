using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Materiały „Tonacje”: opcje i domyślne wartości jak w KS2 Parametry.Tonacje.</summary>
public partial class TonalityViewModel : ViewModelBase
{
    private const string TrebleClef = "wiolinowy";
    private const string BassClef = "basowy";
    private const string BothClefs = "wiolinowy i basowy";

    public IReadOnlyList<Tonality> Tonalities => Tonality.All;

    public IReadOnlyList<string> Clefs { get; } = new[] { TrebleClef, BassClef, BothClefs };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Rows), nameof(AreMinorVariantsVisible))]
    private Tonality _selectedTonality = Tonality.All.First(tonality => tonality.Name == "C-dur");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Rows))]
    private string _selectedClef = TrebleClef;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Rows))]
    private bool _showTitles = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Rows))]
    private bool _showTetrachords = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Rows))]
    private bool _showSemitones = true;

    [ObservableProperty]
    private bool _showNames = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Rows))]
    private bool _showKeySigns;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Rows))]
    private bool _showNatural = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Rows))]
    private bool _showHarmonic;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Rows))]
    private bool _showDorian;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Rows))]
    private bool _showMelodic;

    /// <summary>Odmiany dorycka i melodyczna dotyczą tylko tonacji molowych.</summary>
    public bool AreMinorVariantsVisible => !SelectedTonality.IsMajor;

    public IReadOnlyList<SheetRow> Rows
    {
        get
        {
            var variants = new List<ScaleVariant>();
            void AddIf(bool selected, ScaleVariant variant)
            {
                if (selected)
                {
                    variants.Add(variant);
                }
            }

            AddIf(ShowNatural, ScaleVariant.Natural);
            AddIf(ShowHarmonic, ScaleVariant.Harmonic);
            AddIf(ShowDorian, ScaleVariant.Dorian);
            AddIf(ShowMelodic, ScaleVariant.Melodic);
            return TonalitySheet.Create(SelectedTonality, new TonalitySheetOptions(
                SelectedClef != BassClef, SelectedClef != TrebleClef,
                ShowTitles, ShowTetrachords, ShowSemitones, ShowKeySigns, variants));
        }
    }

    /// <summary>Następna lub poprzednia tonacja z listy, na końcach listy z zawinięciem.</summary>
    public void Move(bool previous)
    {
        var index = Tonality.All.TakeWhile(tonality => tonality != SelectedTonality).Count();
        SelectedTonality = Tonality.All[(index + (previous ? -1 : 1) + Tonality.All.Count) % Tonality.All.Count];
    }
}
