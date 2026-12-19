# Stops Snipnote, rebuilds it and starts it again.
# Open windows are closed as if by a click on the X. Snipnote itself asks about unsaved changes.
# If the user cancels there or does not answer in time, Snipnote keeps running: exit code 2.
$project = Join-Path $PSScriptRoot 'src\Snipnote'
$running = @(Get-Process | Where-Object { $_.ProcessName -eq 'Snipnote' })

Add-Type -Namespace Snipnote -Name Native -MemberDefinition '[DllImport("user32.dll")] public static extern bool IsWindowEnabled(System.IntPtr window);'

# Closes all windows one after another. Returns false if one stays open.
function Close-AppWindow($process) {
    $deadline = (Get-Date).AddSeconds(90)
    $asked = [IntPtr]::Zero
    while ((Get-Date) -lt $deadline) {
        $process.Refresh()
        if ($process.HasExited) { return $true }
        $window = $process.MainWindowHandle
        if ($window -eq [IntPtr]::Zero) { return $true }
        if ($window -ne $asked) {
            [void]$process.CloseMainWindow()
            $asked = $window
            $askedAt = Get-Date
        }
        # The window is disabled while the question is shown. If it is enabled again, the user has canceled.
        elseif (-not [Snipnote.Native]::IsWindowEnabled($window)) { $askedAt = Get-Date }
        elseif (((Get-Date) - $askedAt).TotalSeconds -gt 2) { return $false }
        Start-Sleep -Milliseconds 200
    }
    return $false
}

foreach ($process in $running) {
    if (-not (Close-AppWindow $process)) {
        Write-Output 'ABBRUCH: Ein Fenster blieb offen. Snipnote läuft weiter, nichts gebaut.'
        exit 2
    }
}
foreach ($process in $running) {
    Stop-Process -Id $process.Id -Force
    [void]$process.WaitForExit(5000)
}

& 'C:\Program Files\dotnet\dotnet.exe' build $project -v q --nologo
$failed = $LASTEXITCODE -ne 0

# Start even after an error so that at least the previous version is running
$exe = Get-ChildItem (Join-Path $project 'bin\Debug') -Recurse -Filter Snipnote.exe |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($exe) { Start-Process $exe.FullName -WorkingDirectory $exe.DirectoryName }

if ($failed) { Write-Output 'FEHLER: Build gescheitert, die bisherige Version läuft weiter.'; exit 1 }
Write-Output "Gestartet: $($exe.FullName)"
