using UnityEngine;

public class TacticalVehicleHitbox : MonoBehaviour
{
    public TacticalAirDefenseSystem airSystem;
    public bool isChopper = false;
    public float armorDamageScale = 0.35f;

    public void OnVehicleShot(float rawDamage, bool byPlayer)
    {
        if (isChopper && airSystem != null)
        {
            airSystem.DamageChopper(rawDamage * armorDamageScale);
        }
        if (!byPlayer) return;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            TacticalHealth pHp = p.GetComponent(typeof(TacticalHealth)) as TacticalHealth;
            if (pHp != null) pHp.TriggerVehicleArmorFeedback();
        }
    }
}
