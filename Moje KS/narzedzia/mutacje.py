"""Celowe błędy w kopiach programu: sprawdza, czy testy je wykrywają. Repozytorium zostaje bez zmian.

    py narzedzia/mutacje.py LISTA.py [--naraz 4] [numery...]

LISTA.py (poza repozytorium) ma zmienną MUTACJE, a w niej krotki (opis, plik, stare, nowe, filtr testów), np.
    MUTACJE = [("od klasy 3", "Core/Models/Knowledge/VoicesExercise.cs", "FromClass = 4", "FromClass = 3", "VoicesTests")]
Fragment „stare” musi wystąpić w pliku dokładnie raz. Każda kopia zajmuje na dysku kilkaset MB i na koniec jest usuwana.
"""
import argparse, importlib.util, io, os, queue, shutil, subprocess, sys, threading, time
from testy import uruchom
from wspolne import PROJEKT, opublikuj, w_roboczym


def kopiuj(folder):
    for czesc in ('Core', 'Core.Tests', 'KSweb', 'soundfont'):
        zrodlo = os.path.join(PROJEKT, czesc)
        if os.path.isdir(zrodlo):
            subprocess.run(['robocopy', zrodlo, os.path.join(folder, czesc), '/MIR', '/XD', 'bin', 'obj', 'publish', 'publish-debug',
                            '/NFL', '/NDL', '/NJH', '/NJS', '/NP'], capture_output=True)


def main():
    opcje = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    opcje.add_argument('lista')
    opcje.add_argument('numery', nargs='*', type=int)
    opcje.add_argument('--naraz', type=int, default=4)
    o = opcje.parse_args()
    opis_modulu = importlib.util.spec_from_file_location('lista', o.lista)
    lista = importlib.util.module_from_spec(opis_modulu)
    opis_modulu.loader.exec_module(lista)

    kolejka, niewykryte, zamek, start = queue.Queue(), [], threading.Lock(), time.time()
    for numer, mutacja in enumerate(lista.MUTACJE):
        if not o.numery or numer in o.numery:
            kolejka.put((numer, mutacja))
    razem = kolejka.qsize()

    def pisz(tekst, opis=None):
        with zamek:
            print(tekst, flush=True)
            if opis:
                niewykryte.append(opis)

    def sprawdz(folder, port, numer, opis, plik, stare, nowe, filtr):
        sciezka = os.path.join(folder, plik)
        with io.open(sciezka, encoding='utf-8', newline='') as zrodlo:
            tresc = zrodlo.read()
        konce = (lambda t: t.replace('\n', '\r\n')) if '\r\n' in tresc else (lambda t: t)
        if tresc.count(konce(stare)) != 1:
            return pisz(f'#{numer} {opis}: NIE PASUJE, fragment występuje {tresc.count(konce(stare))} razy', opis)
        try:
            with io.open(sciezka, 'w', encoding='utf-8', newline='') as cel:
                cel.write(tresc.replace(konce(stare), konce(nowe)))
            wynikowy = os.path.join(folder, 'wynik')
            bledy = opublikuj('Core.Tests/Core.Tests.csproj', wynikowy, folder)
            if bledy:
                return pisz(f'#{numer} {opis}: NIE BUDUJE SIĘ {bledy[-500:]}', opis)
            wynik = uruchom(os.path.join(wynikowy, 'wwwroot'), port, 420, 1, filtr)
            if wynik['zle']:
                nazwy = sorted({blad.splitlines()[0].split(' ms ', 1)[-1].split('(')[0] for blad in wynik['zle']})
                pisz(f"#{numer} {opis}: WYKRYTE, źle {len(wynik['zle'])} z {wynik['razem']}: {', '.join(nazwy)[:260]}")
            elif wynik['brakuje']:
                pisz(f'#{numer} {opis}: WYKRYTE, testy stanęły')
            else:
                pisz(f"#{numer} {opis}: NIEWYKRYTE, testów: {wynik['razem']}", opis)
        finally:
            with io.open(sciezka, 'w', encoding='utf-8', newline='') as cel:
                cel.write(tresc)

    def praca(k):
        folder = w_roboczym('mutacje', str(k))
        os.makedirs(folder, exist_ok=True)
        kopiuj(folder)
        bledy = opublikuj('Core.Tests/Core.Tests.csproj', os.path.join(folder, 'wynik'), folder)
        if bledy:
            return pisz(f'kopia {k} NIE BUDUJE SIĘ bez zmian: {bledy[-500:]}')
        while True:
            try:
                numer, mutacja = kolejka.get_nowait()
            except queue.Empty:
                return
            try:
                sprawdz(folder, 8300 + k * 20 + numer % 20, numer, *mutacja)
            except Exception as blad:
                pisz(f'#{numer} {mutacja[0]}: NIE SPRAWDZONO, {blad!r}', mutacja[0])

    watki = [threading.Thread(target=praca, args=(k,)) for k in range(min(o.naraz, razem))]
    for watek in watki:
        watek.start()
    for watek in watki:
        watek.join()
    shutil.rmtree(w_roboczym('mutacje'), ignore_errors=True)
    if not kolejka.empty():
        niewykryte.append(f'{kolejka.qsize()} bez sprawdzenia')
    print(f"KONIEC. Błędów: {razem}, do wyjaśnienia: {niewykryte or 'brak'}, czas: {time.time() - start:.0f} s", flush=True)
    sys.exit(1 if niewykryte else 0)


if __name__ == '__main__':
    main()
