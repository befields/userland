using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// The vault goal of the beginner levels. The owner of this computer vanished and locked their last file in a vault in
// the back wall of the hidden folder. Level 1: the house is dark, and each command turns more lights on (the gate to
// the garden opens when they're all on). Level 2: fog covers every place not yet mapped. Level 3: three notes open
// the vault; walk in and read the file to finish.
public partial class Game
{
    static readonly Vector2Int VaultDoor = new(53, 38), Kiosk = new(30, 39);
    static readonly string[] MapPlaces = { HomeDir, GardenDir, CacheDir };
    static readonly string[] OwnerNotes = { "README", "plants.txt", "notes.txt" };
    const int LightsAll = 6;
    GameObject bVault, bKiosk, bFogGarden, bFogCache; Transform bVaultBeam; Light bKioskLight; string bBuiltKey; float bLight = -1, bLookApplied = -1; bool bWasOpen, bOpenKnown;

    public int LightsOn => Lvl > 1 ? LightsAll : Mathf.Clamp(LvlStep + (coachSee ? 1 : 0) - 1, 0, LightsAll);
    public int PlacesMapped => MapPlaces.Count(p => S.visited.Contains(p));
    public int NotesRead => OwnerNotes.Count(n => Flag("read:" + n));
    public bool VaultOpen => Lvl >= 3 && NotesRead == OwnerNotes.Length;
    public bool VaultDone => Flag("read:secret.txt");
    // how bright the world is: dark in level 1 until the lights come on
    float LookDim => Beginner && !Quest && mapName == "overworld" && bLight >= 0 ? bLight : 1f;

    string Objective()
    {
        if (CurLevel == null) return "Done: you got into the owner's vault";
        if (Lvl == 1) return $"Objective: turn the lights on  ·  {LightsOn} of {LightsAll}";
        if (Lvl == 2) return $"Objective: map every place  ·  {PlacesMapped} of {MapPlaces.Length} mapped";
        if (VaultDone) return "Objective: done";
        return VaultOpen ? "Objective: the vault is open. Walk in and read the owner's file" : $"Objective: read the owner's notes  ·  {NotesRead} of {OwnerNotes.Length} (they open the vault)";
    }

    // secret.txt stays locked in the vault until the notes are read
    bool BLocked(string name)
    {
        if (!Beginner || name != "secret.txt" || VaultOpen || VaultDone) return false;
        coachNote = $"secret.txt is locked in the owner's vault. Read all three of the owner's notes to open it ({NotesRead} of {OwnerNotes.Length} read).";
        return true;
    }

    void BWorldTick(float dt)
    {
        if (!Beginner || mapName != "overworld" || sun == null) return;
        bool open = VaultOpen;
        if (bOpenKnown && open && !bWasOpen) { synth.Play("door"); Burst(TileCenter(VaultDoor), Hex("#5dff9e"), 24); Toast("The owner's vault is open!"); }
        bWasOpen = open; bOpenKnown = true;
        string key = (IsLight ? "L" : "D") + (open ? 1 : 0) + (VaultDone ? 1 : 0) + (S.visited.Contains(GardenDir) ? 1 : 0) + (S.visited.Contains(CacheDir) ? 1 : 0) + (Lvl > 1 ? 1 : 0);
        if (key != bBuiltKey || bVault == null) { bBuiltKey = key; BuildBWorld(); }
        float target = Lvl > 1 ? 1f : .16f + .84f * LightsOn / LightsAll;
        bLight = bLight < 0 || Motion == 0 ? target : Mathf.MoveTowards(bLight, target, dt * .7f);
        if (Mathf.Abs(bLight - bLookApplied) > .004f) { bLookApplied = bLight; ApplyLook(); }
        if (bKioskLight) bKioskLight.intensity = Lvl > 1 ? .6f : 2.6f - 1.8f * bLight;
        if (bVaultBeam && Motion > 0) bVaultBeam.localRotation = Quaternion.Euler(0, Time.time * 40f, 0);
    }

