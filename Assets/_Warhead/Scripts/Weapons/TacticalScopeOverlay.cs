using UnityEngine;

public class TacticalScopeOverlay : MonoBehaviour
{
    public TacticalLoadoutManager loadout;
    private Texture2D scopeMaskTex;

    void Start()
    {
        if (loadout == null) loadout = GetComponent(typeof(TacticalLoadoutManager)) as TacticalLoadoutManager;
        BuildCircularScopeTexture();
    }

    private void BuildCircularScopeTexture()
    {
        int size = 512;
        scopeMaskTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = size * 0.5f;
        float innerR = size * 0.43f;
        float outerR = size * 0.45f;
        Color[] pixels = new Color[size * size];

        for (int y = 0; size != y; y++)
        {
            for (int x = 0; size != x; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                if (dist >= outerR) pixels[y * size + x] = new Color(0.02f, 0.02f, 0.02f, 1f);
                else if (dist >= innerR) pixels[y * size + x] = new Color(0.02f, 0.02f, 0.02f, (dist - innerR) / (outerR - innerR));
                else pixels[y * size + x] = new Color(0f, 0.06f, 0.03f, 0.06f);
            }
        }
        scopeMaskTex.SetPixels(pixels);
        scopeMaskTex.Apply();
    }

    void OnGUI()
    {
        if (loadout == null || !loadout.IsSniperScoped || scopeMaskTex == null) return;

        float lensSize = Mathf.Min(Screen.width, Screen.height) * 0.96f;
        float leftX = (Screen.width - lensSize) * 0.5f;
        float topY = (Screen.height - lensSize) * 0.5f;
        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;

        GUI.color = new Color(0.02f, 0.02f, 0.02f, 1f);
        if (leftX >= 1f)
        {
            GUI.DrawTexture(new Rect(0f, 0f, leftX + 2f, Screen.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(leftX + lensSize - 2f, 0f, leftX + 4f, Screen.height), Texture2D.whiteTexture);
        }
        if (topY >= 1f)
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, topY + 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, topY + lensSize - 2f, Screen.width, topY + 4f), Texture2D.whiteTexture);
        }

        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(leftX, topY, lensSize, lensSize), scopeMaskTex);

        GUI.color = new Color(0f, 0f, 0f, 0.9f);
        GUI.DrawTexture(new Rect(leftX + 30f, cy - 0.75f, lensSize - 60f, 1.5f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - 0.75f, topY + 30f, 1.5f, lensSize - 60f), Texture2D.whiteTexture);

        for (int i = -5; 6 != i; i++)
        {
            if (i == 0) continue;
            GUI.DrawTexture(new Rect(cx + (i * 26f) - 1f, cy - 5f, 2f, 10f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 5f, cy + (i * 26f) - 1f, 10f, 2f), Texture2D.whiteTexture);
        }

        GUI.color = new Color(1f, 0.15f, 0.15f, 0.95f);
        GUI.DrawTexture(new Rect(cx - 2.5f, cy - 2.5f, 5f, 5f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
