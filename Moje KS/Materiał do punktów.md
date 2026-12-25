# Materiał do punktów

Wymagania według klas, przykładowe zadania i gotowe części programu dla każdego
punktu z kolejki. Opis punktów jest w `Plan rozwoju.md`, a mapa kodu
w `Wskazówki techniczne.md`. Czytać tylko część punktu, który się robi. Po
skończeniu punktu usunąć jego część.

Wszystko pochodzi ze źródeł wymienionych na końcu, sprawdzonych 25 grudnia 2026 r.
Zdania zaczynające się od „Propozycja” to pomysły, jeszcze niesprawdzone w kodzie.

## 12. Transpozycja i progresja

| Klasa | Według wymagań i programu |
|---|---|
| 4 | pojęcie transpozycji, proste przykłady o podany interwał i do podanej tonacji |
| 5 | zapis melodii o sekundę wielką i małą wyżej lub niżej |
| 6 | o tercję wielką i małą wyżej lub niżej; progresja |

**W kodzie:** `MusicInterval.Above` i `Below`, `MusicNote.Move`, pisanie z `BuildTask`,
wskazywanie w nutach z „Znajdź interwał”, progresja z `MelodyFeatureExercise`.

**Propozycja podziału, przemyślana na kodzie, ale nienapisana:** trzy kafelki w „Teorii”.

- „Transpozycja” (od klasy 4, `BuildExercise`). Melodia z siedmiu nut stoi na górnej
  pięciolinii, a uczeń pisze pod nią nuta pod nutą. „Ćwiczę”: do tonacji, oktawa i sekunda
  wielka od klasy 4, sekunda mała od 5, tercje od 6. „Znaki tonacji” jak w „Zapisz gamę”:
  w klasie 4 są przy kluczu, a od klasy 5 dopisuje je uczeń.
- „Dopisz progresję” (klasa 6, `BuildExercise`): dwa ogniwa są podane, dwa pisze uczeń.
  Tylko w dur, bo w moll trzeba by jeszcze wybrać odmianę gamy.
- „Progresja w zapisie” (klasa 6, `EarExercise` w trybie `Reading`, bez kart sowy): co dzieje
  się z motywem, o ile się przesuwa, ile razy wraca. Nie pytać o długość motywu: motyw
  półtaktowy o sekundę to zarazem jednotaktowy o tercję, więc byłyby dwie odpowiedzi.
- Melodia: `DictationGenerator` z rodzajem `Melody` (ćwierćnuty i dłuższa nuta na końcu),
  2 takty 4/4, 4 takty 2/4 albo 3 takty 3/4. Nową nutę daje `MusicNote.Move`.
- Tonacje najpierw z klasy. O sekundę małą od C-dur takich nie ma, więc potem do czterech
  znaków. W klasie 4 bez podwyższonego VII stopnia.
- Do dopisania w `BuildTask`: melodia wzorcowa z własną tonacją, metrum i fragment do
  posłuchania od początku (`Aids` pojawiają się dopiero po pomyłce). `NoteStack` rysuje
  tylko całe nuty, a gotowe są znaki `cwiercnuta_w_gore`, `polnuta_w_gore` i podobne.
  Rozwiązanie bez wzoru, bo wspólny test zadań sprawdza jego tonację.
- Dwie pięciolinie mieszczą się w małym oknie przy `VoiceRange` ok. 21–35 w kluczu
  wiolinowym i 9–23 w basowym.
- Przy okazji poprawić błąd w „Cechach melodii”, opisany w `Stan prac.md`, część 7.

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
