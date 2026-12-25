# Stan prac

Notatka dla następnej sesji. Stan na 25 grudnia 2026 r., po punkcie 23a.
Uaktualniać po każdym punkcie: zmieniać wpisy, a nie dopisywać dziennika.

## 1. Cel i zasady

Są w `CLAUDE.md`. Opis każdego punktu, kolejność i warunki ukończenia są
w `Plan rozwoju.md`.

## 2. Gdzie jesteśmy

- Zrobione i zapisane w repozytorium na gałęzi „Dzwiek”: 1–8, 10, 14, 15, 16, 20,
  23a, 23b, 23c i 25.
- Następny w kolejce: **23d. Epoki i kompozytorzy**.
- Następna sesja ma robić wszystkie punkty z kolejki po kolei, aż do STOP. Zasady są
  w `CLAUDE.md`, w części „Praca ciągła i STOP”. Polecenie na początek: „Kontynuuj
  pracę z planu”.
- Żaden punkt nie jest zaczęty ani przerwany w połowie.

## 3. Decyzje i ich powody

| Decyzja | Powód |
|---|---|
| Docelowo powstaną wszystkie punkty z planu, w ustalonej kolejności | decyzja użytkownika; na początku kolejki jest to, co pomaga w teście CEA |
| Punkty robi się jeden po drugim, każdy ze sprawdzeniem i commitem, aż do STOP | polecenie użytkownika z 25 grudnia; zastępuje przerwę po punkcie 23a |
| STOP jest plikiem, a nie tylko słowem w rozmowie | działa też po skróceniu rozmowy i w nowej sesji |
| Nagrania tylko z domeny publicznej, CC0, CC BY i CC BY-SA | program jest publiczny; bez NC, ND i niejasnych licencji |
| Autorów i licencję widać dopiero po odpowiedzi | licencje wymagają podpisu, a przed odpowiedzią podpis zdradzałby rozwiązanie |
| Nagrania to osobne pliki WAV (IMA ADPCM), wczytywane przy graniu | program nie uruchamia się wolniej, a pliki mieszczą się w limicie Cloudflare |
| Głosy i zespoły z prawdziwych nagrań, a nie z banku brzmień | bank nie ma głosów solowych |
| Trio fortepianowe zamiast kwintetu fortepianowego w ćwiczeniu ze słuchu | brak nagrania kwintetu z pewną licencją; kwintet został jako pojęcie |
| W tańcach, dynamice i nagraniach nie ma „Wolniej” | wolniejsze granie zmieniałoby odpowiedź albo jest niemożliwe |
| Testy w Chrome, nie w Edge | decyzja użytkownika |
| Testy działają w przeglądarce | Smart App Control blokuje świeżo zbudowane biblioteki i zostaje włączone |

## 4. Nieudane próby i odrzucone pomysły

**Nagrania, których nie używać:**

- „Hallelujah” Händla: chór śpiewa z orkiestrą, więc pytanie o zespół miałoby dwie
  odpowiedzi.
- Kwintety fortepianowe: przy jednym nagraniu licencja CC BY była wpisana
  fałszywie, a przy drugim nie dało się potwierdzić domeny publicznej.
- „CC0” przy nagraniach Stile Antico: wątpliwe.
- dwsChorale: wszystkie głosy chóru nagrała jedna osoba.
- Włoski zbiór ICBSA: nie było wiadomo, kto śpiewa.
- Zbiór VocalSet: nie ma altu.

**Pobieranie:** Wikimedia przy szybkim pobieraniu odpowiada błędem 429. Działa
jeden plik co 90 sekund, a po błędzie 10 minut przerwy. Wyszukiwarka Commons bywa
przeciążona; pewniejsze jest czytanie zawartości kategorii.

**Układ ekranu:**

- Wyższy dymek sowy w wąskim oknie zabierał miejsce kartom ze znakami. Zamiast
  tego wyjaśnienie ma mniejszą czcionkę.
- Skrócenie jednego długiego przykładu nie wystarczyło, bo podobnych jest więcej.
- Odnośnik do licencji pod podpisem nie mieścił się w oknie 1024×768, dlatego stoi
  obok.
- Wyśrodkowany `TextBlock` z łamaniem wierszy rysuje się w Avalonii przesunięty
  albo ucięty. Używać `TextLines.Wrap` albo rozciągnięcia.

**Testy:**

