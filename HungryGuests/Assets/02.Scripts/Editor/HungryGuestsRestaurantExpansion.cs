using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Layout = HungryGuestsCanvasSetup;

internal static class HungryGuestsRestaurantExpansion
{
    private const string Art = "Assets/03.Art/Restaurant/";

    // 캠페인 도구가 날짜의 방, 작업대와 선반을 확장할 때 호출한다.
    internal static void Apply(HungryGuestsCanvas ui, int day)
    {
        InstallDoorBell(ui.game);
        if (day >= 2 && ui.game.dishwasherPoint == null)
            InstallCleanupNook(ui.game);
        if (day >= 3 && ui.game.foodShelf == null)
            AddShelf(ui);
        if (day < 4)
            return;
        if (ui.game.tables.Length == 2)
            ExpandDiningRoom(ui.game);
        var floor = GameObject.Find("Dining Wing Floor").transform;
        floor.position = new Vector3(floor.position.x, -.132f, floor.position.z);
        if (ui.game.pickupPoints.Length == 2)
            AddSaladStation(ui);
        if (day == 4)
            SetEveningLighting(ui.game);
        if (day >= 5 && GameObject.Find("Expanded Kitchen") == null)
            ExpandKitchen(ui);
        if (day >= 6 && ui.game.tables.Length == 3)
            ExpandGrandDining(ui.game);
        if (day == 7 && ui.game.tables.Length == 4)
            ExpandFinalService(ui.game);
        if (day >= 5)
        {
            AlignSkewerGrill(ui.game);
            AddServiceShelves(ui, day);
        }
    }

    private static void InstallDoorBell(HungryGuestsGame game)
    {
        var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
        var hinge = camera.doorHinge;
        camera.doorSound.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/04.Audio/door_bell.wav");
        camera.doorSound.volume = .48f;
        if (hinge.Find("Shop Bell") != null)
            return;
        var bell = new GameObject("Shop Bell").transform;
        bell.SetParent(hinge, false);
        bell.localPosition = new Vector3(1.15f, 2.12f, -.11f);
        var brass = Load("Kitchen Brass");
        Shape(bell, "Bell Dome", PrimitiveType.Sphere, bell.position, new Vector3(.15f, .13f, .15f), brass);
        Shape(bell, "Bell Lip", PrimitiveType.Cylinder, bell.position + Vector3.down * .06f, new Vector3(.18f, .025f, .18f), brass);
        Shape(bell, "Bell Clapper", PrimitiveType.Sphere, bell.position + Vector3.down * .095f, Vector3.one * .06f, Load("Kitchen Iron"));
    }

