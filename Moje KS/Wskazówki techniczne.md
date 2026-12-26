# Wskazówki techniczne

Mapa programu i błędy, które już raz się zdarzyły. Przeczytać w całości, zanim
zacznie się pierwszy punkt w sesji. Nowy wniosek dopisać do pasującej części,
a nieaktualny usunąć.

## 1. Mapa programu

| Folder w `Core` | Co w nim jest |
|---|---|
| `Models` | nuty, tonacje, metrum, wyniki, powtórki, dźwięk i wspólne podstawy ćwiczeń |
| `Models/Dictation` | układanie i granie dyktand oraz sprawdzanie zapisu |
| `Models/Listening` | ćwiczenia ze słuchu i układanie akordów |
| `Models/Comparing` | „Porównaj i policz” |
| `Models/Theory` | „Zbuduj i zapisz” i „Rozpoznaj w zapisie” |
| `Models/Knowledge` | znaki, określenia, elementy i formy, tańce, głosy, epoki i spisy nagrań |
| `Models/Exam` | próbny test CEA: układ zadań, przykłady z numeru zestawu, punkty |
| `Models/Worksheets` | zestawy dla uczniów: link, kod z wynikiem, zapis, klucz do wydruku |
| `ViewModels/Dictation` | ekran każdego ćwiczenia, podzielony na pliki według sposobu odpowiadania |
| `ViewModels` | okno główne, „Co już umiem”, „Nauka z sową”, własny zakres, edytor |
| `Controls` | pięciolinie, klawiatura, rysunki na kartach, sowa |
| `Views` | widoki XAML |

Najdłuższe pliki, do czytania częściami: `SheetCanvas.cs`, `DictationViewModel.cs`,
`MainViewModel.cs`, `MainView.axaml`, `DictationView.axaml`.

**Od pytania do wyniku:**

- `DictationKind` i `DictationKindInfo.All` to spis wszystkich ćwiczeń: nazwa,
  opis, klasa, dział wyników (`StudyArea`) i sposób odpowiadania (`DictationMode`).
- `TopicExercise` daje listę „Pytaj o” (`GetTopics`), dodatkową opcję
  (`GetSetting`), tonacje i klucz. `EarExercise` układa z tego pytanie
  (`EarQuestion`), a `BuildExercise` zadanie do napisania (`BuildTask`).
- `StudyLevel` to klasa albo własny zakres nauczyciela (`OwnLevel`). Ćwiczenie bierze
  materiał stąd, a nie z numeru klasy, żeby działał własny zakres.
- `StudyResults` zapisuje wyniki, a `ReviewProgress` powtórki. Klucze w pamięci
  przeglądarki: `moje-ks-wyniki`, `moje-ks-powtorki`, `moje-ks-zakres`, `moje-ks-dyktanda`.
- `KSweb/Program.cs` podłącza to, co zależy od przeglądarki: dźwięk, pamięć, pliki
  i wczytywanie nagrań. `Core` nie wie nic o JavaScripcie.

**Gotowe części, z których warto korzystać:**