- Test najdłuższych wyjaśnień musi uwzględniać dopisek po ostatnim pytaniu serii
  („Koniec serii… Gwiazdki…”), bo wtedy tekst jest najdłuższy.
- „Posłuchaj” zmienia położenie razem z układem. Zanim uzna się brak dźwięku za
  błąd, sprawdzić na obrazie, czy kliknięcie trafiło w przycisk.

## 5. Wymagania i preferencje użytkownika

Stałe zasady są w `CLAUDE.md`. Dodatkowo:

- Odpowiadać po polsku i bez żargonu, a w długiej pracy krótko informować
  o postępie.
- Robić dokładnie i dużo testować.
- Po każdym skończonym punkcie: wpis w planie, commit na bieżącej gałęzi i wersja
  lokalna na porcie 8080. Nie wysyłać na GitHub i nie wdrażać.
- STOP od użytkownika nie przerywa punktu: trzeba go dokończyć, sprawdzić i zapisać
  w commicie.
- Po każdym punkcie uaktualnić ten plik, żeby można było bezpiecznie otworzyć nową
  sesję.
- Pierwszy wiersz ostatniego commita widać na dole programu, więc tytuł ma być
  krótki i sensowny.
- W kodzie, dokumentach i commitach nie zapisywać danych osobowych. Folderu
  `Listy uczniow` nie otwierać.
- W tekstach programu unikać form zależnych od płci.

## 6. Pliki i linki

| Co | Gdzie |
|---|---|
| zasady pracy | `CLAUDE.md` (aktualny; `../.github/copilot-instructions.md` ma mniej) |
| punkty, kolejność, wymagania i egzamin CEA | `Plan rozwoju.md` |
| narzędzia do testów, podglądu, celowych błędów, nagrań, kontroli planu i STOP | `narzedzia` |
| nagrania oraz ich źródła, licencje i miejsca cięcia | `KSweb/wwwroot/nagrania`, opis w `zrodla.txt` |
| spis nagrań w programie | `Core/Models/Knowledge/VoiceRecordings.cs`; ma się zgadzać z `zrodla.txt` |
| wersja do obejrzenia | <http://localhost:8080> z `KSweb/publish-debug` |
| wersja dla Cloudflare | `KSweb/publish`, tworzy ją `.vscode/publish-cloudflare.ps1` |

Źródła przydatne w 23d:
[kolekcja Musopen](https://archive.org/details/MusopenCollectionAsFlac) (domena
publiczna, utwory od klasycyzmu do późnego romantyzmu)
i [National Jukebox](https://www.loc.gov/collections/national-jukebox/) (płyty
sprzed 1923 r.).

Nowy fragment nagrania powinien pasować do obecnych: 12–16 sekund od początku do
końca frazy, jeden kanał, IMA ADPCM, 44 100 Hz (stare płyty 22 050 Hz), średnia
głośność około 0,12, łagodne wejście i wyciszenie. Pilnują tego testy
`VoicesTests`.

## 7. Otwarte problemy i rzeczy niesprawdzone

- **Brzmienia nikt jeszcze nie ocenił słuchem.** Fragmenty nagrań wybrano
  z wykresów dźwięku. Stare płyty z lat 1904–1924 szumią.
- **Program sprawdzono tylko w przeglądarkach Chrome i Edge na Windowsie.**
  Firefoksa ani Safari na iPadzie i iPhonie nie sprawdzano, a tam dźwięk może
  działać inaczej.
- Wersji z punktem 23a nie wdrożono jeszcze na Cloudflare.
- Nie ma nagrania kwintetu fortepianowego.
- Nie wiadomo, jakiego podziału instrumentów na grupy uczy szkoła. Pytanie jest
  w planie, przy punkcie 6.
- Do 23d przydadzą się od szkoły: lista kompozytorów i utworów oraz patron. Bez
  nich można oprzeć się na podstawie programowej.
- Pozostałe drobne sprawy są w planie, w częściach „Co warto jeszcze sprawdzić”
  i „O czym pamiętać”.

## 8. Materiał do następnego punktu: 23d

**Do rozważenia na początku:** plan daje 23d klasie 6, ale wymagania szkoły
w Jeleniej Górze zaczynają epoki rok wcześniej.

