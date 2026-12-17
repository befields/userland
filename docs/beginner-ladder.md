# Userland for absolute beginners: the lesson ladder (draft for review)

Goal: someone who has never seen a terminal finishes the first level knowing what a command is, and each level adds a few commands on top of the last. Same look (the 3D home world), same learning machinery (why cards, comeback questions, teaching end card).

## Where the order comes from (read 2026-12-16)

Three beginner courses teach Linux in nearly the same order:

- Linux Foundation, [LFS101 Introduction to Linux](https://training.linuxfoundation.org/training/introduction-to-linux/) (for "experienced computer users who have limited or no previous exposure to Linux"): command line operations, finding documentation, processes, file operations, text editors, user environment, manipulating text, networking, bash scripting, local security.
- Red Hat, [RH124 Red Hat System Administration I](https://www.redhat.com/en/services/training/rh124-red-hat-system-administration-i) (for "IT professionals without previous Linux system administration experience"): accessing the command line, local documentation, the file-system hierarchy, managing files, editing, redirection, users and groups, file access, software with RPM, processes, services, networking, SSH.
- Ubuntu, [The Linux command line for beginners](https://ubuntu.com/tutorials/command-line-for-beginners): `pwd`, `cd`, `whoami`, then `mkdir`, `ls`, `cat`, `echo`, `>`, wildcards, `less`, then `mv`, `cp`, `rm`, then `wc`, pipes, `sort`, `man`, then `sudo`, then hidden files and `ls -a`.

## How a lesson plays (the fix for "when do I type, and what?")

Area 1 is a free-roaming quest (built 2026-12-17, replacing the first coach-card levels). There is no terminal on screen while you walk.

1. **Learn at a shrine.** Walking into a glowing shrine opens a box that says what one command does in one sentence and shows it exactly. You type it in the box and press Enter; it goes into your **Command Book**.
2. **Use it somewhere else.** Obstacles (a gatekeeper, a lost ghost, a sealed crate) ask a question, never a command: "Who are you?", "Where are we?", "What's inside?". You answer with a command you learned at a different shrine, so recall happens away from where you learned it. A wrong answer says what the command you typed really does; from the second miss the box points to the Command Book.
3. **Put it together.** Each obstacle breaks one of three seals on the garden gate; `cd garden` opens it. The Glitch in the garden asks three questions in a row (`whoami`, `pwd`, `ls`) as a mini-boss.

An area card ends the area: what you can now do, one question, and the real commands with their man pages. Typing only ever happens in the box that pops up, and the box always says what it wants.

## The ladder

| Level | You learn | Commands | In the world |
| --- | --- | --- | --- |
| 1. Home | What a command is; who and where you are; what's in a folder; moving | `whoami`, `pwd`, `ls`, `cd` | Shrines teach, obstacles ask, three seals on the garden gate, the Glitch (built) |
| 2. Explore | Hidden files, paths, going up, home (`~`) | `ls -a`, `cd ..`, `cd`, `clear` | The hidden folder (planned) |
| 3. Read the notes | Reading files, long files, the start of a file | `cat`, `less`, `head` | The owner's notes and vault (planned) |
| 4. Help | Every command explains itself | `man`, `--help` | A library; the answer to a riddle is in a man page |
| 5. Make and tidy | Making, copying, moving, renaming, deleting (and that `rm` has no undo) | `mkdir`, `touch`, `echo text > file`, `cp`, `mv`, `rm` | Build a camp, sort a messy room |
| 6. Find | Wildcards, searching inside files, counting, pipes | `*`, `grep`, `wc -l`, `sort`, `\|` | Find the one scroll that mentions the key |
| 7. Who can use a file | Owner, group, everyone; read, write, run | `ls -l`, `chmod u+x`, `./script` | Today's lock plates come back here, now with the real commands |
| 8. The superuser and software | Why `sudo` exists; installing software | `sudo`, `dnf install`, `dnf remove` | The package market |
| 9. Running programs | Processes, PIDs, stopping one | `ps`, `top`, `kill` | Runaway creatures in the garden |
| 10. Services | Programs that run in the background; logs | `systemctl status`, `systemctl start`, `journalctl -u` | The unit vault |

Area 1 is built (2026-12-17). The earlier coach-card versions of levels 1 to 3 are still in the code, walled off behind the quest.

## What happens to what exists

- The world, art, music, saves, booth mode, tests and the learning machinery all stay.
- Today's Area 1 lock plates become level 7.
- The old vault and bazaar content becomes levels 8 to 10, rewritten in the same three-beat style.
- Every command and claim is checked against its man page (man7.org) or Red Hat's documentation before it ships, and listed in `docs/facts.md`.