| Potrzeba | Część |
|---|---|
| pytanie, po którym dopiero można posłuchać, w ćwiczeniu ze słuchu | `TopicExercise.IsRead(ustawienie)` i `EarQuestion.IsRead`, wzór w `FolkExercise` |
| nazwa na karcie dopiero po odpowiedzi | `EarAnswer.SolvedTitle`; miejsce na nią rezerwuje styl `Button.answer.named` |
| pytania o pojęcia, nazwy i przykłady | `FactsExercise`, `MusicFact`, `FactGroup` |
| pytania z gotowej listy, każde ze swoimi złymi odpowiedziami | `EpochsExercise` |
| losowanie bez powtórek pod rząd | `EarDeck`, a „tak albo nie” `EarCoin` |
| melodia według klasy | `DictationGenerator` z `DictationRequest` |
| melodia z poprzednikiem i następnikiem, akompaniament | `WorkComposer`, `Accompaniment`; z rytmem i tonacją według klasy `DictationGenerator.Period.cs` |
| ocena własnej melodii ucznia według zasad | `ConsequentCheck`; ekran `DictationViewModel.Consequent.cs` |
| akordy z poprawnym łączeniem głosów | `ChordProgression` |
| tonika i odliczanie przed zadaniem | `DictationPlayback` |
| podział na takty i belki | `RhythmicGrouping`, `Metre`, `RhythmCell` |
| belki, kreski taktowe i wartości, które wpisuje uczeń | `BarRules`, `BarTask`, `BarAnswer`; ekran `DictationViewModel.Bars.cs` |
| klikanie między nutami, ramka „?” zamiast nuty | `SheetNote.Gap` i `SelectGapCommand` w `SheetCanvas`, `SheetNote.IsBlank` |
| tonacje, znaki, gama równoległa | `Tonality` |
| pokrewieństwa tonacji i rysunek koła | `CircleOfFifths`, `CircleDiagram`, `CircleCanvas`; pytanie z kołem to `EarQuestion.Circle` |
| pisanie na pięciolinii i sprawdzanie | `BuildAnswer`, `BuildSlot`; dyktanda `DictationAnswer` |
| pisanie tego, co słychać, na jednej albo dwóch pięcioliniach, z podpisami | `BuildTask` z `Heard`, `Symbols` i `BuildSlot.Bass`, wzór w `WriteCadenceExercise` |
| melodia do przepisania nad zapisem ucznia, metrum i wartości nut | `BuildTask` z `Pattern`, `Metre`, `Parts` i `BuildSlot.Duration`, wzór w `TranspositionExercise`; `NoteStack` rysuje najkrótszą ćwierćnutę, bez belek |
| melodia w skali głosu, śpiew z odliczaniem i samoocena | `SingingTask`; ekran `DictationViewModel.Singing.cs` |
| łatwiejszy zakres do grania i śpiewania od razu | `StudyLevel.CreateEasier()` |
| stukanie: rytm, ocena uderzeń, pomiar, opóźnienie sprzętu | `TapTask`, `TapCheck`, `TapRecorder` (przeglądarka: `BrowserTaps.cs`, `ks-tap.js`), `TapCalibration`; ekran `DictationViewModel.Tapping.cs` |
| śpiew do mikrofonu: pomiar wysokości, ocena | `VoiceRecorder` (przeglądarka: `BrowserMicrophone.cs`, `ks-mic.js`), `SungCheck`, `SingingTask.CreateNotes`; ekran `DictationViewModel.Microphone.cs` |
| dwa różne rytmy pod sobą | `SheetNote.Offset`, `SheetCanvas.AlignNotes` |
| gotowa melodia zamiast losowanej | `DictationRequest.Own` z `OwnDictation`; ekran `DictationViewModel.Own.cs` |
| wczytanie nut z pliku MusicXML | `MusicXmlReader`; w testach pliki układa `MusicXml` |
| wybór pliku, który nie jest tekstem | `FileExchange.OpenBytes` |
| przeniesienie nut do innej tonacji | `KeyShift` |
| motyw i jego przesunięcia | `MelodyMotif` i `SequenceAnswers` w `MelodySequence.cs` |
| numery taktów nad melodią | `SheetBar.Number` |
| nuty na ekranie | `SheetCanvas`, dwie pięciolinie `GrandStaff`, pola do wpisywania `SlotStaff` (dwie pięciolinie: `SheetSlotsRow.Staff`) |
| nagranie z pliku | `Recording`, `SoundClips`, `NoteSound.ScoreTone.CreateClip` |
| odmiana słów | `PolishText` |

**Ekran ćwiczenia** to siatka `Exercise` w `DictationView.axaml`. Jej klasy `ear`,
`theory`, `knowledge`, `comparing`, `chords`, `transposition`, `sequence`, `singing`, `low` i `narrow` decydują o wielkości
kart, nut i czcionek. Układanie kart w kolejności jest w `DictationViewModel.Order.cs`.

**Próbny test** pokazuje przykłady na ekranie zwykłych ćwiczeń. `ExamViewModel` ma
zegar, zasady i wyniki, a `DictationViewModel.Exam.cs` wstawia przykład na ekran.
Dopóki trwa test, ekran nie może niczego zdradzać: przy nowym przycisku albo napisie
w ćwiczeniu sprawdzić, co widać, gdy `IsExamRunning`. Materiał brać z `Level`, a nie
z `SelectedLevel`, bo test jest zawsze z klasy 6. Nowe ćwiczenie przydatne na teście
dopisać w `ExamPlan.Create`; `ExamPlanTests` pilnują liczby zadań i punktów.

**Zestawy dla uczniów** korzystają z tego samego ekranu (`ExamViewModel.Sheet.cs`),
a ekran nauczyciela to `WorksheetsViewModel` i `WorksheetsView`. Adres strony daje
`WorksheetLink.PageAddress`, ustawiany w `KSweb/Program.cs`. Nowe ćwiczenie z trybem
`Series`, `Order`, `Reading`, `Construction`, `ChordWriting` albo `Bars` trafia do zestawów samo.

**Własne dyktanda** (`OwnDictation*`) mają osobny ekran nauczyciela `OwnDictationsView`,
listę w przeglądarce (`OwnDictationBook`) i link `#dyktando=`. Pakowanie danych do adresu
jest wspólne z zestawami (`WorksheetLink.CreateAddress`, `Unpack`). Które ćwiczenia pasują do
melodii, mówi `OwnDictationTask.CanBe`. Nowy rodzaj dyktanda dopisać tam i w `Kinds`.

