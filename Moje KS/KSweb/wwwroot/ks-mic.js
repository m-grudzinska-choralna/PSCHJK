// Śpiewanie z mikrofonem: gra odliczanie i puls, a potem podaje, jak wysoko uczeń śpiewał w każdej chwili.
// Dźwięk z mikrofonu zostaje w pamięci tylko na czas obliczeń. Nigdzie nie jest zapisywany ani wysyłany.
(function () {
	// Tyle wystarcza do głosu, a obliczenia trwają krótko
	const analysisRate = 12000;
	const windowSeconds = 0.05;
	const stepSeconds = 0.02;

	// Od niskiego głosu męskiego do najwyższych dźwięków dziecięcych
	const lowest = 80;
	const highest = 1100;

	// Pomiar jest pewny, gdy kolejne okresy są do siebie podobne
	const unlikeness = 0.2;

	const processor = `registerProcessor("ks-mic", class extends AudioWorkletProcessor {
		process(inputs) {
			const input = inputs[0][0];
			if (input) this.port.postMessage({ frame: currentFrame, samples: input.slice() });
			return true;
		}
	});`;

	let context = null;
	let isReady = false;
	let cancel = null;

	// Uczeń może przerwać, zanim przeglądarka zapyta go o zgodę
	let attempt = 0;

	function isAvailable() {
		return !!(globalThis.AudioWorkletNode && navigator.mediaDevices && navigator.mediaDevices.getUserMedia);
	}

	function prepare() {
		context = context || new AudioContext({ latencyHint: "interactive" });
		context.resume().catch(() => { });
	}

	function stop() {
		attempt++;
		if (cancel) {
			cancel();
		}
	}

	function fail(error) {
		const isRefused = error && (error.name === "NotAllowedError" || error.name === "SecurityError");
		const isMissing = error && (error.name === "NotFoundError" || error.name === "OverconstrainedError");
		return isRefused ? "refused" : isMissing ? "missing" : "failed";
	}

	// Zwraca po jednym w wierszu: sekundy od początku dźwięku, wysokość jako numer MIDI z ułamkiem i głośność.
	// Bez pomiarów zwraca „refused”, „missing” albo „failed”.
	async function record(bytes, seconds) {
		stop();
		const current = attempt;
		let stream = null;
		try {
			prepare();
			const data = new Uint8Array(bytes).buffer;

			// Ulepszanie mowy zmieniałoby wysokość i wycinało długie dźwięki
			stream = await navigator.mediaDevices.getUserMedia({
				audio: { echoCancellation: false, noiseSuppression: false, autoGainControl: false, channelCount: 1 }
			});
			if (!isReady) {
				const url = URL.createObjectURL(new Blob([processor], { type: "text/javascript" }));
				await context.audioWorklet.addModule(url);
				URL.revokeObjectURL(url);
				isReady = true;
			}

			await context.resume();
			const sound = await context.decodeAudioData(data);
			if (current !== attempt) {
				return null;
			}

			const heard = await play(sound, seconds, stream);
			return heard ? analyse(heard.samples, heard.start, context.sampleRate) : null;
		} catch (error) {
			console.warn("Nie udało się włączyć mikrofonu:", error);
			return fail(error);
		} finally {
			// Bez tego przeglądarka cały czas pokazywałaby, że mikrofon jest włączony
			if (stream) {
				stream.getTracks().forEach(track => track.stop());
			}
		}
	}

	function play(sound, seconds, stream) {
		return new Promise(resolve => {
			const blocks = [];
			const voice = context.createMediaStreamSource(stream);
			const recorder = new AudioWorkletNode(context, "ks-mic", { numberOfInputs: 1, numberOfOutputs: 0, channelCount: 1, channelCountMode: "explicit" });
			const source = context.createBufferSource();
			source.buffer = sound;
			source.connect(context.destination);
			const start = context.currentTime + 0.1;
			recorder.port.onmessage = message => blocks.push(message.data);
			voice.connect(recorder);

			function finish(isComplete) {
				cancel = null;
				clearTimeout(timer);
				recorder.port.onmessage = null;
				voice.disconnect();
				source.stop();
				source.disconnect();
				resolve(isComplete ? join(blocks, start) : null);
			}

			source.start(start);
			const delay = (context.outputLatency || 0) + 0.1;
			const timer = setTimeout(() => finish(true), (seconds + 0.1 + delay) * 1000);
			cancel = () => finish(false);
		});
	}

	function join(blocks, start) {
		const first = blocks.length ? blocks[0].frame : 0;
		const last = blocks.length ? blocks[blocks.length - 1] : null;
		const samples = new Float32Array(last ? last.frame - first + last.samples.length : 0);
		for (const block of blocks) {
			samples.set(block.samples, block.frame - first);
		}

		// To, co słychać z głośnika, wychodzi z niego trochę później, a uczeń śpiewa do tego, co słyszy
		return { samples: samples, start: start + (context.outputLatency || context.baseLatency || 0) - first / context.sampleRate };
	}

	// Mniej próbek: średnia sąsiednich usuwa to, co jest za wysokie na głos
	function reduce(samples, rate) {
		const factor = Math.max(1, Math.floor(rate / analysisRate));
		const result = new Float32Array(Math.floor(samples.length / factor));
		for (let index = 0; index < result.length; index++) {
			let sum = 0;
			for (let offset = 0; offset < factor; offset++) {
				sum += samples[index * factor + offset];
			}

			result[index] = sum / factor;
		}

		return { samples: result, rate: rate / factor };
	}

	function analyse(samples, start, sampleRate) {
		const { samples: voice, rate } = reduce(samples, sampleRate);
		const size = Math.round(windowSeconds * rate);
		const longest = Math.ceil(rate / lowest);
		const step = Math.round(stepSeconds * rate);
		const lines = [];
		for (let from = 0; from + size + longest <= voice.length; from += step) {
			const time = (from + (size + longest) / 2) / rate - start;
			const found = findPitch(voice, from, size, longest, rate);
			if (time >= 0 && found) {
				lines.push(time.toFixed(3) + " " + found.pitch.toFixed(2) + " " + found.loudness.toFixed(4));
			}
		}

		return lines.join("\n");
	}

	// Metoda YIN: szuka najkrótszego przesunięcia, po którym dźwięk jest prawie taki sam
	function findPitch(voice, from, size, longest, rate) {
		const shortest = Math.floor(rate / highest);
		let energy = 0;
		for (let index = 0; index < size; index++) {
			energy += voice[from + index] * voice[from + index];
		}

		const loudness = Math.sqrt(energy / size);
		if (loudness < 0.002) {
			return null;
		}

		const unlike = [1];
		let sum = 0;
		for (let lag = 1; lag <= longest; lag++) {
			let difference = 0;
			for (let index = 0; index < size; index++) {
				const change = voice[from + index] - voice[from + index + lag];
				difference += change * change;
			}

			sum += difference;
			unlike[lag] = sum > 0 ? difference * lag / sum : 1;

			// Pierwszy wyraźny dołek to jeden okres. Dalej nie trzeba już liczyć
			const [before, here, after] = [unlike[lag - 2], unlike[lag - 1], unlike[lag]];
			if (lag > shortest && here < unlikeness && here <= before && here < after) {
				// Okres rzadko jest całkowitą liczbą próbek, a u dzieci jedna próbka to już ponad pół tonu
				const exact = lag - 1 + (before - after) / (2 * (before + after - 2 * here));
				return { pitch: 69 + 12 * Math.log2(rate / exact / 440), loudness: loudness };
			}
		}

		return null;
	}

	globalThis.KsMic = { isAvailable: isAvailable, prepare: prepare, record: record, stop: stop, analyse: analyse };
})();
