# Reads texts out with the voices that come with Windows, into memory, and has Windows' own offline recognizer write down
# what it hears. generate.py --speak calls it:   hear.ps1 -In texts.json -Out heard.json
param([string]$In, [string]$Out)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$voices = 'Microsoft David Desktop', 'Microsoft Zira Desktop'
$texts = [System.IO.File]::ReadAllText($In) | ConvertFrom-Json
$ear = New-Object System.Speech.Recognition.SpeechRecognitionEngine ([System.Globalization.CultureInfo]'en-US')
$ear.LoadGrammar((New-Object System.Speech.Recognition.DictationGrammar))
$ear.UpdateRecognizerSetting('AdaptationOn', 0)   # it must not get used to these voices
$ear.EndSilenceTimeout = [TimeSpan]::FromSeconds(0.6)
$ear.BabbleTimeout = $ear.InitialSilenceTimeout = [TimeSpan]::Zero
$heard = New-Object System.Collections.ArrayList
for ($i = 0; $i -lt $texts.Count; $i++) {
    $voice = New-Object System.Speech.Synthesis.SpeechSynthesizer
    $voice.SelectVoice($voices[$i % 2])
    $voice.Rate = ($i % 5) - 2          # from slow to brisk
    $wave = New-Object System.IO.MemoryStream
    $voice.SetOutputToWaveStream($wave)
    $voice.Speak($texts[$i])
    $voice.SetOutputToNull()
    $voice.Dispose()
    $wave.Position = 0
    $ear.SetInputToWaveStream($wave)
    $words = @()
    while ($true) {                     # phrase by phrase, until the recording ends
        try { $phrase = $ear.Recognize() } catch { break }
        if ($null -ne $phrase) { $words += $phrase.Text }
        elseif ($wave.Position -ge $wave.Length) { break }
    }
    [void]$heard.Add([pscustomobject]@{ text = $texts[$i]; heard = $words -join ' ' })
    $wave.Dispose()
}
[System.IO.File]::WriteAllText($Out, (ConvertTo-Json @($heard) -Compress))
