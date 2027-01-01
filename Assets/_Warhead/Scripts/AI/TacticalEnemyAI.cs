using UnityEngine;

public class TacticalEnemyAI : MonoBehaviour
{
    public float detectionRange = 55f;
    public float moveSpeed = 2.9f;
    public float fireInterval = 0.22f;
    public float burstCooldown = 1.65f;
    public int burstCount = 3;
    public float accuracySpread = 0.045f;
    public bool IsEliminated { get { return eliminated; } }

    private Transform playerTarget;
    private TacticalHealth health;
    private Vector3 spawnPos;
    private float nextActionTime = 1f;
    private int shotsLeftInBurst = 0;
    private float strafeDir = 1f;
    private bool eliminated = false;
    private float stunTimer = 0f;
    private float enemyNextFrag = 11f;

    public void ApplyStun(float dur) { stunTimer = dur; }
    public void InitBot(Vector3 homePosition)
    {
        spawnPos = homePosition;
        health = GetComponent(typeof(TacticalHealth)) as TacticalHealth;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) playerTarget = p.transform;
        strafeDir = (Random.value >= 0.5f) ? 1f : -1f; enemyNextFrag = Time.time + Random.Range(9f, 18f);
    }

    void Update()
    {
        if (eliminated || playerTarget == null) return; transform.position = new Vector3(transform.position.x, 0f, transform.position.z); if (stunTimer > 0f) { stunTimer -= Time.deltaTime; transform.localRotation = Quaternion.Euler(18f, transform.eulerAngles.y, 12f); return; }

        bool vestBroken = (health != null && 0.5f >= health.currentArmor);
        float targetScaleY = vestBroken ? 0.72f : 1.0f;
        transform.localScale = Vector3.Lerp(transform.localScale, new Vector3(1f, targetScaleY, 1f), Time.deltaTime * 10f);

        Vector3 toPlayer = (playerTarget.position + Vector3.up * 1.3f) - (transform.position + Vector3.up * (1.4f * targetScaleY));
        float dist = toPlayer.magnitude;
        if (dist >= detectionRange) return;

        Vector3 flatLook = new Vector3(toPlayer.x, 0f, toPlayer.z);
        if (flatLook.sqrMagnitude >= 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, (Quaternion.LookRotation(flatLook) * Quaternion.Euler(0f, 0f, -strafeDir * 8f)), Time.deltaTime * 6.5f);

        Vector3 eyeOrigin = transform.position + Vector3.up * (1.45f * targetScaleY);
        bool hasLOS = !Physics.Raycast(eyeOrigin, toPlayer.normalized, dist - 0.8f, ~0, QueryTriggerInteraction.Ignore);

        if (hasLOS)
        {
            float strafeMult = vestBroken ? 0.95f : 0.55f;
            if (dist >= 14f && !vestBroken) transform.position += transform.forward * (moveSpeed * 0.65f * Time.deltaTime);
            transform.position += transform.right * (strafeDir * moveSpeed * strafeMult * Time.deltaTime);

                        if (Time.time >= enemyNextFrag && 22f >= dist && dist >= 8f)
            {
                enemyNextFrag = Time.time + Random.Range(14f, 24f);
                TacticalFireSupport fs = FindAnyObjectByType(typeof(TacticalFireSupport)) as TacticalFireSupport;
                if (fs != null) fs.BotTossFrag(eyeOrigin, playerTarget.position, false, "HOSTILE TROOPER");
            }
            if (Time.time >= nextActionTime)
            {
                if (0 >= shotsLeftInBurst) { shotsLeftInBurst = burstCount; nextActionTime = Time.time + burstCooldown; strafeDir = -strafeDir; }
                else { FireAtPlayer(eyeOrigin, toPlayer.normalized); shotsLeftInBurst--; nextActionTime = Time.time + fireInterval; }
            }
        }
    }

    private void FireAtPlayer(Vector3 origin, Vector3 dir)
    {
        Vector3 spreadDir = (dir + Random.insideUnitSphere * accuracySpread).normalized;
        GameObject bObj = new GameObject("Enemy_Round");
        bObj.transform.position = origin + dir * 0.6f;
        TacticalBullet b = bObj.AddComponent(typeof(TacticalBullet)) as TacticalBullet;
        b.Initialize(spreadDir, 420f, 8f, ~0, false); b.attackerTransform = transform; b.attackerLabel = gameObject.name.ToUpper() + " [AKM 7.62mm]";
    }

    public void OnEliminated()
    {
        eliminated = true;
        SpawnLootPouch();
        transform.localScale = Vector3.one;
        transform.rotation = Quaternion.Euler(85f, transform.eulerAngles.y, 0f);
        transform.position += Vector3.down * 0.55f;
        Invoke("RespawnBot", 6f);
    }

    private void SpawnLootPouch()
    {
        GameObject pouch = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pouch.name = "ArmorSupplyPouch";
        pouch.transform.position = new Vector3(transform.position.x, 0.2f, transform.position.z);
        pouch.transform.localScale = new Vector3(0.32f, 0.14f, 0.26f);
        Destroy(pouch.GetComponent(typeof(Collider)));
        Renderer r = pouch.GetComponent(typeof(Renderer)) as Renderer;
        if (r != null) r.material.color = new Color(0.1f, 0.85f, 0.95f);
        pouch.AddComponent(typeof(TacticalLootDrop));
    }

    private void RespawnBot()
    {
        eliminated = false;
        transform.localScale = Vector3.one;
        transform.position = new Vector3(spawnPos.x, 0f, spawnPos.z);
        transform.rotation = Quaternion.identity;
        if (health != null) { health.currentHealth = health.maxHealth; health.currentArmor = 100f; }
    }
}





