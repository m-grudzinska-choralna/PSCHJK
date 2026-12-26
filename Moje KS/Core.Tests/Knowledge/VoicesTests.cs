using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.ViewModels;
using KsztalcenieSluchu.Tests.Views;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Knowledge;

/// <summary>Pytania o głosy i zespoły oraz pliki z ich nagraniami.</summary>
[DisplayName("23a. Głosy i zespoły")]
public sealed class VoicesTests
{
    private const string Voice = "głos";
    private const string Ensemble = "zespół";

    private static readonly Dictionary<string, (string Files, string Meaning)> Voices = new()
    {
        ["sopran"] = ("sopran", "wysoki głos żeński"), ["mezzosopran"] = ("mezzosopran", "średni głos żeński"), ["alt"] = ("alt", "niski głos żeński"),
        ["tenor"] = ("tenor", "wysoki głos męski"), ["baryton"] = ("baryton", "średni głos męski"), ["bas"] = ("bas", "niski głos męski")
    };

    private static readonly Dictionary<string, (string Files, string Meaning)> Ensembles = new()
    {
        ["kwartet smyczkowy"] = ("kwartet", "dwoje skrzypiec, altówka i wiolonczela"), ["kwintet dęty"] = ("kwintet", "flet, obój, klarnet, fagot i waltornia"),
        ["trio fortepianowe"] = ("trio", "fortepian, skrzypce i wiolonczela"), ["orkiestra"] = ("orkiestra", "smyczki, instrumenty dęte i perkusja"),
        ["chór"] = ("chor", "zespół śpiewaków")
    };

    private static Dictionary<string, (string Files, string Meaning)> GetPerformers(string setting) => setting == Voice ? Voices : Ensembles;

    private static string GetPrefix(string recording) => recording[..recording.LastIndexOf('-')];

    // ---- Pytania ----

    [Theory]
    [InlineData(Voice)]
    [InlineData(Ensemble)]
    public void Voices_and_ensembles_start_in_the_fourth_class(string setting)
    {
        Assert.Empty(Ask.GetTopics(new VoicesExercise(), 3, setting));
        var topics = Ask.GetTopics(new VoicesExercise(), 4, setting);
        Assert.Equal(GetPerformers(setting).Keys, topics.Select(topic => topic.Code));

        // Dwie długie nazwy nie mieszczą się na przyciskach, więc całe są w podpowiedzi
        Assert.All(topics, topic =>
        {
            var (name, meaning) = (topic.Code, GetPerformers(setting)[topic.Code].Meaning);
            Assert.Equal(name is "kwartet smyczkowy" or "trio fortepianowe" ? (name.Split(' ')[0], $"{name}: {meaning}") : (name, meaning), (topic.Title, topic.Description));
            Assert.InRange(topic.Title.Length, 3, 12);
        });
        Assert.Equal(topics, Ask.GetTopics(new VoicesExercise(), 6, setting));
    }

    [Theory]
    [InlineData(Voice, "Jaki to głos?")]
    [InlineData(Ensemble, "Co to za zespół?")]
    public void Recording_belongs_to_the_answer(string setting, string text)
    {
        var performers = GetPerformers(setting);
        var questions = Ask.Questions(new VoicesExercise(new Random(3)), 4, 12 * performers.Count, setting);
        Assert.All(questions, question =>
        {
            var name = question.Correct.Title;
            Assert.Equal(text, question.Text);
            Assert.Equal(performers.Keys, question.Answers.Select(answer => answer.Title));
            Assert.Equal(performers.Values.Select(item => item.Files), question.Answers.Select(answer => answer.Picture));

            // Opis na karcie zdradzałby wysokość głosu albo skład zespołu; pokazuje go tylko rysunek
            Assert.All(question.Answers, answer => Assert.Empty(answer.Description));
            Assert.Equal($"To {name}{(setting == Voice ? "," : ":")} {performers[name].Meaning}.", question.Explanation);
            var tone = Assert.Single(question.Score);
            Assert.Equal(question.Source!.Name, tone.Clip);
            Assert.Equal(question.Source.Seconds, tone.Seconds);
            Assert.Equal(performers[name].Files, GetPrefix(question.Source.Name));
        });
        Assert.All(performers.Keys, name => Assert.Equal(12, questions.Count(question => question.Correct.Title == name)));

        // Każde nagranie tego samego głosu trafia się równie często i nie wraca zaraz po sobie
        foreach (var group in questions.GroupBy(question => question.Correct.Title))
        {
            var names = group.Select(question => question.Source!.Name).ToList();
            var available = VoiceRecordings.All.Count(recording => GetPrefix(recording.Name) == performers[group.Key].Files);
            Assert.Equal(available, names.Distinct().Count());
            Assert.InRange(names.GroupBy(name => name).Max(item => item.Count()) - names.GroupBy(name => name).Min(item => item.Count()), 0, 1);
            Assert.DoesNotContain(names.Zip(names.Skip(1)), pair => pair.First == pair.Second);
        }
    }

