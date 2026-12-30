using UnityEngine;

public class TacticalOutpostBuilder : MonoBehaviour
{
    private Transform player;
    private float alphaControl = 0f;
    private float bravoControl = 0f;
    private float teamScore = 0f;
    private float enemyScore = 0f;
    private Vector3 sectorAlphaPos = new Vector3(-14f, 0f, 16f);
    private Vector3 sectorBravoPos = new Vector3(14f, 0f, 28f);
    private Renderer alphaBeacon;
    private Renderer bravoBeacon;
    private GUIStyle topHudStyle;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        BuildCompoundGeometry();
    }

    private GameObject Block(string n, Vector3 pos, Vector3 rot, Vector3 scl, Color col)
    {
        GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = n; b.transform.SetParent(transform, false);
        b.transform.position = pos; b.transform.eulerAngles = rot; b.transform.localScale = scl;
        Renderer r = b.GetComponent(typeof(Renderer)) as Renderer;
        if (r != null) r.material.color = col;
        return b;
    }

    private void BuildCompoundGeometry()
    {
        Color concrete = new Color(0.36f, 0.35f, 0.33f);
        Color bunker = new Color(0.27f, 0.28f, 0.25f);
        Color sandbag = new Color(0.44f, 0.39f, 0.29f);

        Block("Wall_North", new Vector3(0f, 2.5f, 48f), Vector3.zero, new Vector3(96f, 5f, 1f), concrete);
        Block("Wall_South", new Vector3(0f, 2.5f, -18f), Vector3.zero, new Vector3(96f, 5f, 1f), concrete);
        Block("Wall_East", new Vector3(48f, 2.5f, 15f), Vector3.zero, new Vector3(1f, 5f, 66f), concrete);
        Block("Wall_West", new Vector3(-48f, 2.5f, 15f), Vector3.zero, new Vector3(1f, 5f, 66f), concrete);

        Block("SouthTower_Deck", new Vector3(0f, 3.2f, -10f), Vector3.zero, new Vector3(8f, 0.4f, 6f), bunker);
        Block("SouthTower_Ramp", new Vector3(-6.5f, 1.6f, -10f), new Vector3(0f, 0f, -26f), new Vector3(8f, 0.3f, 2.6f), bunker);
        Block("SouthTower_Parapet", new Vector3(0f, 4.0f, -7.2f), Vector3.zero, new Vector3(8f, 1.1f, 0.4f), sandbag);

        Block("NorthTower_Deck", new Vector3(0f, 3.2f, 42f), Vector3.zero, new Vector3(8f, 0.4f, 6f), bunker);
        Block("NorthTower_ParapetL", new Vector3(-2.5f, 4.0f, 39.2f), Vector3.zero, new Vector3(2.8f, 1.1f, 0.4f), sandbag);
        Block("NorthTower_ParapetR", new Vector3(2.5f, 4.0f, 39.2f), Vector3.zero, new Vector3(2.8f, 1.1f, 0.4f), sandbag);

        Block("Bunker_Alpha_Wall1", new Vector3(-14f, 1.4f, 19.5f), Vector3.zero, new Vector3(6f, 2.8f, 0.5f), bunker);
        Block("Bunker_Alpha_Cover", new Vector3(-10.5f, 0.55f, 16f), Vector3.zero, new Vector3(0.5f, 1.1f, 5f), sandbag);
        Block("Bunker_Bravo_Wall1", new Vector3(14f, 1.4f, 31.5f), Vector3.zero, new Vector3(6f, 2.8f, 0.5f), bunker);
        Block("Bunker_Bravo_Cover", new Vector3(10.5f, 0.55f, 28f), Vector3.zero, new Vector3(0.5f, 1.1f, 5f), sandbag);

        Block("Center_ChokepointL", new Vector3(-4.5f, 1.3f, 14f), new Vector3(0f, 15f, 0f), new Vector3(5f, 2.6f, 0.6f), concrete);
        Block("Center_ChokepointR", new Vector3(4.5f, 0.55f, 14f), new Vector3(0f, -15f, 0f), new Vector3(4.5f, 1.1f, 0.6f), sandbag);

        GameObject pA = Block("Beacon_Alpha", sectorAlphaPos + Vector3.up * 2.2f, Vector3.zero, new Vector3(0.35f, 4.4f, 0.35f), Color.yellow);
        alphaBeacon = pA.GetComponent(typeof(Renderer)) as Renderer;
        GameObject pB = Block("Beacon_Bravo", sectorBravoPos + Vector3.up * 2.2f, Vector3.zero, new Vector3(0.35f, 4.4f, 0.35f), Color.red);
        bravoBeacon = pB.GetComponent(typeof(Renderer)) as Renderer;
    }

    void Update()
    {
        if (player == null) return;
        if (6.5f >= Vector3.Distance(player.position, sectorAlphaPos)) alphaControl = Mathf.Min(100f, alphaControl + Time.deltaTime * 25f);
        if (6.5f >= Vector3.Distance(player.position, sectorBravoPos)) bravoControl = Mathf.Min(100f, bravoControl + Time.deltaTime * 25f);

        bool holdA = alphaControl >= 99f;
        bool holdB = bravoControl >= 99f;
        if (alphaBeacon != null) alphaBeacon.material.color = holdA ? Color.cyan : Color.yellow;
        if (bravoBeacon != null) bravoBeacon.material.color = holdB ? Color.cyan : new Color(0.9f, 0.2f, 0.2f);

        if (holdA) teamScore += Time.deltaTime * 2f;
        else enemyScore += Time.deltaTime * 0.8f;
        if (holdB) teamScore += Time.deltaTime * 2f;
        else enemyScore += Time.deltaTime * 1.2f;
    }

    void OnGUI()
    {
        if (topHudStyle == null)
        {
            topHudStyle = new GUIStyle(GUI.skin.box);
            topHudStyle.fontSize = 14; topHudStyle.fontStyle = FontStyle.Bold;
            topHudStyle.alignment = TextAnchor.MiddleCenter; topHudStyle.normal.textColor = Color.white;
        }
        string aState = (alphaControl >= 99f) ? "SECURED" : (Mathf.FloorToInt(alphaControl) + "%");
        string bState = (bravoControl >= 99f) ? "SECURED" : (Mathf.FloorToInt(bravoControl) + "%");
        string banner = "DOMINATION  |  TASK FORCE: " + Mathf.FloorToInt(teamScore) + "   HOSTILES: " + Mathf.FloorToInt(enemyScore) + "\n[A] ALPHA: " + aState + "     [B] BRAVO: " + bState;
        GUI.backgroundColor = new Color(0.05f, 0.07f, 0.09f, 0.88f);
        GUI.Box(new Rect((Screen.width - 420f) * 0.5f, 14f, 420f, 46f), banner, topHudStyle);
    }
}
