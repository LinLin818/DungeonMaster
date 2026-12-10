using UnityEngine;

/// <summary>
/// The overworld cameras only draw the top 69% of the screen (viewport y 0.31..1) so the dialogue box
/// has its own strip below. Nothing ever cleared that strip, so whatever UI was drawn there last
/// (the shop panel, an old dialogue line...) stayed on screen as a ghost image behind new pop-ups.
///
/// This adds one hidden camera, drawn before every other camera, that clears the whole screen to the
/// scenes' dark background colour each frame. It renders nothing else (culling mask 0), so it costs
/// next to nothing. Created automatically when the game starts and kept across scenes.
/// </summary>
public sealed class ScreenClearCamera : MonoBehaviour
{
    static readonly Color Background = new Color(0.031f, 0.020f, 0.055f, 1f); // same as the overworld cameras

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        var go = new GameObject("Screen Clear Camera");
        DontDestroyOnLoad(go);
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        cam.cullingMask = 0;          // draws no objects, only the clear
        cam.depth = -100f;            // before the scene's own camera
        cam.rect = new Rect(0f, 0f, 1f, 1f);
        cam.orthographic = true;
        cam.useOcclusionCulling = false;
        cam.allowHDR = false;
        cam.allowMSAA = false;
        go.AddComponent<ScreenClearCamera>();
    }
}
