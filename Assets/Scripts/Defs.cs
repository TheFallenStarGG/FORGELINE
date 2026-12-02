using System;
using System.Collections.Generic;
using UnityEngine;

// All the static game data: items, recipes, buildable machines and the player's inventory.

public enum Item
{
    None = 0, IronOre, CopperOre, Coal, Limestone,
    IronIngot, CopperIngot, SteelIngot,
    IronPlate, IronRod, Screw, CopperWire, Concrete,
    ReinforcedPlate, Circuit, ModularFrame, SteelBeam
}

public struct ItemStack
{
    public Item item;
    public int n;
    public ItemStack(Item i, int c) { item = i; n = c; }
}

public enum MachineKind { Smelter, Constructor, Foundry, Assembler }

public class Recipe
{
    public string name;
    public MachineKind machine;
    public bool hand;
    public ItemStack[] ins;
    public Item output;
    public int outN;
    public float time;

    public Recipe(string name, MachineKind machine, bool hand, float time, Item output, int outN, ItemStack[] ins)
    {
        this.name = name; this.machine = machine; this.hand = hand; this.time = time;
        this.output = output; this.outN = outN; this.ins = ins;
    }

    public string Describe()
    {
        string s = "";
        for (int i = 0; i < ins.Length; i++)
        {
            if (i > 0) s += " + ";
            s += ins[i].n + " " + Items.Name(ins[i].item);
        }
        return s + "  >  " + outN + " " + Items.Name(output);
    }
}

public static class Items
{
    public const int Count = 17;

    static readonly string[] names =
    {
        "", "Iron Ore", "Copper Ore", "Coal", "Limestone",
        "Iron Ingot", "Copper Ingot", "Steel Ingot",
        "Iron Plate", "Iron Rod", "Screw", "Copper Wire", "Concrete",
        "Reinforced Plate", "Circuit Board", "Modular Frame", "Steel Beam"
    };

    static readonly Color[] cols =
    {
        Color.white,
        new Color(0.52f, 0.42f, 0.38f), new Color(0.88f, 0.52f, 0.26f), new Color(0.10f, 0.10f, 0.12f), new Color(0.88f, 0.86f, 0.78f),
        new Color(0.72f, 0.74f, 0.80f), new Color(0.92f, 0.56f, 0.36f), new Color(0.42f, 0.50f, 0.66f),
        new Color(0.64f, 0.67f, 0.72f), new Color(0.56f, 0.59f, 0.64f), new Color(0.82f, 0.82f, 0.84f), new Color(0.96f, 0.62f, 0.30f), new Color(0.62f, 0.62f, 0.60f),
        new Color(0.50f, 0.56f, 0.68f), new Color(0.20f, 0.72f, 0.36f), new Color(0.92f, 0.76f, 0.22f), new Color(0.36f, 0.46f, 0.74f)
    };

    // points a Sink gives for one of each item
    static readonly int[] pts = { 0, 1, 1, 1, 1, 2, 2, 6, 5, 3, 1, 3, 6, 40, 30, 150, 20 };

    // shape of the item as drawn on a belt: x = across, y = up, z = along the belt
    static readonly Vector3[] scales =
    {
        Vector3.one * 0.4f,
        new Vector3(0.42f, 0.36f, 0.42f), new Vector3(0.42f, 0.36f, 0.42f), new Vector3(0.42f, 0.36f, 0.42f), new Vector3(0.42f, 0.36f, 0.42f),
        new Vector3(0.32f, 0.20f, 0.55f), new Vector3(0.32f, 0.20f, 0.55f), new Vector3(0.32f, 0.20f, 0.55f),
        new Vector3(0.50f, 0.10f, 0.50f), new Vector3(0.10f, 0.10f, 0.65f), new Vector3(0.22f, 0.22f, 0.22f), new Vector3(0.40f, 0.40f, 0.20f), new Vector3(0.50f, 0.40f, 0.50f),
        new Vector3(0.55f, 0.16f, 0.55f), new Vector3(0.50f, 0.06f, 0.40f), new Vector3(0.55f, 0.45f, 0.55f), new Vector3(0.18f, 0.18f, 0.70f)
    };