    [Fact]
    public void Only_chosen_voices_are_asked()
    {
        var questions = Ask.Questions(new VoicesExercise(new Random(3)), 5, 8, Voice, new[] { "alt", "bas" });
        Assert.All(questions, question => Assert.Equal(new[] { "alt", "bas" }, question.Answers.Select(answer => answer.Title)));
        Assert.Equal(2, questions.Select(question => question.Correct.Title).Distinct().Count());
    }

    [Fact]
    public void Performer_is_heard_after_the_question_about_the_name()
    {
        var questions = Ask.Questions(new WorkElementsExercise(new Random(4)), 4, 120, topics: new[] { "głosy", "zespoły" });
        var performers = Voices.Concat(Ensembles).ToDictionary(item => item.Key == "orkiestra" ? "orkiestra symfoniczna" : item.Key, item => item.Value.Files);
        Assert.Equal(performers.Keys.Append("kwintet fortepianowy").Order(), questions.Select(question => question.Correct.Code).Distinct().Order());
        Assert.All(questions, question =>
        {
            // Kwintetu fortepianowego nie ma wśród nagrań
            if (question.Correct.Code == "kwintet fortepianowy")
            {
                Assert.Null(question.Source);
                Assert.Empty(question.Score);
                return;
            }

            Assert.Equal(performers[question.Correct.Code], GetPrefix(question.Source!.Name));
            Assert.Equal(question.Source.CreateScore(), question.Score);
        });
    }

    // ---- Nagrania ----

    private static readonly string[] Licenses =
    {
        "Domena publiczna", "CC0", "CC BY 2.5", "CC BY 3.0", "CC BY 4.0", "CC BY-SA 2.0", "CC BY-SA 3.0", "CC BY-SA 4.0"
    };

    private static IReadOnlyList<Recording> AllRecordings { get; } = VoiceRecordings.All.Concat(EpochRecordings.Added).Concat(FolkRecordings.All).ToList();

    public static TheoryData<string> Names => new(AllRecordings.Select(recording => recording.Name));

    [Fact]
    public void Every_performer_has_several_recordings()
    {
        var names = VoiceRecordings.All.Select(recording => recording.Name).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.Equal(Voices.Values.Concat(Ensembles.Values).Select(item => item.Files).Order(), names.Select(GetPrefix).Distinct().Order());
        Assert.All(names.GroupBy(GetPrefix), group => Assert.InRange(group.Count(), 3, 5));
    }

