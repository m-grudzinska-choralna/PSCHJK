param(
	[Parameter(Mandatory = $true)]
	[string] $Root,
	[int] $Port = 8080,
	[switch] $Restart,
	[switch] $Child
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

$scriptPath = [IO.Path]::GetFullPath($PSCommandPath)
$scriptPattern = [regex]::Escape($scriptPath).Replace('\\', '[\\/]')
$scriptArgument = '(?i)(?:^|\s)-(?:file|f)\s+["'']?' + $scriptPattern + '["'']?(?:\s|$)'
$portArgument = '(?i)(?:^|\s)-Port\s+["'']?' + $Port + '["'']?(?:\s|$)'
if (-not $Child) {
	$previousServers = Get-CimInstance -ClassName Win32_Process -Filter "Name = 'powershell.exe' OR Name = 'pwsh.exe'" |
		Where-Object {
			$_.ProcessId -ne $PID -and
			$_.CommandLine -and
			$_.CommandLine -match $scriptArgument -and
			$_.CommandLine -match $portArgument
		}

	foreach ($previousServer in $previousServers) {
		Write-Output "KSWEB_STOP poprzedni serwer (PID $($previousServer.ProcessId))"
		Stop-Process -Id $previousServer.ProcessId -Force
		Wait-Process -Id $previousServer.ProcessId -Timeout 5 -ErrorAction SilentlyContinue
	}
}

if ($Restart) {
	$arguments = '-NoProfile -ExecutionPolicy Bypass -File "{0}" -Root "{1}" -Port {2} -Child' -f $scriptPath, $root, $Port
	$server = Start-Process -FilePath 'powershell.exe' -ArgumentList $arguments -WindowStyle Hidden -PassThru
	$deadline = [DateTime]::UtcNow.AddSeconds(15)
	$ready = $false

	while ([DateTime]::UtcNow -lt $deadline) {
		if (-not (Get-Process -Id $server.Id -ErrorAction SilentlyContinue)) {
			throw "KSweb server exited before listening on port $Port."
		}

		$client = New-Object System.Net.Sockets.TcpClient
		try {
			$client.Connect('localhost', $Port)
			$ready = $true
			break
		}
		catch {
			Start-Sleep -Milliseconds 200
		}
		finally {
			$client.Dispose()
		}
	}

	if (-not $ready) {
		Stop-Process -Id $server.Id -Force -ErrorAction SilentlyContinue
		throw "Timed out waiting for KSweb server on port $Port."
	}

	Write-Output "KSWEB_READY http://localhost:$Port/"
	exit 0
}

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
