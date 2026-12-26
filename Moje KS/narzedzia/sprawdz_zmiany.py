"""Ostatnie sprawdzenie przed commitem: zmiany dodane poleceniem `git add`, plan i notatki.

    py narzedzia/sprawdz_zmiany.py

Wypisuje pliki i szuka: danych osobowych w dodanych wierszach (nazwa użytkownika, imię i adres z ustawień gita, ścieżki do
folderu użytkownika, adresy e-mail), plików spoza „Moje KS”, plików ponad 25 MiB w wwwroot i brakujących notatek po punkcie.
Uruchamia też `sprawdz_plan.py` i sprawdza, czy klasy i pliki wymienione w notatkach nadal istnieją.
Nazwisk uczniów nie rozpozna, więc nowe teksty trzeba też przejrzeć samemu. Kod wyjścia: 0, gdy nie ma nic do poprawienia.
"""
import getpass
import os
import re
import subprocess
import sys
import sprawdz_plan
from wspolne import PROJEKT

GLOWNY = os.path.dirname(PROJEKT)
LIMIT = 25 * 1024 * 1024
NOTATKI = ('Moje KS/Plan rozwoju.md', 'Moje KS/Stan prac.md')
OPISY = ('CLAUDE.md', 'Stan prac.md', 'Wskazówki techniczne.md', 'Materiał do punktów.md')
POMIJANE = {'bin', 'obj', 'publish', 'publish-debug', '.vs', 'AppBundle'}
# Nazwy z Avalonii, przeglądarki i Claude Code, których program nie używa, a notatki o nich mówią
OBCE = {'AudioContext', 'AudioWorklet', 'CronCreate', 'CronDelete', 'DrawingGroup', 'Grid'}


def git(*polecenie):
    return subprocess.run(['git', '-c', 'core.quotepath=false', *polecenie], cwd=GLOWNY, capture_output=True, text=True, encoding='utf-8',
                          errors='replace').stdout


def wzory():
    nazwy = {getpass.getuser(), os.path.basename(os.path.expanduser('~')), *git('config', 'user.name').split()}
    adres = git('config', 'user.email').strip()
    slowa = [rf'\b{re.escape(nazwa)}\b' for nazwa in nazwy if len(nazwa) > 2] + ([re.escape(adres)] if adres else [])
    return re.compile('|'.join(slowa + [r'[A-Za-z]:[\\/]+Users[\\/]', r'/c/(?:Users)/', r'[\w.+-]+@[\w-]+\.[a-z]{2,}']), re.I)


def nieaktualne():
    """Klasy i pliki z notatek, zapisane w `...`, których nie ma już w projekcie."""
    kod, sciezki = [], set()
    for folder, podfoldery, nazwy in os.walk(PROJEKT):
        podfoldery[:] = [nazwa for nazwa in podfoldery if nazwa not in POMIJANE]
        for nazwa in podfoldery + nazwy:
            sciezki.add('/' + os.path.relpath(os.path.join(folder, nazwa), PROJEKT).replace('\\', '/'))
        for nazwa in nazwy:
            if nazwa.endswith(('.cs', '.axaml', '.csproj', '.py', '.js')):
                with open(os.path.join(folder, nazwa), encoding='utf-8', errors='replace') as plik:
                    kod.append(plik.read())
    slowa = set(re.findall(r'\w+', '\n'.join(kod)))
    for opis in OPISY:
        with open(os.path.join(PROJEKT, opis), encoding='utf-8') as plik:
            tekst = re.sub(r'```.*?```', '', plik.read(), flags=re.S)
        for nazwa in sorted(set(re.findall(r'`([^`\n]+)`', tekst))):
            if re.fullmatch(r'[\w /-]+\.(cs|axaml|axaml\.cs|py|js|md|txt|ps1)', nazwa):
                # Polecenie z argumentem albo plik podany bez folderu
                if not any(sciezka.endswith('/' + nazwa.split('py ')[-1]) for sciezka in sciezki) and nazwa != 'STOP.txt':
                    yield f'{opis}: nie ma pliku {nazwa}'
            elif re.fullmatch(r'[A-Z]\w*[a-z]\w*(\.\w+)*(<\w>)?(\(\))?', nazwa):
                czesci = re.findall(r'\w+', nazwa)
                if czesci[0] not in OBCE and not slowa.issuperset(czesci) and not any(sciezka.endswith('/' + nazwa) for sciezka in sciezki):
                    yield f'{opis}: w kodzie nie ma {nazwa}'


def main():
    pliki = [wiersz.split('\t') for wiersz in git('diff', '--cached', '--name-status').splitlines()]
    if not pliki:
        sys.exit('Nic nie dodano poleceniem git add.')
    problemy, uwagi, szukane, plik = [], [], wzory(), ''
    for stan, *nazwy in pliki:
        nazwa = nazwy[-1]
        print(f'{stan}\t{nazwa}')
        if not nazwa.startswith('Moje KS/'):
            problemy.append(f'spoza „Moje KS”: {nazwa}')
        sciezka = os.path.join(GLOWNY, nazwa)
        if '/wwwroot/' in nazwa and os.path.isfile(sciezka) and os.path.getsize(sciezka) > LIMIT:
            problemy.append(f'ponad 25 MiB: {nazwa}')
    for wiersz in git('diff', '--cached', '--unified=0').splitlines():
        if wiersz.startswith('+++ '):
            plik = wiersz[6:].strip()
        elif wiersz.startswith('+') and szukane.search(wiersz):
            problemy.append(f'dane osobowe? {plik}: {wiersz[1:].strip()[:160]}')
    problemy += nieaktualne()
    with open(sprawdz_plan.PLAN, encoding='utf-8') as plik:
        if not sprawdz_plan.check(plik.read()):
            problemy.append('błędy w planie, wypisane wyżej')
    dodane = {nazwy[-1] for _, *nazwy in pliki}
    for notatka in NOTATKI:
        if notatka not in dodane:
            uwagi.append(f'bez zmian: {notatka}; po skończonym punkcie trzeba go uaktualnić')
    niedodane = [wiersz[3:] for wiersz in git('status', '--short').splitlines() if wiersz[1] != ' ']
    if niedodane:
        uwagi.append('zostaje poza commitem: ' + ', '.join(niedodane))
    print('\nproblemy:', '\n  '.join(problemy) or 'brak')
    for uwaga in uwagi:
        print('uwaga:', uwaga)
    sys.exit(1 if problemy else 0)


if __name__ == '__main__':
    main()