    public static string Name(Item i) { return names[(int)i]; }
    public static Color Col(Item i) { return cols[(int)i]; }
    public static int Points(Item i) { return pts[(int)i]; }
    public static Vector3 Scale(Item i) { return scales[(int)i]; }
    public static bool IsRaw(Item i) { return i >= Item.IronOre && i <= Item.Limestone; }
    public static bool IsMetal(Item i) { return i >= Item.IronIngot && i != Item.Concrete && i != Item.Circuit; }
}

public static class Recipes
{
    public static readonly List<Recipe> Machine = new List<Recipe>();
    public static readonly List<Recipe> Hand = new List<Recipe>();

    static ItemStack S(Item i, int n) { return new ItemStack(i, n); }
    static void M(MachineKind k, string name, float t, Item o, int on, params ItemStack[] ins) { Machine.Add(new Recipe(name, k, false, t, o, on, ins)); }
    static void H(string name, Item o, int on, params ItemStack[] ins) { Hand.Add(new Recipe(name, MachineKind.Constructor, true, 0f, o, on, ins)); }

    static Recipes()
    {
        // Smelter (1 input)
        M(MachineKind.Smelter, "Iron Ingot", 2f, Item.IronIngot, 1, S(Item.IronOre, 1));
        M(MachineKind.Smelter, "Copper Ingot", 2f, Item.CopperIngot, 1, S(Item.CopperOre, 1));

        // Constructor (1 input)
        M(MachineKind.Constructor, "Iron Plate", 6f, Item.IronPlate, 2, S(Item.IronIngot, 3));
        M(MachineKind.Constructor, "Iron Rod", 4f, Item.IronRod, 1, S(Item.IronIngot, 1));
        M(MachineKind.Constructor, "Screw", 6f, Item.Screw, 4, S(Item.IronRod, 1));
        M(MachineKind.Constructor, "Copper Wire", 4f, Item.CopperWire, 2, S(Item.CopperIngot, 1));
        M(MachineKind.Constructor, "Concrete", 4f, Item.Concrete, 1, S(Item.Limestone, 3));
        M(MachineKind.Constructor, "Steel Beam", 6f, Item.SteelBeam, 1, S(Item.SteelIngot, 4));

        // Foundry (2 inputs)
        M(MachineKind.Foundry, "Steel Ingot", 4f, Item.SteelIngot, 2, S(Item.IronIngot, 2), S(Item.Coal, 2));

        // Assembler (2 inputs)
        M(MachineKind.Assembler, "Reinforced Plate", 10f, Item.ReinforcedPlate, 1, S(Item.IronPlate, 4), S(Item.Screw, 8));
        M(MachineKind.Assembler, "Circuit Board", 8f, Item.Circuit, 1, S(Item.CopperWire, 4), S(Item.IronPlate, 1));
        M(MachineKind.Assembler, "Modular Frame", 15f, Item.ModularFrame, 1, S(Item.ReinforcedPlate, 2), S(Item.IronRod, 8));

        // by hand (instant)
        H("Iron Ingot", Item.IronIngot, 1, S(Item.IronOre, 1));
        H("Copper Ingot", Item.CopperIngot, 1, S(Item.CopperOre, 1));
        H("Iron Plate", Item.IronPlate, 2, S(Item.IronIngot, 3));
        H("Iron Rod", Item.IronRod, 1, S(Item.IronIngot, 1));
        H("Screw", Item.Screw, 4, S(Item.IronRod, 1));
        H("Copper Wire", Item.CopperWire, 2, S(Item.CopperIngot, 1));
        H("Concrete", Item.Concrete, 1, S(Item.Limestone, 3));
        H("Reinforced Plate", Item.ReinforcedPlate, 1, S(Item.IronPlate, 4), S(Item.Screw, 8));
    }

    public static List<Recipe> For(MachineKind k)
    {
        var l = new List<Recipe>();
        for (int i = 0; i < Machine.Count; i++) if (Machine[i].machine == k) l.Add(Machine[i]);
        return l;
    }
}

