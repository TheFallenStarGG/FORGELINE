using UnityEngine;

// Creates URP materials at runtime from base materials that BuildScript stores in Assets/Resources.
// (Using the stored base materials is what keeps their shader variants in the build.)
public static class GameMats
{
    static Material lit, emi, inst, ghost, unlit;

    static Material LoadBase(string res, string shader)
    {
        var m = Resources.Load<Material>(res);
        if (m == null)
        {
            var sh = Shader.Find(shader);
            if (sh == null) sh = Shader.Find("Hidden/InternalErrorShader");
            m = new Material(sh);
        }
        return m;
    }

    public static Material Lit(Color c, float smooth = 0.3f, float metal = 0f, Texture tex = null)
    {
        if (lit == null) lit = LoadBase("BaseLit", "Universal Render Pipeline/Lit");
        var m = new Material(lit);
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        return m;
    }

    public static Material Emissive(Color c, Color e, float intensity = 1.6f)
    {
        if (emi == null) emi = LoadBase("BaseLitEmissive", "Universal Render Pipeline/Lit");
        var m = new Material(emi);
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", 0.3f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(e.r * intensity, e.g * intensity, e.b * intensity, 1f));
        return m;
    }

    public static Material Instanced(Color c, float smooth, float metal)
    {
        if (inst == null) inst = LoadBase("BaseLitInst", "Universal Render Pipeline/Lit");
        var m = new Material(inst);
        m.enableInstancing = true;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        return m;
    }

    public static Material Unlit(Color c)
    {
        if (unlit == null) unlit = LoadBase("BaseUnlit", "Universal Render Pipeline/Unlit");
        var m = new Material(unlit);
        m.SetColor("_BaseColor", c);
        return m;
    }

    public static Material Ghost(Color c)
    {
        if (ghost == null) ghost = LoadBase("BaseLitGhost", "Universal Render Pipeline/Lit");
        var m = new Material(ghost);
        m.SetColor("_BaseColor", c);
        return m;
    }
}
