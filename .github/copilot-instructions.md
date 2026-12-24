# Copilot Instructions

## Project Goal
- Celem projektu jest rozwój samodzielnej aplikacji webowej do kształcenia słuchu: `Moje KS/KSweb` (aplikacja) i `Moje KS/Core` (logika i interfejs).
- Dawny program WinForms KS2 jest zarchiwizowany poza repozytorium i nie jest już wzorcem. Nie szukaj go, nie analizuj i nie porównuj z nim działania ani wyglądu, chyba że użytkownik wyraźnie o to poprosi.
- Wzmianki o KS2 w komentarzach i nazwach w `Core` (np. `Ks2AccidentalState`) mówią tylko o pochodzeniu reguł i wymiarów. Dokumenty `.github/avalonia-migration-*.md` i `.github/upgrades` są historyczne.

## Project Guidelines
- Fix for Avalonia .NET 8: Do NOT include XAML files as AvaloniaResource with wildcard patterns (e.g., `<AvaloniaResource Include="**/*.axaml" />`). This causes "Duplicate x:Class directive" errors in Avalonia 11.2.0+ with .NET 8. Solution: Only include static assets (`<AvaloniaResource Include="Assets/**" />`). XAML files are automatically loaded at runtime via AvaloniaXamlLoader.Load(this) in code-behind files.
- Always build the application after making changes to verify there are no errors.

## Publikacja na Cloudflare
- Aplikacja webowa (`Moje KS/KSweb`) jest publikowana na Cloudflare. Wdrożenie wykonuje użytkownik; nie wdrażaj niczego samodzielnie.
- Limit Cloudflare to 25 MiB (26 214 400 bajtów) na pojedynczy plik. Żaden plik w publikowanym `wwwroot` nie może go przekroczyć.
- Większy plik podziel na części i sklej w aplikacji. Nie używaj R2 i nie zmniejszaj soundfonta.
- Wzór: bank `GeneralUser-GS.sf2` leży w całości w `Moje KS/soundfont` (poza publikacją), a w `KSweb/wwwroot/soundfont` są tylko `.part1` i `.part2`, które `KSweb/Program.cs` łączy w tej kolejności. Po zmianie banku podziel go ponownie i porównaj SHA-256 połączonych części z oryginałem.
- Po dodaniu lub zmianie zasobów usuń folder `Moje KS/KSweb/publish`, wykonaj w `Moje KS` polecenie `dotnet publish KSweb/KSweb.csproj -c Release -o KSweb/publish` i sprawdź rozmiary plików w `KSweb/publish/wwwroot`.

## Visual Design Preferences
- For the music-themed header, use cheerful, lively-looking wavy staff lines and musical notes, avoiding a subdued or overly formal treatment.

## General Instructions
- When the user has already provided screenshots as the specification, inspect those and the relevant project source instead of asking them to restate the ranges or inferring values from incomplete data.

## Avalonia App Guidelines
- Use symbolic note labels (do/re/mi/fa/sol/la/si) instead of text prefixes like “Nuta:”. 
- Correctly align the clef to the staff.
- Prevent noteheads from obscuring staff lines.
- Render ledger lines for notes such as middle C.

## Rendering Guidelines
- When rendering low ledger-line notes in Avalonia, keep the full notehead visible within the staff canvas; middle C (C4) must be visible and ledger lines must be shown rather than clipping the note below the canvas.

## Notation Guidelines
- Keep the music staff scale and position stable between questions; do not resize/recenter it for each note.
- Place the symbolic note label lower and farther right to give the notation more display space.

## Note Display Guidelines
- Keep staff scale fixed across all note changes by fitting to the full supported note span for the selected clef, ensuring that displayed notes outside the selected range (such as h³) remain visible.

## UI Design Guidelines
- When adapting UI to a reference image, ensure graphics are vivid and visually prominent, rather than understated or represented by simple text glyphs.
- The exercise-options card should have a decorative light-blue wave along its bottom-left corner, with small music notes near the lower-right end, matching the provided reference.- The exercise-options card should have a decorative light-blue wave along its bottom-left corner, with small music notes near the lower-right end, matching the provided reference.