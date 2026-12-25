"""Spis brzmień w banku soundfont/GeneralUser-GS.sf2: bank, numer programu General MIDI (od 0) i nazwa.

    py narzedzia/bank.py              wszystkie
    py narzedzia/bank.py dulcimer     z podanym fragmentem w nazwie

Numery z banku 0 wpisuje się w Core/Models/SampledInstruments.cs, w ProgramOf.
"""
import os
import struct
import sys
from wspolne import PROJEKT


def brzmienia():
    with open(os.path.join(PROJEKT, 'soundfont', 'GeneralUser-GS.sf2'), 'rb') as plik:
        dane = plik.read()
    miejsce = dane.find(b'phdr')
    rozmiar = struct.unpack('<I', dane[miejsce + 4:miejsce + 8])[0]
    blok = dane[miejsce + 8:miejsce + 8 + rozmiar]
    # Ostatni wpis tylko zamyka spis
    for start in range(0, rozmiar - 38, 38):
        nazwa = blok[start:start + 20].split(b'\0')[0].decode('latin-1').strip()
        program, bank = struct.unpack('<HH', blok[start + 20:start + 24])
        yield bank, program, nazwa


if __name__ == '__main__':
    fragment = ' '.join(sys.argv[1:]).lower()
    for bank, program, nazwa in sorted(brzmienia()):
        if fragment in nazwa.lower():
            print(f'{bank:3} {program:3}  {nazwa}')
