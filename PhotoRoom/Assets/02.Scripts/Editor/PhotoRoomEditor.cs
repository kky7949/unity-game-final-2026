using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

internal static class PhotoRoomEditor
{
    private const string ScenePath = "Assets/01.Scene/PhotoRoom.unity";
    private const string ArtPath = "Assets/03.Art";
    private const int EvidenceLayer = 8;
    private const int ObstacleLayer = 9;

    [MenuItem("Tools/PhotoRoom/Build Windows")]
    public static void BuildDraft()
    {
        if (!File.Exists(ScenePath))
            CreateScene();
        string output = Path.GetFullPath(Path.Combine("..", "Builds/PhotoRoom/PhotoRoom.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        string error = BuildPipeline.BuildPlayer(new[] { ScenePath }, output, BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (!string.IsNullOrEmpty(error) || !File.Exists(output))
            throw new IOException("Windows build failed: " + error);
        Debug.Log("PHOTO_ROOM_BUILD_OK " + output);
    }

    private static void CreateScene()
    {
        bool batch = Environment.GetCommandLineArgs().Any(arg => string.Equals(arg, "-batchmode", StringComparison.OrdinalIgnoreCase));
        if (!batch && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            throw new InvalidOperationException("Current scene has not been saved.");
        NameLayers();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        AssetDatabase.CreateFolder(ArtPath, "Materials");
        var concrete = Material("Concrete", "Standard", new Color32(48, 61, 66, 255));
        var panels = Material("Wall Panels", "Standard", new Color32(71, 85, 84, 255));
        var baseboard = Material("Baseboard", "Standard", new Color32(25, 43, 46, 255));
        var black = Material("Record Panel", "Unlit/Color", new Color32(12, 23, 26, 255));
        var green = Material("Green Strip", "Unlit/Color", new Color32(104, 184, 158, 255));
        var amber = Material("Amber Strip", "Unlit/Color", new Color32(233, 153, 65, 255));

        BuildRoom(concrete, panels, baseboard, green, amber);
        var game = new GameObject("Photo Room").AddComponent<PhotoRoomGame>();
        game.exitCode = "316";
        game.obstacles = 1 << ObstacleLayer;
        game.startLocation = Point("Start", 0, 0, -5.45f);
        CreatePlayer(game);
        CreateEvidence(game, black, green);
        CreateExit(game, black, panels, amber);
        CreatePatrol(game);
        ConfigureAudio(game);

        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new IOException("Could not save the archive scene.");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "방금 찍은 방";
        PlayerSettings.defaultIsFullScreen = false;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.displayResolutionDialog = ResolutionDialogSetting.Disabled;
        AssetDatabase.SaveAssets();
        Debug.Log("PHOTO_ROOM_SCENE_OK");
    }

    private static void NameLayers()
    {
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = settings.FindProperty("layers");
        layers.GetArrayElementAtIndex(EvidenceLayer).stringValue = "Photographic Evidence";
        layers.GetArrayElementAtIndex(ObstacleLayer).stringValue = "Archive Obstacle";
        layers.GetArrayElementAtIndex(PhotoEvidenceCamera.ClueLayer).stringValue = "Photographic Code";
        settings.ApplyModifiedProperties();
    }

    private static void BuildRoom(Material concrete, Material panels, Material baseboard, Material green, Material amber)
    {
        Block("Hall floor", new Vector3(0, -.10f, -1.82f), new Vector3(4.2f, .2f, 9.45f), concrete, true);
        Block("Archive floor", new Vector3(0, -.10f, 5.73f), new Vector3(9.2f, .2f, 5.68f), concrete, true);
        Block("Exit landing", new Vector3(3.05f, -.1f, 9), new Vector3(2.25f, .2f, 2.0f), baseboard, true);
        Block("Hall back wall", new Vector3(0, 1.36f, -6.55f), new Vector3(4.4f, 2.72f, .18f), panels, true);
        Block("Hall ceiling", new Vector3(0, 2.72f, -1.76f), new Vector3(4.45f, .17f, 9.8f), baseboard, true);
        Block("Archive ceiling", new Vector3(0, 2.72f, 5.64f), new Vector3(9.28f, .17f, 5.79f), baseboard, true);
        for (int side = -1; side <= 1; side += 2)
        {
            Block("Hall side wall", new Vector3(side * 2.13f, 1.36f, -1.76f), new Vector3(.24f, 2.72f, 9.65f), panels, true);
            Block("Hall trim", new Vector3(side * 1.995f, .32f, -1.76f), new Vector3(.05f, .12f, 9.46f), green, false);
            Block("Archive side wall", new Vector3(side * 4.57f, 1.36f, 5.68f), new Vector3(.24f, 2.72f, 5.69f), panels, true);
            Block("Archive shoulder", new Vector3(side * 3.34f, 1.36f, 3f), new Vector3(2.56f, 2.72f, .24f), panels, true);
        }
        Block("Archive rear wall", new Vector3(-1.23f, 1.36f, 8.40f), new Vector3(6.69f, 2.72f, .24f), panels, true);
        Block("Rear pier", new Vector3(4.41f, 1.36f, 8.40f), new Vector3(.38f, 2.72f, .24f), panels, true);
        Block("Central archive shelves", new Vector3(0, 1.18f, 5.69f), new Vector3(1.52f, 2.36f, 2.12f), baseboard, true);
        Block("Left branch marker", new Vector3(-2.95f, .004f, 4.86f), new Vector3(.09f, .008f, 2.27f), green, false);
        Block("Right branch marker", new Vector3(2.95f, .004f, 4.86f), new Vector3(.09f, .008f, 2.27f), amber, false);
        Block("Shelves sign", new Vector3(0, 1.72f, 4.615f), new Vector3(1.04f, .27f, .055f), baseboard, false);
        Label("Direction sign", "< RECORD     EXIT >", new Vector3(0, 1.72f, 4.58f), .014f, Color.white);

        for (int segment = 0; segment < 3; segment++)
        {
            float z = -4.3f + 2.8f * segment;
            Block("Hall ceiling fixture", new Vector3(0, 2.615f, z), new Vector3(1.25f, .045f, .20f), green, false);
            PointLight("Hall light", new Vector3(0, 2.42f, z), new Color(.65f, .88f, .83f), .8f, 4.4f);
        }
        Block("Record ceiling fixture", new Vector3(-3.0f, 2.615f, 6.5f), new Vector3(1.15f, .045f, .20f), green, false);
        Block("Exit ceiling fixture", new Vector3(3.0f, 2.615f, 6.5f), new Vector3(1.15f, .045f, .20f), amber, false);
        PointLight("Record light", new Vector3(-3.3f, 2.28f, 6.1f), new Color(.51f, .84f, .78f), 1.15f, 4.2f);
        PointLight("Exit light", new Vector3(3.3f, 2.28f, 6.1f), new Color(1f, .67f, .36f), 1.26f, 4.4f);
        PointLight("Exit beyond", new Vector3(3.1f, 1.8f, 9.2f), new Color(.51f, 1f, .79f), .8f, 4.1f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.33f, .36f, .37f);

        var detail = PlaceModel("Environment/template-wall-detail-a.obj", "Corridor panel left", new Vector3(-1.90f, .64f, -2.30f), .69f);
        detail.transform.Rotate(0, 90, 0, Space.World);
        var cable = PlaceModel("Environment/cables.obj", "Archive cable", new Vector3(-3.86f, .02f, 6.27f), .5f);
        cable.transform.Rotate(0, 90, 0, Space.World);
    }

    private static void CreatePlayer(PhotoRoomGame game)
    {
        var player = new GameObject("Player");
        player.transform.position = game.startLocation.position;
        game.player = player.AddComponent<CharacterController>();
        game.player.center = Vector3.up * .89f;
        game.player.height = 1.70f;
        game.player.radius = .26f;
        game.player.stepOffset = .12f;
        var view = new GameObject("Player camera");
        view.transform.SetParent(player.transform, false);
        view.transform.localPosition = Vector3.up * 1.55f;
        view.tag = "MainCamera";
        game.view = view.AddComponent<Camera>();
        game.view.fieldOfView = 68f;
        game.view.nearClipPlane = .06f;
        game.view.farClipPlane = 45f;
        game.view.clearFlags = CameraClearFlags.SolidColor;
        game.view.backgroundColor = new Color32(8, 16, 19, 255);
        game.view.cullingMask &= ~((1 << EvidenceLayer) | (1 << PhotoEvidenceCamera.ClueLayer));
        view.AddComponent<AudioListener>();

        var handLight = view.AddComponent<Light>();
        handLight.type = LightType.Spot;
        handLight.color = new Color(.91f, .95f, .91f);
        handLight.range = 6.4f;
        handLight.spotAngle = 72f;
        handLight.intensity = .65f;

        game.photoCamera = game.gameObject.AddComponent<PhotoEvidenceCamera>();
        game.photoCamera.playerCamera = game.view;
        game.photoCamera.evidenceCamera = new GameObject("Evidence camera").AddComponent<Camera>();
        game.photoCamera.evidenceCamera.enabled = false;
        game.photoCamera.evidenceLayer = 1 << EvidenceLayer;
    }

    private static void CreateEvidence(PhotoRoomGame game, Material black, Material green)
    {
        Block("Record board", new Vector3(-4.38f, 1.47f, 6.85f), new Vector3(.10f, 1.14f, 1.93f), black, false);
        Block("Record board status", new Vector3(-4.32f, 1.91f, 6.85f), new Vector3(.015f, .038f, .59f), green, false);
        var header = Label("Record header", "RECORD / 03", new Vector3(-4.315f, 1.78f, 6.85f), .037f, new Color32(160, 211, 187, 255));
        var code = Label("Hidden exit number", game.exitCode, new Vector3(-4.311f, 1.37f, 6.85f), .135f, Color.white);
        header.transform.rotation = code.transform.rotation = Quaternion.Euler(0, -90, 0);
        code.gameObject.layer = PhotoEvidenceCamera.ClueLayer;
        game.photoCamera.clue = code.GetComponent<Renderer>();
        game.photoCamera.clueObstacles = game.obstacles;
    }

    private static void CreateExit(PhotoRoomGame game, Material black, Material panels, Material amber)
    {
        var holder = Point("Locked archive door", 3.04f, 0, 8.25f);
        var art = PlaceModel("Environment/gate-door.obj", "Door model", holder.position, 2.03f);
        art.transform.SetParent(holder, true);
        var bounds = art.GetComponentInChildren<Renderer>().bounds;
        if (bounds.size.z > bounds.size.x)
            art.transform.Rotate(0, 90, 0, Space.World);
        var collision = Block("Locked door obstacle", holder.position + Vector3.up * 1.17f,
            new Vector3(2.06f, 2.31f, .16f), panels, true);
        collision.GetComponent<MeshRenderer>().enabled = false;
        collision.transform.SetParent(holder, true);
        game.door = holder;

        Block("Exit sign backing", new Vector3(3.08f, 2.38f, 8.075f), new Vector3(1.06f, .31f, .055f), black, false);
        Label("Exit sign", "EXIT", new Vector3(3.08f, 2.38f, 8.04f), .053f, new Color32(246, 198, 120, 255));
        Block("Wall keypad", new Vector3(1.83f, 1.21f, 8.075f), new Vector3(.33f, .47f, .14f), black, false);
        Block("Keypad status", new Vector3(1.83f, 1.34f, 8.0f), new Vector3(.21f, .058f, .018f), amber, false);
        Label("Wall keypad label", "E", new Vector3(1.83f, 1.18f, 7.983f), .037f, Color.white);
        game.keypadLocation = Point("Keypad interaction", 1.83f, 0, 7.91f);
    }

    private static void CreatePatrol(PhotoRoomGame game)
    {
        game.patrol = new[]
        {
            Point("Patrol 01", .4f, 0, -.25f), Point("Patrol 02", 0, 0, 3.50f),
            Point("Patrol 03", -3.12f, 0, 3.84f), Point("Patrol 04", -3.12f, 0, 6.84f),
            Point("Patrol 05", -3.12f, 0, 3.86f), Point("Patrol 06", 3.05f, 0, 3.86f),
            Point("Patrol 07", 3.05f, 0, 6.64f), Point("Patrol 08", 3.05f, 0, 3.86f),
            Point("Patrol 09", 0, 0, 3.50f)
        };
        var holder = Point("Photographic figure", .4f, 0, -.25f);
        var art = PlaceModel("Ghost/Skeleton.fbx", "Figure", holder.position, .94f);
        art.transform.SetParent(holder, true);
        art.transform.rotation = Quaternion.Euler(0, 180, 0);
        foreach (var item in art.GetComponentsInChildren<Transform>(true))
            item.gameObject.layer = EvidenceLayer;
        foreach (var renderer in art.GetComponentsInChildren<Renderer>(true))
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        game.ghost = holder;
        var animator = art.GetComponent<Animator>();
        if (animator == null)
            animator = art.AddComponent<Animator>();
        var controller = AnimatorController.CreateAnimatorControllerAtPath(ArtPath + "/Ghost/Figure.controller");
        var moving = controller.layers[0].stateMachine.AddState("Walking");
        var original = AssetDatabase.LoadAllAssetsAtPath(ArtPath + "/Ghost/Skeleton.fbx").OfType<AnimationClip>()
            .First(clip => clip.name.EndsWith("_Running", StringComparison.Ordinal));
        var walk = UnityEngine.Object.Instantiate(original);
        walk.name = "Figure Walk";
        var settings = AnimationUtility.GetAnimationClipSettings(walk);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(walk, settings);
        AssetDatabase.CreateAsset(walk, ArtPath + "/Ghost/Figure Walk.anim");
        moving.motion = walk;
        moving.speed = .45f;
        controller.layers[0].stateMachine.defaultState = moving;
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        game.ghostAnimator = animator;
    }

    private static void ConfigureAudio(PhotoRoomGame game)
    {
        game.interfaceAudio = game.gameObject.AddComponent<AudioSource>();
        game.interfaceAudio.playOnAwake = false;
        game.ghostAudio = game.ghost.gameObject.AddComponent<AudioSource>();
        game.ghostAudio.playOnAwake = false;
        game.ghostAudio.spatialBlend = 1;
        game.ghostAudio.minDistance = .75f;
        game.ghostAudio.maxDistance = 8f;
        game.ghostAudio.dopplerLevel = 0;
        game.shutter = LoadSound("camera_shutter");
        game.footstep = LoadSound("footsteps");
        game.denied = LoadSound("denied");
        game.opened = LoadSound("door_open");
    }

    private static AudioClip LoadSound(string name)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/04.Audio/" + name + ".ogg");
        if (clip == null || clip.length <= 0)
            throw new InvalidOperationException("Could not import audio " + name);
        return clip;
    }

    private static Material Material(string name, string shader, Color color)
    {
        var material = new Material(Shader.Find(shader)) { color = color };
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", .26f);
        AssetDatabase.CreateAsset(material, ArtPath + "/Materials/" + name + ".mat");
        return material;
    }

    private static GameObject Block(string name, Vector3 position, Vector3 size, Material material, bool solid)
    {
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.position = position;
        block.transform.localScale = size;
        block.GetComponent<Renderer>().sharedMaterial = material;
        if (solid)
            block.layer = ObstacleLayer;
        else
            UnityEngine.Object.DestroyImmediate(block.GetComponent<Collider>());
        return block;
    }

    private static GameObject PlaceModel(string path, string name, Vector3 position, float width)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPath + "/" + path);
        if (asset == null)
            throw new InvalidOperationException("Could not import model " + path);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        model.name = name;
        var bounds = ModelBounds(model);
        model.transform.localScale *= width / Mathf.Max(bounds.size.x, bounds.size.z);
        bounds = ModelBounds(model);
        model.transform.position = position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        return model;
    }

    private static Bounds ModelBounds(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static Transform Point(string name, float x, float y, float z)
    {
        var item = new GameObject(name).transform;
        item.position = new Vector3(x, y, z);
        return item;
    }

    private static TextMesh Label(string name, string value, Vector3 position, float size, Color color)
    {
        var point = new GameObject(name);
        point.transform.position = position;
        var label = point.AddComponent<TextMesh>();
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
        label.text = value;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.characterSize = size;
        label.fontSize = 80;
        label.color = color;
        return label;
    }

    private static void PointLight(string name, Vector3 position, Color color, float intensity, float range)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
    }
}
