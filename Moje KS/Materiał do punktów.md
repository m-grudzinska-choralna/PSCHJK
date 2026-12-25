# Materiał do punktów

Wymagania według klas, przykładowe zadania i gotowe części programu dla każdego
punktu z kolejki. Opis punktów jest w `Plan rozwoju.md`, a mapa kodu
w `Wskazówki techniczne.md`. Czytać tylko część punktu, który się robi. Po
skończeniu punktu usunąć jego część.

Wszystko pochodzi ze źródeł wymienionych na końcu, sprawdzonych 25 grudnia 2026 r.
Zdania zaczynające się od „Propozycja” to pomysły, jeszcze niesprawdzone w kodzie.

## 19. Próbny test CEA

Test trwa 60 minut razem z czynnościami organizacyjnymi. W roku 2024/25 miał
8 zadań z kształcenia słuchu i 6 z audycji muzycznych.

**Ile razy gra się przykład:**

| Zadanie | Odolanów | Skawina | Konin |
|---|---|---|---|
| interwały | 5 po 2 razy | 5 po 1 raz | kolejność czterech: 2 razy; wskaż właściwy: 1 raz |
| trójdźwięki i D7 | 5 po 2 razy, D7 3 po 2 razy | 5 po 2 razy | 1 raz |
| gamy | 3 po 2 razy | 5 po 1 raz | 2 razy |
| łańcuszek interwałów | | | 7 razy |
| interwał początkowy i końcowy | 2 razy | | 2 razy |
| uzupełnianie i korekta zapisu | 6 razy | | 4 razy |
| dyktando | | 6 razy | melodia z funkcjami: 6 razy |
| kolejność motywów rytmicznych | 5 razy | | |
| zgodność z zapisem: prawda czy fałsz | 2 razy | | wybór zapisu rytmu: 2 razy |

**Zadania z wiedzy o muzyce w zbiorze z Konina:**

- przyporządkuj terminy do form: refren i kuplety – rondo, temat i kontrapunkt –
  fuga, temat i przetworzenie – forma sonatowa;
- przyporządkuj faktury do utworów: chorał gregoriański, pieśń i rondo, fuga
  i inwencja;
- przyporządkuj określenia: melodyka ornamentalna, kantylenowa i deklamacyjna;
  rytmika swobodna i synkopowana; harmonika atonalna, modalna i funkcyjna;
- rozpoznaj instrument i jego grupę, zespół, głos, tempo, taniec, artykulację
  (arpeggio, pizzicato, tremolo, glissando), epokę („Jaka to epoka?”);
- budowa okresowa czy ewolucyjna, np. „Wlazł kotek na płotek”.

Sposoby pytania w zbiorze: uzupełnianie, przyporządkowywanie, dopasowywanie,
wykluczanie, porządkowanie, korygowanie, dopisywanie, określanie, budowanie. Program
nie ma jeszcze przyporządkowywania par i wykluczania.

**W kodzie:** każde ćwiczenie przyjmuje w konstruktorze `Random?`, więc zestaw da się
ułożyć z jednego numeru. Wyniki zapisuje się jak w punkcie 20 (`StudyResults`).
Propozycja: od razu zrobić z zestawu osobną klasę, bo ten sam zestaw zadań
z podsumowaniem będzie potrzebny w punkcie 21.

## 21. Zestawy dla uczniów

- Link musi mieć: kod ćwiczenia (`StudyExercise.Code`), klasę albo własny zakres
  (`OwnLevel`, zapis JSON), liczbę przykładów, numer losowania i wersję losowania.
- Propozycja: dane umieścić po `#`, bo tej części adresu przeglądarka nie wysyła na
  serwer.
- Zamiast nazwisk numery. Do domu tylko od klasy 4.
- Wersję losowania zwiększać przy każdej zmianie, po której ten sam numer daje inne
  przykłady. Powinien tego pilnować test.

## 24. Zapisywanie kadencji

| Klasa | Kadencje według wymagań i programu |
|---|---|
| 5 | doskonała mała i wielka, zawieszona, w dur naturalnym i moll harmonicznym |
| 6 | także zwodnicza i plagalna |

Konin: podpisz funkcje pod akordami (T, S, D, °T, °S); zapisz cztery takty najwyższego
głosu i funkcje, np. T T D7 D7 (przykład gra 6 razy).

