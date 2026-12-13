param([Parameter(Mandatory=$true)][string]$ImagePath,[string]$RepoPath=(Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference='Stop'
$repo=(Resolve-Path $RepoPath).Path
$source=(Resolve-Path $ImagePath).Path
if ([IO.Path]::GetExtension($source) -ine '.png') { throw 'Provide a real PNG screenshot.' }
$target=Join-Path $repo 'docs/images/lab12-list.png'
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
if ($source -ne $target) { Copy-Item -LiteralPath $source -Destination $target -Force }
$utf8=[Text.UTF8Encoding]::new($false,$true)
foreach ($relative in @('README.md','docs/lab12-README-SECTION.md')) {
    $path=Join-Path $repo $relative
    $text=[IO.File]::ReadAllText($path,$utf8)
    $text=$text.Replace('<!-- LAB12-SCREENSHOT -->','![Список сенсорів після створення запису](docs/images/lab12-list.png)')
    if ($relative -ne 'README.md') { $text=$text.Replace('](docs/images/lab12-list.png)','](images/lab12-list.png)') }
    [IO.File]::WriteAllText($path,$text,$utf8)
}
Write-Host 'Real screenshot added to README.' -ForegroundColor Green
