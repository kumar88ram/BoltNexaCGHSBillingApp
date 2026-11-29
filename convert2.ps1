Add-Type -AssemblyName System.Runtime.WindowsRuntime
$asTaskGeneric = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.IsGenericMethod } | Select-Object -First 1

function AwaitTask($asyncOp, $type) {
    $m = $asTaskGeneric.MakeGenericMethod($type)
    $task = $m.Invoke($null, @($asyncOp))
    $task.Wait()
    return $task.Result
}

[Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime] | Out-Null
[Windows.Media.Transcoding.MediaTranscoder,Windows.Media.Transcoding,ContentType=WindowsRuntime] | Out-Null
[Windows.Media.MediaProperties.MediaEncodingProfile,Windows.Media.Audio,ContentType=WindowsRuntime] | Out-Null

$src2 = "D:\F Drive\inetpub\wwwroot\ERPs\BoltNexa ERPs\Desktop Projects\CGHS\Requirement\WhatsApp Audio 2026-11-29 at 7.09.20 PM.aac"

$srcFile = AwaitTask ([Windows.Storage.StorageFile]::GetFileFromPathAsync($src2)) ([Windows.Storage.StorageFile])
$dstFolder = AwaitTask ([Windows.Storage.StorageFolder]::GetFolderFromPathAsync("D:\F Drive\inetpub\wwwroot\ERPs\BoltNexa ERPs\Desktop Projects\CGHS\Requirement")) ([Windows.Storage.StorageFolder])
$dstFile = AwaitTask ($dstFolder.CreateFileAsync("audio2.mp3", [Windows.Storage.CreationCollisionOption]::ReplaceExisting)) ([Windows.Storage.StorageFile])

$profile = [Windows.Media.MediaProperties.MediaEncodingProfile]::CreateMp3([Windows.Media.MediaProperties.AudioEncodingQuality]::High)
$transcoder = New-Object Windows.Media.Transcoding.MediaTranscoder

$prepareOp = AwaitTask ($transcoder.PrepareFileTranscodeAsync($srcFile, $dstFile, $profile)) ([Windows.Media.Transcoding.PrepareTranscodeResult])
if ($prepareOp.CanTranscode) {
    Write-Output "Starting transcode..."
    $action = $prepareOp.TranscodeAsync()
    while ($true) {
        $status = $action.Status.ToString()
        if ($status -eq "Completed" -or $status -eq "Error" -or $status -eq "Canceled") {
            Write-Output ("Finished with status: " + $status)
            break
        }
        Start-Sleep -Milliseconds 200
    }
} else {
    Write-Output ("Cannot transcode: " + $prepareOp.FailureReason)
}
