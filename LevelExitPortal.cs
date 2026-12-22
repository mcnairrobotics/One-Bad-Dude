using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CircleCollider2D))]
public sealed class LevelExitPortal : MonoBehaviour
{
    [SerializeField, Tooltip("Leave blank to load the next scene in Build Settings.")]
    private string destinationScene;
    [SerializeField, Tooltip("Only these GameObject layers are sampled for the distortion.")]
    private LayerMask distortionLayers = 1;
    [SerializeField] private MeshRenderer portalSurface;
    [SerializeField] private Camera viewCamera;

    private static readonly int LayerImage = Shader.PropertyToID("_PortalLayerImage");
    private static readonly int CaptureWeight = Shader.PropertyToID("_PortalCaptureWeight");
    private Camera capture;
    private RenderTexture layerImage;
    private MaterialPropertyBlock properties;
    private bool entered;

    private void LateUpdate()
    {
        Camera source = viewCamera != null ? viewCamera : Camera.main;
        if (source == null || portalSurface == null || !source.isActiveAndEnabled)
        {
            if (capture != null)
                capture.enabled = false;
            return;
        }

        int mask = distortionLayers.value & source.cullingMask & ~(1 << portalSurface.gameObject.layer);
        if (mask == 0)
        {
            if (capture != null)
                capture.enabled = false;
            SetLayerImage(Texture2D.blackTexture);
            return;
        }

        if (capture == null)
        {
            var captureObject = new GameObject("Portal Layer Capture");
            captureObject.hideFlags = HideFlags.HideAndDontSave;
            capture = captureObject.AddComponent<Camera>();
            var cameraData = capture.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = false;
            cameraData.renderShadows = false;
        }

        int width = Mathf.Max(1, source.pixelWidth / 2);
        int height = Mathf.Max(1, source.pixelHeight / 2);
        if (layerImage == null || layerImage.width != width || layerImage.height != height)
        {
            ReleaseImage();
            layerImage = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                name = "Portal Distortion Layers",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            SetLayerImage(layerImage);
        }

        capture.CopyFrom(source);
        capture.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        capture.targetTexture = layerImage;
        capture.rect = new Rect(0f, 0f, 1f, 1f);
        capture.aspect = source.aspect;
        capture.cullingMask = mask;
        capture.clearFlags = CameraClearFlags.SolidColor;
        capture.backgroundColor = Color.clear;
        capture.allowHDR = false;
        capture.allowMSAA = false;
        capture.depth = source.depth - 1f;
        capture.enabled = true;
    }

    private void SetLayerImage(Texture texture)
    {
        properties ??= new MaterialPropertyBlock();
        portalSurface.GetPropertyBlock(properties);
        properties.SetTexture(LayerImage, texture);
        properties.SetFloat(CaptureWeight, texture == layerImage ? 1f : 0f);
        portalSurface.SetPropertyBlock(properties);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (entered || !other.TryGetComponent<PlayerMovement2D>(out var player) || player.dead)
            return;

        int destination = string.IsNullOrWhiteSpace(destinationScene)
            ? SceneManager.GetActiveScene().buildIndex + 1
            : SceneUtility.GetBuildIndexByScenePath(destinationScene);
        if (!string.IsNullOrWhiteSpace(destinationScene) && destination < 0 &&
            Application.CanStreamedLevelBeLoaded(destinationScene))
        {
            entered = true;
            player.SaveCampaignInventory();
            SceneManager.LoadSceneAsync(destinationScene);
            return;
        }

        if (destination < 0 || destination >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogWarning("Level Exit Portal needs a destination scene in Build Settings.", this);
            return;
        }

        entered = true;
        player.SaveCampaignInventory();
        SceneManager.LoadSceneAsync(destination);
    }

    private void OnDisable()
    {
        if (capture != null)
        {
            capture.enabled = false;
            capture.targetTexture = null;
            Destroy(capture.gameObject);
            capture = null;
        }
        if (portalSurface != null)
            portalSurface.SetPropertyBlock(null);
        ReleaseImage();
    }

    private void ReleaseImage()
    {
        if (layerImage == null)
            return;
        layerImage.Release();
        Destroy(layerImage);
        layerImage = null;
    }
}
