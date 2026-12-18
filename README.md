<div align="center">

<a href="https://befields.github.io/arcade-remix/#play=userland"><img src="docs/screenshots/title.webp" alt="The Userland title screen over the night-time 3D home folder: You'll learn Linux from the very first command, three empty save slots with New game buttons, and How to play, Command Book and Settings" width="800"></a>

# Userland

**A small adventure inside a Linux system, where real commands are your items.**

[![Play in your browser](https://img.shields.io/badge/play-in_your_browser-37a3a3)](https://befields.github.io/arcade-remix/#play=userland)
[![Licence: Apache-2.0](https://img.shields.io/badge/licence-Apache--2.0-blue)](LICENSE)
[![One HTML file](https://img.shields.io/badge/one-HTML_file-555)](userland.html)
[![Works offline](https://img.shields.io/badge/works-offline-2e7d32)](docs/security.md)

### [▶ Play now](https://befields.github.io/arcade-remix/#play=userland)

</div>

## What it is

Learn Linux from your very first command, no terminal experience needed. You're a freshly started process wandering a glowing 3D home folder: shrines teach you commands, odd locals ask you questions, and only the right command answers them. Ten areas take you from `whoami` to systemd services, each in the real folder where that part of Linux lives, all the way to the owner's vault.

## What you'll learn

- **Who and where you are:** `whoami`, `pwd`, `ls`, `cd`, hidden files, `cd ..` and `cd ~`.
- **Reading and looking things up:** `cat`, `less`, `head`, `man` and `--help`.
- **Making and changing files:** `mkdir`, `touch`, `cp`, `mv`, `rm`, owners and `chmod`.
- **Finding things in logs:** `grep`, `wc -l`, `sort`, pipes and wildcards.
- **Software, processes and services:** `sudo`, `dnf`, `ps`, `top`, `kill`, `systemctl` and `journalctl`.

Every command and claim is checked against its man page ([`docs/facts.md`](docs/facts.md)).

## How to play

| Action | Keyboard | Mouse, touch, gamepad |
| --- | --- | --- |
| Walk | Arrows or WASD | Click a spot, the on-screen pad, the stick |
| Use a shrine, an obstacle or a gate | Walk into it, or E | Walk into it, gamepad A |
| Run a command in the box | Type, then Enter (Up recalls, Tab completes) | |
| Close the box and walk on | Esc | Gamepad B |
| Command Book / where next / menu | B / ? / Esc | On-screen buttons |

**Goal:** in each area, learn the commands at the shrines, answer the obstacles to break the gate's seals, then beat the boss's three questions. Three save slots; `userland.html?booth` runs a 3-minute route for events. The ten areas, every control and booth mode: [`docs/how-to-play.md`](docs/how-to-play.md).

**Demo:** leave the title alone for 20 seconds and the game plays itself for about 39 seconds: a scripted player walks to the pwd shrine, the ghost, the whoami shrine and the guard, and types each answer, then the title comes back. Any key, click, tap, gamepad button or stick move ends it (that input does nothing else). It saves nothing, makes no sound, and never starts by itself with Motion off. `userland.html?demo=1` starts it after 2 seconds and loops it; `&label=0` hides the DEMO label.

## Screenshots

<table>
  <tr>
    <td align="center" width="33%"><img src="docs/screenshots/gameplay.webp" alt="Area 1, the home folder: the process stands on the path between shrines for whoami, ls and cd, a lost ghost, a sealed crate and the gatekeeper, under the goal line Break the 3 seals on the garden gate, seals 0/3, commands 0/4"><br><sub>Walk the home folder</sub></td>
    <td align="center" width="33%"><img src="docs/screenshots/learning.webp" alt="The Shrine of pwd box: what pwd (print working directory) does, the typed command pwd, its output /home/you, what that path means, and Learned! pwd is in your Command Book"><br><sub>Shrines teach one command each</sub></td>
    <td align="center" width="33%"><img src="docs/screenshots/results.webp" alt="The Area 2 clear card: what you can now do (ls -a, cd .., cd ~, clear), one question about where cd .. takes you, the real commands with their man page links, and On to area 3"><br><sub>Every area ends on what you can now do</sub></td>
  </tr>
</table>

## Editions

One edition.

## Run, build, test

Open `userland.html` in Chrome, Edge or Firefox: one offline file, no network, no install. Building needs Unity 6000.7.0f1 with the WebGL module, Node.js 22+, Python 3 and Chrome.

```bash
tools/install-linux.sh           # install the game and its launchers on Linux
npm ci
node tools/build.mjs             # maps, Unity WebGL build, pack into userland.html
node tools/build.mjs --linux     # also the native Linux build in build/linux/
node tests/run-all.cjs           # every test group in headless Chrome, one at a time
node tests/run-all.cjs levels ui # some groups
```

CI runs every test group and the security scans on every pull request. What each group checks, how CI handles the Unity build and how the game is made: [`docs/development.md`](docs/development.md). To help, read [`CONTRIBUTING.md`](CONTRIBUTING.md).

## Part of the Arcade Remix

Userland is one of the free browser games in the [Red Hat Arcade Remix](https://befields.github.io/arcade-remix/).

## Credits and license

Created by Benny Fields, with the help of AI tools.

Apache License 2.0 for the code, original art, music, sound effects, levels and text (see [`LICENSE`](LICENSE)). These are not covered by it and keep their own terms, as listed in [`NOTICE.md`](NOTICE.md):

- the Red Hat fonts (Red Hat Display, Red Hat Text and Red Hat Mono, embedded unchanged), under the SIL Open Font License 1.1 with Reserved Font Name "Red Hat" (see [`licenses/`](licenses/));
- the Unity runtime inside `userland.html` and the native Linux build, which is Unity Technologies' software used under the Unity Editor Software Terms and isn't covered by any license of this repository. "Unity" is a trademark of Unity Technologies.
