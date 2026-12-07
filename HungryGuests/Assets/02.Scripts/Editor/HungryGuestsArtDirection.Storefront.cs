using UnityEditor;
using UnityEngine;

internal static partial class HungryGuestsArtDirection
{
    private const float Front = -1.74f;

    // 타이틀 카메라가 보여줄 세트만 교체해 메뉴가 연결된 캔버스와 이벤트는 그대로 사용한다.
    private static void BuildTitleSet(Camera camera, Material paving, Material wood, Material plaster, Material litGlass, Font font)
    {
        var earlier = GameObject.Find(TitleSetName);
        if (earlier != null)
            Object.DestroyImmediate(earlier);
        var set = new GameObject(TitleSetName).transform;
        var teal = Colour("Title Teal Paint", new Color32(36, 90, 81, 255));
        var dark = Colour("Title Indigo Shadows", new Color32(37, 48, 59, 255));
        var brass = Colour("Title Brass", new Color32(208, 148, 81, 255), .29f);
        var roof = Colour("Title Slate Roof", new Color32(64, 87, 94, 255), .23f);
        var clay = Colour("Title Terracotta Awning", new Color32(163, 76, 55, 255));
        var linen = Colour("Title Linen Awning", new Color32(224, 179, 119, 255));

        BuildStreet(set, paving, dark, teal, wood, litGlass);
        var shop = Point(set, "Restaurant Facade", new Vector3(4.09f, 0f, .15f));
        BuildShopShell(shop, plaster, dark, teal, roof, brass);
        BuildWindow(shop, "Kitchen Window", -2.11f, teal, brass, litGlass);
        BuildWindow(shop, "Dining Window", 2.10f, teal, brass, litGlass);
        var sign = BuildEntrance(shop, teal, dark, brass, litGlass, font);
        BuildAwning(shop, clay, linen, brass);
        AddSidewalkProps(shop, dark, wood, teal, brass, litGlass);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color32(107, 125, 161, 255);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color32(31, 48, 67, 255);
        RenderSettings.fogStartDistance = 15.5f;
        RenderSettings.fogEndDistance = 36f;
        var moon = Point(set, "Blue Hour", Vector3.zero).gameObject.AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.transform.rotation = Quaternion.Euler(43f, 143f, 11f);
        moon.color = new Color32(161, 191, 245, 255);
        moon.intensity = .94f;
        moon.shadows = LightShadows.Soft;
        AddLight(shop, "Kitchen Window Spill", new Vector3(-2.13f, 2.0f, Front - .86f), 4.3f, 2.35f);
        AddLight(shop, "Dining Window Spill", new Vector3(2.12f, 1.96f, Front - .78f), 4.25f, 2.50f);
        AddLight(shop, "Doorway Light", new Vector3(.1f, 2.45f, Front - .93f), 3.55f, 2.84f);
        AddLight(shop, "Shopfront Fill", new Vector3(-4.7f, 4.85f, -4.8f), 12f, 1.10f);

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(31, 48, 67, 255);
        camera.cullingMask = -1;
        camera.orthographic = true;
        camera.orthographicSize = 4.83f;
        camera.transform.position = new Vector3(-.76f, 6.13f, -14.2f);
        camera.transform.LookAt(new Vector3(.15f, 1.45f, .9f));
        camera.nearClipPlane = .12f;
        camera.farClipPlane = 60f;
        var motion = camera.GetComponent<HungryGuestsTitleMotion>();
        if (motion == null)
            motion = camera.gameObject.AddComponent<HungryGuestsTitleMotion>();
        var serialized = new SerializedObject(motion);
        Bind(serialized, "hangingSign", sign);
        serialized.ApplyModifiedProperties();
    }

