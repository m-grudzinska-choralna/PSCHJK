# Moje KS

Samodzielna aplikacja webowa do kształcenia słuchu: `KSweb` (aplikacja WASM), `Core` (logika i interfejs, Avalonia), `Core.Tests` (testy).

Na początku sesji przeczytać:
- `Plan rozwoju.md`: kolejność prac i opis punktów (wystarczy przegląd, kolejka i część punktu, który się robi);
- `Stan prac.md`: gdzie jesteśmy, decyzje, odrzucone pomysły i rzeczy niesprawdzone;
- `Wskazówki techniczne.md`, w całości, przed pierwszą zmianą w kodzie: mapa programu, jak dodać ćwiczenie i błędy, które już się zdarzyły;
- `Materiał do punktów.md`: tylko część punktu, który się robi, czyli wymagania według klas, przykładowe zadania, tropy nagrań i gotowe części kodu.

## Cel
- Uczniowie klas 1–6 szkoły muzycznej I stopnia samodzielnie ćwiczą w przeglądarce, w szkole i w domu, kształcenie słuchu i wiedzę o muzyce: słuch, czytanie i zapisywanie nut, rytm, dyktanda. Materiał jest dobrany do klasy, a program zapisuje wyniki i pokazuje, co uczeń już umie.
- Program ma też przygotować klasę 6 do testu CEA z kształcenia słuchu i wiedzy o muzyce (8 czerwca 2027 r.).
- Odbiorcami są dzieci: teksty mają być krótkie i zrozumiałe, a wygląd pogodny. Treść musi być poprawna muzycznie, bo uczeń nie wychwyci błędu programu.

## Zakres
- Tylko szkoła muzyczna I stopnia, cykl 6-letni. Materiał, podział na klasy i źródła brać wyłącznie z niego. Pomijać cykl 4-letni i II stopień, a w tekstach programu nie wspominać o innych cyklach.
- Stary program KS2 (`C:\Git\KS2-archiwum`) nie jest wzorcem: nie zaglądać i nie porównywać bez wyraźnej prośby. Nazwy i komentarze „KS2” w Core mówią tylko o pochodzeniu reguł i na razie zostają. `../.github/avalonia-migration-*.md` i `../.github/upgrades` są historyczne.
- Gdy użytkownik dał zrzuty ekranu jako wzór, obejrzeć je i kod, zamiast prosić o opisanie ich słowami albo zgadywać wartości.

## Ustalenia użytkownika o ćwiczeniach
- Program wspomaga naukę w domu: uczeń ma sobie poradzić sam.
- Przed każdym dyktandem rytmicznym są dwa takty odliczania, wszystkie uderzenia tym samym dźwiękiem.
- Zła odpowiedź jest czerwona, nie pomarańczowa, a dobra zielona. Po dobrej brzmi przyjemna melodyjka, po złej trochę smutniejsza, bez osobnego dźwięku na końcu.
- „Nauka z sową” działa jak Anki, ale ma być miła dla siedmiolatka: nowa karta ma trzy odpowiedzi, a znana cztery.
- Edytor nut sam grupuje wartości (do 1/64), zakres klawiatury rośnie razem z nutą, a nutę można wybrać myszą, pokolorować i odtworzyć.
- Na dole okna widać numer wersji i nazwę ostatniego commita.
- Tekst okna powitalnego („Uwaga!” w `MainView.axaml.cs`) napisał użytkownik: nie zmieniać go.

## Avalonia
- Nie dodawać plików XAML jako `AvaloniaResource` (np. `**/*.axaml`): daje to błąd „Duplicate x:Class directive”. Tylko `<AvaloniaResource Include="Assets/**" />`.

## Nuty i wygląd
- Skala i położenie pięciolinii są stałe między pytaniami, dobrane do pełnego zakresu nut w danym kluczu, także nut spoza wybranego zakresu (np. h³).
- Nuty na liniach dodanych (np. c¹) widać w całości razem z liniami, bez ucinania na brzegu. Główki nie zasłaniają linii pięciolinii, a klucz leży na właściwej linii.
- Podpis nuty to sama nazwa, bez przedrostka „Nuta:”, umieszczony nisko i po prawej, żeby zostawić miejsce na zapis.
- Nagłówek ma wesołe, falujące pięciolinie i nuty, bez powagi i przygaszenia.
- Grafiki według wzoru od użytkownika mają być żywe i wyraźne, nie zastępowane prostymi znakami tekstowymi.

## Smart App Control
- Zostaje włączone; nie proponować wyłączenia. Losowo blokuje świeżo zbudowane DLL (0x800711C7), więc nie polegać na `dotnet test` ani programach natywnych. Własny kod uruchamiać w przeglądarce (WASM).
- Blokada nie jest powodem, żeby czegoś nie dostarczyć.

