"""Moje KS w Chrome bez okna, do oglądania i klikania.

    py narzedzia/podglad.py start            buduje program i otwiera go (działa, aż się go zatrzyma; uruchamiać w tle)
    py narzedzia/podglad.py start --bez-budowania
    py narzedzia/podglad.py stop
    py narzedzia/podglad.py arkusz WYNIK KOLUMNY SKALA obraz1 obraz2 ...    kilka obrazów w jednym (wymaga pakietu pillow)

Z innego skryptu (folder narzedzia musi być w sys.path):

    from podglad import Ekran
    e = Ekran(); e.klasa(6); e.klik(349, 143); e.obraz('dyktanda')

Obrazy trafiają do folderu obrazy w folderze roboczym, a konsola strony do konsola.txt.
"""
import base64, json, os, sys, threading, time, urllib.request, zlib
from chrome import Browser
from wspolne import opublikuj, uruchom_serwer, w_roboczym

PORT = 8140
STOP, OBRAZY = w_roboczym('stop-podglad'), w_roboczym('obrazy')
KLAWISZE = {'Enter': (13, '\r'), 'Space': (32, ' '), 'Backspace': (8, None), 'Escape': (27, None), 'Tab': (9, None),
            'ArrowLeft': (37, None), 'ArrowUp': (38, None), 'ArrowRight': (39, None), 'ArrowDown': (40, None)}


class Polaczenie(Browser):
    """Drugie połączenie z Chrome, które otworzyło `start`."""

    def __init__(self, port):
        with urllib.request.urlopen(f'http://127.0.0.1:{port}/json', timeout=5) as odpowiedz:
            strona = next(s for s in json.load(odpowiedz) if s['type'] == 'page')
        self.console, self.events, self.answers, self.next, self.lock = [], {}, {}, 0, threading.Lock()
        self.connect(strona['webSocketDebuggerUrl'])
        self.thread = threading.Thread(target=self.read, daemon=True)
        self.thread.start()
        self.send('Page.enable')


class Ekran:
    def __init__(self, port=PORT):
        self.b = Polaczenie(port + 1000)
        self.rozmiar(1400, 900)

    def nowa(self, sekundy=16, szerokosc=1400, wysokosc=900):
        """Wczytuje stronę od nowa i zamyka okienko powitalne."""
        self.rozmiar(szerokosc, wysokosc)
        self.b.send('Page.navigate', url=self.js('location.href'))
        time.sleep(sekundy)
        self.klik(szerokosc / 2, wysokosc / 2 + 59, 0.6)

    def rozmiar(self, szerokosc, wysokosc):
        self.b.size(szerokosc, wysokosc)
        time.sleep(0.6)

    def klik(self, x, y, czekaj=0.5):
        self.b.click(x, y)
        time.sleep(czekaj)

    def mysz(self, x, y, czekaj=0.3):
        self.b.move(x, y)
        time.sleep(czekaj)

    def kolko(self, x, y, ile, czekaj=0.5):
        self.b.wheel(x, y, ile)
        time.sleep(czekaj)

    def klawisz(self, nazwa, czekaj=0.3):
        """Nazwa z KLAWISZE, cyfra albo litera."""
        if nazwa in KLAWISZE:
            numer, tekst = KLAWISZE[nazwa]
            self.b.key(' ' if nazwa == 'Space' else nazwa, nazwa, numer, tekst)
        else:
            self.b.key(nazwa, f'Digit{nazwa}' if nazwa.isdigit() else f'Key{nazwa.upper()}', ord(nazwa.upper()), nazwa)
        time.sleep(czekaj)

    def obraz(self, nazwa, wycinek=None):
        """Wycinek: (x, y, szerokość, wysokość) albo jeszcze ze skalą."""
        os.makedirs(OBRAZY, exist_ok=True)
        sciezka = os.path.join(OBRAZY, nazwa + '.png')
        self.b.screenshot(sciezka, wycinek)
        return sciezka

    def js(self, kod):
        return self.b.evaluate(kod)

    def klasa(self, numer, szerokosc=1400, wysokosc=900):
        """Wybiera klasę, zapomina inne ustawienia i wczytuje program od nowa."""
        self.zapisz('moje-ks-zakres', {'Selected': str(numer), 'Own': [], 'Topics': {}, 'Options': {}})
        self.nowa(szerokosc=szerokosc, wysokosc=wysokosc)

    def zestaw(self, dane, uczen=0):
        """Otwiera link do zestawu dla uczniów, np. {'C': 4, 'T': [{'K': 'Chords', 'N': 2}]}. Pola opisuje LinkData w WorksheetLink.cs."""
        dane = {'V': 1, 'N': 1, 'U': 25, 'L': False, 'P': uczen, **dane}
        pakowanie = zlib.compressobj(9, zlib.DEFLATED, -15)
        kod = base64.urlsafe_b64encode(pakowanie.compress(json.dumps(dane).encode()) + pakowanie.flush()).decode().rstrip('=')
        self.b.send('Page.navigate', url=f"{self.js('location.href.split(`#`)[0]')}#zestaw={kod}K")
        time.sleep(18)
        self.klik(700, 509, 0.6)

    def plik(self, x, y, sciezka, czekaj=1.5):
        """Klika przycisk, który otwiera okno wyboru pliku, i podaje mu plik z dysku."""
        self.b.send('Page.setInterceptFileChooserDialog', enabled=True)
        self.b.events.pop('Page.fileChooserOpened', None)
        self.klik(x, y, 1)
        self.b.send('DOM.setFileInputFiles', files=[os.path.abspath(sciezka)], backendNodeId=self.b.events['Page.fileChooserOpened']['backendNodeId'])
        time.sleep(czekaj)

    def zapisz(self, klucz, dane):
        """Pamięć programu w przeglądarce: moje-ks-zakres, moje-ks-wyniki, moje-ks-powtorki. Program czyta ją przy wczytaniu, więc potem `nowa()`."""
        self.js(f'localStorage.setItem({json.dumps(klucz)}, {json.dumps(json.dumps(dane, ensure_ascii=False))})')

    def odczytaj(self, klucz):
        tekst = self.js(f'localStorage.getItem({json.dumps(klucz)})')
        return json.loads(tekst) if tekst else None


