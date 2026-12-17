# Userland for absolute beginners: the lesson ladder

Goal: someone who has never seen a terminal finishes the first level knowing what a command is, and each level adds a few commands on top of the last. Same look (the 3D home world), same learning machinery (why cards, comeback questions, teaching end card).

## Where the order comes from (read 2026-12-16)

Three beginner courses teach Linux in nearly the same order:

- Linux Foundation, [LFS101 Introduction to Linux](https://training.linuxfoundation.org/training/introduction-to-linux/) (for "experienced computer users who have limited or no previous exposure to Linux"): command line operations, finding documentation, processes, file operations, text editors, user environment, manipulating text, networking, bash scripting, local security.
- Red Hat, [RH124 Red Hat System Administration I](https://www.redhat.com/en/services/training/rh124-red-hat-system-administration-i) (for "IT professionals without previous Linux system administration experience"): accessing the command line, local documentation, the file-system hierarchy, managing files, editing, redirection, users and groups, file access, software with RPM, processes, services, networking, SSH.
- Ubuntu, [The Linux command line for beginners](https://ubuntu.com/tutorials/command-line-for-beginners): `pwd`, `cd`, `whoami`, then `mkdir`, `ls`, `cat`, `echo`, `>`, wildcards, `less`, then `mv`, `cp`, `rm`, then `wc`, pipes, `sort`, `man`, then `sudo`, then hidden files and `ls -a`.

## How a lesson plays (the fix for "when do I type, and what?")

All ten areas are a free-roaming quest (built 2026-12-17, replacing the first coach-card levels). There is no terminal on screen while you walk.

1. **Learn at a shrine.** Walking into a glowing shrine opens a box that says what one command does in one sentence and shows it exactly. You type it in the box and press Enter; it goes into your **Command Book**.
2. **Use it somewhere else.** Obstacles (a gatekeeper, a lost ghost, a sealed crate) ask a question, never a command: "Who are you?", "Where are we?", "What's inside?". You answer with a command you learned at a different shrine, so recall happens away from where you learned it. A wrong answer says what the command you typed really does; from the second miss the box points to the Command Book.
3. **Put it together.** Each obstacle breaks one of three seals on the garden gate; `cd garden` opens it. The Glitch in the garden asks three questions in a row (`whoami`, `pwd`, `ls`) as a mini-boss.

An area card ends the area: what you can now do, one question, and the real commands with their man pages. Typing only ever happens in the box that pops up, and the box always says what it wants.

## The ladder

| Area | You learn | Commands | In the world |
| --- | --- | --- | --- |
| 1. Home (`/home/you`) | What a command is; who and where you are; what's in a folder; moving | `whoami`, `pwd`, `ls`, `cd` | A gatekeeper, a lost ghost, a sealed crate; the garden gate; the Glitch |
| 2. Hidden things (the garden) | Hidden names, going up, going home (`~`), a clean screen | `ls -a`, `cd ..`, `cd ~`, `clear` | A mole, a climber, a pigeon; the hedge to `.cache`; the Shade |
| 3. The owner's notes (`~/.trash`) | Reading files, long files, the start of a file | `cat`, `less`, `head` | A bird, an archivist, a courier; the west gate (`head -n 1 key.txt`); the Shredder (file paths) |
| 4. The library (`/usr/share/man`) | Every command explains itself | `man`, `--help` | A riddler, a clerk, a wizard; the library door (`man man`); the Babel |
| 5. The workshop (`/tmp`) | Making, copying, moving, renaming, deleting (and that `rm` has no undo) | `mkdir`, `touch`, `echo text > file`, `cp`, `mv`, `rm` | A camper, a scribe, twins, a sorter; the workshop door; the Clutter |
| 6. The marsh of logs (`/var/log`) | Searching inside files, counting, sorting, pipes, wildcards | `grep`, `wc -l`, `sort`, `\|`, `*` | A frog, a counter, a librarian, a sieve; the marsh gate (a pipe); the Bog Hydra |
| 7. Who can use a file (`~/bin`) | Owner, group, everyone; read, write, run | `ls -l`, `chmod`, `./script` | An inspector, a lamp keeper, a locksmith; the broken bridge (`./bridge.sh`); the Gatecrasher |
| 8. Software (`/usr`) | Why `sudo` exists; finding, installing and removing software | `sudo`, `dnf search`, `dnf install`, `dnf remove` | A merchant, a warden, a hoarder; the market gate (`cowsay`); the Package Hydra |
| 9. Running programs (`/proc`) | Processes, PIDs, stopping one politely or by force | `ps`, `top`, `kill`, `kill -9` | A census taker, a watchman, hog, stubborn; the process gate (thief); the Forkstorm |
| 10. Services (`/etc/systemd/system`) | Background services, now and at boot; logs | `systemctl status`, `start`, `stop`, `enable`, `journalctl -u` | A lamplighter, a night watch, a bell ringer, a doctor; the vault door; the Hung Daemon; the vault |

All ten areas are built (2026-12-17). The earlier coach-card versions of levels 1 to 3 are still in the code, walled off behind the quest.

## What happens to what exists

- The world, art, music, saves, booth mode, tests and the learning machinery all stay.
- Today's Area 1 lock plates become level 7.
- The old vault and bazaar content becomes levels 8 to 10, rewritten in the same three-beat style.
- Every command and claim is checked against its man page (man7.org) or Red Hat's documentation before it ships, and listed in `docs/facts.md`.
