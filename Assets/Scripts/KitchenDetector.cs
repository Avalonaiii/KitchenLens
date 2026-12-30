using UnityEngine;
using UnityEngine.UI;
using Unity.InferenceEngine;
using Meta.XR;
using TMPro;

public class KitchenDetector : MonoBehaviour
{
    public ModelAsset modelAsset;
    public PassthroughCameraAccess cameraAccess;
    public Camera headsetCamera;

    [Range(0, 1)]
    public float threshold = 0.35f;

    private Worker worker;
    private Tensor<float> input;
    private Tensor<float> pending;

    private TextMeshProUGUI status;
    private GameObject panel;

    private float nextScan;
    private int scans;

    private readonly string[] classNames =
    {
        "Cooking Pot",
        "Frying Pan",
        "Fork",
        "Spoon",
        "Knife",
        "Plate",
        "Bowl",
        "Cup",
        "Microwave",
        "Refrigerator"
    };

    void Start()
    {
        if (headsetCamera == null)
            headsetCamera = Camera.main;

        if (headsetCamera == null)
        {
            Debug.LogError("Assign the headset camera!");
            enabled = false;
            return;
        }

        CreateDisplay();

        status.text = "KitchenLens - Loading AI...";

        if (cameraAccess == null || modelAsset == null)
        {
            status.text = "Missing camera or model!";
            enabled = false;
            return;
        }

        Model model = ModelLoader.Load(modelAsset);

        worker = new Worker(model, BackendType.GPUCompute);

        input = new Tensor<float>(
            new TensorShape(1, 3, 640, 640)
        );

        status.text = "Waiting for camera...";
    }

    void Update()
    {
        // Check whether the previous prediction is ready.
        if (pending != null)
        {
            if (!pending.IsReadbackRequestDone())
                return;

            using var result = pending.ReadbackAndClone();

            pending = null;

            ShowResults(result);

            nextScan = Time.unscaledTime + 0.5f;

            return;
        }

        // Wait before starting another prediction.
        if (Time.unscaledTime < nextScan)
            return;

        if (!cameraAccess.IsPlaying)
        {
            status.text = "Waiting for camera...";
            return;
        }

        Texture frame = cameraAccess.GetTexture();

        if (frame == null)
            return;

        if (scans == 0)
            status.text = "Scanning...";

        // Convert the camera image into AI input.
        TextureConverter.ToTensor(frame, input);

        // Run YOLOE.
        worker.Schedule(input);

        pending = worker.PeekOutput("output0")
            as Tensor<float>;

        // Request results without blocking every frame.
        pending.ReadbackRequest();
    }

    void ShowResults(Tensor<float> result)
    {
        float bestConfidence = 0f;
        float potConfidence = 0f;
        int bestClass = -1;

        // Check all ten object classes.
        for (int c = 0; c < classNames.Length; c++)
        {
            // Check every prediction.
            for (int i = 0; i < result.shape[2]; i++)
            {
                float confidence = result[0, 4 + c, i];

                if (c == 0 && confidence > potConfidence)
                {
                    potConfidence = confidence;
                }

                if (confidence > bestConfidence)
                {
                    bestConfidence = confidence;
                    bestClass = c;
                }
            }
        }

        scans++;

        if (bestClass >= 0 && bestConfidence >= threshold)
        {
            status.color = Color.green;

            status.text =
                $"{classNames[bestClass]} {bestConfidence:P1}\n" +
                $"Pot: {potConfidence:P1} | Scan: {scans}";
        }
        else if (bestClass >= 0)
        {
            status.color = Color.yellow;

            status.text =
                $"Unsure: {classNames[bestClass]} " +
                $"{bestConfidence:P1}\n" +
                $"Pot: {potConfidence:P1} | Scan: {scans}";
        }
        else
        {
            status.color = Color.white;
            status.text = $"No objects detected\nScan: {scans}";
        }

        Debug.Log("KitchenLens: " + status.text);
    }

    void CreateDisplay()
    {
        // Create a floating panel in front of the headset.
        panel = new GameObject(
            "KitchenLens Live Detection",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(Image)
        );

        RectTransform rect =
            panel.GetComponent<RectTransform>();

        rect.SetParent(headsetCamera.transform, false);

        rect.sizeDelta = new Vector2(720, 124);
        rect.localScale = Vector3.one * 0.0008f;
        rect.localPosition = new Vector3(0, 0.22f, 1f);

        Canvas canvas = panel.GetComponent<Canvas>();

        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = headsetCamera;

        panel.GetComponent<Image>().color =
            new Color(0, 0, 0, 0.85f);

        // Create the detection text.
        GameObject textObject = new GameObject(
            "Detection Text",
            typeof(RectTransform)
        );

        textObject.transform.SetParent(rect, false);

        status = textObject.AddComponent<TextMeshProUGUI>();

        status.rectTransform.sizeDelta = rect.sizeDelta;
        status.alignment = TextAlignmentOptions.Center;
        status.fontSize = 36;
        status.color = Color.white;
        status.raycastTarget = false;
    }

    void OnDestroy()
    {
        worker?.Dispose();
        input?.Dispose();

        if (panel != null)
            Destroy(panel);
    }
}