**Wersja losowania.** Każda zmiana, po której ten sam numer daje inne przykłady,
psuje rozesłane linki i klucze. Pilnuje tego `WorksheetTests.Changed_examples_need_a_new_version`: ma
wzorzec dla każdego ćwiczenia. Gdy się nie zgadza, a zmiana jest potrzebna, zwiększyć
`Worksheet.CurrentVersion` i wpisać wzorzec z komunikatu. Nowe ćwiczenie dopisać do
wzorca bez zmiany wersji. Wersję podnieść najwyżej raz między wdrożeniami.

**Rysunki na kartach** mają pole 100 × 100 i składają się z `VectorPart` (`Filled`,
`Line`, `Ellipse`). Gotowe instrumenty zmniejsza `Shrink` w `VoicePictures.cs`.

**Styl kodu:** nazwy po angielsku, komentarze i teksty po polsku. Komentarz podaje
powód, a nie powtarza kodu. Przy materiale z podstawy programowej jest numer strony.

**Liczby w kodzie:** nuta 23 to c¹ (MIDI 60), 16 to c małe, 9 to C wielkie, zakres
0–51. Ćwierćnuta trwa 48 jednostek (`RhythmicValue.Quarter`). W „Zbuduj i zapisz”
klucz wiolinowy ma nuty 18–39, a basowy 7–28. Kolory: wyróżnienie `#D9480F`, dobrze
`#1F7A3D`, źle `#D32F2F`.

## 2. Jak dodać ćwiczenie

Najlepiej wzorować się na commitach „23a. Głosy i zespoły”, „23b. Faktura, formy
i elementy dzieła”, „23c. Tańce narodowe” i „23d. Epoki i kompozytorzy”: `git show --stat <commit>`.

1. Klasa ćwiczenia w `Core/Models/Knowledge`, `Listening`, `Theory` albo
   `Comparing`. Dziedziczy po `EarExercise`, a pojęcia po `FactsExercise`.
2. `DictationKind.cs`: nowa wartość na końcu wyliczenia i wiersz w spisie. Nazwa
   wartości jest kluczem zapisanych wyników ucznia, więc potem jej nie zmieniać.
   Ćwiczenie z grupy „Wiedza o muzyce” w „Teorii” dopisać też we właściwości
   `Group`, bo inaczej trafi do „Rozpoznaj w zapisie”.
3. `TopicExercise.cs`: wpis w `Create`.
4. „Nauka z sową”: nowy rodzaj kart w `ReviewDeck.cs`, `StudyExercise.CreateReview`
   i `ReviewViewModel.cs`. Gdy pojęcia dochodzą do „Elementów i form”, nie trzeba.
5. Rysunki na kartach: `Core/Controls`, dołączone w `EarPicture.cs`.
6. Nowe brzmienie z banku: `NoteTimbre` i `NoteSound.Timbres`, numer programu
   w `SampledInstruments.ProgramOf`, potem `InstrumentExercise`
   i `InstrumentPictures`. Spis brzmień: `py narzedzia/bank.py fragment`.
7. Nagrania: plik w `KSweb/wwwroot/nagrania`, wpis w `VoiceRecordings.cs`, `FolkRecordings.cs` albo
   `EpochRecordings.cs` i w `zrodla.txt`, zobacz część 7.
8. Własne testy ćwiczenia oraz testy ze spisem albo liczbą ćwiczeń:

| Test | Co zmienić |
|---|---|
| `StudyExerciseTests` | spis kodów |
| `ResultsViewModelTests` | liczba ćwiczeń w klasach 1–6 (teraz 23, 39, 46, 58, 67, 69) i nazwy działów |
| `EarExerciseTests` | lista `Exercises`, a pytania zadawane z listy także w `IsListOfQuestions` |
| `DictationViewTests` | spis kafelków „Rozpoznaj ze słuchu” z klasami |
| `ConstructionViewTests` | kafelki „Teorii” i liczba kafelków w „Dyktandach” (teraz 36) i nazwy grup |
| `ReadingTests` | początek nazw kart sowy w `GetPrefix`; czytanie nut bez kart pominąć w `OwlKinds`, a w `ReadingViewTests` w `Kinds` |
| `WorksTests` | liczba pojęć w „Elementach i formach” i ich grupy |
| `BuildTaskTests`, `OwnLevelExercisesTests` | lista ćwiczeń z pisaniem i z własnym zakresem |
| `EarPictureTests` | ćwiczenia z rysunkami |
| `OwnLevelExercisesTests` | nowy rodzaj zadania na ekranie (warunek z `Assignment: null`) i skąd bierze materiał w `CheckMaterial` |
| `UpbeatAndTieTests` | dyktanda z przedtaktem i z łukami |
| `WorksheetTests` | liczba ćwiczeń w zestawach (teraz 47) i wzorzec przykładów |

## 3. Błędy w ćwiczeniach, które już się zdarzyły