**W kodzie:** `ChordProgression` układa akordy, podpisy, dźwięk i zapis (bas 9–20,
wyższe głosy 20–34), a `GrandStaff` rysuje dwie pięciolinie. `BuildAnswer` i `SlotStaff`
piszą tylko na jednej, więc wpisywanie na dwóch trzeba dodać. Dlatego propozycja: zacząć
od samych funkcji, potem bas albo najwyższy głos, a całe akordy na końcu.

## 9. Koło kwintowe

| Klasa | Według wymagań i programu |
|---|---|
| 2 | kolejność krzyżyków i bemoli przy gamach G-dur i F-dur |
| 5 | pokrewieństwo kwintowe, tonacje równoległe i jednoimienne, ze słuchu i z zapisu |
| 6 | następstwo kwintowe od C-dur i a-moll w górę i w dół do 7 znaków, znaki z pamięci, określanie tonacji do 7 znaków |

Konin: „W każdym takcie podpisz gamę równoległą oraz znaki przykluczowe dla danej pary
gam. Uważaj na klucze!”; podaj tonację przykładu, jej triadę, gamę równoległą
i jednoimienną.

**W kodzie:** `Tonality.All` ma 30 tonacji, `Relative` podaje równoległą,
`KeySignLetters` znaki, `CreateScale` gamę. Znaki przy kluczu uczeń już pisze
(`BuildAnswer.ChangeKey`). Pytania o tonację wzorować na `ReadKeysExercise`.

## 11. Porządek w takcie

| Klasa | Według wymagań i programu |
|---|---|
| 3 | grupowanie i synkopa |
| 4 | takty 2/4, 3/4, 4/4, 3/8 i 6/8, triola ósemkowa, synkopy |
| 5 | pauza szesnastkowa, pauza ósemkowa z kropką, dwie kropki, szesnastka z kropką i trzydziestodwójka, rytm punktowany, zrywany i synkopowany |
| 6 | cztery trzydziestodwójki, ósemka z dwiema kropkami i trzydziestodwójka, duola; pojęcia: multimetria, polimetria, muzyka ataktowa |

Konin: „postaw kreski taktowe, ugrupuj prawidłowo wartości rytmiczne, dopisz brakujące
kropki” (przykład gra 4 razy); uzupełnij puste miejsca brakującymi wartościami.

**W kodzie:** `RhythmicGrouping` łączy nuty w grupy, `Metre` zna granice grup
(`IsGroupBorder`), `StudyLevel.Rhythms` podaje materiał klasy, `BeamGroup` rysuje belki.
Zadanie bez dźwięku może mieć kilka dobrych rozwiązań, więc porównywać z zasadami,
a nie z jednym wzorem.

## 13. Dokończ melodię

- Klasy 1–3: improwizowanie zakończenia. Klasy 4–6: następnik do podanego poprzednika.
- Konin: dopisz następnik i podpisz, jaki instrument gra poprzednik, a jaki następnik
  (Grieg, flet i obój); dokomponuj zakończenie tańca i wybierz tempo.

**W kodzie:** `WorkComposer.CreatePeriod` układa poprzednik zakończony na dominancie
i następnik zakończony na tonice. `DictationAnswer` umie zablokować podane takty i zostawić
resztę do wpisania.

## 12. Transpozycja i progresja

| Klasa | Według wymagań i programu |
|---|---|
| 4 | pojęcie transpozycji, proste przykłady o podany interwał i do podanej tonacji |
| 5 | zapis melodii o sekundę wielką i małą wyżej lub niżej |
| 6 | o tercję wielką i małą wyżej lub niżej; progresja |

**W kodzie:** `MusicInterval.Above` i `Below`, `MusicNote.Move`, pisanie z `BuildTask`,
wskazywanie w nutach z „Znajdź interwał”, progresja z `MelodyFeatureExercise`.

## 18a. Czytanie nut głosem, bez mikrofonu

- Klasa 3: a vista łatwa melodia. Klasa 4: także klucz basowy i zmiana klucza.
- Klasy 4–6: nauczyć się z zapisu 4–8 taktów i zaśpiewać bez nut. Propozycja: wariant,
  w którym nuty znikają.
- Przed śpiewaniem utrwalenie tonacji: trójdźwięk toniczny albo triada, od klasy 5 także
  D7 z rozwiązaniem.
- Śpiewa się nazwami literowymi, solmizacją albo na sylabie „la”.

