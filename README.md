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

You are a freshly started process in someone's home directory. Commands are your tools: each one you find opens new ground. `cat` reads the stones, `kill` stops runaway processes, `ls -a` shows the hidden path, `chmod +x` makes a bridge script run, and `cd` takes you back to places you've been.

The first dungeon is the Unit Vault (systemd): start units in the right order, read the journal, and calm the hung daemon at the bottom. Then the Package Bazaar (`/usr`) opens: ask the RPM database what is installed with `rpm`, then find, install, undo and clean up packages with `dnf`, until `dnf autoremove` clears the hydra of orphaned libraries. See [`docs/region-2-bazaar.md`](docs/region-2-bazaar.md).

Adventure · Linux, RHEL · 20+ minutes · 1 player · keyboard, mouse, touch or gamepad.

## What you'll learn

- Shell basics: reading files with `cat`, listing hidden files with `ls -a`, moving around with `cd`
- Processes and signals: `kill`, TERM and KILL
- Permissions: `chmod +x` to make a script run
- systemd units: starting them in the right order and reading the journal
- Packages: `rpm -q` and `rpm -qf`, then `dnf search`, `install`, `history`, `undo`, `provides` and `autoremove`

Every Linux and RHEL fact the game teaches is checked against docs.redhat.com or the man pages; see [`docs/facts.md`](docs/facts.md). The ability book links each command to its source.

## How to play

Open `userland.html` in Chrome, Edge or Firefox. It's one offline file: no network, no install.

**Your goal:** find the eight commands, reach the Unit Vault and get the stuck service, hungd, running again. Then clean up the Package Bazaar with `rpm` and `dnf`. A new game opens with a short welcome that says so. After that, the **Goal box** at the top always shows what to do next. A yellow marker shows where to go, and an arrow at the edge of the screen points the way when the spot is off screen. Each command you find comes with a short lesson: what the command does, then how to try it here.

**Easy** (the default) puts the exact command in the Goal box, and its **Type it for me** button fills it into the prompt. Runaway programs only bump you, and they move slower. **Expert** (Settings → Difficulty) shows only the goal, and runaways cost memory. You can also click or tap where you want to walk, and click a runaway to put its `kill` command in the prompt.

| Key | Does |
| --- | --- |
| Arrows / WASD | Move |
| E | Use what you face (read, open, talk) |
| Space | Throw TERM (after you find `kill`) |
| Enter or / | Type a command; Tab completes, Up recalls |
| Q or Tab | The commands that fit here |
| B | Your ability book (what each command does, with its doc link) |
| H | A hint: a question, then a nudge, then the answer |
| L | Light or dark |
| M | Pause motion |
| Esc | Menu |

| Input | How |
| --- | --- |
| Mouse | Click or tap where you want to walk; click a runaway to put its `kill` command in the prompt |
| Touch | An on-screen pad |
| Gamepad | A uses, X throws, Y opens the command list, Start opens the menu |

Three save slots.

### Booth mode

`userland.html?booth` (or the **Userland Booth** launcher) runs a 3-minute route for events: an attract screen, then cat, kill, ls -a and the forking copies, then an end card with today's top 10. It goes back to the attract screen after a minute without input and saves no games. **Ctrl+Alt+S** opens the staff menu (reset the board, set a 4-digit PIN, leave booth mode).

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
node tests/run-all.cjs           # every group (10), one at a time
node tests/run-all.cjs world ui  # some groups
```

| Group | Checks |
| --- | --- |
| `world` | The whole first region and the Unit Vault, start to finish, through the commands a player types |
| `guide` | A new player who does only what the Goal box says finishes both regions; the welcome, lessons, click to kill, click to walk, Easy and Expert |
| `bazaar` | The Package Bazaar start to finish through typed commands: rpm -q, rpm -qf, dnf search, install (with its dependency), history and undo, provides, kill splitting an orphan, autoremove, the done card and saves |
| `booth` | Attract screen, the booth route to the end card, initials and the top 10, idle reset, the staff PIN |
| `ui` | Keys, prompt (Tab, history), command list, hint, book, menu, theme and motion that persist, reduced motion, saves across reloads |
| `controls` | Every button on every screen clicked with the mouse (title, settings, menu, hint, book, the pad, dialogs, the command list, save and start over, booth end, staff and PIN), Esc on every screen, and the music and sound effects measured at the speakers |
| `gamepad` | Stick, d-pad, A, B, X, Y and Start on a standard gamepad, plus Space and Tab |
| `offline` | The CSP, no network, file size, and the QR codes against the reference encoder |
| `sizes-dark`, `sizes-light` | 8 screen sizes from 390×844 to 2560×1440, every screen (the Bazaar's lair and done card too), with and without the pad: nothing off the edge, clipped, too small or missing a glyph |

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
