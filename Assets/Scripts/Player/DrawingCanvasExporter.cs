using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Events;
using Debug = UnityEngine.Debug;

public class DrawingCanvasExporter : MonoBehaviour
{
    private const int ImageSize = 70;
    private const int BrushRadius = 1;
    private const string ResultPrefix = "__UNITY_RESULT__";

    public GameObject book;

    [Header("AI inference")]
    [SerializeField] private string pythonExecutablePath = @"C:\Users\hugot\Desktop\cours\m2\s1\projet cv\shape_recognition_python_VLM\env\Scripts\python.exe";
    [SerializeField] private string modelPath = @"C:\Users\hugot\Desktop\cours\m2\s1\projet cv\shape_recognition_python_VLM\yolo26s.pt";
    [SerializeField] private string inferenceScriptPath;
    [SerializeField, Range(0f, 1f)] private float confidenceThreshold = 0.25f;
    [SerializeField] private UnityEvent<string> onRecognitionCompleted = new UnityEvent<string>();
    [SerializeField] private string lastRecognition = "No result yet";

    private readonly List<List<Vector2>> strokes = new List<List<Vector2>>();
    private readonly List<LineRenderer> lineRenderers = new List<LineRenderer>();
    private readonly Queue<string> pendingImages = new Queue<string>();
    private Camera drawingCamera;
    private BoxCollider2D drawingAreaCollider;
    private Material lineMaterial;
    private List<Vector2> currentStroke;
    private LineRenderer currentLineRenderer;
    private Coroutine inferenceQueueRoutine;

    public string LastRecognition
    {
        get { return lastRecognition; }
    }

    [Serializable]
    public class ShapeDetection
    {
        public string label;
        public float confidence;
    }

    [Serializable]
    public class InferenceResponse
    {
        public ShapeDetection[] detections;
    }

    private class ProcessResult
    {
        public int exitCode;
        public string standardOutput;
        public string standardError;
    }

    private void Start()
    {
        drawingCamera = Camera.main;
        drawingAreaCollider = book != null ? book.GetComponentInChildren<BoxCollider2D>(true) : null;
        Shader lineShader = Shader.Find("Sprites/Default");

        if (drawingCamera == null || drawingAreaCollider == null || lineShader == null)
        {
            Debug.LogError("DrawingCanvasExporter requires a main camera, a book with a BoxCollider2D, and the Sprites/Default shader.", this);
            enabled = false;
            return;
        }

        lineMaterial = new Material(lineShader);
    }

    private void OnDestroy()
    {
        if (lineMaterial != null)
        {
            Destroy(lineMaterial);
        }
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(1))
        {
            ValidateDrawing();
            return;
        }

        Vector2 pointerPosition = Input.mousePosition;

        if (Input.GetMouseButtonDown(0) && IsPointerOnCanvas(pointerPosition))
        {
            BeginStroke(pointerPosition);
        }

        if (Input.GetMouseButton(0) && currentLineRenderer != null && IsPointerOnCanvas(pointerPosition))
        {
            AddPoint(pointerPosition);
        }

