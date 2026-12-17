# Userland: security review

Reviewed 2026-12-14 against OWASP Top 10:2025 and ASVS 5.0 (the parts that apply to an offline, single-file browser game). Userland has no server, no accounts and no network calls; the risks are in what it stores on the player's machine, what it shows, and what the booth's staff PIN protects.

## What the game is

- `userland.html`: one file. Unity's WebGL runtime, the game's code (WebAssembly) and its data are gzipped and base64-encoded inside the page, unpacked in the browser with `DecompressionStream` into `blob:` URLs, and started from there.
- A native Linux build (`build/linux/`) of the same code, installed only when built.
- It reads and writes the browser's `localStorage` (or Unity's PlayerPrefs in the native build): `userland-settings` (difficulty, theme, motion, pad, sound), `userland-slot-1..3` (saves), `userland-booth` (today's top 10, the staff PIN's salt and hash, the lockout time).

## Findings

| # | Area (OWASP 2025 / ASVS 5.0) | Finding | Status |
| --- | --- | --- | --- |
| 1 | A05 Injection / V1 encoding | Everything the player types (commands at the prompt, initials) and everything read back from storage is shown in UI Toolkit labels with rich text turned off (`enableRichText = false` on every Label and Button), so no markup is ever interpreted. There is no HTML DOM output from game data at all. | Fixed by design |
| 2 | A05 Injection | The game's "shell" is a parser over the game's own world: it never runs a real command, touches a real file or calls `eval`. Unknown verbs answer `bash: X: command not found`. The prompt is limited to 120 characters. | Fixed by design |
| 3 | A08 Integrity / V2 validation | Saves and the booth board come from `localStorage`, which anyone at the machine can edit. They are parsed with `JsonUtility` into fixed types; unknown fields are ignored, a broken save starts a new game, initials are filtered to three letters A–Z, and the board keeps at most 50 rows. A tampered save can only change that player's own game. | Accepted |
| 4 | A02 Security misconfiguration / V3 web frontend | The page carries a strict CSP: `default-src 'none'`, scripts only inline plus `'wasm-unsafe-eval'` (needed to compile the WebAssembly) and `blob:` (the unpacked runtime), `connect-src blob: data:`, `base-uri 'none'`, `form-action 'none'`. No network origin is allowed at all, so even a bug can't send anything off the machine. `'unsafe-inline'` is needed because the whole game is one file; nothing user-controlled is ever written into a script. | Accepted |
| 5 | A04 Cryptographic failures / V6 authentication | The booth's staff PIN (4 digits) is stored as a salted, iterated FNV hash, and three wrong tries lock the pad for 60 seconds. This keeps curious visitors out of the booth settings; it is not real security (4 digits, a hash anyone can recompute, storage anyone can clear). The staff menu can only reset the board, change the PIN and leave booth mode, so the PIN guards nothing of value. The code says so. | Accepted |
| 6 | A01 Broken access control | Booth play writes no save slots, and the booth board is the only thing it stores. Booth mode resets to the attract screen after a minute without input, so one visitor's game isn't left for the next. | Fixed by design |
| 7 | A03 Software supply chain | The runtime is Unity 6 (6000.7.0f1) from Unity Hub; the tests use `puppeteer-core` 26.0.0 (pinned, dev only, not in the game). The game ships no third-party JavaScript. The QR encoder is Benny's own (from Gatekeeper), ported to C#, and the offline test compares its output with the original. | Accepted |
| 8 | A10 Exceptional conditions | Page errors and failed requests are watched by every test (`clean()` in `tests/lib.cjs`): a test fails on any page error or any network request. | Fixed |
| 9 | Privacy | No telemetry, analytics, accounts or network calls. Links to the docs appear as text and QR codes only; the player opens them on their own device. Initials on the booth board are the only player-provided data and never leave the machine. An online leaderboard would need its own design and security review first. | Fixed by design |
| 10 | A05 Injection / V2 validation (added 2026-12-14, the guide) | The Goal box's **Show me** button, the command builder (E, Q, Space, tapping a thing or a runaway) and its sudo switch only assemble a command line from the game's own lists (its command forms, the files, units, packages and PIDs in the world); the line goes through the same parser as typed commands (finding 2). Nothing in it comes from storage. (Updated 2026-12-16: the builder replaced putting text in the prompt.) A click on the map only starts a walk on the game's own grid. The `difficulty` setting is read as a plain string: anything but `expert` means Easy. | Fixed by design |
| 11 | A05 Injection / V2 validation (added 2026-12-14, the Package Bazaar) | `rpm` and `dnf` are more verbs of the same in-game parser (finding 2): they look names and paths up in the game's own package table (`Content.Packages`) and change only game flags. Nothing is installed, removed or queried on the real computer, and no network is used. The transaction history is kept as save flags, parsed as plain strings; a tampered save can only change that player's own game (finding 3). | Fixed by design |
| 12 | A02 Security misconfiguration / A03 supply chain (added 2026-12-15, the 3D look) | The world is now drawn in 3D: meshes and models are built in code from the game's own map files, with two small shaders in the repo (`World.shader`, and `CraftPost.shader` carried over from Benny Fields' Cluster Crossing). No textures, models or shaders are downloaded; the page's CSP and the test that fails on any network request (finding 8) are unchanged. Shadows, glow and the moving water and motes are drawn on the player's GPU only; Pause motion (M) and reduced motion stop the water, the motes and the bursts. | Fixed by design |

## How it's checked

- `tests/offline-test.cjs`: the file has the CSP, its shell links nowhere, it stays under 25 MB, and no request leaves the page.
- Every test group fails on any network request or page error.
- `tests/booth-test.cjs`: booth play saves no slot, initials are filtered, idle reset, the PIN pad appears when a PIN is set.
