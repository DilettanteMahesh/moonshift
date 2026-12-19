# Run Moonshift locally on Windows

## Play the Windows build

You need Windows x64 and the complete build folder. You do not need Unity, Python, Git, an account, a GPU model, or internet access to play in rules-only mode.

1. Keep the executable, its data folder, and the bundled Unity files together.
2. Run Moonshift-Whispers.exe. Choose First Shift or Shuffle Roles. Toggle Local AI off to play without Ollama.
3. If you only downloaded the source repository, it does not include a Windows executable. Follow the Unity instructions below.

## Enable local AI

1. Install Ollama for Windows if it is not already installed and start the Ollama app. If a server is not already running, start it from PowerShell with ollama serve.
2. Run ollama list. Copy the exact name, including its tag. If the model is absent, you can download it with ollama pull qwen3.5:9b. That first download uses internet and disk space. Existing models need no second download.
3. Open moonshift.config.json beside the executable (or in the Unity project root when using Play Mode). The default is model qwen3.5:9b and port 11434. Change these to the installed local model and the Ollama port, save, and relaunch the game.
4. On the lobby screen, use the local AI toggle. If the service or model is unavailable, the game can still play with its built-in rules. Look for LOCAL AI on generated turns.

To check the service on its default port without starting a generation:
    Invoke-RestMethod http://127.0.0.1:11434/api/tags | Select-Object -ExpandProperty models | Select-Object name,size

Moonshift only makes requests to 127.0.0.1. It does not pull models or open network ports. The game expects a local Ollama model. Model files are managed by Ollama; do not point the JSON at a .gguf or models directory. If you want Ollama to use another disk, its Windows OLLAMA_MODELS user environment variable controls storage. Restart Ollama after changing it. Use an existing populated model directory if moving the store; changing the variable alone does not move files. See [Ollama’s Local FAQ](https://docs.ollama.com/faq).

## Build from the GitHub source

1. Download the GitHub ZIP and extract it, or clone the repository.
2. In Unity Hub, install Unity 6.3.31f1 (6000.3.31f1) with Windows Build Support (Mono) if not present.
3. In Hub, choose Add project from disk and select the extracted folder that contains Assets, Packages, and ProjectSettings.
4. Open Assets/Scenes/Moonshift.unity and press Play.
5. To make a standalone player, use File > Build Profiles, choose Windows x64, and build to an empty folder. Name the executable Moonshift-Whispers.exe. The build copies the default config alongside the executable only if no config exists there. Keep all emitted game files together.