// New kinds are only ever added at the END so old save files keep working.
public enum BuildKind { Belt, Miner, MinerMk2, Splitter, Merger, Smelter, Constructor, Foundry, Assembler, Storage, Sink, PowerPole, CoalGenerator, SolarPanel }

public class BuildDef
{
    public BuildKind kind;
    public string name, desc;
    public int w, d, unlock;
    public float draw, gen;               // power use / power made, in MW
    public ItemStack[] cost;
    public Color col;
    public bool IsMiner { get { return kind == BuildKind.Miner || kind == BuildKind.MinerMk2; } }
}

public static class Defs
{
    public static readonly BuildDef[] All = new BuildDef[14];

    // order of the build menu
    public static readonly BuildKind[] Menu =
    {
        BuildKind.Belt, BuildKind.Miner, BuildKind.PowerPole, BuildKind.CoalGenerator, BuildKind.Smelter, BuildKind.Constructor,
        BuildKind.Storage, BuildKind.Sink, BuildKind.Splitter, BuildKind.Merger, BuildKind.Foundry, BuildKind.SolarPanel,
        BuildKind.Assembler, BuildKind.MinerMk2
    };

    static ItemStack S(Item i, int n) { return new ItemStack(i, n); }

    static void D(BuildKind k, string name, string desc, int w, int d, int unlock, Color col, params ItemStack[] cost)
    {
        var b = new BuildDef();
        b.kind = k; b.name = name; b.desc = desc; b.w = w; b.d = d; b.unlock = unlock; b.col = col; b.cost = cost;
        All[(int)k] = b;
    }

    static Defs()
    {
        D(BuildKind.Belt, "Conveyor Belt", "Moves items one cell. Hold PLACE and drag to lay a line.", 1, 1, 0, new Color(0.95f, 0.7f, 0.12f), S(Item.IronPlate, 1));
        D(BuildKind.Miner, "Miner Mk1", "Place on a resource node. Pure nodes give more.", 1, 1, 0, new Color(0.9f, 0.55f, 0.15f), S(Item.IronPlate, 6), S(Item.IronRod, 4));
        D(BuildKind.Smelter, "Smelter", "Ore in, ingots out. Tap it to pick the recipe.", 1, 2, 0, new Color(0.75f, 0.32f, 0.2f), S(Item.IronRod, 5), S(Item.Concrete, 3));
        D(BuildKind.Constructor, "Constructor", "Makes plates, rods, screws, wire, concrete.", 1, 2, 0, new Color(0.25f, 0.5f, 0.82f), S(Item.IronPlate, 6), S(Item.Screw, 8));
        D(BuildKind.Storage, "Storage Crate", "Buffers items and feeds them out the front.", 1, 1, 0, new Color(0.7f, 0.55f, 0.3f), S(Item.IronPlate, 5), S(Item.IronRod, 5));
        D(BuildKind.Sink, "Research Sink", "Feed it anything for points. Points unlock new machines.", 3, 3, 0, new Color(0.7f, 0.3f, 0.85f), S(Item.IronPlate, 5), S(Item.CopperWire, 5), S(Item.Concrete, 3));
        D(BuildKind.Splitter, "Splitter", "Splits one belt into front, left and right.", 1, 1, 100, new Color(0.2f, 0.8f, 0.85f), S(Item.IronPlate, 4), S(Item.CopperWire, 2));
        D(BuildKind.Merger, "Merger", "Merges belts from the back and sides into one.", 1, 1, 100, new Color(0.8f, 0.3f, 0.7f), S(Item.IronPlate, 4), S(Item.CopperWire, 2));
        D(BuildKind.Foundry, "Foundry", "Iron Ingot + Coal makes Steel Ingot.", 1, 2, 300, new Color(0.9f, 0.4f, 0.1f), S(Item.IronRod, 10), S(Item.Concrete, 10));
        D(BuildKind.Assembler, "Assembler", "Two inputs: reinforced plates, circuits, frames.", 3, 2, 800, new Color(0.3f, 0.6f, 0.9f), S(Item.ReinforcedPlate, 3), S(Item.IronRod, 10), S(Item.CopperWire, 10));
        D(BuildKind.MinerMk2, "Miner Mk2", "Twice as fast as the Mk1.", 1, 1, 2000, new Color(1f, 0.75f, 0.2f), S(Item.ReinforcedPlate, 3), S(Item.CopperWire, 10), S(Item.IronPlate, 10));
        D(BuildKind.PowerPole, "Power Pole", "Powers every machine within 9 m. Poles link to each other within 18 m.", 1, 1, 0, new Color(0.85f, 0.8f, 0.3f), S(Item.IronRod, 2), S(Item.CopperWire, 2));
        D(BuildKind.CoalGenerator, "Coal Generator", "Burns coal for 75 MW. Feed it by belt, or tap USE to add coal by hand.", 3, 2, 0, new Color(0.6f, 0.42f, 0.32f), S(Item.IronPlate, 8), S(Item.IronRod, 6), S(Item.CopperWire, 8), S(Item.Concrete, 4));
        D(BuildKind.SolarPanel, "Solar Panel", "Free 20 MW, no fuel needed. Needs a Power Pole nearby.", 3, 3, 600, new Color(0.25f, 0.45f, 0.9f), S(Item.ReinforcedPlate, 2), S(Item.CopperWire, 15), S(Item.IronPlate, 10));

        // power use (MW) of everything that needs electricity, and what generators make
        All[(int)BuildKind.Miner].draw = 4f;
        All[(int)BuildKind.MinerMk2].draw = 10f;
        All[(int)BuildKind.Smelter].draw = 4f;
        All[(int)BuildKind.Constructor].draw = 4f;
        All[(int)BuildKind.Foundry].draw = 16f;
        All[(int)BuildKind.Assembler].draw = 15f;
        All[(int)BuildKind.CoalGenerator].gen = 75f;
        All[(int)BuildKind.SolarPanel].gen = 20f;
    }

