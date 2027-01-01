using UnityEngine;

public class TacticalBullet : MonoBehaviour
{
    public float speed = 715f;
    public float gravity = 9.81f;
    public float damage = 38f;
    public float maxLifetime = 4f;
    public LayerMask hitMask = ~0;
    public bool firedByPlayer = true;
    public bool firedByAllyBot = false;
    public Vector3 shooterOrigin;
    public Transform attackerTransform;
    public string attackerLabel = "HOSTILE TROOPER";

    private Vector3 velocity;
    private float timer = 0f;

    public void Initialize(Vector3 direction, float muzzleVelocity, float bulletDamage, LayerMask mask, bool fromPlayer)
    {
        velocity = direction.normalized * muzzleVelocity;
        damage = bulletDamage;
        hitMask = mask;
        firedByPlayer = fromPlayer;
        shooterOrigin = transform.position;

        Shader s = Shader.Find("Sprites/Default");
        if (s != null)
        {
            TrailRenderer tr = gameObject.AddComponent(typeof(TrailRenderer)) as TrailRenderer;
            tr.time = 0.055f;
            tr.startWidth = 0.022f;
            tr.endWidth = 0.0f;
            tr.material = new Material(s);
            Color tc = fromPlayer ? new Color(1f, 0.78f, 0.25f, 0.85f) : new Color(1f, 0.25f, 0.15f, 0.85f);
            tr.startColor = tc;
            tr.endColor = new Color(tc.r, tc.g, tc.b, 0f);
        }
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= maxLifetime) { Destroy(gameObject); return; }

        velocity += Vector3.down * (gravity * Time.deltaTime);
        Vector3 step = velocity * Time.deltaTime;
        float dist = step.magnitude;

        if (dist >= 0.001f && Physics.Raycast(transform.position, step.normalized, out RaycastHit hit, dist, hitMask, QueryTriggerInteraction.Ignore))
        {
            Transform root = hit.transform.root;
            bool hitPlayer = root.CompareTag("Player") || (root.GetComponent(typeof(TacticalPlayerController)) != null);
            bool hitBot = root.GetComponent(typeof(TacticalEnemyAI)) != null;

            if (((firedByPlayer || firedByAllyBot) && (hitPlayer || (root.GetComponent(typeof(TacticalFriendlyBot)) != null))) || (!firedByPlayer && hitBot))
            {
                transform.position += step;
                return;
            }

            if (!hitPlayer && !hitBot) SpawnBulletHoleAndSpark(hit.point, hit.normal);

                        TacticalVehicleHitbox vhb = hit.collider.GetComponentInParent(typeof(TacticalVehicleHitbox)) as TacticalVehicleHitbox;
            if (vhb != null)
            {
                vhb.OnVehicleShot(damage, firedByPlayer && !firedByAllyBot);
                SpawnBulletHoleAndSpark(hit.point, hit.normal);
                Destroy(gameObject);
                return;
            }
            TacticalHitbox hb = hit.collider.GetComponent(typeof(TacticalHitbox)) as TacticalHitbox;
            if (hb != null)
            {
                hb.ApplyHit(damage, hit.point, firedByPlayer && !firedByAllyBot);
            }
            else
            {
                TacticalHealth hp = hit.collider.GetComponentInParent(typeof(TacticalHealth)) as TacticalHealth;
                if (hp != null)
                {
                    hp.TakeDamage(damage, false, firedByPlayer && !firedByAllyBot);
                    if (!firedByPlayer && hp.isPlayer) { hp.NotifyIncomingHit(shooterOrigin, attackerTransform, attackerLabel, damage); }
                }
            }

            Rigidbody rb = hit.collider.attachedRigidbody;
            if (rb != null) rb.AddForceAtPosition(step.normalized * (damage * 0.15f), hit.point, ForceMode.Impulse);
            Destroy(gameObject);
            return;
        }
        transform.position += step;
    }

    private void SpawnBulletHoleAndSpark(Vector3 point, Vector3 normal)
    {
        GameObject hole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        hole.name = "BulletHole";
        hole.transform.position = point + normal * 0.004f;
        hole.transform.up = normal;
        hole.transform.localScale = new Vector3(0.038f, 0.002f, 0.038f);
        Collider hc = hole.GetComponent(typeof(Collider)) as Collider;
        if (hc != null) Destroy(hc);
        Renderer hr = hole.GetComponent(typeof(Renderer)) as Renderer;
        if (hr != null) hr.material.color = new Color(0.07f, 0.07f, 0.07f, 1f);
        Destroy(hole, 10f);

        GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        spark.transform.position = point + normal * 0.02f;
        spark.transform.localScale = Vector3.one * 0.045f;
        Collider sc = spark.GetComponent(typeof(Collider)) as Collider;
        if (sc != null) Destroy(sc);
        Renderer sr = spark.GetComponent(typeof(Renderer)) as Renderer;
        if (sr != null) sr.material.color = new Color(1f, 0.85f, 0.25f, 1f);
        Destroy(spark, 0.06f);
    }
}




