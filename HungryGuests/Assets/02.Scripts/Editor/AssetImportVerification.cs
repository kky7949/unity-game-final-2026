using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>실행 씬에 넣기 전에 Unity가 모델, 재질, 애니메이션, 음원을 읽었는지 검사한다.</summary>
internal static class AssetImportVerification
{
    private const string ReportPath = "Temp/AssetImportVerification.txt";

    [MenuItem("Tools/HungryGuests/Verify Imported Assets")]
    private static void VerifyImportedAssets()
    {
        var report = new List<string> { "Unity " + Application.unityVersion };
        try
        {
            VerifyModel(report, "Assets/03.Art/Furniture/table.obj", false, false);
            VerifyModel(report, "Assets/03.Art/Furniture/chair.obj", false, false);
            VerifyModel(report, "Assets/03.Art/Food/bread.obj", true, false);
            VerifyModel(report, "Assets/03.Art/Food/bowl-soup.obj", true, false);
            VerifyModel(report, "Assets/03.Art/Food/plate.obj", true, false);
            VerifyModel(report, "Assets/03.Art/Monsters/Slime.fbx", false, true);
            VerifyModel(report, "Assets/03.Art/Monsters/Skeleton.fbx", false, true);
            foreach (var name in new[] { "confirmation_001", "drop_001", "table_crunch", "wood_cracking_01" })
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/04.Audio/" + name + ".ogg");
                bool imported = clip != null && clip.samples > 0 && clip.channels > 0 && clip.length > 0;
                report.Add((imported ? "PASS" : "FAIL") + " audio " + name
                    + (imported ? " " + clip.length.ToString("F2") + "s" : ""));
            }
        }
        catch (Exception error)
        {
            report.Add("FAIL " + error);
        }

        File.WriteAllLines(ReportPath, report.ToArray());
        var message = string.Join("\n", report.ToArray());
        if (report.Any(line => line.StartsWith("FAIL", StringComparison.Ordinal)))
            Debug.LogError(message);
        else
            Debug.Log(message);
    }

    private static void VerifyModel(List<string> report, string path, bool needsTexture, bool needsAnimation)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (model == null)
        {
            report.Add("FAIL model " + path + " could not be loaded");
            return;
        }

        var meshes = model.GetComponentsInChildren<MeshFilter>(true).Select(filter => filter.sharedMesh)
            .Concat(model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(renderer => renderer.sharedMesh));
        int vertices = meshes.Where(mesh => mesh != null).Sum(mesh => mesh.vertexCount);
        var materials = model.GetComponentsInChildren<Renderer>(true)
            .SelectMany(renderer => renderer.sharedMaterials).Where(material => material != null).Distinct().ToArray();
        var textures = materials.Where(material => material.HasProperty("_MainTex") && material.mainTexture != null)
            .Select(material => material.mainTexture.name).Distinct().ToArray();
        // 편집기에서 자동 생성한 미리보기 클립은 실제 재생 애니메이션으로 세지 않는다.
        var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal) && clip.length > 0)
            .Select(clip => clip.name).ToArray();
        bool valid = vertices > 0 && materials.Length > 0 &&
            (!needsTexture || textures.Length > 0) && (!needsAnimation || clips.Length > 0);
        report.Add((valid ? "PASS" : "FAIL") + " model " + Path.GetFileName(path) +
            " vertices=" + vertices + " materials=" + materials.Length +
            " textures=" + string.Join(",", textures) + " clips=" + string.Join(",", clips));
    }
}
