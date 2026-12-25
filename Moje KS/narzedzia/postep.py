"""Postęp testów uruchomionych przez testy.py, w jednym wierszu.

    py narzedzia/postep.py         stan na teraz
    py narzedzia/postep.py 120     stan za 120 sekund albo od razu po końcu testów
    py narzedzia/postep.py najwolniejsze    które testy z ostatniego uruchomienia trwały najdłużej
"""
import json, os, re, sys, time
from wspolne import w_roboczym

STAN = w_roboczym('postep.json')


def czytaj():
    try:
        with open(STAN, encoding='utf-8') as plik:
            return json.load(plik)
    except (FileNotFoundError, PermissionError):
        return None


def czas(sekundy):
    return f'{int(sekundy) // 60} min {int(sekundy) % 60:02d} s'


def opisz(stan):
    if not stan:
        return 'Testy się jeszcze budują albo nie zostały uruchomione.'
    zrobione, razem = stan['dobrze'] + stan['zle'], stan['razem']
    if not stan['znane'] and not stan['koniec'] or not razem:
        return f"{time.strftime('%H:%M')}  okna z testami się otwierają, trwa {czas(stan['czas'])}"
    trwa = stan['czas'] if stan['koniec'] else time.time() - stan['start']
    pasek = '█' * (20 * zrobione // razem)
    tekst = f"{time.strftime('%H:%M')} [{pasek:░<20}] {100 * zrobione // razem}%  {zrobione} z {razem}, źle: {stan['zle']}, "
    if stan['koniec']:
        return tekst + f"koniec, trwało {czas(trwa)}" + (f". Nie skończyły okna: {stan['brakuje']}" if stan['brakuje'] else '')
    # Pierwsze testy są najwolniejsze i zawyżałyby szacunek
    zostalo = f', do końca ok. {czas(trwa * (razem - zrobione) / zrobione)}' if zrobione >= razem / 10 else ', na szacunek końca za wcześnie'
    return tekst + f'trwa {czas(trwa)}{zostalo}'


def najwolniejsze(ile=12):
    with open(w_roboczym('testy.txt'), encoding='utf-8') as plik:
        testy = [(int(ms), klasa, nazwa) for ms, klasa, nazwa in re.findall(r'^(?:dobrze|ŹLE) (\d+) ms (\w+)\.(.*)', plik.read(), flags=re.M)]
    klasy = {}
    for ms, klasa, _ in testy:
        klasy[klasa] = klasy.get(klasa, 0) + ms
    print(f'Testów: {len(testy)}, razem {czas(sum(klasy.values()) / 1000)} pracy jednego okna')
    for klasa, ms in sorted(klasy.items(), key=lambda para: -para[1])[:ile]:
        print(f'{ms / 1000:7.1f} s  {klasa}')
    print()
    for ms, klasa, nazwa in sorted(testy, reverse=True)[:ile]:
        print(f'{ms / 1000:7.1f} s  {klasa}.{nazwa}')


if __name__ == '__main__':
    if sys.argv[1:] == ['najwolniejsze']:
        sys.exit(najwolniejsze())
    koniec = time.time() + (float(sys.argv[1]) if len(sys.argv) > 1 else 0)
    while time.time() < koniec and not (czytaj() or {}).get('koniec'):
        time.sleep(1)
    print(opisz(czytaj()))
