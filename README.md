# Moonshift

One player. Five computer-controlled neighbors. Find the wolf before the village votes itself out.

Moonshift is an original solo social-deduction game. Read the table, decide what to share, and cast a ballot. After the round, compare what each character said with how they voted.

- **Public table:** Follow the complete in-match public transcript, character moods, and ballots.
- **Whispers:** Each private conversation goes only to its addressed character's game context. Whispers aren't part of the public transcript.
- **Decision trail:** Inspect match-local decision summaries with separate files for the game coordinator and each NPC. The logs show scored alternatives and evidence summaries, not a hidden model thought transcript.

## Play on Windows

**[Download the portable Windows build](https://github.com/DilettanteMahesh/moonshift/releases/latest).** GitHub Code > Download ZIP is source code, not the game.

**Target:** Windows x64. **Editor:** Unity 6.3, `6000.3.31f1`.

- **Player build:** Extract the Windows build as a folder, keep the executable and supporting files together, then open `Moonshift-Whispers.exe`.
- **Source project:** Open it in Unity Hub, load the enabled game scene, and press **Play**. To export, use **File → Build Profiles → Windows** and choose a clean output folder.

The standard game needs no account, subscription, model, or Internet connection.

## Optional local AI

See [Run locally](docs/RUN-LOCAL.md) for build, config, and Ollama storage instructions.

If Ollama is running on the same machine and `qwen3.5:9b` is already installed, enable the **local AI** option in-game. The game uses the numeric loopback address `127.0.0.1`, checks that the exact model and port from moonshift.config.json are usable, and falls back to its built-in rules if the service is unavailable, times out, or returns an invalid move. Moonshift does not install models or use a cloud AI service. The game still owns the rules and outcome.

Whispers are isolated in game logic, not encrypted or protected from someone with access to your computer. Keep local decision logs private unless you review what you are sharing.

## Smoke tests

From the extracted Windows player folder:

```powershell
.\Moonshift-Whispers.exe -moon-smoke
.\Moonshift-Whispers.exe -moon-ai-smoke
```

Run the first command without Ollama to check the built-in game path. Run the second with Ollama and the configured local model ready, and inspect its result before claiming live model use. A fallback is not proof of inference. Version 0.4 was verified on Windows: 340 simulated matches, 100+ transcript lines retained, a real local Whisper reply, five individual ballot explanations, and no private message text in the six trace files. Tests use synthetic data. This repository ships source, not an executable.
