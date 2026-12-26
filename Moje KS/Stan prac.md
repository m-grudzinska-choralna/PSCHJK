# Stan prac

Notatka dla następnej sesji. Stan na 26 grudnia 2026 r., po punkcie 18b. Lista punktów jest skończona.
Uaktualniać po każdym punkcie: zmieniać wpisy, a nie dopisywać dziennika.

## 1. Gdzie co jest

| Plik | Co zawiera |
|---|---|
| `CLAUDE.md` | cel, stałe zasady, ustalenia użytkownika, praca ciągła i STOP |
| `Plan rozwoju.md` | przegląd punktów, kolejka, opisy, egzamin CEA, źródła |
| `Stan prac.md` | gdzie jesteśmy, decyzje, odrzucone pomysły, rzeczy niesprawdzone |
| `Wskazówki techniczne.md` | mapa programu, jak dodać ćwiczenie, znane błędy, testy, podgląd, nagrania |
| `Materiał do punktów.md` | wymagania według klas, przykładowe zadania i tropy do każdego punktu |

## 2. Gdzie jesteśmy

- Zrobione i zapisane w repozytorium na gałęzi „Dzwiek”: wszystkie punkty, 1–25.
- Kolejka jest pusta. Nowe pomysły użytkownika dopisać do `Plan rozwoju.md`.
- Polecenie na początek nowej sesji: „Kontynuuj pracę z planu”. Czy jakiś punkt jest
  zaczęty, pokaże `git status`.
