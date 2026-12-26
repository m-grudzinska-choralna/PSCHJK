# Materiał do punktów

Wymagania według klas, przykładowe zadania i gotowe części programu dla każdego
punktu z kolejki. Opis punktów jest w `Plan rozwoju.md`, a mapa kodu
w `Wskazówki techniczne.md`. Czytać tylko część punktu, który się robi. Po
skończeniu punktu usunąć jego część.

Wszystko pochodzi ze źródeł wymienionych na końcu, sprawdzonych 25 grudnia 2026 r.
Zdania zaczynające się od „Propozycja” to pomysły, jeszcze niesprawdzone w kodzie.

## 18b. Czytanie nut głosem, z mikrofonem

- Ekran, melodie, tonacja i odliczanie są gotowe w „Zaśpiewaj z nut” (`SingingTask`,
  `DictationViewModel.Singing.cs`). Puls gra przez cały śpiew, więc mikrofon usłyszy też jego.
- Dźwięk przez Web Audio, z dokładną chwilą początku, jest w `KSweb/wwwroot/ks-tap.js`. Na nim
  oprzeć mikrofon: ten sam `AudioContext` i ten sam zegar.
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
| instrumenty ludowe | tylko w podstawie z 2026 r.; budowa i regiony według zpe.gov.pl, katalogu ludowe.instrumenty.edu.pl i opisów warsztatów na muzykatradycyjna.pl; długość trombity podają różnie, od 3,6 do 4 m, więc w programie jest „nawet na 4 metry” |
| lata epok | umowne, według zpe.gov.pl: 500, 1450, 1600, 1750, 1820 i 1900; inne podręczniki podają np. 1430 albo 1827 |
| Mikołaj z Radomia, Beethoven, Schubert, Grieg | z pogranicza epok; na kartach nie ma wtedy sąsiedniej epoki, bo też bywa uznawana |

## Źródła

Linki są w `Plan rozwoju.md`, w części „Źródła”. „Szkoła” znaczy tutaj PSM I stopnia
w Jeleniej Górze, „Konin” zbiór zadań dla nauczycieli z 2017 r., a „Odolanów”
i „Skawina” testy z maja 2020 r.