**Losowanie:**

- `EarDeck.Draw` wywołać przed `First(...)`, nigdy w środku warunku. Warunek liczy
  się dla każdego elementu, więc talia losuje za każdym razem co innego i program
  się przerywa.
- Poprawna odpowiedź musi być jedną z kart, które widać. Talia losuje kody, a lista
  kart mogła się tymczasem zmienić.
- Szukanie melodii w zagnieżdżonych pętlach zawiesiło program na kilka minut, bo
  w przeglądarce kod działa wolno. Od razu wykrywać, że zadania nie da się ułożyć
  (`NoMaterialException`), i mierzyć najgorszy przypadek: własny zakres z jedną
  wartością, jedną tonacją i wąskim zakresem nut.
- `new MusicNote(numer, znak)` gubi wartość nuty i daje całą. Przesuniętą nutę z rytmem
  tworzyć przez `DictationNote.Create(numer, znak, długość)`.
- Długości nut zapisywać jako `RhythmicValue.Parse("8 8 4")`, a nie liczbami. Liczby
  sprzed zmiany jednostki dały progresję trzy razy za szybką i zapisaną triolami. Test
  ma sprawdzać, że takty są pełne.
- Dopisana na końcu tonika może wyjść poza zakres, w którym ułożono resztę melodii.
- Ta sama liczba stopni może oznaczać różną liczbę półtonów, np. Es-dur i E-dur dzieli zero
  stopni i jeden półton.
- Zadanie ułożone poprawnie może być za łatwe: takty 3/8 rozdzielały same belki,
  a w belkach bywała jedna pomyłka. Test ma liczyć, ile jest do zrobienia.
- Ocena, która wybacza stałe przesunięcie, może wybaczyć też błąd: „8. 16” zagrane zamiast „8 8”
  wyglądało na równe i trochę spóźnione. Przesunięcie jest teraz medianą wszystkich uderzeń.
- Zmieniony wariant („Znajdź błędy”, „Prawda czy fałsz?”) musi dać się usłyszeć.
  Porównywać brzmienie, a nie tylko zapis.

**Ekran i wyniki:**

- „Pokaż rozwiązanie” bez własnej odpowiedzi nie zapisuje wyniku.
- Nowe pytanie przewija ekran na górę, a zmiana ćwiczenia usuwa stare pytanie.
- „Graj wolniej” ukryć (`HasFixedTempo`), gdy tempo jest częścią odpowiedzi albo
  brzmi nagranie.
- Najdłuższe wyjaśnienie nie może przesunąć kart w oknie 1024×768. Najdłuższe jest
  po ostatnim pytaniu serii, bo dochodzi „Koniec serii… Gwiazdki…”. Pod kartami jest jeszcze
  podpis nagrania. Test ma wstawiać najdłuższe teksty, a nie czekać, aż się wylosują.
- Granice tekstów: nazwa w „Pytaj o” do ok. 14 znaków, nazwa w liście opcji do ok.
  18, opis kafelka najwyżej dwa wiersze (pilnuje tego `Menu_opens_the_chosen_exercise`).
- Rok w nawiasie, np. „(2013)”, potrafi złamać się w połowie. W podpisach nagrań pisać go
  po przecinku.

**Muzyka:**

- W klasach 1–3 najwyżej jeden znak przy nucie i bez ces, fes, eis i his.
- Pisownia trytonu zależy od tonacji: kwarta zwiększona albo kwinta zmniejszona.
  W testach porównywać nazwy nut, a nie tylko numer dźwięku.
- Pytanie o kompozytora albo utwór tylko wtedy, gdy na pewno ma jedną dobrą odpowiedź:
  tytuł bywa wspólny („Stabat Mater”), a twórca może należeć do dwóch epok
  (`Border` w `Epoch.cs`).
- „Dorycka” znaczy w polskich szkołach molową z podwyższonym VI i VII stopniem
  w obu kierunkach.
- Dźwięki toniki, pulsu i odliczania są częścią zadania: przed dyktandem rytmicznym
  dwa takty odliczania jednym dźwiękiem (`DictationPlayback`).
- Melodia w wąskiej skali (`DictationRequest.Range`) może nie mieć pod ręką obu tonik.
  Dźwięk prowadzący opadał wtedy o septymę zamiast wejść na tonikę. `SingingTask` losuje
  taką melodię jeszcze raz (`HasSmoothEnding`).

**Polszczyzna:** wygenerowane zdania przeczytać wszystkie, a nie kilka przykładów.
Błędne były np. „To jest łączy…” i „To jednogłosowa…”. Bez form zależnych od płci
i bez żargonu.

## 4. Avalonia 11.2 w przeglądarce

- `Grid.ColumnSpacing` jeszcze nie istnieje.
- Wyśrodkowany `TextBlock` z łamaniem wierszy rysuje się przesunięty albo ucięty.
  Używać `TextLines.Wrap` albo rozciągnięcia.
