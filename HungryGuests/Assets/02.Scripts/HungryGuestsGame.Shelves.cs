using UnityEngine;

public sealed partial class HungryGuestsGame
{
    // 첫 선반은 기존 씬과 조작 번호를 유지한다. 추가 선반은 쓰레기 및 조리대 번호와 겹치지 않는다.
    private const int FirstExtraShelfStation = 1 << 15;
    public Transform[] extraFoodShelves;

    internal int ShelfCount
    {
        get { return foodShelf == null ? 0 : 1 + (extraFoodShelves == null ? 0 : extraFoodShelves.Length); }
    }

    internal Transform ShelfPoint(int shelf) { return shelf == 0 ? foodShelf : extraFoodShelves[shelf - 1]; }

    private int ShelfIndexForStation(int station)
    {
        int count = ShelfCount;
        if (count == 0)
            return -1;
        if (station == ShelfStation)
            return 0;
        int extra = station - FirstExtraShelfStation;
        return extra >= 0 && extra < count - 1 ? extra + 1 : -1;
    }

    private void CheckShelfStations(ref int result, ref float nearest)
    {
        if (!round.CanPrepFood || round.HoldingCleanupItem)
            return;
        for (int shelf = 0; shelf < ShelfCount; shelf++)
        {
            var point = ShelfPoint(shelf);
            bool handsHaveFood = round.Held != RestaurantFood.None;
            bool shelfHasFood = round.StoredAt(shelf) != RestaurantFood.None;
            // 음식을 옮길 때 손과 선반 중 한쪽은 비어 있어야 한다.
            if (point != null && handsHaveFood != shelfHasFood)
                CheckStation(point, shelf == 0 ? ShelfStation : FirstExtraShelfStation + shelf - 1, ref result, ref nearest);
        }
    }
}
