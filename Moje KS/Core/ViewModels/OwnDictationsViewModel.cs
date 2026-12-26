using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Ćwiczenie do otwarcia z dyktandem nauczyciela.</summary>
public sealed record OwnDictationButton(string Title, IRelayCommand Command);

/// <summary>Wczytane dyktando na liście.</summary>
public partial class OwnDictationRow : ObservableObject
{
    private readonly Action<OwnDictation> _change;
    private readonly Action<OwnDictation> _delete;

    public OwnDictationRow(OwnDictation dictation, Action<OwnDictationTask> open, Action<OwnDictation> change, Action<OwnDictation> delete)
    {
        Dictation = dictation;
        Buttons = OwnDictationTask.GetAll(dictation).Select(task => new OwnDictationButton(task.Title, new RelayCommand(() => open(task)))).ToList();
        _change = change;
        _delete = delete;
    }

    public OwnDictation Dictation { get; }
    public string Title => Dictation.Title;
    public string Details => Dictation.Description;
    public IReadOnlyList<OwnDictationButton> Buttons { get; }

    /// <summary>MuseScore zwykle nie zapisuje, czy to dur, czy moll, więc program może się pomylić.</summary>
    public bool HasOtherKey => !Dictation.IsRhythmOnly;

    public string OtherKeyText => $"To jest {Dictation.Tonality.Relative}";

    [RelayCommand]
    private void ChangeKey() => _change(Dictation with { Tonality = Dictation.Tonality.Relative });

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DeleteText))]
    private bool _isDeleting;

    public string DeleteText => IsDeleting ? "Na pewno?" : "Usuń";

    [RelayCommand]
    private void Delete()
    {
        if (IsDeleting)
        {
            _delete(Dictation);
        }

        IsDeleting = true;
    }
}

/// <summary>Ekran nauczyciela „Własne dyktanda”: melodie wczytane z MuseScore.</summary>
public partial class OwnDictationsViewModel : ViewModelBase
{
    private const int ShownProblems = 5;

    private readonly OwnDictationBook _book;

    public OwnDictationsViewModel(OwnDictationBook book)
    {
        _book = book;
        _rows = CreateRows();
        book.Changed += () => Rows = CreateRows();
    }

    /// <summary>Otwiera ćwiczenie z wybranym dyktandem.</summary>
    public event Action<OwnDictationTask>? Opening;

    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRows))]
    private IReadOnlyList<OwnDictationRow> _rows;

    public bool HasRows => Rows.Count > 0;

    [ObservableProperty]
    private string _message = string.Empty;

    /// <summary>Czego program nie umie zapisać, po jednym w wierszu.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblems))]
    private string _problems = string.Empty;

    public bool HasProblems => Problems.Length > 0;

    [ObservableProperty]
    private bool _isSaveFailing;

    [RelayCommand]
    private void Open()
    {
        Message = Problems = string.Empty;
        Rows = CreateRows();
        IsOpen = true;
    }

    [RelayCommand]
    public void Close() => IsOpen = false;

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task Load()
    {
        Message = Problems = string.Empty;
        (string Name, byte[] Data)? file;
        try
        {
            file = FileExchange.OpenBytes is { } open ? await open(MusicXmlReader.Extensions) : null;
        }
        catch (Exception)
        {
            Message = "Nie udało się otworzyć pliku. Może być za duży.";
            return;
        }

        if (file is not { } chosen)
        {
            return;
        }

        var (dictation, problems) = MusicXmlReader.Read(chosen.Data, chosen.Name);
        if (dictation is null)
        {
            Message = $"Nie wczytano pliku „{chosen.Name}”. Popraw go w MuseScore i zapisz jeszcze raz.";
            Problems = string.Join("\n", problems.Take(ShownProblems).Append(problems.Count > ShownProblems ? $"i jeszcze {problems.Count - ShownProblems}" : null)
                .OfType<string>().Select(problem => $"• {problem}"));
            return;
        }

        IsSaveFailing = !_book.Add(dictation);
        Message = $"Wczytano: {dictation.Title}. Wybierz ćwiczenie.";
    }

    private IReadOnlyList<OwnDictationRow> CreateRows() => _book.Items.Select(dictation => new OwnDictationRow(
        dictation,
        task =>
        {
            IsOpen = false;
            Opening?.Invoke(task);
        },
        changed => IsSaveFailing = !_book.Replace(dictation, changed),
        removed => IsSaveFailing = !_book.Remove(removed))).ToList();
}