    private static void BuildStreet(Transform set, Material paving, Material dark, Material teal, Material wood, Material glass)
    {
        var road = Colour("Title Side Street", new Color32(32, 47, 53, 255), .34f);
        var curb = Colour("Title Curb Stone", new Color32(92, 98, 96, 255), .19f);
        Block(set, "Street Base", new Vector3(1, -.29f, 2), new Vector3(36f, .45f, 32f), road);
        Block(set, "Paved Forecourt", new Vector3(2.1f, -.075f, -1.85f), new Vector3(23f, .14f, 7.1f), paving);
        Block(set, "Curb", new Vector3(2.1f, -.025f, -5.39f), new Vector3(23f, .15f, .22f), curb);
        Block(set, "Side Alley", new Vector3(9.6f, -.065f, 3f), new Vector3(4.45f, .13f, 6.5f), paving);

        // 배경 건물은 윤곽과 작은 창으로 표현해 불 켜진 식당이 돋보이게 한다.
        for (int index = 0; index < 5; index++)
        {
            float x = -8.7f + index * 4.5f;
            float z = 6.95f + (index % 2) * 1.6f;
            float height = 3.25f + (index % 3) * .75f;
            Block(set, "Neighbour House", new Vector3(x, height * .5f, z), new Vector3(4.0f, height, 3.3f), dark);
            Block(set, "Neighbour Roof", new Vector3(x, height + .17f, z), new Vector3(4.32f, .31f, 3.52f), teal);
            if (index % 2 == 0)
                Block(set, "Distant Window", new Vector3(x + .76f, height - .86f, z - 1.68f), new Vector3(.28f, .44f, .065f), wood);
        }
        BuildStreetLamp(set, new Vector3(8.25f, 0f, -3.96f), dark, glass);
        BuildStreetLamp(set, new Vector3(-5.6f, 0f, -3.08f), dark, glass);
    }

    private static void BuildShopShell(Transform shop, Material plaster, Material dark, Material teal, Material roof, Material brass)
    {
        Block(shop, "Textured Plaster Walls", new Vector3(0f, 2f, .13f), new Vector3(7.07f, 4f, 3.75f), plaster);
        Block(shop, "Painted Lower Facade", new Vector3(0f, .57f, Front - .045f), new Vector3(7.16f, 1.14f, .13f), teal);
        Block(shop, "Stone Foundation", new Vector3(0f, .09f, Front - .105f), new Vector3(7.18f, .18f, .20f), dark);
        Block(shop, "Roof Front Cornice", new Vector3(0f, 3.97f, Front - .13f), new Vector3(7.57f, .20f, .67f), teal);
        for (int side = -1; side <= 1; side += 2)
        {
            Block(shop, "Painted Corner", new Vector3(side * 3.6f, 2.06f, Front - .07f), new Vector3(.17f, 3.9f, .25f), teal);
            var slope = Block(shop, "Sloped Slate", new Vector3(side * 1.80f, 4.43f, .13f), new Vector3(4.0f, .18f, 4.38f), roof);
            slope.localRotation = Quaternion.Euler(0f, 0f, -side * 14f);
            var fascia = Block(shop, "Roof Fascia", new Vector3(side * 1.80f, 4.37f, -2.04f), new Vector3(4.0f, .23f, .13f), teal);
            fascia.localRotation = slope.localRotation;
        }
        Block(shop, "Roof Ridge", new Vector3(0f, 4.93f, .13f), new Vector3(.22f, .21f, 4.55f), dark);
        Block(shop, "Chimney", new Vector3(2.29f, 4.79f, 1.0f), new Vector3(.54f, 1.22f, .51f), plaster);
        Block(shop, "Chimney Cap", new Vector3(2.29f, 5.40f, 1.0f), new Vector3(.71f, .17f, .65f), dark);
        for (int section = -3; section <= 3; section++)
            Block(shop, "Front Dentil", new Vector3(section * .97f, 3.85f, Front - .2f), new Vector3(.16f, .15f, .21f), brass);
    }

    private static void BuildWindow(Transform shop, string name, float x, Material teal, Material brass, Material glass)
    {
        var window = Point(shop, name, new Vector3(x, 1.95f, Front));
        Block(window, "Deep Window Frame", new Vector3(0, 0, -.09f), new Vector3(1.88f, 1.53f, .23f), teal);
        Block(window, "Honey Glass", new Vector3(0, 0, -.222f), new Vector3(1.60f, 1.27f, .04f), glass);
        Block(window, "Horizontal Mullion", new Vector3(0, .26f, -.25f), new Vector3(1.64f, .065f, .068f), teal);
        for (int side = -1; side <= 1; side += 2)
            Block(window, "Vertical Mullion", new Vector3(side * .29f, 0, -.25f), new Vector3(.055f, 1.29f, .068f), teal);
        Block(window, "Window Sill", new Vector3(0, -.74f, -.22f), new Vector3(1.98f, .15f, .42f), brass);
        Block(window, "Window Apron", new Vector3(0, -.95f, -.12f), new Vector3(1.67f, .18f, .12f), teal);
    }

