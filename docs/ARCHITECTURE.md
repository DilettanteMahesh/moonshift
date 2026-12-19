# Architecture

MoonMatch is the authoritative referee. It owns private roles, separate per-seat suspicion and evidence, mood, day/night timers' outcomes, ballot scoring, and the winner. Mood measures public pressure, not wolf alignment.

Moonshift drives Unity's UI and match clock, and schedules one local model request at a time. Every generated tactical move is independently checked. Neither dialogue nor Ollama can decide a winner or invent a game action.

MoonDirector calls only numeric loopback. Public dialogue receives the public table and a bounded inclination from its speaker's own memory. A private reply additionally sees only that speaker's human-to-NPC conversation. Private message text is not added to the public transcript, prompts for other agents, or saved trace logs. Match chat is in-memory, not protected by OS isolation or encryption.

MoonTrace stores bounded per-match decision summaries, public game events, roles, and selected private game facts. These local logs contain spoilers. The files are intentionally not included in this repository.
