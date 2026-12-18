# Developing Userland

## Install on Linux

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
node tests/run-all.cjs           # every group (9), one at a time
node tests/run-all.cjs levels ui # some groups
```

| Group | Checks |
| --- | --- |
| `levels` | Area 1 the way a newcomer plays it, with real keys: the welcome, the goal line, walking, bumping into an obstacle before learning its command, wrong answers and a typo, Esc back to walking, each shrine teaching its command, the three seals, the gate (misspelt, then `cd garden`), the Glitch's three rounds, the area card and its man-page links, the Command Book, Esc for the menu; then areas 2 to 10 in order (`areas-test.cjs`): the On-to button, every shrine, a wrong answer, every obstacle, the gate, the boss's three rounds and each area card |
| `area1` (by name only) | The lock-plate area start to finish: the welcome, no command or typing buttons, README by keyboard, root's chest, door.sh (wrong locks say why; your run lock opens it, with `chmod u+x`), the incident with no steps, its clues, deploy.sh's cause and the group's run lock, the gate's row question, the end card and its question, the comeback question, the book; tap to use; everyone's run lock as a mistake that comes back |
| `areas` (by name only) | Areas 2 to 10 on their own, from a fresh game (the `levels` group plays them too) |
| `legibility` (by name only) | The legibility sweep on its own (the `ui` group runs it too) |
| `booth` | Attract screen, the booth route (area 1) to the end card and its question, initials and the top 10, idle reset, the staff PIN |
| `demo` | Attract mode: `?demo=1` starts a real new game within seconds (the hero walks, learns pwd at its shrine and answers the ghost) with the DEMO label, `label=0` hides it, a key or a click goes back to the title without starting a game, nothing is saved, it is silent with sound on, 20 s idle on the title starts it, Pause motion keeps it from starting by itself |
| `ui` | Keys in the pop-up box (letters type and never trigger game keys, Enter runs, Tab completes, Up recalls, the arrows walk while it is closed, Esc goes back to walking then opens the menu, and the key that closes a screen never reaches the box), clicking a file, hint, book, menu, theme and motion that persist, reduced motion, saves across reloads; then every screen of every area (talk box, pager, gates, bosses, all ten area cards with answered questions, menus, settings, pad, booth) in dark and light, on a desktop and a phone, checked for text contrast (WCAG 4.5:1, 3:1 for large text, over a dark and a light world where a label has no backing), text cut off or faded, and labels that cover each other, plus every world label of every area on a phone (`legibility-test.cjs`) |
| `controls` | Every button on every screen clicked with the mouse (title, settings, menu, hint, book, the pad, a shrine's box and its buttons, the Command Book, the area card, save (through the end card) and start over, booth end, staff and PIN), Esc on every screen, and the music and sound effects measured at the speakers |
| `gamepad` | Stick, d-pad, A, B, Start on a standard gamepad; A opens a shrine's box, typing a command, B and Esc |
| `offline` | The CSP, no network, file size, and the QR codes against the reference encoder |
| `sizes-dark`, `sizes-light` | 8 screen sizes from 390×844 to 2560×1440, every screen (a shrine's box, an obstacle's question, a wrong answer, the Glitch, the Command Book, the area card, the end cards), with and without the pad: nothing off the edge, clipped, too small or missing a glyph |

`world`, `guide`, `bazaar` and `area1` test the old regions and the lock plates, which area 1 walls off. They aren't in the default run: what they test is walled off until those areas are rebuilt.

Screenshots go to `~/.cache/userland-build/shots` (set `USERLAND_SHOTS` for another folder) and are scaled with ImageMagick 7's `magick` (`MAGICK=convert` for ImageMagick 6). On a slow machine, `USERLAND_PRESS_MS=n` holds each key press and click for n ms, so Unity sees it even at a low frame rate: Unity reads input once a frame, and an instant press can fall between two frames. CI sets it to 150. `USERLAND_GL_ARGS` replaces the WebGL flags (SwiftShader by default); CI uses Mesa's lavapipe (`--use-angle=vulkan --enable-features=Vulkan --ignore-gpu-blocklist` with `VK_ICD_FILENAMES` pointing at lavapipe's `lvp_icd` file), several times faster than SwiftShader on a small machine.

## In CI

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

## Docs

- [`how-to-play.md`](how-to-play.md): the ten areas, the pop-up box, every control, booth mode.
- [`facts.md`](facts.md): every fact and its source.
- [`beginner-ladder.md`](beginner-ladder.md): the order the commands are taught in.
- [`region-2-bazaar.md`](region-2-bazaar.md): the Package Bazaar.
- [`security.md`](security.md): the OWASP review.
- [`../NOTICE.md`](../NOTICE.md): fonts, the Unity runtime, art and music.

## Contribute

Small pull requests are easiest to review: one idea per pull request. See [`CONTRIBUTING.md`](../CONTRIBUTING.md) for the house rules (one offline file, every fact checked, original work only).

**Help wanted:** a new region of the file system, puzzles for a command, 3D props built from shapes, hints and lessons.

**Found a bug?** Open an issue with what you did, what you expected and what happened, plus your browser and screen size. A screenshot helps.