        if (Input.GetMouseButtonUp(0))
        {
            currentStroke = null;
            currentLineRenderer = null;
        }
    }

    private bool IsPointerOnCanvas(Vector2 screenPosition)
    {
        Vector3 worldPosition = drawingCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, -drawingCamera.transform.position.z));
        return drawingAreaCollider.OverlapPoint(worldPosition);
    }

    private void BeginStroke(Vector2 screenPosition)
    {
        currentStroke = new List<Vector2>();
        strokes.Add(currentStroke);

        GameObject strokeObject = new GameObject("Drawing Stroke");
        currentLineRenderer = strokeObject.AddComponent<LineRenderer>();
        currentLineRenderer.useWorldSpace = true;
        currentLineRenderer.sharedMaterial = lineMaterial;
        currentLineRenderer.startWidth = 0.1f;
        currentLineRenderer.endWidth = 0.1f;
        currentLineRenderer.startColor = Color.black;
        currentLineRenderer.endColor = Color.black;
        currentLineRenderer.numCapVertices = 4;
        currentLineRenderer.numCornerVertices = 2;
        currentLineRenderer.sortingOrder = 10;
        lineRenderers.Add(currentLineRenderer);

        AddPoint(screenPosition);
    }

    private void AddPoint(Vector2 screenPosition)
    {
        currentStroke.Add(screenPosition);

        float cameraDistance = -drawingCamera.transform.position.z;
        Vector3 worldPosition = drawingCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, cameraDistance));
        currentLineRenderer.positionCount = currentStroke.Count;
        currentLineRenderer.SetPosition(currentStroke.Count - 1, worldPosition);
    }

    private void ValidateDrawing()
    {
        if (strokes.Count == 0)
        {
            return;
        }

        byte[] png = CreatePng();
        string outputDirectory = Path.Combine(Application.persistentDataPath, "Drawings");
        Directory.CreateDirectory(outputDirectory);

        string fileName = "drawing_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png";
        string outputPath = Path.Combine(outputDirectory, fileName);
        int collisionIndex = 1;
        while (File.Exists(outputPath))
        {
            fileName = "drawing_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_" + collisionIndex++ + ".png";
            outputPath = Path.Combine(outputDirectory, fileName);
        }

        File.WriteAllBytes(outputPath, png);
        ClearDrawing();
        Debug.Log("Drawing exported to " + outputPath);
        QueueInference(outputPath);
    }

    private void QueueInference(string imagePath)
    {
        pendingImages.Enqueue(imagePath);
        if (inferenceQueueRoutine == null)
        {
            inferenceQueueRoutine = StartCoroutine(ProcessInferenceQueue());
        }
    }

    private System.Collections.IEnumerator ProcessInferenceQueue()
    {
        string scriptPath = string.IsNullOrWhiteSpace(inferenceScriptPath)
            ? Path.Combine(Application.streamingAssetsPath, "shape_inference.py")
            : inferenceScriptPath;

        while (pendingImages.Count > 0)
        {
            string imagePath = pendingImages.Dequeue();
            if (!File.Exists(scriptPath))
            {
                Debug.LogError("AI inference script was not found: " + scriptPath, this);
                continue;
            }

            if (!File.Exists(modelPath))
            {
                Debug.LogError("AI model was not found: " + modelPath, this);
                continue;
            }

            Task<ProcessResult> processTask = Task.Run(
                () => RunInferenceProcess(
                    pythonExecutablePath,
                    scriptPath,
                    modelPath,
                    imagePath,
                    confidenceThreshold));

            while (!processTask.IsCompleted)
            {
                yield return null;
            }

            if (processTask.IsFaulted)
            {
                Debug.LogError("AI inference could not start: " +
                    processTask.Exception.GetBaseException().Message, this);
                continue;
            }

            ProcessResult processResult = processTask.Result;
            if (processResult.exitCode != 0)
            {
                Debug.LogError("AI inference failed: " + processResult.standardError, this);
                continue;
            }

            string json = ExtractResultJson(processResult.standardOutput);
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogError("AI inference returned no result. Output: " + processResult.standardOutput, this);
                continue;
            }

            InferenceResponse response = JsonUtility.FromJson<InferenceResponse>(json);
            ReportRecognition(response);
        }

        inferenceQueueRoutine = null;
    }

    private static ProcessResult RunInferenceProcess(
        string pythonExecutablePath,
        string scriptPath,
        string modelPath,
        string imagePath,
        float confidence)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo
        {
            FileName = pythonExecutablePath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        startInfo.Arguments = QuoteArgument(scriptPath) +
            " --model " + QuoteArgument(modelPath) +
            " --image " + QuoteArgument(imagePath) +
            " --confidence " + confidence.ToString(CultureInfo.InvariantCulture);

        using (Process process = new Process())
        {
            process.StartInfo = startInfo;
            process.Start();

            Task<string> standardOutput = process.StandardOutput.ReadToEndAsync();
            Task<string> standardError = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            Task.WaitAll(standardOutput, standardError);

            return new ProcessResult
            {
                exitCode = process.ExitCode,
                standardOutput = standardOutput.Result,
                standardError = standardError.Result
            };
        }
    }

    private static string QuoteArgument(string argument)
    {
        return "\"" + argument.Replace("\"", "\\\"") + "\"";
    }

    private static string ExtractResultJson(string output)
    {
        using (StringReader reader = new StringReader(output))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                int prefixIndex = line.IndexOf(ResultPrefix, StringComparison.Ordinal);
                if (prefixIndex >= 0)
                {
                    return line.Substring(prefixIndex + ResultPrefix.Length).Trim();
                }
            }
        }

        return null;
    }

    private void ReportRecognition(InferenceResponse response)
    {
        ShapeDetection bestDetection = null;
        if (response != null && response.detections != null)
        {
            foreach (ShapeDetection detection in response.detections)
            {
                if (detection != null &&
                    (bestDetection == null || detection.confidence > bestDetection.confidence))
                {
                    bestDetection = detection;
                }
            }
        }

        lastRecognition = bestDetection == null
            ? "No shape detected"
            : bestDetection.label + " (" +
                (bestDetection.confidence * 100f).ToString("F1", CultureInfo.InvariantCulture) + "%)";

        Debug.Log("AI recognition: " + lastRecognition, this);
        if (onRecognitionCompleted != null)
        {
            onRecognitionCompleted.Invoke(lastRecognition);
        }
    }

    private byte[] CreatePng()
    {
        Texture2D texture = new Texture2D(ImageSize, ImageSize, TextureFormat.RGB24, false);
        try
        {
            Color32[] pixels = new Color32[ImageSize * ImageSize];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }

            Rect canvasRect = GetScreenCanvasRect();
            if (canvasRect.width <= 0f || canvasRect.height <= 0f)
            {
                throw new InvalidOperationException("The drawing canvas has no visible screen area.");
            }

            foreach (List<Vector2> stroke in strokes)
            {
                if (stroke.Count == 0)
                {
                    continue;
                }

                Vector2Int previous = ToImagePoint(stroke[0], canvasRect);
                DrawBrush(pixels, previous.x, previous.y);
                for (int i = 1; i < stroke.Count; i++)
                {
                    Vector2Int current = ToImagePoint(stroke[i], canvasRect);
                    DrawLine(pixels, previous.x, previous.y, current.x, current.y);
                    previous = current;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture.EncodeToPNG();
        }
        finally
        {
            Destroy(texture);
        }
    }

    private Rect GetScreenCanvasRect()
    {
        Bounds bounds = drawingAreaCollider.bounds;
        Vector3 first = drawingCamera.WorldToScreenPoint(new Vector3(bounds.min.x, bounds.min.y, bounds.center.z));
        Vector3 second = drawingCamera.WorldToScreenPoint(new Vector3(bounds.max.x, bounds.max.y, bounds.center.z));
        return Rect.MinMaxRect(
            Mathf.Min(first.x, second.x),
            Mathf.Min(first.y, second.y),
            Mathf.Max(first.x, second.x),
            Mathf.Max(first.y, second.y));
    }

    private Vector2Int ToImagePoint(Vector2 screenPoint, Rect canvasRect)
    {
        int x = Mathf.RoundToInt((screenPoint.x - canvasRect.xMin) / canvasRect.width * (ImageSize - 1));
        int y = Mathf.RoundToInt((screenPoint.y - canvasRect.yMin) / canvasRect.height * (ImageSize - 1));
        return new Vector2Int(
            Mathf.Clamp(x, 0, ImageSize - 1),
            Mathf.Clamp(y, 0, ImageSize - 1));
    }

    private void DrawLine(Color32[] pixels, int x0, int y0, int x1, int y1)
    {
        int dx = Mathf.Abs(x1 - x0);
        int sx = x0 < x1 ? 1 : -1;
        int dy = -Mathf.Abs(y1 - y0);
        int sy = y0 < y1 ? 1 : -1;
        int error = dx + dy;

        while (true)
        {
            DrawBrush(pixels, x0, y0);
            if (x0 == x1 && y0 == y1)
            {
                break;
            }

            int doubledError = 2 * error;
            if (doubledError >= dy)
            {
                error += dy;
                x0 += sx;
            }
            if (doubledError <= dx)
            {
                error += dx;
                y0 += sy;
            }
        }
    }

    private void DrawBrush(Color32[] pixels, int centerX, int centerY)
    {
        for (int y = -BrushRadius; y <= BrushRadius; y++)
        {
            for (int x = -BrushRadius; x <= BrushRadius; x++)
            {
                int pixelX = centerX + x;
                int pixelY = centerY + y;
                if (x * x + y * y <= BrushRadius * BrushRadius &&
                    pixelX >= 0 && pixelX < ImageSize &&
                    pixelY >= 0 && pixelY < ImageSize)
                {
                    pixels[pixelY * ImageSize + pixelX] = Color.black;
                }
            }
        }
    }

    private void ClearDrawing()
    {
        foreach (LineRenderer lineRenderer in lineRenderers)
        {
            Destroy(lineRenderer.gameObject);
        }

        lineRenderers.Clear();
        strokes.Clear();
        currentStroke = null;
        currentLineRenderer = null;
    }
}
