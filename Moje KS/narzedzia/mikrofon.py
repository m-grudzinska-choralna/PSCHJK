"""Sztuczny śpiew zamiast mikrofonu w podglądzie: do sprawdzania „Śpiewam do mikrofonu” bez prawdziwego mikrofonu.

    from podglad import Ekran
    from mikrofon import wlacz, spiew
    e = Ekran(); wlacz(e)                             # raz po każdym wczytaniu strony
    koniec = spiew(e, 70, 8, [(60, 1), (62, 0.5), (None, 0.5)], zmiana={1: 2}, oktawa=-12)
    e.klik(596, 831, koniec + 3)                      # „Śpiewam do mikrofonu” i czekanie do końca

Nuty to (numer MIDI albo None dla pauzy, długość w ćwierćnutach), przepisane z ekranu, a drugi argument po tempie to ćwierćnuty
odliczania: dwa takty bez przedtaktu. `zmiana` myli nuty o podanych numerach: o tyle półtonów, a None oznacza ciszę.
"""
import json

SPIEW = r'''
(function () {
	let context = null, output = null;
	// Głos: harmoniczne z dwoma formantami, wibrato, wejście od dołu i szum
	function sing(notes, rate, options) {
		const samples = new Float32Array(Math.ceil((Math.max(0, ...notes.map(note => note.t + note.d)) + 0.5) * rate));
		for (let index = 0; index < samples.length; index++) samples[index] = (Math.random() * 2 - 1) * options.noise;
		for (const note of notes) {
			const from = Math.round(note.t * rate), length = Math.round((note.d - 0.03) * rate);
			for (let index = 0, phase = 0; index < length; index++) {
				const time = index / rate;
				const slide = time < 0.08 ? 1.5 * (1 - time / 0.08) : 0;
				const frequency = 440 * Math.pow(2, (note.k + 0.25 * Math.sin(time * 35) - slide - 69) / 12);
				phase += 2 * Math.PI * frequency / rate;
				let value = 0;
				for (let number = 1; number <= 12 && number * frequency < rate / 2; number++) {
					const tone = number * frequency;
					value += Math.sin(number * phase) * (1 / number + 1.2 * Math.exp(-(((tone - 800) / 250) ** 2)) + 0.6 * Math.exp(-(((tone - 2700) / 400) ** 2)));
				}
				samples[from + index] += value * Math.min(1, time / 0.03, (length - index) / rate / 0.03) * 0.06;
			}
		}
		return samples;
	}
	globalThis.KsFake = { notes: [], error: null, options: null };
	navigator.mediaDevices.getUserMedia = async () => {
		if (KsFake.error) throw new DOMException("", KsFake.error);
		context = new AudioContext();
		await context.resume();
		output = context.createMediaStreamDestination();
		return KsFake.stream = output.stream;
	};
	const start = KsMic.originalStart = KsMic.originalStart || AudioBufferSourceNode.prototype.start;
	AudioBufferSourceNode.prototype.start = function (when, ...rest) {
		if (output && this.context !== context && this.buffer.duration > 3) {
			const at = context.currentTime + when - this.context.currentTime;
			const samples = sing(KsFake.notes, context.sampleRate, KsFake.options);
			const voice = context.createBufferSource();
			voice.buffer = context.createBuffer(1, samples.length, context.sampleRate);
			voice.buffer.copyToChannel(samples, 0);
			voice.connect(output);
			start.call(voice, at + KsFake.options.delay);
			// Puls z głośnika też trafia do mikrofonu
			const pulse = context.createBufferSource(), volume = context.createGain();
			pulse.buffer = this.buffer;
			volume.gain.value = KsFake.options.pulse;
			pulse.connect(volume).connect(output);
			start.call(pulse, at + 0.05);
		}
		return start.call(this, when, ...rest);
	};
	return true;
})()'''


def wlacz(ekran, blad=None):
    """`blad` to nazwa błędu przeglądarki: NotAllowedError (brak zgody) albo NotFoundError (brak mikrofonu)."""
    ekran.js(SPIEW)
    ekran.js(f'KsFake.error = {json.dumps(blad)}')


def spiew(ekran, tempo, odliczanie, melodia, zmiana=None, oktawa=0, opoznienie=0.15, puls=0.1, szum=0.003):
    """Przygotowuje śpiew i zwraca, po ilu sekundach od początku odliczania się skończy."""
    cwierc, czas, nuty, numer = 60 / tempo, odliczanie, [], 0
    for wysokosc, dlugosc in melodia:
        if wysokosc is not None:
            roznica = (zmiana or {}).get(numer, 0)
            if roznica is not None:
                nuty.append(dict(t=czas * cwierc, d=dlugosc * cwierc, k=wysokosc + oktawa + roznica))
            numer += 1
        czas += dlugosc
    ekran.js(f'KsFake.notes = {json.dumps(nuty)}; KsFake.options = {json.dumps(dict(delay=opoznienie, pulse=puls, noise=szum))}; true')
    return czas * cwierc