    private static Transform BuildEntrance(Transform shop, Material teal, Material dark, Material brass, Material glass, Font font)
    {
        Block(shop, "Door Casing", new Vector3(0, 1.24f, Front - .14f), new Vector3(1.67f, 2.48f, .24f), dark);
        Block(shop, "Painted Door", new Vector3(0, 1.16f, Front - .275f), new Vector3(1.33f, 2.22f, .14f), teal);
        Block(shop, "Door Glass", new Vector3(0, 1.55f, Front - .36f), new Vector3(1.02f, 1.07f, .05f), glass);
        Block(shop, "Door Crossbar", new Vector3(0, 1.60f, Front - .40f), new Vector3(1.07f, .075f, .05f), teal);
        Block(shop, "Door Pull", new Vector3(.49f, .99f, Front - .41f), new Vector3(.11f, .24f, .09f), brass);
        Block(shop, "Threshold", new Vector3(0, .075f, Front - .35f), new Vector3(1.78f, .15f, .69f), brass);
        Block(shop, "Welcome Mat", new Vector3(0, .012f, Front - .95f), new Vector3(1.54f, .029f, .64f), dark);

        var sign = Point(shop, "Swinging Shop Sign", new Vector3(-.02f, 3.56f, Front - .34f));
        Block(sign, "Mount", new Vector3(0f, .12f, .11f), new Vector3(2.58f, .10f, .28f), brass);
        for (int side = -1; side <= 1; side += 2)
            Block(sign, "Sign Hanger", new Vector3(side * 1.14f, -.11f, 0), new Vector3(.045f, .36f, .045f), brass);
        Block(sign, "Sign Edge", new Vector3(0, -.37f, 0), new Vector3(2.76f, .60f, .16f), brass);
        Block(sign, "Sign Face", new Vector3(0, -.37f, -.092f), new Vector3(2.65f, .49f, .034f), teal);
        var signText = Point(sign, "Painted Shop Lettering", new Vector3(0, -.37f, -.119f)).gameObject.AddComponent<TextMesh>();
        signText.font = font;
        signText.GetComponent<Renderer>().sharedMaterial = font.material;
        signText.anchor = TextAnchor.MiddleCenter;
        signText.alignment = TextAlignment.Center;
        signText.fontSize = 71;
        signText.characterSize = .044f;
        signText.color = Cream;
        signText.text = "손님이 식탁을 먹어요";
        return sign;
    }

    private static void BuildAwning(Transform shop, Material clay, Material linen, Material brass)
    {
        for (int panel = 0; panel < 15; panel++)
        {
            var cloth = panel % 2 == 0 ? clay : linen;
            float x = (panel - 7) * .45f;
            var slope = Block(shop, "Awning Canvas", new Vector3(x, 2.92f, Front - .40f), new Vector3(.449f, .069f, .98f), cloth);
            slope.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Block(shop, "Awning Hem", new Vector3(x, 2.76f, Front - .87f), new Vector3(.449f, .16f, .08f), cloth);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            var stay = Block(shop, "Awning Stay", new Vector3(side * 3.28f, 2.61f, Front - .39f), new Vector3(.045f, .045f, .79f), brass);
            stay.localRotation = Quaternion.Euler(24f, 0f, 0f);
        }
    }

