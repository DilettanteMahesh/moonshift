# Run Moonshift locally on Windows

## Original release and automated builds

Use the original archive to preserve the exact player. From the checkout on Windows with Python 3.10 or later, run

```powershell
python tools/build_windows.py --original "$env:USERPROFILE\Downloads\Moonshift-Windows-x64.zip"
```

This mode accepts only the original ZIP with SHA-256 `16e1162ef3d3cb69f95a67ace29751c4908749cc89d876a5b4f60aec4f600ea0`. It verifies the archive before extraction and runs a separate copy of the player. The release ZIP is copied byte for byte. The original player uses the two-field model and port configuration. The provider and weight settings below apply to the newer working source.

To rebuild the pre-refactor source, double-click `tools\Build-Original-Windows.cmd` from the Windows account signed in to Unity Hub. No elevation is needed. The launcher uses Python 3.10+ via the Python launcher, the local Codex runtime if available, or Python on PATH. The equivalent terminal command is

```powershell
python tools/build_windows.py
```

This requires the Git history containing `2fa0b236768d9ae42ffce73648329587704631c7`, an active Unity 6000.3.31f1 licence and Windows Mono build support. Use `--unity` with the path to Unity.exe for a nonstandard install. Git exports that revision's project and config to a new ignored staging directory. The script adds the editor build method only there. Local source edits stay out of the package. A rebuild can differ from the original ZIP.

Both commands check the x64 player, required runtime files and configuration, then run the extracted player's offline smoke tests. Add `--ai-smoke` only when the local model is ready. Each run prints its own `Artifacts/win64-*/` path. A successful run produces a release directory containing the ZIP, its SHA-256 checksum and a build record. Keep logs outside the release. Nothing is published automatically.

### Licensing checks

If the batch build reports a refused licensing channel, check `whoami` in the terminal that starts the build. An already open editor may be licensed under a different Windows sign-in. The script checks for an inherited Windows username that differs from the process account before launching the editor. This check cannot determine whether a licence is active. For a local build, use the launcher in the Unity Hub session. A CI runner needs its own working Unity licensing setup under the account running the job.

Look in the new run's `build.log` for `MOONSHIFT WINDOWS BUILD PASS` and `smoke.log` for `340 native simulations`. The original ZIP verification mode skips the editor and cannot verify Unity licensing.

The optional GitHub workflow **Build original Windows player** runs only on manual dispatch from main. It requires a dedicated trusted Windows x64 runner labelled `moonshift-unity` with that licensed editor. It rebuilds the pinned source and keeps the verified package as a workflow artifact for seven days. It does not create a GitHub release.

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

## Configure providers and scoring

Edit [moonshift.config.json](../moonshift.config.json) beside the player or in the project root, then restart the game. Existing model and port settings work without the new fields. Missing fields use the defaults below. Keep the file within 4 KiB. An invalid range disables local AI and restores default rules. Run `python tools/validate.py` in the checkout to catch misspelled weight names before packaging.

| Setting | Default | Meaning |
| --- | --- | --- |
| provider | ollama | Set to `rules` to start offline. The lobby toggle can override this choice for the session. |
| model | qwen3.5:9b | Exact local model tag |
| port | 11434 | Loopback port from 1 to 65535 |
| temperature | 0.42 | Dialogue sampling temperature from 0 to 2 |
| maxTokens | 96 | Dialogue generation limit from 16 to 512 tokens. Displayed replies remain capped at 142 characters. |
| timeoutSeconds | 34 | Total budget from 1 to 34 seconds for model discovery and generation together |

The `weights` object controls built-in decisions. Each match takes its own copy. These values also govern ballots when Ollama supplies dialogue. The game keeps confirmed seer evidence separate from ordinary suspicion.

| Weight | Default | Effect |
| --- | --- | --- |
| variation | 3.3 | Random component of each score |
| memory | 1.4 | Influence of accumulated doubt |
| priorVote | 1.4 | Added suspicion for a previous vote against the speaker |
| accusation, pressure | 2.1, 0.36 | Base reaction to an accusation plus sensitivity to public pressure |
| playerTalk, npcTalk | 0.9, 0.32 | Influence of public player and NPC stances |
| ownStance | 1.9 | Influence of the speaker's current position |
| wolfCrowd, villageCaution | 0.55, 1.15 | Wolf preference for a popular ballot target and village reluctance to follow |
| defendChance | 0.21 | Chance to defend a low-doubt target when no defence is already selected |
| retaliation | 0.8 | Wolf preference for a night target who voted against it |
| checkedPenalty | 6 | Discourages checking the same seat twice |

Use 0–4 for all weights except `defendChance` (0–1) and `checkedPenalty` (0–10). To test a change, adjust one value at a time. For example, setting `variation` to 0 removes the random term in suspicion scores. Shuffling and night choices still use randomness.

If generation fails, scheduled NPC turns use the rules. A failed direct question or whisper stays unanswered and never produces an unrelated public action. An accepted generated response is required for the live model smoke check.

## Build the current development source

1. Download the GitHub ZIP and extract it, or clone the repository.
2. In Unity Hub, install Unity 6.3.31f1 (6000.3.31f1) with Windows Build Support (Mono) if not present.
3. In Hub, choose Add project from disk and select the extracted folder that contains Assets, Packages, and ProjectSettings.
4. Open Assets/Scenes/Moonshift.unity and press Play.
5. To include your working changes, use **File > Build Profiles**, choose Windows x64, and build to a new empty folder under `Builds/`. Name the executable `Moonshift-Whispers.exe`. The build copies the project config alongside the executable only if no config exists there. Keep all emitted game files together.
6. Run the [offline smoke test](../README.md#smoke-tests) from that folder. The automated original-player launcher always uses the pinned historical source.
