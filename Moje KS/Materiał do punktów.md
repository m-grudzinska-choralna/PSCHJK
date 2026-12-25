# Materiał do punktów

Wymagania według klas, przykładowe zadania i gotowe części programu dla każdego
punktu z kolejki. Opis punktów jest w `Plan rozwoju.md`, a mapa kodu
w `Wskazówki techniczne.md`. Czytać tylko część punktu, który się robi. Po
skończeniu punktu usunąć jego część.

Wszystko pochodzi ze źródeł wymienionych na końcu, sprawdzonych 25 grudnia 2026 r.
Zdania zaczynające się od „Propozycja” to pomysły, jeszcze niesprawdzone w kodzie.

## 23d. Epoki i kompozytorzy

**Co obowiązuje obecną klasę 6** (podstawa z 2019 r., audycje muzyczne): uczeń
„wymienia i ogólnie charakteryzuje” epoki oraz twórczość „w szczególności”
J.S. Bacha, W.A. Mozarta, F. Chopina, K. Szymanowskiego i W. Lutosławskiego, zna
zawody i najważniejsze wydarzenia muzyczne. Podstawa z 2026 r. (s. 219): „wymienia,
porządkuje w czasie i rozróżnia epoki”, wymienia kompozytorów „z uwzględnieniem
kompozytorów polskich”, „przyporządkowuje utwór do epoki”.

| Klasa | Według wymagań szkoły |
|---|---|
| 5 | nazwy sześciu epok; cechy średniowiecza, renesansu i baroku; fuga i suita; J.S. Bach |
| 6 | klasycyzm, forma i cykl sonatowy, symfonia, sonata, koncert, opera, partytura, Mozart; romantyzm, Chopin i stylizacja muzyki ludowej; XX i XXI wiek, Szymanowski, Lutosławski; wydarzenia muzyczne |

Plan daje 23d klasie 6. Propozycja: nazwy epok i trzy pierwsze od klasy 5, reszta od
klasy 6, tak jak w wymaganiach.

**Program nauczania tej szkoły dla klasy 6:**

- średniowiecze: chorał gregoriański, ars antiqua i ars nova, Guido z Arezzo (zapis
  nutowy), „Bogurodzica”, „Gaude Mater Polonia”, Mikołaj z Radomia, Wincenty
  z Kielczy;
- renesans: muzyka kościelna i świecka, Wacław z Szamotuł, Mikołaj Gomółka;
- barok: Corelli, Vivaldi, Händel, Bach, polscy kompozytorzy;
- klasycyzm: Haydn, Mozart, Beethoven;
- romantyzm: Chopin, Moniuszko („ojciec polskiej opery narodowej”), Wieniawski;
- XX i XXI wiek: Szymanowski, Lutosławski.

Dla klasy 5 program ma też: Oskar Kolberg, tańce innych narodów (bolero, czardasz,
gawot, habanera, hopak, marsz, menuet, polka, tango, walc), balet, opera, operetka,
musical, nokturn, kołysanka, etiuda, fantazja, poemat symfoniczny, muzyka programowa
i absolutna.

**Zadania z Konina:** sześć fragmentów, do każdego wybór epoki z sześciu nazw
(„Wełtawa” Smetany, chorał gregoriański, Mozart KV 550, Schubert „Pstrąg”, utwór
z tabulatury Jana z Lublina, Bernstein); określ epokę, fakturę, rodzaj melodyki,
harmoniki i rytmiki, obsadę i budowę (Beethoven, II koncert fortepianowy).

**W kodzie:** pojęcia i przykłady jak w `WorkElementsExercise` (dziedziczy po
`FactsExercise`), nagrania jak w `VoicesExercise`. Propozycja: dwa ćwiczenia, „Epoki
i kompozytorzy” w „Teorii” i „Jaka to epoka?” ze słuchu. Do układania epok
w kolejności można użyć sposobu odpowiadania `Order`.

**Uwaga:** cechy epok nie mogą pasować do dwóch naraz, a kompozytorów z pogranicza
(Beethoven, Schubert) opisywać tak, jak robi to szkoła. Kompozytorzy o wspólnych
cechach muszą mieć w `MusicFact` tę samą rodzinę (`Family`), żeby nie było dwóch
dobrych odpowiedzi.

**Nagrania, które już są w programie i pasują:**

