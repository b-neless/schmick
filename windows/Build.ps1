param([ValidatePattern('^[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}$')][string]$Version='1.0.0')
$ErrorActionPreference='Stop'
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
function Invoke-Checked([string]$Program,[string[]]$Options) {
    & $Program @Options
    if ($LASTEXITCODE -ne 0) {throw "$Program failed with exit code $LASTEXITCODE"}
}
function Get-Digest([string]$Path) { (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant() }

Push-Location (Split-Path $PSScriptRoot)
try {
    $root=$PWD.Path
    $utf=New-Object System.Text.UTF8Encoding($false)
    foreach ($dir in 'obj','dist') { [void][IO.Directory]::CreateDirectory("$root\$dir") }
    $source=[IO.File]::ReadAllText("$root\game\index.html")
    foreach ($image in Get-ChildItem -LiteralPath "$root\game" -Filter '*.png') {
        $data=[Convert]::ToBase64String([IO.File]::ReadAllBytes($image.FullName))
        $source=$source.Replace('"'+$image.Name+'"','"data:image/png;base64,'+$data+'"')
    }
    if ($source.Contains('.src="') -and $source -match '\.src="[^"]{1,80}\.png"') {throw 'Missing game art.'}
    [IO.File]::WriteAllText("$root\obj\KingSchmick.html",$source,$utf)
    if (!$source.StartsWith('<!doctype html><html')) {throw 'Check the HTML header.'}
    $html=$source.Replace('<!doctype html>',"<!doctype html><!-- KingSchmick v$Version -->")
    $policy='<meta http-equiv="Content-Security-Policy" content="default-src ''none''; script-src ''unsafe-inline''; style-src ''unsafe-inline''; img-src data: blob:; media-src data: blob:; base-uri ''none''; form-action ''none''">'
    $html=$html.Replace('<meta charset="utf-8">','<meta charset="utf-8">'+$policy)
    $bytes=$utf.GetBytes($html)
    [IO.File]::WriteAllBytes("$root\dist\KingSchmick.html",$bytes)
    $stream=[IO.File]::Create("$root\obj\Game.gz")
    try {
        $gzip=New-Object IO.Compression.GZipStream($stream,[IO.Compression.CompressionLevel]::Optimal)
        try { $gzip.Write($bytes,0,$bytes.Length) } finally { $gzip.Dispose() }
    } finally { $stream.Dispose() }
    [IO.File]::WriteAllText("$root\obj\Version.cs",('[assembly:System.Reflection.AssemblyVersion("'+$Version+'.0")]'),$utf)
    $argsBase=@('/nologo','/optimize+','/platform:anycpu','/r:System.Drawing.dll')
    Invoke-Checked $compiler ($argsBase+@('/out:obj\Resources.exe','windows\Resources.cs'))
    Invoke-Checked "$root\obj\Resources.exe" @()
    $common=$argsBase+@('/r:System.Windows.Forms.dll','/r:System.Web.Extensions.dll','/r:Microsoft.CSharp.dll','/r:System.Core.dll','/r:System.IO.Compression.dll','/win32icon:obj\Game.ico')
    Invoke-Checked $compiler ($common+@('/target:winexe','/out:obj\KingSchmick.exe','windows\Launcher.cs','obj\Version.cs','windows\Common.cs'))
    $gameHash=Get-Digest 'dist\KingSchmick.html'
    $launchHash=Get-Digest 'obj\KingSchmick.exe'
    $payload='internal static class Payload { internal const string GameHash="sha256:'+$gameHash+'", LaunchHash="sha256:'+$launchHash+'"; }'
    [IO.File]::WriteAllText("$root\obj\Payload.cs",$payload,$utf)
    Invoke-Checked $compiler ($common+@('/target:winexe','/main:Setup','/out:dist\KingSchmick.exe','/resource:obj\Game.gz,Game.gz','/resource:obj\KingSchmick.exe,Launcher.exe','/resource:obj\Banner.png,Banner.png','obj\Payload.cs','windows\Setup.cs','windows\Launcher.cs','obj\Version.cs','windows\Common.cs'))
    Invoke-Checked $compiler ($common+@('/target:exe','/main:Tests','/out:obj\Tests.exe','windows\Tests.cs','windows\Launcher.cs','obj\Version.cs','windows\Common.cs'))
    Invoke-Checked "$root\obj\Tests.exe" @()
    $sum=Get-Digest 'dist\KingSchmick.exe'
    [IO.File]::WriteAllLines("$root\dist\SHA256SUMS.txt",[string[]]@("$sum  KingSchmick.exe","$gameHash  KingSchmick.html"),$utf)
    Get-Content 'dist\SHA256SUMS.txt'
} finally { Pop-Location }
