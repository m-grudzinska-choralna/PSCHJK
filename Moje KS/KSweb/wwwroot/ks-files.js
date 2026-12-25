// Pliki użytkownika: zapis do folderu pobranych i wczytanie wybranego pliku. Nic nie jest wysyłane z komputera.
(function () {
	const maxSize = 5 * 1024 * 1024;

	function save(name, text) {
		try {
			const type = name.endsWith(".html") ? "text/html" : "application/json";
			const url = URL.createObjectURL(new Blob([text], { type: type }));
			const link = document.createElement("a");
			link.href = url;
			link.download = name;
			document.body.append(link);
			link.click();
			link.remove();

			// Przeglądarka musi zdążyć zacząć pobieranie
			setTimeout(() => URL.revokeObjectURL(url), 10000);
			return true;
		} catch (error) {
			console.warn("Nie udało się zapisać pliku:", error);
			return false;
		}
	}

	// Zwraca treść pliku albo null, gdy użytkownik żadnego nie wybrał.
	function open(extensions) {
		return new Promise((resolve, reject) => {
			const input = document.createElement("input");
			input.type = "file";
			input.accept = extensions;
			input.addEventListener("cancel", () => resolve(null));
			input.addEventListener("change", () => {
				const file = input.files[0];
				if (!file) {
					resolve(null);
				} else if (file.size > maxSize) {
					reject(new Error("Plik jest za duży."));
				} else {
					file.text().then(resolve, reject);
				}
			});
			input.click();
		});
	}

	globalThis.KsFiles = { save: save, open: open };
})();
