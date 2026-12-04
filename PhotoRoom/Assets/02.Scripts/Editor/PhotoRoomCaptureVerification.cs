using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class PhotoRoomCaptureVerification
{
    [MenuItem("Tools/PhotoRoom/Verify Photography")]
    public static void Verify()
    {
        const string scenePath = "Assets/01.Scene/PhotoRoom.unity";
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != scenePath)
        {
            if (!Environment.CommandLine.Contains("-batchmode") && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(scenePath);
        }
        var game = UnityEngine.Object.FindObjectOfType<PhotoRoomGame>();
        var camera = game.view;
        Vector3 originalPosition = camera.transform.position;
        Quaternion originalRotation = camera.transform.rotation;
        Vector3 originalGhostPosition = game.ghost.position;
        try
        {
            var normalView = RenderWithoutEvidence(camera);
            game.photoCamera.Capture();
            var firstPhoto = game.photoCamera.Photograph.GetPixels32();
            int figurePixels = DifferentPixels(normalView, firstPhoto);
            Require(figurePixels > 180, "Photograph has visible figure pixels");

            game.ghost.position = camera.transform.position - 3f * camera.transform.forward;
            Require(DifferentPixels(firstPhoto, game.photoCamera.Photograph.GetPixels32()) == 0,
                "Moving the ghost cannot change the stored photo");
            game.photoCamera.Capture();
            Require(DifferentPixels(firstPhoto, game.photoCamera.Photograph.GetPixels32()) > 180,
                "Second shot replaces the stored photo");
            Require(DifferentPixels(normalView, game.photoCamera.Photograph.GetPixels32()) == 0,
                "The corridor wall hides the exit code from the starting photograph");

            var clue = GameObject.Find("Hidden exit number").transform;
            camera.transform.position = clue.position - clue.forward * 1.8f + Vector3.up * .08f;
            camera.transform.LookAt(clue.position);
            var plainClue = RenderWithoutEvidence(camera);
            game.photoCamera.Capture();
            int cluePixels = DifferentPixels(plainClue, game.photoCamera.Photograph.GetPixels32());
            Require(cluePixels > 150, "Photograph reveals the exit number");
            Debug.Log("PHOTO_ROOM_CAPTURE_OK figure_pixels=" + figurePixels + " code_pixels=" + cluePixels +
                " stored_photo_immutable=True second_photo_replaced=True corridor_clue_hidden=True");
        }
        finally
        {
            camera.transform.position = originalPosition;
            camera.transform.rotation = originalRotation;
            game.ghost.position = originalGhostPosition;
        }
    }

    private static Color32[] RenderWithoutEvidence(Camera camera)
    {
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        var target = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32);
        var copy = new Texture2D(640, 360, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            copy.ReadPixels(new Rect(0, 0, 640, 360), 0, 0, false);
            return copy.GetPixels32();
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            target.Release();
            UnityEngine.Object.DestroyImmediate(copy);
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    private static int DifferentPixels(Color32[] first, Color32[] second)
    {
        Require(first.Length == second.Length, "Capture dimensions are consistent");
        int changed = 0;
        for (int index = 0; index < first.Length; index++)
        {
            var a = first[index];
            var b = second[index];
            if (Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b) > 12)
                changed++;
        }
        return changed;
    }

    private static void Require(bool result, string label)
    {
        if (!result)
            throw new InvalidOperationException(label);
    }
}