    // Program jest dostępny dla wszystkich, więc nagrania muszą mieć licencję, która na to pozwala
    [Theory]
    [MemberData(nameof(Names))]
    public async Task Recording_has_a_free_licence_and_a_source(string name)
    {
        var recording = AllRecordings.Single(item => item.Name == name);
        Assert.Contains(recording.License, Licenses);
        Assert.Equal("https", recording.Address.Scheme);
        Assert.StartsWith(recording.Address.Host == "archive.org" ? "/details/" : "/wiki/File:", recording.Address.AbsolutePath);
        Assert.Contains(recording.Address.Host, new[] { "commons.wikimedia.org", "archive.org" });
        Assert.Equal($"{recording.Work}. {recording.Performers}. {recording.License}.", recording.Caption);

        // Ten sam opis jest w pliku obok nagrań
        var sources = Encoding.UTF8.GetString(await Recordings.Download("nagrania/zrodla.txt")).ReplaceLineEndings("\n");
        var entry = Assert.Single(sources.Split("\n\n"), text => text.StartsWith($"{name}.wav\n"));
        Assert.Contains(recording.Work, entry);
        Assert.Contains(recording.Performers, entry);
        Assert.Contains($"Licencja: {recording.License}", entry);
        Assert.Contains($"\nŹródło: {recording.Page}\n", entry);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public async Task Recording_is_heard_from_the_beginning_to_the_end(string name)
    {
        const int rate = SampledInstruments.SampleRate;
        var file = await Recordings.Download($"nagrania/{name}.wav");
        Assert.InRange(file.Length, 80_000, 400_000);
        var samples = SoundClips.Decode(file);
        var seconds = AllRecordings.Single(item => item.Name == name).Seconds;
        Assert.InRange(seconds, 8, 17);
        Assert.InRange(samples.Length / (double)rate, seconds - 0.06, seconds + 0.06);

        // Głośność wszystkich jest podobna, a szczyty nie są obcięte
        Assert.InRange(samples.Max(sample => Math.Abs((int)sample)), 0.25 * short.MaxValue, 0.99 * short.MaxValue);
        Assert.InRange(GetLoudness(samples), 0.06, 0.2);

        // Nic nie zaczyna się ani nie kończy trzaskiem, a w środku nie ma długiej ciszy
        Assert.InRange(samples.Take(20).Concat(samples.TakeLast(20)).Max(sample => Math.Abs((int)sample)), 0, 0.02 * short.MaxValue);
        Assert.InRange(samples.Average(sample => (double)sample), -200, 200);
        var parts = samples.Skip(rate / 2).SkipLast(rate).Chunk(rate).Where(part => part.Length == rate).ToList();
        Assert.All(parts, part => Assert.True(GetLoudness(part) > 0.008, $"{name}: {GetLoudness(part)}"));

        static double GetLoudness(IEnumerable<short> part) => Math.Sqrt(part.Average(sample => (double)sample * sample)) / short.MaxValue;
    }

    // ---- Odczytywanie plików ----

    /// <summary>Plik z podanymi blokami; jeden bajt danych bloku to dwie próbki.</summary>
    private static byte[] CreateFile(int rate, int blockSize, byte[] data, short format = 0x11)
    {
        var file = new List<byte>();
        file.AddRange(Encoding.ASCII.GetBytes("RIFF"));
        file.AddRange(BitConverter.GetBytes(0));
        file.AddRange(Encoding.ASCII.GetBytes("WAVEfmt "));
        file.AddRange(BitConverter.GetBytes(20));
        file.AddRange(BitConverter.GetBytes(format));
        file.AddRange(BitConverter.GetBytes((short)1));
        file.AddRange(BitConverter.GetBytes(rate));
        file.AddRange(BitConverter.GetBytes(rate / 2));
        file.AddRange(BitConverter.GetBytes((short)blockSize));
        file.AddRange(BitConverter.GetBytes((short)4));
        file.AddRange(new byte[] { 2, 0, 9, 0 });

        // Inne fragmenty pliku trzeba pominąć; ten ma nieparzystą długość, więc po nim jest jeszcze bajt dopełnienia
        file.AddRange(Encoding.ASCII.GetBytes("LIST"));
        file.AddRange(BitConverter.GetBytes(3));
        file.AddRange(new byte[] { 1, 2, 3, 0 });
        file.AddRange(Encoding.ASCII.GetBytes("data"));
        file.AddRange(BitConverter.GetBytes(data.Length));
        file.AddRange(data);
        return file.ToArray();
    }

    // Policzone ręcznie z opisu formatu IMA ADPCM: różnica to 1/8 kroku, a za kolejne bity jeszcze 1/4, 1/2 i cały krok, każde zaokrąglone w dół
    [Fact]
    public void Samples_are_decoded_from_differences()
    {
        // Pierwszy blok: próbka 1000 i krok 7, a po nim 16, 34 i 31. Drugi zaczyna się od nowa: próbka -5 i krok 7, a po nim 9, 8 i 7
        var data = new byte[] { 0xE8, 0x03, 0, 0, 0xF7, 0x80, 0xFB, 0xFF, 0, 0, 0x04, 0x00 };
        var samples = SoundClips.Decode(CreateFile(44100, blockSize: 6, data));
        Assert.Equal(new short[] { 1000, 1011, 981, 985, 982, -5, 2, 3, 4, 4 }, samples);
    }

    // Stare nagrania mają dwa razy mniej próbek, a program gra wszystko z tą samą częstotliwością
    [Fact]
    public void Missing_samples_lie_between_the_others()
    {
        var data = new byte[] { 0xE8, 0x03, 0, 0, 0xF7, 0x80 };
        Assert.Equal(new short[] { 1000, 1005, 1011, 996, 981, 983, 985, 984, 982, 982 }, SoundClips.Decode(CreateFile(22050, blockSize: 6, data)));
    }

    [Fact]
    public void Samples_stay_in_range()
    {
        var up = new byte[] { 0x00, 0x7F, 88, 0, 0x77, 0x77, 0x77, 0x77 };
        Assert.All(SoundClips.Decode(CreateFile(44100, 8, up)).Skip(1), sample => Assert.Equal(short.MaxValue, sample));
        var down = new byte[] { 0x00, 0x81, 88, 0, 0xFF, 0xFF, 0xFF, 0xFF };
        Assert.All(SoundClips.Decode(CreateFile(44100, 8, down)).Skip(1), sample => Assert.Equal(short.MinValue, sample));
    }

    [Fact]
    public void Other_files_are_refused()
    {
        Assert.Throws<FormatException>(() => SoundClips.Decode(CreateFile(44100, 6, new byte[] { 0, 0, 0, 0, 0, 0 }, format: 1)));
        Assert.Throws<FormatException>(() => SoundClips.Decode(Encoding.ASCII.GetBytes("<!DOCTYPE html><html><body>Nie ma takiej strony</body></html>")));
        Assert.Throws<FormatException>(() => SoundClips.Decode(Array.Empty<byte>()));

        // Uszkodzona długość części pliku: za duża i ujemna
        foreach (var length in new[] { int.MaxValue, -8 })
        {
            var broken = CreateFile(44100, 6, new byte[] { 0, 0, 0, 0, 0, 0 });
            BitConverter.GetBytes(length).CopyTo(broken, 16);
            Assert.Throws<FormatException>(() => SoundClips.Decode(broken));
        }
    }

    // ---- Granie ----

    /// <summary>Zamiast grać, zapisuje próbki.</summary>
    private static async Task<short[]> Listen(IReadOnlyList<NoteSound.ScoreTone> score, int rate = SampledInstruments.SampleRate)
    {
        byte[]? played = null;
        var (player, stopper) = (NoteSound.BrowserPlayer, NoteSound.BrowserStopper);
        (NoteSound.BrowserPlayer, NoteSound.BrowserStopper) = (wav => played = wav, null);
        try
        {
            using var stopping = new CancellationTokenSource();
            var playing = NoteSound.PlayScoreAsync(score, stopping.Token);
            while (played is null && !playing.IsCompleted)
            {
                await Task.Delay(5);
            }

            await stopping.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => playing);
        }
        finally
        {
            (NoteSound.BrowserPlayer, NoteSound.BrowserStopper) = (player, stopper);
        }

        // Nagłówek WAV ma 44 bajty, a w nim częstotliwość próbkowania
        Assert.Equal(rate, BitConverter.ToInt32(played!, 24));
        return Enumerable.Range(0, (played!.Length - 44) / 2).Select(index => BitConverter.ToInt16(played, 44 + 2 * index)).ToArray();
    }

