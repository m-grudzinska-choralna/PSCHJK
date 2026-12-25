using System.Collections.Generic;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Układanie kart w kolejności, w jakiej zabrzmiały. Karty zostają na swoich miejscach, a uczeń nadaje im numery.</summary>
public partial class DictationViewModel
{
    /// <summary>Daje karcie najniższy wolny numer albo go zabiera.</summary>
    private void PlaceCard(DictationCard card)
    {
        // Po sprawdzeniu wystarczy jeszcze raz poklikać czerwone karty
        foreach (var wrong in Choices.Where(other => other.IsMistake))
        {
            SetPlace(wrong, null);
        }

        SetPlace(card, card.Place is null
            ? Enumerable.Range(1, Choices.Count).First(place => Choices.All(other => other.Place != place))
            : null);
        OnOrderEdited();
    }

    private static void SetPlace(DictationCard card, int? place)
    {
        card.Place = place;
        card.IsRight = card.IsMistake = false;
    }

    private void OnOrderEdited()
    {
        Mood = MascotMood.Asking;
        Message = Choices.Any(card => card.Place is null)
            ? "Która karta jest następna?"
            : $"Gotowe? Kliknij „{CheckName}”. Kliknięta karta traci numer.";
        NotifyState();
        RememberPlaces();
    }

    private void RemoveLastPlace()
    {
        if (Choices.Where(card => card.Place is not null).MaxBy(card => card.Place) is { } last)
        {
            SetPlace(last, null);
            OnOrderEdited();
        }
    }

    private void ClearOrder()
    {
        foreach (var card in Choices)
        {
            SetPlace(card, null);
        }

        OnOrderEdited();
    }

    /// <summary>Pierwsze sprawdzenie liczy się do wyniku, a potem można poprawiać aż do skutku.</summary>
    private void CheckOrder()
    {
        if (_question is not { Order: { } order } question)
        {
            return;
        }

        StopPlayback();
        _checks++;
        if (_checks == 1)
        {
            RecordOrder(order);
        }

        foreach (var card in Choices)
        {
            card.IsRight = card.Answer == order[card.Place!.Value - 1];
            card.IsMistake = !card.IsRight;
        }

        var right = Choices.Count(card => card.IsRight);
        if (right == Choices.Count)
        {
            var isFirst = _checks == 1;
            var (end, stars) = CloseQuestion(isFirst);
            ShowCaptions();
            Praise($"{(isFirst ? "Brawo!" : "Teraz jest dobrze!")} {question.Explanation}{end}", stars);
        }
        else
        {
            Comfort($"Na swoim miejscu: {right} z {Choices.Count}. Posłuchaj jeszcze raz i popraw czerwone karty.");
        }

        NotifyState();
    }

    // Każdy nadany numer to osobna odpowiedź
    private void RecordOrder(IReadOnlyList<EarAnswer> order) => Record(Choices
        .Where(card => card.Place is not null)
        .Select(card => (Asked: order[card.Place!.Value - 1], Given: card.Answer!))
        .Select(pair => CreateAnswer(pair.Asked.Name, pair.Given == pair.Asked ? null : pair.Given))
        .ToArray());

    private void ShowOrderSolution()
    {
        if (_question is not { Order: { } order } question)
        {
            return;
        }

        // Kto od razu ogląda rozwiązanie, ten jeszcze nie odpowiadał
        if (_checks == 0)
        {
            RecordOrder(order);
        }

        var (end, stars) = CloseQuestion(isCorrect: false);
        foreach (var card in Choices)
        {
            SetPlace(card, order.TakeWhile(answer => answer != card.Answer).Count() + 1);
            card.IsRight = true;
        }

        ShowCaptions();
        Mood = MascotMood.Comforting;
        Message = $"{question.Explanation} Posłuchaj i śledź nuty.{end}{AddStars(stars)}";
        NotifyState();
    }
}
