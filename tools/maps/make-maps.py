#!/usr/bin/env python3
"""Draws Userland's maps as text files (one character per tile) into game/Assets/Resources/Maps.
Legend: # rock, T tree, . grass, , flowers, : path, ~ water, = bridge (needs chmod), h hidden dotfile path,
_ vault floor, X vault wall, ^ pit, L lift (needs lift.service), A-D unit gates, G arena gate.
Markers (an object stands there): P start, R README, c cat, K kill chest, r runaway, L ls chest (overworld),
n notes, F forkling, m chmod chest, b bridge.sh, O cron, q grep chest, l log stone, V vault hatch, s sign,
M memory page, d door.sh, e deploy.sh, U the gardeners' gate, S systemctl chest, p port plate, J journalctl chest, f lamp.conf, w power lamp, H hungd, I impostor, E exit pad.
Bazaar (rows shifted down by D=9 from the design doc) tiles: % cobbles, | market stall, * fog (until fogmaker is undone), & canal crossing (until ferry is installed),
Q market gate (rpm -q), Z north gate (keyring).\nThe quest's rooms: library (/usr/share/man), workshop (/tmp) and proc (/proc); digits 4-9 are the quest's area gates. Bazaar markers: Y the clerk, c the lost crate, N dnf chest, W the hydra, o an orphan head."""
import os, sys
OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'game', 'Assets', 'Resources', 'Maps')

class Map:
    def __init__(s, w, h, fill): s.w, s.h, s.g = w, h, [[fill] * w for _ in range(h)]
    def rect(s, x0, y0, x1, y1, ch):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): s.g[y][x] = ch
    def put(s, x, y, ch): s.g[y][x] = ch
    def save(s, name):
        assert all(len(r) == s.w for r in s.g)
        with open(os.path.join(OUT, name + '.txt'), 'w') as f: f.write('\n'.join(''.join(r) for r in s.g) + '\n')

# ---------- Overworld: 56 x 44 ----------
o = Map(56, 44, '#')
o.rect(22, 0, 23, 43, '~')                       # the river
# east side
o.rect(30, 34, 46, 41, '.')                      # /home/you, the clearing
o.rect(26, 22, 52, 31, '.')                      # /home/you/garden
o.rect(36, 32, 38, 33, ':')                      # clearing -> garden
o.rect(36, 34, 38, 38, ':')
o.rect(38, 2, 53, 13, '.')                       # /home/you/.trash, the arena
o.rect(48, 14, 49, 21, 'h')                      # hidden path garden -> arena
o.rect(24, 4, 36, 11, '.')                       # corridor arena -> river (~/bin, roomy for area 7)
o.rect(25, 7, 36, 8, ':')
o.rect(37, 7, 37, 8, 'G')                        # arena gate
o.rect(22, 7, 23, 8, '=')                        # the bridge (needs chmod +x)
o.rect(47, 38, 49, 38, 'h')                      # hidden way to .cache
o.rect(50, 36, 53, 40, '.')                      # /home/you/.cache
# west side
o.rect(2, 2, 20, 17, '.')                        # /etc, the town
o.rect(4, 8, 20, 8, ':'); o.rect(12, 8, 12, 17, ':'); o.rect(4, 3, 4, 8, ':'); o.rect(20, 7, 21, 8, ':')
o.rect(10, 18, 12, 20, ':')                      # town -> marsh
o.rect(2, 21, 20, 41, '.')                       # /var/log, the marsh
for (x0, y0, x1, y1) in [(5, 25, 7, 26), (14, 30, 17, 31), (4, 36, 6, 38), (16, 37, 18, 38)]: o.rect(x0, y0, x1, y1, '~')
for (x, y) in [(3, 22), (9, 23), (19, 24), (11, 33), (2, 30), (20, 29), (8, 40), (13, 40), (19, 41)]: o.put(x, y, ',')
# trees and flowers
for (x, y) in [(30, 34), (31, 34), (46, 34), (45, 34), (30, 41), (31, 41), (46, 41), (32, 37), (42, 40), (44, 39),
               (26, 22), (27, 22), (52, 22), (26, 31), (27, 31), (52, 31), (33, 27), (34, 27), (33, 28), (45, 29), (46, 29), (41, 27),
               (2, 2), (3, 2), (20, 2), (2, 17), (20, 17), (8, 12), (9, 12), (16, 4), (17, 4), (15, 13),
               (38, 2), (53, 2), (38, 13), (53, 13), (2, 41), (20, 41), (2, 21), (20, 21), (10, 28), (15, 35)]: o.put(x, y, 'T')
for (x, y) in [(33, 36), (40, 36), (35, 41), (29, 25), (37, 29), (50, 28), (43, 23), (6, 5), (14, 11), (18, 14), (25, 9), (51, 39)]: o.put(x, y, ',')
for (x, y, ch) in [(36, 39, 'P'), (34, 38, 'R'), (38, 39, 'c'), (44, 36, 'K'),
                   (30, 26, 'r'), (36, 24, 'r'), (44, 27, 'r'), (50, 25, 'r'), (40, 23, 'L'), (28, 30, 'n'),
                   (45, 7, 'F'), (45, 4, 'm'), (26, 6, 'b'),
                   (12, 6, 'O'), (17, 15, 'q'), (4, 3, 'V'), (6, 3, 's'), (52, 38, 'M')]: o.put(x, y, ch)
for (x, y) in [(4, 22), (8, 24), (13, 23), (17, 22), (3, 28), (10, 26), (18, 27), (6, 31), (12, 30), (19, 32),
               (3, 34), (9, 35), (14, 34), (8, 38), (12, 37), (19, 35), (11, 41)]: o.put(x, y, 'l')
