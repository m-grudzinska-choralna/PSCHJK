using System.Collections.Generic;

namespace KsztalcenieSluchu.Models;

/// <summary>Pytanie „rozpoznawanie interwałów”: dwie nuty w kolejności wyświetlania i interwał między nimi.</summary>
public sealed record IntervalQuestion(IReadOnlyList<MusicNote> Notes, MusicInterval Interval, string Clef);