| Epoka | Pliki |
|---|---|
| renesans | chor-2 (Victoria) |
| barok | sopran-1 (Händel) |
| klasycyzm | orkiestra-2 (Mozart KV 550), kwartet-2 (Haydn), kwartet-3 (Mozart), bas-2 i bas-3 (Mozart), alt-1 (Gluck) |
| romantyzm | orkiestra-1 (Smetana), orkiestra-3 (Grieg), trio-1, 2, 3 (Mendelssohn), sopran-2 (Schubert), mezzosopran-1, 2, 3 (Schumann), alt-2 (Brahms) |
| XX wiek | chor-1 (Debussy), ale brzmi dawnie, więc do rozpoznawania epoki się nie nadaje |

**Tropy na Wikimedia Commons** (licencje odczytane 25 grudnia 2026 r.; przed użyciem
przeczytać jeszcze raz przez `szukaj_nagran.py opis`):

| Epoka | Nagranie | Licencja |
|---|---|---|
| średniowiecze | „Bogurodzica - Collegium Vocale.ogg” | CC BY 3.0 |
| średniowiecze | „Schola Gregoriana-Kyrie eleison.ogg”, „Schola Gregoriana-Ave Maria.ogg” i inne (polska schola) | CC BY-SA 3.0 |
| średniowiecze | „Puer.natus.est.ogg”, „Veni.sancte.spiritus.ogg” | domena publiczna |
| renesans | „Mikołaj Gomółka -- Kleszczmy rękoma.opus”, „Mikołaj Gomółka -- Nieście chwałę, mocarze.opus” i cztery dalsze | CC BY 3.0 |
| renesans | „Wacław z Szamotuł -- Alleluja. Chwalcie Pana Boga.opus” i dwa dalsze | CC BY 3.0 |
| renesans | Palestrina: siedem nagrań The Tudor Consort | CC BY 3.0 |
| barok | „Vivaldi - Four Seasons 1 Spring mvt 1 Allegro - John Harrison violin.oga” i pozostałe pory roku | CC BY-SA 4.0 |
| barok | „Bach - Harpsichord Concerto BWV 1055 - 1. Allegro.ogg”, „Corelli - Concerto Grosso in G minor - Christmas Concerto - part 1.ogg” | CC BY-SA 2.0 |
| barok | „Bach.Aria.Goldberg-Variationen.WerckmeisterIII.Harpsichord.Raumklang.ogg” | CC0 |
| klasycyzm | „The Evergreen Symphony Orchestra - Haydn's Symphony No.104 in D major, Hob.I-104 - I. Adagio-Allegro.ogg” i dalsze części | CC BY 3.0 |
| klasycyzm | Beethoven „Eroica”, „Egmont”, „Coriolan”; Mozart, uwertury (archive.org, `MusopenCollectionAsFlac`) | domena publiczna |
| romantyzm | Chopin gra Paderewski: „Mazurka in A minor, op. 17. No. 4-Victor 6448-performed by Ignace Jan Paderewski.mp3” (1923) | domena publiczna |
| romantyzm | Chopin: „Rondo a la mazur.ogg” (Christoph Zbinden) | CC BY-SA 4.0 |
| romantyzm | Moniuszko: „Prząśniczka.ogg”, 57 s; bez nazwisk wykonawców, chyba odtworzona z nut przez komputer | domena publiczna |
| XX wiek | „Szymanowski – Ściani dumbek Op. 58 No. 7.ogg”, „Szymanowski – Zarzyjze, kuniu Op. 58 No. 9.ogg” | CC BY 4.0 |
| XX wiek | „Claude Debussy - Première Arabesque - Patrizia Prati.ogg”, „Bartok - Romanian Folk Dances.ogg” | CC BY-SA 4.0 i 2.0 |

Lutosławskiego i Bernsteina nie wolno użyć jako dźwięku: utwory są chronione. Nie
znaleziono nagrań „Gaude Mater Polonia” ani utworów Wieniawskiego. Więcej Bacha jest
w kategoriach „Audio files of Brandenburg Concertos” i „Audio files of music by Johann
Sebastian Bach”.

**Od szkoły** (bez tego można zacząć): lista kompozytorów i utworów, patron.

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
  (arpeggio, pizzicato, tremolo, glissando), epokę;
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

## Źródła

Linki są w `Plan rozwoju.md`, w części „Źródła”. „Szkoła” znaczy tutaj PSM I stopnia
w Jeleniej Górze, „Konin” zbiór zadań dla nauczycieli z 2017 r., a „Odolanów”
i „Skawina” testy z maja 2020 r.
