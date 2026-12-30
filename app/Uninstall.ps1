# Embedded in QuotaDesk. Only the verified parent EXE can be removed.
$ErrorActionPreference = 'Stop'
function Test-QuotaDeskProgram([string] $File) {
    $item = [IO.FileInfo]::new($File)
    if (!$item.Exists -or $item.Extension -ine '.exe' -or
        ($item.Attributes -band ([IO.FileAttributes]::ReparsePoint -bor [IO.FileAttributes]::ReadOnly))) { return $false }
    for ($dir = $item.Directory; $null -ne $dir; $dir = $dir.Parent) {
        if ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint) { return $false }
    }
    return $true
}
function Test-QuotaDeskContent([IO.Stream] $Stream) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return [Convert]::ToBase64String($sha.ComputeHash($Stream)) -ceq $env:QD_PROGRAM_HASH }
    finally { $sha.Dispose() }
}
$file = $env:QD_PROGRAM_FILE
$parent = [Diagnostics.Process]::GetProcessById([int]$env:QD_PROGRAM_PID)
if ($parent.StartTime.ToUniversalTime().Ticks -ne [long]$env:QD_PROGRAM_START -or
    $parent.MainModule.FileName -ine $file -or !(Test-QuotaDeskProgram $file)) { exit 2 }
$guard = [IO.File]::Open($file,'Open','Read','Read')
try {
    if (!(Test-QuotaDeskContent $guard)) { exit 3 }
    [Console]::Out.WriteLine('READY')
    [Console]::Out.Flush()
    if ([Console]::In.ReadLine() -cne 'CONFIRM') { exit 4 }
    if (!$parent.WaitForExit(30000)) { exit 5 }
} finally {
    $guard.Dispose()
    $parent.Dispose()
}
for ($attempt = 0; $attempt -lt 24; $attempt++) {
    try {
        if (!(Test-QuotaDeskProgram $file)) { break }
        $stream = [IO.File]::Open($file,'Open','Read',([IO.FileShare]::Read -bor [IO.FileShare]::Delete))
        try {
            if (!(Test-QuotaDeskContent $stream)) { break }
            [IO.File]::Delete($file)
        } finally { $stream.Dispose() }
        if (![IO.File]::Exists($file)) { exit 0 }
    } catch [IO.IOException] {
    } catch [UnauthorizedAccessException] {
    } catch { break }
    Start-Sleep -Milliseconds 250
}
Add-Type -AssemblyName System.Windows.Forms
[void][Windows.Forms.MessageBox]::Show(('未能确认删除此 EXE。请检查文件占用和权限。' + [Environment]::NewLine + $file),'QuotaDesk')
exit 6
