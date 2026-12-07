using UnityEngine;

public sealed partial class HungryGuestsGame
{
    public Transform[] ingredientPoints;
    public Transform[] recipeFinishingPoints;

    // 준비·마무리 작업대 번호는 집기, 식탁, 선반, 쓰레기 번호와 구간을 나눠 둔다.
    private const int FirstRecipePrepStation = 1 << 16;

    internal float CookingProgress
    {
        get
        {
            int recipe;
            int step;
            return hasKitchen && round.CanPrepFood && TryGetCookingStep(nearby, out recipe, out step) && kitchen.CanHoldStep(recipe, step)
                ? kitchen.ProgressAt(recipe) : 0f;
        }
    }

    private bool UpdateCooking(bool pressed, bool held, float seconds)
    {
        int recipe = -1;
        int step = -1;
        bool atRecipe = round.CanPrepFood && !sceneCamera.IsOutside && round.HasFreeHands &&
            TryGetCookingStep(nearby, out recipe, out step);
        bool cooking = atRecipe && kitchen.CanHoldStep(recipe, step);
        bool canPickUp = atRecipe && !IsRecipePrepStation(nearby) && kitchen.IsReady(recipe);
        float speed = 1f + .20f * PerkLevel(RestaurantPerk.FastCooking);
        if (kitchen.HoldStep(cooking ? recipe : -1, step, pressed, held, seconds * speed))
        {
            bool finished = kitchen.IsReady(recipe);
            sound.PlayOneShot(serveSound, finished ? .75f : .55f);
            if (!finished)
                ShowNotice(RecipeName(recipe) + " · 다음은 " + RecipeAction(recipe, kitchen.NextStep(recipe)), 1.8f);
        }
        effects.PlayCooking(cooking && kitchen.ProgressAt(recipe) > 0f ? CookingSound(recipe, step) : -1);

        // 완성된 음식은 조리 코드에서 처리하지 않고 일반 상호작용에서 집는다.
        if (!atRecipe || canPickUp)
            return false;
        if (!cooking && pressed && !kitchen.IsReady(recipe))
        {
            int nextStep = kitchen.NextStep(recipe);
            string prompt = step < nextStep ? "다음은 " : "먼저 ";
            ShowNotice(RecipeName(recipe) + " · " + prompt + RecipeAction(recipe, nextStep), 1.8f);
        }
        return true;
    }

    internal string InteractionCaption(string verb)
    {
        if (!hasKitchen || sceneCamera.IsOutside || !round.CanPrepFood)
            return verb;
        int shelf = ShelfIndexForStation(nearby);
        if (shelf >= 0)
        {
            var food = round.StoredAt(shelf);
            return "선반 · " + FoodName(food == RestaurantFood.None ? round.Held : food) + " " + verb;
        }

        int recipe;
        int step;
        if (!TryGetCookingStep(nearby, out recipe, out step))
            return verb;
        if (verb == "순서")
        {
            int next = kitchen.NextStep(recipe);
            return RecipeName(recipe) + " · " + (step < next ? "다음 " : "먼저 ") + RecipeAction(recipe, next);
        }
        if (verb == "반납")
            return FoodName(round.Held) + " · 반납";
        string action = round.HasFreeHands && kitchen.CanHoldStep(recipe, step) ? verb + " (길게)" : verb;
        return RecipeName(recipe) + " · " + action;
    }

    private static string RecipeName(int recipe) { return FoodName((RestaurantFood)(recipe + 1)); }

    private string RecipeAction(int recipe, int step)
    {
        var food = (RestaurantFood)(recipe + 1);
        if (step == kitchen.FinalStep)
        {
            switch (food)
            {
                case RestaurantFood.Bread: return "굽기";
                case RestaurantFood.Soup: return "끓이기";
                case RestaurantFood.Salad: return kitchen.FinalStep == 0 ? "손질" : "담기";
                default: return "굽기";
            }
        }
        if (step == 1)
        {
            switch (food)
            {
                case RestaurantFood.Bread: return "성형";
                case RestaurantFood.Soup: return "간하기";
                case RestaurantFood.Salad: return "썰기";
                default: return "꿰기";
            }
        }
        switch (food)
        {
            case RestaurantFood.Bread: return "반죽";
            case RestaurantFood.Soup: return "육수";
            case RestaurantFood.Salad: return Day >= 6 ? "씻기" : "썰기";
            default: return "손질";
        }
    }