    private static void InstallCleanupNook(HungryGuestsGame game)
    {
        var nook = new GameObject("Kitchen Cleanup Nook").transform;
        var steel = Colour("Dishwasher Steel", new Color32(146, 162, 153, 255));
        var glass = Colour("Dishwasher Glass", new Color32(60, 84, 79, 255));
        var wood = Load("Wall");
        var trim = Load("Trim");
        var iron = Load("Kitchen Iron");
        var brass = Load("Kitchen Brass");
        var wall = GameObject.Find("Stage 2 Kitchen").transform;
        foreach (Transform part in wall)
            if (part.name == "Side Wall" && part.position.x < 0f)
            {
                part.position = new Vector3(part.position.x, .56f, 7.15f);
                part.localScale = new Vector3(.14f, 1.12f, 1.70f);
            }
        Cube(nook, "Wash Room Floor", new Vector3(-6.4f, -.132f, 4.88f), new Vector3(3.05f, .26f, 2.82f), Load("Kitchen Stone"), true);
        for (int row = 0; row < 3; row++)
            for (int column = 0; column < 3; column++)
                if ((row + column) % 2 == 0)
                    Cube(nook, "Wash Room Tile", new Vector3(-7.39f + column, .006f, 3.98f + row * .9f),
                        new Vector3(.98f, .012f, .88f), Load("Kitchen Tile"));
        AddRail(nook, new Vector3(-7.87f, .46f, 4.88f), new Vector3(.16f, .92f, 2.82f), trim, wood);
        AddRail(nook, new Vector3(-6.40f, .46f, 3.49f), new Vector3(3.04f, .92f, .16f), trim, wood);
        AddRail(nook, new Vector3(-6.40f, .46f, 6.24f), new Vector3(3.04f, .92f, .16f), trim, wood);

        var washer = new GameObject("Dishwasher and Plate Rack").transform;
        washer.SetParent(nook, false);
        Cube(washer, "Dishwasher Body", new Vector3(-7.27f, .5f, 5.53f), new Vector3(1.02f, 1f, 1.12f), steel, true);
        Cube(washer, "Dishwasher Door", new Vector3(-6.74f, .48f, 5.53f), new Vector3(.085f, .65f, .92f), glass);
        Cube(washer, "Dishwasher Handle", new Vector3(-6.68f, .79f, 5.53f), new Vector3(.10f, .075f, .58f), iron);
        Cube(washer, "Wash Cycle Indicator", new Vector3(-6.72f, .92f, 5.18f), new Vector3(.045f, .065f, .12f),
            GlowMaterial("Dishwasher Power Light", new Color32(133, 211, 171, 255)));
        Cube(washer, "Plate Landing", new Vector3(-7.27f, 1.04f, 5.53f), new Vector3(1.07f, .10f, 1.13f), wood);
        for (int index = 0; index < 3; index++)
            Shape(washer, "Stacked Plate", PrimitiveType.Cylinder, new Vector3(-7.23f, 1.10f + index * .043f, 5.66f),
                new Vector3(.52f, .021f, .52f), Load("Mushroom Cream"));
        game.dishwasherPoint = Point(washer, "Dishwasher Intake", new Vector3(-6.65f, .80f, 5.53f));

        var bin = new GameObject("Kitchen Waste Bin").transform;
        bin.SetParent(nook, false);
        var binCenter = new Vector3(-7.28f, .40f, 4.13f);
        Shape(bin, "Bin Body", PrimitiveType.Cylinder, binCenter, new Vector3(.68f, .40f, .68f), trim, true);
        Shape(bin, "Bin Lid", PrimitiveType.Cylinder, binCenter + Vector3.up * .40f, new Vector3(.74f, .043f, .74f), iron);
        Cube(bin, "Bin Handle", binCenter + Vector3.up * .48f, new Vector3(.11f, .06f, .26f), brass);
        game.kitchenBinPoint = Point(bin, "Bin Opening", binCenter + new Vector3(.33f, .38f, 0));

        var litter = new GameObject("Paper and Food Scraps").transform;
        litter.SetParent(nook, false);
        var paper = Load("Mushroom Cream");
        var wrapping = Cube(litter, "Crumpled Napkin", new Vector3(-7.2f, .05f, 4.1f), new Vector3(.32f, .08f, .24f), paper);
        wrapping.localRotation = Quaternion.Euler(15, 37, -9);
        Cube(litter, "Paper Fold", new Vector3(-7.28f, .07f, 4.19f), new Vector3(.20f, .07f, .20f), paper).Rotate(9, -35, 14);
        Shape(litter, "Food Scrap", PrimitiveType.Sphere, new Vector3(-6.99f, .052f, 4.08f), new Vector3(.17f, .09f, .13f),
            Colour("Litter Food Scrap", new Color32(213, 114, 47, 255)));
        litter.position = binCenter;
        // 접시를 들거나 식탁으로 옮겨도 모델이 이동 루트의 중심에 놓이도록 맞춘다.
        foreach (Transform scrap in litter)
            scrap.localPosition -= new Vector3(-7.2f, 0f, 4.1f);
        game.litterModel = litter.gameObject;
        game.litterModel.SetActive(false);

        if (game.serviceDay != 4)
        {
            game.gameCamera.transform.position += Vector3.left * .52f;
            game.gameCamera.orthographicSize = 5.9f;
        }
        else
            PointLight(nook, "Wash Room Light", new Vector3(-6.85f, 2.59f, 5.08f), 5.2f, 1.9f);
    }

    private static void AddShelf(HungryGuestsCanvas ui)
    {
        var shelf = new GameObject("Prepared Food Shelf").transform;
        ui.game.foodShelf = BuildShelf(shelf, new Vector3(4.04f, 0, 4.67f), Vector3.back);
        ui.shelfLabel = Status(ui, "Food Shelf Status", 114);
    }

    private static void AddServiceShelves(HungryGuestsCanvas ui, int day)
    {
        int count = day >= 7 ? 2 : 1;
        ui.game.extraFoodShelves = new Transform[count];
        ui.extraShelfLabels = new Text[count];
        BindServiceShelf(ui, 0, new Vector3(-2.18f, 0f, 4.04f), Vector3.forward);
        if (count == 2)
            BindServiceShelf(ui, 1, new Vector3(6.14f, 0f, 6.62f), Vector3.back);
    }

