// Zapis postępów ucznia w pamięci przeglądarki (localStorage).
// Przeglądarka może go blokować, np. w trybie prywatnym; wtedy aplikacja działa bez zapisu.
(function () {
	function read(key) {
		try {
			return localStorage.getItem(key);
		} catch (error) {
			console.warn("Nie udało się odczytać postępów:", error);
			return null;
		}
	}

	function write(key, text) {
		try {
			localStorage.setItem(key, text);
			return true;
		} catch (error) {
			console.warn("Nie udało się zapisać postępów:", error);
			return false;
		}
	}

	globalThis.KsStorage = { read: read, write: write };
})();