| Klasa | Według wymagań edukacyjnych |
|---|---|
| 5 | nazwy epok: średniowiecze, renesans, barok, klasycyzm, romantyzm, muzyka XX i XXI wieku; cechy średniowiecza, renesansu i baroku; J.S. Bach |
| 6 | cechy klasycyzmu, romantyzmu i muzyki XX i XXI wieku; W.A. Mozart, F. Chopin (także stylizacja muzyki ludowej), K. Szymanowski, W. Lutosławski |

Program nauczania tej szkoły dla klasy 6 wymienia szerzej:

- **średniowiecze:** chorał gregoriański, Guido z Arezzo, „Bogurodzica”, „Gaude
  Mater Polonia”, Mikołaj z Radomia, Wincenty z Kielczy;
- **renesans:** Wacław z Szamotuł, Mikołaj Gomółka;
- **barok:** Corelli, Vivaldi, Händel, Bach i kompozytorzy polscy;
- **klasycyzm:** Haydn, Mozart, Beethoven;
- **romantyzm:** Chopin, Moniuszko, Wieniawski i kompozytorzy zagraniczni;
- **XX i XXI wiek:** Szymanowski, Lutosławski.

Podstawa programowa: uczeń „rozróżnia epoki twórczości muzycznej”, „przyporządkowuje
utwór do epoki, w której powstał” i wymienia kompozytorów różnych epok, także
polskich.

W zbiorze z Konina (zadanie 18) uczeń słucha sześciu fragmentów i wybiera epokę
z sześciu nazw: średniowiecze, renesans, barok, klasycyzm, romantyzm, XX wiek.
Przykłady: Smetana „Wełtawa”, chorał gregoriański, Mozart Symfonia g-moll KV 550,
Schubert „Pstrąg”, utwór z tabulatury Jana z Lublina, Bernstein.

Źródła: [wymagania, audycje muzyczne, klasy 5 i 6](https://www.gov.pl/attachment/6e72f57c-c95f-428c-acf7-df194905b1c8)
i [program nauczania, wiedza o muzyce, klasy 4–6](https://www.gov.pl/attachment/5d7fdda8-95b0-4bb4-afe7-38c412ab6f1b).

Nagrania w programie, które już pasują do epok: Mozart KV 421 i KV 550, Haydn,
Händel, Dvořák, Smetana, Grieg, Mendelssohn, Schubert, Schumann, Brahms, Victoria.

## 9. Wskazówki techniczne do dalszych punktów

Pomysły, jeszcze niesprawdzone w kodzie:

- **19 i 21** warto oprzeć na wspólnej części: zestaw zadań z podsumowaniem.
- **13:** poprzednik i następnik program już układa, w punktach 15 i 23b.
- **17:** `KSweb/wwwroot/ks-sound.js` odtwarza jeden plik WAV naraz i nie podaje
  dokładnego początku dźwięku. Potrzebne będzie Web Audio. Przyda się też w 18b.
- **22:** plik `.mxl` to skompresowany MusicXML, więc trzeba go wczytać jako bajty,
  a nie tekst.
- **23e:** na Wikimedia Commons są „HurdySample.ogg” (lira korbowa, domena
  publiczna) i „Friction drum in action.ogg” (burczybas, CC BY-SA 4.0). Licencje
  trzeba sprawdzić jeszcze raz przed użyciem.

## 10. Jak dodać ćwiczenie

Najlepiej wzorować się na commitach „23a. Głosy i zespoły” i „23c. Tańce narodowe”.

1. Klasa ćwiczenia w `Core/Models/Knowledge`, `Listening`, `Theory` albo
   `Comparing`. Dziedziczy po `EarExercise`, a pojęcia po `FactsExercise`.
2. `DictationKind.cs`: nowa wartość na końcu wyliczenia i wiersz w spisie z nazwą,
   opisem, klasą i działem. Nazwa wartości jest kluczem zapisanych wyników ucznia,
   więc potem jej nie zmieniać.
3. `DictationViewModel.Series.cs`: wpis w `CreateExercise`.
4. Rysunki na kartach: `Core/Controls`, dołączone w `EarPicture.cs`.
5. Nagrania: plik w `KSweb/wwwroot/nagrania`, wpis w `VoiceRecordings.cs`
   i w `zrodla.txt`.
6. Własne testy oraz te, w których jest spis albo liczba ćwiczeń:
   `EarExerciseTests`, `ResultsViewModelTests`, `StudyExerciseTests`,
   `ConstructionViewTests`, `DictationViewTests`, a przy rysunkach
   `EarPictureTests`.
