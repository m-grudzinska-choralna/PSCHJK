"""Chrome bez okna, sterowany przez DevTools Protocol. Tylko biblioteka standardowa."""
import base64, json, os, shutil, socket, struct, subprocess, sys, threading, time, urllib.request
from wspolne import w_roboczym

CHROME = os.environ.get('KS_CHROME', r'C:/Program Files/Google/Chrome/Application/chrome.exe')


class Browser:
    closing = False

    def __init__(self, port, width=1400, height=900, args=()):
        self.port = port
        self.folder = w_roboczym('profile', f'chrome-{port}')
        shutil.rmtree(self.folder, ignore_errors=True)
        os.makedirs(self.folder, exist_ok=True)
        self.process = subprocess.Popen([CHROME, '--headless=new', f'--remote-debugging-port={port}', f'--user-data-dir={self.folder}',
            f'--window-size={width},{height}', '--no-first-run', '--no-default-browser-check', '--disable-extensions',
            '--autoplay-policy=no-user-gesture-required', '--mute-audio', *args, 'about:blank'],
            stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        for _ in range(100):
            try:
                pages = json.load(urllib.request.urlopen(f'http://127.0.0.1:{port}/json', timeout=2))
                page = next(p for p in pages if p['type'] == 'page')
                break
            except Exception:
                time.sleep(0.2)
        else:
            raise RuntimeError('Chrome nie odpowiada')
        self.console = []
        self.events = {}
        self.answers = {}
        self.next = 0
        self.lock = threading.Lock()
        self.connect(page['webSocketDebuggerUrl'])
        self.thread = threading.Thread(target=self.read, daemon=True)
        self.thread.start()
        self.send('Runtime.enable'); self.send('Page.enable'); self.send('Log.enable')

    def connect(self, url):
        _, rest = url.split('://', 1)
        host, path = rest.split('/', 1)
        name, port = host.split(':')
        self.socket = socket.create_connection((name, int(port)))
        key = base64.b64encode(os.urandom(16)).decode()
        self.socket.sendall((f'GET /{path} HTTP/1.1\r\nHost: {host}\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n'
                             f'Sec-WebSocket-Key: {key}\r\nSec-WebSocket-Version: 13\r\n\r\n').encode())
        self.buffer = b''
        while b'\r\n\r\n' not in self.buffer:
            self.buffer += self.socket.recv(4096)
        self.buffer = self.buffer.split(b'\r\n\r\n', 1)[1]

    def take(self, count):
        while len(self.buffer) < count:
            data = self.socket.recv(1 << 20)
            if not data:
                raise ConnectionError
            self.buffer += data
        result, self.buffer = self.buffer[:count], self.buffer[count:]
        return result

    def read(self):
        message = b''
        try:
            while True:
                first, second = self.take(2)
                length = second & 127
                if length == 126: length = struct.unpack('>H', self.take(2))[0]
                elif length == 127: length = struct.unpack('>Q', self.take(8))[0]
                message += self.take(length)
                if first & 128:
                    if first & 15 in (0, 1):
                        try: self.handle(json.loads(message))
                        except Exception as error: print('BŁĄD ODBIORU', repr(error), message[:300], file=sys.stderr, flush=True)
                    message = b''
        except Exception as error:
            if not self.closing:
                print('KONIEC ODBIORU', repr(error), file=sys.stderr, flush=True)

    def handle(self, message):
        if 'id' in message:
            self.answers[message['id']] = message
        elif message['method'] == 'Runtime.consoleAPICalled':
            self.console.append(' '.join(str(a.get('value', a.get('description', ''))) for a in message['params']['args']))
        elif message['method'] == 'Runtime.exceptionThrown':
            d = message['params']['exceptionDetails']
            self.console.append('WYJĄTEK JS: ' + d.get('exception', {}).get('description', d.get('text', '')))
        elif message['method'] == 'Log.entryAdded':
            self.console.append('LOG: ' + message['params']['entry']['text'] + ' ' + message['params']['entry'].get('url', ''))
        else:
            self.events[message['method']] = message['params']

    def send(self, method, timeout=120, **params):
        with self.lock:
            self.next += 1
            number = self.next
            data = json.dumps({'id': number, 'method': method, 'params': params}).encode()
            header = bytes([0x81])
            if len(data) < 126: header += bytes([0x80 | len(data)])
            elif len(data) < 65536: header += bytes([0x80 | 126]) + struct.pack('>H', len(data))
            else: header += bytes([0x80 | 127]) + struct.pack('>Q', len(data))
            mask = os.urandom(4)
            self.socket.sendall(header + mask + bytes(b ^ mask[i % 4] for i, b in enumerate(data)))
        end = time.time() + timeout
        while time.time() < end:
            if number in self.answers:
                answer = self.answers.pop(number)
                if 'error' in answer: raise RuntimeError(f"{method}: {answer['error']}")
                return answer['result']
            time.sleep(0.005)
        raise TimeoutError(method)

    def open(self, url): self.send('Page.navigate', url=url)

    def evaluate(self, code):
        result = self.send('Runtime.evaluate', expression=code, returnByValue=True, awaitPromise=True)
        return result['result'].get('value')

    def wait_console(self, text, timeout=60):
        end = time.time() + timeout
        while time.time() < end:
            if any(text in line for line in self.console): return True
            time.sleep(0.1)
        return False

    def screenshot(self, path, clip=None):
        params = {'format': 'png'}
        if clip: params['clip'] = dict(x=clip[0], y=clip[1], width=clip[2], height=clip[3], scale=clip[4] if len(clip) > 4 else 1)
        open(path, 'wb').write(base64.b64decode(self.send('Page.captureScreenshot', **params)['data']))

    def size(self, width, height, scale=1):
        self.send('Emulation.setDeviceMetricsOverride', width=width, height=height, deviceScaleFactor=scale, mobile=False)

    def click(self, x, y):
        self.send('Input.dispatchMouseEvent', type='mouseMoved', x=x, y=y)
        self.send('Input.dispatchMouseEvent', type='mousePressed', x=x, y=y, button='left', clickCount=1)
        self.send('Input.dispatchMouseEvent', type='mouseReleased', x=x, y=y, button='left', clickCount=1)

    def move(self, x, y): self.send('Input.dispatchMouseEvent', type='mouseMoved', x=x, y=y)

    def wheel(self, x, y, delta): self.send('Input.dispatchMouseEvent', type='mouseWheel', x=x, y=y, deltaX=0, deltaY=delta)

    def key(self, key, code=None, number=0, text=None):
        base = dict(key=key, code=code or key, windowsVirtualKeyCode=number)
        self.send('Input.dispatchKeyEvent', type='keyDown', **base, **({'text': text} if text else {}))
        self.send('Input.dispatchKeyEvent', type='keyUp', **base)

    def close(self):
        self.closing = True
        try: self.send('Browser.close', timeout=5)
        except Exception: pass
        try: self.process.wait(10)
        except Exception: self.process.kill()
        shutil.rmtree(self.folder, ignore_errors=True)