    private static void BindServiceShelf(HungryGuestsCanvas ui, int index, Vector3 center, Vector3 front)
    {
        int number = index + 2;
        string name = "Prepared Food Shelf " + number;
        var existing = GameObject.Find(name);
        if (existing == null)
        {
            var shelf = new GameObject(name).transform;
            shelf.position = center;
            ui.game.extraFoodShelves[index] = BuildShelf(shelf, center, front);
        }
        else
            ui.game.extraFoodShelves[index] = existing.transform.Find("Stored Dish");

        string labelName = "Food Shelf " + number + " Status";
        var panel = ui.hud.Find(labelName);
        ui.extraShelfLabels[index] = panel == null ? Status(ui, labelName, 114) : panel.GetComponentInChildren<Text>(true);
    }

    private static Transform BuildShelf(Transform shelf, Vector3 center, Vector3 front)
    {
        var wood = Load("Wall");
        var brass = Load("Kitchen Brass");
        Cube(shelf, "Shelf Worktop", center + Vector3.up * .95f, new Vector3(1.23f, .12f, .91f), wood, true);
        Cube(shelf, "Lower Shelf", center + Vector3.up * .38f, new Vector3(1.17f, .095f, .85f), wood);
        for (int side = -1; side <= 1; side += 2)
            Cube(shelf, "Shelf Support", center + new Vector3(side * .55f, .48f, 0), new Vector3(.10f, .94f, .82f), Load("Trim"), true);
        Cube(shelf, "Counter Edge", center + Vector3.up * .92f + front * .46f, new Vector3(1.23f, .075f, .05f), brass);
        var handoff = Point(shelf, "Stored Dish", center + Vector3.up * 1.03f + front * .11f);
        handoff.rotation = Quaternion.LookRotation(front);
        return handoff;
    }

    private static void ExpandDiningRoom(HungryGuestsGame game)
    {
        var wing = new GameObject("Day 4 Dining Wing").transform;
        var wood = Load("Wall");
        var trim = Load("Trim");
        var tile = Load("Kitchen Tile");
        var floor = Cube(wing, "Dining Wing Floor", new Vector3(7.09f, -.132f, .03f),
            new Vector3(4.55f, .26f, 6.98f), Load("Floor"), true);
        NavigationStatic(floor.gameObject);
        for (int row = 0; row < 6; row++)
            for (int column = 0; column < 4; column++)
                if ((row + column) % 2 == 0)
                    Cube(wing, "Dining Tile", new Vector3(5.40f + 1.1f * column, .008f, -2.75f + 1.1f * row),
                        new Vector3(1.08f, .012f, 1.08f), tile);
        AddRail(wing, new Vector3(9.31f, .46f, .02f), new Vector3(.17f, .92f, 6.95f), trim, wood);
        AddRail(wing, new Vector3(7.14f, .46f, 3.49f), new Vector3(4.5f, .92f, .17f), trim, wood);
        AddRail(wing, new Vector3(7.14f, .46f, -3.44f), new Vector3(4.5f, .92f, .17f), trim, wood);

        foreach (var boundary in Object.FindObjectsOfType<BoxCollider>())
        {
            var bounds = boundary.bounds;
            if (boundary.transform.parent != wing && boundary.gameObject != game.player.gameObject &&
                Mathf.Abs(bounds.center.x - 4.94f) < .24f && Mathf.Abs(bounds.center.z) < .38f &&
                bounds.size.x < .70f && bounds.size.z > 4 && bounds.size.z < 8)
                boundary.gameObject.SetActive(false);
        }
        AddDiningTable(game, wing, game.tables[1], "Third", new Vector3(4.10f, 0, .82f));
        game.gameCamera.transform.position += new Vector3(1.75f, 0, .27f);
        game.gameCamera.orthographicSize = 6.20f;
    }

    private static void AddDiningTable(HungryGuestsGame game, Transform wing, HungryGuestsGame.Table original,
        string name, Vector3 offset)
    {
        var table = new HungryGuestsGame.Table
        {
            interactionPoint = Clone(wing, original.interactionPoint, name + " Table Service", offset),
            dishPoint = Clone(wing, original.dishPoint, name + " Table Dish", offset),
            guestPoint = Clone(wing, original.guestPoint, name + " Table Approach", offset),
            seatPoint = Clone(wing, original.seatPoint, name + " Table Seat", offset),
            chair = Clone(wing, original.chair, name + " Table Chair", offset),
            intact = Clone(wing, original.intact.transform, name + " Dining Table", offset).gameObject,
            bitten = Clone(wing, original.bitten.transform, name + " Dining Table Bitten", offset).gameObject,
            dirtyDish = Clone(wing, original.dirtyDish.transform, name + " Table Dirty Plate", offset).gameObject
        };
        var originalCollider = GameObject.Find(original.intact.name + " collider");
        if (originalCollider != null)
            NavigationStatic(Clone(wing, originalCollider.transform, table.intact.name + " collider", offset).gameObject);
        System.Array.Resize(ref game.tables, game.tables.Length + 1);
        game.tables[game.tables.Length - 1] = table;
    }

