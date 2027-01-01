using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalFireSupport : MonoBehaviour
{
    public int squadOrderMode = 0;
    public bool hasPingTarget = false;
    public Vector3 pingPosition;

    private float pingTimer = 0f;
    private string pingText = "";
    private TacticalFriendlyBot[] squadBots = new TacticalFriendlyBot[2];
    private int commandStep = 0;
    private int selectedBotSlot = 2;

    private TacticalHealth playerHp;
    private TacticalVoiceComms voice;
    private Camera mainCam;
    private AudioSource supportAudio;
    private AudioClip whistleBoomClip;
    private AudioClip fragBoomClip;
    private int lastStrikeKillMilestone = 0;
    private bool strikeReady = true;
    private GUIStyle badgeStyle;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) playerHp = p.GetComponent(typeof(TacticalHealth)) as TacticalHealth;
        mainCam = Camera.main;
        voice = gameObject.GetComponent(typeof(TacticalVoiceComms)) as TacticalVoiceComms;
        if (voice == null) voice = gameObject.AddComponent(typeof(TacticalVoiceComms)) as TacticalVoiceComms;
        supportAudio = gameObject.AddComponent(typeof(AudioSource)) as AudioSource;
        whistleBoomClip = BuildArtilleryClip();
        fragBoomClip = BuildBotFragBoom();

        squadBots[0] = SpawnFriendlyOperator(new Vector3(-3.5f, 0f, -2f), "BRAVO-1");
        squadBots[1] = SpawnFriendlyOperator(new Vector3(3.5f, 0f, -2f), "BRAVO-2");
    }

    public void BroadcastFragOut(string speaker, bool isFriendly)
    {
        if (voice == null) return;
        if (isFriendly) voice.Speak("frag_out", speaker, "Frag out!!", true, 1.0f, true);
        else voice.Speak("enemy_frag", speaker, "Enemy grenade incoming!!", false, 0.92f, true);
    }

    public void BotTossFrag(Vector3 fromPos, Vector3 targetPos, bool byAlly, string callsign)
    {
        BroadcastFragOut(callsign, byAlly);
        GameObject frag = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        frag.transform.position = fromPos + (targetPos - fromPos).normalized * 0.8f;
        frag.transform.localScale = new Vector3(0.09f, 0.08f, 0.09f);
        (frag.GetComponent(typeof(Renderer)) as Renderer).material.color = byAlly ? Color.cyan : new Color(0.9f, 0.25f, 0.1f);
        Rigidbody rb = frag.AddComponent(typeof(Rigidbody)) as Rigidbody;
        rb.mass = 1.1f;
        Vector3 dir = ((targetPos - fromPos).normalized + Vector3.up * 0.32f).normalized;
        rb.linearVelocity = dir * Mathf.Clamp(Vector3.Distance(fromPos, targetPos) * 0.85f, 10f, 22f);
        TacticalFragFuse fuse = frag.AddComponent(typeof(TacticalFragFuse)) as TacticalFragFuse;
        fuse.byPlayerOwner = false; fuse.InitFuse(2.5f, 7.0f, byAlly ? 150f : 55f, supportAudio, fragBoomClip);
    }

    private TacticalFriendlyBot SpawnFriendlyOperator(Vector3 pos, string callsign)
    {
        GameObject ally = new GameObject(callsign); ally.transform.position = pos;
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.transform.SetParent(ally.transform, false); body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
        body.transform.localScale = new Vector3(0.6f, 0.72f, 0.45f); Destroy(body.GetComponent(typeof(Collider)));
        (body.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(0.14f, 0.25f, 0.34f);

        GameObject helm = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        helm.transform.SetParent(ally.transform, false); helm.transform.localPosition = new Vector3(0f, 1.72f, 0f);
        helm.transform.localScale = new Vector3(0.32f, 0.34f, 0.32f); Destroy(helm.GetComponent(typeof(Collider)));
        (helm.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(0.15f, 0.65f, 0.95f);

        TacticalFriendlyBot bot = ally.AddComponent(typeof(TacticalFriendlyBot)) as TacticalFriendlyBot;
        bot.commander = this;
        return bot;
    }
    void Update()
    {
        if (0.01f >= Time.timeScale || playerHp == null || Keyboard.current == null) return;
        var kb = Keyboard.current;

        if (pingTimer > 0f) { pingTimer -= Time.deltaTime; if (0f >= pingTimer) hasPingTarget = false; }

        if (Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame && mainCam != null)
        {
            if (Physics.Raycast(mainCam.transform.position, mainCam.transform.forward, out RaycastHit pHit, 160f, ~0, QueryTriggerInteraction.Ignore))
            {
                hasPingTarget = true; pingPosition = pHit.point; pingTimer = 6.5f;
                bool hitHostile = pHit.transform.root.GetComponent(typeof(TacticalEnemyAI)) != null;
                int distM = Mathf.RoundToInt(pHit.distance);
                pingText = (hitHostile ? "HOSTILE SPOTTED [" : "RALLY POINT [") + distM + "m]";
                if (voice != null && hitHostile) voice.Speak("order_capture", "OPERATOR", "Hostile spotted, " + distM + " meters! Engage!", true, 1.0f);
            }
        }

        if (kb.zKey.wasPressedThisFrame) commandStep = (commandStep == 0) ? 1 : 0;

        if (commandStep == 1)
        {
            if (kb.f1Key.wasPressedThisFrame || kb.uKey.wasPressedThisFrame) { selectedBotSlot = 0; commandStep = 2; }
            else if (kb.f2Key.wasPressedThisFrame || kb.oKey.wasPressedThisFrame) { selectedBotSlot = 1; commandStep = 2; }
            else if (kb.f3Key.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) { selectedBotSlot = 2; commandStep = 2; }
        }
        else if (commandStep == 2)
        {
            int role = -1;
            if (kb.uKey.wasPressedThisFrame) role = 0;
            else if (kb.oKey.wasPressedThisFrame) role = 1;
            else if (kb.pKey.wasPressedThisFrame) role = 2;
            if (role >= 0)
            {
                if (selectedBotSlot == 0 || selectedBotSlot == 2) if (squadBots[0] != null) squadBots[0].AssignRole(role);
                if (selectedBotSlot == 1 || selectedBotSlot == 2) if (squadBots[1] != null) squadBots[1].AssignRole(role);
                commandStep = 0;
            }
        }

        if (!strikeReady && (playerHp.totalKills - lastStrikeKillMilestone) >= 3) strikeReady = true;
        if (strikeReady && kb.digit6Key.wasPressedThisFrame && mainCam != null)
        {
            Vector3 target = mainCam.transform.position + mainCam.transform.forward * 28f;
            if (Physics.Raycast(mainCam.transform.position, mainCam.transform.forward, out RaycastHit hit, 140f, ~0, QueryTriggerInteraction.Ignore)) target = hit.point;
            strikeReady = false; lastStrikeKillMilestone = playerHp.totalKills;
            if (voice != null) voice.Speak("artillery", "FIRE CONTROL", "Artillery barrage inbound! Danger close!", true, 0.95f, true);
            StartCoroutine(ExecuteArtilleryBarrage(target));
        }
    }

    private System.Collections.IEnumerator ExecuteArtilleryBarrage(Vector3 center)
    {
        for (int i = 0; 3 != i; i++)
        {
            Vector3 impact = center + new Vector3(Random.Range(-3.5f, 3.5f), 0.1f, Random.Range(-3.5f, 3.5f));
            if (supportAudio != null && whistleBoomClip != null) supportAudio.PlayOneShot(whistleBoomClip, 1.0f);
            yield return new WaitForSeconds(0.45f);
            GameObject blast = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            blast.transform.position = impact; blast.transform.localScale = Vector3.one * 7.5f;
            Destroy(blast.GetComponent(typeof(Collider)));
            (blast.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(1f, 0.5f, 0.1f);
            Destroy(blast, 0.18f);
            Collider[] hits = Physics.OverlapSphere(impact, 10f);
            for (int h = 0; hits.Length != h; h++)
            {
                TacticalHealth hp = hits[h].GetComponentInParent(typeof(TacticalHealth)) as TacticalHealth;
                if (hp != null && !hp.isPlayer) hp.TakeDamage(220f, false, true);
            }
        }
    }

    private AudioClip BuildBotFragBoom()
    {
        int r = 44100; int l = (int)(r * 0.85f); float[] d = new float[l]; System.Random rng = new System.Random();
        for (int i = 0; l != i; i++) { float t = (float)i / r; d[i] = Mathf.Clamp(Mathf.Exp(-t * 5f) * (((float)rng.NextDouble() * 2f - 1f) * 0.9f), -1f, 1f); }
        AudioClip c = AudioClip.Create("BotBoom", l, 1, r, false); c.SetData(d, 0); return c;
    }

    private AudioClip BuildArtilleryClip()
    {
        int r = 44100; int l = (int)(r * 1.15f); float[] d = new float[l]; System.Random rng = new System.Random();
        for (int i = 0; l != i; i++)
        {
            float t = (float)i / r;
            float w = (0.42f >= t) ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(1400f, 420f, t / 0.42f) * t) * 0.35f : 0f;
            float b = (t >= 0.42f) ? Mathf.Exp(-(t - 0.42f) * 5.5f) * (((float)rng.NextDouble() * 2f - 1f) * 0.9f + Mathf.Sin(2f * Mathf.PI * 58f * t) * 0.8f) : 0f;
            d[i] = Mathf.Clamp(w + b, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("MortarStrike", l, 1, r, false); c.SetData(d, 0); return c;
    }

    void OnGUI()
    {
        if (0.01f >= Time.timeScale || playerHp == null || playerHp.IsDead) return;
        if (badgeStyle == null)
        {
            badgeStyle = new GUIStyle(GUI.skin.box); badgeStyle.fontSize = 11; badgeStyle.fontStyle = FontStyle.Bold; badgeStyle.alignment = TextAnchor.MiddleCenter;
        }
        badgeStyle.normal.textColor = strikeReady ? new Color(1f, 0.85f, 0.25f) : new Color(0.8f, 0.85f, 0.85f);
        string label = (strikeReady ? "[6] ARTILLERY: READY!" : ("[6] ARTILLERY: " + Mathf.Max(0, 3 - (playerHp.totalKills - lastStrikeKillMilestone)) + " KILLS")) + "\n[Z] UT SQUAD MENU | [MMB] PING";
        GUI.backgroundColor = new Color(0.05f, 0.07f, 0.08f, 0.88f);
        GUI.Box(new Rect(14f, 190f, 220f, 42f), label, badgeStyle);

        if (commandStep >= 1)
        {
            GUIStyle cm = new GUIStyle(GUI.skin.box);
            cm.fontSize = 12; cm.fontStyle = FontStyle.Bold; cm.alignment = TextAnchor.MiddleLeft; cm.normal.textColor = new Color(0.5f, 1f, 0.8f);
            string menuTxt = (commandStep == 1)
                ? "  UT SQUAD SELECT:\n  [U] BRAVO-1    [O] BRAVO-2    [P] ALL SQUAD    [Z] CANCEL"
                : "  ASSIGN ORDER:\n  [U] CAPTURE SECTORS    [O] ESCORT/DEFEND ME    [P] DEFEND BASE";
            GUI.backgroundColor = new Color(0.03f, 0.10f, 0.08f, 0.94f);
            GUI.Box(new Rect(14f, 276f, 435f, 46f), menuTxt, cm);
        }

        if (hasPingTarget && mainCam != null)
        {
            Vector3 sp = mainCam.WorldToScreenPoint(pingPosition + Vector3.up * 1.2f);
            if (sp.z >= 1f)
            {
                GUI.backgroundColor = new Color(0.9f, 0.2f, 0.1f, 0.9f);
                badgeStyle.normal.textColor = Color.white;
                GUI.Box(new Rect(sp.x - 75f, Screen.height - sp.y - 24f, 150f, 22f), pingText, badgeStyle);
            }
        }
    }
}

