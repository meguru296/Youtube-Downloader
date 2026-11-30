$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'The .NET Framework C# compiler was not found.'
}
$dist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$src = Join-Path $PSScriptRoot 'src'
$exe = Join-Path $dist '视频下载器.exe'
$icon = Join-Path $src 'assets\app.ico'
$manifest = Join-Path $src 'app.manifest'
$code = Join-Path $src 'VideoDownloader.cs'
& $compiler /nologo /target:winexe /platform:x64 /optimize+ "/win32icon:$icon" "/win32manifest:$manifest" "/out:$exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /reference:System.Net.Http.dll $code
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Write-Output $exe