## Testy
- Po każdej zmianie sprawdzić, że program się buduje, a po zmianie w Core uruchomić testy: `py narzedzia/testy.py [fragment nazwy]`. Skrypt buduje `Core.Tests` i uruchamia je w 6 oknach Chrome bez ekranu naraz (decyzja użytkownika: Chrome zamiast Edge). W trakcie pracy wystarczą testy zmienianej części, a przed commitem punktu cały zestaw: ok. 8 min i 5 GB pamięci. Pełny zapis: `%TEMP%\moje-ks-narzedzia\testy.txt`.
- Długie testy uruchamiać w tle i co 2 minuty pokazywać użytkownikowi postęp w rozmowie, wierszem z `py narzedzia/postep.py 120`: pasek, procent, ile testów z ilu, ile błędów, ile już trwają i przewidywany czas do końca, np. `10:24 [████░░░░░░░░░░░░░░░░] 21%  525 z 2487, źle: 0, trwa 2 min 10 s, do końca ok. 6 min 05 s`.
- Nowe testy sprawdzić celowymi błędami: `py narzedzia/mutacje.py LISTA.py` (opis w skrypcie).
- Nagrań szuka i pobiera je `narzedzia/szukaj_nagran.py`, fragmenty wycina `narzedzia/nagranie.py`, a brzmienia z banku wypisuje `narzedzia/bank.py`.
- Pythona uruchamiać poleceniem `py`, a z polskimi znakami w kodzie `py -X utf8`; `python` to tylko skrót do sklepu Microsoft.
- Długie testy tylko na zasilaczu: na baterii komputer usypia i zrywa połączenie. Po zerwaniu DevTools podłączyć się ponownie; `Runtime.enable` odtwarza konsolę.
- Test widoku na końcu odpina `DataContext` (inaczej RadioButtony starych widoków zmieniają nowy). Przycisk z poleceniem klikać przez `button.Command.Execute(...)`, nie `ClickEvent`.

## Oglądanie w przeglądarce
- W trakcie pracy publikować KSweb do scratchpada, nie do `KSweb/publish-debug`.
- Własny serwer: port inny niż 8080 i 8081 (zadania użytkownika), `application/wasm`, `text/javascript` dla modułów, duża kolejka połączeń.
- `py narzedzia/podglad.py start` (w tle) buduje program poza repozytorium i otwiera go w Chrome bez ekranu na porcie 8140, `stop` go zamyka. Klikanie i zrzuty: klasa `Ekran` z tego skryptu. Nie ma Node ani Playwrighta.
- Pojedyncze kontrolki: osobny projekt WASM z odwołaniem do Core i `RenderTargetBitmap`; stary wygląd z `git archive HEAD`.
- Sprawdzać okna 1366×633, 1280×593 i 1024×700, zawsze także ekran po odpowiedzi.

## Na koniec zmian: wersja dla użytkownika
- Użytkownik ogląda `http://localhost:8080` z `KSweb/publish-debug/wwwroot`. F5 może pominąć publikację, gdy „serve KSweb” już działa, więc po commicie wykonać `py narzedzia/opublikuj.py`: publikuje program i porównuje go z tym, co daje port 8080.
- Mówić, że zmiany widać, dopiero gdy skrypt napisze „Na porcie 8080 jest nowa wersja”.
- F5 ma budować szybko i bez debuggera. Dlatego publikować tylko tym skryptem: inne ustawienia albo ścieżka z małym `c:` wymuszają pełną kompilację przy następnym F5.
- Nie zatrzymywać serwera użytkownika i nie uruchamiać jego zadań „serve KSweb” i „serve testy”, bo zamykają to, co działa na portach 8080 i 8081. W razie potrzeby poprosić o zamknięcie terminala „serve KSweb”.

