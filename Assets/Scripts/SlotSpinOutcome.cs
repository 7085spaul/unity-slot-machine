public enum SlotWinKind
{
    None,
    ThreeOfAKind,
    CherryPair,
}

/// <summary>
/// Immutable result produced by the paytable evaluator.
/// </summary>
public readonly struct SlotSpinOutcome
{
    public SlotWinKind Kind { get; }
    public int Payout { get; }
    public string Title { get; }
    public bool IsJackpot { get; }
    public int FreeSpinsAwarded { get; }
    public bool IsWin => Payout > 0;

    public SlotSpinOutcome(
        SlotWinKind kind,
        int payout,
        string title,
        bool isJackpot,
        int freeSpinsAwarded)
    {
        Kind = kind;
        Payout = payout;
        Title = title;
        IsJackpot = isJackpot;
        FreeSpinsAwarded = freeSpinsAwarded;
    }

    public static SlotSpinOutcome NoWin()
    {
        return new SlotSpinOutcome(SlotWinKind.None, 0, "NO WIN", false, 0);
    }
}