    private static void ExpandKitchen(HungryGuestsCanvas ui)
    {
        var game = ui.game;
        var kitchen = new GameObject("Expanded Kitchen").transform;
        var stone = Load("Kitchen Tile Grain");
        var checker = Load("Kitchen Tile");
        var trim = Load("Trim");
        var dark = Load("Kitchen Iron");
        var brass = Load("Kitchen Brass");
        foreach (string name in new[] { "Back wall", "Wall panel" })
            GameObject.Find(name).transform.position += Vector3.forward * 3.6f;
        Cube(kitchen, "Prep Wing Floor", new Vector3(0f, -.132f, 9.75f), new Vector3(10f, .26f, 3.64f), stone, true);
        for (int row = 0; row < 3; row++)
            for (int column = 0; column < 9; column++)
                if ((row + column) % 2 == 0)
                    Cube(kitchen, "Prep Wing Tile", new Vector3(-4.4f + column * 1.1f, .007f, 8.57f + row * 1.11f),
                        new Vector3(1.08f, .012f, 1.08f), checker);
        foreach (int side in new[] { -1, 1 })
            AddRail(kitchen, new Vector3(side * 4.94f, .56f, 9.77f), new Vector3(.15f, 1.12f, 3.64f), trim, dark);
        PointLight(kitchen, "Prep Wing Lamp", new Vector3(.25f, 3.1f, 9.75f), 7.6f, 2.65f);

        var grill = Point(kitchen, "Mushroom Skewer Grill", Vector3.zero);
        var grillCenter = new Vector3(3.65f, 0f, 9.75f);
        Cube(grill, "Grill Base", grillCenter + Vector3.up * .45f, new Vector3(1.38f, .90f, .72f), trim, true);
        Cube(grill, "Iron Griddle", grillCenter + Vector3.up * .94f, new Vector3(1.43f, .10f, .76f), dark);
        Cube(grill, "Grill Handle", grillCenter + new Vector3(0, .75f, -.40f), new Vector3(.46f, .08f, .13f), brass);
        var ember = GlowMaterial("Skewer Grill Ember", new Color32(230, 101, 57, 255));
        for (int bar = -2; bar <= 2; bar++)
            Cube(grill, "Ember Strip", grillCenter + new Vector3(bar * .2f, .994f, .03f), new Vector3(.045f, .012f, .48f), ember);
        var handoff = new Vector3(3.65f, 1.02f, 9.44f);
        var plate = Point(grill, "Skewer Plate", handoff);
        Shape(plate, "Ceramic Plate", PrimitiveType.Cylinder, handoff, new Vector3(.58f, .033f, .45f), Load("Mushroom Cream"));
        var roast = Colour("Roasted Mushroom", new Color32(167, 99, 55, 255));
        for (int stick = -1; stick <= 1; stick += 2)
        {
            var center = handoff + new Vector3(0f, .055f, stick * .09f);
            Cube(plate, "Bamboo Skewer", center, new Vector3(.48f, .021f, .024f), brass);
            for (int piece = -1; piece <= 1; piece++)
                Shape(plate, "Grilled Mushroom", PrimitiveType.Sphere, center + new Vector3(piece * .104f, .026f, 0f),
                    new Vector3(.10f, .07f, .132f), roast);
        }
        System.Array.Resize(ref game.pickupPoints, 4);
        System.Array.Resize(ref game.dishes, 4);
        System.Array.Resize(ref ui.kitchenLabels, 4);
        game.pickupPoints[3] = Point(grill, "Grill Handoff", handoff);
        game.dishes[3] = plate.gameObject;
        ui.kitchenLabels[3] = Status(ui, "Skewer Grill Status", 125);
        System.Array.Resize(ref game.effects.cookingSounds, 4);
        game.effects.cookingSounds[3] = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/04.Audio/kitchen_oven_recording.wav");
        var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
        Cube(camera.storefront.transform, "Rear Kitchen Roof", new Vector3(0f, 3.01f, 7.51f),
            new Vector3(10.20f, .24f, 8.28f), Load("Title Slate Roof"));
        game.gameCamera.transform.position += Vector3.forward * 1.65f;
        game.gameCamera.orthographicSize = 7.35f;
    }

