using UnityEditor;
using UnityEngine;

// 날짜에 맞춰 재료 준비대와 마무리 작업대를 만들고 조리음과 표지판 참조를 연결한다.
internal static class HungryGuestsRecipeStations
{
    private const string Art = "Assets/03.Art/Restaurant/";
    private const string WorkstationsName = "Recipe Workstations";

    internal static void Apply(HungryGuestsCanvas ui, int day)
    {
        if (day < 3)
            return;

        var previous = GameObject.Find(WorkstationsName);
        if (previous != null)
            Object.DestroyImmediate(previous);
        var root = new GameObject(WorkstationsName).transform;
        var game = ui.game;
        // 준비대, 마무리 작업대, 완성 음식 수령 위치는 같은 메뉴 인덱스를 사용한다.
        game.ingredientPoints = new Transform[game.pickupPoints.Length];
        game.ingredientPoints[0] = AddBench(root, "Dough Bench", "빵 반죽", -3.80f, 4.07f, Vector3.forward, 0, false);
        game.ingredientPoints[1] = day >= 6
            ? AddBench(root, "Stock Bench", "수프 육수", 1.85f, 3.98f, Vector3.forward, 1, false)
            : AddBench(root, "Stock Bench", "수프 육수", 2.58f, 4.06f, Vector3.forward, 1, false);
        if (game.ingredientPoints.Length > 2)
            game.ingredientPoints[2] = day >= 5
                ? AddBench(root, "Tomato Bench", day >= 6 ? "토마토 씻기" : "토마토 썰기", -1.25f, 5.11f, Vector3.right, 2, false, day >= 6)
                : AddBench(root, "Tomato Bench", "토마토 썰기", -.83f, 5.13f, Vector3.back, 2, false);
        if (game.ingredientPoints.Length > 3)
            game.ingredientPoints[3] = AddBench(root, "Mushroom Bench", "버섯 손질", 1.59f, 8.98f, Vector3.right, 3, false);

        game.recipeFinishingPoints = new Transform[day >= 6 ? game.pickupPoints.Length : 0];
        if (day >= 6)
        {
            game.recipeFinishingPoints[0] = AddBench(root, "Dough Shaping Bench", "빵 성형", -4.60f, 5.69f, Vector3.right, 0, true);
            game.recipeFinishingPoints[1] = AddBench(root, "Soup Seasoning Bench", "수프 간하기", 2.91f, 3.98f, Vector3.forward, 1, true);
            game.recipeFinishingPoints[2] = AddBench(root, "Tomato Cutting Bench", "토마토 썰기", 1.35f, 5.62f, Vector3.left, 2, true);
            game.recipeFinishingPoints[3] = AddBench(root, "Skewer Bench", "버섯 꿰기", 2.08f, 8.05f, Vector3.right, 3, true);
        }

        BindCookingSounds(game.effects);
        var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
        var labels = new System.Collections.Generic.List<Renderer>();
        foreach (var sign in root.GetComponentsInChildren<TextMesh>())
            labels.Add(sign.GetComponent<Renderer>());
        camera.indoorStationLabels = labels.ToArray();
        EditorUtility.SetDirty(camera);
        EditorUtility.SetDirty(game);
        EditorUtility.SetDirty(game.effects);
    }

    private static void BindCookingSounds(HungryGuestsEffects effects)
    {
        // 순서는 HungryGuestsEffects.cs의 CookingFoley와 같다.
        string[] files =
        {
            "kitchen_oven_recording.wav", "kitchen_pot_recording.ogg", "salad_chopping.wav", "skewer_grill.wav",
            "dough_knead.wav", "dough_shape.wav", "stock_pour.wav", "soup_season.wav", "tomato_rinse.wav",
            "salad_plate.wav", "skewer_thread.wav"
        };
        effects.cookingSounds = new AudioClip[files.Length];
        for (int index = 0; index < files.Length; index++)
        {
            string path = "Assets/04.Audio/" + files[index];
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
                throw new System.IO.IOException("Missing cooking clip: " + path);
            effects.cookingSounds[index] = clip;
        }
    }

    private static Transform AddBench(Transform parent, string name, string caption, float x, float z,
        Vector3 approachDirection, int ingredient, bool finishing, bool rinsing = false)
    {
        var bench = new GameObject(name).transform;
        bench.SetParent(parent, false);
        bench.position = new Vector3(x, 0f, z);
        if (approachDirection.x != 0f)
            bench.rotation = Quaternion.LookRotation(-approachDirection);
        var frame = Load(finishing ? "Kitchen Iron" : "Trim");
        var top = Load("Dining Oak");
        var brass = Load("Kitchen Brass");
        var direction = bench.InverseTransformDirection(approachDirection);
        Shape(bench, "Base", PrimitiveType.Cube, new Vector3(0f, .42f, 0f),
            new Vector3(.88f, .84f, .56f), frame, true);
        Shape(bench, "Worktop", PrimitiveType.Cube, new Vector3(0f, .88f, 0f),
            new Vector3(1.02f, .10f, .60f), top);
        Shape(bench, "Drawer Pull", PrimitiveType.Cube, new Vector3(0f, .70f, 0f) + direction * .30f,
            new Vector3(.30f, .05f, .065f), brass);
        AddIngredients(bench, ingredient, finishing, rinsing);
        AddSign(bench, caption, frame);

        var point = new GameObject("Interaction").transform;
        point.SetParent(bench, false);
        point.localPosition = Vector3.up * 1.10f + direction * .32f;
        point.rotation = Quaternion.LookRotation(approachDirection);
        return point;
    }

