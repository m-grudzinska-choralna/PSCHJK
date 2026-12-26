// Wystukiwanie rytmu: gra dźwięk i zapisuje, w której jego chwili uczeń uderzył klawisz, myszkę albo ekran.
// Czas mierzy przeglądarka, a nie C#, bo program dostaje zdarzenia z różnym opóźnieniem.
(function () {
	// Tych klawiszy nie da się wystukiwać: sterują programem i przeglądarką
	const ignored = /^(Escape|Tab|Enter|NumpadEnter|Shift|Control|Alt|Meta|CapsLock|F\d|Audio|Volume)/;

	let context = null;
	let cancel = null;

	// Przeglądarka pozwala włączyć dźwięk tylko zaraz po kliknięciu, więc trzeba to zrobić, zanim program ułoży nagranie.
	function prepare() {
		context = context || new AudioContext({ latencyHint: "interactive" });
		context.resume().catch(() => { });
	}

	// Chwila nagrania, którą było słychać w chwili zdarzenia, w sekundach zegara dźwięku.
	function toAudioTime(timeStamp) {
		const output = context.getOutputTimestamp ? context.getOutputTimestamp() : null;
		if (output && output.performanceTime > 0) {
			return output.contextTime + (timeStamp - output.performanceTime) / 1000;
		}

		const delay = context.outputLatency || context.baseLatency || 0;
		return context.currentTime - delay + (timeStamp - performance.now()) / 1000;
	}

	function stop() {
		if (cancel) {
			cancel();
		}
	}

	// Zwraca uderzenia po jednym w wierszu: sekundy od początku dźwięku, a potem „@” i miejsce od lewej albo kod klawisza.
	// Null oznacza, że dźwięku nie udało się włączyć.
	async function record(bytes, seconds) {
		stop();
		try {
			prepare();
			const data = new Uint8Array(bytes).buffer;
			const isRunning = await Promise.race([
				context.resume().then(() => true), new Promise(resolve => setTimeout(() => resolve(false), 1500))]);
			if (!isRunning) {
				return null;
			}

			const sound = await context.decodeAudioData(data);
			return await play(sound, seconds);
		} catch (error) {
			console.warn("Nie udało się włączyć wystukiwania:", error);
			return null;
		}
	}

	function play(sound, seconds) {
		return new Promise(resolve => {
			const taps = [];
			const source = context.createBufferSource();
			source.buffer = sound;
			source.connect(context.destination);
			const start = context.currentTime + 0.1;

			function add(event, place) {
				const time = toAudioTime(event.timeStamp) - start;
				taps.push(time.toFixed(4) + " " + place);
			}

			function onPointer(event) {
				add(event, "@" + event.clientX.toFixed(1));
			}

			function onKey(event) {
				if (!event.repeat && !event.ctrlKey && !event.altKey && !event.metaKey && !ignored.test(event.code)) {
					add(event, event.code || "Unidentified");
				}
			}

			function finish() {
				cancel = null;
				clearTimeout(timer);
				removeEventListener("pointerdown", onPointer, true);
				removeEventListener("keydown", onKey, true);
				source.stop();
				source.disconnect();
				resolve(taps.join("\n"));
			}

			addEventListener("pointerdown", onPointer, true);
			addEventListener("keydown", onKey, true);
			source.start(start);
			const timer = setTimeout(finish, (seconds + 0.1 + (context.outputLatency || 0)) * 1000);
			cancel = finish;
		});
	}

	globalThis.KsTap = { prepare: prepare, record: record, stop: stop };
})();
