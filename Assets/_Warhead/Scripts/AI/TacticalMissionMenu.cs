using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalMissionMenu : MonoBehaviour
{
    public bool menuOpen = true;
    public int gameModeIndex = 0;
    private string[] modes = new string[] { "DOMINATION (Sector A & B Control)", "TEAM DEATHMATCH (First to 30 Kills)" };
    private TacticalPlayerController playerCtrl;
    private TacticalHealth playerHp;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            playerCtrl = p.GetComponent(typeof(TacticalPlayerController)) as TacticalPlayerController;
            playerHp = p.GetComponent(typeof(TacticalHealth)) as TacticalHealth;
        }
        SetMenuState(true);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.tabKey.wasPressedThisFrame)
        {
            SetMenuState(!menuOpen);
            return;
        }

        if (menuOpen && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
        {
            SetMenuState(false);
        }
    }

    private void SetMenuState(bool open)
    {
        menuOpen = open;
        Time.timeScale = open ? 0f : 1f; AudioListener.pause = open;
        if (playerCtrl != null) playerCtrl.enabled = !open;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
    }

    void OnGUI()
    {
        if (gameModeIndex == 1 && playerHp != null && !menuOpen)
        {
            GUIStyle tdmBox = new GUIStyle(GUI.skin.box);
            tdmBox.fontSize = 13; tdmBox.fontStyle = FontStyle.Bold; tdmBox.alignment = TextAnchor.MiddleCenter;
            tdmBox.normal.textColor = Color.white;
            GUI.backgroundColor = new Color(0.05f, 0.08f, 0.05f, 0.88f);
            GUI.Box(new Rect((Screen.width - 320f) * 0.5f, 64f, 320f, 28f), "TDM TARGET: " + playerHp.totalKills + " / 30 ELIMINATIONS", tdmBox);
        }

        if (!menuOpen) return;

        GUI.color = new Color(0.02f, 0.03f, 0.04f, 0.92f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float w = Mathf.Min(580f, Screen.width - 40f);
        float h = Mathf.Min(380f, Screen.height - 30f);
        float x = (Screen.width - w) * 0.5f;
        float y = (Screen.height - h) * 0.5f;

        GUIStyle card = new GUIStyle(GUI.skin.box);
        GUI.backgroundColor = new Color(0.08f, 0.11f, 0.13f, 0.98f);
        GUI.Box(new Rect(x, y, w, h), "", card);

        GUI.color = new Color(0.95f, 0.75f, 0.2f, 1f);
        GUI.DrawTexture(new Rect(x, y, w, 3f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUIStyle title = new GUIStyle(GUI.skin.label);
        title.fontSize = 18; title.fontStyle = FontStyle.Bold; title.alignment = TextAnchor.MiddleCenter;
        title.normal.textColor = new Color(0.95f, 0.78f, 0.25f);
        GUI.Label(new Rect(x + 12f, y + 12f, w - 24f, 28f), "SECTOR ZERO // TACTICAL BRIEFING", title);

        GUIStyle btn = new GUIStyle(GUI.skin.button);
        btn.fontSize = 13; btn.fontStyle = FontStyle.Bold;
        GUI.backgroundColor = new Color(0.16f, 0.22f, 0.26f, 1f);
        if (GUI.Button(new Rect(x + 24f, y + 48f, w - 48f, 32f), "OPERATION MODE: " + modes[gameModeIndex] + " (Click to Switch)", btn))
        {
            gameModeIndex = (gameModeIndex + 1) % modes.Length;
        }

        if (playerCtrl != null)
        {
            GUIStyle lbl = new GUIStyle(GUI.skin.label);
            lbl.fontSize = 12; lbl.fontStyle = FontStyle.Bold; lbl.normal.textColor = new Color(0.8f, 0.88f, 0.9f);
            GUI.Label(new Rect(x + 24f, y + 88f, w - 48f, 20f), "AIM SENSITIVITY: " + playerCtrl.mouseSensitivity.ToString("F2"));
            playerCtrl.mouseSensitivity = GUI.HorizontalSlider(new Rect(x + 24f, y + 110f, w - 48f, 18f), playerCtrl.mouseSensitivity, 0.04f, 0.45f);
        }

        GUIStyle grid = new GUIStyle(GUI.skin.box);
        grid.fontSize = 11; grid.alignment = TextAnchor.MiddleLeft; grid.wordWrap = true;
        grid.padding = new RectOffset(12, 12, 8, 8); grid.normal.textColor = new Color(0.85f, 0.92f, 0.88f);
        string binds = "MOVEMENT:  [WASD] Move  |  [Shift x1/x2] Sprint / Sky Tac-Sprint  |  [C] Slide  |  [Q/E] Lean\n"
            + "WEAPONS:   [1] KA-203   [2] .338 Sniper   [3] 1A 9mm   |   [T] Mount Cover   |   [Alt] Hold Breath\n"
            + "CW MODS:   [H] CW Tube / Iron   |   [J] Suppressor   |   [K] Laser   |   [I] Inspect Weapon\n"
            + "COMBAT:    [G] Cook Frag   [X] Flash   [V] Knife   [4] Plate   [5] Stim   [E] .50 Cal HMG Turret";
        GUI.backgroundColor = new Color(0.04f, 0.06f, 0.07f, 0.95f);
        GUI.Box(new Rect(x + 24f, y + 134f, w - 48f, h - 196f), binds, grid);

        GUI.backgroundColor = new Color(0.14f, 0.68f, 0.34f, 1f);
        if (GUI.Button(new Rect(x + 60f, y + h - 50f, w - 120f, 38f), "DEPLOY TO COMBAT ZONE  [CLICK or SPACE]", btn))
        {
            SetMenuState(false);
        }
    }
}