- `TextBlock` bez `MaxWidth` przy pierwszym otwarciu ekranu potrafi pokazać stary
  tekst albo nic. Dlatego style w `DictationView.axaml` i `ResultsView.axaml` mają
  `MaxWidth` 2000.
- Wygrywa styl zapisany później, więc style zależne od wielkości okna (`low`,
  `narrow`, ustawiane w `DictationView.axaml.cs`) stoją na końcu `UserControl.Styles`.
- Kontrolka zmieniona tuż przed ukryciem panelu nie mierzy się od nowa. Odświeżyć
  ją przy pokazaniu.
- Powiązania z rzutowaniem typu, np. `$parent[Panel].((vm:MainViewModel)DataContext)`,
  budują się, ale program po uruchomieniu pokazuje pustą stronę. Gdy kontrolka ma inny
  `DataContext`, a widoczność zależy od starego, objąć ją panelem z `IsVisible`.
- Ukryta pięciolinia ma szerokość 0 i skalę 0. Nie dzielić przez nią.
- `DrawingGroup().Open()` nie działa. Do pomiaru wystarczy
  `RenderTargetBitmap` 1×1 i `CreateDrawingContext()`.
- W przeglądarce nie ma czcionek z symbolami (np. ⚙ albo ⚠). Rysować je jako `Path`
  lub w `VectorDrawing`. Znaki muzyczne pochodzą z czcionki Bravura.
- RadioButtony spoza okna mają jedną wspólną grupę, więc stary widok zmienia nowy.
- JSON tylko przez generowany `JsonSerializerContext`. Właściwości z `init` po
  wczytaniu bywają puste, więc `set`. `WhenWritingDefault` gubi `false`.
- Ostrzeżenia IL20xx przy budowaniu są nieszkodliwe.

- Enter przy otwartej liście wyboru ją zatwierdza, a przy zaznaczonej otwiera. W podglądzie klikać
  zielony przycisk.
- Klasa siatki `Exercise` podłączona do właściwości zależnej od `Kind` działa tylko
  wtedy, gdy ta właściwość jest w `NotifyPropertyChangedFor` przy `_kind`. Inaczej styl
  po cichu się nie włącza.
- Wartość wpisana wprost w kontrolce wygrywa ze stylem. Gdy ma zależeć od okna, dać ją
  do stylu, a z kontrolki usunąć.
- Szerokość pięciolinii zależy od liczby znaków przy kluczu. Układ oglądać i testować
  także w tonacji z trzema znakami, np. fis-moll.
- Nowy rodzaj wiersza w `SheetCanvas` ze stałą skalą trzeba dopisać w `GetLineEnds`, bo
  inaczej pięciolinia ma rozmiar 0 i jej nie widać.
- Mieszczenie się w oknie zależy od wylosowanych nut: triole mają cyfrę nad belką,
  a zła odpowiedź dodaje znaki. Test ma wstawiać najwyższy i najszerszy przypadek, a pięciolinii
  dać `ViewportHeight` w `FitSheets`.
- Po ostatniej nucie `ActiveBar` jest puste, a wysokość zapisu może się jeszcze zmienić.
  Dlatego `DictationView` sam pamięta takt, w którym uczeń pisał (`_writtenBar`).
- Nuty w dyktandach przewijają się same po każdej wpisanej nucie i po nowym pytaniu.
  Test widoku ma więc odczekać (`Settle`) po każdej nucie, a nie dopiero na końcu.
- `SheetCanvas` zmniejsza nuty, żeby zmieściły się w `ViewportHeight`, ale tylko do odstępu
  `SmallestSpacing` (8, w śpiewaniu 5). Poniżej tego zapis się przewija.
- Tekst dymka i opis po prawej (`Details`) dzielą jeden rząd, więc długi opis, np.
  „fis-moll harmoniczna · 3/4 · 8 taktów z przedtaktem”, zwęża dymek, a dodatkowy wiersz
  tekstu zabiera miejsce nutom i je przesuwa. Zależy to od wylosowanej tonacji. Test ma
  pokazać kilkadziesiąt zadań w oknie 1024×700, a nie jedno w każdym oknie.
- Klasa `low` to niskie okno, a `narrow` wąskie. Okno 1024×700 jest tylko `narrow`,
  więc zmniejszenie dodane dla `low` tam nie działa.
- Rzecz, która musi być duża, np. rysunek, w oknie 1280×593 nie zmieści się obok kart
  w `Work` (zostaje ok. 190 pikseli). Koło stoi w drugiej kolumnie siatki `Exercise`
  i ma całą wysokość pod dymkiem.
- Przycisk „Nauka z sową” widać tylko wtedy, gdy ćwiczenie ma karty (`ReviewKind`), a nie
  w każdym czytaniu nut.

