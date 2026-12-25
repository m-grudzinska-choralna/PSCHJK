"""Wycinanie krótkich nagrań do KSweb/wwwroot/nagrania. Wymaga pakietów numpy i soundfile, najlepiej w osobnym środowisku (py -m venv).

    nagranie.py widmo PLIK OD DO WYNIK.png [DO_HZ]              wykres dźwięku z sekundami, do znalezienia melodii i fraz; wymaga też pillow
    nagranie.py ciche PLIK [OD DO]                             najcichsze miejsca, czyli granice fraz (sekundy i dB poniżej głośnych miejsc)
    nagranie.py wytnij PLIK OD DO WYNIK.wav [CZĘSTOTLIWOŚĆ]     fragment w formacie programu; 44100, a dla starych płyt 22050

Wynik: jeden kanał, IMA ADPCM, wyrównana głośność, łagodne wejście i wyciszenie. Na końcu wypisuje czas do VoiceRecordings.cs.
Pobrane pliki są niesprawdzone: trzymać je w osobnym folderze poza repozytorium.
"""
import sys

import numpy as np
import soundfile as sf

if hasattr(sys.stdout, 'reconfigure'):
    sys.stdout.reconfigure(encoding='utf-8')


def widmo(plik, od, do, wynik, do_hz=3500.0):
    from PIL import Image, ImageDraw
    szerokosc, wysokosc, naglowek = 1200, 400, 24
    r = sf.info(plik).samplerate
    x, _ = sf.read(plik, start=int(od * r), stop=int(do * r), always_2d=True)
    x = x.mean(1)
    n = 4096 if r > 30000 else 2048
    skok = max(1, (len(x) - n) // szerokosc)
    kolumny = [np.abs(np.fft.rfft(x[i:i + n] * np.hanning(n))) for i in range(0, len(x) - n, skok)][:szerokosc]
    s = 20 * np.log10(np.array(kolumny).T[:int(do_hz * n / r)] + 1e-4)
    # Widać to, co jest najwyżej 55 dB cichsze od najgłośniejszych miejsc
    s = np.clip((s - np.percentile(s, 99.8) + 55) / 55, 0, 1)
    s = s[(np.arange(wysokosc) * len(s) / wysokosc).astype(int)][::-1]
    obraz = Image.new('L', (s.shape[1], wysokosc + naglowek), 0)
    obraz.paste(Image.fromarray((s * 255).astype(np.uint8)), (0, naglowek))
    rysunek, krok = ImageDraw.Draw(obraz), max(1, round((do - od) / 24))
    for sekunda in range(-(-int(od) // krok) * krok, int(do) + 1, krok):
        x0 = (sekunda - od) * r / skok
        if 0 <= x0 < s.shape[1]:
            rysunek.line((x0, naglowek - 8, x0, naglowek + 6), fill=255)
            rysunek.text((x0 + 3, 4), str(sekunda), fill=220)
    obraz.save(wynik)
    print(wynik, f'{od:.1f}–{do:.1f} s, od dołu 0–{do_hz:.0f} Hz')


def ciche(plik, od=0.0, do=None):
    r = sf.info(plik).samplerate
    x, _ = sf.read(plik, start=int(od * r), stop=int(do * r) if do else None, always_2d=True)
    x = x.mean(1)
    widmo, f = np.fft.rfft(x), np.fft.rfftfreq(len(x), 1 / r)
    widmo[(f < 300) | (f > 4000)] = 0
    x = np.fft.irfft(widmo, len(x))
    okno = int(0.05 * r)
    glosnosc = 20 * np.log10(np.sqrt((x[:len(x) // okno * okno].reshape(-1, okno) ** 2).mean(1)) + 1e-6)
    glosnosc = np.convolve(glosnosc, np.ones(3) / 3, 'same')
    gora = np.percentile(glosnosc, 95)
    for i in range(2, len(glosnosc) - 2):
        if glosnosc[i] == glosnosc[max(0, i - 8):i + 9].min() and glosnosc[i] - gora < -8:
            print(f'{od + i * 0.05:.1f} ({glosnosc[i] - gora:.0f})', end='  ')
    print()


def zmien_czestotliwosc(x, z, na):
    if z == na:
        return x
    n, m = len(x), round(len(x) * na / z)
    widmo, nowe = np.fft.rfft(x), np.zeros(m // 2 + 1, complex)
    k = min(len(widmo), m // 2 + 1)
    nowe[:k] = widmo[:k]
    zejscie = np.linspace(0, 1, min(200, k))
    nowe[k - len(zejscie):k] *= np.cos(zejscie * np.pi / 2)
    return np.fft.irfft(nowe, m) * m / n


def wytnij(plik, od, do, wynik, na=44100):
    r, zapas = sf.info(plik).samplerate, 0.5
    x, _ = sf.read(plik, start=max(0, int((od - zapas) * r)), stop=int((do + zapas) * r), dtype='float64', always_2d=True)
    x = x.mean(1)
    x = zmien_czestotliwosc(x - x.mean(), r, na)

    # Bez dudnienia poniżej 50 Hz
    widmo, f = np.fft.rfft(x), np.fft.rfftfreq(len(x), 1 / na)
    x = np.fft.irfft(widmo * np.clip((f - 35) / 20, 0, 1), len(x))
    przed = min(od, zapas)
    x = x[int(przed * na):int((przed + do - od) * na)]

    srednia = np.sqrt((x ** 2).mean())
    y = x * min(0.12 / srednia, 0.89 / abs(x).max())
    if np.sqrt((y ** 2).mean()) < 0.085:
        # Pojedyncze szczyty ściszałyby całość, więc są łagodnie ograniczone
        y = np.tanh(x * 0.1 / srednia / 0.85) * 0.85
    wejscie, wyjscie = int(0.05 * na), int(0.9 * na)
    y[:wejscie] *= np.sin(np.linspace(0, np.pi / 2, wejscie)) ** 2
    y[-wyjscie:] *= np.cos(np.linspace(0, np.pi / 2, wyjscie)) ** 2
    sf.write(wynik, y, na, subtype='IMA_ADPCM')
    z, _ = sf.read(wynik)
    print(f'{wynik}: {len(z) / na:.2f} s, średnia głośność {np.sqrt((z ** 2).mean()):.3f}, szczyt {abs(z).max():.2f}')


if __name__ == '__main__':
    polecenie, *reszta = sys.argv[1:] or ['']
    if polecenie == 'widmo' and len(reszta) in (4, 5):
        widmo(reszta[0], float(reszta[1]), float(reszta[2]), reszta[3], *map(float, reszta[4:]))
    elif polecenie == 'ciche' and len(reszta) in (1, 3):
        ciche(reszta[0], *map(float, reszta[1:]))
    elif polecenie == 'wytnij' and len(reszta) in (4, 5):
        wytnij(reszta[0], float(reszta[1]), float(reszta[2]), reszta[3], *map(int, reszta[4:]))
    else:
        sys.exit(__doc__)
