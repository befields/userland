<div align="center">

<a href="https://befields.github.io/arcade-remix/#play=userland"><img src="docs/screenshots/home-night.webp" alt="Userland: a glowing 3D home directory at night, the process standing by the README stone, the Goal box at the top and the shell prompt at the bottom" width="800"></a>

# Userland

**A small adventure inside a Linux system, where real commands are your items.**

[![Play in your browser](https://img.shields.io/badge/play-in_your_browser-37a3a3)](https://befields.github.io/arcade-remix/#play=userland)
[![Licence: Apache-2.0](https://img.shields.io/badge/licence-Apache--2.0-blue)](LICENSE)
[![One HTML file](https://img.shields.io/badge/one-HTML_file-555)](userland.html)
[![Works offline](https://img.shields.io/badge/works-offline-2e7d32)](docs/security.md)
[![CI](https://github.com/befields/userland/actions/workflows/ci.yml/badge.svg)](https://github.com/befields/userland/actions/workflows/ci.yml)
[![CodeQL](https://github.com/befields/userland/actions/workflows/codeql.yml/badge.svg)](https://github.com/befields/userland/actions/workflows/codeql.yml)
[![Security](https://github.com/befields/userland/actions/workflows/security.yml/badge.svg)](https://github.com/befields/userland/actions/workflows/security.yml)
[![OpenSSF Scorecard](https://api.scorecard.dev/projects/github.com/befields/userland/badge)](https://scorecard.dev/viewer/?uri=github.com/befields/userland)

### [▶ Play now](https://befields.github.io/arcade-remix/#play=userland)

</div>

## What it is

**Inside Linux.** You walk around inside a Linux system, and Linux ideas are things you can touch. Nothing is typed. The game is built one area at a time; Area 1 is ready.

**Area 1, Home: who can use a file.** Every file wears a lock plate: three rows (the owner, the file's group, everyone else) of three locks (read, write, run). Read the README, find that root's chest won't open for you, open the smallest lock that lets you run your own `door.sh`, then fix a teammate's script during an incident with no steps given, and pass the gardeners' gate by working out which row is yours. Each plate shows the real `ls -l` line, and each lock you open shows the real `chmod` command.

Area 2 (the garden: processes) is being built. The earlier command-line regions (the Unit Vault and the Package Bazaar) are still in the code but walled off; see [`docs/inside-linux-plan.md`](docs/inside-linux-plan.md).

Adventure · Linux, RHEL · about 10 minutes for Area 1 · 1 player · keyboard, mouse, touch or gamepad.

## What you'll learn

The title screen says it in one line: who can use a file on Linux.

- A file has an owner and a group, and `ls -l` shows its mode, such as `-rwxr-x---`
- Linux checks one row: the owner's if you own the file, else the group's if you're in its group, else everyone's
- Read, write and run are separate locks; running a script needs its run lock (`chmod u+x`, `g+x`, `o+x`)
- Open the smallest lock that works: everyone's run lock also works, and counts as a mistake
- The area ends with an **incident**: a teammate gets Permission denied, the Goal box gives no steps, and you find out why from the clues

A wrong lock or answer says why on the plate, and the same idea comes back later as a question. The end card lists what you can now do, what you missed with the right answer and why, the real commands and where they're documented.

Every Linux fact the game teaches is checked against the man pages; see [`docs/facts.md`](docs/facts.md). The ability book lists each idea with its real `chmod` line.

## How to play

Open `userland.html` in Chrome, Edge or Firefox. It's one offline file: no network, no install.

**Your goal:** get through Area 1, Home. A new game opens with a short welcome. After that, the **Goal box** at the top always shows what to do next, a yellow marker shows where to go, and an arrow at the edge of the screen points the way when the spot is off screen.

**You never type.** Walk up to a stone, chest or sign and press E or Space (or tap it), and its lock plate opens. Click a shut lock (`-`) to open it, or pick an answer. Movement goes one tile per press; hold a direction to keep walking, click or tap where you want to go, or tap a thing to walk up to it and use it. The thing you'd use is labelled **E**.

**Easy** (the default) and **Expert** (Settings → Difficulty) teach the same way: why on the plate, questions later, the teaching end card.

| Key | Does |
| --- | --- |
| Arrows / WASD | Move one tile per press (hold to keep walking) |
| E or Space | Use the thing next to you: open its lock plate, read it, talk |
| Enter | Press the focused button on a plate or card |
| B | Your ability book (each idea with its real command) |
| H | A hint: a question, then a nudge, then the answer |
| L | Light or dark |
| M | Pause motion |
| Esc | Close a plate, or the menu |

| Input | How |
| --- | --- |
| Mouse | Click or tap where you want to walk; click a thing to walk up to it and use it; click a lock to open it |
| Touch | An on-screen pad |
| Gamepad | A uses and presses the focused button, B closes, Start opens the menu |

Three save slots.

### Booth mode

`userland.html?booth` (or the **Userland Booth** launcher) runs a 3-minute route for events: an attract screen, then Area 1 (README, root's chest, door.sh, the incident and the gate, with the same why messages), then an end card with one question about what you played, a short recap and today's top 10. It goes back to the attract screen after a minute without input and saves no games. **Ctrl+Alt+S** opens the staff menu (reset the board, set a 4-digit PIN, leave booth mode).

## Screenshots

<table>
  <tr>
    <td><img src="docs/screenshots/title.webp" alt="The title screen: three save slots, How to play, Ability book and Settings over the night-time world"></td>
    <td><img src="docs/screenshots/home-day.webp" alt="The home directory in the light look, after ls -a has shown the hidden path"></td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/package-bazaar.webp" alt="The lair of orphaned libraries in /usr/lib64, with rpm -q libmoss in the shell"></td>
    <td><img src="docs/screenshots/ability-book.webp" alt="The ability book: cat, kill, ls, chmod and cd, each with its usage and man page link"></td>
  </tr>
</table>

## Run it

Open `userland.html` in a browser. To install it on Linux:

```bash
tools/install-linux.sh
```

copies the game to `~/Games/Userland` and adds **Userland** and **Userland Booth** to the app launcher (plus **Userland (native)** when the native build exists).

## Build

Needs Unity 6000.7.0f1 with the WebGL (and, for `--linux`, Linux) modules, Node.js 22+, Python 3 and Chrome.

```bash
npm ci
node tools/build.mjs            # maps, Unity WebGL build, pack into userland.html
node tools/build.mjs --linux    # also the native Linux build in build/linux/
```

## Test

```bash
node tests/run-all.cjs           # every group (8), one at a time
node tests/run-all.cjs area1 ui  # some groups
```

| Group | Checks |
| --- | --- |
| `area1` | Area 1 start to finish the way a player plays it: the welcome, no command or typing buttons, README by keyboard, root's chest, door.sh (wrong locks say why; your run lock opens it, with `chmod u+x`), the incident with no steps, its clues, deploy.sh's cause and the group's run lock, the gate's row question, the end card and its question, the comeback question, the book; tap to use; everyone's run lock as a mistake that comes back |
| `booth` | Attract screen, the booth route (Area 1) to the end card and its question, initials and the top 10, idle reset, the staff PIN |
| `ui` | Keys (E and Space use, Enter presses, Esc closes, Enter and Q open nothing in play), the arrows never caught by the UI, hint, book, menu, theme and motion that persist, reduced motion, saves across reloads |
| `controls` | Every button on every screen clicked with the mouse (title, settings, menu, hint, book, the pad, dialogs, a plate, the done card's question, a question card, save (through the end card) and start over, booth end, staff and PIN), Esc on every screen, and the music and sound effects measured at the speakers |
| `gamepad` | Stick, d-pad, A (open a plate, press its button), B, Start on a standard gamepad; X, Y, Tab and / open nothing; Space uses |
| `offline` | The CSP, no network, file size, and the QR codes against the reference encoder |
| `sizes-dark`, `sizes-light` | 8 screen sizes from 390×844 to 2560×1440, every screen (plates, the incident, a question card, the end cards), with and without the pad: nothing off the edge, clipped, too small or missing a glyph |

`world`, `guide` and `bazaar` test the old command-line regions, which Inside Linux walls off. They aren't in the default run; `node tests/run-all.cjs world` still runs one by name.

Screenshots go to `~/.cache/userland-build/shots` (set `USERLAND_SHOTS` for another folder) and are scaled with ImageMagick 7's `magick` (`MAGICK=convert` for ImageMagick 6). On a slow machine, `USERLAND_PRESS_MS=n` holds each key press and click for n ms, so Unity sees it even at a low frame rate: Unity reads input once a frame, and an instant press can fall between two frames. CI sets it to 150. `USERLAND_GL_ARGS` replaces the WebGL flags (SwiftShader by default); CI uses Mesa's lavapipe (`--use-angle=vulkan --enable-features=Vulkan --ignore-gpu-blocklist` with `VK_ICD_FILENAMES` pointing at lavapipe's `lvp_icd` file), several times faster than SwiftShader on a small machine.

### In CI

CI runs everything on every pull request and every push to main, on GitHub-hosted runners: every test group above in headless Chrome with software WebGL (Mesa's lavapipe; one job per group), and the security scans (CodeQL for the JavaScript, the C# and the workflows, dependency review and a gitleaks secret scan; an OWASP ZAP baseline scan of the game runs on pushes to main and weekly).

**What CI doesn't rebuild:** the Unity player. Building it needs the Unity editor and a Unity licence, which GitHub-hosted runners don't have, so CI never compiles `game/`. The tests run against the committed `userland.html`, the same file players get. What the repository's own tools make is rebuilt and checked: CI redraws the maps with `tools/maps/make-maps.py`, takes the Unity build back out of `userland.html` with `tools/unpack-web.mjs`, packs it again with `tools/pack-web.mjs`, and fails if the maps or `userland.html` differ from what's committed (if only the gzip bytes differ, because the runner's Node has a different zlib, it compares the page and every unpacked part instead). So after changing anything in `game/`, run `node tools/build.mjs` and commit the new `userland.html` with the change.

## How it's made

The whole game is built from code at runtime: the maps are ASCII files written by `tools/maps/make-maps.py`, the world and every model are 3D, built from the map and simple shapes in `World3D.cs` (lit and glowing in the style of Cluster Crossing, with a night and a day look), the music is synthesized in `Synth.cs`, and the interface is UI Toolkit built in `GameHud.cs`. `tools/pack-web.mjs` turns Unity's WebGL output into the single file.

```
userland.html          the game, one offline file
game/                  the Unity 6 project
  Assets/Scripts/      Game, GameShell, GameHud, GameGuide, World3D, Synth, Content, ...
  Assets/Shaders/      the world shader and the glow pass
  Assets/Resources/    maps, materials, UI styles, Red Hat fonts
tools/                 build.mjs, pack-web.mjs, unpack-web.mjs, install-linux.sh, maps/make-maps.py
.github/, .zap/        CI and security workflows, Dependabot settings, OWASP ZAP rules
web/shell.html         the page the WebGL build is packed into
tests/                 the headless test groups (run-all.cjs)
docs/                  facts, the Package Bazaar, the security review, screenshots
icon/                  the app icon
```

### Docs

- [`docs/facts.md`](docs/facts.md): every fact and its source.
- [`docs/region-2-bazaar.md`](docs/region-2-bazaar.md): the Package Bazaar.
- [`docs/security.md`](docs/security.md): the OWASP review.
- [`NOTICE.md`](NOTICE.md): fonts, the Unity runtime, art and music.

## Contribute

Small pull requests are easiest to review: one idea per pull request. See [`CONTRIBUTING.md`](CONTRIBUTING.md) for the house rules (one offline file, every fact checked, original work only).

**Help wanted:**

- A new region of the file system
- Puzzles for a command
- 3D props built from shapes
- Hints and lessons

**Found a bug?** Open an issue with what you did, what you expected and what happened, plus your browser and screen size. A screenshot helps.

## Part of the Red Hat Arcade Remix

Userland is one of the games in the [Red Hat Arcade Remix](https://befields.github.io/arcade-remix/), free browser games about Red Hat and open source technology. Every game is one offline HTML file and open for contributions. The arcade's code is at [github.com/befields/arcade-remix](https://github.com/befields/arcade-remix).

## Licence

Apache License 2.0 for the code, original art, music, sound effects, levels and text (see [`LICENSE`](LICENSE)). These are not covered by it and keep their own terms, as listed in [`NOTICE.md`](NOTICE.md):

- the Red Hat fonts (Red Hat Display, Red Hat Text and Red Hat Mono, embedded unchanged), under the SIL Open Font License 1.1 with Reserved Font Name "Red Hat" (see [`licenses/`](licenses/));
- the Unity runtime inside `userland.html` and the native Linux build, which is Unity Technologies' software used under the Unity Editor Software Terms and isn't covered by any license of this repository. "Unity" is a trademark of Unity Technologies.

To help, see [`CONTRIBUTING.md`](CONTRIBUTING.md).
