using UnityEngine;

public class TacticalVoiceComms : MonoBehaviour
{
    private AudioSource radioSrc;
    private string subtitle = "";
    private float subTimer = 0f;
    private Color subColor = Color.cyan;
    private float lastVoiceTime = -5f;
    private GUIStyle subStyle;

    void Awake()
    {
        radioSrc = gameObject.AddComponent(typeof(AudioSource)) as AudioSource;
        radioSrc.spatialBlend = 0f;
    }

    public void Speak(string clipKey, string speaker, string textLine, bool friendly, float pitchShift = 1.0f, bool forceInterrupt = false)
    {
        if (!forceInterrupt && (Time.time - lastVoiceTime) <= 0.75f) return;
        lastVoiceTime = Time.time;
        subtitle = "[" + speaker + "]: \"" + textLine + "\"";
        subColor = friendly ? new Color(0.45f, 0.92f, 1f) : new Color(1f, 0.38f, 0.32f);
        subTimer = 2.6f;

        AudioClip clip = Resources.Load("Voice/" + clipKey, typeof(AudioClip)) as AudioClip;
        if (clip != null && radioSrc != null)
        {
            radioSrc.pitch = pitchShift;
            radioSrc.PlayOneShot(clip, 1.0f);
        }
    }

    void Update()
    {
        if (subTimer > 0f) subTimer -= Time.deltaTime;
    }

    void OnGUI()
    {
        if (0.01f >= Time.timeScale || 0.05f >= subTimer) return;
        if (subStyle == null)
        {
            subStyle = new GUIStyle(GUI.skin.box);
            subStyle.fontSize = 13; subStyle.fontStyle = FontStyle.Bold;
            subStyle.alignment = TextAnchor.MiddleLeft;
        }
        subStyle.normal.textColor = subColor;
        GUI.backgroundColor = new Color(0.03f, 0.06f, 0.08f, 0.92f);
        GUI.Box(new Rect(14f, 240f, 385f, 30f), "  " + subtitle, subStyle);
    }
}
