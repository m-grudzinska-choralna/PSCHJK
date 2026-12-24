// Odtwarzanie wygenerowanego WAV (bajty z C#) w przeglądarce.
// Zwykły skrypt (nie moduł), udostępnia funkcje globalnie jako KsSound.playWav i KsSound.stop.
// Każda nowa nuta zatrzymuje poprzednią.
(function () {
	let current = null;

	function stop() {
		if (current) {
			current.pause();
			URL.revokeObjectURL(current.src);
			current = null;
		}
	}

	function playWav(bytes) {
		stop();

		const url = URL.createObjectURL(new Blob([bytes], { type: "audio/wav" }));
		const audio = new Audio(url);
		current = audio;
		audio.play().catch(error => {
			// Przeglądarka blokuje dźwięk, dopóki użytkownik nie kliknie na stronie.
			console.warn("Nie udało się odtworzyć dźwięku:", error);
		});
	}

	globalThis.KsSound = { playWav: playWav, stop: stop };
})();
