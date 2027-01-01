using UnityEngine;

public class TacticalFriendlyBot : MonoBehaviour
{
    public TacticalFireSupport commander;
    public int individualRole = 0;
    private string[] roleTags = new string[] { "CAPTURING", "ESCORTING YOU", "DEFENDING BASE" };

    private Transform player;
    private TacticalVoiceComms voice;
    private float nextFire = 1.0f;
    private float nextFragTime = 10f;
    private float nextGreetTime = 3f;
    private int patrolGoal = 0;
    private float strafeSign = 1f;
    private float strafeFlipTimer = 1.5f;
    private Vector3[] sectorGoals = new Vector3[] { new Vector3(-13f, 0f, 16f), new Vector3(13f, 0f, 27f) };
    private Vector3 basePost = new Vector3(0f, 0f, -4f);

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        if (commander == null) commander = FindAnyObjectByType(typeof(TacticalFireSupport)) as TacticalFireSupport;
        voice = FindAnyObjectByType(typeof(TacticalVoiceComms)) as TacticalVoiceComms;
        patrolGoal = name.EndsWith("1") ? 0 : 1;
        basePost = name.EndsWith("1") ? new Vector3(-4.5f, 0f, -5f) : new Vector3(4.5f, 0f, -5f);
        strafeSign = (Random.value >= 0.5f) ? 1f : -1f;
        nextFragTime = Time.time + Random.Range(8f, 15f);
    }

    public void AssignRole(int newRole)
    {
        individualRole = newRole;
        if (voice == null) voice = FindAnyObjectByType(typeof(TacticalVoiceComms)) as TacticalVoiceComms;
        if (voice != null)
        {
            float p = name.EndsWith("1") ? 0.96f : 1.06f;
            if (newRole == 0) voice.Speak("order_capture", name, "Copy that! Moving to capture sectors!", true, p, true);
            else if (newRole == 1) voice.Speak("order_defend", name, "Roger! Escorting and defending you!", true, p, true);
            else voice.Speak("order_base", name, "Understood! Holding base perimeter!", true, p, true);
        }
    }

    void Update()
    {
        if (0.01f >= Time.timeScale) return;

        if (player != null && Time.time >= nextGreetTime && 3.6f >= Vector3.Distance(transform.position, player.position))
        {
            nextGreetTime = Time.time + 18f;
            if (voice == null) voice = FindAnyObjectByType(typeof(TacticalVoiceComms)) as TacticalVoiceComms;
            if (voice != null) voice.Speak("ally_greet", name, "On your six Commander! Standing by!", true, name.EndsWith("1") ? 0.96f : 1.06f);
        }

        TacticalEnemyAI[] enemies = FindObjectsByType(typeof(TacticalEnemyAI)) as TacticalEnemyAI[];
        TacticalEnemyAI closest = null; float bestDist = 52f;
        if (enemies != null)
        {
            for (int i = 0; enemies.Length != i; i++)
            {
                if (enemies[i] == null || enemies[i].IsEliminated) continue;
                float d = Vector3.Distance(transform.position, enemies[i].transform.position);
                if (bestDist >= d) { bestDist = d; closest = enemies[i]; }
            }
        }

        strafeFlipTimer -= Time.deltaTime;
        if (0f >= strafeFlipTimer) { strafeFlipTimer = Random.Range(1.1f, 2.2f); strafeSign = -strafeSign; }

        Vector3 dest = sectorGoals[patrolGoal];
        if (individualRole == 0 && 3.0f >= Vector3.Distance(transform.position, dest)) patrolGoal = (patrolGoal + 1) % sectorGoals.Length;
        else if (individualRole == 1 && player != null)
        {
            Vector3 flank = player.right * (name.EndsWith("1") ? -2.8f : 2.8f) - player.forward * 1.6f;
            dest = new Vector3(player.position.x + flank.x, 0f, player.position.z + flank.z);
        }
        else if (individualRole == 2) dest = basePost;

        if (commander != null && commander.hasPingTarget && individualRole != 2) dest = new Vector3(commander.pingPosition.x, 0f, commander.pingPosition.z);

        Vector3 moveDir = dest - transform.position; moveDir.y = 0f;
        if (moveDir.sqrMagnitude >= 0.65f)
            transform.position += moveDir.normalized * (((closest != null && 16f >= bestDist) ? 2.5f : 4.3f) * Time.deltaTime);

        if (closest != null)
        {
            Vector3 look = closest.transform.position - transform.position; look.y = 0f;
            if (look.sqrMagnitude >= 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 8f);
            transform.position += transform.right * (strafeSign * 1.8f * Time.deltaTime);

            if (Time.time >= nextFragTime && 24f >= bestDist && commander != null)
            {
                nextFragTime = Time.time + Random.Range(14f, 22f);
                commander.BotTossFrag(transform.position + Vector3.up * 1.5f, closest.transform.position, true, name);
            }
            if (Time.time >= nextFire)
            {
                nextFire = Time.time + Random.Range(0.28f, 0.55f);
                Vector3 origin = transform.position + Vector3.up * 1.4f;
                Vector3 dir = ((closest.transform.position + Vector3.up * 1.05f) - origin).normalized;
                if (!Physics.Raycast(origin, dir, bestDist - 1.0f, ~0, QueryTriggerInteraction.Ignore))
                {
                    GameObject bObj = new GameObject("Ally_Round"); bObj.transform.position = origin + dir * 0.65f;
                    TacticalBullet b = bObj.AddComponent(typeof(TacticalBullet)) as TacticalBullet;
                    b.Initialize((dir + Random.insideUnitSphere * 0.035f).normalized, 650f, 18f, ~0, false);
                    b.firedByAllyBot = true;
                }
            }
        }
        else if (player != null && 4.0f >= Vector3.Distance(transform.position, player.position))
        {
            Vector3 faceP = player.position - transform.position; faceP.y = 0f;
            if (faceP.sqrMagnitude >= 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(faceP), Time.deltaTime * 6f);
        }
        transform.position = new Vector3(Mathf.Clamp(transform.position.x, -45f, 45f), 0f, Mathf.Clamp(transform.position.z, -15f, 45f));
    }

    void OnGUI()
    {
        if (0.01f >= Time.timeScale || Camera.main == null) return;
        Vector3 sp = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 2.15f);
        if (sp.z >= 1f && 38f >= sp.z)
        {
            GUIStyle tag = new GUIStyle(GUI.skin.box);
            tag.fontSize = 10; tag.fontStyle = FontStyle.Bold; tag.alignment = TextAnchor.MiddleCenter;
            tag.normal.textColor = new Color(0.45f, 0.9f, 1f);
            GUI.backgroundColor = new Color(0.02f, 0.08f, 0.12f, 0.8f);
            GUI.Box(new Rect(sp.x - 68f, Screen.height - sp.y - 12f, 136f, 20f), name + " [" + roleTags[individualRole] + "]", tag);
        }
    }
}
