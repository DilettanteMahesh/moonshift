# Moonshift Whispers

## Working agreement

- Work in the existing Unity source checkout. Check git status and inspect relevant diffs before editing. Preserve unrelated edits, untracked work and Unity GUIDs.
- Obtain the owner's approval before each major phase. Approval covers only the named phase. Stop at its boundary and report changes, checks and remaining risks.
- Never push, publish a release or change remote settings without explicit owner approval. Leave staging and commits to the owner unless requested.
- Keep generated Unity state, builds, credentials and match logs out of source control. Avoid unrelated scene reserialization, formatting and package upgrades.

## Project boundaries

- Read docs/ARCHITECTURE.md and CONTRIBUTING.md first. Use Unity 6000.3.31f1 and the enabled Moonshift scene. Move assets with their .meta files.
- Keep MoonMatch authoritative for legal actions, private evidence, ballots and outcomes. Validate actions at the rules boundary even when UI buttons are disabled.
- Treat model output as untrusted. Preserve offline play, numeric loopback, deadlines, stale-response checks and the built-in fallback. Keep model and port defaults consistent with moonshift.config.json.
- Keep whispers scoped to their recipient. Keep private roles and checks out of public prompts and player-visible diagnostics during play. Existing spoiler logs are sensitive. Use synthetic data for tests and examples.
- Follow CONTRIBUTING.md for checks. Distinguish source validation, gameplay tests, player smoke runs and confirmed model inference. State which ran and which did not.
