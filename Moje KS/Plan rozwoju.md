# Plan rozwoju programu „Moje KS”

Stan na 26 grudnia 2026 r.

Dokument opisuje wszystkie punkty z listy propozycji, zrobione i te, które
zostały. Osobna część dotyczy egzaminu CEA w klasie 6: co na nim jest, co program
już ćwiczy i czego jeszcze brakuje.

Zakres to szkoła muzyczna I stopnia w cyklu sześcioletnim. Docelowo mają powstać
wszystkie punkty, w kolejności opisanej w części
[Kolejność wdrażania](#kolejność-wdrażania).

## Przegląd

| Nr | Punkt | Klasy | Stan | Nakład | Etap |
|---|---|---|---|---|---|
| 1 | [Gamy ze słuchu](#1-gamy-ze-słuchu) | 3–6 | zrobione | | |
| 2 | [Funkcje harmoniczne i kadencje](#2-funkcje-harmoniczne-i-kadencje) | 4–6 | zrobione | | |
| 3 | [Stopnie gamy](#3-stopnie-gamy) | 1–6 | zrobione | | |
| 4 | [Cechy melodii](#4-cechy-melodii) | 1–6 | zrobione | | |
| 5 | [Interwały w melodii](#5-interwały-w-melodii) | 2–6 | zrobione | | |
| 6 | [Jaki to instrument?](#6-jaki-to-instrument) | 1–6 | zrobione | | |
| 7 | [Zbuduj na pięciolinii](#7-zbuduj-na-pięciolinii) | 1–6 | zrobione | | |
| 8 | [Trójdźwięki, gamy i tonacje z zapisu](#8-trójdźwięki-gamy-i-tonacje-z-zapisu) | 1–6 | zrobione | | |
| 9 | [Koło kwintowe](#9-koło-kwintowe) | 4–6 | zrobione | | |
| 10 | [Znaki i określenia](#10-znaki-i-określenia) | 1–6 | zrobione | | |
| 11 | [Porządek w takcie](#11-porządek-w-takcie) | 2–6 | zrobione | | |
| 12 | [Transpozycja i progresja](#12-transpozycja-i-progresja) | 4–6 | zrobione | | |
| 13 | [Dokończ melodię](#13-dokończ-melodię) | 4–6 | zrobione | | |
| 14 | [Triola, przedtakt i łuk](#14-triola-przedtakt-i-łuk) | 2–6 | zrobione | | |
| 15 | [Bogatsze melodie](#15-bogatsze-melodie) | 4–6 | zrobione | | |
| 16 | [Własny zakres materiału](#16-własny-zakres-materiału) | 1–6 | zrobione | | |
| 17 | [Wystukiwanie rytmu](#17-wystukiwanie-rytmu) | 1–6 | zrobione | | |
| 18 | [Czytanie nut głosem](#18-czytanie-nut-głosem) | 1–6 | zrobione | | |
| 19 | [Próbny test CEA](#19-próbny-test-cea) | 6 | zrobione | | |
| 20 | [Co już umiem](#20-co-już-umiem) | 1–6 | zrobione | | |
| 21 | [Zestawy dla uczniów](#21-zestawy-dla-uczniów) | 1–6 | zrobione | | |
| 22 | [Własne dyktanda z MuseScore](#22-własne-dyktanda-z-musescore) | 1–6 | zrobione | | |
| 23 | [Wiedza o muzyce](#23-wiedza-o-muzyce) | 4–6 | zrobione | | |
| 24 | [Zapisywanie kadencji](#24-zapisywanie-kadencji) | 5–6 | zrobione | | |
| 25 | [Porównaj z zapisem](#25-porównaj-z-zapisem) | 2–6 | zrobione | | |

Etapy są opisane w następnej części. Nakład pracy:

- **mały**: rozbudowa gotowego ćwiczenia;
- **średni**: nowe ćwiczenie z części, które program już ma;
- **duży**: mechanizm, którego program jeszcze nie ma.

Klasy podano według programów nauczania szkół, bo podstawa programowa nie dzieli
materiału na klasy. Interwały są zapisane tak jak w programie: `3>` to tercja
mała, `3` wielka, `4<` kwarta zwiększona, `5>` kwinta zmniejszona.

## Kolejność wdrażania

Kolejność wynika z trzech zasad:

1. Najpierw to, z czego korzystają inne punkty, żeby niczego nie przerabiać.
2. Potem materiał do testu CEA, który odbędzie się 8 czerwca 2027 r.
3. Na końcu to, czego pisemny test nie sprawdza, i punkty najbardziej ryzykowne.

**Kolejka jest pusta: wszystkie punkty z listy są zrobione.** Ich opisy są
w części „Zrobione”. Numery punktów się nie zmieniają: „popraw 19” to zawsze
„Próbny test CEA”.

Nowy punkt dopisać do przeglądu z następnym numerem, a tutaj do tabeli z kolumnami
„Punkt”, „Nakład” i „Dlaczego w tym miejscu”. Następny jest zawsze pierwszy punkt
w tabeli. Liczbę punktów poprawić też w `narzedzia/sprawdz_plan.py`.

### Kiedy punkt jest gotowy

- Ćwiczenie działa w klasach podanych przy punkcie, korzysta z zakresu z punktu 16
  i zapisuje wyniki tak jak w punkcie 20.
- Ma testy w `Core.Tests`, a wszystkie testy projektu przechodzą.
- Jest obejrzane w przeglądarce, także w oknie 1024×700 i po odpowiedzi ucznia.
- Ten plik jest uaktualniony: stan w przeglądzie, kolejka, opis w części
  „Zrobione” i część o egzaminie CEA.
- `Stan prac.md`, `Wskazówki techniczne.md` i `Materiał do punktów.md` są
  uaktualnione, więc pracę można kontynuować w nowej sesji.

Po każdym punkcie zmiany są od razu zapisywane w repozytorium. Wdrożenie na
Cloudflare robi się osobno, po sprawdzeniu programu.

### Praca ciągła i zatrzymanie

Po poleceniu „Kontynuuj pracę z planu” Claude robi punkty z kolejki jeden po
drugim. Każdy kończy się dokładnym sprawdzeniem i commitem. Pracę można zatrzymać
na trzy sposoby:

- napisać w rozmowie „STOP”;
- uruchomić w VS Code zadanie „STOP po bieżącym punkcie” (menu Terminal);
- utworzyć plik `STOP.txt` w folderze `Moje KS`.

Bieżący punkt zostanie wtedy dokończony, razem ze sprawdzeniem i commitem,
a następny się nie zacznie. Zatrzymanie cofa zadanie „Cofnij STOP” albo ponowne
polecenie „Kontynuuj pracę z planu”.

### Co przygotować wcześniej

Te rzeczy trzeba zdobyć poza programem. Wszystkie są potrzebne dopiero od etapu 4.

| Do punktu | Co będzie potrzebne |
|---|---|
| 23d (zrobione) | kompozytorzy i utwory, których uczy szkoła, i patron szkoły: do porównania z listą w programie |
| 19 (zrobione) | arkusz testu CEA z poprzednich lat, jeśli szkoła go ma: do porównania układu, punktów i liczby odtworzeń |
| 22 (zrobione) | dwa albo trzy dyktanda wyeksportowane z MuseScore jako MusicXML: do sprawdzenia, czy wczytają się bez poprawek |
| 23e (zrobione) | nagrania polskiego burczybasa, diabelskich skrzypiec i ligawki, z pisemną zgodą autora: teraz burczybasa zastępują podobne bębny, a dwa ostatnie instrumenty nie mają dźwięku |
| 18b (zrobione) | próba z prawdziwym głosem dziecka i sprzętem, na którym uczniowie ćwiczą w domu |

## Zrobione

Kod i testy są w repozytorium na gałęzi „Dzwiek”. Punkty 1–6 są w zmianie „1-6”,
a nazwa każdej następnej zaczyna się od numeru punktu.

### Co mają wspólnego ćwiczenia 1–6

- Są w menu „Dyktanda”, w części „Rozpoznaj ze słuchu”.
- Seria ma dziesięć pytań. Uczeń słucha, wybiera kartę z odpowiedzią i od razu
  widzi, czy trafił. Za każde trzy dobre odpowiedzi w serii dostaje gwiazdkę.
  Inaczej działa tylko „Łańcuszek interwałów”, opisany w punkcie 5.
- Po odpowiedzi pojawia się wyjaśnienie pełnym zdaniem i zapis w nutach. Można
  jeszcze raz posłuchać całości, a w wielu ćwiczeniach także krótkich
  fragmentów.
- Wszystkie odpowiedzi trafiają się równie często, więc zgadywanie nie pomaga.
- Klasę albo własny zakres wybiera się w „Opcjach” i program pamięta wybór.
  Ćwiczenie dla starszych klas też można otworzyć: używa wtedy materiału
  najniższej klasy, dla której jest przewidziane.
- Na liście „Pytaj o” zaznacza się, o co program ma pytać. „Graj wolniej”
  zwalnia przykłady, a „Klucz basowy” zmienia klucz w zapisie. Każda z tych
  opcji jest tylko tam, gdzie ma sens.
- Klawiatura: cyfry 1–9 wybierają kartę, Enter przechodzi dalej, spacja
  odtwarza.

Materiał zależy od klasy:

| Klasa | Tonacje | Metra | Interwały | Trójdźwięki i akordy |
|---|---|---|---|---|
| 1 | C-dur | 2/4, 3/4 | `1`, `3>`, `3`, `5`, `8` | dur, moll |
| 2 | także G-dur i F-dur | także 4/4 | także `2>`, `2`, `4` | dur, moll |
| 3 | także D-dur, B-dur i a-moll; w rozpoznawaniu ze słuchu również e-moll i d-moll | także 3/8 i 6/8 | wszystkie proste | także zmniejszony i zwiększony |
| 4 | do 2 znaków | jak w klasie 3 | także tryton | także przewroty dur i moll |
| 5 | do 3 znaków | jak w klasie 3 | jak w klasie 4 | także D7 |
| 6 | do 3 znaków | jak w klasie 3 | jak w klasie 4 | jak w klasie 5 |

### 1. Gamy ze słuchu

Ćwiczenie „Gamy”, klasy 3–6.

Uczeń słucha gamy i wskazuje, czy to dur, czy jedna z odmian moll: naturalna,
harmoniczna, dorycka albo melodyczna. W klasie 3 od razu zaznaczone są dur, moll
naturalna i harmoniczna, a od klasy 4 wszystkie pięć.

- „Sposób grania” ma trzy możliwości: gama w górę i w dół, gama tylko w górę
  albo melodia w tej gamie.
- Moll melodyczna jest dostępna tylko przy graniu w górę i w dół. W górę brzmi
  tak samo jak dorycka, więc nie dałoby się jej rozpoznać.
- Po odpowiedzi podwyższone stopnie mają w nutach inny kolor, a wyjaśnienie
  podaje ich nazwy, np. „To a-moll harmoniczna: podwyższony jest VII stopień
  (gis).”

Wymagania: podstawa, s. 213 (skala durowa oraz molowa naturalna, harmoniczna
i dorycka). Odmianę melodyczną dodają programy szkół.

### 2. Funkcje harmoniczne i kadencje

**„Funkcje harmoniczne”, klasy 4–6.** Najpierw słychać akordy T – S – D – T,
które utrwalają tonację, a po chwili jeden akord. Uczeń wskazuje, czy to tonika,
subdominanta czy dominanta, a od klasy 5 także dominanta septymowa. Po odpowiedzi
akord rozwiązuje się na tonikę: słychać to i widać w nutach. Osobno można
posłuchać tonacji, samego akordu i rozwiązania.

**„Kadencje”, klasy 5–6.** Uczeń słucha kilku akordów i nazywa kadencję:

- w klasie 5 doskonałą małą (D – T), doskonałą wielką (S – D – T) i zawieszoną
  (kończy się na D);
- w klasie 6 także plagalną (S – T) i zwodniczą (D – TVI). W klasie 5 można je
  zaznaczyć samemu.

Dominanta może być trójdźwiękiem (tak jest na początek w klasie 5), może mieć
septymę albo zmieniać się losowo (tak jest na początek w klasie 6).

Akordy są czterogłosowe, z poprawnym łączeniem głosów i symbolami funkcji,
w moll °T i °S. W obu ćwiczeniach można wybrać tonację.

Wymagania: podstawa, s. 213 (triada harmoniczna, D7 z rozwiązaniem).
Rozpoznawanie kadencji jest w programach szkół dla klas 5 i 6.

### 3. Stopnie gamy

Ćwiczenie „Stopnie gamy”, klasy 1–6.

Program utrwala tonację, a potem gra jeden dźwięk. Uczeń wskazuje, który to
stopień gamy: w klasie 1 I, III albo V, w klasie 2 od I do V, od klasy 3
wszystkie siedem.

- Tonację utrwala gama (na początek w klasach 1–3), trójdźwięk toniczny albo
  triada harmoniczna (na początek od klasy 4).
- Po odpowiedzi można posłuchać drogi od tego dźwięku do toniki.
- Są tonacje durowe i molowe harmoniczne. Tonację można wybrać.

Wymagania: rozpoznawanie stopni z rozwiązaniem na tonikę jest w wymaganiach
edukacyjnych dla klas 4–6.

### 4. Cechy melodii

Ćwiczenie „Cechy melodii”, klasy 1–6. Na liście „Pytaj o” wystarczy zaznaczyć
jedną cechę.

| Cecha | Od klasy | Co rozpoznaje uczeń |
|---|---|---|
| kierunek | 1 | w górę, w dół albo w miejscu; od klasy 2 w górę, w dół, w górę i w dół albo w dół i w górę |
| takie same? | 1 | czy dwie krótkie melodie są takie same, czy różne |
| metrum | 1 | na dwa czy na trzy, od klasy 4 także na sześć; melodia ma akompaniament |
| tryb | 3 | dur czy moll |
| obcy dźwięk | 5 | czy w melodii jest dźwięk spoza gamy i jaki |
| progresja | 5 | motyw idzie w górę, w dół czy tylko się powtarza |

W klasach 5–6 kierunek trzeba zaznaczyć samemu, a w klasie 5 także progresję.

Wymagania: podstawa, s. 213–214 (dźwięki chromatycznie zmienione w melodii,
progresje), a w podstawach rytmiki s. 216 (kierunek melodii, metrum dwudzielne
i trójdzielne).

### 5. Interwały w melodii

**„Łańcuszek interwałów”, klasy 2–6.** Uczeń słucha krótkiej melodii i zapisuje
kolejne interwały symbolami ze strzałką, np. `3>↑`.

- Łańcuszek ma 3, 4, 5, 6 albo 8 interwałów.
- Nuty pojawiają się w miarę wpisywania. Można posłuchać każdego interwału
  osobno i własnego zapisu.
- Tryton jest jedną odpowiedzią, bo ze słuchu nie wiadomo, czy zapisano go jako
  `4<`, czy jako `5>`.
- Za bezbłędny zapis za pierwszym razem są trzy gwiazdki, po poprawkach jedna.

**„Znajdź interwał”, klasy 2–6.** Uczeń widzi melodię w nutach i wskazuje dwie
sąsiednie nuty, które tworzą podany interwał. W klasie 2 melodia ma dwa takty,
później cztery.

**„Początek i koniec”, klasy 4–6.** Uczeń słucha melodii i wskazuje interwał,
którym się zaczyna albo kończy. Prymę i septymy trzeba zaznaczyć samemu, bo na
końcach melodii zdarzają się rzadko. Trytonu nie ma, bo nie kończy melodii.

Wymagania: podstawa, s. 213 (interwały ze słuchu i w zapisie). Łańcuszek ze
strzałkami jest w zbiorze zadań z Konina, a interwał początkowy i końcowy
w teście z Odolanowa.

### 6. Jaki to instrument?

Ćwiczenie „Jaki to instrument?”, klasy 1–6.

Uczeń słucha krótkiego motywu i wskazuje instrument albo grupę instrumentów. Każdy
instrument gra w swoim rejestrze i w typowy dla siebie sposób. Na kartach są
rysunki, najwyżej sześć naraz.

| Klasa | Dochodzą instrumenty |
|---|---|
| 1 | fortepian, organy, skrzypce, gitara, flet, trąbka |
| 2 | klarnet, werbel |
| 3 | kotły, ksylofon |
| 4 | klawesyn, wiolonczela, obój, waltornia, puzon |
| 5 | kontrabas, saksofon, harfa, marimba |
| 6 | wibrafon, dzwony rurowe, fagot, tuba, akordeon |

Grupy: smyczkowe, szarpane, dęte drewniane, dęte blaszane, klawiszowe
i perkusyjne.

**Do rozważenia:** są też inne podziały instrumentów. Program nauczania z Jeleniej
Góry dzieli strunowe na smyczkowe, szarpane i uderzane, a dęte na drewniane,
blaszane i miechowe. W zbiorze zadań z Konina są aerofony, chordofony, idiofony,
membranofony i elektrofony. W „Moje KS” fortepian, klawesyn, organy i akordeon są
razem, jako klawiszowe. Jeśli szkoła uczy innego podziału, grupy warto zmienić.

Wymagania: podstawa, s. 218 (rozpoznawanie instrumentów ze słuchu).

### 7. Zbuduj na pięciolinii

Klasy 1–6. Powstał nowy dział „Teoria” w górnym menu, a w nim część „Zbuduj
i zapisz”.

Uczeń czyta polecenie, wpisuje nuty na pięciolinii i klika „Sprawdź”. Dobre nuty
robią się zielone, a złe czerwone. Sowa wyjaśnia pierwszą pomyłkę, ale nie
podaje całego rozwiązania. Można poprawiać aż do skutku, a do wyniku i do
gwiazdek liczy się pierwsze sprawdzenie.

Ćwiczenia:

- **Zapisz nuty** (od klasy 1): cztery nuty o podanych nazwach literowych,
  pełnych albo solmizacyjnych;
- **Zapisz gamę** (od klasy 1): gama durowa, a od klasy 3 także odmiany molowe;
  melodyczna jest dla chętnych;
- **Zbuduj interwał** (od klasy 2): od podanej nuty w górę, a od klasy 4 także
  w dół;
- **Akordy w tonacji** (od klasy 2): triada, od klasy 5 D7 z rozwiązaniem,
  a w klasie 6 trójdźwięki na stopniach gamy; przewroty D7 są dla chętnych;
- **Zbuduj trójdźwięk** (od klasy 3): dur, moll, zmniejszony i zwiększony, a od
  klasy 4 także przewroty;
- **Rozwiąż interwał** (od klasy 5): trytony i interwały charakterystyczne
  z rozwiązaniem.

Jak to działa:

- Liczy się pisownia: fis to nie to samo co ges. Taka pomyłka ma osobne
  wyjaśnienie: „Brzmi tak samo, ale…”.
- W opcjach można wybrać, czy znaki tonacji stoją już przy kluczu, czy uczeń ma
  je dopisać przy kluczu, czy pisać przy nutach.
- Nuty wpisuje się myszą, palcem albo z klawiatury. Litery c–h stawiają nutę,
  strzałki ją przesuwają, a z Shiftem zmieniają znak. W „Zapisz nuty” litery nie
  działają, bo wystarczyłoby je przepisać z polecenia.
- Tam, gdzie oktawa nie wynika z polecenia, uczeń wybiera ją dowolnie.
- Po odpowiedzi można porównać swój zapis z rozwiązaniem: na pięciolinii i ze
  słuchu.
- Każde ćwiczenie działa w kluczu wiolinowym i basowym.

### 8. Trójdźwięki, gamy i tonacje z zapisu

Klasy 1–6. W dziale „Teoria” powstała część „Rozpoznaj w zapisie”.

Uczeń patrzy na nuty i wybiera kartę z odpowiedzią. Potem widzi wyjaśnienie,
a w nutach zaznaczone to, po czym można było poznać odpowiedź. Posłuchać da się
dopiero wtedy, żeby nie zgadywać ze słuchu.

Ćwiczenia:

- **Trójdźwięki w zapisie** (od klasy 1): dur i moll, od klasy 3 zmniejszony
  i zwiększony, od klasy 4 przewroty, od klasy 5 D7; przewroty D7 są dla
  chętnych;
- **Jaka to tonacja?** (od klasy 2): po znakach przy kluczu albo po czterech
  taktach melodii; w klasie 6 dla chętnych są wszystkie tonacje, aż do siedmiu
  znaków;
- **Funkcje w zapisie** (od klasy 2): tonika, subdominanta i dominanta, od klasy
  5 D7, a w klasie 6 trójdźwięki na stopniach gamy; od klasy 4 także przewroty;
- **Gamy w zapisie** (od klasy 3): dur i odmiany moll, pokazane jako gama albo
  jako melodia.

Jak to działa:

- Wyjaśnienie podaje zasadę, np. „Ostatni krzyżyk (gis) to VII stopień, więc
  tonika jest tuż nad nim”.
- Przy melodii wśród odpowiedzi zawsze jest tonacja równoległa. Trzeba więc
  popatrzeć na ostatni dźwięk i na podwyższony VII stopień.
- Ten sam materiał jest w „Nauce z sową”. Włącza się ją przyciskiem w opcjach
  ćwiczenia. Pytania wracają po 1, 3, 7, 14, 30, 60 i 120 dniach.
- Każde ćwiczenie działa w kluczu wiolinowym i basowym.

### 9. Koło kwintowe

Klasy 4–6. W „Teorii”, w części „Wiedza o muzyce”. Koło stoi obok kart, a uczeń
odpowiada na pytania z listy „Pytaj o”:

| Pytaj o | Od klasy | Pytanie |
|---|---|---|
| znaki | 4 | Ile znaków przy kluczu ma Es-dur? |
| kolejność | 4 | Jaka tonacja stoi na kole tam, gdzie jest znak zapytania? |
| równoległe | 4 | Jaka tonacja jest równoległa do C-dur? |
| jednoimienne | 5 | Jaka tonacja jest jednoimienna z C-dur? |
| kwintowe | 5 | Jaka tonacja jest spokrewniona kwintowo z C-dur? |
| co je łączy | 5 | Jakie to tonacje: f-moll i F-dur? |

- Klasa 4 ma tonacje do 2 znaków, klasa 5 do 3, a klasa 6 całe koło do 7 znaków.
  Opcja „Tonacje” pozwala wziąć całe koło także w klasach 4 i 5.
- Przed odpowiedzią koło pokazuje tylko to, co nie zdradza rozwiązania. Po niej
  widać wszystkie tonacje z liczbą znaków i słychać gamy z pytania.
- Po odpowiedzi można klikać tonacje na kole: widać ich znaki w obu kluczach
  i wszystkie pokrewieństwa oraz słychać gamę. Na dole koła są po dwie tonacje
  w jednym miejscu, np. H-dur i Ces-dur, więc drugie kliknięcie pokazuje drugą.
- Jest „Nauka z sową” oraz zadanie w próbnym teście i w zestawach dla uczniów.

**Wymagania:** podstawa, s. 213: „wyjaśnia pokrewieństwo tonacji (równoległość,
równoimienność, pokrewieństwo kwintowe)”. Słowa „równoimienność” używa podstawa,
a w szkołach mówi się „tonacje jednoimienne” i tak jest w programie.

### 10. Znaki i określenia

Klasy 1–6.

**Znaki w nutach** to nowe ćwiczenie w „Teorii”, w grupie „Wiedza o muzyce”, od
klasy 1. Są w nim 33 znaki: klucze i znaki chromatyczne, powtórki i zakończenia,
przedłużanie nut, artykulacja, dynamika i skróty pisowni.

- Pytania są trzy: jak nazywa się ten znak, co oznacza i gdzie jest podany znak.
  W opcjach można zostawić tylko jedno z nich.
- Każdy znak widać w krótkim przykładzie nutowym, na niebiesko. Po odpowiedzi
  przykład słychać, np. dwa razy ten sam fragment przy znaku repetycji. Tylko
  segno i coda nie mają dźwięku.

**Włoskie określenia** to drugie nowe ćwiczenie w tej grupie, od klasy 3. Ma 56
słów: dynamikę, artykulację, tempo i jego zmiany, wyraz oraz małe słowa, np.
„poco” i „molto”.

- Program pyta o znaczenie, o włoskie słowo i o skrót, a także o to, które tempo
  jest najszybsze albo które określenie najgłośniejsze.
- Po odpowiedzi słychać melodię zagraną tak, jak każe słowo. Określenia wyrazu
  nie mają przykładu.

**Jak to zagrano?** to nowe ćwiczenie w „Dyktandach”, od klasy 1. Uczeń
rozpoznaje ze słuchu:

- **od klasy 1**: głośniej czy ciszej, szybciej czy wolniej;
- **od klasy 3**: legato czy staccato, crescendo, diminuendo czy bez zmian;
- **od klasy 4**: accelerando, ritardando czy równe tempo; tempo wolne,
  umiarkowane czy szybkie.

Znaki i określenia są też w „Nauce z sową”, w obie strony: od znaku do nazwy
i od nazwy do znaku. W „Rozpoznawaniu symboli” doszło 29 znaków do wyboru
w opcjach, w części „Inne znaki”.

**Rysunki znaków** pochodzą z kroju Bravura (licencja SIL Open Font). Jej tekst
jest w pliku `Core/Assets/Licencja znaków muzycznych.txt`.

**Wymagania:** podstawa, s. 212 (notacja muzyczna) i s. 213 (skróty pisowni),
a w wiedzy o muzyce s. 218 (dynamika, artykulacja, agogika).

### 11. Porządek w takcie

Klasy 2–6. W „Teorii”, w części „Zbuduj i zapisz”. Rytm stoi na jednej linii,
a uczeń wybiera na liście „Ćwiczę”, co chce robić:

| Ćwiczę | Od klasy | Zadanie |
|---|---|---|
| kreski taktowe | 2 | Klika miejsca między nutami i dzieli rytm na takty. |
| belki | 3 | Łączy i rozdziela krótkie nuty tak, żeby było widać miary taktu. |
| brak nuty | 2 | W każdym z trzech taktów dopisuje nutę, której brakuje. |
| brak pauzy | 2 | To samo z pauzą. |

- Rytmy są takie jak w dyktandach danej klasy, z triolą od klasy 4. Uczniowie
  klasy 2 mogą spróbować belek, ale same się nie pojawią.
- Po pomyłce sowa mówi, w którym takcie i co jest nie tak, np. „Takt 1 trwa tyle
  co 5 ósemek, a w metrum 2/4 powinien trwać tyle co 4”. Potem można poprawiać.
- Po dobrej odpowiedzi słychać rytm z pulsem, więc kreski i belki łączą się z tym,
  co się słyszy.
- Same ósemki można łączyć po kilka miar, byle nie przez środek taktu 4/4. Program
  uznaje oba zapisy.
- Jest zadanie w próbnym teście i w zestawach dla uczniów.

**Zasady belek:** [Kent State University](https://www.personal.kent.edu/~sbirch/Common/Encyclopedia/Rudiments/beaming_rules.htm),
[The Open University](https://www.open.edu/openlearn/mod/oucontent/view.php?id=1791&section=3.9)
i [Musicnotes](https://www.musicnotes.com/blog/note-beaming-and-grouping-in-music-theory).

**Wymagania:** podstawa, s. 213 (zasady grupowania w taktach 2/4, 3/4, 4/4, 3/8
i 6/8). W zbiorze z Konina: „postaw kreski taktowe, ugrupuj prawidłowo wartości
rytmiczne, dopisz brakujące kropki”.

### 12. Transpozycja i progresja

Trzy ćwiczenia w „Teorii”.

**Transpozycja** (od klasy 4). Melodia z siedmiu nut stoi na górnej pięciolinii,
a uczeń przepisuje ją niżej, nuta pod nutą. Rytm jest gotowy.

- Klasa 4: do podanej tonacji, o oktawę i o sekundę wielką; klasa 5 także
  o sekundę małą, a klasa 6 o tercję wielką i małą.
- W klasie 4 znaki nowej tonacji stoją już przy kluczu. Od klasy 5 uczeń sam
  znajduje tonację i dopisuje jej znaki, najwyżej cztery. Można to zmienić
  w opcjach.
- Melodii można posłuchać od początku, a potem porównać z nią swój zapis.
- Osobno liczy się każdy takt i znaki przy kluczu. Do podanej tonacji oktawa jest
  dowolna, byle jedna dla całej melodii.
- Po pomyłce sowa mówi, czy cała melodia jest w złym miejscu, czy jedna nuta,
  i przypomina, jak policzyć interwał.

**Dopisz progresję** (klasa 6). Dwa ogniwa są podane, a dwa następne pisze uczeń.
Motyw przesuwa się o sekundę albo o tercję, w górę albo w dół, zawsze w dur.

**Progresja w zapisie** (klasa 6). Uczeń patrzy na nuty i odpowiada, dokąd idzie
motyw, o jaki interwał się przesuwa albo w których taktach jest progresja. Po
odpowiedzi każde powtórzenie motywu ma swój kolor.

Transpozycja i „Progresja w zapisie” są też w próbnym teście, a wszystkie trzy
w zestawach dla uczniów. Przy okazji poprawiono progresję w „Cechach melodii”:
grała trzy razy za szybko.

**Wymagania:** podstawa, s. 214: „dostrzega w zapisie i w słuchanej melodii
progresje” oraz „dokonuje pisemnie transpozycji”. Podział na klasy według
programów szkół.

### 13. Dokończ melodię

Klasy 4–6. W „Teorii”, w części „Zbuduj i zapisz”. Uczeń widzi i może usłyszeć
poprzednik, a następnik dopisuje sam.

- W klasie 4 melodia ma cztery takty, a w klasach 5 i 6 osiem. Połowa jest podana.
  Można to zmienić w opcjach. „Podaj pierwszy takt następnika” ułatwia początek.
- Poprzednik kończy się zawieszeniem, na II albo V stopniu gamy.
- Program sprawdza zasady, a nie jedną melodię: pełne takty, dźwięki z gamy,
  koniec na tonice, co najmniej trzy różne dźwięki i żadnego taktu z samych pauz.
  W moll dobre są obie postaci VI i VII stopnia.
- Po pomyłce sowa mówi, co poprawić, a po dobrej odpowiedzi czasem coś radzi,
  np. żeby zacząć podobnie jak poprzednik albo skończyć dłuższą nutą. Urody nie
  ocenia.
- Na koniec widać przykładowe zakończenie. Można posłuchać swojego i przykładu.
- Jest zadanie w próbnym teście, bez dźwięku, i w zestawach dla uczniów.

**Wymagania:** podstawa, s. 214 (improwizacja głosem, tutaj na piśmie). Programy
szkół mają w klasach 4–6 improwizowanie następnika. W zbiorze z Konina: „Dopisz
brakujący następnik”.

### 14. Triola, przedtakt i łuk

Klasy 3–6: przedtakt i łuk od klasy 3, triola od klasy 4.

**Triola** ósemkowa jest we wszystkich dyktandach z rytmem, w taktach 2/4, 3/4
i 4/4.

- We własnym zakresie można ją włączyć albo wyłączyć tak jak każdą inną grupę
  rytmiczną.
- Uczeń wpisuje ją przyciskiem „ósemka w trioli”, trzy razy po jednej nucie.
  Program sam łączy nuty belką i dopisuje cyfrę 3.
- W „Znajdź błędy” i „Która melodia?” zły zapis czasem ma w miejscu trioli
  ósemkę i dwie szesnastki albo odwrotnie, bo te grupy najłatwiej pomylić.
- „Edytor nut” trioli nie ma.

**Przedtakt** trafia się w dyktandach rytmicznych, melodycznych,
melodyczno-rytmicznych i pamięciowych.

- Ma ćwierćnutę, a w taktach 3/8 i 6/8 ósemkę. Ostatni takt jest o nią krótszy.
  Melodia zwykle idzie z dominanty na tonikę.
- Pod nazwą ćwiczenia jest napisane, że dyktando jest z przedtaktem. Takty liczy
  się od pierwszego pełnego.
- Odliczanie kończy się tam, gdzie zaczyna się przedtakt, więc mocna część taktu
  wypada na swoim miejscu.
- W „Znanej piosence” doszło „Happy Birthday”, od klasy 4.

**Łuk** trafia się w dyktandach rytmicznych, melodyczno-rytmicznych
i pamięciowych, najwyżej raz na cztery takty.

- Przechodzi przez kreskę taktową albo tworzy w takcie długość, której nie da
  się zapisać jedną nutą.
- Uczeń dodaje i usuwa go przyciskiem „Łuk” albo klawiszem T.
- Nuty pod łukiem liczą się jako jeden dźwięk. Program uznaje każdy zapis, który
  brzmi tak samo, np. dwie ćwierćnuty pod łukiem zamiast półnuty.
- Jeśli łuk prowadzi do dźwięku o innej wysokości, sowa mówi, co poprawić,
  a próba się nie liczy.

Przedtakt i łuk można włączyć albo wyłączyć we własnym zakresie. Zakresy
zapisane wcześniej ich nie mają, dopóki się ich nie zaznaczy. W „Co już umiem”
triola i nuta przedłużona łukiem są na liście rytmów do poćwiczenia, jeśli uczeń
się na nich myli.

Przy okazji zmieniły się wszystkie dyktanda w małym oknie. Wcześniej w klasie 6
przyciski zasłaniały na małym laptopie całą pięciolinię. Teraz są mniejsze,
a długie dyktando przewija się razem z pisaniem. Po poprawieniu środkowego taktu
„Łuk”, znaki i „Usuń nutę” działają już na nucie, którą uczeń właśnie wpisał,
a nie na ostatniej w dyktandzie.

**Wymagania:** podstawa, s. 212–213 (triola ósemkowa, przedtakt i takt niepełny,
znaki przedłużające wartości).

### 15. Bogatsze melodie

Klasy 4–6.

**Odmiany moll.** Od klasy 4 dyktandowa melodia molowa może być naturalna,
harmoniczna albo dorycka. Dotyczy to dyktand melodycznych,
melodyczno-rytmicznych i pamięciowych.

- W opcjach jest lista „Odmiana moll”, więc można ćwiczyć tylko jedną z nich.
- Uczeń ma na przyciskach obie postacie VI i VII stopnia, np. f i fis oraz g
  i gis w a-moll.
- Nazwa odmiany pojawia się dopiero po odpowiedzi, np. „a-moll dorycka”. Melodia
  zawsze ma stopnie, po których można tę odmianę poznać. Tylko w bardzo krótkim
  dyktandzie czasem ich brakuje i wtedy program nazwy nie podaje.

**Dźwięki zmienione.** Od klasy 5 w melodii durowej trafia się jeden dźwięk
spoza gamy, np. fis w C-dur. Zawsze prowadzi półtonem do następnego.

- Uczeń wpisuje dźwięk gamy, a potem podwyższa go albo obniża przyciskiem ♯ lub
  ♭.
- Znaki są przy każdej melodii w tych klasach, więc nie zdradzają, czy taki
  dźwięk jest.

**Powtarzany rytm** to nowe ćwiczenie od klasy 5. Słychać cztery takty melodii
z akompaniamentem, a w każdym jest ten sam rytm.

- Uczeń wybiera metrum (2/4, 3/4, 4/4 albo 6/8), a potem zapisuje jeden takt
  rytmu. Metrum słychać po basie, który gra na początku każdego taktu.
- Po zmianie metrum nuty, które się mieszczą, zostają.
- Metrum liczy się w wyniku jak jedna nuta. Po odpowiedzi widać nuty całej
  melodii.

Odmiany moll i dźwięki zmienione można włączyć albo wyłączyć we własnym
zakresie, w części „Dodatki w dyktandach”.

**Wymagania:** podstawa, s. 213 (dźwięki chromatycznie zmienione, odmiany skali
molowej). Powtarzany schemat rytmiczny jest w wymaganiach dla klas 5 i 6 oraz
w teście ze Skawiny (zadanie 7).

### 16. Własny zakres materiału

Klasy 1–6. Klasę albo własny zakres wybiera się na górze „Opcji”, w jednym
miejscu dla całego programu: dla „Dyktand”, nut, klawiszy i interwałów.

Pod listą klas jest przycisk „Ułóż własny zakres”. Zaznacza się tam tonacje,
metra, grupy rytmiczne narysowane nutami, interwały, trójdźwięki i D7 oraz nuty
do czytania w obu kluczach.

- Nowy zakres zaczyna się od materiału wybranej klasy, więc zwykle wystarczy
  zmienić kilka pozycji.
- Zakres ma nazwę, np. „5a, grudzień”, i trafia na listę pod klasami. Zakresów
  może być kilka. Można je zmieniać, kopiować i usuwać.
- „Poziom” to klasa, z której program bierze resztę: wysokość i trudność
  melodii, długość dyktand i tempo.
- Można dodać tonacje z czterema znakami, których nie ma w żadnej klasie: E-dur,
  As-dur, cis-moll i f-moll.
- Program pamięta też zmiany na listach „Pytaj o”, osobno dla każdej klasy
  i każdego zakresu. „Przywróć” wraca do ustawień zakresu.
- Gdy z zakresu nie da się ułożyć ćwiczenia, np. bo nie ma w nim żadnego
  interwału, sowa mówi, co zrobić.

Zakresy są tylko w przeglądarce, w której powstały. Uczniom
przekazuje się je w zestawie z punktu 21.

### 17. Wystukiwanie rytmu

Klasy 1–6. Kafelek „Wystukaj rytm” w „Dyktandach”, w grupie „Śpiewaj i stukaj”.
Program odlicza dwa takty i gra puls, a uczeń stuka klawiszem, myszą albo palcem.

| Stukam | Klasy | Co robi uczeń |
|---|---|---|
| z nut | 1–6 | patrzy na rytm i od razu go stuka, 2–8 taktów |
| ze słuchu | 1–6 | słucha wzoru i powtarza go; nuty widać na końcu |
| z pamięci | 4–6 | uczy się rytmu, a nuty znikają, gdy zacznie stukać |
| na dwie ręce | 6 | gra dwa rytmy naraz, każdą ręką inny |

- Po stukaniu trafione nuty są zielone, a przy czerwonych widać znak: ← za
  wcześnie, → za późno, × brak uderzenia. Program mówi też, czy uczeń ogólnie
  przyspiesza albo zwalnia.
- „Moje uderzenia” odtwarza to, co uczeń wystukał, razem z pulsem.
- Liczy się pierwsza próba, a stukać można do skutku.
- Kto wszystkie nuty gra o tyle samo za późno, ten gra rytm dobrze: może to być
  wina słuchawek bez kabla. Do nich jest w opcjach „Dopasuj dźwięk”: uczeń stuka
  razem z dziesięcioma uderzeniami, a program mierzy opóźnienie i je pamięta.
- Bez nut i na dwie ręce rytmy są łatwiejsze niż w dyktandach tej samej klasy.

**Ograniczenie:** uderzenie pokazuje tylko początek nuty. Długości nut i pauz
program nie sprawdza.

**Wymagania:** podstawa, s. 214 (realizacja jedno- i dwugłosowych rytmów, także
a vista). Pisemny test CEA tego nie sprawdza.

### 18. Czytanie nut głosem

Klasy 1–6. Punkt ma dwie części.

#### 18a. Bez mikrofonu (zrobione)

Kafelek „Zaśpiewaj z nut” w „Dyktandach”, w grupie „Śpiewaj i stukaj”.

- Program gra tonację i dwa takty odliczania, a przez cały śpiew słychać puls.
  Potem uczeń słucha wzoru, w całości albo fragmentami, i widzi nazwy nut.
- Uczeń sam mówi, jak poszło: „Wszystko się zgadzało”, „Było kilka pomyłek” albo
  „Jeszcze ćwiczę”. Liczy się pierwszy śpiew. Gwiazdka jest zawsze, żeby opłacało
  się oceniać szczerze.
- Od klasy 4 można też śpiewać z pamięci: nuty znikają na czas śpiewu. Drugi
  wariant to śpiew w innej tonacji, o sekundę albo tercję wyżej lub niżej,
  najwyżej cztery takty.
- Przed śpiewem brzmi tonika, od klasy 4 triada, a od klasy 5 także D7
  z rozwiązaniem.
- Melodie mieszczą się w skali dziecięcego głosu. Rytmy i skoki są łatwiejsze niż
  w dyktandach tej samej klasy, bo śpiewa się od razu, bez słuchania.
- W „Co już umiem” jest osobny dział „Śpiewanie” z dopiskiem „własna ocena”, bo
  zapisuje się tylko to, co powie uczeń.

#### 18b. Z mikrofonem (zrobione)

W „Zaśpiewaj z nut” jest przycisk „Śpiewam do mikrofonu”.

- Program odlicza jak zwykle i słucha. Potem dobre nuty są zielone, a złe
  czerwone. Zamiast nazwy złej nuty jest strzałka: ↑ „śpiewaj wyżej” albo
  ↓ „śpiewaj niżej”, a × znaczy, że nuty nie było słychać.
- Można śpiewać w dowolnej oktawie, trochę się spóźnić i trochę się wahać. Dźwięk
  jest czysty, gdy różni się od nuty o niewiele więcej niż ćwierć tonu.
- Kto zaczął od złego dźwięku, ale dalej śpiewał dobrze, dostaje jedną radę:
  kliknąć przedtem „Pierwszy dźwięk”.
- Działa też przy śpiewie z pamięci i w innej tonacji.
- To tylko pomoc. Mikrofon może się pomylić, więc uczeń nadal ocenia się sam
  i tylko ta ocena trafia do „Co już umiem”.
- Śpiew zostaje w przeglądarce. Program go nie zapisuje i nigdzie nie wysyła,
  a mikrofon wyłącza się zaraz po śpiewie.
- Bez mikrofonu albo bez zgody na niego ćwiczenie działa tak jak w 18a.

### 19. Próbny test CEA

Klasa 6. Przycisk „Próbny test CEA” jest nad ćwiczeniami, w „Dyktandach”
i w „Teorii”. Na ekranie z zasadami uczeń zaczyna, gdy jest gotowy.

Test ma 14 zadań, 50 punktów i trwa 45 minut:

| Zadania | Co w nich jest | Punkty |
|---|---|---|
| 1–3 | interwały, trójdźwięki, gamy | 5, 5 i 3 |
| 4 | kadencje, funkcje, początek i koniec albo cechy melodii | 3 |
| 5 | porównanie z zapisem albo kolejność | 3 |
| 6 | uzupełnianka albo dyktando melodyczno-rytmiczne | 4 |
| 7 | znajdź błędy | 4 |
| 8 i 9 | instrumenty albo głosy; formy, tańce albo epoki ze słuchu | 3 i 3 |
| 10 | zbuduj interwał, trójdźwięk, akordy, gamę albo rozwiązanie; dopisz następnik; przetransponuj melodię | 6 |
| 11 | trójdźwięki, gamy, funkcje, tonacje albo progresja w zapisie | 3 |
| 12–14 | określenia albo znaki; elementy i formy; epoki | 2, 3 i 3 |

- Każdy przykład ze słuchu brzmi dwa razy, kolejność pięć razy, a dyktanda sześć
  razy. Do poprzednich nie można wrócić. Do zadań z teorii można.
- W czasie testu nie widać, co jest dobrze. Z lewej strony są zegar i lista zadań
  z kropkami: pełna kropka to przykład z odpowiedzią.
- Program ostrzega raz, gdy uczeń pomija przykład, zostawia niedokończony zapis
  albo kończy test z pustymi zadaniami.
- Na końcu są punkty za każde zadanie, porównanie z poprzednim testem i gwiazdki.
  „Zobacz” pokazuje własne odpowiedzi z rozwiązaniami i pozwala słuchać bez
  ograniczeń, a „Ćwicz” otwiera ćwiczenie.
- Za odpowiedź dobrą tylko w części jest część punktów.
- Odpowiedzi trafiają też do „Co już umiem”. Pominięte przykłady nie, bo nic nie
  mówią o tym, co uczeń umie.
- Zadania są zawsze z całej klasy 6, nawet gdy wybrana jest inna klasa.
- Odświeżenie albo zamknięcie strony kasuje zaczęty test.

Układ jest własny, bo oficjalnych arkuszy nie udało się zdobyć. Liczby odtworzeń
są z testów w Odolanowie i Skawinie oraz ze zbioru z Konina.

Na pierwszej liście był tu także egzamin do szkoły II stopnia. Odpadł, bo program
ma dotyczyć tylko szkoły I stopnia.

### 20. Co już umiem

Klasy 1–6. Przycisk „Co już umiem” jest w nagłówku programu.

Ekran pokazuje wyniki ze wszystkich ćwiczeń, podzielone na działy: nuty i znaki,
interwały, trójdźwięki i harmonia, gamy i tonacje, rytm, melodia oraz wiedza
o muzyce.

- Przy ćwiczeniu jest wynik, np. „26 z 30”, kolorowy pasek i dzień, w którym
  uczeń ostatnio ćwiczył. Gdy wynik wyraźnie się poprawił, dochodzi dopisek
  „coraz lepiej”.
- Liczy się około trzydziestu ostatnich odpowiedzi, a w dyktandach tyle samo
  nut. Dawne błędy znikają więc same.
- Pasek jest zielony od 85% dobrych odpowiedzi, żółty od 60%, a poniżej
  pomarańczowy. Przy mniej niż pięciu odpowiedziach jest niebieski, bo nic
  jeszcze nie wiadomo.
- Podpowiedzi biorą się z błędów, które się powtarzają, np. „Mylisz: kwarta
  czysta i kwinta czysta.” albo „Poćwicz rytm: ósemka z kropką i szesnastka.”
- Sowa poleca jedno ćwiczenie: najsłabsze, a gdy wszystko idzie dobrze, coś
  nowego dla tej klasy. Przycisk „Ćwicz” od razu je otwiera.
- W dyktandach liczy się tylko pierwsze sprawdzenie. Rozwiązanie obejrzane bez
  pisania nie psuje wyniku. W „Znajdź błędy” liczą się poprawione takty.
- „Zapisz w pliku” i „Wczytaj z pliku” przenoszą wyniki, gwiazdki i naklejki na
  inne urządzenie. Zanim program zastąpi to, co na nim jest, pyta o zgodę.

Bez pliku wyniki są tylko w przeglądarce, w której uczeń ćwiczył. Własnych
zakresów z punktu 16 plik nie przenosi.

### 21. Zestawy dla uczniów

Klasy 1–6. „Zestawy dla uczniów” w opcjach pod wyborem klasy to ekran nauczyciela.

- Nauczyciel wybiera do ośmiu ćwiczeń z klasy albo własnego zakresu i liczbę
  przykładów w każdym. Ćwiczenie pyta o to, co jest zaznaczone w jego opcjach.
- Jest 43 ćwiczenia: wszystkie, po których program sam liczy punkty. Nie ma m.in.
  dyktand pamięciowych, znanych piosenek, układanki i łańcuszka.
- Każdy uczeń ma inne przykłady. Można wysłać osobny link każdemu numerowi albo
  jeden link całej klasie. W tym drugim uczeń sam wybiera swój numer.
- „Rozwiązania” pokazuje przykłady ucznia od razu z odpowiedziami. Linki i klucz
  można też zapisać w pliku do wydruku. Dyktanda są w nim zapisane słowami.
- Uczeń rozwiązuje zestaw na ekranie próbnego testu, ale bez zegara i z powrotem
  do każdego zadania. Słuchać może bez ograniczeń albo tyle razy co na teście.
- Na końcu dostaje krótki kod, np. „04CM-6D4K”, w którym są jego numer i punkty za
  każde zadanie. Nauczyciel wkleja kody, także kilka naraz, i widzi wyniki klasy.
- Liczy się pierwsze rozwiązanie. Po ponownym otwarciu linku uczeń widzi swój kod
  i może ćwiczyć dalej, ale kod się nie zmieni.
- W linku nie ma nazwisk ani nazwy własnego zakresu. Zestaw jest w części
  adresu po znaku #, której przeglądarka nie wysyła na serwer.
- Zestawy i wyniki są w przeglądarce nauczyciela. Na innym komputerze zestaw
  otwiera się z linku, a kody trzeba wkleić jeszcze raz.

Kod liczy przeglądarka ucznia, więc ktoś obeznany z programowaniem mógłby go
podrobić. Chroni przed pomyłką i zgadywaniem, a nie przed celowym oszustwem. Uczeń
może też rozwiązać zestaw drugi raz w innej przeglądarce i podać lepszy kod.

Zestawy zastępują przygotowywanie nagrań i dokumentów w „Przebiegach rytmicznych”.
Do domu są od klasy 4, zobacz [prace domowe](#o-czym-pamiętać).

### 22. Własne dyktanda z MuseScore

Klasy 1–6. „Własne dyktanda” w opcjach pod wyborem klasy to ekran nauczyciela.

- W MuseScore wybiera się „Plik”, „Eksportuj” i „MusicXML”, a potem wczytuje ten
  plik w programie. Czyta on pliki `.musicxml`, `.mxl` i `.xml`. Nigdzie ich nie
  wysyła.
- Z jednej melodii powstaje do siedmiu ćwiczeń: zapis całości, sam rytm,
  dyktando pamięciowe, uzupełnianka, znajdź błędy, układanka i „Która melodia?”.
- Nadaje się melodia na jeden głos, najwyżej 16 taktów, w kluczu wiolinowym albo
  basowym: także z triolą, łukiem, przedtaktem i znakami. Pięciolinia dla
  perkusji daje dyktando rytmiczne. Tempo jest z pliku.
- Gdy plik ma coś, czego program nie umie zapisać, nauczyciel czyta, który to
  takt i co w nim jest, np. „Takt 2: drugi głos. Dyktando musi być na jeden
  głos”.
- MuseScore zwykle nie zapisuje, czy to dur, czy moll. Program poznaje to po
  ostatniej nucie, a przycisk „To jest a-moll” pozwala to poprawić.
- W ćwiczeniu jest lista „Dyktando”, a „Następne” przechodzi do kolejnego
  wczytanego. Uczniowie bez takich dyktand tej listy nie widzą.
- „Kopiuj link dla uczniów” daje adres z całą melodią. Uczeń otwiera od razu to
  ćwiczenie, a dyktando zostaje w jego przeglądarce.

**Ograniczenia:** program nie wczytuje akordów, drugiego głosu, przednutek,
powtórek, zmian metrum, tonacji ani klucza, duoli i nut z dwiema kropkami.
Własnych dyktand nie ma w zestawach (21) ani w próbnym teście.

**Niesprawdzone:** pliki z MuseScore użytkownika. Sprawdzono pliki ułożone
według opisu formatu, zobacz [Co przygotować
wcześniej](#co-przygotować-wcześniej).

### 23. Wiedza o muzyce

Klasy 4–6. W teście CEA to osobna część: w 2025 r. miała 6 zadań z 14. Punkt ma
pięć części i wszystkie są zrobione.

Patron szkoły czeka na informację od szkoły. Można go dodać do „Epok
i kompozytorów”.

**23a. Głosy i zespoły (zrobione).** To nowe ćwiczenie w „Dyktandach”, w grupie
„Rozpoznaj ze słuchu”, od klasy 4. Uczeń słucha nagrania prawdziwych wykonawców
i wskazuje, kto śpiewa albo gra.

- **Głosy:** sopran, mezzosopran, alt, tenor, baryton, bas. Nuta przy każdym
  śpiewaku na karcie przypomina, czy głos jest wysoki, średni czy niski.
- **Zespoły:** kwartet smyczkowy, kwintet dęty, trio fortepianowe, orkiestra,
  chór.
- Nagrań jest 33, po trzy na każdy głos i zespół. Trwają od 12 do 16 sekund
  i wczytują się dopiero wtedy, gdy mają zabrzmieć. Do słuchania potrzebny jest
  internet.
- Po odpowiedzi widać utwór, wykonawców, licencję i odnośnik do źródła. Pełna
  lista jest w pliku `KSweb/wwwroot/nagrania/zrodla.txt`.
- Głosy i zespoły są też w „Elementach i formach” i w „Nauce z sową”.
- Kwintet fortepianowy jest tylko jako pojęcie, bez dźwięku. Nie udało się
  znaleźć nagrania z pewną darmową licencją, więc w ćwiczeniu zastępuje go trio
  fortepianowe.

**23b. Elementy dzieła, faktura i formy (zrobione).** Są dwa nowe ćwiczenia, oba
od klasy 4.

**Faktura i forma** jest w „Dyktandach”, w grupie „Rozpoznaj ze słuchu”.
Wszystkie przykłady układa program, więc za każdym razem są inne. Uczeń
rozpoznaje:

- **od klasy 4, co się zmienia**: ta sama melodia brzmi dwa razy, za drugim
  razem z jedną zmianą. Trzeba wskazać, który to element: melodyka, rytmika,
  harmonika, dynamika, artykulacja, tempo czy kolorystyka;
- **od klasy 4, faktura**: jednogłosowa, homofoniczna czy polifoniczna;
- **od klasy 5, forma**: AB, ABA, rondo, wariacje czy kanon;
- **od klasy 5, budowa**: okresowa czy ewolucyjna.

Po odpowiedzi można posłuchać osobno każdej części, np. refrenu i kupletów ronda
albo poprzednika i następnika.

**Elementy i formy** jest w „Teorii”, w grupie „Wiedza o muzyce”, i w „Nauce
z sową”. Ma 42 pojęcia: elementy dzieła, faktury, głosy, zespoły, formy, a od
klasy 6 także gatunki, np. fugę, suitę i symfonię.

- Pytania są trzy: co to jest, jak to się nazywa i do którego elementu coś
  należy, np. staccato albo synkopa.
- Po pytaniu o fakturę lub formę słychać przykład. Forma sonatowa i gatunki
  przykładów nie mają, bo są na to za długie.

**23c. Tańce narodowe (zrobione).** To nowe ćwiczenie w „Dyktandach”, w grupie
„Rozpoznaj ze słuchu”, od klasy 5. Uczeń słucha melodii i wskazuje taniec:
krakowiak, kujawiak, mazur, oberek albo polonez.

- Melodie układa program. Każdy taniec ma swoje metrum, tempo, typowy rytm,
  akcenty i towarzyszenie.
- Po odpowiedzi widać w nutach pierwsze cztery takty, a typowy rytm ma inny
  kolor. Melodii i towarzyszenia można posłuchać osobno.
- Tańce są też w „Elementach i formach” i w „Nauce z sową”: cechy każdego z nich
  oraz znane melodie, np. „Mazurek Dąbrowskiego” i „Bóg się rodzi”.

**23d. Epoki i kompozytorzy (zrobione).** Są dwa nowe ćwiczenia, oba od klasy 5.

**Epoki i kompozytorzy** to pytania w „Teorii”, w grupie „Wiedza o muzyce”,
i w „Nauce z sową”:

- **od klasy 5:** lata i kolejność sześciu epok, cechy średniowiecza, renesansu
  i baroku, pięciu kompozytorów (Gomółka, Wacław z Szamotuł, Bach, Vivaldi,
  Händel) i zawody muzyczne;
- **od klasy 6:** cechy pozostałych epok, wszyscy z 27 kompozytorów, w tym
  13 polskich, 34 utwory oraz polskie konkursy i festiwale.

Po odpowiedzi brzmi nagranie z tej epoki albo tego kompozytora, jeśli program je
ma. Lata epok są umowne.

**Jaka to epoka?** jest w „Dyktandach”, w grupie „Rozpoznaj ze słuchu”. Uczeń
słucha nagrania i wskazuje epokę: w klasie 5 jedną z trzech pierwszych, w klasie
6 jedną z sześciu. Każda epoka ma cztery nagrania, a przy każdej odpowiedzi jest
krótka wskazówka, po czym ją poznać.

- Lutosławski i Penderecki są tylko w pytaniach bez dźwięku, bo ich utwory są
  chronione.
- Moniuszko i Wieniawski też nie mają nagrań. Nie udało się znaleźć takich
  z pewną licencją.

**23e. Instrumenty ludowe (zrobione).** To nowe ćwiczenie w „Dyktandach”, w grupie
„Rozpoznaj ze słuchu”, od klasy 5. W opcjach wybiera się, jak zgadywać:

- **ze słuchu:** dudy, lira korbowa, cymbały, burczybas i trombita, razem
  10 nagrań;
- **z rysunku:** „Na którym rysunku jest ligawka?”. Nazwy pod rysunkami
  pojawiają się po odpowiedzi;
- **z opisu:** „Który to instrument: struny pociera koło obracane korbą?”.

W dwóch ostatnich są też ligawka i diabelskie skrzypce, a po odpowiedzi brzmi
nagranie, jeśli program je ma. Pod odpowiedzią jest zdanie o budowie i o tym,
gdzie się na tym instrumencie gra.

- Nagrania polskiego burczybasa z darmową licencją nie ma. Zastępują go dwa
  podobne bębny pocierane, z Austrii i Hiszpanii, a podpis mówi o tym wprost.
- Nagrań ligawki i diabelskich skrzypiec z pewną licencją też nie znaleziono.
- Trombity podstawa nie wymienia. Jest dodana, żeby na nagraniach był instrument
  dęty, którego da się posłuchać.

**Program ma już:** 24 instrumenty w sześciu grupach, a w „Cechach melodii”
rozpoznawanie metrum, trybu i progresji.

**Brzmienia.** Ustalenie z 24 grudnia 2026 r.: brzmienia, których brakuje,
zostaną dołożone. Ustalenie z 25 grudnia: tylko z darmowymi licencjami.

| Potrzebne | Stan |
|---|---|
| altówka, flet piccolo, rożek angielski | są w banku; trzeba je podłączyć i posłuchać, czy brzmią wystarczająco dobrze |
| głosy solowe, zespoły i chór | dołożone jako nagrania |
| instrumenty ludowe | dołożone jako nagrania, bez ligawki i diabelskich skrzypiec |
| fragmenty utworów z różnych epok | dołożone jako nagrania |

**Skąd wziąć nagrania.** Tylko z darmową licencją, która pozwala użyć ich na
stronie: domena publiczna, CC0, CC BY albo CC BY-SA. Zakaz użycia komercyjnego
(NC), zakaz przeróbek (ND) i niejasna licencja wykluczają nagranie.

- **Głosy i zespoły (użyte w 23a):**
  [Wikimedia Commons](https://commons.wikimedia.org/), stare płyty
  z [Biblioteki Kongresu USA](https://www.loc.gov/collections/national-jukebox/)
  i [kolekcja Musopen](https://archive.org/details/MusopenCollectionAsFlac).
- **Utwory z różnych epok:** kolekcja Musopen jest w domenie publicznej. Ma
  między innymi symfonie Beethovena, Brahmsa i Mozarta oraz utwory Griega,
  Smetany i Czajkowskiego.
- **Instrumenty ludowe:**
  [katalog polskich instrumentów ludowych](http://ludowe.instrumenty.edu.pl/)
  z nagraniami, między innymi burczybasa i ligawki. O zgodę trzeba zapytać
  instytut, który go prowadzi.

Jeden plik może mieć najwyżej 25 MiB. Żeby program nie uruchamiał się wolniej,
nagrania powinny wczytywać się dopiero po wejściu do ćwiczenia.

**Dwie podstawy programowe.** Uczniowie, którzy zaczęli szkołę przed 1 września
2023 r., czyli obecne klasy 5 i 6, mają jeszcze „audycje muzyczne” według podstawy
z 2019 r. Wymienia ona wprost budowę okresową i ewolucyjną, inwencję, fugę, suitę,
symfonię, koncert i operę, a nie wymienia instrumentów ludowych. Epoki
i kompozytorów trzeba według niej znać, ale nie rozpoznawać ze słuchu, choć
w zbiorze z Konina są i takie zadania. Regulamin CEA mówi tylko o „obowiązującej
podstawie”, więc na egzamin w 2027 r. najbezpieczniej ćwiczyć najpierw to, co jest
w obu.

**Wymagania:** podstawa, s. 217–219.

### 24. Zapisywanie kadencji

Klasy 5–6. W „Dyktandach”, w części „Zapisz, co słyszysz”, jest ćwiczenie „Zapisz
kadencję”. Uczeń słucha czterech akordów, a w opcji „Zapisuję” wybiera, co pisze:

| Zapisuję | Co widać | Co robi uczeń |
|---|---|---|
| same funkcje | pierwszy akord z nutami i funkcją | podpisuje trzy akordy przyciskami T, S, D, D7 i TVI |
| bas | pierwsza nuta i funkcja | dopisuje trzy nuty basu, oktawa dowolna |
| najwyższy głos | pierwsza nuta i wszystkie funkcje | dopisuje trzy nuty |
| brakujące akordy | funkcje i część akordów na dwóch pięcioliniach | dopisuje jeden akord (klasa 5) albo zwykle dwa (klasa 6) |

- Klasa 5 ma kadencję małą, wielką i zawieszoną, a klasa 6 także plagalną
  i zwodniczą. Jest dur i moll harmoniczny, z °T i °S.
- Każda kadencja ma cztery akordy, więc ich liczba niczego nie zdradza.
  Dominanta ma czasem septymę, ale tylko tuż przed toniką, która ją rozwiązuje.
- Po pomyłce program mówi, w którym akordzie jest błąd i co ma w basie wybrana
  funkcja. Dochodzą przyciski „Sam bas” albo „Sam górny głos”.
- „Mój zapis” gra to, co wpisał uczeń, także akordy o podpisanych funkcjach. Na
  końcu obok jest cała kadencja ze wszystkimi głosami.
- Zadanie jest też w próbnym teście (sześć odsłuchów, punkt za każdy akord)
  i w zestawach dla uczniów. Klucz do wydruku podaje funkcje i brakujące nuty.

**Wymagania:** podstawa, s. 214: uczeń „zapisuje, uzupełnia i koryguje” także
kadencje.

### 25. Porównaj z zapisem

Klasy 2–6. W „Dyktandach” powstała część „Porównaj i policz”.

Ćwiczenia:

- **Prawda czy fałsz?** Uczeń widzi interwał, trójdźwięk albo gamę i słucha.
  Decyduje, czy zabrzmiało to, co w nutach. Po odpowiedzi obok pojawia się to,
  co było słychać, a różnice są pomarańczowe.
- **Który zapis?** Uczeń słucha i wskazuje właściwe nuty na jednej z czterech
  kart. Potem może posłuchać każdej karty.
- **Jaka kolejność?** Brzmią cztery interwały albo trójdźwięki, a uczeń numeruje
  karty z nutami. Złe numery można poprawiać, ale do wyniku liczy się pierwsze
  sprawdzenie. Seria ma pięć przykładów.
- **Takie same czy różne?** Dwa trójdźwięki po sobie, od tej samej nuty albo od
  innej.
- **Ile razy?** Uczeń liczy, ile razy w melodii jest podany interwał albo ile
  razy wśród akordów podany trójdźwięk. Rozwiązanie pokazuje te miejsca
  w nutach.

Jak to działa:

- Materiał jest taki jak w zakresie klasy, a gamy dochodzą od klasy 3. W klasach
  2 i 3 porównywane przykłady zaczynają się od tej samej nuty, a od klasy 4 mogą
  zaczynać się od różnych. Gamy w „Który zapis?” są w różnych tonacjach.
- Prawda i fałsz oraz „takie same” i „różne” trafiają się po równo, ale nie na
  przemian.
- Fałszywy przykład jest podobny do prawdziwego, np. tercja mała zamiast
  wielkiej.
- Każde ćwiczenie działa w kluczu wiolinowym i basowym.

### Poprawki w starszych ćwiczeniach

- „Która melodia?” z opcją „Sam rytm” potrafiła zawiesić program na wiele minut.
  Proponowała też zapisy różniące się samą pauzą, których nie da się odróżnić
  ze słuchu.
- „Układanka” z opcją „Sam rytm” przy niektórych ustawieniach kończyła się
  błędem, np. w klasie 3 w takcie 3/8.
- „Interwały” i „Trójdźwięki” w klasach 1–3 mają w zapisie najwyżej jeden znak
  chromatyczny.
- Zniknęły oznaczenia cyklu czteroletniego.
- Ćwiczenia mieszczą się także w małych oknach. Sprawdzono pięć rozmiarów, w tym
  1024×700 i 1280×593.
- „Rozpoznawanie nut”, „klawiszy” i „interwałów” ma materiał dla każdej z sześciu
  klas. Wcześniej były tylko zakresy nut dla klas 1–4, których program nie
  pamiętał.
- W „Opcjach” wróciło koło zębate, a w oknie powitalnym napis „Uwaga!” i równy
  podział wierszy.

### Testy

- Projekt `Core.Tests` ma 3516 testów, pogrupowane według punktów. Wszystkie
  przechodzą.
- Najszybciej uruchamia je polecenie `py narzedzia/testy.py`: około 14 minut,
  w sześciu oknach Chrome naraz. W VS Code można na liście obok F5 wybrać „Testy
  w przeglądarce”, ale w jednym oknie trwa to dużo dłużej.
- Polecenie `dotnet test` ich nie uruchamia. Testy działają w przeglądarce, bo
  Smart App Control w Windows blokuje świeżo zbudowane biblioteki.
- Testy znalazły kilka usterek, najwięcej w małym oknie: ucięte rozwiązanie
  w „Gamach”, niepotrzebne przewijanie „Łańcuszka interwałów”, a w „Teorii”
  uciętą gamę melodyczną, za wysokie karty i nuty, które przesuwały się przy
  długim tekście. Wszystkie są poprawione.
- Testy punktów 1–15, 17–19 i 21–25 też sprawdzono:
  wykryły wszystkie błędy wprowadzone do kodu celowo (1034). Do kilku z nich
  trzeba było dopisać test.

### Co warto jeszcze sprawdzić

- Brzmienie sprawdzono pomiarami, a nie słuchem. Najlepiej samemu posłuchać
  kadencji, instrumentów, także ludowych, głosów i zespołów oraz nagrań z różnych
  epok. Fragmenty nagrań też wybrano bez słuchania, z wykresów dźwięku.
- Pozycji „Testy w przeglądarce” nie sprawdzono kliknięciem w VS Code. Te same
  polecenia działały w terminalu.

## Zostało

Wszystkie punkty z listy są zrobione. Drobne braki i rzeczy do sprawdzenia są
w `Stan prac.md`, w części „Otwarte problemy i rzeczy niesprawdzone”.

## Egzamin CEA w klasie 6

Wtorek, 8 czerwca 2027 r., godz. 16:30, 60 minut.

### Najważniejsze fakty

- Formalnie to nie egzamin, tylko badanie jakości kształcenia. Udział szkoły jest
  obowiązkowy.
- Klasy VI cyklu sześcioletniego piszą test z kształcenia słuchu i wiedzy
  o muzyce. Zadania są teoretyczne i słuchowe, zgodne z podstawą programową.
- 60 minut obejmuje także czynności organizacyjne.
- Szkoła dostaje arkusz w PDF i nagranie w MP3.
- Test za rok 2024/25 miał 8 zadań z kształcenia słuchu i 6 z audycji
  muzycznych. Wzór protokołu za rok 2025/26 nie podaje liczby zadań.
- Terminy dla szkoły: dane uczniów w systemie CEA do 29 stycznia 2027 r., a po
  26 lutego poprawki tylko przez wizytatora; próba techniczna 26–27 kwietnia
  2027 r.
- Szkoła dostaje średnie wyniki zadań. Wynik jednego ucznia CEA udostępnia na
  wniosek rodzica, który podaje kod z dnia testu. Wniosek można złożyć w ciągu
  trzech miesięcy od udostępnienia szkole protokołu.

### Czego jeszcze brakuje

Do części słuchowej, teorii i zapisu nie brakuje już żadnego tematu z podstawy.

Podstawa wymaga też śpiewania z nut (18a, jest) i wykonywania rytmów (17, jest),
ale test pisemny tego nie sprawdza.

### Moll melodyczna

Nie ma jej w podstawie, więc test nie powinien o nią pytać. Jest jednak
w programach szkół i dlatego jest w ćwiczeniu „Gamy”. Można ją odznaczyć na
liście „Pytaj o”.

### Arkusze z poprzednich lat

Nie udało się ich zdobyć: strona CEA bjk.cea-art.pl miała 24 grudnia 2026 r.
nieważny certyfikat. Zadania poniżej pochodzą z testów dwóch szkół i ze zbioru
zadań dla nauczycieli, a nie z oficjalnych arkuszy.

### Podstawa programowa a program: kształcenie słuchu

W ostatniej kolumnie są numery punktów, które uzupełnią brak.

| Wymaganie | Co jest w programie | Czego brakuje |
|---|---|---|
| **Wiedza, s. 212–213** | | |
| klucze, nuty, pauzy, znaki | „Rozpoznawanie” nut, symboli i klawiszy, „Znaki w nutach” | – |
| interwały | „Rozpoznawanie interwałów”, „Zbuduj interwał” | – |
| trójdźwięki i D7 | „Zbuduj trójdźwięk”, „Akordy w tonacji”, „Trójdźwięki w zapisie” | – |
| skale do 3 znaków | podgląd w „Materiałach”, „Zapisz gamę”, „Gamy w zapisie”, „Jaka to tonacja?” | – |
| pokrewieństwo tonacji | „Koło kwintowe” | – |
| triada, progresja, transpozycja | ze słuchu: „Funkcje harmoniczne” i „Cechy melodii”; triada w „Akordach w tonacji” i „Funkcjach w zapisie”, a poza tym „Transpozycja” i „Progresja w zapisie” | – |
| wartości, grupy rytmiczne, triola, grupowanie | wartości i grupy w dyktandach, z triolą; „Porządek w takcie” | – |
| **Rozpoznawanie ze słuchu, s. 213** | | |
| interwały | „Interwały”, „Łańcuszek interwałów”, „Początek i koniec”, „Porównaj i policz” | – |
| dźwięki zmienione w melodii | „Cechy melodii”, „Melodyczne”, „Melodyczno-rytmiczne”, „Pamięciowe” | – |
| trójdźwięki z przewrotami | „Trójdźwięki”, „Porównaj i policz” | – |
| D7 z rozwiązaniem | „Funkcje harmoniczne”, „Trójdźwięki” | – |
| skala durowa i odmiany molowej | „Gamy” | – |
| **Rozpoznawanie w zapisie, s. 213** | | |
| interwały | „Rozpoznawanie interwałów”, „Znajdź interwał” | – |
| trójdźwięki, D7, skale, triada | „Trójdźwięki w zapisie”, „Gamy w zapisie”, „Funkcje w zapisie” | – |
| wartości, grupy rytmiczne, pauzy | „Rozpoznawanie symboli”, „Porządek w takcie” | – |
| przedtakt i takt niepełny | dyktanda | – |
| **Zapisywanie, s. 213** | | |
| dźwięki, interwały, trójdźwięki, D7, skale, triada | dyktanda i wszystkie ćwiczenia „Zbuduj i zapisz” | – |
| grupowanie wartości | „Porządek w takcie” | – |
| przedtakt, skróty pisowni | przedtakt w dyktandach, „Znaki w nutach” | – |
| **Czytanie nut, s. 213–214** | | |
| śpiew a vista, transponowanie głosem | „Zaśpiewaj z nut”, z mikrofonem albo z samą własną oceną | – |
| wykonywanie rytmów | „Wystukaj rytm” | – |
| **Pamięć i wyobraźnia, s. 214** | | |
| zapis, uzupełnianie i poprawianie melodii i rytmów | „Rytmiczne”, „Melodyczne”, „Melodyczno-rytmiczne”, „Uzupełnianka”, „Znajdź błędy”, „Powtarzany rytm” | – |
| kadencje | rozpoznawanie w „Kadencjach”, zapis w „Zapisz kadencję” | |
| zapis z pamięci | „Pamięciowe”, „Znana piosenka” | – |
| progresje w słuchaniu i w zapisie | „Cechy melodii”, „Progresja w zapisie”, „Dopisz progresję” | – |
| transpozycja pisemna | „Transpozycja” | – |
| improwizacja głosem | na piśmie: „Dokończ melodię” | – |

Z wiedzy o muzyce (s. 217–219) program ma instrumenty, dynamikę, artykulację,
agogikę, elementy dzieła, faktury, formy, tańce narodowe, głosy, zespoły, epoki,
kompozytorów, zawody, wydarzenia i instrumenty ludowe.

### Przykładowe zadania

Liczby to numery zadań w testach z Odolanowa i Skawiny z maja 2020 r. „Konin” to
zbiór zadań dla nauczycieli z 2017 r.

| Zadanie | Skąd | W programie |
|---|---|---|
| Rozpoznaj interwały | Odolanów 1, Skawina 1 | „Interwały” |
| Rozpoznaj trójdźwięki i D7 | Odolanów 2 i 3, Skawina 3 | „Trójdźwięki” |
| Określ tryb i odmianę gamy | Odolanów 4, Skawina 5, Konin | „Gamy” |
| Uzupełnij dyktando | Odolanów 5, Konin | „Uzupełnianka” |
| Popraw błędy w zapisie | Odolanów 6, Konin | „Znajdź błędy” |
| Zapisz dyktando jednogłosowe | Skawina 8 | „Melodyczno-rytmiczne” |
| Jaki interwał zaczyna i kończy melodię? | Odolanów 8, Konin | „Początek i koniec” |
| Ustal kolejność usłyszanych motywów | Odolanów 9 | „Układanka” |
| Zapisz łańcuszek interwałów ze strzałkami | Konin | „Łańcuszek interwałów” |
| Wskaż właściwy zapis rytmu | Konin | „Która melodia?” z opcją „Sam rytm” |
| Na jakim zjawisku oparty jest fragment? (progresja) | Konin | „Cechy melodii”, w nutach „Progresja w zapisie” |
| Podpisz funkcje akordów | Konin | „Funkcje harmoniczne”, po jednym akordzie |
| Nazwij oktawę, w której leży melodia | Konin | „Rozpoznawanie nut” z pełnymi nazwami |
| Rozpoznaj instrument i jego grupę | Konin | „Jaki to instrument?” |
| Porównaj brzmienie z zapisem: prawda czy fałsz, kolejność, takie same czy różne | Odolanów 7, Konin | „Porównaj i policz” |
| Policz interwały albo akordy | Konin | „Ile razy?” |
| Zapisz powtarzany schemat rytmiczny i metrum | Skawina 7 | „Powtarzany rytm” |
| Zbuduj interwał, trójdźwięk albo D7, zapisz gamę i triadę | Skawina 2, 4 i 6, Konin | „Zbuduj i zapisz” w „Teorii” |
| Określ tonację przykładu | Konin | „Jaka to tonacja?” |
| Koło kwintowe, gama równoległa i jednoimienna | Konin | „Koło kwintowe” |
| Postaw kreski taktowe i pogrupuj wartości | Konin | „Porządek w takcie” |
| Dopisz następnik | Konin | „Dokończ melodię” |
| Określ formę, głos, zespół, fakturę, epokę, taniec, tempo | Konin | „Faktura i forma”, „Głosy i zespoły”, „Tańce narodowe”, „Jak to zagrano?”, „Elementy i formy”, „Jaka to epoka?” |

## O czym pamiętać

- **Prace domowe.** Od 1 września 2026 r. w klasach 1–3 nie wolno zadawać
  pisemnych prac domowych z kształcenia słuchu. W klasach 4–6 wolno i mogą być
  oceniane. Z wiedzy o muzyce są tylko dla chętnych i bez oceny.
- **Dane uczniów.** W linkach, kodach i plikach nie umieszczać nazwisk. Postępy
  zostają w przeglądarce ucznia.
- **Wielkość plików.** Cloudflare przyjmuje pliki do 25 MiB. Większe trzeba
  dzielić, tak jak bank brzmień.

## Źródła

Przepisy i dokumenty CEA:

- [podstawa programowa, Dz.U. 2026 poz. 1601](https://api.sejm.gov.pl/eli/acts/DU/2026/1601/text/O/D20261601.pdf):
  kształcenie słuchu s. 212–214, podstawy rytmiki s. 215–217, wiedza o muzyce
  s. 217–219;
- [podstawa programowa z 2019 r., Dz.U. 2019 poz. 1637](https://api.sejm.gov.pl/eli/acts/DU/2019/1637/text.html):
  audycje muzyczne dla obecnych klas 5 i 6;
- [prace domowe, Dz.U. 2026 poz. 1146](https://api.sejm.gov.pl/eli/acts/DU/2026/1146/text/O/D20261146.pdf),
  zmieniony § 8;
- [regulamin badania CEA w roku szkolnym 2026/27](https://www.gov.pl/attachment/82998383-037c-44be-acb6-dff581fe780d);
- [wzór protokołu testu za rok 2024/25](https://www.gov.pl/attachment/2ba9cf1b-0e04-4031-8f28-7dc33d4ed10c)
  z liczbą zadań.

Programy i wymagania szkół:

- [programy nauczania PSM I st. w Jeleniej Górze](https://www.gov.pl/web/psmjeleniagora/programy-nauczania):
  [kształcenie słuchu, klasy 1–6](https://www.gov.pl/attachment/37fcc3ec-aff6-42bd-a642-e3e6a6221a6f)
  i [wiedza o muzyce, klasy 4–6](https://www.gov.pl/attachment/5d7fdda8-95b0-4bb4-afe7-38c412ab6f1b);
- wymagania edukacyjne z kształcenia słuchu:
  [klasy 1–3](https://www.gov.pl/attachment/39168312-85f2-4ca3-90a3-fcea2d083e60)
  i [klasy 4–6](https://www.gov.pl/attachment/88d6861b-7a48-4be7-b35b-c18b7678b2f5);
- wymagania edukacyjne z audycji muzycznych:
  [klasy 5 i 6](https://www.gov.pl/attachment/6e72f57c-c95f-428c-acf7-df194905b1c8).

Przykładowe zadania:

- [zbiór zadań z kształcenia słuchu i audycji muzycznych, Konin 2017](http://www.psmkonin.pl/Upload/file/Zbi%C3%B3r%20zada%C5%84%20Kszta%C5%82cenia%20s%C5%82uchu%20i%20Audycji%20muzycznych%20.pdf);
- [test słuchowy dla klasy 6, Odolanów](http://sm.odolanow.pl/wp-content/uploads/2020/05/klasa-6C6-KS-TEST-PODSUMOWUJ%C4%84CY-S%C5%81UCHOWY.pdf);
- [testy końcowe, Skawina](http://smuzskawina.edu.pl/testy-dla-dyplomantow/).