    private static void RenovateDinnerFacade(HungryGuestsGame game)
    {
        var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
        var facade = camera.storefront.transform;
        if (facade.Find("Dinner Renovation") != null)
            return;
        var exterior = Point(facade, "Dinner Renovation", Vector3.zero);
        var teal = Colour("Title Teal Paint", new Color32(36, 90, 81, 255));
        var roof = Colour("Title Slate Roof", new Color32(64, 87, 94, 255), .23f);
        var clay = Colour("Title Terracotta Awning", new Color32(163, 76, 55, 255));
        var linen = Colour("Title Linen Awning", new Color32(224, 179, 119, 255));

        // 손님 동선과 충돌 범위를 유지할 수 있도록 기존 외벽에 시각 장식만 덧붙인다.
        var flatRoof = facade.Find("Roof");
        if (flatRoof != null)
            flatRoof.gameObject.SetActive(false);
        var wingRoof = facade.Find("Dinner Wing Exterior/Wing Roof");
        if (wingRoof != null)
            wingRoof.gameObject.SetActive(false);
        const float center = 2.16f;
        for (int side = -1; side <= 1; side += 2)
        {
            var slope = Block(exterior, "Blue Slate Pitch", new Vector3(center + side * 3.7f, 3.34f, -.04f),
                new Vector3(7.74f, .19f, 7.30f), roof);
            slope.localRotation = Quaternion.Euler(0f, 0f, side * -8f);
        }
        for (int slat = 0; slat < 7; slat++)
            Block(exterior, "Gable Timber", new Vector3(center, 2.72f + slat * .134f, -3.55f),
                new Vector3(14.4f - slat * 2.03f, .147f, .24f), teal);
        for (int stripe = 0; stripe < 27; stripe++)
        {
            var cloth = stripe % 2 == 0 ? clay : linen;
            float x = -.12f + (stripe - 13) * .365f;
            var canopy = Block(exterior, "Striped Canopy", new Vector3(x, 2.40f, -3.70f), new Vector3(.365f, .055f, .61f), cloth);
            canopy.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Block(exterior, "Canopy Hem", new Vector3(x, 2.29f, -4.0f), new Vector3(.364f, .105f, .064f), cloth);
        }
        var sign = facade.Find("Shop Sign");
        if (sign == null)
            return;
        var lettering = sign.GetComponent<TextMesh>();
        lettering.font = AssetDatabase.LoadAssetAtPath<Font>(Art + "Jua-Regular.ttf");
        lettering.characterSize = .035f;
        lettering.GetComponent<Renderer>().sharedMaterial = lettering.font.material;
    }

