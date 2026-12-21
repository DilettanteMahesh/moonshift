# Moonshift Whispers

One player. Five computer-controlled neighbors. Find the wolf before the village votes itself out.

Moonshift is an original solo social-deduction game. Read the table, decide what to share, and cast a ballot. After the round, compare what each character said with how they voted.

- **Public table** — Follow the conversation, character moods and ballots.
- **Whispers** — Ask one character a question in a private thread.
- **Decision trail** — Review each character's scored alternatives and evidence after the match.

## Play on Windows

[Download the portable Windows x64 player](https://github.com/DilettanteMahesh/moonshift/releases/latest). Extract the entire ZIP and run `Moonshift-Whispers.exe`. Keep the executable, data folders and runtime files together. Select **First Shift** or **Shuffle Roles**. Turn local AI off to play offline.

Whispers stay out of the public transcript. The live log viewer and local trace files can reveal private roles during play. Avoid opening them until the match ends and review any excerpts before sharing.

## Choose the right build

| Goal | Method | What runs |
| --- | --- | --- |
| Play the original release | Extract the portable player | Original Windows binaries |
| Rebuild the original source | Run `tools\Build-Original-Windows.cmd` from the Windows account using Unity Hub | Commit `2fa0b23`, independent of local edits |
| Try the current code | Open `Assets/Scenes/Moonshift.unity` in Unity **6000.3.31f1** and press Play | Current checkout, including local changes |
| Export the current code | Use **File > Build Profiles > Windows** with x64 selected | Development player in a new build folder |

GitHub's **Code > Download ZIP** provides the source tree. The pinned rebuild requires a Git checkout containing the historical commit. For an exact copy of the original ZIP, use the [archive verification command](docs/RUN-LOCAL.md#original-release-and-automated-builds).

## Optional local dialogue

The original player reads `model` and `port` from `moonshift.config.json`. The development source also supports provider selection, generation limits and [configurable scoring weights](docs/RUN-LOCAL.md#configure-providers-and-scoring).

For generated replies, start Ollama with the configured model installed locally. The defaults are `qwen3.5:9b` and `127.0.0.1:11434`. Moonshift checks the model listing and never downloads models. If a scheduled request fails, the built-in rules keep the match moving. Direct questions may go unanswered.

## Development

The [architecture guide](docs/ARCHITECTURE.md) describes the four assemblies under `Assets/Game/`. **Gameplay** owns match rules and outcomes. **AI** ranks candidates from each seat's observations. **Services** handles configuration, logging and local dialogue. **UI** schedules turns and renders the board.

Run the same checks as the push and pull request workflow from the repository root with Git, Python 3.10+ and the .NET 11 SDK.

```powershell
python tools/validate.py
dotnet run --project Tests/Moonshift.Tests.csproj -c Release
```

These checks run offline without Unity. The separate **Build original Windows player** workflow requires manual dispatch from `main` on a licensed self-hosted Windows runner. It produces a review artifact and leaves release publication manual.

See [Contributing](CONTRIBUTING.md) for dependency review, Unity metadata and testing guidance.

## Smoke tests

From the extracted player folder, run the offline test to check configuration, transcript retention, whisper isolation and 340 simulated matches.

```powershell
.\Moonshift-Whispers.exe -moon-smoke
```

To verify real generated dialogue separately, start Ollama with the configured model available and run the following command. Check the player log for a successful local reply.

```powershell
.\Moonshift-Whispers.exe -moon-ai-smoke
```
