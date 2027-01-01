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
    private float vehicleHitTimer = 0f;
    private int hitMarkerType = 0;
    private float crackAnimTimer = 0f;
    private bool crackIsHelmet = false;
    private float damageFlashTimer = 0f;
    private float plateInsertTimer = 0f;
    private float threatDirTimer = 0f;
    private float threatAngle = 0f;

    private float respawnTimer = 0f;
    private Transform lastKillerTransform;
    private string lastKillerName = "HOSTILE TROOPER [AKM 7.62mm]";
    private int bulletsTakenThisLife = 0;
    private float damageTakenThisLife = 0f;
    private float killcamOrbitAngle = 0f;

    private Texture2D vestLeftTex;
    private Texture2D vestRightTex;
    private Texture2D helmLeftTex;
    private Texture2D helmRightTex;
    private Texture2D skullTex;
    private TacticalCombatFeedbackAudio feedbackAudio;
    private TacticalPlayerController playerCtrl;
    private TacticalWeaponHolder weaponHolder;
    private Camera mainCam;
    private GUIStyle hpStyle;

    void Start()
    {
        currentHealth = maxHealth;
        currentArmor = isPlayer ? maxArmor : 100f;
        if (isPlayer)
        {
            feedbackAudio = gameObject.AddComponent(typeof(TacticalCombatFeedbackAudio)) as TacticalCombatFeedbackAudio;
            playerCtrl = GetComponent(typeof(TacticalPlayerController)) as TacticalPlayerController;
            weaponHolder = GetComponentInChildren(typeof(TacticalWeaponHolder), true) as TacticalWeaponHolder;
            mainCam = Camera.main;
            BuildProceduralIcons();
        }
    }
    private void BuildProceduralIcons()
    {
        vestLeftTex = new Texture2D(16, 32, TextureFormat.RGBA32, false);
        vestRightTex = new Texture2D(16, 32, TextureFormat.RGBA32, false);
        helmLeftTex = new Texture2D(16, 32, TextureFormat.RGBA32, false);
        helmRightTex = new Texture2D(16, 32, TextureFormat.RGBA32, false);
        skullTex = new Texture2D(24, 24, TextureFormat.RGBA32, false);

        for (int y = 0; 32 != y; y++)
        {
            int jag = ((y / 4) % 2 == 0) ? 1 : -1;
            for (int x = 0; 16 != x; x++)
            {
                bool inVL = (y >= 4 && 28 >= y && x >= 3 && (14 + jag) >= x) && !(y >= 22 && x >= 6 && 11 >= x);
                bool inVR = (y >= 4 && 28 >= y && (1 + jag) <= x && 12 >= x) && !(y >= 22 && x >= 4 && 9 >= x);
                vestLeftTex.SetPixel(x, y, inVL ? new Color(0.15f, 0.88f, 1f, 0.95f) : Color.clear);
                vestRightTex.SetPixel(x, y, inVR ? new Color(0.15f, 0.88f, 1f, 0.95f) : Color.clear);
                float dxL = x - 15f; float dy = y - 16f;
                helmLeftTex.SetPixel(x, y, (((dxL * dxL + dy * dy) <= 135f) && (y >= 10)) ? new Color(1f, 0.25f, 0.2f, 0.95f) : Color.clear);
                helmRightTex.SetPixel(x, y, (((x * x + dy * dy) <= 135f) && (y >= 10)) ? new Color(1f, 0.25f, 0.2f, 0.95f) : Color.clear);
            }
        }
        for (int sy = 0; 24 != sy; sy++)
        {
            for (int sx = 0; 24 != sx; sx++)
            {
                float dx = sx - 11.5f; float dy = sy - 13.5f;
                bool cranium = (dx * dx + dy * dy) <= 68f;
                bool jaw = (sy >= 3 && 9 >= sy && sx >= 7 && 16 >= sx);
                bool eyeL = (sy >= 11 && 14 >= sy && sx >= 7 && 9 >= sx);
                bool eyeR = (sy >= 11 && 14 >= sy && sx >= 14 && 16 >= sx);
                bool nose = (sy >= 8 && 10 >= sy && sx >= 11 && 12 >= sx);
                bool teeth = (sy >= 3 && 5 >= sy && (sx == 9 || sx == 12 || sx == 14));
                bool on = (cranium || jaw) && !eyeL && !eyeR && !nose && !teeth;
                skullTex.SetPixel(sx, sy, on ? new Color(1f, 0.22f, 0.2f, 1f) : Color.clear);
            }
        }
        vestLeftTex.Apply(); vestRightTex.Apply(); helmLeftTex.Apply(); helmRightTex.Apply(); skullTex.Apply();
    }

    void Update()
    {
        if (!isPlayer) return;
        var kb = Keyboard.current;
        if (IsDead)
        {
            if (0f >= respawnTimer)
            {
                respawnTimer = 3.6f; killcamOrbitAngle = 0f;
                if (playerCtrl != null) playerCtrl.enabled = false;
                if (weaponHolder != null) weaponHolder.gameObject.SetActive(false);
            }
            respawnTimer -= Time.deltaTime;
            killcamOrbitAngle += Time.deltaTime * 28f;
            if (mainCam != null && lastKillerTransform != null)
            {
                Vector3 focus = lastKillerTransform.position + Vector3.up * 1.35f;
                Vector3 camOffset = Quaternion.Euler(14f, killcamOrbitAngle, 0f) * new Vector3(0f, 0.6f, -3.4f);
                mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, focus + camOffset, Time.deltaTime * 10f);
                mainCam.transform.LookAt(focus);
                mainCam.fieldOfView = 52f;
            }
            if (0f >= respawnTimer || (kb != null && kb.spaceKey.wasPressedThisFrame && 2.8f >= respawnTimer)) ExecuteRespawn();
            return;
        }
        if (kb != null)
        {
            if (kb.f1Key.wasPressedThisFrame) godMode = !godMode;
            if (kb.digit4Key.wasPressedThisFrame && 0f >= plateInsertTimer && maxArmor > currentArmor) { plateInsertTimer = 0.85f; if (feedbackAudio != null) feedbackAudio.PlayPlateInsert(); }
            if (kb.digit5Key.wasPressedThisFrame && maxHealth > currentHealth) { currentHealth = Mathf.Min(maxHealth, currentHealth + 50f); if (feedbackAudio != null) feedbackAudio.PlayPlateInsert(); }
        }
        if (plateInsertTimer > 0f) { plateInsertTimer -= Time.deltaTime; if (0f >= plateInsertTimer) currentArmor = Mathf.Min(maxArmor, currentArmor + 50f); }
        if (hitMarkerTimer > 0f) hitMarkerTimer -= Time.deltaTime; if (vehicleHitTimer > 0f) vehicleHitTimer -= Time.deltaTime;
        if (crackAnimTimer > 0f) crackAnimTimer -= Time.deltaTime;
        if (damageFlashTimer > 0f) damageFlashTimer -= Time.deltaTime;
        if (threatDirTimer > 0f) threatDirTimer -= Time.deltaTime;
    }
    private void ExecuteRespawn()
    {
        respawnTimer = 0f; currentHealth = maxHealth; currentArmor = maxArmor;
        bulletsTakenThisLife = 0; damageTakenThisLife = 0f;
        CharacterController cc = GetComponent(typeof(CharacterController)) as CharacterController;
        if (cc != null) cc.enabled = false;
        transform.position = new Vector3(0f, 0.25f, -4f);
        if (cc != null) cc.enabled = true;
        if (mainCam != null) { mainCam.transform.localPosition = Vector3.zero; mainCam.transform.localRotation = Quaternion.identity; mainCam.fieldOfView = 75f; }
        if (weaponHolder != null) weaponHolder.gameObject.SetActive(true);
        if (playerCtrl != null) playerCtrl.enabled = true;
    }

    public void NotifyIncomingHit(Vector3 attackerPos, Transform attackerTf, string killerLabel, float rawDmg)
    {
        Vector3 localDir = transform.InverseTransformDirection((attackerPos - transform.position).normalized);
        threatAngle = Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg;
        threatDirTimer = 1.15f;
        if (attackerTf != null) lastKillerTransform = attackerTf;
        if (killerLabel != null && killerLabel.Length >= 1) lastKillerName = killerLabel;
        if (!godMode) { bulletsTakenThisLife++; damageTakenThisLife += rawDmg; }
    }

    public void NotifyDamageOrigin(Vector3 attackerPos) { NotifyIncomingHit(attackerPos, null, null, 10f); }
        public void TriggerVehicleArmorFeedback()
    {
        vehicleHitTimer = 0.24f;
        if (feedbackAudio != null) feedbackAudio.PlayArmorHit();
    }
    public void AddArmorSupply(float amount) { currentArmor = Mathf.Min(maxArmor, currentArmor + amount); if (feedbackAudio != null) feedbackAudio.PlayPlateInsert(); }

    public void TriggerAttackerFeedback(int markerKind, bool brokeVest, bool killedTarget)
    {
        hitMarkerTimer = 0.20f; hitMarkerType = markerKind;
        if (killedTarget)
        {
            totalKills++; currentStreak++;
            TacticalRadarHUD rad = FindAnyObjectByType(typeof(TacticalRadarHUD)) as TacticalRadarHUD;
            if (rad != null) rad.PushKillEvent(markerKind == 2, currentStreak);
        }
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
            if (brokeArmorNow) { crackAnimTimer = 0.60f; crackIsHelmet = false; if (feedbackAudio != null) feedbackAudio.PlayArmorBreak(); }
            else if (isHeadshot) { crackAnimTimer = 0.60f; crackIsHelmet = true; if (feedbackAudio != null) feedbackAudio.PlayHeadshot(); }
            else if (feedbackAudio != null) { if (hitArmor) feedbackAudio.PlayArmorHit(); else feedbackAudio.PlayFleshHit(); }
            if (IsDead) currentStreak = 0;
        }
        if (fromPlayer)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) { TacticalHealth pHp = p.GetComponent(typeof(TacticalHealth)) as TacticalHealth; if (pHp != null) pHp.TriggerAttackerFeedback(isHeadshot ? 2 : (hitArmor ? 1 : 0), brokeArmorNow, IsDead); }
        }
        if (IsDead && !isPlayer)
        {
            TacticalEnemyAI ai = GetComponent(typeof(TacticalEnemyAI)) as TacticalEnemyAI;
            if (ai != null) ai.OnEliminated(); else Destroy(gameObject, 3f);
        }
    }
    void OnGUI()
    {
        if (!isPlayer) return;
        if (0.01f >= Time.timeScale && !IsDead) return;
        float cx = Screen.width * 0.5f; float cy = Screen.height * 0.5f;

        if (IsDead)
        {
            GUI.color = new Color(0.12f, 0.01f, 0.01f, 0.45f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, 72f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - 108f, Screen.width, 108f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUIStyle kcTitle = new GUIStyle(GUI.skin.box);
            kcTitle.fontSize = 16; kcTitle.fontStyle = FontStyle.Bold; kcTitle.alignment = TextAnchor.MiddleCenter;
            kcTitle.normal.textColor = new Color(1f, 0.3f, 0.25f);
            GUI.backgroundColor = new Color(0.08f, 0.02f, 0.02f, 0.92f);
            GUI.Box(new Rect(cx - 210f, 16f, 420f, 44f), "      KILLED IN ACTION  //  KILLCAM PREVIEW", kcTitle);
            if (skullTex != null) GUI.DrawTexture(new Rect(cx - 192f, 22f, 32f, 32f), skullTex);

            GUIStyle kcStats = new GUIStyle(GUI.skin.box);
            kcStats.fontSize = 13; kcStats.fontStyle = FontStyle.Bold; kcStats.alignment = TextAnchor.MiddleCenter;
            kcStats.normal.textColor = Color.white;
            string breakdown = "ELIMINATED BY: " + lastKillerName + "\nHITS TAKEN: " + Mathf.Max(1, bulletsTakenThisLife) + " ROUNDS   |   DAMAGE SUSTAINED: " + Mathf.CeilToInt(Mathf.Max(100f, damageTakenThisLife)) + "   |   REDEPLOY IN " + Mathf.Max(0f, respawnTimer).ToString("F1") + "s [SPACE: SKIP]";
            GUI.Box(new Rect(cx - 280f, Screen.height - 88f, 560f, 62f), breakdown, kcStats);
            return;
        }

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
        GUI.Box(new Rect(14f, Screen.height - 78f, 345f, 58f), status, hpStyle);

                if (vehicleHitTimer >= 0.001f)
        {
            GUI.color = new Color(1f, 0.78f, 0.18f, 0.96f);
            GUIStyle vm = new GUIStyle(GUI.skin.label);
            vm.fontSize = 22; vm.fontStyle = FontStyle.Bold; vm.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(cx - 24f, cy - 24f, 48f, 48f), "[X]", vm);
            GUIStyle vTag = new GUIStyle(GUI.skin.label);
            vTag.fontSize = 11; vTag.fontStyle = FontStyle.Bold; vTag.normal.textColor = new Color(1f, 0.82f, 0.2f);
            GUI.Label(new Rect(cx + 22f, cy + 10f, 110f, 20f), "ARMOR HIT", vTag);
            GUI.color = Color.white;
        }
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
            float w = 16f * pop; float h = 32f * pop;
            float baseX = cx + 28f; float baseY = cy - 10f;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(crackAnimTimer * 3f));
            Matrix4x4 oldMat = GUI.matrix;
            GUIUtility.RotateAroundPivot(-prog * 14f, new Vector2(baseX - split, baseY + h * 0.5f));
            GUI.DrawTexture(new Rect(baseX - split, baseY, w, h), crackIsHelmet ? helmLeftTex : vestLeftTex);
            GUI.matrix = oldMat;
            GUIUtility.RotateAroundPivot(prog * 14f, new Vector2(baseX + w + split, baseY + h * 0.5f));
            GUI.DrawTexture(new Rect(baseX + w * 0.55f + split, baseY, w, h), crackIsHelmet ? helmRightTex : vestRightTex);
            GUI.matrix = oldMat; GUI.color = Color.white;
        }
        if (threatDirTimer >= 0.01f)
        {
            Matrix4x4 m = GUI.matrix;
            GUIUtility.RotateAroundPivot(threatAngle, new Vector2(cx, cy));
            GUI.color = new Color(1f, 0.08f, 0.08f, Mathf.Clamp01(threatDirTimer));
            GUI.DrawTexture(new Rect(cx - 22f, cy - 105f, 44f, 10f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 10f, cy - 112f, 20f, 7f), Texture2D.whiteTexture);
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


