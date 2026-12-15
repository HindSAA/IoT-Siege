using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class CameraFrameProvider : MonoBehaviour
{
    [SerializeField] ARCameraManager cameraManager;
    [SerializeField, Range(1, 15)] int everyNFrames = 5;     // detector runs every few frames
    [SerializeField, Range(0.25f, 1f)] float scale = 0.5f;   // smaller image = faster
    [SerializeField] RawImage debugPreview;                  // optional, to see the frame on screen

    public Texture2D LatestFrame { get; private set; }
    public int FrameId { get; private set; }
    public ScreenOrientation Orientation { get; private set; }
    public event Action<Texture2D> OnFrame;                  // Member 1 subscribes to this

    int counter;
    bool converting;

    void Update()
    {
        if (++counter % everyNFrames != 0 || converting) return;
        if (cameraManager == null || !cameraManager.TryAcquireLatestCpuImage(out XRCpuImage image)) return;

        converting = true;
        using (image)
        {
            var size = new Vector2Int(
                Mathf.Max(2, Mathf.RoundToInt(image.width * scale)),
                Mathf.Max(2, Mathf.RoundToInt(image.height * scale)));

            var p = new XRCpuImage.ConversionParams
            {
                inputRect = new RectInt(0, 0, image.width, image.height),
                outputDimensions = size,
                outputFormat = TextureFormat.RGBA32,
                transformation = XRCpuImage.Transformation.MirrorY
            };

            // Reuse the same texture to avoid garbage-collection stutter
            if (LatestFrame == null || LatestFrame.width != size.x || LatestFrame.height != size.y)
                LatestFrame = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);

            var buffer = LatestFrame.GetRawTextureData<byte>();
            image.Convert(p, buffer);
            LatestFrame.Apply();
        }

        Orientation = Screen.orientation;
        FrameId++;
        converting = false;

        if (debugPreview != null) debugPreview.texture = LatestFrame;
        OnFrame?.Invoke(LatestFrame);
    }
}