def start(czy_budowac):
    folder = w_roboczym('program')
    if czy_budowac:
        bledy = opublikuj('KSweb/KSweb.csproj', folder)
        if bledy:
            sys.exit('NIE BUDUJE SIĘ\n' + bledy)
    if os.path.exists(STOP):
        os.remove(STOP)
    serwer = uruchom_serwer(os.path.join(folder, 'wwwroot'), PORT)
    przegladarka = Browser(PORT + 1000, 1400, 900)
    try:
        przegladarka.size(1400, 900)
        przegladarka.open(f'http://127.0.0.1:{PORT}/index.html')
        print(f'Działa na porcie {PORT}.', flush=True)
        zapisane = 0
        with open(w_roboczym('konsola.txt'), 'w', encoding='utf-8') as konsola:
            while not os.path.exists(STOP) and przegladarka.process.poll() is None:
                nowe = przegladarka.console[zapisane:]
                zapisane += len(nowe)
                for wiersz in nowe:
                    print(time.strftime('%H:%M:%S'), wiersz, file=konsola, flush=True)
                time.sleep(0.3)
    finally:
        przegladarka.close()
        serwer.shutdown()


def arkusz(wynik, kolumny, skala, *nazwy):
    from PIL import Image, ImageDraw
    obrazy = []
    for nazwa in nazwy:
        obraz = Image.open(os.path.join(OBRAZY, nazwa + '.png')).convert('RGB')
        obrazy.append((nazwa, obraz.resize((round(obraz.width * float(skala)), round(obraz.height * float(skala))), Image.LANCZOS)))
    rzedy = [obrazy[i:i + int(kolumny)] for i in range(0, len(obrazy), int(kolumny))]
    calosc = Image.new('RGB', (max(sum(o.width + 6 for _, o in rzad) for rzad in rzedy), sum(max(o.height for _, o in rzad) + 20 for rzad in rzedy)), '#555555')
    rysunek, y = ImageDraw.Draw(calosc), 0
    for rzad in rzedy:
        x = 0
        for nazwa, obraz in rzad:
            rysunek.text((x + 4, y + 3), nazwa, fill='white')
            calosc.paste(obraz, (x, y + 18))
            x += obraz.width + 6
        y += max(o.height for _, o in rzad) + 20
    sciezka = os.path.join(OBRAZY, wynik + '.png')
    calosc.save(sciezka)
    print(sciezka)


if __name__ == '__main__':
    polecenie = sys.argv[1] if len(sys.argv) > 1 else ''
    if polecenie == 'start':
        start('--bez-budowania' not in sys.argv)
    elif polecenie == 'stop':
        open(STOP, 'w').close()
    elif polecenie == 'arkusz' and len(sys.argv) > 5:
        arkusz(*sys.argv[2:])
    else:
        sys.exit(__doc__)
