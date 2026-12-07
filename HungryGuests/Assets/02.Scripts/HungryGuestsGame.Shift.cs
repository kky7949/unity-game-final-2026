using System;
using UnityEngine;

public sealed partial class HungryGuestsGame
{
    public Transform dishwasherPoint;
    public Transform kitchenBinPoint;
    public GameObject litterModel;
    [Range(0f, 1f)] public float litterChance = .30f;

    private bool prepHintShown;
    private bool[] departureChecked;
    private float[] plateChewUntil;
    private float[] changeOrderAt;
    private float[] changedOrderUntil;

    private void InitializeKitchenShift()
    {
        departureChecked = new bool[guests.Length];
        plateChewUntil = new float[guests.Length];
        changeOrderAt = new float[guests.Length];
        changedOrderUntil = new float[guests.Length];
        InitializeWaste();
    }

    private void ResetKitchenShift()
    {
        prepHintShown = false;
        Array.Clear(departureChecked, 0, departureChecked.Length);
        Array.Clear(plateChewUntil, 0, plateChewUntil.Length);
        Array.Clear(changeOrderAt, 0, changeOrderAt.Length);
        Array.Clear(changedOrderUntil, 0, changedOrderUntil.Length);
        ResetWaste();
    }

    private void DropGuestLitter(int guest, int table)
    {
        if (departureChecked[guest])
            return;
        departureChecked[guest] = true;
        // 영업 중 쓰레기가 한 번도 나오지 않았다면 마감 때 생성 확률을 건너뛴다.
        bool ensureOne = round.State == RestaurantRoundState.Closing && !round.LitterAppeared;
        if ((ensureOne || UnityEngine.Random.value < litterChance) && SpawnLitter(table, RestaurantLitterKind.Scraps))
            ShowNotice("손님이 바닥에 쓰레기를 남겼어요", 2f);
    }

    private void WaitForCoursePlate(int table, int guest)
    {
        if (!round.TryBreakCoursePlate(table, .10f * PerkLevel(RestaurantPerk.SecondHelping)))
        {
            guestNotes[guest] = "빈 접시부터 치워 주세요";
            return;
        }
        // 중간 접시만 깨진다. 식탁과 아직 받지 않은 요리는 그대로 남는다.
        SpawnLitter(table, RestaurantLitterKind.Shards);
        guests[guest].BiteTable();
        plateChewUntil[guest] = Time.time + .85f;
        guestNotes[guest] = "와작! · 접시 한입";
        effects.BreakPlate(tables[table].dishPoint.position);
        ShowNotice("접시를 깨먹었어요. 조각이 바닥에 떨어졌어요.", 2.8f);
    }

    private bool WaitForPlateChew(int guest)
    {
        if (plateChewUntil[guest] <= 0f)
            return false;
        if (Time.time < plateChewUntil[guest])
            return true;
        plateChewUntil[guest] = 0f;
        guests[guest].ReturnToIdle();
        return false;
    }

    private void ScheduleOrderChange(int guest)
    {
        // 첫 손님이 새 메뉴를 보여주므로 주문 변경은 두 번째 손님부터 시작한다.
        if (Day >= 4 && !departureChecked[guest] &&
            (guest == 1 || guest > 1 && UnityEngine.Random.value < .28f))
            changeOrderAt[guest] = Time.time + UnityEngine.Random.Range(3.3f, 4.8f);
    }

    private void UpdateOrderChange(int guest, int table)
    {
        if (changeOrderAt[guest] <= 0f || Time.time < changeOrderAt[guest])
            return;
        changeOrderAt[guest] = 0f;
        // 주문의 한 요리를 바꾼다. 이미 음식을 놓았으면 영업 규칙에서 변경을 막는다.
        var first = round.FirstOrderAt(table);
        var second = round.SecondOrderAt(table);
        int direction = UnityEngine.Random.value < .5f ? 1 : 2;
        var replacement = (RestaurantFood)(1 + ((int)first - 1 + direction) % pickupPoints.Length);
        if (replacement == second)
            replacement = (RestaurantFood)(1 + ((int)first - 1 + (3 - direction)) % pickupPoints.Length);
        if (!round.TryChangeOrder(table, replacement))
            return;
        pendingFirst[guest] = replacement;
        changedOrderUntil[guest] = Time.time + 3f;
        ShowNotice(FoodName(first) + " → " + FoodName(replacement) + " 주문 변경", 2.7f);
    }
}
