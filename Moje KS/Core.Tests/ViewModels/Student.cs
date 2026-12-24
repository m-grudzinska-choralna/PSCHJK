using System.Linq;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>Uczeń przy ćwiczeniu: wybiera je z menu, odpowiada i czyta to, co pokazuje ekran.</summary>
internal sealed class Student
{
    public Student(int classNumber, DictationKind kind) : this(Ask.Class(classNumber), kind)
    {
    }

    public Student(StudyLevel level, DictationKind kind)
    {
        Recordings.Load();
        Screen = new DictationViewModel(Review) { IsSoundEnabled = false, SelectedLevel = level };
        Open(kind);
    }

    public ReviewViewModel Review { get; } = new();
    public DictationViewModel Screen { get; }

    public DictationCard RightCard => Screen.Choices.Single(card => card.Answer == Screen.Question!.Correct);
    public DictationCard WrongCard => Screen.Choices.First(card => card.Answer != Screen.Question!.Correct);

    public void Open(DictationKind kind) =>
        Screen.WritingKinds.Concat(Screen.RecognitionKinds).Single(tile => tile.Info.Kind == kind).SelectCommand.Execute(null);

    public void Answer(bool isRight) => (isRight ? RightCard : WrongCard).SelectCommand.Execute(null);

    public void Choose(string setting) => Screen.SelectedSetting = Screen.Setting!.Items.Single(item => item.Name == setting);

    /// <summary>Zostawia na liście „Pytaj o” tylko podane pozycje.</summary>
    public void Select(params string[] topics)
    {
        // Najpierw zaznaczenie, bo bez żadnej pozycji nie ma o co pytać
        foreach (var isSelected in new[] { true, false })
        {
            foreach (var topic in Screen.Topics.Where(topic => topics.Contains(topic.Topic.Title) == isSelected))
            {
                topic.IsSelected = isSelected;
            }
        }
    }
}
