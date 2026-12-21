# Contributing to Moonshift Whispers

Start with [the architecture](docs/ARCHITECTURE.md) and [local setup](docs/RUN-LOCAL.md). Use Unity **6000.3.31f1** and open `Assets/Scenes/Moonshift.unity`. The rules path works offline. Local inference is optional.

## Keeping changes reviewable

1. Check `git status --short`. Keep unrelated work intact. Use a short topic branch for a single change when starting your own contribution.
2. Coordinate edits to the same scene, prefab or project settings before working in parallel. Move assets through Unity or preserve the matching metadata and GUID. Resolve scene conflicts in Unity and reopen the scene to verify references.
3. For intentional package changes, review the manifest and Unity-generated lockfile together. Explain the dependency in the PR. Keep editor caches, player builds, logs and secrets out of commits.
4. Update relevant documentation and include reproduction steps for bug fixes. Review `git diff --check` and `git diff --cached --check` before submitting.

## Unity dependencies

The game uses Unity's built-in modules and an optional local Ollama service. The Unity AI Assistant and Inference packages are optional editor tooling for this project. Keep local tool installations separate from gameplay changes.

Before submitting, compare `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/EditorBuildSettings.asset` and `ProjectSettings/ProjectSettings.asset` with the base branch. Check for editor-added package references, App UI settings and scripting symbols. Include these changes together only when the project needs them. The package browser and AI Assistant preference files are ignored. If a shared registry becomes necessary, review its settings explicitly.

## Source validation

Run from the repository root using Python 3.10+ and Git. No Python packages, Unity licence or Ollama service are required.

```powershell
python tools/validate.py
```

The same check runs on pull requests, pushes and manual workflow runs. It checks the editor pin, asset metadata, enabled scene, package versions, local model config and tracked generated files. It reads tracked and unignored files in the working tree. Include new source and metadata together so a clean checkout also passes.

## Standalone gameplay tests

With the .NET 11 SDK installed, run the same command as CI from the project root.

```powershell
dotnet run --project Tests/Moonshift.Tests.csproj -c Release
```

The console runner exits with a nonzero status on failure. It compiles gameplay, AI and services directly from Assets. Test adapters supply a temporary log location and use System.Text.Json for serialization. Verify configuration changes in Unity as well, since the player uses JsonUtility. No Unity installation, external packages or model service is needed for the standalone tests.

Provider tests inject synthetic model listings, generated replies, malformed data and timeouts. They check stale turns, request options, fallback and privacy without network access.

The suite checks role visibility through the rules API, move validation, transcript retention, whisper isolation and 340 matches across all player roles. Simulation failures include the seed. Reproduce with the same SDK and source revision. The runner does not exercise the live log viewer, network requests or player UI.

## Gameplay verification

For runtime changes, press Play with local AI disabled. Exercise a public action, whisper, ballot, night action and match end. Check what each seat can see. Record the seed if available and any differences between expected and observed behaviour.

For a Windows player, run the [README smoke checks](README.md#smoke-tests) from the extracted build directory. Use `-moon-smoke` for offline play. For inference changes also run `-moon-ai-smoke` with the configured model available and confirm a real response. Record fallback separately. Report skipped checks and why.

Use synthetic messages. Remove private text, role spoilers, machine paths and tokens from examples. Never attach raw match logs.
