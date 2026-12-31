<#
  Lets the students in "Teach the class" talk: runs Hugging Face's speech-to-speech on this PC, and has adb pass its port
  on to the PICO Emulator and to any headset on a cable. See README.md in this folder.

    .\start.ps1 -Setup     once: installs speech-to-speech into a folder of its own (needs uv and the internet)
    .\start.ps1            starts it; leave the window open while you play, Ctrl+C ends it
#>
param(
    [switch]$Setup,
    [string]$Folder = (Join-Path $HOME 'Feel-the-Math-speech'),
    [string]$Model = 'nemotron-3-nano:4b',                  # any chat model that Ollama has
    [string]$ModelServer = 'http://127.0.0.1:11434/v1',     # Ollama, or another server with the OpenAI protocol
    [string]$Listener = 'base',                             # the Whisper model that writes down what you say; small.en hears a little better, but takes about 1.5 s longer
    [string]$Voice = 'jean'                                 # of Pocket TTS: alba, marius, javert, jean, fantine, cosette, eponine, azelma
)
$ErrorActionPreference = 'Stop'
$port = 8765
$server = Join-Path $Folder '.venv\Scripts\speech-to-speech.exe'

if ($Setup) {
    if (-not (Get-Command uv -ErrorAction SilentlyContinue)) { throw 'uv is missing. Get it from https://docs.astral.sh/uv/' }
    uv venv --allow-existing --python 3.12 (Join-Path $Folder '.venv')
    if ($LASTEXITCODE) { throw 'The Python environment could not be made.' }
    # Without these limits uv takes a torch that no longer has what speech-to-speech uses, and a numba for Python 3.9.
    uv pip install --python (Join-Path $Folder '.venv\Scripts\python.exe') 'speech-to-speech[faster-whisper,pocket]==1.1.0' 'numba>=0.61' 'torch==2.11.0' 'torchaudio==2.11.0'
    if ($LASTEXITCODE) { throw 'speech-to-speech could not be installed.' }
    Write-Host "Installed in $Folder. Now run start.ps1 without -Setup; the first start also downloads the voice."
    return
}
if (-not (Test-Path $server)) { throw "speech-to-speech is not in $Folder yet. Run .\start.ps1 -Setup first." }
try { $models = (Invoke-RestMethod "$ModelServer/models" -TimeoutSec 5).data.id } catch { throw "No language model server at $ModelServer. Start Ollama first." }
if ($models -notcontains $Model) { throw "$ModelServer doesn't have $Model. It has: $($models -join ', '). Choose one with -Model." }

# The same model with less chance in it: with Ollama's own setting a small model strays from the question. Nothing is downloaded.
if (Get-Command ollama -ErrorAction SilentlyContinue) {
    $recipe = Join-Path $Folder 'Modelfile'
    Set-Content $recipe "FROM $Model`nPARAMETER temperature 0.2" -Encoding ascii
    ollama create feel-the-math-student -f $recipe
    if ($LASTEXITCODE -eq 0) { $Model = 'feel-the-math-student' }
}

$adb = (Get-Command adb -ErrorAction SilentlyContinue).Source
if (-not $adb) { $adb = @("$env:ANDROID_HOME\platform-tools\adb.exe", "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1 }
if (-not $adb) { Write-Warning 'adb is missing, so only the Unity Editor on this PC can reach the server.' }

$options = @('serve', '--host', '127.0.0.1', '--port', $port,
    '--stt', 'faster-whisper', '--faster_whisper_stt_model_name', $Listener, '--faster_whisper_stt_device', 'cpu', '--faster_whisper_stt_compute_type', 'int8',
    '--llm_backend', 'chat-completions', '--model_name', $Model, '--responses_api_base_url', $ModelServer, '--responses_api_api_key', 'none', '--responses_api_reasoning_effort', 'none',
    '--tts', 'pocket', '--pocket_tts_device', 'cpu', '--pocket_tts_voice', $Voice, '--no_smart_turn')
$env:OMP_NUM_THREADS = [Math]::Min(8, [Environment]::ProcessorCount)
$env:HF_HUB_DISABLE_IMPLICIT_TOKEN = '1'   # the voice needs no Hugging Face account
$env:SSL_CERT_FILE = Join-Path $Folder '.venv\Lib\site-packages\certifi\cacert.pem'   # Windows' own list may hold an expired certificate, and Python then refuses the downloads
$run = Start-Process $server -ArgumentList $options -NoNewWindow -PassThru
try {
    while (-not $run.HasExited) {
        # A device that was just plugged in or restarted doesn't have the port yet.
        if ($adb) {
            foreach ($line in (& $adb devices)) {
                if ($line -match '^(\S+)\s+device$') { & $adb -s $Matches[1] reverse "tcp:$port" "tcp:$port" | Out-Null }
            }
        }
        Start-Sleep 5
    }
} finally {
    if (-not $run.HasExited) { taskkill /PID $run.Id /T /F | Out-Null }
}