    internal static void InstallFinalStorefront(HungryGuestsCamera camera)
    {
        var facade = camera.storefront.transform;
        var row = Point(facade, "Title Storefront Details", new Vector3(0f, 0f, -1.66f));
        row.localScale = new Vector3(1f, .86f, 1f);
        var teal = Colour("Title Teal Paint", new Color32(36, 90, 81, 255));
        var dark = Colour("Title Indigo Shadows", new Color32(37, 48, 59, 255));
        var brass = Colour("Title Brass", new Color32(208, 148, 81, 255), .29f);
        var clay = Colour("Title Terracotta Awning", new Color32(163, 76, 55, 255));
        var linen = Colour("Title Linen Awning", new Color32(224, 179, 119, 255));
        var lit = AssetDatabase.LoadAssetAtPath<Material>(Art + "Dinner Window Glass.mat");
        var font = AssetDatabase.LoadAssetAtPath<Font>(Art + "Jua-Regular.ttf");
        foreach (Transform part in facade)
        {
            switch (part.name)
            {
                case "Lit Window":
                case "Window Frame":
                case "Window Mullion":
                case "Window Sill":
                case "Sign Board":
                case "Shop Sign":
                    part.gameObject.SetActive(false);
                    break;
                case "Door Frame":
                case "Door Header":
                case "Base Trim":
                    part.GetComponent<Renderer>().sharedMaterial = teal;
                    break;
            }
        }
        var renovation = facade.Find("Dinner Renovation");
        if (renovation != null)
            foreach (Transform piece in renovation)
                if (piece.name == "Striped Canopy" || piece.name == "Canopy Hem")
                    piece.gameObject.SetActive(false);
        BuildWindow(row, "Kitchen Window", -2.94f, teal, brass, lit);
        BuildWindow(row, "Dining Window", 2.94f, teal, brass, lit);
        BuildEntrance(row, teal, dark, brass, lit, font);
        // 타이틀 간판과 현관 장식을 쓰되, 움직이는 문은 기존 경첩에 남긴다.
        foreach (string name in new[] { "Door Casing", "Painted Door", "Door Glass", "Door Crossbar", "Door Pull" })
            Object.DestroyImmediate(row.Find(name).gameObject);
        camera.doorHinge.Find("Door").GetComponent<Renderer>().sharedMaterial = teal;
        camera.doorHinge.Find("Door Window").GetComponent<Renderer>().sharedMaterial = lit;
        var canopy = Point(row, "Title Striped Awning", Vector3.zero);
        canopy.localScale = new Vector3(1.45f, 1f, 1f);
        BuildAwning(canopy, clay, linen, brass);
        camera.workView.position = new Vector3(3.4f, 6.8f, -16.5f);
        camera.workView.LookAt(new Vector3(3.45f, 1.2f, -3.55f));
        var serialized = new SerializedObject(camera);
        serialized.FindProperty("workViewSize").floatValue = 6.2f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddSidewalkProps(Transform shop, Material dark, Material wood, Material teal, Material brass, Material glass)
    {
        var red = Colour("Title Guest Cap", new Color32(174, 83, 67, 255), .22f);
        var leaf = Colour("Title Planter Leaves", new Color32(69, 112, 81, 255));
        var guest = Point(shop, "First Customer", new Vector3(2.69f, 0f, Front - 1.31f));
        Shape(guest, "Mushroom Coat", PrimitiveType.Sphere, new Vector3(0f, .39f, .04f), new Vector3(.54f, .65f, .52f), brass);
        Shape(guest, "Mushroom Cap", PrimitiveType.Sphere, new Vector3(0f, .79f, .04f), new Vector3(.82f, .37f, .73f), red);
        for (int side = -1; side <= 1; side += 2)
        {
            Shape(guest, "Shoes", PrimitiveType.Sphere, new Vector3(side * .13f, .09f, .09f), new Vector3(.16f, .14f, .24f), dark);
            Shape(guest, "Cap Spot", PrimitiveType.Sphere, new Vector3(side * .21f, .88f, -.07f), new Vector3(.17f, .095f, .16f), brass);
        }
        Block(shop, "Planter", new Vector3(-3.17f, .23f, Front - .60f), new Vector3(.92f, .45f, .49f), wood);
        for (int leafIndex = 0; leafIndex < 5; leafIndex++)
        {
            float x = -3.46f + leafIndex * .145f;
            var tuft = Shape(shop, "Planter Leaf", PrimitiveType.Sphere, new Vector3(x, .56f + (leafIndex % 2) * .12f, Front - .60f),
                new Vector3(.27f, .49f, .31f), leaf);
            tuft.localRotation = Quaternion.Euler(0f, 25f * leafIndex, 9f * (leafIndex - 2));
        }
        var board = Block(shop, "Specials Board", new Vector3(-1.20f, .46f, Front - 1.32f), new Vector3(.51f, .69f, .11f), teal);
        board.localRotation = Quaternion.Euler(9f, -11f, 0f);
        Block(board, "Brass Board Rule", new Vector3(0f, .27f, -.60f), new Vector3(.69f, .045f, .09f), brass);
        Block(board, "Chalk Stroke", new Vector3(-.09f, .034f, -.61f), new Vector3(.54f, .032f, .094f), glass);
    }

    private static void BuildStreetLamp(Transform set, Vector3 position, Material dark, Material glass)
    {
        var lamp = Point(set, "Street Lamp", position);
        Block(lamp, "Foot", new Vector3(0, .145f, 0), new Vector3(.34f, .29f, .34f), dark);
        Block(lamp, "Post", new Vector3(0, 1.25f, 0), new Vector3(.095f, 2.45f, .095f), dark);
        Block(lamp, "Lamp Glass", new Vector3(0, 2.49f, 0), new Vector3(.31f, .34f, .31f), glass);
        Block(lamp, "Lamp Cap", new Vector3(0, 2.70f, 0), new Vector3(.39f, .11f, .39f), dark);
        AddLight(lamp, "Pavement Light", new Vector3(0, 2.30f, -.13f), 4.5f, 1.85f);
    }

    private static void AddLight(Transform parent, string name, Vector3 position, float range, float strength)
    {
        var light = Point(parent, name, position).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = range;
        light.intensity = strength;
        light.color = new Color32(255, 190, 128, 255);
    }

    private static Transform Point(Transform parent, string name, Vector3 position)
    {
        var item = new GameObject(name).transform;
        item.SetParent(parent, false);
        item.localPosition = position;
        return item;
    }

    private static Transform Block(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        return Shape(parent, name, PrimitiveType.Cube, position, size, material);
    }

    private static Transform Shape(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part.transform;
    }
}
