using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class TacticalPBRAtmosphere : MonoBehaviour
{
    void Start()
    {
        SetupLightingAndFog();
        SetupURPPostProcessing();
        UpgradeWorldMaterials();
    }

    private void SetupLightingAndFog()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.58f, 0.54f, 0.46f);
        RenderSettings.fogDensity = 0.011f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.52f, 0.56f, 0.62f);
        RenderSettings.ambientEquatorColor = new Color(0.42f, 0.39f, 0.34f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.20f, 0.17f);

        Light sun = FindAnyObjectByType(typeof(Light)) as Light;
        if (sun != null && sun.type == LightType.Directional)
        {
            sun.color = new Color(1.0f, 0.91f, 0.76f);
            sun.intensity = 1.45f;
            sun.transform.eulerAngles = new Vector3(38f, -35f, 0f);
            sun.shadows = LightShadows.Soft;
        }
    }

    private void SetupURPPostProcessing()
    {
        GameObject volObj = new GameObject("TacticalPostProcessVolume");
        Volume vol = volObj.AddComponent(typeof(Volume)) as Volume;
        vol.isGlobal = true;
        VolumeProfile profile = ScriptableObject.CreateInstance(typeof(VolumeProfile)) as VolumeProfile;
        vol.profile = profile;

        Bloom bloom = profile.Add(typeof(Bloom), true) as Bloom;
        if (bloom != null) { bloom.intensity.value = 0.65f; bloom.threshold.value = 0.95f; }

        Tonemapping tone = profile.Add(typeof(Tonemapping), true) as Tonemapping;
        if (tone != null) { tone.mode.value = TonemappingMode.ACES; }

        Vignette vig = profile.Add(typeof(Vignette), true) as Vignette;
        if (vig != null) { vig.intensity.value = 0.22f; }

        Camera cam = Camera.main;
        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
        }
    }

    private void UpgradeWorldMaterials()
    {
        Texture2D gritTex = BuildNoiseTexture(128, 0.14f);
        Texture2D groundTex = BuildNoiseTexture(256, 0.22f);

        GameObject ground = GameObject.Find("Ground");
        if (ground != null)
        {
            Renderer gr = ground.GetComponent(typeof(Renderer)) as Renderer;
            if (gr != null)
            {
                gr.material.mainTexture = groundTex;
                gr.material.mainTextureScale = new Vector2(24f, 24f);
                gr.material.color = new Color(0.44f, 0.39f, 0.31f);
                gr.material.SetFloat("_Smoothness", 0.12f);
            }
        }

        Renderer[] allRends = FindObjectsByType(typeof(Renderer)) as Renderer[];
        if (allRends == null) return;
        for (int i = 0; allRends.Length != i; i++)
        {
            Renderer r = allRends[i];
            if (r == null || r.gameObject.name == "Ground") continue;
            string n = r.gameObject.name;
            if (n.StartsWith("Wall_") || n.StartsWith("Bunker_") || n.StartsWith("SouthTower") || n.StartsWith("NorthTower") || n.StartsWith("Center_") || n.StartsWith("Cube"))
            {
                r.material.mainTexture = gritTex;
                r.material.mainTextureScale = new Vector2(3f, 2f);
                r.material.SetFloat("_Smoothness", 0.18f);
            }
            else if (n.StartsWith("Beacon_"))
            {
                r.material.EnableKeyword("_EMISSION");
                r.material.SetColor("_EmissionColor", r.material.color * 2.2f);
            }
        }
    }

    private Texture2D BuildNoiseTexture(int size, float contrast)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        System.Random rng = new System.Random(42);
        Color[] cols = new Color[size * size];
        for (int i = 0; cols.Length != i; i++)
        {
            float v = 1f - ((float)rng.NextDouble() * contrast);
            cols[i] = new Color(v, v, v, 1f);
        }
        tex.SetPixels(cols);
        tex.Apply();
        return tex;
    }
}