    private static void AlignSkewerGrill(HungryGuestsGame game)
    {
        var handoff = game.pickupPoints[(int)RestaurantFood.MushroomSkewer - 1];
        var target = new Vector3(4f, handoff.position.y, 8.57f);
        handoff.parent.position += target - handoff.position;
    }

    private static void ExpandGrandDining(HungryGuestsGame game)
    {
        var existing = GameObject.Find("Day 4 Dining Wing").transform;
        foreach (Transform part in existing)
            if (part.name.StartsWith("Dining Wing ") && Mathf.Abs(part.position.x - 9.31f) < .1f)
                part.gameObject.SetActive(false);

        var wing = new GameObject("Grand Dining Wing").transform;
        var trim = Load("Trim");
        var plaster = Load("Dining Plaster");
        var floor = Cube(wing, "Grand Dining Floor", new Vector3(11.49f, -.132f, .03f),
            new Vector3(4.45f, .26f, 6.98f), Load("Dining Oak"), true);
        NavigationStatic(floor.gameObject);
        for (int row = 0; row < 6; row++)
            for (int column = 0; column < 4; column++)
                if ((row + column) % 2 == 0)
                    Cube(wing, "Dining Tile", new Vector3(9.85f + column * 1.09f, .008f, -2.75f + row * 1.1f),
                        new Vector3(1.07f, .012f, 1.08f), Load("Kitchen Tile"));
        AddRail(wing, new Vector3(13.64f, .46f, .03f), new Vector3(.17f, .92f, 6.98f), plaster, trim);
        AddRail(wing, new Vector3(11.50f, .46f, 3.49f), new Vector3(4.36f, .92f, .17f), plaster, trim);
        AddRail(wing, new Vector3(11.50f, .46f, -3.44f), new Vector3(4.36f, .92f, .17f), plaster, trim);
        AddDiningTable(game, wing, game.tables[2], "Fourth", new Vector3(4.24f, 0, -.34f));
        PointLight(wing, "Grand Dining Pendant", new Vector3(11.47f, 2.56f, 1.02f), 6.7f, 2.35f);

        var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
        var facade = camera.storefront.transform;
        var exterior = facade.Find("Dinner Wing Exterior");
        if (exterior != null)
            Clone(facade, exterior, "Grand Wing Exterior", Vector3.right * 4.36f);
        foreach (Transform part in facade)
            if (part.name == "Side Wall" && part.position.x > 0)
                part.position += Vector3.right * 4.36f;
        Cube(facade, "Grand Wing Roof", new Vector3(11.50f, 2.77f, -.045f),
            new Vector3(4.50f, .28f, 7.18f), Load("Title Slate Roof"));
        PointLight(camera.outdoorLighting.transform, "Grand Window Light", new Vector3(11.46f, 1.39f, -4.02f), 3.8f, 1.6f);
        game.gameCamera.transform.position += new Vector3(1.75f, .35f, .18f);
        game.gameCamera.orthographicSize = 8.45f;
    }