- Ostatnich commitów nie wysłano na GitHub. Robi to użytkownik.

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
| Epoki: w klasie 5 nazwy, kolejność, cechy trzech pierwszych i pięciu kompozytorów, reszta w klasie 6 | tak dzielą materiał wymagania szkoły |
| Lata epok według zpe.gov.pl (500, 1450, 1600, 1750, 1820, 1900) | granice są umowne, a to serwis ministerstwa dla szkół |
| Przy kompozytorach z pogranicza epok sąsiedniej epoki nie ma na kartach | też bywa uznawana, więc byłyby dwie dobre odpowiedzi |
| Lista 27 kompozytorów z podstawy i programu nauczania | szkoła nie podała jeszcze swojej |
| Zawody muzyczne od klasy 5, w „Epokach i kompozytorach” | proste pytania, na osobne ćwiczenie jest ich za mało |
| Pytania „Kto tworzył w baroku?” nie ma w „Nauce z sową” | raz dobry byłby Bach, a raz Vivaldi, więc nie da się tego zapamiętać |
| Trio fortepianowe zamiast kwintetu fortepianowego w ćwiczeniu ze słuchu | brak nagrania kwintetu z pewną licencją; kwintet został jako pojęcie |
| W tańcach, dynamice i nagraniach nie ma „Wolniej” | wolniejsze granie zmieniałoby odpowiedź albo jest niemożliwe |
| Próbny test: 14 zadań, 45 minut, 50 punktów, układ własny | prawdziwy test miał 8 + 6 zadań; 60 minut obejmuje rozdanie i zebranie arkuszy; oficjalnych arkuszy nie ma |
| Przykład brzmi 2 razy, kolejność 5, dyktanda 6 razy | tak było w testach z Odolanowa i Skawiny |
| W teście do słuchania nie ma powrotu, a do teorii jest | na prawdziwym teście nagranie idzie do przodu, a kartkę ma się przed sobą |
| Próbny test zawsze z całej klasy 6, z domyślnymi opcjami | wyniki kolejnych testów dają się porównać |
| Pominięte przykłady testu nie idą do „Co już umiem” | uczeń mógł nie zdążyć, a nie pomylić się |
| Zaczętego testu nie zapisuje się w przeglądarce | po odświeżeniu czas i odsłuchy dałoby się obejść; zasady o tym uprzedzają |
| Po „Nowy test” najpierw są zasady | inaczej 45 minut ruszyłoby bez uprzedzenia |
| Zestaw jest cały w linku, po znaku # | bez serwera i bez danych dzieci poza ich przeglądarką |
| Oprócz linków dla numerów jest jeden link dla klasy | wysyłanie 25 osobnych linków byłoby uciążliwe; pomysł Claude, nie użytkownika |
| W kodzie liczy się pierwsze rozwiązanie | potem uczeń zna już odpowiedzi |
| Link ma wersję losowania, a nie stary sposób losowania | utrzymywanie starych wersji ćwiczeń byłoby zbyt kosztowne; stary link daje jasny komunikat |
| Klucz wydruku ma dyktanda słowami, np. „g¹ 1/4” | rysowanie nut w pliku byłoby osobną pracą; nuty widać pod „Rozwiązania” |
| W zestawach nie ma Dyktanda pamięciowego, Znanej piosenki, Układanki, Która melodia?, Powtarzanego rytmu, łańcuszka i Znajdź interwał | nie mają jeszcze punktów w zestawie zadań (`ExamExample`) |
| Zapisywanie kadencji ma cztery trudności do wyboru, zaczyna się od samych funkcji | tak idzie nauka: najpierw bas i funkcje, potem nuty; całe akordy na końcu |
| Kadencja do zapisania ma zawsze cztery akordy | liczba akordów nie zdradza rodzaju kadencji, a całość mieści się w pamięci |
| Oktawa basu jest dowolna, a górnego głosu nie | niski dźwięk łatwo usłyszeć oktawę wyżej; górny głos to melodia |
| Brakujący akord ma zawsze pełny skład | przy podwojonym dźwięku bez kwinty nie da się usłyszeć, co wpisać |
| Koło kwintowe: tonacja na dole koła najpierw pod nazwą z mniejszą liczbą znaków | tak się ją częściej spotyka: H-dur, a nie Ces-dur |
| W pytaniu o pokrewieństwo kwintowe nie ma na kartach tonacji równoległych do sąsiednich | niektóre źródła też nazywają je spokrewnionymi, więc byłyby dwie dobre odpowiedzi |
| Koło można klikać dopiero po odpowiedzi | wcześniej dałoby się odczytać rozwiązanie |
| Belki: ósemki pod wspólną belką przez kilka miar są dobrze, ale nie przez środek 4/4 | tak piszą podręczniki; co do sześciu ósemek w 3/4 źródła są podzielone, więc program uznaje oba zapisy |
| W zadaniu z belkami nie liczy się to, co od początku było dobrze | inaczej punkty byłyby za nic |
| W zadaniu z kreskami są zawsze co najmniej dwa miejsca, w których kreska jest zła | w 3/8 belka łączy cały takt i nie byłoby czego liczyć |
| Brakująca nuta i pauza: po jednej w każdym takcie | przy dwóch pustych miejscach byłoby kilka dobrych odpowiedzi |
| „Dokończ melodię” jest w „Teorii”, a nie w „Dyktandach” | uczeń układa sam, a nie zapisuje tego, co słyszy |
| Następnik ocenia się według zasad, w tym co najmniej trzy różne dźwięki | dobrych zakończeń jest wiele; bez tej zasady wystarczyłaby jedna powtarzana nuta |
| Trudny skok, krótka nuta na końcu i inny początek dają tylko radę, a nie błąd | to sprawa gustu, a nie poprawności |
| Przykładowe zakończenie pokazuje sam następnik | osiem taktów nie mieściło się na ekranie |
| W próbnym teście zadanie z następnikiem jest bez dźwięku, za 6 punktów | to część teoretyczna; na kartce też nie da się posłuchać |
| W „Transpozycji” rytm jest gotowy, a melodia ma zawsze siedem nut | ćwiczy się przesuwanie nut, a nie przepisywanie rytmu; tyle nut mieści się w małym oknie |
| Transpozycja w klasie 4 bez podwyższonego VII stopnia i tylko do tonacji z klasy | szkoły mają tam „proste przykłady”; od klasy 5 nowa tonacja ma najwyżej cztery znaki, bo inaczej o sekundę małą prawie nie byłoby dokąd |
| Progresje do pisania i czytania tylko w dur | w moll trzeba by jeszcze wybrać odmianę gamy |
| Pytanie o odległość brzmi „z taktu na takt”, a o długość motywu nie ma pytania | motyw półtaktowy o sekundę to zarazem jednotaktowy o tercję, więc byłyby dwie odpowiedzi |
| „Dopisz progresję” jest bez ósemek | pięciolinia z miejscami na nuty nie rysuje belek |
| Ćwiczenia z progresją nie mają kart w „Nauce z sową” | każda melodia jest inna, nie ma czego zapamiętać |
| Wersja losowania zestawów zostaje 1, choć zmieniła się progresja w „Cechach melodii” | zestawów (21) nie wdrożono, więc żaden uczeń nie ma starego linku |
| „Zaśpiewaj z nut” ma melodie łatwiejsze niż dyktanda: rytmy i skoki sprzed dwóch klas, bez łuków i dźwięków obcych | śpiewa się od razu, a nie po kilku odsłuchaniach; własnego zakresu nauczyciela program nie zmienia |
| Samoocena jest w osobnym dziale „Śpiewanie”, z dopiskiem „własna ocena” | nie jest wynikiem sprawdzonym przez program |
| Za śpiew jest zawsze jedna gwiazdka, a zapisuje się tylko pierwsza ocena melodii | inaczej nie opłacałoby się oceniać szczerze |
| Puls słychać przez cały śpiew | bez niego uczeń śpiewający sam gubi tempo |
| Śpiew w innej tonacji: od klasy 4, o sekundę albo tercję, najwyżej 4 takty | dalej nie starcza głosu, a dwa zapisy po 8 taktów nie mieszczą się na małym ekranie |
| W śpiewaniu nie ma zmiany klucza w środku melodii | w dyktandach też jej nie ma; są osobno klucz wiolinowy i basowy |
| Śpiewania nie ma w zestawach ani w próbnym teście | nauczyciel nie zobaczyłby, jak uczeń zaśpiewał, a test jest pisemny |
| Mikrofon w śpiewaniu tylko pomaga: zapisuje się ocena ucznia, a nie programu | hałas, cichy mikrofon albo puls z głośnika mogą zmylić program, a niesprawiedliwa ocena zniechęca |
| Oktawa jest dowolna, a cała melodia o inny odstęp za nisko daje jedną radę, a nie same błędy | dzieci i dorośli mają różne głosy; kto zaczął od złego dźwięku, ale śpiewa równo, pomylił się tylko raz |
| Czysty dźwięk to do 0,6 półtonu od nuty | głos dziecka się waha; prawie półton to już inny dźwięk |
| Pod złą nutą jest strzałka zamiast nazwy | nazwa ze strzałką nie mieści się pod szybkimi nutami; nazwy widać po „Śpiewam jeszcze raz” |
| Śpiewu nie da się potem posłuchać | program obiecuje, że niczego nie zapisuje |
| Wystukiwanie: takie samo opóźnienie wszystkich nut nie jest błędem, daje tylko radę | rytm jest wtedy dobry, a przyczyną bywają słuchawki bez kabla |
| Uderzenie jest dobre do 0,12 s od nuty, a przy szybkich nutach do 35% odstępu | przy większej granicy dwie ósemki uszłyby za ósemkę z kropką i szesnastkę; przy mniejszej równo grające dziecko miałoby błędy |
| Uderzenia podczas odliczania są pomijane | dzieci często stukają razem z odliczaniem |
| Stukania nie słychać w chwili uderzenia, jest „Moje uderzenia” po ocenie | dźwięk z przeglądarki spóźniałby się i mylił |
| Rytm ze słuchu, z pamięci i na dwie ręce jest łatwiejszy niż z nut | inaczej nie da się go zapamiętać ani skoordynować rąk; na dwie ręce bez trioli i przedtaktu |
| Dwie ręce tylko w klasie 6, najwyżej 4 takty | tak mają wymagania szkoły; dwa długie rytmy nie mieszczą się na małym ekranie |
| Wystukiwania nie ma w zestawach ani w próbnym teście | wynik zależy od sprzętu ucznia, a test jest pisemny |
| Własne dyktanda są osobnym ekranem, a nie częścią zestawów (21) | uczeń ćwiczy je w zwykłych ćwiczeniach; w zestawach każdy uczeń ma inne przykłady, a tu melodia jest jedna |
| Plik z czymś, czego program nie umie, nie wczytuje się wcale | uczeń nie mógłby zapisać takiej nuty, a po cichu zmieniona melodia byłaby gorsza niż jasny komunikat |
| Dur albo moll poznaje się po ostatniej nucie, a nauczyciel może to zmienić | MuseScore zwykle nie zapisuje trybu |
| Link dla uczniów ma w sobie całą melodię, a dyktando zostaje na liście ucznia | tak jak w zestawach: bez serwera, a uczeń wróci do niego bez linku |
| Dyktando ponad 8 taktów odsłuchuje się po cztery takty, krótsze po dwa | osiem przycisków zabierało w niskim oknie miejsce na nuty |
| Przy dyktandzie nauczyciela klasa ucznia niczego nie ogranicza | inaczej w klasie 1 zabrakłoby przycisku do nuty, którą wpisał nauczyciel |
| Instrumenty ludowe są jednym ćwiczeniem z trzema sposobami: ze słuchu, z rysunku i z opisu | podstawa z 2026 r. wymaga rozpoznawania „na podstawie przykładów słuchowych oraz materiałów wizualnych” |
| Burczybasa zastępują w nagraniach podobne bębny pocierane z Austrii i Hiszpanii | polskiego nagrania z pewną licencją nie ma; podpis mówi to wprost |
| Ligawka i diabelskie skrzypce są tylko na rysunku i w opisie | nie ma nagrań z pewną licencją |
| Do instrumentów z podstawy doszła trombita | bez niej z instrumentów dętych słychać byłoby tylko dudy, a nagranie jest w CC0 |
| W pytaniu z rysunku i z opisu posłuchać można dopiero po odpowiedzi | dźwięk zdradzałby rozwiązanie; tak samo w zestawach dla uczniów |
| Instrumentów ludowych nie ma w próbnym teście ani w „Nauce z sową” | obecne klasy 5 i 6 mają podstawę z 2019 r., bez tego tematu, a siedem nazw utrwala samo ćwiczenie |
| Testy w Chrome, nie w Edge | decyzja użytkownika |
| Testy działają w przeglądarce | Smart App Control blokuje świeżo zbudowane biblioteki i zostaje włączone |
| Bez Node i Playwrighta | nie przyspieszyłyby testów, bo czas zabiera sam program; resztę robią skrypty w Pythonie |

