"""Szukanie i pobieranie nagrań na wolnych licencjach: Wikimedia Commons i archive.org. Tylko biblioteka standardowa.

    szukaj_nagran.py commons "hurdy gurdy" "bagpipes"          nagrania z podanymi słowami: czas, licencja, rok, autor
    szukaj_nagran.py kategoria "Bagpipe sounds" ...            pliki z kategorii; pewniejsze niż wyszukiwarka
    szukaj_nagran.py opis "Plik.ogg" ...                       pełny opis, autor, źródło i licencja
    szukaj_nagran.py archiwum "chopin AND mediatype:audio"     zbiory w archive.org
    szukaj_nagran.py pliki MusopenCollectionAsFlac [fragment]  pliki jednego zbioru z archive.org
    szukaj_nagran.py pobierz FOLDER "Plik.ogg" https://...     każdy plik do osobnego nowego folderu w podanym folderze

Pobieranie uruchamiać w tle: Commons przyjmuje jeden plik co 90 sekund, a po błędzie 429 trzeba czekać 10 minut.
Pobrane pliki są niesprawdzone, więc trzymać je poza repozytorium. Licencję zawsze przeczytać na stronie nagrania.
"""
import json
import os
import re
import sys
import time
import urllib.error
import urllib.parse
import urllib.request

for wyjscie in (sys.stdout, sys.stderr):
    if hasattr(wyjscie, 'reconfigure'):
        wyjscie.reconfigure(encoding='utf-8')

# Nazwa ogólna: do obcych serwisów nie trafia nic o użytkowniku ani o projekcie
NAGLOWEK = {'User-Agent': 'music-lesson-sample-search/1.0'}
COMMONS = 'https://commons.wikimedia.org/w/api.php'
OPIS = 'LicenseShortName|DateTimeOriginal|Artist|ImageDescription|Credit|LicenseUrl'


def pobierz_adres(adres, czekaj=60):
    with urllib.request.urlopen(urllib.request.Request(adres, headers=NAGLOWEK), timeout=czekaj) as odpowiedz:
        return odpowiedz.read()


def zapytaj(**parametry):
    """Odpowiedź Commons. Przeciążona wyszukiwarka oddaje błąd albo pustkę, więc próbuje się kilka razy."""
    adres = COMMONS + '?' + urllib.parse.urlencode(dict(parametry, format='json'))
    for proba in range(6):
        try:
            odpowiedz = json.loads(pobierz_adres(adres))
            if odpowiedz and 'error' not in odpowiedz:
                return odpowiedz
        except urllib.error.HTTPError as blad:
            if blad.code != 429:
                raise
        time.sleep(10 + 10 * proba)
    sys.exit('Commons nie odpowiada. Spróbować później albo użyć polecenia „kategoria”.')


def wypisz(strony, pelny=False):
    for strona in strony:
        plik = (strona.get('imageinfo') or [None])[0]
        nazwa = strona['title'].split(':', 1)[-1]
        # „LL-” to wymowa słów z Lingua Libre
        if not plik or nazwa.startswith('LL-'):
            continue

        def pole(klucz, ile):
            return re.sub(r'\s+', ' ', re.sub('<.*?>', ' ', plik['extmetadata'].get(klucz, {}).get('value', ''))).strip()[:ile]

        print(f"{nazwa} | {plik.get('duration', 0):.0f} s | {pole('LicenseShortName', 40)} | {pole('DateTimeOriginal', 30)} | {pole('Artist', 60)}", flush=True)
        if pelny:
            print(f"    opis: {pole('ImageDescription', 400)}\n    źródło: {pole('Credit', 250)}\n    licencja: {pole('LicenseUrl', 120)}"
                  f"\n    strona: https://commons.wikimedia.org/wiki/File:{urllib.parse.quote(nazwa.replace(' ', '_'), safe='_()!,.-')}\n    plik: {plik['url']}", flush=True)


def opisz(nazwy, pelny):
    for start in range(0, len(nazwy), 20):
        odpowiedz = zapytaj(action='query', titles='|'.join('File:' + nazwa for nazwa in nazwy[start:start + 20]), prop='imageinfo',
                            iiprop='url|size|extmetadata', iiextmetadatafilter=OPIS)
        wypisz(odpowiedz['query']['pages'].values(), pelny)


def commons(zapytania):
    for numer, zapytanie in enumerate(zapytania):
        if numer:
            time.sleep(12)
        print('##', zapytanie, flush=True)
        odpowiedz = zapytaj(action='query', generator='search', gsrsearch=zapytanie + ' filetype:audio', gsrnamespace=6, gsrlimit=30,
                            prop='imageinfo', iiprop='url|size|extmetadata', iiextmetadatafilter=OPIS)
        wypisz(((odpowiedz.get('query') or {}).get('pages') or {}).values())


