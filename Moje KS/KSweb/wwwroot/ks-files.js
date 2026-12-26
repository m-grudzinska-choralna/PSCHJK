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
		return choose(extensions, (file) => file.text());
	}

	// Nazwa pliku, a w drugim wierszu jego zawartość w Base64.
	function openBytes(extensions) {
		return choose(extensions, (file) => new Promise((resolve, reject) => {
			const reader = new FileReader();
			reader.onload = () => resolve(file.name + "\n" + reader.result.slice(reader.result.indexOf(",") + 1));
			reader.onerror = () => reject(reader.error);
			reader.readAsDataURL(file);
		}));
	}

	function choose(extensions, read) {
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
					read(file).then(resolve, reject);
				}
			});
			input.click();
		});
	}

	globalThis.KsFiles = { save: save, open: open, openBytes: openBytes };
})();