Gdzie źródła różnią się między sobą i co wybrano, jest na końcu pliku
`Materiał do punktów.md`.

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
- „Gregorian Chant” Kevina MacLeoda: utwór współczesny, a nie średniowieczny.
- Burczybas, diabelskie skrzypce, lira i ligawka z zpe.gov.pl: dźwięki pochodzą z katalogu
  ludowe.instrumenty.edu.pl, który wymaga zgody instytutu. Wpisane tam „CC BY 3.0” jest
  niepewne, bo tak samo opisano np. nagranie Bobby’ego McFerrina.
- „Anica Drăgoi - A porcilor (Tulnic).ogg”: to instrument rumuński, a nie ligawka.
- „Prząśniczka.ogg” Moniuszki: bez wykonawców, chyba odtworzona przez komputer.

**Pytania o utwory, które miałyby dwie dobre odpowiedzi:** „Mała suita” (Lutosławski
i Debussy), „Stabat Mater”, „Koncert na orkiestrę”.

**Układ ekranu:**

- Wyższy dymek sowy w wąskim oknie zabierał miejsce kartom ze znakami. Zamiast
  tego wyjaśnienie ma mniejszą czcionkę.
- Skrócenie jednego długiego przykładu nie wystarczyło, bo podobnych jest więcej.
- Odnośnik do licencji pod podpisem nie mieścił się w oknie 1024×768, dlatego stoi
  obok.

