"""Zatrzymanie pracy po bieżącym punkcie planu.

    py narzedzia/stop.py           czy można zacząć następny punkt i który to jest
    py narzedzia/stop.py wlacz     zatrzymaj po bieżącym punkcie
    py narzedzia/stop.py wylacz    cofnij zatrzymanie

Znakiem jest plik STOP.txt w folderze projektu, pomijany przez git. Można go też
utworzyć ręcznie: liczy się każdy plik o nazwie STOP, z dowolnym rozszerzeniem.
Kod wyjścia: 0, gdy można robić dalej, 3, gdy trzeba się zatrzymać.
"""
import os
import re
import sys
from wspolne import PROJEKT


def pliki_stop(folder=PROJEKT):
    return [os.path.join(folder, nazwa) for nazwa in os.listdir(folder)
            if nazwa.split('.')[0].strip().upper() == 'STOP' and os.path.isfile(os.path.join(folder, nazwa))]


def nastepny_punkt(folder=PROJEKT):
    """Pierwszy punkt z tabeli w części „Kolejność wdrażania”."""
    with open(os.path.join(folder, 'Plan rozwoju.md'), encoding='utf-8') as plik:
        czesci = re.split(r'^## ', plik.read(), flags=re.M)
    kolejka = next((c for c in czesci if c.startswith('Kolejność wdrażania')), '')
    punkt = re.search(r'^\| \[(\d+[a-z]?\. [^\]]+)\]', kolejka, flags=re.M)
    return punkt.group(1) if punkt else None


def main(polecenie=''):
    if polecenie == 'wlacz':
        with open(os.path.join(PROJEKT, 'STOP.txt'), 'w', encoding='utf-8') as plik:
            plik.write('Zatrzymaj się po bieżącym punkcie: dokończ go, sprawdź i zrób commit.\n')
        print('STOP włączony. Bieżący punkt zostanie dokończony, sprawdzony i zapisany w commicie. Następny się nie zacznie.')
        return 0
    if polecenie == 'wylacz':
        pliki = pliki_stop()
        for plik in pliki:
            os.remove(plik)
        print('STOP cofnięty. Praca pójdzie dalej.' if pliki else 'STOP nie był włączony.')
        return 0
    if polecenie:
        print(__doc__)
        return 2
    if pliki_stop():
        print('STOP: dokończyć punkt, który jest w trakcie, i nie zaczynać następnego.')
        return 3
    punkt = nastepny_punkt()
    print(f'MOŻNA ROBIĆ DALEJ. Następny punkt: {punkt}' if punkt else 'KONIEC: w kolejce nie ma już punktów.')
    return 0 if punkt else 3


if __name__ == '__main__':
    sys.exit(main(*sys.argv[1:2]))
