// Odtwarzanie wygenerowanego WAV (bajty z C#) w przeglądarce.
// Zwykły skrypt (nie moduł), udostępnia funkcję globalnie jako KsSound.playWav.
// Każda nowa nuta zatrzymuje poprzednią.
(function () {
	let current = null;

	function playWav(bytes) {
		if (current) {
			current.pause();
			URL.revokeObjectURL(current.src);
		}

		const url = URL.createObjectURL(new Blob([bytes], { type: "audio/wav" }));
		const audio = new Audio(url);
		current = audio;
		audio.play().catch(error => {
			// Przeglądarka blokuje dźwięk, dopóki użytkownik nie kliknie na stronie.
			console.warn("Nie udało się odtworzyć dźwięku:", error);
		});
	}

	globalThis.KsSound = { playWav: playWav };
})();