**W kodzie:** melodie z `DictationGenerator`, tonika i odliczanie z `DictationPlayback`.
Samoocena nie jest wynikiem sprawdzonym przez program, więc w „Co już umiem” trzeba ją
odróżnić.

## 17. Wystukiwanie rytmu

- Od klasy 1. W klasie 6 dwa głosy, prawą i lewą ręką, oraz rytm z pamięci, 4–8 taktów.
- `ks-sound.js` odtwarza jeden plik przez `Audio` i nie podaje dokładnego początku
  dźwięku. Potrzebne jest Web Audio: czas z `AudioContext.currentTime` i opóźnienie
  z `outputLatency`.
- Chwilę naciśnięcia mierzyć w JavaScripcie, bo Avalonia obsługuje zdarzenie z różnym
  opóźnieniem.

## 22. Własne dyktanda z MuseScore

- `.musicxml` to tekst, a `.mxl` skompresowany plik, więc trzeba czytać bajty.
  `FileExchange.Open` oddaje teraz tylko tekst.
- Czego program nie umie zapisać, sprawdzić od razu i napisać nauczycielowi zrozumiale:
  który takt i co w nim jest.
- **Od użytkownika potrzebne są 2–3 przykładowe pliki.** Bez nich da się zrobić testy na
  plikach ułożonych samemu, ale nie wiadomo, co naprawdę zapisuje jego MuseScore.

## 23e. Instrumenty ludowe

Podstawa z 2026 r. (s. 218–219): „na podstawie przykładów słuchowych oraz materiałów
wizualnych rozpoznaje polskie instrumentarium ludowe, w tym burczybas, cymbały,
diabelskie skrzypce, dudy, ligawkę, lirę korbową”. Nie ma ich w podstawie z 2019 r.,
która obowiązuje obecne klasy 5 i 6.

| Instrument | Co znaleziono |
|---|---|
| cymbały | brzmienie „Dulcimer” w banku; nagranie „"Gypsy Rag" by Gypsy Countess Verona (1916).oga”, domena publiczna |
| dudy | brzmienie „Bagpipes” w banku |
| lira korbowa | „HurdySample.ogg”, domena publiczna, 36 s, słaby mikrofon i stuk klawiszy |
| burczybas | „Friction drum in action.ogg”, CC BY-SA 4.0, 18 s; „Zambomba.ogg”, CC BY-SA 3.0, 21 s: podobny bęben hiszpański |
| ligawka | nic; „Anica Drăgoi - A porcilor (Tulnic).ogg” to instrument rumuński |
| diabelskie skrzypce | nic |

„Nl-Doedelzak-article.ogg” to czytany artykuł, a nie muzyka. Propozycja, gdy nagrań nie
będzie: dźwięk dla czterech instrumentów, a ligawka i diabelskie skrzypce na rysunkach
i w pytaniach o budowę.

## 18b. Czytanie nut głosem, z mikrofonem

- Mikrofon działa tylko przez https albo na localhost i wymaga zgody w przeglądarce.
- Wysokość dźwięku wykrywać w JavaScripcie. Nagrania nigdzie nie wysyłać ani nie
  zapisywać.
- Potrzebne od użytkownika: na jakim sprzęcie uczniowie ćwiczą w domu.

## Różnice między źródłami

| Sprawa | Jak jest w programie i dlaczego |
|---|---|
| interwały w klasie 1 | 1, 3>, 3, 5 i 8, według programu nauczania; wymagania tej samej szkoły podają 1, 2>, 2, 5 i 8 |
| D9, skale modalne, pentatonika, interwały złożone, podwójnie zwiększone | są w programie szkoły, ale nie w podstawie, więc pominięte |
| moll melodyczna | nie ma jej w podstawie, ale jest w programach szkół; można ją odznaczyć |
| instrumenty ludowe | tylko w podstawie z 2026 r. |
| lata epok | umowne, według zpe.gov.pl: 500, 1450, 1600, 1750, 1820 i 1900; inne podręczniki podają np. 1430 albo 1827 |
| Mikołaj z Radomia, Beethoven, Schubert, Grieg | z pogranicza epok; na kartach nie ma wtedy sąsiedniej epoki, bo też bywa uznawana |

## Źródła

Linki są w `Plan rozwoju.md`, w części „Źródła”. „Szkoła” znaczy tutaj PSM I stopnia
w Jeleniej Górze, „Konin” zbiór zadań dla nauczycieli z 2017 r., a „Odolanów”
i „Skawina” testy z maja 2020 r.
