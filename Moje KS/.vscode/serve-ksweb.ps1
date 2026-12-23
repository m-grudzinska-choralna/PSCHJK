param(
	[Parameter(Mandatory = $true)]
	[string] $Root,
	[int] $Port = 8080
)

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($Root).TrimEnd('\')

$types = @{
	'.html' = 'text/html; charset=utf-8'
	'.htm'  = 'text/html; charset=utf-8'
	'.js'   = 'text/javascript; charset=utf-8'
	'.mjs'  = 'text/javascript; charset=utf-8'
	'.css'  = 'text/css; charset=utf-8'
	'.json' = 'application/json'
	'.map'  = 'application/json'
	'.wasm' = 'application/wasm'
	'.png'  = 'image/png'
	'.ico'  = 'image/x-icon'
	'.svg'  = 'image/svg+xml'
	'.ttf'  = 'font/ttf'
	'.woff' = 'font/woff'
	'.woff2' = 'font/woff2'
	'.txt'  = 'text/plain; charset=utf-8'
}

$listener = New-Object System.Net.HttpListener
$listener.Prefixes.Add("http://localhost:$Port/")

Write-Output "KSWEB_START serwer z katalogu: $root"
$listener.Start()
Write-Output "KSWEB_READY http://localhost:$Port/"

try {
	while ($listener.IsListening) {
		$context = $listener.GetContext()
		$response = $context.Response
		try {
			$relative = [Uri]::UnescapeDataString($context.Request.Url.AbsolutePath.TrimStart('/'))
			if ([string]::IsNullOrEmpty($relative)) { $relative = 'index.html' }
			$path = [IO.Path]::GetFullPath((Join-Path $root $relative))
			Write-Output ("GET /" + $relative)

			if (-not $path.StartsWith($root, [StringComparison]::OrdinalIgnoreCase) -or
				-not (Test-Path -LiteralPath $path -PathType Leaf)) {
				$response.StatusCode = 404
			}
			else {
				$extension = [IO.Path]::GetExtension($path).ToLowerInvariant()
				if ($types.ContainsKey($extension)) {
					$response.ContentType = $types[$extension]
				}
				else {
					$response.ContentType = 'application/octet-stream'
				}
				$bytes = [IO.File]::ReadAllBytes($path)
				$response.ContentLength64 = $bytes.Length
				$response.OutputStream.Write($bytes, 0, $bytes.Length)
			}
		}
		catch {
			$response.StatusCode = 500
		}
		finally {
			$response.OutputStream.Close()
		}
	}
}
finally {
	$listener.Stop()
}
