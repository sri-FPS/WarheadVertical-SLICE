using UnityEngine;

public class TacticalRadarHUD : MonoBehaviour
{
    public float radarRange = 50f;
    public float radarSize = 142f;

    private Transform player;
    private TacticalHealth playerHealth;
    private GUIStyle radarBoxStyle;
    private GUIStyle blipLabelStyle;
    private GUIStyle streakStyle;
    private string[] killFeed = new string[4];
    private float[] killFeedTimers = new float[4];
    private string streakBanner = "";
    private float streakBannerTimer = 0f;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { player = p.transform; playerHealth = p.GetComponent(typeof(TacticalHealth)) as TacticalHealth; }
    }

        public void PushSquadNotice(string msg)
    {
        streakBanner = msg;
        streakBannerTimer = 1.6f;
    }
    public void PushKillEvent(bool headshot, int streak)
    {
        for (int i = 3; i != 0; i--) { killFeed[i] = killFeed[i - 1]; killFeedTimers[i] = killFeedTimers[i - 1]; }
        killFeed[0] = "OPERATOR  " + (headshot ? "[HEADSHOT]" : "[ELIMINATED]") + "  HOSTILE TROOPER";
        killFeedTimers[0] = 4.5f;

        if (streak == 2) { streakBanner = "DOUBLE KILL!"; streakBannerTimer = 1.8f; }
        else if (streak == 3) { streakBanner = "TRIPLE KILL!"; streakBannerTimer = 1.8f; }
        else if (streak == 5) { streakBanner = "MERCILESS (5X)!"; streakBannerTimer = 2.2f; }
        else if (streak >= 8) { streakBanner = "WARHEAD RAMPAGE (" + streak + "X)!"; streakBannerTimer = 2.2f; }
    }

    void Update()
    {
        if (streakBannerTimer > 0f) streakBannerTimer -= Time.deltaTime;
        for (int i = 0; 4 != i; i++) if (killFeedTimers[i] > 0f) killFeedTimers[i] -= Time.deltaTime;
    }

    void OnGUI()
    {
        if (0.01f >= Time.timeScale || player == null) return;
        if (radarBoxStyle == null)
        {
            radarBoxStyle = new GUIStyle(GUI.skin.box);
            radarBoxStyle.fontSize = 11; radarBoxStyle.fontStyle = FontStyle.Bold;
            radarBoxStyle.alignment = TextAnchor.UpperCenter; radarBoxStyle.normal.textColor = new Color(0.7f, 0.95f, 0.8f);
            blipLabelStyle = new GUIStyle(GUI.skin.label);
            blipLabelStyle.fontSize = 10; blipLabelStyle.fontStyle = FontStyle.Bold; blipLabelStyle.alignment = TextAnchor.MiddleCenter;
            streakStyle = new GUIStyle(GUI.skin.box);
            streakStyle.fontSize = 16; streakStyle.fontStyle = FontStyle.Bold; streakStyle.alignment = TextAnchor.MiddleCenter;
            streakStyle.normal.textColor = new Color(1f, 0.82f, 0.2f);
        }

        Rect mapRect = new Rect(18f, 16f, radarSize, radarSize);
        GUI.backgroundColor = new Color(0.03f, 0.08f, 0.06f, 0.88f);
        GUI.Box(mapRect, "UAV TACTICAL RADAR", radarBoxStyle);

        Vector2 center = new Vector2(mapRect.x + radarSize * 0.5f, mapRect.y + radarSize * 0.54f);
        float scale = (radarSize * 0.42f) / radarRange;

        DrawWorldBlip(center, scale, new Vector3(-14f, 0f, 16f), Color.yellow, "A");
        DrawWorldBlip(center, scale, new Vector3(14f, 0f, 28f), Color.cyan, "B");

        TacticalEnemyAI[] bots = FindObjectsByType(typeof(TacticalEnemyAI)) as TacticalEnemyAI[];
        if (bots != null)
        {
            for (int i = 0; bots.Length != i; i++)
                if (bots[i] != null && !bots[i].IsEliminated) DrawWorldBlip(center, scale, bots[i].transform.position, new Color(1f, 0.2f, 0.2f), "");
        }

                TacticalFriendlyBot[] allies = FindObjectsByType(typeof(TacticalFriendlyBot)) as TacticalFriendlyBot[];
        if (allies != null)
        {
            for (int a = 0; allies.Length != a; a++)
                if (allies[a] != null) DrawWorldBlip(center, scale, allies[a].transform.position, new Color(0.2f, 0.65f, 1f), "");
        }
        GUI.color = Color.green;
        GUI.DrawTexture(new Rect(center.x - 3f, center.y - 3f, 6f, 6f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (playerHealth != null)
        {
            GUIStyle statStyle = new GUIStyle(radarBoxStyle);
            statStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Box(new Rect(14f, 162f, 165f, 24f), "KILLS: " + playerHealth.totalKills + "  |  STREAK: " + playerHealth.currentStreak, statStyle);
        }

        for (int i = 0; 4 != i; i++)
        {
            if (killFeedTimers[i] >= 0.05f && killFeed[i] != null)
            {
                GUIStyle kf = new GUIStyle(GUI.skin.box);
                kf.fontSize = 11; kf.fontStyle = FontStyle.Bold; kf.alignment = TextAnchor.MiddleRight;
                kf.normal.textColor = killFeed[i].Contains("HEADSHOT") ? new Color(1f, 0.45f, 0.4f) : Color.white;
                GUI.Box(new Rect(Screen.width - 335f, 66f + (i * 25f), 317f, 23f), killFeed[i] + "  ", kf);
            }
        }

        if (streakBannerTimer >= 0.05f)
        {
            GUI.backgroundColor = new Color(0.15f, 0.08f, 0.02f, 0.9f);
            GUI.Box(new Rect((Screen.width - 250f) * 0.5f, 72f, 250f, 34f), streakBanner, streakStyle);
        }
    }

    private void DrawWorldBlip(Vector2 center, float scale, Vector3 worldPos, Color col, string label)
    {
        Vector3 localOffset = Quaternion.Euler(0f, -player.eulerAngles.y, 0f) * (worldPos - player.position);
        float bx = Mathf.Clamp(localOffset.x * scale, -radarSize * 0.42f, radarSize * 0.42f);
        float by = Mathf.Clamp(-localOffset.z * scale, -radarSize * 0.40f, radarSize * 0.40f);
        GUI.color = col;
        if (label.Length >= 1) { blipLabelStyle.normal.textColor = col; GUI.Label(new Rect(center.x + bx - 8f, center.y + by - 8f, 16f, 16f), label, blipLabelStyle); }
        else GUI.DrawTexture(new Rect(center.x + bx - 3f, center.y - 3f, 6f, 6f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}



