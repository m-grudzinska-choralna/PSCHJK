"""Wersja programu dla użytkownika: publikuje KSweb do KSweb/publish-debug i porównuje z tym, co daje port 8080.

    py narzedzia/opublikuj.py              publikacja i porównanie
    py narzedzia/opublikuj.py --sprawdz    samo porównanie

Uruchamiać po commicie, bo na dole programu widać tytuł ostatniego commita. Serwera użytkownika skrypt nie rusza.
Kod wyjścia: 0, gdy na porcie 8080 jest ta sama wersja, 1 w przeciwnym razie.
"""
import hashlib
import os
import sys
import urllib.error
import urllib.request
from wspolne import PROJEKT, opublikuj

ADRES = 'http://localhost:8080/'
WYNIK = 'KSweb/publish-debug'
PLIK = '_framework/KsztalcenieSluchu.Core.wasm'


def porownaj(folder):
    with open(os.path.join(folder, WYNIK, 'wwwroot', PLIK), 'rb') as plik:
        nowy = hashlib.sha256(plik.read()).hexdigest()
    try:
        with urllib.request.urlopen(ADRES + PLIK, timeout=20) as odpowiedz:
            widoczny = hashlib.sha256(odpowiedz.read()).hexdigest()
    except (urllib.error.URLError, OSError) as blad:
        print(f'Port 8080 nie odpowiada ({blad}). Wersja jest gotowa, ale użytkownik musi włączyć F5.')
        return False
    print('Na porcie 8080 jest nowa wersja.' if nowy == widoczny else 'Na porcie 8080 jest INNA wersja: serwer pokazuje inny folder.')
    return nowy == widoczny


def main():
    # Ze ścieżką z małym „c:” następne F5 budowałoby wszystko od nowa
    folder = PROJEKT[:1].upper() + PROJEKT[1:]
    if '--sprawdz' not in sys.argv:
        bledy = opublikuj('KSweb/KSweb.csproj', WYNIK, folder, jak_f5=True)
        if bledy:
            sys.exit('NIE BUDUJE SIĘ\n' + bledy)
    sys.exit(0 if porownaj(folder) else 1)


if __name__ == '__main__':
    main()
