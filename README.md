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

**Learn Linux from your very first command.** For people who have never used a terminal. You walk freely around a 3D home folder; there is no terminal on screen. The game follows the order beginner courses teach commands (see [`docs/beginner-ladder.md`](docs/beginner-ladder.md)). Ten areas take you from `whoami` to services, each in the real folder where that part of Linux lives, and end at the owner's vault.

**Area 1: home.** Glowing **shrines** each teach one command and add it to your **Command Book**: `whoami`, `pwd`, `ls` and `cd`. **Obstacles** around the house (a gatekeeper, a lost ghost, a sealed crate) don't tell you the command: they ask a question ("Who are you?", "Where are we?", "What's inside?"), and you answer with a command you learned somewhere else. Each answer breaks one of three **seals** on the garden gate; with all three broken, `cd garden` opens it. In the garden, **the Glitch** asks three questions in a row. Beat it and an area card sums up what you can now do, with the real commands' man pages.

| Area | You learn | Commands |
| --- | --- | --- |
| 1. Home (`/home/you`) | Who and where you are, what's in a folder, moving between folders | `whoami`, `pwd`, `ls`, `cd` |
| 2. Hidden things (the garden) | Hidden names, going up, going home | `ls -a`, `cd ..`, `cd ~`, `clear` |
| 3. The owner's notes (`~/.trash`) | Reading files: all at once, a page at a time, the first lines | `cat`, `less`, `head` |
| 4. The library of manuals (`/usr/share/man`) | Looking things up instead of guessing | `man`, `--help` |
| 5. The workshop (`/tmp`) | Making, copying, moving, renaming and deleting | `mkdir`, `touch`, `echo text > file`, `cp`, `mv`, `rm` |
| 6. The marsh of logs (`/var/log`) | Searching, counting and sorting lines; pipes; wildcards | `grep`, `wc -l`, `sort`, `\|`, `*` |
| 7. Who can use a file (`~/bin`) | Owners and permissions; running a script | `ls -l`, `chmod`, `./script` |
| 8. Software (`/usr`) | Root, and installing and removing packages | `sudo`, `dnf search`, `dnf install`, `dnf remove` |
| 9. Running programs (`/proc`) | Processes and PIDs; stopping one, politely and by force | `ps`, `top`, `kill`, `kill -9` |
| 10. Services (`/etc/systemd/system`) | Background services, starting them at boot, their logs | `systemctl status`/`start`/`stop`/`enable`, `journalctl -u` |

Every area works like area 1: shrines teach, obstacles ask, the seals open a gate (with a command), and a boss asks three questions in a row. The area card's button takes you to the next area; the Command Book (B) has a Go button too.

Adventure · Linux · about 10 minutes an area, ten areas · 1 player · keyboard (mouse, touch and gamepad for the rest).

## What you'll learn

When you walk into a shrine or an obstacle, a box pops up with everything in it: what it asks (or teaches), a prompt to type at, and the output. A wrong answer says what the command you typed actually does and nudges you; from the second miss it points to the Command Book. Esc closes the box and you walk on. The top line always says the goal and how far along you are (seals 2 of 3, commands 3 of 4).

Every command and claim is checked against its man page; see [`docs/facts.md`](docs/facts.md).

Each pop-up runs commands in the quest's own small Linux: real file names and folders, made-up files, processes, services and packages. What the game shortens or makes up is listed under "Game liberties" in [`docs/facts.md`](docs/facts.md). The old lock-plate area and the old command-line regions are still in the code, walled off.

## How to play

Open `userland.html` in Chrome, Edge or Firefox. It's one offline file: no network, no install.

**Your goal:** break the three seals on the garden gate, then beat the Glitch in the garden.

| Key | Does |
| --- | --- |
| Arrows or WASD | Walk (also: click a spot, the on-screen pad, a gamepad) |
| Walk into something, or E | Use it: a shrine, an obstacle, the gate |
| In the box: Enter | Run what you typed |
| In the box: Esc | Close it and walk on |
| In the box: Up, Tab | The last command; complete a name |
| B | Command Book |
| ? | Where to go next |
| Esc, while walking | Menu |

Three save slots.

### Booth mode

`userland.html?booth` (or the **Userland Booth** launcher) runs a 3-minute route for events: an attract screen, then area 1, then an end card with one question about what you played, a short recap and today's top 10. It goes back to the attract screen after a minute without input and saves no games. **Ctrl+Alt+S** opens the staff menu (reset the board, set a 4-digit PIN, leave booth mode).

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
| `levels` | Area 1 the way a newcomer plays it, with real keys: the welcome, the goal line, walking, bumping into an obstacle before learning its command, wrong answers and a typo, Esc back to walking, each shrine teaching its command, the three seals, the gate (misspelt, then `cd garden`), the Glitch's three rounds, the area card and its man-page links, the Command Book, Esc for the menu; then areas 2 to 10 in order (`areas-test.cjs`): the On-to button, every shrine, a wrong answer, every obstacle, the gate, the boss's three rounds and each area card |
| `area1` (by name only) | The lock-plate area start to finish: the welcome, no command or typing buttons, README by keyboard, root's chest, door.sh (wrong locks say why; your run lock opens it, with `chmod u+x`), the incident with no steps, its clues, deploy.sh's cause and the group's run lock, the gate's row question, the end card and its question, the comeback question, the book; tap to use; everyone's run lock as a mistake that comes back |
| `areas` (by name only) | Areas 2 to 10 on their own, from a fresh game (the `levels` group plays them too) |
| `legibility` (by name only) | The legibility sweep on its own (the `ui` group runs it too) |
| `booth` | Attract screen, the booth route (area 1) to the end card and its question, initials and the top 10, idle reset, the staff PIN |
| `ui` | Keys in the pop-up box (letters type and never trigger game keys, Enter runs, Tab completes, Up recalls, the arrows walk while it is closed, Esc goes back to walking then opens the menu, and the key that closes a screen never reaches the box), clicking a file, hint, book, menu, theme and motion that persist, reduced motion, saves across reloads; then every screen of every area (talk box, pager, gates, bosses, all ten area cards with answered questions, menus, settings, pad, booth) in dark and light, on a desktop and a phone, checked for text contrast (WCAG 4.5:1, 3:1 for large text, over a dark and a light world where a label has no backing), text cut off or faded, and labels that cover each other, plus every world label of every area on a phone (`legibility-test.cjs`) |
| `controls` | Every button on every screen clicked with the mouse (title, settings, menu, hint, book, the pad, a shrine's box and its buttons, the Command Book, the area card, save (through the end card) and start over, booth end, staff and PIN), Esc on every screen, and the music and sound effects measured at the speakers |
| `gamepad` | Stick, d-pad, A, B, Start on a standard gamepad; A opens a shrine's box, typing a command, B and Esc |
| `offline` | The CSP, no network, file size, and the QR codes against the reference encoder |
| `sizes-dark`, `sizes-light` | 8 screen sizes from 390×844 to 2560×1440, every screen (a shrine's box, an obstacle's question, a wrong answer, the Glitch, the Command Book, the area card, the end cards), with and without the pad: nothing off the edge, clipped, too small or missing a glyph |

`world`, `guide`, `bazaar` and `area1` test the old regions and the lock plates, which area 1 walls off. They aren't in the default run: what they test is walled off until those areas are rebuilt.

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