    [Fact]
    public async Task Recording_is_played_with_the_chosen_volume()
    {
        Recordings.Load();
        var recording = VoiceRecordings.All[0];
        var clip = SoundClips.Decode(await Recordings.Download($"nagrania/{recording.Name}.wav"));
        var volume = NoteSound.Volume;
        try
        {
            foreach (var level in new[] { 1, 0.25 })
            {
                NoteSound.Volume = level;
                var samples = await Listen(recording.CreateScore());
                Assert.True(samples.Length >= clip.Length);
                Assert.All(Enumerable.Range(0, clip.Length / 997).Select(index => 997 * index), index => Assert.InRange(samples[index] - clip[index] * level, -2, 2));
            }
        }
        finally
        {
            NoteSound.Volume = volume;
        }
    }

    // Po pytaniu w „Elementach i formach” najpierw brzmi melodyjka, a po niej nagranie
    [Fact]
    public async Task Recording_can_follow_other_sounds()
    {
        const int start = 2;
        Recordings.Load();
        var recording = VoiceRecordings.All[^1];
        var clip = SoundClips.Decode(await Recordings.Download($"nagrania/{recording.Name}.wav"));
        var samples = await Listen(new[] { new NoteSound.ScoreTone(0, 60, 0.3), recording.CreateScore()[0] with { Start = start } });
        Assert.Contains(samples.Take(SampledInstruments.SampleRate / 4), sample => Math.Abs((int)sample) > 1000);
        Assert.InRange(samples.Length / (double)SampledInstruments.SampleRate, start + recording.Seconds - 0.1, start + recording.Seconds + 0.5);
        var middle = clip.Length / 2;
        Assert.All(Enumerable.Range(middle, 500), index =>
            Assert.InRange(samples[start * SampledInstruments.SampleRate + index] - clip[index] * NoteSound.Volume, -2, 2));
    }