# Inside Linux, Area 1: door.sh, deploy.sh, the teammate's message, the team board, the gardeners' gate and its plate
for (x, y, ch) in [(46, 37, 'd'), (31, 40, 'e'), (30, 38, 's'), (33, 40, 's'), (39, 34, 's'), (36, 33, 'U'), (37, 33, 'U'), (38, 33, 'U')]: o.put(x, y, ch)
# The beginner levels: plants.txt in the garden and secret.txt in the hidden .cache
for (x, y, ch) in [(45, 28, 's'), (52, 37, 's')]: o.put(x, y, ch)
o.rect(10, 20, 12, 20, '6')                      # the quest's marsh gate (area 6)
o.save('overworld')

# ---------- The Unit Vault: 40 x 40 ----------
v = Map(40, 40, 'X')
v.rect(15, 33, 24, 38, '_')                      # entry hall
v.rect(19, 32, 20, 32, 'A')                      # hall.service gate
v.rect(11, 23, 28, 31, '_')                      # socket room
v.rect(11, 26, 28, 27, '^'); v.rect(19, 26, 20, 27, 'L')
v.rect(19, 22, 20, 22, '_')
v.rect(10, 14, 29, 21, '_')                      # requires room
v.rect(30, 17, 30, 18, 'C')                      # bridge.service gate
v.rect(31, 12, 37, 23, '_')                      # east room
v.rect(19, 13, 20, 13, 'D')                      # lamp.service gate
v.rect(15, 9, 24, 12, '_')                       # antechamber
v.rect(19, 8, 20, 8, '_')
v.rect(8, 1, 31, 7, '_')                         # boss room
for (x, y, ch) in [(19, 37, 'P'), (16, 34, 's'), (23, 34, 'S'), (23, 29, 'p'), (13, 30, 's'), (14, 24, 'r'), (26, 24, 'r'),
                   (12, 15, 's'), (29, 15, 'w'), (34, 14, 'J'), (35, 21, 'f'), (33, 18, 'r'), (16, 10, 's'),
                   (19, 3, 'H'), (28, 5, 'I'), (10, 2, 'E')]: v.put(x, y, ch)
v.save('vault')
# ---------- The Package Bazaar, /usr: 44 x 49 (D rows of rock on top, so the camera can show the whole lair) ----------
D = 9
z = Map(44, 40 + D, '#')
def zr(x0, y0, x1, y1, ch): z.rect(x0, y0 + D, x1, y1 + D, ch)
zr(14, 31, 29, 38, '%')                          # /usr, the plaza
zr(21, 30, 22, 30, 'Q')                          # market gate
zr(6, 20, 29, 29, '%')                           # /usr/bin, the market street
for (x0, y0, x1, y1) in [(6, 20, 9, 21), (12, 20, 15, 21), (18, 20, 21, 21), (12, 25, 14, 26), (20, 25, 22, 26), (26, 27, 28, 28)]: zr(x0, y0, x1, y1, '|')
zr(30, 3, 32, 38, '~')                           # the canal
zr(30, 24, 32, 25, '&')                          # the crossing (ferry)
zr(33, 8, 41, 34, '%')                           # /usr/share, the east bank
zr(33, 14, 41, 16, '*')                          # fog over the fountain square
zr(36, 7, 37, 7, 'Z')                            # north gate
z.rect(6, 5, 41, D + 6, '_')                     # /usr/lib64, the lair (rows 5..15)
for (x, y) in [(14, 31), (29, 31), (14, 38), (29, 38), (33, 34), (41, 34), (33, 8), (41, 8), (29, 29), (6, 29)]: z.put(x, y + D, 'T')
for (x, y, ch) in [(21, 36, 'P'), (18, 33, 's'), (25, 33, 'Y'), (19, 31, 's'), (16, 27, 'c'), (8, 23, 'N'), (28, 23, 's'),
                   (37, 19, 's'), (34, 10, 's')]: z.put(x, y + D, ch)
for (x, y, ch) in [(39, 13, 's'), (27, 15, 'W'), (14, 9, 'o'), (20, 10, 'o'), (26, 9, 'o')]: z.put(x, y, ch)   # the lair, in map rows
z.save('bazaar')
# ---------- The quest's own rooms (areas 4, 5 and 9): a hall to the south, a gate, the boss's room to the north ----------
# Digits are gates that open for that area's gate command (4 the library door, 5 the workshop door, 9 the process gate).
def room(name, w, h, wall, floor, gate, blocks):
    r = Map(w, h, wall)
    r.rect(6, 2, w - 7, 8, floor)                 # the boss's room
    r.rect(14, 9, 15, 9, gate) if w == 30 else r.rect(16, 9, 17, 9, gate)
    r.rect(3, 10, w - 4, h - 3, floor)            # the hall
    for (x0, y0, x1, y1, ch) in blocks: r.rect(x0, y0, x1, y1, ch)
    r.save(name)
room('library', 30, 26, 'X', '_', '4', [(5, 13, 11, 13, 'X'), (18, 13, 24, 13, 'X'), (5, 18, 11, 18, 'X'), (18, 18, 24, 18, 'X')])           # /usr/share/man: shelves
room('workshop', 34, 28, '#', '%', '5', [(6, 14, 8, 14, '|'), (25, 14, 27, 14, '|'), (6, 20, 8, 20, '|'), (25, 20, 27, 20, '|')])          # /tmp: benches
room('proc', 30, 26, 'X', '_', '9', [(8, 13, 8, 13, 'X'), (21, 13, 21, 13, 'X'), (8, 19, 8, 19, 'X'), (21, 19, 21, 19, 'X'), (11, 5, 11, 5, 'X'), (19, 5, 19, 5, 'X')])  # /proc: pillars
print('maps written')
