# Architecture

## Runtime assemblies

Each directory under `Assets/Game` has a Unity assembly definition. Dependencies point from the caller to the assembly it uses.

| Assembly | Direct project references | Responsibility |
| --- | --- | --- |
| Moonshift.AI | None | NpcPolicy scores legal candidates and selects scripted moves, reactions and night preferences. |
| Moonshift.Gameplay | Moonshift.AI | MoonMatch owns the match state and validates actions. IMatchTrace defines its optional write-only logging interface. |
| Moonshift.Services | Moonshift.Gameplay, Moonshift.AI | MoonTrace handles diagnostics. MoonConfig loads settings. MoonDirector wires the providers and creates configured matches. |
| Moonshift.UI | Moonshift.Gameplay, Moonshift.Services | Moonshift starts the game, connects the trace and director, schedules turns and renders the board. |

Gameplay and AI compile without Unity references. MoonMatch constructs candidate values using the acting seat's own knowledge and public observations. The policy receives no role deck or whisper history. The match supplies the seeded random stream, so changing the order of random draws can affect later turns.

The standalone runner links gameplay, AI and services directly. The editor-only build callback remains in `Assets/Editor`. Run the checks in [CONTRIBUTING.md](../CONTRIBUTING.md) after moving scripts and confirm all four assemblies compile in Unity.

## Provider flow

MoonDirector reads [settings](RUN-LOCAL.md#configure-providers-and-scoring) at startup. Each match constructs its own NpcPolicy with validated weights. DialogueRouter selects an IDialogueProvider and checks the match generation, phase and seat again after the coroutine returns. RulesProvider requests a seeded scripted move. OllamaProvider receives a scoped text view and returns a dialogue proposal. MoonMatch validates and applies it. Neither provider receives a reference to the match.

To substitute a dialogue implementation, implement IDialogueProvider and pass it to DialogueRouter at the composition point in MoonDirector. Keep failed replies empty, call the completion callback once and apply a deadline. The router owns the fallback decision. A provider cannot directly set ballots, roles or winners.

## Information boundaries

MoonMatch is the authoritative referee. It owns private roles, separate per-seat suspicion and evidence, mood, day/night timers' outcomes, ballot scoring, and the winner. Mood measures public pressure, not wolf alignment.

Moonshift drives Unity's UI and match clock, and schedules one local model request at a time. Every generated tactical move is independently checked. Neither dialogue nor Ollama can decide a winner or invent a game action.

OllamaProvider calls only numeric loopback. Public dialogue receives the public table and a bounded inclination from its speaker's own memory. A private reply additionally sees only that speaker's human-to-NPC conversation. Private message text is not added to the public transcript, prompts for other agents, or saved trace logs. Match chat is in-memory, not protected by OS isolation or encryption.

MoonTrace stores bounded per-match decision summaries, public game events, roles, and selected private game facts. These local logs contain spoilers. The files are intentionally not included in this repository.

The live log screen currently exposes these spoilers during play. The role visibility tests exercise the match API and do not establish privacy for this screen.
