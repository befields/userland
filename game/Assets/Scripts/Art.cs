// Userland's two palettes: night (dark theme) and day (light theme). World3D.cs builds every surface and model
// from these colours. Original art made for this game.
using System.Collections.Generic;
using UnityEngine;

public sealed class Pal
{
    public Color32 grass, grassMark, grassMark2, flowerA, flowerB, path, pathMark, rock, rockTop, rockEdge,
        canopy, canopyHi, trunk, water, waterHi, waterLine, wood, woodDark, hidden, vFloor, vLine, vWall, vWallTop,
        pit, pitEdge, lift, gateOff, gateOn, gateFail, hero, heroDark, eye, pupil, enemy, enemyDark, enemyHi,
        stone, stoneDark, glyph, chest, chestDark, metal, owl, owlDark, owlBelly, boss, bossDark, bossHi, plate, sky, outline;
    public bool light;

    static Color32 H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

    public static Pal Dark() => new Pal
    {
        light = false,
        grass = H("#22503f"), grassMark = H("#2c6550"), grassMark2 = H("#4a9a70"), flowerA = H("#f0c75e"), flowerB = H("#ff6b6b"),
        path = H("#6a5a40"), pathMark = H("#80704f"), rock = H("#262b36"), rockTop = H("#363d4c"), rockEdge = H("#141824"),
        canopy = H("#2c7a48"), canopyHi = H("#40a05e"), trunk = H("#6a4a32"), water = H("#164f86"), waterHi = H("#2a72b0"), waterLine = H("#6cc0f0"),
        wood = H("#8a6238"), woodDark = H("#5a3d22"), hidden = H("#7fd0ff"), vFloor = H("#262e44"), vLine = H("#2c6aa0"), vWall = H("#323c58"), vWallTop = H("#46557a"),
        pit = H("#05070c"), pitEdge = H("#262d44"), lift = H("#4b86b4"), gateOff = H("#5a6280"), gateOn = H("#3fd18b"), gateFail = H("#ff4d4d"),
        hero = H("#3fd6cf"), heroDark = H("#1d8f8a"), eye = H("#ffffff"), pupil = H("#0b1220"), enemy = H("#ff5a5a"), enemyDark = H("#9e1f1f"), enemyHi = H("#ffc2c2"),
        stone = H("#7a849e"), stoneDark = H("#4a5268"), glyph = H("#bfe8ff"), chest = H("#c0853f"), chestDark = H("#7a4f22"), metal = H("#e6c35c"),
        owl = H("#9b7b5b"), owlDark = H("#5e4630"), owlBelly = H("#efe2c4"), boss = H("#6e7aa0"), bossDark = H("#3a4262"), bossHi = H("#c7d2f2"), plate = H("#2f6a8f"),
        sky = H("#0b1220"), outline = H("#05080e"),
    };

    public static Pal Light() => new Pal
    {
        light = true,
        grass = H("#86c06c"), grassMark = H("#68a552"), grassMark2 = H("#5a9a46"), flowerA = H("#d99a00"), flowerB = H("#d6336c"),
        path = H("#d9bf8f"), pathMark = H("#c6a676"), rock = H("#7a7873"), rockTop = H("#a39e94"), rockEdge = H("#4f4c48"),
        canopy = H("#3e9549"), canopyHi = H("#5fb55b"), trunk = H("#7c5737"), water = H("#3f9bd4"), waterHi = H("#6fb9e4"), waterLine = H("#ffffff"),
        wood = H("#a77443"), woodDark = H("#74502c"), hidden = H("#1f7fbf"), vFloor = H("#c4c9d4"), vLine = H("#8ea6c8"), vWall = H("#7d8597"), vWallTop = H("#a1a8b8"),
        pit = H("#2f333d"), pitEdge = H("#6d7280"), lift = H("#3f7fb0"), gateOff = H("#7d8496"), gateOn = H("#1f9e63"), gateFail = H("#d92020"),
        hero = H("#16938d"), heroDark = H("#0c5f5b"), eye = H("#ffffff"), pupil = H("#14202e"), enemy = H("#e03131"), enemyDark = H("#8f1414"), enemyHi = H("#ffd0d0"),
        stone = H("#8790a6"), stoneDark = H("#5c6378"), glyph = H("#ffffff"), chest = H("#c98a45"), chestDark = H("#7d5126"), metal = H("#f2cc55"),
        owl = H("#9b7b5b"), owlDark = H("#5e4630"), owlBelly = H("#fbf3df"), boss = H("#7f8bb3"), bossDark = H("#4a5378"), bossHi = H("#e3e9fb"), plate = H("#3a86b8"),
        sky = H("#f3efe6"), outline = H("#2a2f3a"),
    };
}

public static class Art
{
    public static Pal P = Pal.Dark();
    public static void SetTheme(bool light) { P = light ? Pal.Light() : Pal.Dark(); }
}