    public static BuildDef Get(BuildKind k) { return All[(int)k]; }
    public static bool Unlocked(BuildDef d) { return Factory.Points >= d.unlock; }
}

public static class Inv
{
    public static readonly int[] c = new int[Items.Count];
    public static event Action Changed;

    static void Fire() { if (Changed != null) Changed(); }

    public static int Get(Item i) { return c[(int)i]; }
    public static void Add(Item i, int n) { c[(int)i] += n; Fire(); }
    public static void Clear() { Array.Clear(c, 0, c.Length); Fire(); }

    public static bool Has(ItemStack[] s)
    {
        for (int i = 0; i < s.Length; i++) if (c[(int)s[i].item] < s[i].n) return false;
        return true;
    }

    public static bool Spend(ItemStack[] s)
    {
        if (!Has(s)) return false;
        for (int i = 0; i < s.Length; i++) c[(int)s[i].item] -= s[i].n;
        Fire();
        return true;
    }

    public static void Give(ItemStack[] s)
    {
        for (int i = 0; i < s.Length; i++) c[(int)s[i].item] += s[i].n;
        Fire();
    }

    public static string CostText(ItemStack[] s)
    {
        string r = "";
        for (int i = 0; i < s.Length; i++) { if (i > 0) r += ", "; r += s[i].n + " " + Items.Name(s[i].item); }
        return r;
    }

    // same list, but anything the player can't afford is red
    public static string CostRich(ItemStack[] s)
    {
        string r = "";
        for (int i = 0; i < s.Length; i++)
        {
            if (i > 0) r += "\n";
            bool ok = c[(int)s[i].item] >= s[i].n;
            string t = s[i].n + " " + Items.Name(s[i].item) + "  (" + c[(int)s[i].item] + ")";
            r += ok ? t : "<color=#ff6b6b>" + t + "</color>";
        }
        return r;
    }

    public static string MissingText(ItemStack[] s)
    {
        string r = "";
        for (int i = 0; i < s.Length; i++)
        {
            int have = c[(int)s[i].item];
            if (have >= s[i].n) continue;
            if (r.Length > 0) r += ", ";
            r += (s[i].n - have) + " more " + Items.Name(s[i].item);
        }
        return r;
    }
}
