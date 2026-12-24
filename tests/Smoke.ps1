param([string]$Executable = "$PSScriptRoot\..\src\bin\Release\net48\WindowShelf.exe")
$ErrorActionPreference = 'Stop'
$process = Start-Process -FilePath $Executable -ArgumentList '--check' -PassThru
if (-not $process.WaitForExit(30000)) { throw 'WindowShelf check timed out.' }
$result = Get-Content "$env:TEMP\WindowShelf-check\result.txt" -Raw
if ($process.ExitCode -ne 0 -or $result -notmatch '^PASS toolbar \d+') { throw "Check failed. $result" }
Write-Output $result