    // Sinus nie ma próbek instrumentu, a program składa go z dwa razy mniejszą częstotliwością
    [Fact]
    public async Task Recording_keeps_its_speed_with_every_timbre()
    {
        const int rate = SampledInstruments.SampleRate / 2;
        Recordings.Load();
        var recording = VoiceRecordings.All[0];
        var clip = SoundClips.Decode(await Recordings.Download($"nagrania/{recording.Name}.wav"));
        var samples = await Listen(new[] { recording.CreateScore()[0], new NoteSound.ScoreTone(recording.Seconds, 60, 0.3, 1, NoteTimbre.Sine) }, rate);
        Assert.InRange(samples.Length / (double)rate, recording.Seconds + 0.2, recording.Seconds + 0.8);
        Assert.All(Enumerable.Range(clip.Length / 4, 500), index => Assert.InRange(samples[index] - clip[2 * index] * NoteSound.Volume, -2, 2));

        // Samo nagranie ma pełną jakość bez względu na barwę wybraną w ustawieniach
        var timbre = NoteSound.Timbre;
        try
        {
            NoteSound.Timbre = NoteTimbre.Sine;
            Assert.True((await Listen(recording.CreateScore())).Length >= clip.Length);
        }
        finally
        {
            NoteSound.Timbre = timbre;
        }
    }

    [Fact]
    public async Task Recordings_are_downloaded_only_when_needed()
    {
        var asked = new List<string>();
        var fetch = SoundClips.Fetch;
        SoundClips.Clear();
        try
        {
            SoundClips.Fetch = name =>
            {
                asked.Add(name);
                return Task.FromResult(CreateFile(44100, 6, new byte[] { 0, 0, 0, 0, 0, 0 }));
            };
            foreach (var name in "a a b c d a e a".Split(' '))
            {
                Assert.Equal(5, (await SoundClips.GetAsync(name, CancellationToken.None)).Length);
            }

            // W pamięci są cztery ostatnie
            Assert.Equal("a b c d e a", string.Join(" ", asked));
            SoundClips.Fetch = _ => throw new InvalidOperationException();
            Assert.Equal(5, (await SoundClips.GetAsync("e", CancellationToken.None)).Length);
            await Assert.ThrowsAsync<SoundClipException>(() => SoundClips.GetAsync("f", CancellationToken.None));
            SoundClips.Fetch = null;
            await Assert.ThrowsAsync<SoundClipException>(() => SoundClips.GetAsync("f", CancellationToken.None));
        }
        finally
        {
            SoundClips.Fetch = fetch;
            SoundClips.Clear();
        }
    }

