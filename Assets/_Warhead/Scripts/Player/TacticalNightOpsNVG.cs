using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalNightOpsNVG : MonoBehaviour
{
    public bool isNightRaid = false;
    public bool nvgActive = false;

    private Light sunLight;
    private Light nvgIlluminator;
    private AudioSource nvgAudio;
    private AudioClip nvgWhineClip;
    private TacticalAirDefenseSystem samSystem;
    private bool lastThermalState = false;

    void Start()
    {
        Object[] lights = FindObjectsByType(typeof(Light));
        if (lights != null)
        {
            for (int i = 0; lights.Length != i; i++)
            {
                Light l = lights[i] as Light;
                if (l != null && l.type == LightType.Directional) { sunLight = l; break; }
            }
        }
        samSystem = GetComponent(typeof(TacticalAirDefenseSystem)) as TacticalAirDefenseSystem;

        Camera cam = Camera.main;
        if (cam != null)
        {
            GameObject irObj = new GameObject("NVG_IR_Illuminator");
            irObj.transform.SetParent(cam.transform, false);
            nvgIlluminator = irObj.AddComponent(typeof(Light)) as Light;
            nvgIlluminator.type = LightType.Spot;
            nvgIlluminator.spotAngle = 98f; nvgIlluminator.range = 75f; nvgIlluminator.intensity = 2.8f;
            nvgIlluminator.color = new Color(0.30f, 0.95f, 0.50f);
            nvgIlluminator.enabled = false;
        }
        nvgAudio = gameObject.AddComponent(typeof(AudioSource)) as AudioSource;
        nvgWhineClip = BuildNVGPowerWhine();
    }

    void Update()
    {
        if (0.01f >= Time.timeScale || Keyboard.current == null) return;
        if (Keyboard.current.lKey.wasPressedThisFrame) { isNightRaid = !isNightRaid; ApplyTimeOfDay(); }
        if (Keyboard.current.yKey.wasPressedThisFrame)
        {
            nvgActive = !nvgActive;
            if (nvgIlluminator != null) nvgIlluminator.enabled = nvgActive;
            if (nvgActive && nvgAudio != null && nvgWhineClip != null) nvgAudio.PlayOneShot(nvgWhineClip, 0.7f);
            ApplyTimeOfDay();
        }

        if (samSystem == null) samSystem = GetComponent(typeof(TacticalAirDefenseSystem)) as TacticalAirDefenseSystem;
        bool samThermal = (samSystem != null && samSystem.IsSAMManned);
        bool thermalNow = nvgActive || samThermal;
        if (thermalNow || lastThermalState)
        {
            UpdateThermalSignatures(thermalNow);
            lastThermalState = thermalNow;
        }
    }
    private void UpdateThermalSignatures(bool active)
    {
        Color foeThermal = new Color(1.0f, 0.20f, 0.04f);
        Color allyThermal = new Color(0.08f, 0.88f, 1.0f);

        Object[] foes = FindObjectsByType(typeof(TacticalEnemyAI));
        if (foes != null)
        {
            for (int i = 0; foes.Length != i; i++)
            {
                TacticalEnemyAI foe = foes[i] as TacticalEnemyAI;
                if (foe == null) continue;
                Component[] comps = foe.GetComponentsInChildren(typeof(Renderer), true);
                for (int r = 0; comps.Length != r; r++)
                {
                    Renderer rend = comps[r] as Renderer;
                    if (rend == null) continue;
                    Color orig = (rend.gameObject.name == "Head") ? new Color(0.55f, 0.22f, 0.18f) : new Color(0.24f, 0.28f, 0.20f);
                    SetThermalMat(rend, active, foeThermal, orig, 2.8f);
                }
            }
        }

        Object[] allies = FindObjectsByType(typeof(TacticalFriendlyBot));
        if (allies != null)
        {
            for (int i = 0; allies.Length != i; i++)
            {
                TacticalFriendlyBot ally = allies[i] as TacticalFriendlyBot;
                if (ally == null) continue;
                Component[] comps = ally.GetComponentsInChildren(typeof(Renderer), true);
                for (int r = 0; comps.Length != r; r++)
                {
                    Renderer rend = comps[r] as Renderer;
                    if (rend == null) continue;
                    Color orig = (rend.gameObject.name == "Sphere") ? new Color(0.15f, 0.65f, 0.95f) : new Color(0.14f, 0.25f, 0.34f);
                    SetThermalMat(rend, active, allyThermal, orig, 2.3f);
                }
            }
        }

        GameObject chop = GameObject.Find("Hostile_Attack_Gunship");
        if (chop != null)
        {
            Component[] crs = chop.GetComponentsInChildren(typeof(Renderer), true);
            for (int r = 0; crs.Length != r; r++)
            {
                Renderer rend = crs[r] as Renderer;
                if (rend == null || rend.gameObject.name.StartsWith("Blade")) continue;
                Color orig = (rend.gameObject.name == "CockpitGlass") ? new Color(0.85f, 0.35f, 0.12f) : new Color(0.17f, 0.19f, 0.20f);
                SetThermalMat(rend, active, foeThermal, orig, 2.6f);
            }
        }

        GameObject jeep = GameObject.Find("Tactical_LSV_Jeep");
        if (jeep != null)
        {
            Component[] jrs = jeep.GetComponentsInChildren(typeof(Renderer), true);
            for (int r = 0; jrs.Length != r; r++)
            {
                Renderer rend = jrs[r] as Renderer;
                if (rend == null) continue;
                SetThermalMat(rend, active, allyThermal, new Color(0.21f, 0.25f, 0.18f), 1.6f);
            }
        }
    }

    private void SetThermalMat(Renderer rend, bool on, Color glowCol, Color restoreCol, float intensity)
    {
        if (rend == null) return;
        if (on)
        {
            rend.material.color = glowCol;
            rend.material.EnableKeyword("_EMISSION");
            rend.material.SetColor("_EmissionColor", glowCol * intensity);
        }
        else
        {
            rend.material.color = restoreCol;
            rend.material.SetColor("_EmissionColor", Color.black);
        }
    }

    private void ApplyTimeOfDay()
    {
        if (isNightRaid)
        {
            if (sunLight != null) { sunLight.intensity = nvgActive ? 0.35f : 0.06f; sunLight.color = nvgActive ? new Color(0.3f, 0.95f, 0.45f) : new Color(0.15f, 0.22f, 0.38f); }
            RenderSettings.fogColor = nvgActive ? new Color(0.04f, 0.20f, 0.08f) : new Color(0.02f, 0.03f, 0.05f);
            RenderSettings.ambientSkyColor = nvgActive ? new Color(0.16f, 0.48f, 0.22f) : new Color(0.04f, 0.06f, 0.10f);
        }
        else
        {
            if (sunLight != null) { sunLight.intensity = nvgActive ? 1.8f : 1.45f; sunLight.color = nvgActive ? new Color(0.4f, 1f, 0.55f) : new Color(1.0f, 0.91f, 0.76f); }
            RenderSettings.fogColor = nvgActive ? new Color(0.12f, 0.45f, 0.20f) : new Color(0.58f, 0.54f, 0.46f);
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.56f, 0.62f);
        }
    }

    private AudioClip BuildNVGPowerWhine()
    {
        int r = 44100; int l = (int)(r * 0.45f); float[] d = new float[l];
        for (int i = 0; l != i; i++) { float t = (float)i / r; d[i] = Mathf.Exp(-t * 4.5f) * Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(1800f, 5400f, Mathf.Sqrt(t / 0.45f)) * t) * 0.35f; }
        AudioClip c = AudioClip.Create("NVGWhine", l, 1, r, false); c.SetData(d, 0); return c;
    }

    void OnGUI()
    {
        if (0.01f >= Time.timeScale || !nvgActive) return;
        GUI.color = new Color(0.05f, 0.85f, 0.25f, 0.15f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUIStyle tag = new GUIStyle(GUI.skin.box);
        tag.fontSize = 10; tag.fontStyle = FontStyle.Bold; tag.alignment = TextAnchor.MiddleCenter;
        tag.normal.textColor = new Color(0.4f, 1f, 0.6f);
        GUI.color = Color.white;
        GUI.backgroundColor = new Color(0.02f, 0.12f, 0.05f, 0.88f);
        GUI.Box(new Rect(170f, 60f, 255f, 20f), "NVG THERMAL | FOE: ORANGE | ALLY: CYAN", tag);
    }
}
