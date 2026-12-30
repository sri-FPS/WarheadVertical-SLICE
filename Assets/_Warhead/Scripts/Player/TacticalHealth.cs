using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    public float maxArmor = 150f;
    public bool isPlayer = false;
    public bool godMode = true;
    public float currentHealth;
    public float currentArmor;
    public int totalKills = 0;
    public int currentStreak = 0;
    public bool IsDead { get { return 0f >= currentHealth; } }

    private float hitMarkerTimer = 0f;
    private int hitMarkerType = 0;
    private float crackAnimTimer = 0f;
    private bool crackIsHelmet = false;
    private float damageFlashTimer = 0f;
    private float plateInsertTimer = 0f;
    private float threatDirTimer = 0f;
    private float threatAngle = 0f;

    private Texture2D vestLeftTex;
    private Texture2D vestRightTex;
    private Texture2D helmLeftTex;
    private Texture2D helmRightTex;
    private TacticalCombatFeedbackAudio feedbackAudio;
    private GUIStyle hpStyle;

    void Start()
    {
        currentHealth = maxHealth;
        currentArmor = isPlayer ? maxArmor : 100f;
        if (isPlayer)
        {
            feedbackAudio = gameObject.AddComponent(typeof(TacticalCombatFeedbackAudio)) as TacticalCombatFeedbackAudio;
            BuildArmorCrackIcons();
        }
    }

    private void BuildArmorCrackIcons()
    {
        vestLeftTex = new Texture2D(16, 32, TextureFormat.RGBA32, false);
        vestRightTex = new Texture2D(16, 32, TextureFormat.RGBA32, false);
        helmLeftTex = new Texture2D(16, 32, TextureFormat.RGBA32, false);
        helmRightTex = new Texture2D(16, 32, TextureFormat.RGBA32, false);

        for (int y = 0; 32 != y; y++)
        {
            int jag = ((y / 4) % 2 == 0) ? 1 : -1;
            for (int x = 0; 16 != x; x++)
            {
                bool inVestL = (y >= 4 && 28 >= y && x >= 3 && (14 + jag) >= x) && !(y >= 22 && x >= 6 && 11 >= x);
                bool inVestR = (y >= 4 && 28 >= y && (1 + jag) <= x && 12 >= x) && !(y >= 22 && x >= 4 && 9 >= x);
                vestLeftTex.SetPixel(x, y, inVestL ? new Color(0.15f, 0.88f, 1f, 0.95f) : Color.clear);
                vestRightTex.SetPixel(x, y, inVestR ? new Color(0.15f, 0.88f, 1f, 0.95f) : Color.clear);

                float dxL = x - 15f; float dy = y - 16f;
                float dxR = x - 0f;
                bool domeL = ((dxL * dxL + dy * dy) <= 135f) && (y >= 10);
                bool domeR = ((dxR * dxR + dy * dy) <= 135f) && (y >= 10);
                helmLeftTex.SetPixel(x, y, domeL ? new Color(1f, 0.25f, 0.2f, 0.95f) : Color.clear);
                helmRightTex.SetPixel(x, y, domeR ? new Color(1f, 0.25f, 0.2f, 0.95f) : Color.clear);
            }
        }
        vestLeftTex.Apply(); vestRightTex.Apply(); helmLeftTex.Apply(); helmRightTex.Apply();
    }

    void Update()
    {
        if (!isPlayer) return;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.f1Key.wasPressedThisFrame) godMode = !godMode;
            if (kb.digit5Key.wasPressedThisFrame && maxHealth > currentHealth)
            {
                currentHealth = Mathf.Min(maxHealth, currentHealth + 50f);
                if (feedbackAudio != null) feedbackAudio.PlayPlateInsert();
            }
            if (kb.digit4Key.wasPressedThisFrame && 0f >= plateInsertTimer && maxArmor > currentArmor)
            {
                plateInsertTimer = 0.85f;
                if (feedbackAudio != null) feedbackAudio.PlayPlateInsert();
            }
        }
        if (plateInsertTimer > 0f) { plateInsertTimer -= Time.deltaTime; if (0f >= plateInsertTimer) currentArmor = Mathf.Min(maxArmor, currentArmor + 50f); }
        if (hitMarkerTimer > 0f) hitMarkerTimer -= Time.deltaTime;
        if (crackAnimTimer > 0f) crackAnimTimer -= Time.deltaTime;
        if (damageFlashTimer > 0f) damageFlashTimer -= Time.deltaTime; if (threatDirTimer > 0f) threatDirTimer -= Time.deltaTime;
    }
        public void NotifyDamageOrigin(Vector3 attackerPos)
    {
        Vector3 dir = attackerPos - transform.position;
        Vector3 localDir = transform.InverseTransformDirection(dir.normalized);
        threatAngle = Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg;
        threatDirTimer = 1.1f;
    }
    public void AddArmorSupply(float amount)
    {
        currentArmor = Mathf.Min(maxArmor, currentArmor + amount);
        if (feedbackAudio != null) feedbackAudio.PlayPlateInsert();
    }

    public void TriggerAttackerFeedback(int markerKind, bool brokeVest, bool killedTarget)
    {
        hitMarkerTimer = 0.20f;
        hitMarkerType = markerKind;
        if (killedTarget) { totalKills++; currentStreak++; TacticalRadarHUD rad = FindAnyObjectByType(typeof(TacticalRadarHUD)) as TacticalRadarHUD; if (rad != null) rad.PushKillEvent(markerKind == 2, currentStreak); }

        if (markerKind == 2 && killedTarget) { crackAnimTimer = 0.55f; crackIsHelmet = true; }
        else if (brokeVest) { crackAnimTimer = 0.55f; crackIsHelmet = false; }

        if (feedbackAudio == null) return;
        if (markerKind == 2) feedbackAudio.PlayHeadshot();
        else if (brokeVest) feedbackAudio.PlayArmorBreak();
        else if (markerKind == 1) feedbackAudio.PlayArmorHit();
        else feedbackAudio.PlayFleshHit();
    }

    public void TakeDamage(float amount, bool isHeadshot, bool fromPlayer)
    {
        if (IsDead) return;
        bool hitArmor = (!isHeadshot && currentArmor > 0.5f);
        bool brokeArmorNow = false;

        if (isPlayer && godMode)
        {
            damageFlashTimer = 0.20f;
            if (feedbackAudio != null) { if (hitArmor) feedbackAudio.PlayArmorHit(); else feedbackAudio.PlayFleshHit(); }
            return;
        }

        if (hitArmor)
        {
            float absorbed = Mathf.Min(currentArmor, amount * 0.85f);
            currentArmor -= absorbed;
            currentHealth = Mathf.Max(0f, currentHealth - ((amount - absorbed) * 0.35f));
            if (0.5f >= currentArmor) { currentArmor = 0f; brokeArmorNow = true; }
        }
        else currentHealth = Mathf.Max(0f, currentHealth - amount);

        if (isPlayer)
        {
            damageFlashTimer = 0.35f;
            if (IsDead) currentStreak = 0;
        }

        if (fromPlayer)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                TacticalHealth pHp = p.GetComponent(typeof(TacticalHealth)) as TacticalHealth;
                int kind = isHeadshot ? 2 : (hitArmor ? 1 : 0);
                if (pHp != null) pHp.TriggerAttackerFeedback(kind, brokeArmorNow, IsDead);
            }
        }

        if (IsDead && !isPlayer)
        {
            TacticalEnemyAI ai = GetComponent(typeof(TacticalEnemyAI)) as TacticalEnemyAI;
            if (ai != null) ai.OnEliminated();
            else Destroy(gameObject, 3f);
        }
    }

    void OnGUI()
    {
        if (!isPlayer) return;
        if (hpStyle == null)
        {
            hpStyle = new GUIStyle(GUI.skin.box);
            hpStyle.fontSize = 14; hpStyle.fontStyle = FontStyle.Bold;
            hpStyle.alignment = TextAnchor.MiddleLeft; hpStyle.normal.textColor = Color.white;
        }

        int plates = Mathf.CeilToInt(currentArmor / 50f);
        string plateBar = (plateInsertTimer > 0f) ? "PLATING..." : ("PLATES: " + plates + "/3 (" + Mathf.CeilToInt(currentArmor) + ") [4:Plate | 5:Stim]");
        string status = "  HP: " + Mathf.CeilToInt(currentHealth) + (godMode ? " | [F1] GOD: ON" : " | [F1] GOD: OFF") + "\n  " + plateBar;
        GUI.backgroundColor = new Color(0.06f, 0.06f, 0.06f, 0.88f);
        GUI.Box(new Rect(20f, Screen.height - 78f, 410f, 58f), status, hpStyle);

        float cx = Screen.width * 0.5f; float cy = Screen.height * 0.5f;
        if (hitMarkerTimer >= 0.001f)
        {
            GUI.color = (hitMarkerType == 2) ? Color.red : ((hitMarkerType == 1) ? Color.cyan : Color.white);
            GUIStyle hm = new GUIStyle(GUI.skin.label);
            hm.fontSize = 24; hm.fontStyle = FontStyle.Bold; hm.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(cx - 22f, cy - 22f, 44f, 44f), "X", hm);
            GUI.color = Color.white;
        }

        if (crackAnimTimer >= 0.001f && vestLeftTex != null)
        {
            float prog = 1f - (crackAnimTimer / 0.55f);
            float split = Mathf.Lerp(1f, 11f, prog);
            float pop = 1f + Mathf.Sin(prog * Mathf.PI) * 0.35f;
            float alpha = Mathf.Clamp01(crackAnimTimer * 3f);
            float w = 16f * pop; float h = 32f * pop;
            float baseX = cx + 28f; float baseY = cy - 10f;

            GUI.color = new Color(1f, 1f, 1f, alpha);
            Texture2D lTex = crackIsHelmet ? helmLeftTex : vestLeftTex;
            Texture2D rTex = crackIsHelmet ? helmRightTex : vestRightTex;
            Matrix4x4 oldMat = GUI.matrix;
            GUIUtility.RotateAroundPivot(-prog * 14f, new Vector2(baseX - split, baseY + h * 0.5f));
            GUI.DrawTexture(new Rect(baseX - split, baseY, w, h), lTex);
            GUI.matrix = oldMat;
            GUIUtility.RotateAroundPivot(prog * 14f, new Vector2(baseX + w + split, baseY + h * 0.5f));
            GUI.DrawTexture(new Rect(baseX + w * 0.55f + split, baseY, w, h), rTex);
            GUI.matrix = oldMat;
            GUI.color = Color.white;
        }

                if (threatDirTimer >= 0.01f)
        {
            Matrix4x4 m = GUI.matrix;
            GUIUtility.RotateAroundPivot(threatAngle, new Vector2(cx, cy));
            GUI.color = new Color(1f, 0.1f, 0.1f, Mathf.Clamp01(threatDirTimer));
            GUI.DrawTexture(new Rect(cx - 14f, cy - 95f, 28f, 8f), Texture2D.whiteTexture);
            GUI.matrix = m; GUI.color = Color.white;
        }
        if (damageFlashTimer >= 0.001f)
        {
            GUI.color = new Color(0.85f, 0.08f, 0.08f, damageFlashTimer * 0.85f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}

