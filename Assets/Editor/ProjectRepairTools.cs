using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ProjectRepairTools
{
    public static void RepairFoxAssets()
    {
        ConvertFoxMaterialToUrp();
        CreateAndAssignFoxGroundMaterial();
    }

    public static void ConvertFoxMaterialToUrp()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Fox/Materials/M_Fox.mat");
        if (material == null)
        {
            throw new InvalidOperationException("Could not load Assets/Fox/Materials/M_Fox.mat.");
        }

        var baseMap = material.GetTexture("_MainTex");
        var normalMap = material.GetTexture("_BumpMap");
        var occlusionMap = material.GetTexture("_OcclusionMap");
        var baseColor = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;

        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            throw new InvalidOperationException("Could not find Universal Render Pipeline/Lit shader.");
        }

        material.shader = urpLit;
        material.SetColor("_BaseColor", baseColor);
        material.SetTexture("_BaseMap", baseMap);
        material.SetTexture("_BumpMap", normalMap);
        material.SetTexture("_OcclusionMap", occlusionMap);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", 0.15f);
        material.SetFloat("_OcclusionStrength", 0.5f);

        if (normalMap != null)
        {
            material.EnableKeyword("_NORMALMAP");
        }

        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
    }

    private static void CreateAndAssignFoxGroundMaterial()
    {
        const string materialPath = "Assets/Fox/Materials/M_Ground.mat";

        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                throw new InvalidOperationException("Could not find Universal Render Pipeline/Lit shader.");
            }

            material = new Material(urpLit)
            {
                name = "M_Ground"
            };
            material.SetColor("_BaseColor", new Color(0.45f, 0.43f, 0.39f, 1f));
            material.SetFloat("_Smoothness", 0.1f);
            AssetDatabase.CreateAsset(material, materialPath);
        }

        var scene = EditorSceneManager.OpenScene("Assets/Fox/Scenes/Fox_Scene.unity");
        var plane = GameObject.Find("Plane");
        if (plane != null && plane.TryGetComponent<Renderer>(out var renderer))
        {
            renderer.sharedMaterial = material;
            EditorUtility.SetDirty(renderer);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        AssetDatabase.SaveAssets();
    }
}
