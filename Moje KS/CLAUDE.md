# Moje KS

Samodzielna aplikacja webowa do kształcenia słuchu: `KSweb` (aplikacja WASM), `Core` (logika i interfejs, Avalonia), `Core.Tests` (testy).
Kolejność prac i opis funkcji: `Plan rozwoju.md`.

## Cel
- Uczniowie klas 1–6 szkoły muzycznej I stopnia samodzielnie ćwiczą w przeglądarce, w szkole i w domu, kształcenie słuchu i wiedzę o muzyce: słuch, czytanie i zapisywanie nut, rytm, dyktanda. Materiał jest dobrany do klasy, a program zapisuje wyniki i pokazuje, co uczeń już umie.
- Program ma też przygotować klasę 6 do testu CEA z kształcenia słuchu i wiedzy o muzyce (8 czerwca 2027 r.).
- Odbiorcami są dzieci: teksty mają być krótkie i zrozumiałe, a wygląd pogodny. Treść musi być poprawna muzycznie, bo uczeń nie wychwyci błędu programu.

## Zakres
- Tylko szkoła muzyczna I stopnia, cykl 6-letni. Materiał, podział na klasy i źródła brać wyłącznie z niego. Pomijać cykl 4-letni i II stopień, a w tekstach programu nie wspominać o innych cyklach.
- Stary program KS2 (`C:\Git\KS2-archiwum`) nie jest wzorcem: nie zaglądać i nie porównywać bez wyraźnej prośby. Nazwy i komentarze „KS2” w Core mówią tylko o pochodzeniu reguł i na razie zostają. `../.github/avalonia-migration-*.md` i `../.github/upgrades` są historyczne.
- Gdy użytkownik dał zrzuty ekranu jako wzór, obejrzeć je i kod, zamiast prosić o opisanie ich słowami albo zgadywać wartości.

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
- Po każdej zmianie sprawdzić, że program się buduje, a po zmianie w Core uruchomić testy:
  `dotnet publish Core.Tests/Core.Tests.csproj -c Debug -o Core.Tests/publish-debug -p:CompressionEnabled=false`, potem własny serwer i headless Chrome (decyzja użytkownika: Chrome zamiast Edge).
- W konsoli czekać na `KONIEC. Testów: …, źle: …`; błędy zaczynają się od `ŹLE`.
- `?fragment` w adresie wybiera testy po nazwie, a `#2/6` na końcu co szósty test. Cały zestaw puszczać w 6 oknach Chrome naraz (`#1/6`…`#6/6`): ok. 7,5 min i 5 GB pamięci.
- W czasie długich testów co 2 minuty pokazywać użytkownikowi postęp w rozmowie: pasek, procent, ile testów z ilu, ile błędów, ile testy już trwają i przewidywany czas do końca, np. `10:24 [████░░░░░░░░░░░░░░░░] 21%  525 z 2487, źle: 0, trwa 2 min, do końca ok. 6 min`. Liczyć w konsoli wiersze zaczynające się od `dobrze` i `ŹLE`; nie czekać w milczeniu na `KONIEC`.
- Długie testy tylko na zasilaczu. Po zerwaniu DevTools podłączyć się ponownie; `Runtime.enable` odtwarza konsolę.
- Test widoku na końcu odpina `DataContext` (inaczej RadioButtony starych widoków zmieniają nowy). Przycisk z poleceniem klikać przez `button.Command.Execute(...)`, nie `ClickEvent`.

## Oglądanie w przeglądarce
- W trakcie pracy publikować KSweb do scratchpada, nie do `KSweb/publish-debug`.
- Własny serwer: port inny niż 8080 i 8081 (zadania użytkownika), `application/wasm`, `text/javascript` dla modułów, duża kolejka połączeń.
- Chrome (`C:/Program Files/Google/Chrome/Application/chrome.exe`): `--headless=new --remote-debugging-port=… --user-data-dir=<scratchpad>`, sterowany z Pythona przez DevTools Protocol (biblioteka standardowa, `PYTHONIOENCODING=utf-8`). Nie ma Node ani Playwrighta.
- Pojedyncze kontrolki: osobny projekt WASM z odwołaniem do Core i `RenderTargetBitmap`; stary wygląd z `git archive HEAD`.
- Sprawdzać okna 1366×633, 1280×593 i 1024×700, zawsze także ekran po odpowiedzi.

## Na koniec zmian: wersja dla użytkownika
- Użytkownik ogląda `http://localhost:8080` z `KSweb/publish-debug/wwwroot`. F5 może pominąć publikację, gdy „serve KSweb” już działa, więc opublikować samemu, w PowerShellu i ze ścieżki z wielkim `C:` (małe wymusza pełną kompilację przy następnym F5):
  `Set-Location 'C:\Git\PSCHJK\Moje KS'; dotnet publish KSweb/KSweb.csproj -c Debug -o KSweb/publish-debug`
- Porównać `KsztalcenieSluchu.Core.wasm` z portu 8080 z nowym plikiem; dopiero wtedy mówić, że zmiany widać.
- Nie zatrzymywać serwera użytkownika; w razie potrzeby poprosić o zamknięcie terminala „serve KSweb”.

## Cloudflare
- Wdraża wyłącznie użytkownik.
- Plik w publikowanym `wwwroot` może mieć najwyżej 25 MiB (26 214 400 bajtów). Większe dzielić i sklejać w aplikacji, bez R2 i bez zmniejszania soundfonta.
- Wzór: cały `GeneralUser-GS.sf2` leży w `soundfont` (poza publikacją), a w `KSweb/wwwroot/soundfont` tylko `.part1` i `.part2`, które łączy `KSweb/Program.cs`. Po zmianie banku podzielić go ponownie i porównać SHA-256 połączonych części z oryginałem.
- Po dodaniu lub zmianie zasobów uruchomić `.vscode/publish-cloudflare.ps1 -NoOpen`: buduje Release do `KSweb/publish` i sprawdza rozmiary, niczego nie wysyła.
