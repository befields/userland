# Notices

## Red Hat fonts

Userland embeds **Red Hat Display** (Bold), **Red Hat Text** (Medium, Bold) and **Red Hat Mono** (Medium, Bold), unchanged, as published by Red Hat. They are licensed under the SIL Open Font License 1.1, with Reserved Font Name "Red Hat"; see [`licenses/Red-Hat-fonts-OFL.txt`](licenses/Red-Hat-fonts-OFL.txt).

## Unity runtime

The game is built with Unity 6 (6000.7.0f1). `userland.html` and the native Linux build contain the Unity runtime, which is Unity Technologies' software, used under the Unity Editor Software Terms; it isn't covered by any license of this repository. "Unity" is a trademark of Unity Technologies.

## Art, music and sound

The world, every character and the boss are 3D shapes built in code for this game (`game/Assets/Scripts/World3D.cs`, colours in `Art.cs`): the maps become meshes at runtime, and the models are assembled from Unity's built-in primitives. The glow pass (`game/Assets/Shaders/CraftPost.shader`, `PostFX.cs`) and the lighting setup are carried over from Benny Fields' Cluster Crossing. The music and sound effects are synthesized in code (`Synth.cs`). Nothing was taken from any other game.

## Everything else

The game code, maps, writing and interface are original work made for this game. The QR encoder is carried over from Benny Fields' Gatekeeper (via Idempotent), ported to C#.

Linux, systemd and the command names belong to their projects; man page quotes in `docs/facts.md` are short quotations with links to the source.

## Licence

The code, original art, music, sound effects, levels and text in this repository are licensed under the Apache License 2.0 (see `LICENSE`). These are not covered by it and keep their own terms:
- the Red Hat fonts (SIL Open Font License 1.1, see `licenses/`);
- the Unity runtime inside `userland.html` and the Linux build (Unity Technologies' software, see above).