## 5. Testy

- Cały zestaw to 3516 testów, około 14 minut. Co trwa najdłużej:
  `py narzedzia/postep.py najwolniejsze`. Limit to 20 minut. „Nie skończyły okna”
  bez błędów znaczy zwykle, że jakiś nowy test jest bardzo wolny.
- `SheetCanvas.GetPlace` jest wolne: szukać miejsc co 10 pikseli, a co piksel tylko tam,
  gdzie zaczyna się nowe. Sprawdzanie każdego piksela trwało 5 minut na jeden przypadek.
  Z `FindGap` tak samo, dlatego test czyta miejsca z `GapAreas`.
- Testy samego modelu ekranu nie wykryją błędu w XAML. Po zmianie widoku uruchomić też
  test, który go pokazuje (`ScreenTests`).
- Udawana przeglądarka, w której uczeń stuka w podanych chwilach: `Taps` w `Core.Tests`,
  a śpiewa do mikrofonu: `Microphone`.
- `Student` ma wyłączony dźwięk, więc `LastScore` po odpowiedzi jest puste. Gdy test ma sprawdzić,
  co wtedy brzmi, włączyć `IsSoundEnabled`. Celowy błąd wykryty przez test, który i bez niego nie
  przechodzi, nic nie znaczy: najpierw test musi przejść.
- Nowa właściwość ekranu, od której zależy widoczność przycisku, musi być w `NotifyState`. Test
  samego modelu tego nie zauważy, bo czyta ją wprost.
- Filtr w `testy.py` to fragment nazwy klasy albo testu, a nie folder.
- Własny program uruchamiający nie zna `params` w testach. xUnit w przeglądarce
  czyta tablice wyliczeń jako liczby, więc podawać listę. `[DisplayName("NN. …")]`
  działa tylko na klasie. Pakietu zbiorczego `xunit` nie dodawać.
- `GetView<T>()` dopiero po pokazaniu okna.
- Test nie może zależeć od szczęśliwego losowania ani od krótkiego czasu. W sześciu
  oknach naraz 6 sekund to za mało, 8 wystarcza.
- `BuildTask.Explain` wolno wywołać tylko po złej odpowiedzi. „Zła” odpowiedź w teście musi być zła przy
  każdym losowaniu: bemole przy wszystkich nutach bywają dobre, bo są tonacje i melodie z samymi bemolami.
- Celowy błąd znaleziony tylko przez niezwiązany albo niestabilny test nie jest
  dowodem. Zawieszenie się testów liczy się jako wykrycie, ale tylko przy wąskim
  filtrze: `mutacje.py` ma 420 s i jedno okno na błąd, więc szeroki filtr nie zdąży.
  Gdy zmiany nic nie wykrywa, bo niczego nie zmienia, ten kod jest zbędny i trzeba go usunąć.
- Nie uruchamiać dwóch zestawów naraz: mają te same porty i foldery. Z `mutacje.py` jest tak samo:
  pierwszy wynik wypisuje dopiero po paru minutach, więc cisza nie znaczy, że się przerwało. Uruchamiać
  z `py -u` jako zadanie w tle.
- `sprawdz_zmiany.py | tail && git commit` robi commit także mimo problemów, bo liczy
  się wynik ostatniego polecenia. Pisać `if py … > plik; then git commit …; fi`.
- W całym programie jest jeden przycisk „OK” (okno powitalne). Testy ekranu szukają
  go po napisie, więc w nowych okienkach dawać inny napis.
- Gdy w folderze są już zmiany następnego punktu, sprawdzić sam stan dodany do commita.
  Kopię robi się z folderu nadrzędnego, a pierwsze budowanie trwa około 3 minut:

  ```bash
  git ls-files -z "Moje KS" | git checkout-index -z --stdin --prefix="FOLDER/"
  py narzedzia/testy.py --katalog "FOLDER/Moje KS"
  ```

- Nazwa testu to angielskie zdanie, np. `Unknown_picture_draws_nothing`. `Textbook` ma
  wiadomości z teorii zapisane niezależnie od programu. Nowe fakty muzyczne w testach też
  brać ze źródła, a nie z kodu, który się sprawdza.
- Pomocnicy: `Ask` (pytania i zadania), `Student` (odpowiada na ekranie), `Reader`,
  `Writer`, `Textbook`, `SheetReader` (nuty), `Recordings`, `Storage`, `Files`,
  `Drawing` (piksele), `ScreenTests` (okna, `AssertFits`, `AssertTextsFit`,
  `InEveryWindow`).

## 6. Podgląd w przeglądarce

`py narzedzia/podglad.py start` w tle, potem w skrypcie w scratchpadzie:

```python
import sys; sys.path.insert(0, 'narzedzia')
from podglad import Ekran
e = Ekran(); e.klasa(6); e.klik(349, 143); e.obraz('dyktanda')
```

