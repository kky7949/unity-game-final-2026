using System;

/// <summary>메뉴별 완료 단계와 현재 누르고 있는 조리 작업 하나를 기록한다.</summary>
public sealed class RestaurantKitchen
{
    private bool[] prepared = new bool[(int)RestaurantFood.MushroomSkewer];
    private int[] nextSteps = new int[(int)RestaurantFood.MushroomSkewer];
    private int activeStation = -1;
    private int activeStep;
    private int day;
    private float elapsed;

    public bool IsReady(int station) { return prepared[station]; }
    public void PutBack(int station) { prepared[station] = true; }
    public void Take(int station) { prepared[station] = false; }

    // 단계 번호는 0부터 시작한다. 마지막 번호가 2이면 작업은 세 번이다.
    public int FinalStep { get { return day >= 6 ? 2 : day >= 3 ? 1 : 0; } }
    public int NextStep(int station) { return nextSteps[station]; }

    public void Configure(int serviceDay, int stationCount)
    {
        day = serviceDay;
        if (prepared.Length != stationCount)
        {
            prepared = new bool[stationCount];
            nextSteps = new int[stationCount];
        }
        Reset();
    }

    public void Reset()
    {
        Array.Clear(prepared, 0, prepared.Length);
        Array.Clear(nextSteps, 0, nextSteps.Length);
        Cancel();
    }

    public float ProgressAt(int station)
    {
        return activeStation == station && activeStation >= 0 ? elapsed / Duration(station, activeStep) : 0f;
    }

    public bool Hold(int station, bool pressed, bool held, float seconds)
    {
        return HoldStep(station, FinalStep, pressed, held, seconds);
    }

    public bool CanHoldStep(int station, int step)
    {
        return station >= 0 && station < prepared.Length && !prepared[station] && nextSteps[station] == step;
    }

    public bool HoldStep(int station, int step, bool pressed, bool held, float seconds)
    {
        if (!held || !CanHoldStep(station, step))
        {
            Cancel();
            return false;
        }
        if (activeStation != station || activeStep != step)
        {
            Cancel();
            // 키를 누른 채 다른 작업대로 이동한 경우에는 새 입력부터 기다린다.
            if (!pressed)
                return false;
            activeStation = station;
            activeStep = step;
        }
        elapsed += Math.Max(0f, seconds);
        if (elapsed < Duration(station, step))
            return false;
        if (step == FinalStep)
        {
            // 조리 완료 상태는 플레이어가 음식을 가져갈 때까지 작업대를 점유한다.
            prepared[station] = true;
            nextSteps[station] = 0;
        }
        else
            nextSteps[station]++;
        Cancel();
        return true;
    }

    private float Duration(int station, int step)
    {
        if (step < FinalStep)
            return step == 0 ? 1.25f : .90f;
        if (FinalStep == 0)
            return station == 0 ? 2f : station == 1 ? 2.8f : 2.35f;
        switch (station)
        {
            case 0: return 1.70f;
            case 1: return 2.05f;
            case 2: return 1.15f;
            default: return 1.80f;
        }
    }

    private void Cancel()
    {
        activeStation = -1;
        elapsed = 0f;
    }
}
