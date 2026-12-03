using System.Collections.Generic;
using UnityEngine;

public class PowerNet
{
    public readonly List<Building> members = new List<Building>();
    public readonly List<PowerPole> poles = new List<PowerPole>();
    public float supply, demand;
    public float sat = 1f;
    public float load;
}

public class PowerPole : Building
{
    public const float BuildingRange = 9f;
    public const float PoleRange = 18f;

    public Vector3 Top { get { return transform.position + new Vector3(0f, 3.9f, 0f); } }

    public override void Build()
    {
        var t = transform;
        Vis.Box(t, new Vector3(0f, 0.15f, 0f), new Vector3(0.9f, 0.3f, 0.9f), Vis.Dark);
        Vis.Cyl(t, new Vector3(0f, 2.0f, 0f), new Vector3(0.28f, 4.0f, 0.28f), Vis.Crate);
        Vis.Box(t, new Vector3(0f, 3.7f, 0f), new Vector3(1.7f, 0.14f, 0.16f), Vis.Dark);
        Vis.Box(t, new Vector3(0f, 3.45f, 0f), new Vector3(1.2f, 0.12f, 0.14f), Vis.Dark);
        Vis.Cyl(t, new Vector3(-0.75f, 3.85f, 0f), new Vector3(0.16f, 0.22f, 0.16f), Vis.GlowAmber);
        Vis.Cyl(t, new Vector3(0.75f, 3.85f, 0f), new Vector3(0.16f, 0.22f, 0.16f), Vis.GlowAmber);
        Box(new Vector3(0f, 2.2f, 0f), new Vector3(0.9f, 4.4f, 0.9f));
    }

    public override string Status()
    {
        if (net == null) return "";
        return "Network  " + net.demand.ToString("0") + " / " + net.supply.ToString("0") + " MW";
    }
}

public class CoalGenerator : Building
{
    public const int MaxFuel = 20;
    public const float SecondsPerCoal = 12f;

    public int fuel;
    float burnLeft;
    Transform fan;

    public bool Burning { get { return burnLeft > 0f; } }
    public override bool Usable { get { return true; } }
    public override bool HumOn { get { return burnLeft > 0f && net != null && net.load > 0.01f; } }
    public override string HumClip { get { return "hum_gen"; } }

    public override void Build()
    {
        var t = transform;
        Transform kitFan;
        if (KitVis.GeneratorVis(this, out kitFan))
        {
            fan = kitFan;
            Box(new Vector3(0f, 1.6f, 0f), new Vector3(5.9f, 3.2f, 3.9f));
            return;
        }
        Vis.Box(t, new Vector3(0f, 0.12f, 0f), new Vector3(5.9f, 0.24f, 3.9f), Vis.Dark);
        Vis.Box(t, new Vector3(0f, 1.15f, -0.2f), new Vector3(4.8f, 1.8f, 2.6f), Vis.FoundryBody);
        Vis.Box(t, new Vector3(0f, 2.15f, -0.2f), new Vector3(4.2f, 0.25f, 2.2f), Vis.Dark);
        var chimA = Vis.Cyl(t, new Vector3(-1.4f, 3.2f, -0.9f), new Vector3(0.7f, 2.4f, 0.7f), Vis.Dark);
        var chimB = Vis.Cyl(t, new Vector3(1.4f, 3.2f, -0.9f), new Vector3(0.7f, 2.4f, 0.7f), Vis.Dark);
        bool a = Mdl.Swap(new[] { chimA }, "city-industrial", Mdl.K("chimney-large", "chimney-medium", "chimney"), t, new Vector3(-1.4f, 2.27f, -0.9f), Fit.Height, 2.8f);
        if (a) Mdl.Swap(new[] { chimB }, "city-industrial", Mdl.K("chimney-large", "chimney-medium", "chimney"), t, new Vector3(1.4f, 2.27f, -0.9f), Fit.Height, 2.8f);
        Vis.Box(t, new Vector3(0f, 0.9f, 1.12f), new Vector3(3.0f, 0.8f, 0.08f), Vis.GlowOrange);
        var f = Vis.Box(t, new Vector3(0f, 2.45f, 0.3f), new Vector3(1.6f, 0.1f, 0.2f), Vis.Steel);
        fan = f.transform;
        Vis.Box(t, new Vector3(2.4f, 2.4f, 0.8f), new Vector3(0.25f, 0.2f, 0.25f), Vis.GlowAmber);
        Box(new Vector3(0f, 1.2f, 0f), new Vector3(5.9f, 2.4f, 3.9f));
    }

    public override bool Accept(Item it, Building from)
    {
        if (it != Item.Coal || fuel >= MaxFuel) return false;
        fuel++;
        return true;
    }

    public override float PowerGen() { return burnLeft > 0f ? def.gen : 0f; }

    public override void Tick(float dt)
    {
        if (burnLeft <= 0f && fuel > 0 && net != null && net.demand > 0.01f)
        {
            fuel--;
            burnLeft = SecondsPerCoal;
        }
        if (burnLeft > 0f && net != null) burnLeft -= dt * net.load;
        if (burnLeft < 0f) burnLeft = 0f;
        if (fan != null && burnLeft > 0f && net != null) fan.Rotate(0f, 240f * dt * net.load, 0f);
    }

    public void AddFuel(int n)
    {
        int give = Mathf.Min(n, MaxFuel - fuel, Inv.Get(Item.Coal));
        if (give <= 0) return;
        Inv.Add(Item.Coal, -give);
        fuel += give;
    }

    public override void Interact() { Hud.OpenGenerator(this); }

    public override string Status()
    {
        if (net == null) return "not connected to a Power Pole";
        string s = "Fuel " + fuel + "/" + MaxFuel;
        s += burnLeft > 0f ? "  -  burning, " + (net.load * def.gen).ToString("0") + " MW" : (fuel > 0 ? "  -  idle" : "  -  OUT OF COAL");
        return s;
    }
}

public class SolarPanel : Building
{
    public override float PowerGen() { return def.gen; }

    public override void Build()
    {
        var t = transform;
        if (KitVis.SolarVis(t))
        {
            Box(new Vector3(0f, 0.9f, 0f), new Vector3(5.8f, 1.8f, 5.8f));
            return;
        }
        Vis.Box(t, new Vector3(0f, 0.12f, 0f), new Vector3(5.8f, 0.24f, 5.8f), Vis.Dark);
        var panelMat = GameMats.Lit(new Color(0.07f, 0.12f, 0.30f), 0.85f, 0.4f);
        for (int i = -1; i <= 1; i++)
        {
            var p = Vis.Box(t, new Vector3(i * 1.9f, 0.9f, 0f), new Vector3(1.7f, 0.1f, 4.6f), panelMat);
            p.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            Vis.Box(t, new Vector3(i * 1.9f, 0.45f, -0.2f), new Vector3(0.12f, 0.9f, 0.12f), Vis.Steel);
        }
        Vis.Box(t, new Vector3(2.5f, 0.5f, 2.3f), new Vector3(0.25f, 0.2f, 0.25f), Vis.GlowGreen);
        Box(new Vector3(0f, 0.6f, 0f), new Vector3(5.8f, 1.2f, 5.8f));
    }

    public override string Status()
    {
        return net == null ? "not connected to a Power Pole" : "producing " + def.gen.ToString("0") + " MW";
    }
}
