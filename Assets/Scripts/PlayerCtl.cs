using UnityEngine;
using UnityEngine.EventSystems;

// First-person player: touch movement / look, hand mining, using machines, and the build / demolish tools.
public class PlayerCtl : MonoBehaviour
{
    public static PlayerCtl I;
    public enum Mode { Normal, Build, Demolish }

    const int MaskTerrain = 1 << 8, MaskBuildings = 1 << 9, MaskNodes = 1 << 10;

    public Mode mode = Mode.Normal;
    public BuildDef sel;
    public int rot;
    public bool active;
    public bool jumpReq;

    // read by the HUD to draw the joystick
    public bool JoyActive;
    public Vector2 JoyOrigin, JoyKnob;

    CharacterController cc;
    Transform camRoot;
    Camera cam;
    float yaw, pitch, vy;
    int joyFinger = -1, lookFinger = -1;
    Vector2 moveIn;
    float mineT, stepDist;

    // build ghost
    GameObject ghost;
    Renderer[] ghostRends;
    Material gOk, gBad;
    bool ghostValid;
    bool placePrev;
    bool haveLast;
    Vector2Int lastBeltCell;
    Building lastRemoved;

    public float Yaw { get { return yaw; } }

    public void Init(CharacterController c, Transform root, Camera camera)
    {
        I = this;
        cc = c; camRoot = root; cam = camera;
        gOk = GameMats.Ghost(new Color(0.2f, 1f, 0.4f, 0.42f));
        gBad = GameMats.Ghost(new Color(1f, 0.25f, 0.2f, 0.42f));
    }

