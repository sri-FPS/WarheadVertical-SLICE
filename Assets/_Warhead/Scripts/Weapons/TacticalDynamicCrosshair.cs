using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalDynamicCrosshair : MonoBehaviour
{
    public TacticalFirearm firearm;
    public TacticalWeaponHolder holder;
    public TacticalPlayerController player;

    private float currentSpread = 10f;
    private float fireBloom = 0f;

    void Start()
    {
        if (firearm == null) firearm = GetComponent(typeof(TacticalFirearm)) as TacticalFirearm;
        if (holder == null) holder = GetComponentInParent(typeof(TacticalWeaponHolder)) as TacticalWeaponHolder;
        if (player == null) player = GetComponentInParent(typeof(TacticalPlayerController)) as TacticalPlayerController;
    }

    public void AddShotBloom(float amount)
    {
        fireBloom = Mathf.Min(26f, fireBloom + amount);
    }

    void Update()
    {
        fireBloom = Mathf.Lerp(fireBloom, 0f, Time.deltaTime * 10f);
        float attachPenalty = (firearm != null) ? (firearm.hipSpreadDegrees * 4.5f) : 10f; float target = 4f + attachPenalty;
        if (player != null)
        {
            if (player.IsTacSprinting) target = 30f;
            else if (player.IsSprinting) target = 22f;
            else if (player.IsSliding) target = 16f;
        }
        if (Keyboard.current != null && (Keyboard.current.wKey.isPressed || Keyboard.current.aKey.isPressed || Keyboard.current.sKey.isPressed || Keyboard.current.dKey.isPressed))
        {
            target += 5f;
        }
        currentSpread = Mathf.Lerp(currentSpread, target + fireBloom, Time.deltaTime * 14f);
    }

    void OnGUI()
    {
        if (firearm == null || Mouse.current == null) return;
        bool ads = Mouse.current.rightButton.isPressed;
        bool mounted = holder != null && holder.currentMount != TacticalWeaponHolder.MountSide.None;
        if (ads || mounted) return;

        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;
        float gap = currentSpread;
        bool isSniper = firearm.weaponName.Contains("SABER");
        bool isPistol = firearm.weaponName.Contains("PISTOL");

        Color mainCol = new Color(0.85f, 1f, 0.9f, 0.9f);
        Color shadow = new Color(0f, 0f, 0f, 0.75f);

        if (isSniper)
        {
            DrawBar(cx - gap - 14f, cy - 1f, 14f, 2f, mainCol, shadow);
            DrawBar(cx + gap, cy - 1f, 14f, 2f, mainCol, shadow);
            DrawBar(cx - 1f, cy + gap, 2f, 12f, mainCol, shadow);
            DrawBar(cx - 1.5f, cy - 1.5f, 3f, 3f, new Color(1f, 0.3f, 0.2f, 0.9f), shadow);
        }
        else if (isPistol)
        {
            float pGap = gap * 0.7f;
            DrawBar(cx - pGap - 7f, cy - 1f, 7f, 2f, mainCol, shadow);
            DrawBar(cx + pGap, cy - 1f, 7f, 2f, mainCol, shadow);
            DrawBar(cx - 1f, cy + pGap, 2f, 7f, mainCol, shadow);
            DrawBar(cx - 1.5f, cy - 1.5f, 3f, 3f, Color.green, shadow);
        }
        else
        {
            DrawBar(cx - gap - 10f, cy - 1f, 10f, 2f, mainCol, shadow);
            DrawBar(cx + gap, cy - 1f, 10f, 2f, mainCol, shadow);
            DrawBar(cx - 1f, cy - gap - 10f, 2f, 10f, mainCol, shadow);
            DrawBar(cx - 1f, cy + gap, 2f, 10f, mainCol, shadow);
            DrawBar(cx - 1f, cy - 1f, 2f, 2f, mainCol, shadow);
        }
    }

    private void DrawBar(float x, float y, float w, float h, Color fill, Color outline)
    {
        GUI.color = outline;
        GUI.DrawTexture(new Rect(x - 1f, y - 1f, w + 2f, h + 2f), Texture2D.whiteTexture);
        GUI.color = fill;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}