**Organizacja:** punkt 23c trafił do repozytorium bez wpisu w planie, bo skrypt
sprawdzający plan przerwał się przed zapisem. Dlatego przed commitem jest teraz
`narzedzia/sprawdz_zmiany.py`.

## 5. Wymagania i preferencje użytkownika

Stałe zasady są w `CLAUDE.md`. Dodatkowo:

- Odpowiadać po polsku i bez żargonu, a w długiej pracy krótko informować
  o postępie, bo użytkownik pyta, co trwa tak długo.
- Pisać dokładnie, co się robi: „sześć okien Chrome”, a nie „sześć przeglądarek”.
- Robić dokładnie i dużo testować. Uczciwie pisać, co jest niesprawdzone.
- W kodzie, dokumentach i commitach nie zapisywać danych osobowych. Folderu
  `Listy uczniow` nie otwierać. Do obcych serwisów nie wysyłać nic o użytkowniku ani
  o projekcie.
- W tekstach programu unikać form zależnych od płci.

## 6. Pliki i linki

| Co | Gdzie |
|---|---|
| testy, postęp, celowe błędy | `narzedzia/testy.py`, `postep.py`, `mutacje.py` |
| podgląd w przeglądarce, sztuczny śpiew do mikrofonu | `narzedzia/podglad.py`, `mikrofon.py` |
| nagrania i brzmienia | `narzedzia/szukaj_nagran.py`, `nagranie.py`, `bank.py` |
| kontrola przed commitem, wersja na 8080, STOP | `narzedzia/sprawdz_zmiany.py`, `sprawdz_plan.py`, `opublikuj.py`, `stop.py` |
| nagrania oraz ich źródła, licencje i miejsca cięcia | `KSweb/wwwroot/nagrania`, opis w `zrodla.txt` |
| spis nagrań w programie | `VoiceRecordings.cs`, `EpochRecordings.cs` i `FolkRecordings.cs` w `Core/Models/Knowledge`; mają się zgadzać z `zrodla.txt` |
| wersja do obejrzenia | <http://localhost:8080> z `KSweb/publish-debug` |
| wersja dla Cloudflare | `KSweb/publish`, tworzy ją `.vscode/publish-cloudflare.ps1` |

