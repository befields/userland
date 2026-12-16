# Region 2: the Package Bazaar (`/usr`)

A market town of packages, opened after hungd is fixed (`cd /usr`). It teaches `rpm` (ask what is installed) and `dnf` (find, install, undo and clean up packages). Facts F20–F28 in `docs/facts.md`.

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
7. `dnf install ferry`: it installs ferry and its dependency, oars, and the crossing appears. [F24]
8. The fountain square is fogged: `dnf history` shows transaction 1, "install fogmaker". `dnf history undo 1` removes it and the fog lifts. [F25, F26]
9. The north gate opens for whoever has `/usr/bin/unlock`: `dnf provides /usr/bin/unlock` names keyring. [F23]
10. `dnf install keyring` opens the gate.
11. The lair: the heads are libraries the old market left when it was removed with `rpm -e`, which removes only the package you name. `rpm -q libmoss` shows nothing requires it. Hitting a head (kill) only splits it: they aren't processes.
12. `dnf autoremove` removes every package that was installed only as a dependency and that nothing needs any more [F28]: the hydra is gone. Region done.

`dnf remove PACKAGE` works on anything you installed, and removes its unused dependencies too [F27]. `dnf history undo` on your own transactions takes those packages away again (the crossing or gate closes until you install them again).

## Liberties
Package names (ferry, oars, keyring, fogmaker, lantern, libmoss, libfern, libreed, old-market) are made up. Versions use the `-1.el10` style but aren't real packages.