Pozycje w oknie 1400×900, sprawdzone na obrazach 25 grudnia 2026 r. Po dodaniu
kafelka się przesuwają, więc zawsze obejrzeć zrzut, zanim uzna się coś za błąd.

| Miejsce | Pozycje |
|---|---|
| okno powitalne „OK” | 700,509 |
| menu po uruchomieniu | Dyktanda 349,143; Teoria 500,143 |
| menu, gdy otwarte są Dyktanda albo Teoria | Dyktanda 319,143; Teoria 469,143 |
| „Co już umiem” | 1290,85 |
| opcje: klasa, własny zakres, zestawy dla uczniów, własne dyktanda, lista ustawienia | 141,292; 105,327; 110,358; 99,389; 141,596 |
| kolumny kafelków | x = 450, 710, 970, 1230 |
| „Zapisz, co słyszysz”, rzędy | y = 361, 468, 574 |
| po `e.kolko(800, 700, 900)`: „Rozpoznaj ze słuchu” | y = 331, 437, 543 |
| po tym samym przewinięciu: „Porównaj i policz” | y = 692, 798 |
| „Teoria”, rzędy | y = 387, 493, 599 („Transpozycja”, „Dopisz progresję”); 748, 828 („Progresja w zapisie”, przycięty dołem okna); dalej trzeba przewinąć |
| „Porządek w takcie”: kafelek; „Pokaż rozwiązanie”, „Dalej” | 970,487; 632,829; 760,829 |
| „Porządek w takcie”: kreski taktowe, belki, brak nuty, brak pauzy | 83,458; 194,458; 83,492; 194,492 |
| „Dokończ melodię”: kafelek; „Poprzednik”, „Pokaż przykład” | 1230,493; 385,304; 742,831 |
| „Zaśpiewaj z nut” po `e.kolko(800, 700, 3000)`: kafelek; lista „Śpiewam”; zielony przycisk | 450,820; 141,458; 385,831 |
| „Zaśpiewaj z nut”: „Śpiewam do mikrofonu”, a potem „Było kilka pomyłek”; „Śpiewam jeszcze raz” | 596,831; 638,831; 400,831 |
| „Wystukaj rytm” po tym samym przewinięciu: kafelek; lista „Stukam” i jej pozycje; „Stukam” | 710,820; 141,458 i 100,521 / 551 / 581; 385,831 |
| „Nauka z sową” w opcjach ćwiczenia | 140,440 |
| „Własne dyktanda”: „Wczytaj plik” na pustej liście; potem okno rośnie i przycisk schodzi niżej | 305,527 |
| próbny test: przycisk nad ćwiczeniami, „Zaczynam”, zadanie k w arkuszu | 1280,224; 382,490; 130,205 + 22·k |
| ćwiczenie: „Posłuchaj”, „Dalej”, „Inne ćwiczenie” | 385,304; 358,831; 1294,223 |
| „Zbuduj i zapisz”: „Pokaż rozwiązanie”, „Dalej” | 755,831; 888,831 |
| „Zapisz kadencję”: kafelek, „Pokaż rozwiązanie” przy funkcjach i przy nutach | 1230,574; 700,849; 755,849 |

Tekst w polu wpisywać po znaku (zdarzenie dispatchKeyEvent), bo insertText nie działa.
Karty z odpowiedziami najłatwiej wybierać klawiszem: `e.klawisz('1')`.
`e.zapisz('moje-ks-wyniki', …)` podstawia wyniki ucznia, a `e.zestaw({…})` otwiera
link do zestawu. `e.plik(x, y, ścieżka)` klika przycisk i podaje plik do okna wyboru.

Śpiew do mikrofonu udaje `narzedzia/mikrofon.py`: podstawia sztuczny głos z podanymi nutami
i pomyłkami, w dowolnej oktawie, z szumem i pulsem. Prawdziwego mikrofonu Chrome bez ekranu nie ma.

Nieszkodliwe wpisy w konsoli: favicon 404, `AbortError: The play() request was
interrupted`, `blob: ERR_FILE_NOT_FOUND`. `WYJĄTEK JS: ManagedError` to zawsze
prawdziwy błąd programu.

## 7. Nagrania i brzmienia

**Prawa.** Potrzebne są dwie rzeczy naraz: wolny utwór i wolne nagranie.

- Utwór jest wolny, gdy kompozytor zmarł ponad 70 lat temu. Szymanowski (zm. 1937)
  tak. **Lutosławski, Penderecki, Strawiński i Bernstein nie**, więc o nich tylko
  pytania bez dźwięku.
- W Unii wygasły prawa do nagrań wydanych przed 1963 r., ale utwór musi być wolny
  osobno. Dlatego na Commons są w domenie publicznej płyty z lat 50.
