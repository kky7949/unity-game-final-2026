using System.Collections.Generic;

public enum RestaurantLitterKind { None, Scraps, Shards }

/// <summary>바닥의 쓰레기와 손에 든 쓰레기, 통에 모인 양을 기록한다.</summary>
public sealed class RestaurantWaste
{
    public const int BagCapacity = 3;
    private const int CrowdedFloorCount = 3;
    private const float StaleLitterSeconds = 18f;
    private const float DirtyFloorPatienceMultiplier = 1.25f;

    private struct Piece
    {
        public RestaurantLitterKind Kind;
        public float DroppedAt;
    }

    private readonly List<Piece> pieces = new List<Piece>();
    private float clock;
    public int FloorCount { get; private set; }
    public int BinFill { get; private set; }
    public int BagsReady { get; private set; }
    public RestaurantLitterKind HeldLitter { get; private set; }
    public bool HoldingBag { get; private set; }
    public bool HasAppeared { get { return pieces.Count > 0; } }
    // 정리 기능이 있는 날은 쓰레기가 한 번 이상 나온 뒤 바닥과 봉투를 정리해야 마감할 수 있다.
    public bool Pending { get { return !HasAppeared || FloorCount > 0 || HeldLitter != RestaurantLitterKind.None || BagsReady > 0 || HoldingBag; } }

    public float PatienceMultiplier
    {
        get
        {
            // 바닥에 많이 쌓이거나 한 조각이라도 오래 남으면 손님 인내심이 더 빨리 줄어든다.
            if (FloorCount >= CrowdedFloorCount)
                return DirtyFloorPatienceMultiplier;
            foreach (var piece in pieces)
                if (piece.Kind != RestaurantLitterKind.None && clock - piece.DroppedAt >= StaleLitterSeconds)
                    return DirtyFloorPatienceMultiplier;
            return 1f;
        }
    }

    internal void Reset()
    {
        pieces.Clear();
        clock = 0f;
        FloorCount = BinFill = BagsReady = 0;
        HeldLitter = RestaurantLitterKind.None;
        HoldingBag = false;
    }

    internal void Advance(float seconds) { clock += seconds; }

    internal int Add(RestaurantLitterKind kind)
    {
        if (kind == RestaurantLitterKind.None)
            return -1;
        pieces.Add(new Piece { Kind = kind, DroppedAt = clock });
        FloorCount++;
        return pieces.Count - 1;
    }

    public bool OnFloor(int slot)
    {
        return slot >= 0 && slot < pieces.Count && pieces[slot].Kind != RestaurantLitterKind.None;
    }

    internal bool TryPickUp(int slot)
    {
        if (!OnFloor(slot))
            return false;
        HeldLitter = pieces[slot].Kind;
        // 씬의 표시 목록과 슬롯 번호가 어긋나지 않도록 주운 자리만 비운다.
        pieces[slot] = new Piece();
        FloorCount--;
        return true;
    }

    internal bool TryFillBin()
    {
        if (HeldLitter == RestaurantLitterKind.None)
            return false;
        HeldLitter = RestaurantLitterKind.None;
        BinFill++;
        if (BinFill == BagCapacity)
        {
            // 정해진 양이 차면 들고 나갈 봉투 하나로 만들고 통을 비운다.
            BagsReady++;
            BinFill = 0;
        }
        return true;
    }

    internal bool TryTakeBag()
    {
        if (BagsReady == 0)
            return false;
        BagsReady--;
        HoldingBag = true;
        return true;
    }

    internal bool TryEmptyOutside()
    {
        if (!HoldingBag)
            return false;
        HoldingBag = false;
        return true;
    }
}
