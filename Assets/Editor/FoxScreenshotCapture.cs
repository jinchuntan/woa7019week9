using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FoxScreenshotCapture
{
    public static void Capture()
    {
        var outputPath = GetArgument("-screenshotPath") ?? "Builds/Screenshots/fox-running.png";
        var outputDirectory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        EditorSceneManager.OpenScene("Assets/Fox/Scenes/Fox_Scene.unity");

        var fox = GameObject.Find("Fox");
        if (fox == null)
        {
            throw new InvalidOperationException("Could not find a GameObject named Fox in the fox scene.");
        }

        SampleRunPose(fox);
        CaptureObject(fox, outputPath);
    }

    private static void SampleRunPose(GameObject fox)
    {
        var clips = AssetDatabase.LoadAllAssetRepresentationsAtPath("Assets/Fox/Animations/Fox_Run_InPlace.fbx")
            .OfType<AnimationClip>()
            .ToArray();

        var clip = clips.FirstOrDefault();
        if (clip == null)
        {
            return;
        }

        clip.SampleAnimation(fox, clip.length * 0.35f);
    }

    private static void CaptureObject(GameObject target, string outputPath)
    {
        var renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            throw new InvalidOperationException("Could not find renderers under the fox object.");
        }

        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1))
        {
            bounds.Encapsulate(renderer.bounds);
        }

        var cameraObject = new GameObject("Fox Screenshot Camera");
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.fieldOfView = 35f;
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = 100f;
        camera.transform.position = bounds.center + new Vector3(1.2f, 0.45f, 2.6f).normalized * (bounds.size.magnitude * 1.8f);
        camera.transform.LookAt(bounds.center + Vector3.up * (bounds.extents.y * 0.15f));

        var lightObject = new GameObject("Fox Screenshot Key Light");
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

        var renderTexture = new RenderTexture(1280, 720, 24);
        camera.targetTexture = renderTexture;

        var previousActiveTexture = RenderTexture.active;
        RenderTexture.active = renderTexture;
        camera.Render();

        var image = new Texture2D(renderTexture.width, renderTexture.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, renderTexture.width, renderTexture.height), 0, 0);
        image.Apply();

        File.WriteAllBytes(outputPath, image.EncodeToPNG());

        RenderTexture.active = previousActiveTexture;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(renderTexture);
        UnityEngine.Object.DestroyImmediate(cameraObject);
        UnityEngine.Object.DestroyImmediate(lightObject);
    }

    private static string GetArgument(string name)
    {
        var args = Environment.GetCommandLineArgs();
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }

        return null;
    }
}
