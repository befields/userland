# Userland: Inside Linux (plan, for review)

Status: a plan only. Nothing here is built yet. Written 2026-12-16 for review.

## The change in one line

Same world, same look, same hero. The commands go away. Each area teaches one idea about how Linux works, and you learn it by walking up to things and making one choice.

## What stays and what goes

| Stays | Goes |
| --- | --- |
| The glowing 3D world, the map, the hero (a process), the creatures, music, light and dark | The shell prompt at the bottom of the screen |
| Tile-step movement, tap to walk, E / tap / A to use | The command builder, typing, Show me |
| Goal box, marker, hints, why cards, comebacks, the teaching end card | Long lessons and command forms |
| Save slots, settings, booth mode, keyboard, touch, gamepad | Nine commands to collect |

## How every interaction works

1. Walk up to a thing. It shows **E** (or glows on touch).
2. Press E or tap it. A small **choice card** opens: what the thing is, and 2 or 3 big buttons.
3. The buttons use plain words first, with the real term underneath in small type: **Force stop** *(SIGKILL)*.
4. You see the result in the world straight away: the bridge rises, the creature freezes, the gate opens.
5. A grey footnote says what this is on a real machine, for example `chmod u+x bridge.sh`. Reading it is optional. You never type it.

Text rules: at most 3 lines on a card, at most about 12 words a line. The Goal box is one line.

## The areas (one idea each, about 4 minutes each)

| Area (place on today's map) | The idea | What you do |
| --- | --- | --- |
| 1. Home, `/home/you` | **Who can use a file** (owner, group, others; read, write, run) | Read the lock plates on doors and chests, and switch the right lock |
| 2. The garden | **Processes** (PIDs, asking vs forcing a stop, parents and children) | Stop runaways: ask first, force when asked fails, stop the parent, not the copies |
| 3. The Unit Vault | **Services** (start, start at boot, needs, logs) | Power machines in the order they need; read the log scroll when one fails |
| 4. The Package Bazaar | **Packages** (dependencies, undo, orphans) | Crates bring other crates along; undo a bad delivery; clear leftovers |

Each area ends with a short **incident**: something breaks, you find 3 clues in the world, choose the cause from 3, then choose the fix. That's the challenge, and it's how you show you understood.

## Area 1 in detail: Home, "who can use a file"

Every door, chest and stone has a **lock plate** with three rows and three locks in each row:

```
              read  write  run
  You (owner)  [o]   [o]   [ ]
  Your group   [o]   [ ]   [ ]
  Everyone     [o]   [ ]   [ ]
```

On a real machine that plate is `rw-r--r--`. The letters appear under the icons once you've seen them a few times.

| Step | In the world | The choice | What it teaches |
| --- | --- | --- | --- |
| 1 | The README stone | Read it. Your row has the read lock open, so it opens. | A file has an owner, and the owner's row is the one that counts for you |
| 2 | A chest owned by root | It won't open. The plate shows owner root, and the Everyone row is shut. | You can't open something that isn't yours unless its plate lets you |
| 3 | `bridge.sh` at the river | You own it, but its run lock is shut. Pick which lock to open. | To run a file it needs the run (x) lock: `chmod u+x` |
| 4 | The garden gate, group "gardeners" | You're in the group. Which row applies to you? | Owner row first, then group, then everyone |
| 5 | The same gate, the wrong way | Opening "Everyone: write" works, but a runaway walks in and scribbles on it | Give only what's needed. Why card: "Everyone could change it. Open the smallest lock that works." |

Area 1 incident: "Your teammate can't run `deploy.sh`." Clues: the plate (group row has no run lock), the teammate's badge (in your group), the script's owner (you). Cause: the group has no run lock. Fix: open group run (`chmod g+x`), not everyone's.

End-of-area question (comes back later if missed): show a plate as icons, `rwxr-x---`, and ask "Can someone in the group change it?" (No: the group has read and run, not write.)

## The learning standard

- **Says what you'll learn:** the title card and each area's sign: "Here you'll learn who can use a file."
- **Challenge:** the incidents give no steps; wrong locks have visible results.
- **Mistakes teach:** a why card that waits; the same idea comes back as a question after the next goal.
- **End card:** what you can now do, what you missed and the right way, then the next step (a deck or another arcade game).
- **Accurate:** every fact checked against docs.redhat.com (RHEL 10 file permissions, process signals, systemd, DNF) and listed in `docs/facts.md`.

## What I'd build first

Area 1 end to end: the lock-plate card, the five steps, the incident, its question and its end card. I'd remove the prompt and the builder, then you play Area 1 before I start Area 2.