    void BuildBWorld()
    {
        foreach (var g in new[] { bVault, bKiosk, bFogGarden, bFogCache }) if (g) Destroy(g);
        var P = Art.P;
        // the terminal in the corner of the house (the levels only; area 1's quest has shrines instead)
        bKiosk = new GameObject("kiosk"); bKiosk.SetActive(!Quest); var kt = bKiosk.transform; kt.position = W3(TileCenter(Kiosk));
        var screenCol = Hex(IsLight ? "#139c88" : "#2ee6c8");
        Part(kt, Cube, new(0, .45f, .1f), new(.5f, .9f, .36f), L(C(P.stoneDark), .3f));
        Part(kt, Cube, new(0, 1.05f, 0), new(.78f, .56f, .1f), L(C(P.stone) * .55f, .3f), new(-14, 0, 0));
        Part(kt, Cube, new(0, 1.05f, -.06f), new(.66f, .44f, .02f), Gl(screenCol, 3.6f), new(-14, 0, 0), false);
        for (int k = 0; k < 3; k++) Part(kt, Cube, new(-.12f + k * .02f, 1.12f - k * .1f, -.08f), new(.34f - k * .08f, .035f, .01f), Gl(Color.white, 2f), new(-14, 0, 0), false);
        bKioskLight = new GameObject("kioskLight").AddComponent<Light>(); bKioskLight.type = LightType.Point; bKioskLight.range = 7f; bKioskLight.color = screenCol; bKioskLight.shadows = LightShadows.None;
        bKioskLight.transform.SetParent(kt, false); bKioskLight.transform.localPosition = new(0, 1.7f, -.8f);

        // the vault: a tower in the back wall of .cache, its door facing the room, a beam of light seen from afar
        var doorCol = VaultDone ? Hex(IsLight ? "#e0a800" : "#ffd34d") : VaultOpen ? Hex(IsLight ? "#1f9e5a" : "#5dff9e") : Hex(IsLight ? "#c0392b" : "#ff5a5a");
        bVault = new GameObject("vault"); var vt = bVault.transform; vt.position = new Vector3(55f, 0, -38.5f);
        var wall = Color.Lerp(C(P.stone), Hex(IsLight ? "#8a7fd0" : "#6b5fb8"), .55f); // lighter than the walls around it, so it reads as a building
        Part(vt, Cube, new(0, 2.3f, 0), new(2f, 4.6f, 3f), L(wall, .3f));
        Part(vt, Cube, new(0, 4.7f, 0), new(2.3f, .25f, 3.3f), L(C(P.stone), .3f));
        Part(vt, Cube, new(0, 4.0f, 0), new(2.04f, .12f, 3.04f), Gl(doorCol, 2.4f), default, false);
        Part(vt, Cube, new(-1.01f, 1.2f, 0), new(.05f, 2.4f, 1.8f), Gl(doorCol, VaultOpen || VaultDone ? 2.6f : 1.4f)); // the door: red while locked, green when open, gold when done
        Part(vt, Cube, new(-1.04f, 2.6f, 0), new(.04f, .2f, 2.0f), Gl(doorCol, 3.4f), default, false);
        Part(vt, Cube, new(0, 3.0f, -1.52f), new(1.1f, 1.1f, .05f), Gl(doorCol, 3.2f), new(0, 0, 45), false); // the emblem, toward the camera
        Part(vt, Cube, new(0, 1.2f, -1.52f), new(1.4f, .14f, .05f), Gl(doorCol, 2.6f), default, false);
        bVaultBeam = Part(vt, Cyl, new(0, 4.8f + 6f, 0), new(.3f, 6f, .3f), Gl(doorCol, VaultDone ? 4f : 2.2f), default, false);

        // fog over places not yet mapped
        if (!S.visited.Contains(GardenDir)) bFogGarden = Fog(24, 14, 55, 31);
        if (!S.visited.Contains(CacheDir)) bFogCache = Fog(48, 35, 55, 41);
    }

    GameObject Fog(int x0, int y0, int x1, int y1)
    {
        var m = new MeshB(); var col = IsLight ? Hex("#c4c8dc") : Hex("#2c2848");
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                if (SolidCell(x, y)) continue;
                var c = TileCenter(new Vector2Int(x, y));
                m.Ball(new Vector3(c.x, .55f + Hash(x, y, 31) * .25f, c.y), .72f + Hash(x, y, 32) * .3f, Jit(col, x, y, .08f, 33), Ex(IsLight ? 0 : .3f, .1f), 7, .75f);
            }
        var go = new GameObject("fog"); var mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = "fog" }; m.ToMesh(mesh);
        go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = worldMat; mr.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }
}
