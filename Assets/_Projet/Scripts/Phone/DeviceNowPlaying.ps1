$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$result = @{ playing = $false; title = ''; artist = '' }
try {
    Add-Type -AssemblyName System.Runtime.WindowsRuntime
    $managerType = [Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager,Windows.Media.Control,ContentType=WindowsRuntime]
    $propertiesType = [Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties,Windows.Media.Control,ContentType=WindowsRuntime]
    $asTask = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
        $_.Name -eq 'AsTask' -and $_.IsGenericMethodDefinition -and
        $_.GetParameters().Length -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'
    } | Select-Object -First 1

    function Wait-MediaOperation($operation, [Type]$resultType) {
        $task = $asTask.MakeGenericMethod($resultType).Invoke($null, @($operation))
        if (!$task.Wait(1800)) { throw 'Timeout' }
        return $task.Result
    }

    $manager = Wait-MediaOperation ($managerType::RequestAsync()) $managerType
    $current = $manager.GetCurrentSession()
    foreach ($session in (@($current) + @($manager.GetSessions()))) {
        if ($null -eq $session) { continue }
        try {
            if ($session.GetPlaybackInfo().PlaybackStatus.ToString() -ne 'Playing') { continue }
            $media = Wait-MediaOperation ($session.TryGetMediaPropertiesAsync()) $propertiesType
            if ([string]::IsNullOrWhiteSpace($media.Title)) { continue }
            $result = @{ playing = $true; title = [string]$media.Title; artist = [string]$media.Artist }
            break
        } catch { continue }
    }
} catch {
    [Console]::WriteLine('{"playing":false,"title":"","artist":""}')
    exit 1
}
[Console]::WriteLine(($result | ConvertTo-Json -Compress))
