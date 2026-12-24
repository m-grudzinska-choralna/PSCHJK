# Buduje KSweb w wersji Release i sprawdza, czy wynik nadaje się do wgrania na Cloudflare.
# Niczego nie wysyła: na koniec otwiera folder, który trzeba wgrać ręcznie.
param(
	[switch] $NoOpen
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8

$limit = 25MB
$project = Join-Path $PSScriptRoot '..\KSweb\KSweb.csproj'
$publish = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\KSweb\publish'))
$www = Join-Path $publish 'wwwroot'

# Stare pliki nie mogą zostać w nowej publikacji.
if (Test-Path -LiteralPath $publish) {
	Remove-Item -LiteralPath $publish -Recurse -Force
}

Write-Host 'Buduję wersję Release...'
& dotnet publish $project -c Release -o $publish -nologo '-clp:ErrorsOnly;NoSummary'
if ($LASTEXITCODE -ne 0) {
	Write-Host 'BŁĄD: budowanie się nie udało. Nie wgrywaj niczego.' -ForegroundColor Red
	exit 1
}

if (-not (Test-Path -LiteralPath (Join-Path $www 'index.html'))) {
	Write-Host "BŁĄD: brak index.html w $www" -ForegroundColor Red
	exit 1
}

$files = @(Get-ChildItem -LiteralPath $www -Recurse -File -Force)
$tooBig = @($files | Where-Object { $_.Length -gt $limit })
if ($tooBig.Count -gt 0) {
	Write-Host 'BŁĄD: te pliki przekraczają limit Cloudflare (25 MiB na plik):' -ForegroundColor Red
	foreach ($file in $tooBig) {
		Write-Host ('  {0:N1} MiB  {1}' -f ($file.Length / 1MB), $file.FullName) -ForegroundColor Red
	}
	exit 1
}

$total = ($files | Measure-Object -Property Length -Sum).Sum
$largest = $files | Sort-Object -Property Length -Descending | Select-Object -First 1
Write-Host ('Gotowe. Plików: {0}, razem {1:N1} MiB, największy {2:N1} MiB ({3}).' -f $files.Count, ($total / 1MB), ($largest.Length / 1MB), $largest.Name) -ForegroundColor Green
Write-Host 'Na Cloudflare wgraj ten folder:'
Write-Host "  $www"

if (-not $NoOpen) {
	Start-Process -FilePath explorer.exe -ArgumentList "`"$www`""
}
