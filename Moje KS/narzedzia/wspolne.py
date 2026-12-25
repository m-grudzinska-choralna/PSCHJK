"""Wspólne dla narzędzi: foldery, serwer plików i budowanie. Tylko biblioteka standardowa."""
import functools
import http.server
import os
import socketserver
import subprocess
import sys
import tempfile
import threading

PROJEKT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# Logi, obrazy, profile Chrome i kopie programu leżą poza repozytorium
ROBOCZY = os.environ.get('KS_ROBOCZY') or os.path.join(tempfile.gettempdir(), 'moje-ks-narzedzia')
os.makedirs(ROBOCZY, exist_ok=True)

if hasattr(sys.stdout, 'reconfigure'):
    sys.stdout.reconfigure(encoding='utf-8')


def w_roboczym(*czesci):
    return os.path.join(ROBOCZY, *czesci)


class Obsluga(http.server.SimpleHTTPRequestHandler):
    extensions_map = {**http.server.SimpleHTTPRequestHandler.extensions_map,
                      '.wasm': 'application/wasm', '.js': 'text/javascript', '.mjs': 'text/javascript',
                      '.json': 'application/json', '.html': 'text/html; charset=utf-8'}

    def log_message(self, *args):
        pass

    def end_headers(self):
        self.send_header('Cache-Control', 'no-store')
        super().end_headers()


class Serwer(socketserver.ThreadingMixIn, http.server.HTTPServer):
    daemon_threads = True
    # Strona pobiera naraz wiele plików
    request_queue_size = 256


def uruchom_serwer(folder, port):
    serwer = Serwer(('127.0.0.1', port), functools.partial(Obsluga, directory=folder))
    threading.Thread(target=serwer.serve_forever, daemon=True).start()
    return serwer


def opublikuj(projekt, wynik, katalog=PROJEKT, jak_f5=False):
    """Publikuje projekt w wersji Debug. Zwraca pusty napis albo błędy kompilacji."""
    # Bez kompresji jest szybciej, ale zmiana ustawień kazałaby następnemu F5 budować wszystko od nowa
    ustawienia = [] if jak_f5 else ['-p:CompressionEnabled=false']
    praca = subprocess.run(
        ['dotnet', 'publish', projekt, '-c', 'Debug', '-o', wynik, *ustawienia, '-v', 'q', '-nologo'],
        cwd=katalog, capture_output=True, text=True, encoding='utf-8', errors='replace')
    if praca.returncode == 0:
        return ''
    wiersze = (praca.stdout + praca.stderr).splitlines()
    return '\n'.join(dict.fromkeys(wiersz.strip() for wiersz in wiersze if 'error' in wiersz)) or '\n'.join(wiersze[-10:])
