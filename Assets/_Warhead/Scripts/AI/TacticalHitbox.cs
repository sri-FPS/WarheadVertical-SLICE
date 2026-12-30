using UnityEngine;

public class TacticalHitbox : MonoBehaviour
{
    public TacticalHealth ownerHealth;
    public float damageMultiplier = 1.0f;
    public bool isHead = false;

    public void ApplyHit(float baseDamage, Vector3 hitPoint, bool fromPlayer)
    {
        if (ownerHealth == null) ownerHealth = GetComponentInParent(typeof(TacticalHealth)) as TacticalHealth;
        if (ownerHealth != null) ownerHealth.TakeDamage(baseDamage * damageMultiplier, isHead, fromPlayer);
    }
}
