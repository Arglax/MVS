[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('export', 'import', 'names')]
    [string]$Mode,
    [string]$Swf,
    [string]$Dir,
    [string]$Backup
)
$ErrorActionPreference = 'Stop'
$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent $scriptRoot
$ffdecJar = Join-Path $repoRoot 'FFDec\ffdec.jar'
if ([string]::IsNullOrWhiteSpace($Swf)) {
    $Swf = Join-Path $scriptRoot 'skua\bin\skua.swf'
}
$Swf = [System.IO.Path]::GetFullPath($Swf)
if (-not (Test-Path -LiteralPath $ffdecJar)) { throw "FFDec was not found: $ffdecJar" }
if (-not (Test-Path -LiteralPath $Swf)) { throw "swf was not found: $Swf" }
function Invoke-FFDec([string[]]$Arguments) {
    $quoted = ($Arguments | ForEach-Object { '"' + $_ + '"' }) -join ' '
    $output = & cmd.exe /c "java -jar `"$ffdecJar`" -cli $quoted 2>&1"
    $code = $LASTEXITCODE
    $text = ($output | Out-String)
    $bad = $output | Where-Object { $_ -match '(?i)(^|\s)(error|exception|failed)\b' -and $_ -notmatch '(?i)WARNING' }
    if ($code -ne 0 -or $bad) {
        throw "FFDec failed (exit $code):`n$(($bad | Select-Object -First 25) -join "`n")`n$text"
    }
    return $text
}
function Get-SwfNames([string]$SwfPath) {
    $tmp = Join-Path ([System.IO.Path]::GetTempPath()) ('skua-names-' + [guid]::NewGuid().ToString('N'))
    try {
        Invoke-FFDec @('-export', 'script', $tmp, $SwfPath) | Out-Null
        $names = New-Object System.Collections.Generic.SortedSet[string]
        Get-ChildItem -LiteralPath $tmp -Recurse -Filter '*.as' | ForEach-Object {
            $src = [System.IO.File]::ReadAllText($_.FullName)
            foreach ($m in [regex]::Matches($src, 'addCallback\("([^"]+)"')) { [void]$names.Add('callback ' + $m.Groups[1].Value) }
            foreach ($m in [regex]::Matches($src, '\.call\("([^"]+)"')) { [void]$names.Add('call ' + $m.Groups[1].Value) }
            foreach ($m in [regex]::Matches($src, '"(mvs[A-Za-z0-9_]+)"')) { [void]$names.Add('key ' + $m.Groups[1].Value) }
            foreach ($m in [regex]::Matches($src, '\.(mvs[A-Za-z0-9_]+)\b')) { [void]$names.Add('key ' + $m.Groups[1].Value) }
        }
        return @($names)
    }
    finally {
        if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force }
    }
}
switch ($Mode) {
    'export' {
        if ([string]::IsNullOrWhiteSpace($Dir)) { throw 'Pass -Dir for the exported scripts.' }
        Invoke-FFDec @('-export', 'script', [System.IO.Path]::GetFullPath($Dir), $Swf) | Out-Null
        Write-Host "Exported scripts of $Swf to $Dir\scripts" -ForegroundColor Green
    }
    'names' {
        Get-SwfNames $Swf
    }
    'import' {
        if ([string]::IsNullOrWhiteSpace($Dir)) { throw 'Pass -Dir: the folder that holds scripts\<package>\<Class>.as to import.' }
        $scriptsDir = Join-Path ([System.IO.Path]::GetFullPath($Dir)) 'scripts'
        if (-not (Test-Path -LiteralPath $scriptsDir)) { throw "No scripts folder: $scriptsDir" }
        if ([string]::IsNullOrWhiteSpace($Backup)) {
            $Backup = $Swf + '.' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.bak'
        }
        Copy-Item -LiteralPath $Swf -Destination $Backup -Force
        $before = Get-SwfNames $Swf
        $tmpOut = $Swf + '.new'
        Invoke-FFDec @('-onerror', 'abort', '-importScript', $Swf, $tmpOut, $scriptsDir) | Out-Null
        $after = Get-SwfNames $tmpOut
        $lost = @($before | Where-Object { $after -notcontains $_ })
        $added = @($after | Where-Object { $before -notcontains $_ })
        if ($lost.Count -gt 0) {
            Remove-Item -LiteralPath $tmpOut -Force
            throw "Import dropped names, swf left unchanged:`n$($lost -join "`n")"
        }
        Move-Item -LiteralPath $tmpOut -Destination $Swf -Force
        Write-Host "Patched $Swf (backup: $Backup)" -ForegroundColor Green
        if ($added.Count -gt 0) { Write-Host "New names:`n$($added -join "`n")" -ForegroundColor Cyan }
        else { Write-Host 'No names added or lost.' -ForegroundColor Cyan }
    }
}