def kategoria(nazwy):
    for nazwa in nazwy:
        parametry, pliki, podkategorie = dict(action='query', list='categorymembers', cmtitle='Category:' + nazwa, cmlimit=500), [], []
        while True:
            odpowiedz = zapytaj(**parametry)
            for strona in odpowiedz['query']['categorymembers']:
                (podkategorie if strona['ns'] == 14 else pliki).append(strona['title'].split(':', 1)[-1])
            if 'continue' not in odpowiedz:
                break
            parametry['cmcontinue'] = odpowiedz['continue']['cmcontinue']
            time.sleep(1)
        print(f'## {nazwa}: plików {len(pliki)}')
        for podkategoria in podkategorie:
            print('  kategoria:', podkategoria)
        dzwieki = [plik for plik in pliki if re.search(r'\.(ogg|oga|flac|wav|mp3|opus)$', plik, re.I)]
        if len(dzwieki) <= 100:
            opisz(dzwieki, pelny=False)
        else:
            print('\n'.join(dzwieki))


def archiwum(zapytania):
    for zapytanie in zapytania:
        print('##', zapytanie, flush=True)
        pola = [('fl[]', pole) for pole in ('identifier', 'title', 'creator', 'licenseurl', 'date')]
        adres = 'https://archive.org/advancedsearch.php?' + urllib.parse.urlencode([('q', zapytanie), *pola, ('rows', 40), ('output', 'json')])
        for zbior in json.loads(pobierz_adres(adres))['response']['docs']:
            print(' | '.join(str(zbior.get(pole, '–'))[:90] for pole in ('identifier', 'title', 'creator', 'licenseurl', 'date')), flush=True)
        time.sleep(2)


def pliki(zbior, fragment=''):
    dane = json.loads(pobierz_adres('https://archive.org/metadata/' + urllib.parse.quote(zbior)))
    print(zbior, '| licencja:', dane.get('metadata', {}).get('licenseurl', 'brak, przeczytać opis'))
    for plik in dane.get('files', []):
        if re.search(r'\.(ogg|flac|wav|mp3)$', plik['name'], re.I) and fragment.lower() in plik['name'].lower():
            print(f"https://archive.org/download/{urllib.parse.quote(zbior + '/' + plik['name'])} | {plik.get('length', '?')} s | {int(plik.get('size', 0)) // 1000} kB")


def pobierz(folder, zrodla):
    kolejka, bledy = list(enumerate(zrodla, 1)), 0
    while kolejka:
        numer, zrodlo = kolejka[0]
        cel = os.path.join(folder, str(numer))
        os.makedirs(cel, exist_ok=True)
        if os.listdir(cel):
            print(f'{numer}: już pobrany', flush=True)
            kolejka.pop(0)
            continue
        try:
            adres = zrodlo
            if not zrodlo.startswith('https://'):
                strona = next(iter(zapytaj(action='query', titles='File:' + zrodlo, prop='imageinfo', iiprop='url')['query']['pages'].values()))
                if 'imageinfo' not in strona:
                    print(f'{numer}: NIE MA takiego pliku: {zrodlo}', flush=True)
                    kolejka.pop(0)
                    continue
                adres = strona['imageinfo'][0]['url']
            tresc = pobierz_adres(adres, 300)
            with open(os.path.join(cel, 'plik' + os.path.splitext(urllib.parse.urlparse(adres).path)[1]), 'wb') as plik:
                plik.write(tresc)
            print(f"{time.strftime('%H:%M')} {numer}: {zrodlo}, {len(tresc) // 1000} kB", flush=True)
            kolejka.pop(0)
            if kolejka:
                time.sleep(90)
        except OSError as blad:
            bledy += 1
            print(f"{time.strftime('%H:%M')} {numer}: {blad}", flush=True)
            if bledy > 12:
                sys.exit(f'Za dużo błędów. Zostało: {[zrodlo for _, zrodlo in kolejka]}')
            time.sleep(600)
    print('KONIEC POBIERANIA')


if __name__ == '__main__':
    polecenie, *reszta = sys.argv[1:] or ['']
    if polecenie == 'commons' and reszta:
        commons(reszta)
    elif polecenie == 'kategoria' and reszta:
        kategoria(reszta)
    elif polecenie == 'opis' and reszta:
        opisz(reszta, pelny=True)
    elif polecenie == 'archiwum' and reszta:
        archiwum(reszta)
    elif polecenie == 'pliki' and len(reszta) in (1, 2):
        pliki(*reszta)
    elif polecenie == 'pobierz' and len(reszta) > 1:
        pobierz(reszta[0], reszta[1:])
    else:
        sys.exit(__doc__)
