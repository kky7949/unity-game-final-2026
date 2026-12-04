using UnityEngine;

public sealed class PhotoEvidenceCamera : MonoBehaviour
{
    private const int Width = 640;
    private const int Height = 360;
    public const int ClueLayer = 10;

    public Camera playerCamera;
    public Camera evidenceCamera;
    public LayerMask evidenceLayer;
    public LayerMask clueObstacles;
    public Renderer clue;

    private RenderTexture target;
    private Texture2D photograph;

    public Texture2D Photograph { get { return photograph; } }

    public void Capture()
    {
        if (target == null)
        {
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            target.Create();
        }
        if (photograph == null)
            photograph = new Texture2D(Width, Height, TextureFormat.RGB24, false);

        evidenceCamera.CopyFrom(playerCamera);
        evidenceCamera.enabled = false;
        evidenceCamera.transform.position = playerCamera.transform.position;
        evidenceCamera.transform.rotation = playerCamera.transform.rotation;
        evidenceCamera.cullingMask = (playerCamera.cullingMask | evidenceLayer.value) & ~(1 << ClueLayer);
        if (ClueInReach())
            evidenceCamera.cullingMask |= 1 << ClueLayer;
        evidenceCamera.targetTexture = target;
        var previous = RenderTexture.active;
        try
        {
            evidenceCamera.Render();
            RenderTexture.active = target;
            photograph.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
            photograph.Apply(false);
        }
        finally
        {
            RenderTexture.active = previous;
            evidenceCamera.targetTexture = null;
        }
    }

    private bool ClueInReach()
    {
        if (clue == null)
            return false;
        Vector3 origin = evidenceCamera.transform.position;
        Vector3 toClue = clue.transform.position - origin;
        return toClue.sqrMagnitude <= 9f && Vector3.Dot(toClue, clue.transform.forward) > 0f &&
            !Physics.Raycast(origin, toClue.normalized, toClue.magnitude, clueObstacles);
    }

    private void OnDestroy()
    {
        if (target != null)
        {
            target.Release();
            Destroy(target);
        }
        if (photograph != null)
            Destroy(photograph);
    }
}
