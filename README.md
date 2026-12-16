# Userland

A small top-down adventure about Linux. You are a freshly started process in someone's home directory. Commands are your tools: each one you find opens new ground. `cat` reads the stones, `kill` stops runaway processes, `ls -a` shows the hidden path, `chmod +x` makes a bridge script run, and `cd` takes you back to places you've been. The first dungeon is the Unit Vault (systemd): start units in the right order, read the journal, and calm the hung daemon at the bottom. Then the Package Bazaar (`/usr`) opens: ask the RPM database what is installed with `rpm`, then find, install, undo and clean up packages with `dnf`, until `dnf autoremove` clears the hydra of orphaned libraries. See [`docs/region-2-bazaar.md`](docs/region-2-bazaar.md).

Every Linux and RHEL fact the game teaches is checked against docs.redhat.com or the man pages; see [`docs/facts.md`](docs/facts.md).

## Play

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

Touch screens get an on-screen pad; gamepads work too (A uses, X throws, Y opens the command list, Start opens the menu). Three save slots.

### Booth mode

`userland.html?booth` (or the **Userland Booth** launcher) runs a 3-minute route for events: an attract screen, then cat, kill, ls -a and the forking copies, then an end card with today's top 10. It goes back to the attract screen after a minute without input and saves no games. **Ctrl+Alt+S** opens the staff menu (reset the board, set a 4-digit PIN, leave booth mode).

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

The whole game is built from code at runtime: the maps are ASCII files written by `tools/maps/make-maps.py`, the world and every model are 3D, built from the map and simple shapes in `World3D.cs` (lit and glowing in the style of Cluster Crossing, with a night and a day look), the music is synthesized in `Synth.cs`, and the interface is UI Toolkit built in `GameHud.cs`. `tools/pack-web.mjs` turns Unity's WebGL output into the single file.

## Test

```bash
node tests/run-all.cjs           # every group (10), two at a time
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

Screenshots go to `~/.cache/userland-build/shots`.

## Docs

- [`docs/facts.md`](docs/facts.md): every fact and its source.
- [`docs/security.md`](docs/security.md): the OWASP review.
- [`NOTICE.md`](NOTICE.md): fonts, the Unity runtime, art and music.

## Licence

Apache License 2.0 for the code and original content (see `LICENSE`); the exceptions are listed in `NOTICE.md`. To help, see `CONTRIBUTING.md`.
