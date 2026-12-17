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

**Learn Linux from your very first command.** For people who have never used a terminal. Each level adds a few real commands on top of the last, in the order beginner courses teach them (see [`docs/beginner-ladder.md`](docs/beginner-ladder.md)). Levels 1 to 3 are ready; levels 4 to 10 are planned.

**The mission: get into the owner's vault.** The owner of this computer vanished and locked their last file in a vault in the back wall of a hidden folder. Level 1: the house is dark; walk to the glowing terminal, and every command you run turns more lights on (all on, and the garden gate opens). Level 2: fog covers every place you haven't mapped; walk or `cd` into each one, and find the hidden one where the vault is. Level 3: the owner's three notes open the vault; walk in and read their last file to win. A line under the mission always shows the objective and how far along you are (lights 3 of 6, places 2 of 3, notes 1 of 3).

| Level | You learn | Commands |
| --- | --- | --- |
| 1. Wake up | What a terminal and a command are; who and where you are | `whoami`, `pwd`, `clear` |
| 2. Explore | Folders, files, paths, home and hidden names | `ls`, `ls -a`, `cd DIR`, `cd ..`, `cd` |
| 3. Read the notes | Reading short and long files | `cat`, `less`, `head` |

Adventure · Linux · about 10 minutes for levels 1 to 3 · 1 player · keyboard (mouse, touch and gamepad for the rest).

## What you'll learn

Every new command is three short beats in the coach card at the top: **Learn** (what it does, in one sentence, and exactly what to type), **Try** (press Enter to open the terminal at the bottom and type it, or tap **Type it for me** and press Enter), **See** (what happened, explained). After a few commands, a **challenge** asks for a result without showing the command; **Hint** gives a clue, then the answer. An answer you needed comes back later as a question, and each level ends on a card with what you can now do, one question, and the real commands with their man pages.

Every command and claim is checked against its man page; see [`docs/facts.md`](docs/facts.md).

The lock-plate area (who can use a file) becomes level 7, and the old Unit Vault and Package Bazaar become levels 8 to 10. Their code is still here, walled off.

## How to play

Open `userland.html` in Chrome, Edge or Firefox. It's one offline file: no network, no install.

**Your goal:** get into the vault (levels 1 to 3). The card at the top always says what to do next: walk to the yellow marker, or press Enter and type the command it shows. After the card explains what happened, press Enter (or Next) to go on.

Every place in the world is a folder: walking into the garden is the same as `cd garden`, and the top bar shows where you are.

| Key | Does |
| --- | --- |
| Arrows or WASD | Walk (also: click a spot, the on-screen pad, a gamepad) |
| Enter | Open the terminal; in the terminal, run the command |
| Enter (after the card explains) | Next step |
| Esc | In the terminal: back to walking. While walking: menu |
| Up / Down, in the terminal | Earlier commands |
| Tab, in the terminal | Complete a file or folder name |
| In `less` | Space down a screen, b back, arrows a line, q quit |

The **?** button gives a hint and **Book** lists what you've learned.

Three save slots.

### Booth mode

`userland.html?booth` (or the **Userland Booth** launcher) runs a 3-minute route for events: an attract screen, then levels 1 to 3, then an end card with one question about what you played, a short recap and today's top 10. It goes back to the attract screen after a minute without input and saves no games. **Ctrl+Alt+S** opens the staff menu (reset the board, set a 4-digit PIN, leave booth mode).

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
node tests/run-all.cjs levels ui # some groups
```

| Group | Checks |
| --- | --- |
| `levels` | Levels 1 to 3 the way a newcomer plays them, with real keys: the welcome, the arrow keys walking to the marker, Enter opening the terminal, walking into folders, a typo's friendly note, Type it for me, every step's explanation, challenges without commands, Hint twice and the comeback question, `less` with Space, b and q, `head`, the level cards and their man-page links, the book, a later command and `cd` outside home refused, Esc back to walking, then Esc for the menu |
| `area1` (by name only) | The lock-plate area start to finish: the welcome, no command or typing buttons, README by keyboard, root's chest, door.sh (wrong locks say why; your run lock opens it, with `chmod u+x`), the incident with no steps, its clues, deploy.sh's cause and the group's run lock, the gate's row question, the end card and its question, the comeback question, the book; tap to use; everyone's run lock as a mistake that comes back |
| `booth` | Attract screen, the booth route (levels 1 to 3) to the end card and its question, initials and the top 10, idle reset, the staff PIN |
| `ui` | Keys in the terminal (letters type and never trigger game keys, Enter runs, Tab completes, Up recalls, the arrows walk while the terminal is closed, Esc goes back to walking then opens the menu, and the key that closes a screen never reaches the terminal), clicking a file, hint, book, menu, theme and motion that persist, reduced motion, saves across reloads |
| `controls` | Every button on every screen clicked with the mouse (title, settings, menu, hint, book, the pad, the coach card's Type it for me and Next, the level card's question and next-level button, a question card, save (through the end card) and start over, booth end, staff and PIN), Esc on every screen, and the music and sound effects measured at the speakers |
| `gamepad` | Stick, d-pad, A, B, Start on a standard gamepad; Enter, typing, Up and Esc in the terminal |
| `offline` | The CSP, no network, file size, and the QR codes against the reference encoder |
| `sizes-dark`, `sizes-light` | 8 screen sizes from 390×844 to 2560×1440, every screen (the coach card's steps and challenge, `less`, a level card, a question card, the end cards), with and without the pad: nothing off the edge, clipped, too small or missing a glyph |

`world`, `guide`, `bazaar` and `area1` test the old regions and the lock plates, which the beginner levels wall off. They aren't in the default run: what they test is walled off until those levels are rebuilt.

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
