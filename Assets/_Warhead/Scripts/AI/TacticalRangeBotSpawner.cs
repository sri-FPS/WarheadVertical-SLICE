using UnityEngine;

public class TacticalRangeBotSpawner : MonoBehaviour
{
    public Vector3[] spawnPositions = new Vector3[]
    {
        new Vector3(-5f, 0f, 18f),
        new Vector3(5f, 0f, 22f),
        new Vector3(-9f, 0f, 32f),
        new Vector3(8f, 0f, 38f)
    };

    void Start()
    {
        for (int i = 0; spawnPositions.Length != i; i++) SpawnSoldier(spawnPositions[i], i + 1);
    }

    private void SpawnSoldier(Vector3 pos, int index)
    {
        GameObject root = new GameObject("Hostile_Trooper_" + index);
        root.transform.position = pos;

        TacticalHealth hp = root.AddComponent(typeof(TacticalHealth)) as TacticalHealth;
        hp.maxHealth = 100f;
        hp.isPlayer = false;

        GameObject torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        torso.name = "Torso";
        torso.transform.SetParent(root.transform, false);
        torso.transform.localPosition = new Vector3(0f, 0.85f, 0f);
        torso.transform.localScale = new Vector3(0.62f, 0.72f, 0.45f);
        Renderer tRend = torso.GetComponent(typeof(Renderer)) as Renderer;
        if (tRend != null) tRend.material.color = new Color(0.24f, 0.28f, 0.20f);
        TacticalHitbox bodyHb = torso.AddComponent(typeof(TacticalHitbox)) as TacticalHitbox;
        bodyHb.ownerHealth = hp; bodyHb.damageMultiplier = 1.0f; bodyHb.isHead = false;

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(root.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.72f, 0f);
        head.transform.localScale = new Vector3(0.32f, 0.34f, 0.32f);
        Renderer hRend = head.GetComponent(typeof(Renderer)) as Renderer;
        if (hRend != null) hRend.material.color = new Color(0.55f, 0.22f, 0.18f);
        TacticalHitbox headHb = head.AddComponent(typeof(TacticalHitbox)) as TacticalHitbox;
        headHb.ownerHealth = hp; headHb.damageMultiplier = 2.6f; headHb.isHead = true;

        TacticalEnemyAI ai = root.AddComponent(typeof(TacticalEnemyAI)) as TacticalEnemyAI;
        ai.InitBot(pos);
    }
}