    public void Teleport(Vector3 p, float newYaw)
    {
        cc.enabled = false;
        transform.position = p;
        cc.enabled = true;
        yaw = newYaw; pitch = 8f; vy = 0f;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        camRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    // ------------------------------------------------------------------ update
    void Update()
    {
        if (!active || Factory.I == null) return;
        bool blocked = Hud.Blocking;
        HandleTouch(blocked);
        Move(blocked);

        if (blocked) { SetGhost(false); return; }

        if (mode == Mode.Normal) UpdateNormal();
        else if (mode == Mode.Build) UpdateBuild();
        else UpdateDemolish();
    }

    void HandleTouch(bool blocked)
    {
        if (blocked)
        {
            joyFinger = -1; lookFinger = -1; JoyActive = false; moveIn = Vector2.zero;
            return;
        }
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Began)
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId)) continue;
                if (t.position.x < Screen.width * 0.42f)
                {
                    if (joyFinger < 0) { joyFinger = t.fingerId; JoyOrigin = t.position; JoyKnob = t.position; JoyActive = true; }
                }
                else if (lookFinger < 0) lookFinger = t.fingerId;
            }
            else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
            {
                if (t.fingerId == joyFinger) { joyFinger = -1; JoyActive = false; moveIn = Vector2.zero; }
                if (t.fingerId == lookFinger) lookFinger = -1;
            }
            else
            {
                if (t.fingerId == joyFinger)
                {
                    Vector2 d = t.position - JoyOrigin;
                    float r = Screen.height * 0.11f;
                    moveIn = Vector2.ClampMagnitude(d / r, 1f);
                    JoyKnob = JoyOrigin + moveIn * r;
                }
                else if (t.fingerId == lookFinger)
                {
                    yaw += t.deltaPosition.x / Screen.height * 150f;
                    pitch -= t.deltaPosition.y / Screen.height * 150f;
                    pitch = Mathf.Clamp(pitch, -85f, 85f);
                }
            }
        }
    }

    void Move(bool blocked)
    {
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        camRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        Vector2 mv = blocked ? Vector2.zero : moveIn;
        Vector3 dir = transform.right * mv.x + transform.forward * mv.y;
        if (cc.isGrounded)
        {
            if (vy < 0f) vy = -2f;
            if (jumpReq && !blocked) vy = 7f;
        }
        jumpReq = false;
        vy -= 22f * Time.deltaTime;
        Vector3 vel = dir * 7.5f;
        vel.y = vy;
        Vector3 before = transform.position;
        cc.Move(vel * Time.deltaTime);
        if (cc.isGrounded)
        {
            Vector3 d = transform.position - before; d.y = 0f;
            stepDist += d.magnitude;
            if (stepDist > 2.3f) { stepDist = 0f; Sfx.Play("step", 0.35f, Random.Range(0.85f, 1.1f)); }
        }

        if (transform.position.y < -20f) Teleport(G.CellCenter(G.N / 2, G.N / 2) + Vector3.up * 0.5f, yaw);
    }

    // ------------------------------------------------------------------ normal mode: mine, look at things, use
    void UpdateNormal()
    {
        SetGhost(false);
        RaycastHit hit;
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);

        // info text for whatever is under the crosshair
        string info = "";
        if (Physics.Raycast(ray, out hit, 9f, MaskBuildings | MaskNodes))
        {
            var b = hit.collider.GetComponentInParent<Building>();
            var n = hit.collider.GetComponentInParent<ResourceNode>();
            if (b != null)
            {
                info = "<b>" + b.def.name + "</b>";
                string st = b.Status();
                if (st.Length > 0) info += "\n" + st;
                if (b.Usable) info += "\n<size=26>tap USE to open</size>";
            }
            else if (n != null) info = "<b>" + Items.Name(n.item) + " node</b> (" + n.PurityName + ")\n<size=26>hold MINE to gather, or build a Miner on it</size>";
        }
        Hud.SetInfo(info);

        // hold to hand-mine
        if (Hud.MineHeld && Physics.Raycast(ray, out hit, 6f, MaskNodes))
        {
            var n = hit.collider.GetComponentInParent<ResourceNode>();
            if (n != null)
            {
                mineT += Time.deltaTime;
                if (mineT >= 0.4f)
                {
                    mineT = 0f;
                    Inv.Add(n.item, 2);
                    Hud.Say("+2 " + Items.Name(n.item));
                    Sfx.Play("mine", 0.7f, Random.Range(0.9f, 1.12f));
                }
                return;
            }
        }
        mineT = 0f;
    }

    public void UseOnce()
    {
        if (mode != Mode.Normal || Hud.Blocking) return;
        RaycastHit hit;
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        if (Physics.Raycast(ray, out hit, 7f, MaskBuildings))
        {
            var b = hit.collider.GetComponentInParent<Building>();
            if (b != null)
            {
                if (b.Usable) b.Interact();
                else Hud.Say(b.def.name + ": " + b.Status().Replace("\n", "  "));
                return;
            }
        }
        Hud.Say("Nothing to use here");
    }

    // ------------------------------------------------------------------ build mode
    public void BeginBuild(BuildDef d)
    {
        sel = d;
        mode = Mode.Build;
        haveLast = false;
        MakeGhost(d);
        Hud.I.SetMode(mode, d);
    }

    public void BeginDemolish()
    {
        mode = Mode.Demolish;
        sel = null;
        lastRemoved = null;
        SetGhost(false);
        Hud.I.SetMode(mode, null);
    }

    public void CancelTool()
    {
        mode = Mode.Normal;
        sel = null;
        haveLast = false;
        SetGhost(false);
        Hud.I.SetMode(mode, null);
    }

    public void Rotate() { rot = (rot + 1) % 4; }

    static float GhostHeight(BuildKind k)
    {
        switch (k)
        {
            case BuildKind.Belt: return 0.3f;
            case BuildKind.Splitter:
            case BuildKind.Merger: return 0.6f;
            case BuildKind.Storage: return 1.4f;
            case BuildKind.PowerPole: return 4.0f;
            case BuildKind.CoalGenerator: return 3.0f;
            case BuildKind.SolarPanel: return 1.4f;
            case BuildKind.Miner:
            case BuildKind.MinerMk2: return 3.0f;
            default: return 2.4f;
        }
    }

    void MakeGhost(BuildDef d)
    {
        if (ghost != null) Destroy(ghost);
        ghost = new GameObject("Ghost");
        float h = GhostHeight(d.kind);
        var box = Vis.Box(ghost.transform, new Vector3(0f, h * 0.5f, 0f), new Vector3(d.w * 2f - 0.2f, h, d.d * 2f - 0.2f), gOk);
        var arrow = Vis.Cone(ghost.transform, new Vector3(0f, 0.3f, d.d * 1f + 0.1f), new Vector3(0.9f, 0.9f, 0.9f), gOk);
        arrow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        ghostRends = new[] { box.GetComponent<Renderer>(), arrow.GetComponent<Renderer>() };
        ghost.SetActive(false);
    }

    void SetGhost(bool on)
    {
        if (ghost != null && ghost.activeSelf != on) ghost.SetActive(on);
    }

    void UpdateBuild()
    {
        if (sel == null || ghost == null) { CancelTool(); return; }
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        RaycastHit hit;
        bool pDown = Hud.PlaceHeld;
        bool edge = pDown && !placePrev;
        placePrev = pDown;
        if (!pDown) haveLast = false;

        if (!Physics.Raycast(ray, out hit, 22f, MaskTerrain | MaskBuildings | MaskNodes))
        {
            SetGhost(false);
            Hud.SetInfo("<b>" + sel.name + "</b>\n<size=26>aim at the ground</size>");
            return;
        }
        Vector2Int aim = G.CellOf(hit.point + hit.normal * 0.05f);

        int useRot = rot;
        bool isBelt = sel.kind == BuildKind.Belt;
        if (isBelt && haveLast)
        {
            int ddx = aim.x - lastBeltCell.x, ddz = aim.y - lastBeltCell.y;
            if (Mathf.Abs(ddx) + Mathf.Abs(ddz) == 1) useRot = G.DirOf(ddx, ddz);
        }

        int fx = G.DX[useRot], fz = G.DZ[useRot];
        Vector2Int anchor = new Vector2Int(aim.x - fx * (sel.d / 2), aim.y - fz * (sel.d / 2));

        string why;
        Belt existing = isBelt ? Factory.I.At(anchor.x, anchor.y) as Belt : null;
        bool valid = existing != null || Factory.I.CanPlace(sel, anchor.x, anchor.y, useRot, out why);
        if (existing != null) why = "";
        else Factory.I.CanPlace(sel, anchor.x, anchor.y, useRot, out why);
        bool afford = Inv.Has(sel.cost);
        ghostValid = valid;

        Vector3 fwd = new Vector3(fx, 0f, fz);
        ghost.transform.position = G.CellCenter(anchor.x, anchor.y) + fwd * ((sel.d - 1) * 0.5f * G.CELL);
        ghost.transform.rotation = Quaternion.Euler(0f, useRot * 90f, 0f);
        Material gm = (valid && (afford || existing != null)) ? gOk : gBad;
        for (int i = 0; i < ghostRends.Length; i++) ghostRends[i].sharedMaterial = gm;
        SetGhost(true);

        string info = "<b>" + sel.name + "</b>";
        if (!valid) info += "\n<color=#ff8080>" + why + "</color>";
        else if (existing != null) info += "\nrotate belt";
        else if (!afford) info += "\n<color=#ff8080>need " + Inv.MissingText(sel.cost) + "</color>";
        else info += "\n<size=26>" + Inv.CostText(sel.cost) + "</size>";
        Hud.SetInfo(info);

        if (isBelt)
        {
            if (pDown && (!haveLast || aim != lastBeltCell)) PlaceBelt(anchor, useRot, existing);
        }
        else if (edge)
        {
            if (!valid) { Hud.Say(why); Sfx.Play("error", 0.6f); }
            else if (!afford) { Hud.Say("Need " + Inv.MissingText(sel.cost)); Sfx.Play("error", 0.6f); }
            else
            {
                Inv.Spend(sel.cost);
                Factory.I.Place(sel, anchor.x, anchor.y, useRot);
                Sfx.Play("place", 0.9f, Random.Range(0.95f, 1.08f));
            }
        }
    }

    void PlaceBelt(Vector2Int cell, int useRot, Belt existing)
    {
        if (existing == null)
        {
            string why;
            if (!Factory.I.CanPlace(sel, cell.x, cell.y, useRot, out why)) { Hud.Say(why); Sfx.Play("error", 0.6f); return; }
            if (!Inv.Spend(sel.cost)) { Hud.Say("Need " + Inv.MissingText(sel.cost)); Sfx.Play("error", 0.6f); return; }
        }
        // turn the previous belt of this drag towards the new one so the line bends smoothly
        if (haveLast)
        {
            var lb = Factory.I.At(lastBeltCell.x, lastBeltCell.y) as Belt;
            if (lb != null && lb.rot != useRot && Mathf.Abs(cell.x - lastBeltCell.x) + Mathf.Abs(cell.y - lastBeltCell.y) == 1)
                Factory.I.SetBeltRot(lb, useRot);
        }
        if (existing != null)
        {
            if (existing.rot != useRot) Factory.I.SetBeltRot(existing, useRot);
        }
        else { Factory.I.Place(sel, cell.x, cell.y, useRot); Sfx.Play("place", 0.55f, Random.Range(1.0f, 1.25f)); }
        lastBeltCell = cell;
        haveLast = true;
    }

    // ------------------------------------------------------------------ demolish mode
    void UpdateDemolish()
    {
        SetGhost(false);
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        RaycastHit hit;
        Building b = null;
        if (Physics.Raycast(ray, out hit, 14f, MaskBuildings)) b = hit.collider.GetComponentInParent<Building>();

        Hud.SetInfo(b != null ? "<color=#ff8080><b>Remove " + b.def.name + "</b></color>\n<size=26>full refund</size>" : "<color=#ff8080><b>DEMOLISH</b></color>\n<size=26>aim at a building and hold REMOVE</size>");
        bool pDown = Hud.PlaceHeld;
        if (!pDown) lastRemoved = null;
        if (pDown && b != null && b != lastRemoved)
        {
            Inv.Give(b.def.cost);
            Hud.Say("Removed " + b.def.name);
            Sfx.Play("remove", 0.8f);
            Factory.I.Remove(b);
            lastRemoved = b;
        }
    }
}
