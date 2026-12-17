# Userland for absolute beginners: the lesson ladder (draft for review)

Goal: someone who has never seen a terminal finishes the first level knowing what a command is, and each level adds a few commands on top of the last. Same look (the 3D home world), same learning machinery (why cards, comeback questions, teaching end card).

## Where the order comes from (read 2026-12-16)

Three beginner courses teach Linux in nearly the same order:

- Linux Foundation, [LFS101 Introduction to Linux](https://training.linuxfoundation.org/training/introduction-to-linux/) (for "experienced computer users who have limited or no previous exposure to Linux"): command line operations, finding documentation, processes, file operations, text editors, user environment, manipulating text, networking, bash scripting, local security.
- Red Hat, [RH124 Red Hat System Administration I](https://www.redhat.com/en/services/training/rh124-red-hat-system-administration-i) (for "IT professionals without previous Linux system administration experience"): accessing the command line, local documentation, the file-system hierarchy, managing files, editing, redirection, users and groups, file access, software with RPM, processes, services, networking, SSH.
- Ubuntu, [The Linux command line for beginners](https://ubuntu.com/tutorials/command-line-for-beginners): `pwd`, `cd`, `whoami`, then `mkdir`, `ls`, `cat`, `echo`, `>`, wildcards, `less`, then `mv`, `cp`, `rm`, then `wc`, pipes, `sort`, `man`, then `sudo`, then hidden files and `ls -a`.

## How a lesson plays (the fix for "when do I type, and what?")

Every new command is three short beats, always in the same place on screen:

1. **Learn:** a coach card says what the command does in one sentence and shows it exactly: `Type: ls   then press Enter`.
2. **Try:** press Enter to open the terminal bar at the bottom (Esc goes back to walking). Type the command, or tap **Type it for me** to have it filled in (you still press Enter yourself).
3. **See:** the world reacts (a hidden path appears, a door opens), and the card explains the output line by line.

After two or three new commands, a **challenge** asks for a result without giving the command ("Find the note nobody can see"). A wrong command gets a friendly card explaining what the error means, and that idea comes back later as a question. The terminal is the only place you ever type, and the coach card always says when it wants you to.

## The ladder

| Level | You learn | Commands | In the world |
| --- | --- | --- | --- |
| 1. Wake up | What a terminal, a prompt and a command are; Enter runs it | `whoami`, `pwd`, `clear` | The house is dark; walk to the glowing terminal, and each command turns more lights on; all on opens the garden gate |
| 2. Explore | Folders, files, paths, home (`~`), hidden files | `ls`, `ls -a`, `cd DIR`, `cd ..`, `cd` | Fog covers unmapped places; walking or `cd`-ing in maps them; `ls -a` reveals the path to the hidden folder with the vault |
| 3. Read the notes | Reading files, long files, the start of a file | `cat`, `less`, `head` | Three notes (one's clue is on the last line of a long file) open the vault; walk in and read the owner's file |
| 4. Help | Every command explains itself | `man`, `--help` | A library; the answer to a riddle is in a man page |
| 5. Make and tidy | Making, copying, moving, renaming, deleting (and that `rm` has no undo) | `mkdir`, `touch`, `echo text > file`, `cp`, `mv`, `rm` | Build a camp, sort a messy room |
| 6. Find | Wildcards, searching inside files, counting, pipes | `*`, `grep`, `wc -l`, `sort`, `\|` | Find the one scroll that mentions the key |
| 7. Who can use a file | Owner, group, everyone; read, write, run | `ls -l`, `chmod u+x`, `./script` | Today's lock plates come back here, now with the real commands |
| 8. The superuser and software | Why `sudo` exists; installing software | `sudo`, `dnf install`, `dnf remove` | The package market |
| 9. Running programs | Processes, PIDs, stopping one | `ps`, `top`, `kill` | Runaway creatures in the garden |
| 10. Services | Programs that run in the background; logs | `systemctl status`, `systemctl start`, `journalctl -u` | The unit vault |

Levels 1 to 3 are built (2026-12-16). Each level ends with a small incident that gives no steps, and a teaching end card.

## What happens to what exists

- The world, art, music, saves, booth mode, tests and the learning machinery all stay.
- Today's Area 1 lock plates become level 7.
- The old vault and bazaar content becomes levels 8 to 10, rewritten in the same three-beat style.
- Every command and claim is checked against its man page (man7.org) or Red Hat's documentation before it ships, and listed in `docs/facts.md`.