    private static void ExpandFinalService(HungryGuestsGame game)
    {
        var lounge = new GameObject("Final Service Lounge").transform;
        var plaster = Load("Dining Plaster");
        var trim = Load("Trim");
        var floor = Cube(lounge, "Lounge Floor", new Vector3(9.30f, -.132f, 5.33f),
            new Vector3(8.75f, .26f, 3.78f), Load("Dining Oak"), true);
        NavigationStatic(floor.gameObject);
        var rug = Load("Kitchen Tile");
        for (int column = 0; column < 8; column++)
            Cube(lounge, "Lounge Border Tile", new Vector3(5.52f + 1.07f * column, .006f, 6.45f),
                new Vector3(.98f, .012f, .76f), rug);
        AddRail(lounge, new Vector3(9.29f, .46f, 7.16f), new Vector3(8.75f, .92f, .17f), plaster, trim);
        AddRail(lounge, new Vector3(13.64f, .46f, 5.33f), new Vector3(.17f, .92f, 3.78f), plaster, trim);

        // 홀과 라운지 사이에 양쪽 통로를 두고, 주방에서도 바로 들어올 수 있게 한다.
        foreach (string name in new[] { "Day 4 Dining Wing", "Grand Dining Wing" })
            foreach (Transform part in GameObject.Find(name).transform)
                if (Mathf.Abs(part.position.z - 3.49f) < .10f &&
                    (part.name == "Dining Wing Wall" || part.name == "Dining Wing Coping"))
                    part.gameObject.SetActive(false);
        AddRail(lounge, new Vector3(9.49f, .37f, 3.49f), new Vector3(2.85f, .74f, .19f), trim, Load("Kitchen Brass"));
        foreach (Transform part in GameObject.Find("Stage 2 Kitchen").transform)
            if (part.name == "Side Wall" && part.position.x > 0)
            {
                part.position = new Vector3(part.position.x, .56f, 7.09f);
                part.localScale = new Vector3(.14f, 1.12f, 1.82f);
            }
        AddDiningTable(game, lounge, game.tables[2], "Fifth", new Vector3(2.75f, 0f, 4.30f));
        PointLight(lounge, "Lounge Pendant", new Vector3(10.15f, 2.53f, 5.52f), 7.5f, 2.38f);

        var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
        HungryGuestsArtDirection.InstallFinalStorefront(camera);
        Cube(camera.storefront.transform, "Lounge Roof", new Vector3(9.30f, 2.98f, 5.33f),
            new Vector3(8.90f, .26f, 3.92f), Load("Title Slate Roof"));
        game.gameCamera.transform.position += Vector3.forward * .85f;
        game.gameCamera.orthographicSize = 9.05f;
    }

    internal static void StyleLateVisitor(RestaurantGuest guest, int index)
    {
        var model = guest.alternativeModel.transform;
        var cap = model.Find("Red Cap");
        var stem = model.Find("Stem");
        var dark = Load("Mushroom Eyes");
        int kind = Mathf.Abs(index) % 3;
        if (kind == 0)
        {
            guest.guestName = "잿불 도깨비";
            cap.GetComponent<Renderer>().sharedMaterial = Colour("Ember Imp Skin", new Color32(206, 115, 78, 255));
            cap.localScale = Vector3.Scale(cap.localScale, new Vector3(.82f, 1.28f, .83f));
            for (int side = -1; side <= 1; side += 2)
                Shape(model, "Charcoal Horn", PrimitiveType.Sphere,
                    cap.position + new Vector3(side * .24f, .23f, 0), new Vector3(.12f, .31f, .12f), dark).Rotate(0, 0, side * -25f);
        }
        else if (kind == 1)
        {
            guest.guestName = "이끼 달팽이";
            stem.GetComponent<Renderer>().sharedMaterial = Colour("Moss Snail Skin", new Color32(121, 167, 113, 255));
            cap.GetComponent<Renderer>().sharedMaterial = Colour("Moss Snail Shell", new Color32(153, 119, 86, 255));
            cap.localScale = Vector3.Scale(cap.localScale, new Vector3(.77f, 1.38f, .70f));
            cap.localPosition += model.InverseTransformVector(Vector3.up * .055f);
            Shape(model, "Moss Shell Ridge", PrimitiveType.Sphere, cap.position + Vector3.up * .19f,
                new Vector3(.39f, .13f, .40f), Load("Salad Leaf"));
        }
        else
        {
            guest.guestName = "등불 유령";
            cap.GetComponent<Renderer>().sharedMaterial = Colour("Lantern Ghost Hood", new Color32(123, 156, 192, 255));
            stem.GetComponent<Renderer>().sharedMaterial = Colour("Lantern Ghost Robe", new Color32(200, 220, 229, 255));
            cap.localScale = Vector3.Scale(cap.localScale, new Vector3(.76f, 1.58f, .72f));
            Shape(model, "Ghost Lantern", PrimitiveType.Sphere, stem.position + new Vector3(.29f, .04f, -.04f),
                new Vector3(.19f, .24f, .19f), Load("Dinner Lamp Glass"));
        }
    }

    private static void AddRail(Transform room, Vector3 center, Vector3 size, Material wall, Material trim)
    {
        var rail = Cube(room, "Dining Wing Wall", center, size, wall, true);
        NavigationStatic(rail.gameObject);
        Cube(room, "Dining Wing Coping", center + Vector3.up * (size.y * .5f), new Vector3(size.x + .05f, .09f, size.z + .05f), trim);
    }