Zasady dla starszych narzędzi AI w `../.github/copilot-instructions.md` są krótsze
i nieaktualizowane; obowiązuje `CLAUDE.md`.

Kolekcje nagrań: [Musopen](https://archive.org/details/MusopenCollectionAsFlac) (domena
publiczna, od klasycyzmu do późnego romantyzmu),
[National Jukebox](https://www.loc.gov/collections/national-jukebox/) (płyty sprzed
1923 r.) i [Wikimedia Commons](https://commons.wikimedia.org/).

## 7. Otwarte problemy i rzeczy niesprawdzone

- Linków do zestawów nie wysyłano prawdziwym komunikatorem ani dziennikiem
  elektronicznym. Niektóre mogą skrócić adres albo obciąć część po #; program pisze
  wtedy, że link jest niepełny. Kopiowania nie sprawdzono na telefonie ani tablecie.
- Zestawy działają u uczniów dopiero po wdrożeniu na Cloudflare i tworzy się je na
  tamtej stronie. Na `localhost` ekran nauczyciela o tym ostrzega.
- W „Zapisz kadencję” pięciolinie w najmniejszych oknach (szerokość do 1280) są małe.
  Każde pole da się kliknąć, ale nie sprawdzono tego palcem na tablecie.
- Pokrewieństwa tonacji uczeń nie rozpoznaje jeszcze ze słuchu, a wymagania klasy 5
  mówią o słuchu i zapisie. W „Kole kwintowym” obie gamy słychać dopiero po odpowiedzi.
- „Porządek w takcie” nie ma jeszcze duoli, trzydziestodwójek ani dwóch kropek, które
  szkoła ma w klasach 5 i 6. Nie ma ich też w dyktandach, skąd biorą się rytmy.
  Osobnego zadania „dopisz brakujące kropki” też nie ma: kropki są w „brak nuty”.
- Miejsca między nutami mają w małych oknach co najmniej 15 pikseli szerokości.
  Klikania palcem na tablecie nie sprawdzono.
- Nie sprawdzono z uczniem, czy 45 minut wystarcza na próbny test. Czas jest
  w `ExamPlan.DefaultMinutes`.
- W „Dokończ melodię” w oknie 1280×593 i przy trzech znakach obszar nut ma tylko
  90 pikseli wysokości, więc przewija się do miejsca pisania. Tak samo jest w dyktandach.
- W „Transpozycji” i „Dopisz progresję” odstęp między liniami w niskich oknach to około
  10 pikseli. Klikania palcem na tablecie nie sprawdzono; są też klawiatura i strzałki.
- W „Dokończ melodię” nie ma podpisywania, jaki instrument gra poprzednik, a jaki
  następnik, ani układania zakończenia tańca. Takie zadania są w zbiorze z Konina.
- **Brzmienia nikt jeszcze nie ocenił słuchem.** Fragmenty nagrań wybrano
  z wykresów dźwięku. Stare płyty z lat 1904–1924 szumią.
- **Program sprawdzono tylko w przeglądarkach Chrome i Edge na Windowsie.**
  Firefoksa ani Safari na iPadzie i iPhonie nie sprawdzano, a tam dźwięk może
  działać inaczej.
- Nie sprawdzono z uczniem, czy skala melodii do śpiewania (od a do e²) i ich trudność są
  dobre dla każdej klasy. Granice są w `SingingTask`.
- **Mikrofonu nie sprawdzono prawdziwym głosem, a tym bardziej głosem dziecka**, tylko sztucznym
  śpiewem w Chrome na Windowsie: niskim i wysokim, z szumem, spóźnionym i z głośnym pulsem
  w tle. Program znalazł wszystkie celowe pomyłki. Granice są w `SungCheck`: gdy dzieciom
  będzie za trudno, zwiększyć `Tolerance`. Nie próbowano tabletu, telefonu ani Safari.
- Bardzo niskiego głosu (poniżej 80 Hz, czyli około E wielkiego) program nie rozpozna.
  Granice są w `ks-mic.js`. Samego liczenia wysokości nie sprawdzają testy z `Core.Tests`, więc po
  zmianie tego pliku użyć `narzedzia/mikrofon.py`.
- „Wystukaj rytm” sprawdzono tylko na tym komputerze: pomiar czasu zgadza się z zegarem do
  0,2 ms. Nie próbowano słuchawek bez kabla, tabletu ani uczniów. Granice są w `TapCheck`,
  a jeśli dzieciom będzie za trudno, zwiększyć `WidestTolerance`.
- **Własnych dyktand nie sprawdzono na prawdziwych plikach z MuseScore**, tylko na ułożonych
  według opisu formatu MusicXML 4.0 i zwyczajów MuseScore 4. Pierwszy plik od użytkownika
  wczytać i porównać nuta po nucie. Czyta je `MusicXmlReader`.
- Najdłuższe własne dyktando (16 taktów) pokazuje w oknie 1280×593 jedną pięciolinię naraz.
  Nuty przewijają się same do miejsca pisania.
- Wersji z punktami 9, 11, 12, 13, 17, 18, 19, 21, 22, 23a, 23d, 23e i 24 nie wdrożono jeszcze na Cloudflare.
- Nie ma nagrań ligawki, diabelskich skrzypiec ani prawdziwego burczybasa. Najprościej
  byłoby nagrać je samemu, np. na szkolnej wycieczce albo koncercie, za zgodą muzyka.
- Nie ma nagrania kwintetu fortepianowego ani utworów Moniuszki i Wieniawskiego.
- Nie wiadomo, jakiego podziału instrumentów na grupy uczy szkoła. Pytanie jest
  w planie, przy punkcie 6.
- Od użytkownika przydadzą się: lista kompozytorów i utworów oraz patron szkoły (23d),
  arkusz CEA (do porównania z 19), dwa albo trzy pliki z MuseScore (do sprawdzenia 22) i próba mikrofonu z uczniem (18b).
- Pozostałe drobne sprawy są w planie, w częściach „Co warto jeszcze sprawdzić”
  i „O czym pamiętać”.
