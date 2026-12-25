"""Testy z Core.Tests w kilku oknach Chrome naraz.

    py narzedzia/testy.py                 cały zestaw
    py narzedzia/testy.py VoicesTests     testy z podanym fragmentem w nazwie „Klasa.Metoda(argumenty)”

--okna 6, --limit 1200 (sekundy), --port 8123, --katalog (inna kopia programu), --bez-budowania.
Postęp pokazuje w tym czasie `py narzedzia/postep.py`. Pełny zapis konsoli jest w pliku testy.txt w folderze roboczym.
Kod wyjścia: 0, gdy wszystko jest dobrze.
"""
import argparse, json, os, re, sys, time, urllib.parse
from chrome import Browser
from wspolne import PROJEKT, opublikuj, uruchom_serwer, w_roboczym

STAN = w_roboczym('postep.json')


def uruchom(folder, port, limit, okna, filtr='', wiersz=None, stan=None):
    """Zwraca słownik: razem, dobrze, zle (opisy błędów), brakuje (okna, które nie skończyły), czas.
    `wiersz` dostaje każdy wiersz konsoli, a `stan` postęp co sekundę."""
    serwer = uruchom_serwer(folder, port)
    start, przegladarki = time.time(), []
    przeczytane, konce, liczby = [0] * okna, [None] * okna, [0] * okna
    dobrze, zle, zapisane = 0, [], 0

    def wynik():
        return dict(razem=sum(liczby), znane=all(liczby), dobrze=dobrze, zle=list(zle), start=start, czas=time.time() - start,
                    brakuje=[numer + 1 for numer, koniec in enumerate(konce) if koniec is None])

    try:
        for numer in range(okna):
            przegladarka = Browser(port + 1000 + numer, 1400, 900)
            przegladarki.append(przegladarka)
            przegladarka.size(1400, 900)
            przegladarka.open(f'http://127.0.0.1:{port}/index.html' + (f'?{urllib.parse.quote(filtr)}' if filtr else '') + f'#{numer + 1}/{okna}')
        while None in konce and time.time() < start + limit:
            for numer, przegladarka in enumerate(przegladarki):
                nowe = przegladarka.console[przeczytane[numer]:]
                przeczytane[numer] += len(nowe)
                for tekst in nowe:
                    if wiersz:
                        wiersz(tekst)
                    if tekst.startswith('START.'):
                        liczby[numer] = int(re.search(r'\d+', tekst)[0])
                        # Pusta część nie ma na co czekać
                        konce[numer] = 0 if liczby[numer] == 0 else None
                    elif tekst.startswith('dobrze '):
                        dobrze += 1
                    elif tekst.startswith('ŹLE '):
                        zle.append(tekst)
                    elif tekst.startswith('KONIEC.'):
                        konce[numer] = int(re.search(r'\d+', tekst)[0])
            if stan and time.time() - zapisane >= 1:
                zapisane = time.time()
                stan(wynik())
            time.sleep(0.2)
        return wynik()
    finally:
        for przegladarka in przegladarki:
            przegladarka.close()
        serwer.shutdown()
        serwer.server_close()


def zapisz_stan(stan, koniec=False):
    dane = dict(stan, zle=len(stan['zle']), koniec=koniec)
    with open(STAN + '.nowy', 'w', encoding='utf-8') as plik:
        json.dump(dane, plik)
    # Windows nie podmieni pliku, który właśnie czyta postep.py. Postęp zapisze się za sekundę, ale koniec musi się zapisać
    for proba in range(50 if koniec else 1):
        try:
            return os.replace(STAN + '.nowy', STAN)
        except PermissionError:
            time.sleep(0.1 if koniec else 0)


def main():
    opcje = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    opcje.add_argument('filtr', nargs='?', default='')
    opcje.add_argument('--okna', type=int, default=6)
    opcje.add_argument('--limit', type=float, default=1200)
    opcje.add_argument('--port', type=int, default=8123)
    opcje.add_argument('--katalog', default=PROJEKT)
    opcje.add_argument('--bez-budowania', action='store_true')
    o = opcje.parse_args()

    # Postęp poprzednich testów nie może udawać nowego
    if os.path.exists(STAN):
        os.remove(STAN)
    wynikowy = os.path.join(o.katalog, 'Core.Tests', 'publish-debug')
    if not o.bez_budowania:
        bledy = opublikuj('Core.Tests/Core.Tests.csproj', wynikowy, o.katalog)
        if bledy:
            sys.exit('NIE BUDUJE SIĘ\n' + bledy)

    with open(w_roboczym('testy.txt'), 'w', encoding='utf-8') as zapis:
        wynik = uruchom(os.path.join(wynikowy, 'wwwroot'), o.port, o.limit, o.okna, o.filtr,
                        lambda tekst: print(tekst, file=zapis, flush=True), zapisz_stan)
    zapisz_stan(wynik, koniec=True)

    for blad in wynik['zle']:
        # Opis błędu bez śladu wywołań
        print('\n'.join(tekst[:700] for tekst in blad.splitlines() if not tekst.lstrip().startswith('at ')))
    czy_dobrze = wynik['razem'] > 0 and wynik['dobrze'] == wynik['razem'] and not wynik['zle'] and not wynik['brakuje']
    print(f"RAZEM {'DOBRZE' if czy_dobrze else 'ŹLE'}. Testów: {wynik['razem']}, dobrze: {wynik['dobrze']}, źle: {len(wynik['zle'])}, czas: {wynik['czas']:.0f} s"
          + (f". NIE SKOŃCZYŁY OKNA: {wynik['brakuje']}" if wynik['brakuje'] else '')
          + ('. ŻADEN TEST NIE PASUJE' if wynik['razem'] == 0 and not wynik['brakuje'] else ''))
    sys.exit(0 if czy_dobrze else 1)


if __name__ == '__main__':
    main()