    private static void AddSaladStation(HungryGuestsCanvas ui)
    {
        var game = ui.game;
        var station = new GameObject("Salad Station").transform;
        Cube(station, "Prep Counter", new Vector3(0, .46f, 7.03f), new Vector3(1.78f, .92f, 1.33f), Load("Trim"), true);
        Cube(station, "Chopping Board", new Vector3(0, .98f, 7.06f), new Vector3(1.57f, .09f, 1.17f), Load("Wall"));
        Vector3 handoff = new Vector3(0, 1.05f, 6.56f);
        var plate = Point(station, "Salad Plate", handoff);
        Shape(plate, "Ceramic Plate", PrimitiveType.Cylinder, handoff, new Vector3(.51f, .036f, .51f), Load("Mushroom Cream"));
        var leaf = Colour("Salad Leaf", new Color32(102, 169, 75, 255));
        var tomato = Load("Mushroom Cap");
        for (int index = 0; index < 6; index++)
        {
            float angle = index * Mathf.PI / 3;
            var point = handoff + new Vector3(Mathf.Cos(angle) * .12f, .055f, Mathf.Sin(angle) * .12f);
            var piece = Shape(plate, "Salad Leaf", PrimitiveType.Sphere, point, new Vector3(.21f, .065f, .103f), leaf);
            piece.Rotate(0, index * 60, 0);
            if (index % 2 == 0)
                Shape(plate, "Cherry Tomato", PrimitiveType.Sphere, point + Vector3.up * .038f, new Vector3(.086f, .053f, .08f), tomato);
        }
        System.Array.Resize(ref game.pickupPoints, 3);
        System.Array.Resize(ref game.dishes, 3);
        System.Array.Resize(ref ui.kitchenLabels, 3);
        game.pickupPoints[2] = Point(station, "Prepare Salad", handoff);
        game.dishes[2] = plate.gameObject;
        ui.kitchenLabels[2] = Status(ui, "Salad Station Status", 115);
    }

    private static Text Status(HungryGuestsCanvas ui, string name, int width)
    {
        var status = Layout.Rect(ui.hud, name, Layout.Center, Layout.Center, Vector2.zero, new Vector2(width, 23));
        Layout.Block(status, new Color32(34, 45, 43, 214));
        return Layout.Label(status, "Status", "", 0, 0, width, 23, 13, Layout.Cream, TextAnchor.MiddleCenter);
    }