    private static void AddIngredients(Transform bench, int ingredient, bool finishing, bool rinsing)
    {
        var ceramic = Load("Mushroom Cream");
        var red = Load("Mushroom Cap");
        var board = Load("Wall");
        var dark = Load("Kitchen Iron");
        var herbs = Load("Salad Leaf");

        if (ingredient == 0 || ingredient == 1)
        {
            Shape(bench, "Mixing Bowl", PrimitiveType.Cylinder, new Vector3(-.18f, 1.00f, -.04f),
                new Vector3(.39f, .078f, .35f), ingredient == 0 ? ceramic : dark);
            Shape(bench, "Bowl Ingredients", PrimitiveType.Sphere, new Vector3(-.18f, 1.07f, -.04f),
                new Vector3(.29f, .07f, .27f), ingredient == 0 ? Load("BreadStation") : herbs);
            var utensil = Shape(bench, ingredient == 0 && finishing ? "Rolling Pin" : "Mixing Spoon", PrimitiveType.Cylinder,
                new Vector3(.21f, .98f, -.02f), new Vector3(.087f, .19f, .087f), board);
            utensil.localRotation = Quaternion.Euler(0f, 0f, 71f);
            if (finishing)
                Shape(bench, ingredient == 0 ? "Shaped Dough" : "Seasoning Crock", PrimitiveType.Sphere,
                    new Vector3(.28f, 1.04f, .07f), new Vector3(.18f, .16f, .16f), ceramic);
            return;
        }

        if (rinsing)
        {
            Shape(bench, "Rinse Basin", PrimitiveType.Cylinder, new Vector3(-.12f, .97f, 0f),
                new Vector3(.66f, .04f, .41f), Load("Dishwasher Steel"));
            Shape(bench, "Water", PrimitiveType.Cylinder, new Vector3(-.12f, 1.014f, 0f),
                new Vector3(.58f, .009f, .34f), Load("Dishwasher Glass"));
        }
        else
            Shape(bench, "Preparation Board", PrimitiveType.Cube, new Vector3(-.12f, .955f, 0f),
                new Vector3(.57f, .04f, .38f), board);
        for (int piece = 0; piece < 3; piece++)
        {
            var position = new Vector3(-.28f + piece * .117f, 1.025f, -.08f + piece * .047f);
            if (ingredient == 2)
            {
                Shape(bench, "Tomato", PrimitiveType.Sphere, position, new Vector3(.16f, .12f, .16f), red);
                Shape(bench, "Tomato Stem", PrimitiveType.Sphere, position + Vector3.up * .057f,
                    new Vector3(.052f, .018f, .04f), herbs);
            }
            else
            {
                Shape(bench, "Mushroom Stem", PrimitiveType.Sphere, position, new Vector3(.063f, .10f, .063f), ceramic);
                Shape(bench, "Mushroom Cap", PrimitiveType.Sphere, position + Vector3.up * .047f,
                    new Vector3(.14f, .056f, .14f), Load("Golden Mushroom Cap"));
            }
        }
        if (rinsing)
            return;
        if (finishing && ingredient == 3)
        {
            for (int stick = -1; stick <= 1; stick++)
                Shape(bench, "Bamboo Skewer", PrimitiveType.Cube, new Vector3(.27f + stick * .055f, .95f, -.01f),
                    new Vector3(.027f, .027f, .35f), Load("Kitchen Brass"));
        }
        else
        {
            Shape(bench, "Knife", PrimitiveType.Cube, new Vector3(.21f, .969f, -.03f),
                new Vector3(.10f, .028f, .27f), Load("Dishwasher Steel"));
            Shape(bench, "Knife Handle", PrimitiveType.Cube, new Vector3(.22f, .974f, .13f),
                new Vector3(.066f, .04f, .11f), dark);
        }
    }

    private static void AddSign(Transform bench, string caption, Material signMaterial)
    {
        var plate = Shape(bench, "Station Plaque", PrimitiveType.Cube, new Vector3(0f, 1.18f, .14f),
            new Vector3(.97f, .285f, .028f), signMaterial);
        plate.rotation = Quaternion.Euler(53f, 0f, 0f);
        var sign = new GameObject("Station Label").transform;
        sign.SetParent(bench, false);
        sign.rotation = plate.rotation;
        sign.position = plate.position - plate.forward * .018f;
        var text = sign.gameObject.AddComponent<TextMesh>();
        text.text = caption;
        text.font = AssetDatabase.LoadAssetAtPath<Font>(Art + "Jua-Regular.ttf");
        text.fontSize = 54;
        text.characterSize = .035f;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = new Color32(255, 239, 207, 255);
        sign.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
    }

    private static Transform Shape(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 size,
        Material material, bool solid = false)
    {
        var shape = GameObject.CreatePrimitive(type).transform;
        shape.name = name;
        shape.SetParent(parent, false);
        shape.localPosition = position;
        shape.localScale = size;
        shape.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid)
            Object.DestroyImmediate(shape.GetComponent<Collider>());
        return shape;
    }

    private static Material Load(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Material>(Art + name + ".mat");
    }
}