    // ---- Uczeń ----

    [Fact]
    public void Source_is_shown_only_after_the_answer()
    {
        var student = new Student(4, DictationKind.Voices);
        for (var number = 0; number < 6; number++)
        {
            Assert.Null(student.Screen.Source);
            Assert.False(student.Screen.HasSource);
            var changed = new List<string?>();
            student.Screen.PropertyChanged += (_, change) => changed.Add(change.PropertyName);
            student.Answer(isRight: number % 2 == 0);
            Assert.Same(student.Screen.Question!.Source, student.Screen.Source);
            Assert.True(student.Screen.HasSource);
            Assert.Contains(nameof(DictationViewModel.Source), changed);
            Assert.Contains(nameof(DictationViewModel.HasSource), changed);
            student.Screen.NextCommand.Execute(null);
        }

        student.Open(DictationKind.Instruments);
        student.Answer(isRight: true);
        Assert.False(student.Screen.HasSource);
        student.Screen.StopPlayback();
    }

    [Fact]
    public void Recording_is_always_played_in_its_tempo()
    {
        var student = new Student(5, DictationKind.Intervals);
        student.Screen.IsSlower = true;
        student.Open(DictationKind.Voices);
        Assert.False(student.Screen.IsSlowerVisible);
        student.Screen.TogglePlaybackCommand.Execute(null);
        Assert.Equal(student.Screen.Question!.Score, student.Screen.LastScore);
        student.Screen.StopPlayback();
        student.Screen.IsSlower = false;
    }

    [Fact]
    public async Task Missing_recording_is_explained_and_the_question_comes_back()
    {
        const string failure = "Nie udało się wczytać nagrania. Sprawdź internet i naciśnij „Posłuchaj” jeszcze raz.";
        var fetch = SoundClips.Fetch;
        SoundClips.Clear();
        var student = new Student(4, DictationKind.Voices);
        try
        {
            SoundClips.Fetch = _ => Task.FromException<byte[]>(new InvalidOperationException());
            await student.Screen.TogglePlaybackCommand.ExecuteAsync(null);
            Assert.Equal(failure, student.Screen.Message);
            Assert.False(student.Screen.IsPlaying);
            await student.Screen.TogglePlaybackCommand.ExecuteAsync(null);
            Assert.Equal(failure, student.Screen.Message);

            SoundClips.Fetch = fetch;
            var playing = student.Screen.TogglePlaybackCommand.ExecuteAsync(null);
            Assert.Equal("Jaki to głos?", student.Screen.Message);
            Assert.True(student.Screen.IsPlaying);
            student.Screen.StopPlayback();
            await playing;

            // Odpowiedź po nieudanym słuchaniu zostaje na ekranie także przy następnej próbie
            SoundClips.Clear();
            SoundClips.Fetch = _ => Task.FromException<byte[]>(new InvalidOperationException());
            await student.Screen.TogglePlaybackCommand.ExecuteAsync(null);
            student.Answer(isRight: true);
            Assert.StartsWith("Brawo!", student.Screen.Message);
            SoundClips.Fetch = fetch;
            playing = student.Screen.TogglePlaybackCommand.ExecuteAsync(null);
            Assert.StartsWith("Brawo!", student.Screen.Message);
            student.Screen.StopPlayback();
            await playing;
        }
        finally
        {
            SoundClips.Fetch = fetch;
            student.Screen.StopPlayback();
        }
    }