    private static void SetEveningLighting(HungryGuestsGame game)
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color32(143, 152, 173, 255);
        foreach (var light in Object.FindObjectsOfType<Light>())
            if (light.type == LightType.Directional)
            {
                light.color = new Color32(173, 188, 222, 255);
                light.intensity = .57f;
            }
        var lamp = GlowMaterial("Dinner Lamp Glass", new Color32(255, 210, 139, 255));
        if (GameObject.Find("Dinner Pendant Lighting") == null)
        {
            var pendants = new GameObject("Dinner Pendant Lighting").transform;
            foreach (var position in new[] { new Vector3(-3.6f, 2.3f, 1.8f), new Vector3(1.3f, 2.3f, 1.8f),
                new Vector3(6.8f, 2.3f, 1.8f), new Vector3(0f, 2.8f, 6.35f) })
            {
                Shape(pendants, "Pendant Shade", PrimitiveType.Cylinder, position, new Vector3(.45f, .095f, .45f), Load("Kitchen Brass"));
                Shape(pendants, "Pendant Bulb", PrimitiveType.Sphere, position + Vector3.down * .12f, new Vector3(.28f, .16f, .28f), lamp);
                PointLight(pendants, "Dining Light", position + Vector3.down * .25f, 7.0f, 2.3f);
            }
        }
        foreach (var light in GameObject.Find("Dinner Pendant Lighting").GetComponentsInChildren<Light>())
            light.intensity = 2.3f;
        var camera = game.gameCamera.GetComponent<HungryGuestsCamera>();
        if (camera.outdoorLighting != null)
            Object.DestroyImmediate(camera.outdoorLighting);
        camera.outdoorLighting = new GameObject("Evening Street Lighting");
        var amber = GlowMaterial("Dinner Window Glass", new Color32(255, 182, 103, 255));
        ExpandFacade(camera.storefront.transform, amber);
        foreach (var renderer in camera.storefront.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.name != "Lit Window" && renderer.name != "Door Window")
                continue;
            renderer.sharedMaterial = amber;
            if (renderer.name == "Lit Window")
                PointLight(camera.outdoorLighting.transform, "Window Light Spill", renderer.transform.position + Vector3.back * .45f, 3.5f, 1.5f);
        }
        foreach (var renderer in camera.outdoorRenderers)
        {
            if (renderer == null || renderer.name != "Lantern Glass")
                continue;
            renderer.sharedMaterial = lamp;
            PointLight(camera.outdoorLighting.transform, "Street Light Spill", renderer.transform.position + Vector3.up * .1f, 4, 1.9f);
        }
    }

    private static void ExpandFacade(Transform facade, Material glass)
    {
        if (facade.Find("Dinner Wing Exterior") != null)
            return;
        var wing = Point(facade, "Dinner Wing Exterior", Vector3.zero);
        var wood = Load("Wall");
        var trim = Load("Trim");
        foreach (Transform part in facade)
            if (part.name == "Side Wall" && part.position.x > 0f)
                part.position += Vector3.right * 4.37f;
        Cube(wing, "Wing Front", new Vector3(7.12f, 1.34f, -3.40f), new Vector3(4.41f, 2.68f, .24f), wood);
        Cube(wing, "Wing Roof", new Vector3(7.25f, 2.78f, -.04f), new Vector3(4.62f, .3f, 7.17f), Load("Floor"));
        Cube(wing, "Wing Fascia", new Vector3(7.32f, 2.62f, -3.64f), new Vector3(4.30f, .25f, .29f), trim);
        Cube(wing, "Window Frame", new Vector3(7.1f, 1.39f, -3.56f), new Vector3(2.39f, 1.36f, .085f), trim);
        Cube(wing, "Lit Window", new Vector3(7.1f, 1.39f, -3.61f), new Vector3(2.18f, 1.16f, .04f), glass);
        Cube(wing, "Window Mullion", new Vector3(7.1f, 1.39f, -3.64f), new Vector3(.075f, 1.18f, .025f), trim);
        Cube(wing, "Window Sill", new Vector3(7.1f, .75f, -3.64f), new Vector3(2.52f, .12f, .17f), trim);
    }

    internal static void CheckNavigation(HungryGuestsGame game)
    {
        // 새 식탁이 기존 식당의 NavMesh에 합류했는지 두 번째 식탁에서 출발해 확인한다.
        var route = new NavMeshPath();
        for (int table = 2; table < game.tables.Length; table++)
        {
            if (!NavMesh.CalculatePath(game.tables[1].guestPoint.position, game.tables[table].guestPoint.position, NavMesh.AllAreas, route) ||
                route.status != NavMeshPathStatus.PathComplete)
                throw new System.IO.IOException("Day " + game.serviceDay + " guest route cannot reach table " + (table + 1) + ".");
        }
        Debug.Log("Day " + game.serviceDay + " guest routes reach all " + game.tables.Length + " tables.");
    }

    private static void PointLight(Transform parent, string name, Vector3 position, float range, float intensity)
    {
        var light = Point(parent, name, position).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color32(255, 215, 159, 255);
        light.range = range;
        light.intensity = intensity;
    }

    private static Transform Clone(Transform parent, Transform source, string name, Vector3 offset)
    {
        var copy = Object.Instantiate(source.gameObject).transform;
        copy.SetParent(parent, true);
        copy.name = name;
        copy.position = source.position + offset;
        return copy;
    }

    private static Transform Point(Transform parent, string name, Vector3 position)
    {
        var point = new GameObject(name).transform;
        point.SetParent(parent, true);
        point.position = position;
        return point;
    }

    private static void NavigationStatic(GameObject item)
    {
        GameObjectUtility.SetStaticEditorFlags(item, GameObjectUtility.GetStaticEditorFlags(item) | StaticEditorFlags.NavigationStatic);
    }

    private static Transform Cube(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool solid = false)
    {
        return Shape(parent, name, PrimitiveType.Cube, position, scale, material, solid);
    }

    private static Transform Shape(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, bool solid = false)
    {
        var item = GameObject.CreatePrimitive(type);
        item.name = name;
        item.transform.position = position;
        item.transform.localScale = scale;
        item.transform.SetParent(parent, true);
        item.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid)
            Object.DestroyImmediate(item.GetComponent<Collider>());
        return item.transform;
    }

    private static Material Load(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Material>(Art + name + ".mat");
    }

    private static Material Colour(string name, Color color)
    {
        var material = Load(name);
        if (material != null)
            return material;
        material = new Material(Shader.Find("Standard"));
        material.color = color;
        AssetDatabase.CreateAsset(material, Art + name + ".mat");
        return material;
    }

    private static Material GlowMaterial(string name, Color color)
    {
        var material = Colour(name, color);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * 1.13f);
        EditorUtility.SetDirty(material);
        return material;
    }
}
