using UnityEngine;

public class TacticalLootDrop : MonoBehaviour
{
    public float armorRestore = 50f;
    private Transform player;
    private float bobPhase = 0f;
    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        Destroy(gameObject, 25f);
    }

    void Update()
    {
        bobPhase += Time.deltaTime * 3.5f;
        transform.position = startPos + Vector3.up * (0.18f + Mathf.Sin(bobPhase) * 0.06f);
        transform.Rotate(Vector3.up * (65f * Time.deltaTime));

        if (player != null && 1.65f >= Vector3.Distance(transform.position, player.position))
        {
            TacticalHealth hp = player.GetComponent(typeof(TacticalHealth)) as TacticalHealth;
            if (hp != null) hp.AddArmorSupply(armorRestore);
            Destroy(gameObject);
        }
    }
}
