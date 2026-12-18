# How to play Userland

Open `userland.html` in Chrome, Edge or Firefox. It's one offline file: no network, no install.

## The quest

**Learn Linux from your very first command.** For people who have never used a terminal. You walk freely around a 3D home folder; there is no terminal on screen. The game follows the order beginner courses teach commands (see [`beginner-ladder.md`](beginner-ladder.md)). Ten areas take you from `whoami` to services, each in the real folder where that part of Linux lives, and end at the owner's vault.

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

## The pop-up box

When you walk into a shrine or an obstacle, a box pops up with everything in it: what it asks (or teaches), a prompt to type at, and the output. A wrong answer says what the command you typed actually does and nudges you; from the second miss it points to the Command Book. Esc closes the box and you walk on. The top line always says the goal and how far along you are (seals 2 of 3, commands 3 of 4).

Every command and claim is checked against its man page; see [`facts.md`](facts.md).

Each pop-up runs commands in the quest's own small Linux: real file names and folders, made-up files, processes, services and packages. What the game shortens or makes up is listed under "Game liberties" in [`facts.md`](facts.md). The old lock-plate area and the old command-line regions are still in the code, walled off.

## Controls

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

## Demo (attract mode)

Leave the title screen alone for 20 seconds and the game plays itself for about 40 seconds: a new game where the hero learns `pwd` at its shrine, answers the lost ghost with it, learns `whoami` and answers the gatekeeper, typing each command in the pop-up box. Then the title comes back. Any key, click, tap or gamepad button ends it at once, and that press does nothing else. The demo saves nothing and is silent. With Pause motion on (M, or reduced motion in your system) it never starts by itself. `userland.html?demo=1` starts it after 2 seconds and loops it until the first input; add `&label=0` to hide the DEMO label. Booth mode keeps its own attract screen.

## Booth mode

`userland.html?booth` (or the **Userland Booth** launcher) runs a 3-minute route for events: an attract screen, then area 1, then an end card with one question about what you played, a short recap and today's top 10. It goes back to the attract screen after a minute without input and saves no games. **Ctrl+Alt+S** opens the staff menu (reset the board, set a 4-digit PIN, leave booth mode).
