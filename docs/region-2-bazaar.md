# Region 2: the Package Bazaar (`/usr`)

A market town of packages, opened after hungd and the vault incident are fixed (`cd /usr`). It teaches `rpm` (ask what is installed) and `dnf` (find, install, undo and clean up packages). Facts F20–F28 and F36 in `docs/facts.md`. Commands that change the system run as root, as on a real machine: `sudo dnf install`, `sudo dnf history undo`, `sudo dnf autoremove` [F36]; `rpm -q`, `dnf search`, `dnf provides` and `dnf history` only read.

## Map (`bazaar`, 44 × 49)

The map has 9 rows of rock on top so the camera can show the whole lair; the lair is rows 5–15, and every other row number in the game is the design row below plus 9.

| Zone | Where | What is there |
| --- | --- | --- |
| `/usr`, the plaza | south | arrival, welcome sign, the clerk (Manifest), the market gate |
| `/usr/bin`, the market street | west | stalls, a lost crate stamped `/usr/bin/lantern`, the lantern stall with the `dnf` chest |
| `/usr/share`, the east bank | east of the canal | the canal crossing, the fogged fountain square, the north gate |
| `/usr/lib64`, the lair | north | the Orphan Hydra: a body and heads named after libraries |

## Route (one Goal box step each)

1. `cd /usr`: hungd tells you the Bazaar is open.
2. Talk to Manifest, the clerk: you get `rpm`.
3. The market gate asks "is bash installed?": `rpm -q bash` opens it. [F20]
4. The lost crate: `rpm -qf /usr/bin/lantern` names its package, lantern; the lantern stall lights up. [F21]
5. The lantern stall's chest: you get `dnf`.
6. The canal: `dnf search ferry` finds a package that carries processes across. [F22]
7. `sudo dnf install ferry` (without sudo, dnf says it needs superuser privileges): it installs ferry and its dependency, oars, and the crossing appears. [F24]
8. The fountain square is fogged: `dnf history` shows transaction 1, "install fogmaker". `sudo dnf history undo 1` removes it and the fog lifts. [F25, F26]
9. The north gate opens for whoever has `/usr/bin/unlock`: `dnf provides /usr/bin/unlock` names keyring. [F23]
10. `sudo dnf install keyring` opens the gate.
11. The lair: the heads are libraries the old market left when it was removed with `rpm -e`, which removes only the package you name. `rpm -q libmoss` shows nothing requires it. Hitting a head (kill) only splits it: they aren't processes.
12. `sudo dnf autoremove` removes every package that was installed only as a dependency and that nothing needs any more [F28]: the hydra is gone.
13. Incident: the market street goes dark. lantern.service has failed and the Goal box gives no steps. `systemctl status lantern` (or `journalctl -u lantern`) says `/usr/share/lantern/wicks.conf` is missing; `dnf history` shows a `remove lantern-wicks` transaction; `dnf provides` names lantern-wicks. `sudo dnf install lantern-wicks` (or `sudo dnf history undo` that transaction), then `sudo systemctl restart lantern`. Region done: the done card asks which command takes back one transaction in a real `dnf history` listing (undo, not rollback) [F26].

`sudo dnf remove PACKAGE` works on anything you installed, and removes its unused dependencies too [F27]. `dnf history undo` on your own transactions takes those packages away again (the crossing or gate closes until you install them again).

## Liberties
Package names (ferry, oars, keyring, fogmaker, lantern, lantern-wicks, libmoss, libfern, libreed, old-market) are made up. Versions use the `-1.el10` style but aren't real packages.
