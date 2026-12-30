using UnityEngine;
using UnityEngine.Rendering.Universal;

public class TacticalAntiClipCamera : MonoBehaviour
{
    private Camera baseCam;
    private Camera overlayCam;
    private int weaponLayer = 31;

    public int SetupOverlay(Camera mainCam, GameObject weaponRoot)
    {
        baseCam = mainCam;
        if (baseCam == null) return 0;

        int weaponBit = 1 << weaponLayer;

        SetLayerDeep(weaponRoot, weaponLayer);
        baseCam.cullingMask = baseCam.cullingMask & (~weaponBit);

        GameObject camObj = new GameObject("WeaponOverlayCamera");
        camObj.transform.SetParent(baseCam.transform, false);
        overlayCam = camObj.AddComponent(typeof(Camera)) as Camera;
        overlayCam.cullingMask = weaponBit;
        overlayCam.nearClipPlane = 0.01f;
        overlayCam.farClipPlane = 10f;
        overlayCam.fieldOfView = baseCam.fieldOfView;

        var baseData = baseCam.GetUniversalAdditionalCameraData();
        var overData = overlayCam.GetUniversalAdditionalCameraData();
        if (baseData != null && overData != null)
        {
            baseData.renderType = CameraRenderType.Base;
            overData.renderType = CameraRenderType.Overlay;
            if (!baseData.cameraStack.Contains(overlayCam)) baseData.cameraStack.Add(overlayCam);
        }
        return weaponBit;
    }

    public void SyncFOV()
    {
        if (baseCam != null && overlayCam != null) overlayCam.fieldOfView = baseCam.fieldOfView;
    }

    private void SetLayerDeep(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform) SetLayerDeep(child.gameObject, layer);
    }
}