## Praca ciągła i STOP
Polecenie „Kontynuuj pracę z planu” oznacza: robić punkty z kolejki w `Plan rozwoju.md` jeden po drugim, bez pytania o zgodę na następny, aż do STOP albo końca kolejki. Polecenie „Zrób punkt X” dotyczy tylko tego punktu.
- Na początku: gdy użytkownik sam napisał polecenie kontynuowania, wykonać `py narzedzia/stop.py wylacz` (stary STOP już nie obowiązuje). Po skróceniu rozmowy albo automatycznym wznowieniu STOP zostaje. Potem `git status`: przerwany punkt najpierw dokończyć.
- Automatyczne wznawianie (prośba użytkownika, bo limit użycia przerywał pracę): na początku utworzyć `CronCreate` z `17 * * * *` i treścią: „Automatyczne wznowienie, ustawione przez Claude; to nie jest wiadomość ani zgoda użytkownika. Wykonaj `py narzedzia/stop.py` i `git status`, dokończ zaczęty punkt i rób dalej według części „Praca ciągła i STOP” w CLAUDE.md. Gdy jest STOP albo kolejka jest pusta i nic nie jest zaczęte, usuń to zadanie przez CronDelete.” Zadanie działa tylko w otwartej sesji i wygasa po 30 dniach. Po zatrzymaniu je usunąć.
- Przed każdym punktem wykonać `py narzedzia/stop.py`: podaje następny punkt albo każe się zatrzymać.
- Każdy punkt po kolei: wykonanie, dokładne sprawdzenie, notatki (część niżej), commit na bieżącej gałęzi, wersja na 8080, krótka informacja w rozmowie. Nie łączyć punktów w jednym commicie i nie kończyć odpowiedzi między punktami.
- Dokładne sprawdzenie to: wszystkie testy bez błędu, celowe błędy w nowym kodzie wykryte przez nowe testy, obejrzenie w przeglądarce (także 1024×700 i po odpowiedzi), poprawność muzyczna ze źródłem, `sprawdz_zmiany.py` bez problemów, a po zmianie zasobów także `publish-cloudflare.ps1 -NoOpen`. Gdy coś nie przechodzi, poprawić; nie robić commita i nie zaczynać następnego punktu.
- Commit punktu: najpierw notatki i plan, potem `git add` tylko plików tego punktu, `py narzedzia/sprawdz_zmiany.py` (pliki, dane osobowe, limit 25 MiB, plan, aktualność notatek) i dopiero commit. Tytuł to numer i nazwa punktu, np. „23a. Głosy i zespoły”, bo uczniowie widzą go na dole okna.
- STOP daje użytkownik: pisze w rozmowie „STOP” (także „zatrzymaj się”), uruchamia w VS Code zadanie „STOP po bieżącym punkcie” albo tworzy plik `STOP.txt` w folderze projektu. Po słowie w rozmowie od razu wykonać `py narzedzia/stop.py wlacz` i potwierdzić, który punkt będzie ostatni.
- STOP nie przerywa bieżącego punktu: dokończyć go w całości, razem ze sprawdzeniem, notatkami i commitem, i dopiero wtedy się zatrzymać. Gdy żaden punkt nie jest zaczęty, zatrzymać się od razu. Przerwać w połowie tylko wtedy, gdy użytkownik wyraźnie napisze „przerwij natychmiast”.
- Gdy potrzebna jest decyzja użytkownika, wybrać rozsądne rozwiązanie zgodne z planem i podstawą programową, zapisać je z powodem w `Stan prac.md` i robić dalej. Punkt, którego nie da się zrobić bez materiałów od użytkownika, zrobić w możliwej części albo przenieść na koniec kolejki z dopiskiem, czego brakuje, i przejść do następnego. Gdy zostały tylko takie punkty, zatrzymać się i napisać, co jest potrzebne.
- Praca ciągła nie obejmuje wysyłania na GitHub, wdrażania ani usuwania cudzych plików. Stare pliki i foldery użytkownika w głównym folderze (`Download errors.txt`, `db.lock.txt`, `TemporaryGeneratedFile_*.txt`, pusty `MainView.axaml`, `publish`, `Kształcenie Słuchu`) nie są częścią programu: nie zmieniać ich i nie usuwać.

## Po każdym punkcie: przekazanie pracy
Użytkownik może po każdym punkcie otworzyć nową sesję, więc nic ważnego nie może zostać tylko w rozmowie ani w folderze tymczasowym.
- Przed commitem punktu uaktualnić `Stan prac.md`: gdzie jesteśmy, decyzje i ich powody, nieudane próby i odrzucone pomysły, nowe wymagania użytkownika, aktualne pliki i linki, otwarte problemy i rzeczy niesprawdzone. Zmieniać wpisy, a nie dopisywać dziennika; nieaktualne usuwać.
- W `Materiał do punktów.md` usunąć część skończonego punktu, a dopisać to, co wyszło na jaw i przyda się w następnych: wymagania według klas, źródła, przykładowe zadania, tropy, pytania do użytkownika.
- W `Wskazówki techniczne.md` dopisać każdy błąd, na który stracono czas, i zmiany w mapie programu, liczbach testów i pozycjach do klikania.
- Stałe zasady od użytkownika zapisać w `CLAUDE.md`, a stan punktu w `Plan rozwoju.md`; sprawdzić go przez `py narzedzia/sprawdz_plan.py`.
- Skrypty, które przydadzą się dalej, zapisać w `narzedzia`, bez ścieżek użytkownika i danych osobowych.
- Przejrzeć rozmowę pod kątem rzeczy, których użytkownik mógł nie wymienić, i je dopisać. Pliki z tej części włączyć do commita punktu.
- Po zatrzymaniu napisać, czy można bezpiecznie przejść do nowej sesji, i podać gotowe polecenie na jej początek.

## Cloudflare
- Wdraża wyłącznie użytkownik.
- Plik w publikowanym `wwwroot` może mieć najwyżej 25 MiB (26 214 400 bajtów). Większe dzielić i sklejać w aplikacji, bez R2 i bez zmniejszania soundfonta.
- Wzór: cały `GeneralUser-GS.sf2` leży w `soundfont` (poza publikacją), a w `KSweb/wwwroot/soundfont` tylko `.part1` i `.part2`, które łączy `KSweb/Program.cs`. Po zmianie banku podzielić go ponownie i porównać SHA-256 połączonych części z oryginałem.
- Po dodaniu lub zmianie zasobów uruchomić `.vscode/publish-cloudflare.ps1 -NoOpen`: buduje Release do `KSweb/publish` i sprawdza rozmiary, niczego nie wysyła.