    // Plik, na który uczeń już nie czeka, nie może zmienić napisu ani przerwać następnego nagrania
    [Fact]
    public async Task Late_failure_does_not_disturb()
    {
        var fetch = SoundClips.Fetch;
        SoundClips.Clear();
        var student = new Student(4, DictationKind.Voices);
        try
        {
            var file = new TaskCompletionSource<byte[]>();
            SoundClips.Fetch = _ => file.Task;
            var first = student.Screen.TogglePlaybackCommand.ExecuteAsync(null);
            Assert.True(student.Screen.IsPlaying);
            student.Screen.StopPlayback();
            var next = new TaskCompletionSource<byte[]>();
            SoundClips.Fetch = _ => next.Task;
            var second = student.Screen.TogglePlaybackCommand.ExecuteAsync(null);
            file.SetException(new InvalidOperationException());
            await first;
            Assert.Equal("Jaki to głos?", student.Screen.Message);
            Assert.True(student.Screen.IsPlaying);
            student.Screen.StopPlayback();
            next.SetException(new InvalidOperationException());
            await second;
            Assert.Equal("Jaki to głos?", student.Screen.Message);
        }
        finally
        {
            SoundClips.Fetch = fetch;
            student.Screen.StopPlayback();
        }
    }
}

[DisplayName("23a. Głosy i zespoły: ekran")]
public sealed class VoicesViewTests : ScreenTests
{
    private readonly Storage _storage = new();

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
        _storage.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;

    [Theory]
    [InlineData("głos", 6)]
    [InlineData("zespół", 5)]
    public async Task Cards_and_the_source_are_visible_without_scrolling(string setting, int count)
    {
        Main.SelectExerciseCommand.Execute("Dyktanda");
        Screen.SelectedLevel = Ask.Class(4);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.Voices).SelectCommand.Execute(null);
        Screen.SelectedSetting = Screen.Setting!.Items.Single(item => item.Name == setting);
        await InEveryWindow(async () =>
        {
            for (var number = 1; number <= count; number++)
            {
                var exercise = GetView<DictationView>();
                Assert.Equal(count, Screen.Choices.Count);
                AssertVisible("Answers");
                Assert.False(Find<Control>(exercise, "Source").IsVisible);
                Screen.Choices[number % Screen.Choices.Count].SelectCommand.Execute(null);
                await Settle();
                Assert.True(Find<Control>(exercise, "Source").IsVisible);
                AssertVisible("Answers");
                AssertVisible("Source");
                await AssertLongestTextsFit(exercise);
                var link = Assert.Single(Find<DockPanel>(exercise, "Source").Children.OfType<HyperlinkButton>());
                Assert.Equal(Screen.Question!.Source!.Address, link.NavigateUri);
                Assert.Equal(Screen.Question.Source.Caption, Assert.Single(Find<DockPanel>(exercise, "Source").Children.OfType<TextBlock>()).Text);
                Screen.NextCommand.Execute(null);
                await Settle();
            }
        });

        // Losowanie rzadko trafia na najdłuższe wyjaśnienie razem z najdłuższym podpisem nagrania
        async Task AssertLongestTextsFit(DictationView exercise)
        {
            var caption = Find<DockPanel>(exercise, "Source").Children.OfType<TextBlock>().Single();
            var bubble = exercise.GetVisualDescendants().OfType<Border>().First(border => border.Classes.Contains("message"));
            var message = bubble.GetVisualDescendants().OfType<TextBlock>().First();
            var (before, spoken) = (caption.Text, message.Text);
            var prefix = setting == "głos" ? "To mezzosopran, średni głos żeński." : "To kwartet smyczkowy: dwoje skrzypiec, altówka i wiolonczela.";
            message.SetCurrentValue(TextBlock.TextProperty, $"{prefix} Posłuchaj jeszcze raz. Koniec serii: 10 z 10. Gwiazdki: +3.");
            foreach (var recording in VoiceRecordings.All)
            {
                caption.SetCurrentValue(TextBlock.TextProperty, recording.Caption);
                await Settle();
                AssertVisible("Source");
            }

            caption.SetCurrentValue(TextBlock.TextProperty, before);
            message.SetCurrentValue(TextBlock.TextProperty, spoken);
            await Settle();
        }

        void AssertVisible(string name)
        {
            var exercise = GetView<DictationView>();
            AssertTextsFit(exercise);
            AssertFits(Find<Control>(exercise, name), Find<ScrollViewer>(exercise, "Work"), name);
        }
    }
}