    private int CookingSound(int recipe, int step)
    {
        var food = (RestaurantFood)(recipe + 1);
        if (step == kitchen.FinalStep)
        {
            switch (food)
            {
                case RestaurantFood.Bread: return (int)CookingFoley.Oven;
                case RestaurantFood.Soup: return (int)CookingFoley.Boil;
                case RestaurantFood.Salad: return kitchen.FinalStep == 0 ? (int)CookingFoley.Chop : (int)CookingFoley.PlateSalad;
                default: return (int)CookingFoley.Grill;
            }
        }
        if (step == 0)
        {
            switch (food)
            {
                case RestaurantFood.Bread: return (int)CookingFoley.Knead;
                case RestaurantFood.Soup: return (int)CookingFoley.PourStock;
                case RestaurantFood.Salad: return Day >= 6 ? (int)CookingFoley.Rinse : (int)CookingFoley.Chop;
                default: return (int)CookingFoley.Chop;
            }
        }
        switch (food)
        {
            case RestaurantFood.Bread: return (int)CookingFoley.ShapeDough;
            case RestaurantFood.Soup: return (int)CookingFoley.Season;
            case RestaurantFood.Salad: return (int)CookingFoley.Chop;
            default: return (int)CookingFoley.ThreadSkewer;
        }
    }

    private void CheckRecipeStations(ref int nearestStation, ref float nearest)
    {
        if (!hasKitchen || !round.CanPrepFood || !round.HasFreeHands)
            return;
        for (int step = 0; step < kitchen.FinalStep; step++)
            for (int recipe = 0; recipe < pickupPoints.Length; recipe++)
            {
                Transform point = RecipePrepPoint(recipe, step);
                if (point != null && !kitchen.IsReady(recipe))
                    CheckStation(point, FirstRecipePrepStation + step * pickupPoints.Length + recipe, ref nearestStation, ref nearest);
            }
    }

    private Transform RecipePrepPoint(int recipe, int step)
    {
        Transform[] points = step == 0 ? ingredientPoints : recipeFinishingPoints;
        return points != null && recipe < points.Length ? points[recipe] : null;
    }

    private bool IsRecipePrepStation(int station)
    {
        return station >= FirstRecipePrepStation && station - FirstRecipePrepStation < kitchen.FinalStep * pickupPoints.Length;
    }

    private bool TryGetCookingStep(int station, out int recipe, out int step)
    {
        if (IsRecipePrepStation(station))
        {
            int index = station - FirstRecipePrepStation;
            recipe = index % pickupPoints.Length;
            step = index / pickupPoints.Length;
            return true;
        }
        recipe = station;
        step = kitchen.FinalStep;
        if (station < 0 || station >= pickupPoints.Length)
            return false;

        // 예전 씬에 준비 오브젝트가 없으면 같은 조리대에서 해당 단계를 진행할 수 있다.
        int nextStep = kitchen.NextStep(recipe);
        if (nextStep < step && RecipePrepPoint(recipe, nextStep) == null)
            step = nextStep;
        return true;
    }

    private string CookingHint(int recipe, int step)
    {
        return kitchen.CanHoldStep(recipe, step) ? RecipeAction(recipe, step) : "순서";
    }

    private bool RecipePrepHint(out Vector3 target, out string label)
    {
        int recipe;
        int step;
        TryGetCookingStep(nearby, out recipe, out step);
        Transform point = RecipePrepPoint(recipe, step);
        target = point == null ? Vector3.zero : point.position;
        label = CookingHint(recipe, step);
        return point != null && round.HasFreeHands && !kitchen.IsReady(recipe);
    }
}