- Nagranie: domena publiczna, CC0, CC BY albo CC BY-SA. Na stronach bywają błędnie
  opisane, więc czytać opis, autora i źródło, a nie samą etykietę. Współczesny
  utwór „w stylu” epoki, np. „Gregorian Chant” Kevina MacLeoda, nie jest jej
  przykładem.

**Szukanie:** `py narzedzia/szukaj_nagran.py`. Wyszukiwarka Commons (`commons`) często
nie odpowiada, a polecenie `kategoria` działa od razu, np. dla „Audio files of music by
Karol Szymanowski”. Gdy plików jest ponad 100, licencje pokaże `opis`.

**Pobieranie:** jeden plik co 90 sekund, po błędzie 429 przerwa 10 minut. Skrypt sam
tego pilnuje, więc uruchomić go w tle i zająć się czymś innym.

**Wycinanie** (`narzedzia/nagranie.py`). Pakiety instaluje się w osobnym środowisku
w scratchpadzie: `py -m venv FOLDER`, potem `FOLDER/Scripts/python -m pip install numpy
soundfile pillow`.

1. `widmo` pokazuje na obrazie, gdzie jest głos, a gdzie wstęp i oklaski;
2. `ciche` podaje granice fraz;
3. `wytnij` zapisuje WAV w dobrym formacie i ustawia głośność.

**Czego pilnują testy `VoicesTests` i `EpochsTests`:** 3–5 nagrań na wykonawcę, 4 na epokę, 8–17 sekund, długość
w spisie co do 0,06 s, plik 80–400 kB, szczyt 0,25–0,99, średnia głośność 0,06–0,2,
ciche brzegi, licencja z listy, adres strony nagrania na Commons albo archive.org,
zgodność spisów w kodzie z `zrodla.txt`. Najlepsze są całe frazy 12–16 sekund.

**Podpis utworu** zaczyna się od pełnego nazwiska z `Epoch.cs` i przecinka, bo po nim
program znajduje nagrania kompozytora.

**Odtwarzanie:** `KSweb/wwwroot/ks-sound.js` gra jeden plik WAV naraz, a program sam
układa w nim wszystkie głosy. Nie podaje dokładnej chwili, gdy dźwięk zabrzmi.
Gdy ta chwila jest potrzebna, gra `ks-tap.js` przez Web Audio (`getOutputTimestamp`). Zdarzenia
mierzyć w JavaScripcie, bo do programu docierają z różnym opóźnieniem.
Tak samo działa `ks-mic.js`: gra puls, słucha mikrofonu przez `AudioWorklet` i sam liczy wysokość
głosu, a program dostaje tylko liczby. Mikrofon działa przez https i na localhost.
`SoundClips` pobiera nagranie dopiero przed graniem i trzyma cztery ostatnie.

## 8. Praca na tym komputerze

- Python z polskimi znakami: `py -X utf8`. Bez tego wypisywanie przerywa się
  w połowie i skrypt mógł zmienić tylko część plików.
- `Plan rozwoju.md` i `KSweb/Program.cs` mają końce wierszy CRLF, inne pliki zwykle
  LF. Zostawiać tak, jak jest. `grep` w Git Bash źle pokazuje znak CR; prawdę mówi
  `git ls-files --eol`. Ostrzeżenia gita o LF i CRLF są nieszkodliwe.
- Polecenie na pierwszym planie przerywa się po 120 sekundach. Dłuższe uruchamiać
  w tle.
- `grep` bez wyniku ma kod wyjścia 1, więc łączyć polecenia średnikiem, a nie `&&`.
  `grep` bez podanego pliku czeka na dane w nieskończoność.
- Usuwanie folderu ze zmienną w ścieżce jest blokowane. Podać pełną ścieżkę wprost.
- PDF czytać jako tekst: `pdftotext -layout`. Zamiany na obrazy nie ma.
- Na baterii komputer usypia po 5 minutach i zrywa połączenie z Chrome.
- Powiadomienia na telefon nie dochodzą. Informacje pisać w rozmowie.

## 9. Strony, których nie próbować

| Strona | Dlaczego |
|---|---|
| bjk.cea-art.pl | nieważny certyfikat |
| cea-art.pl | wyłączona, treść jest na gov.pl |
| ludowe.instrumenty.edu.pl | zły certyfikat; nagrania wymagają zgody instytutu |
| zenodo.org, musopen.org, smsuchabeskidzka.pl | odmawiają automatycznego pobierania |
| docplayer.pl | bez treści do pobrania |

Zbiory Musopen są na archive.org i tam działają. W podstawie programowej z 2026 r.
właściwe są strony 212–219; strony 125–133 dotyczą innego typu szkoły. W wymaganiach
dla klas 4–6 z Jeleniej Góry pierwsza część dotyczy cyklu 4-letniego: pominąć ją.
