using System;
using System.Collections.Generic;

/// <summary>
/// Immutable definition for one reel symbol.
/// Weight is relative, so it does not need to sum to 100 with the other symbols.
/// </summary>
public sealed class SlotSymbol
{
    public string Id { get; }
    public string DisplayName { get; }
    public string ArtFileName { get; }
    public int Weight { get; }
    public int ThreeOfAKindMultiplier { get; }
    public int FreeSpinsAwarded { get; }
    public bool IsJackpot { get; }
    public string WinTitle { get; }

    public SlotSymbol(
        string id,
        string displayName,
        string artFileName,
        int weight,
        int threeOfAKindMultiplier,
        int freeSpinsAwarded,
        bool isJackpot,
        string winTitle)
    {
        Id = id;
        DisplayName = displayName;
        ArtFileName = artFileName;
        Weight = weight;
        ThreeOfAKindMultiplier = threeOfAKindMultiplier;
        FreeSpinsAwarded = freeSpinsAwarded;
        IsJackpot = isJackpot;
        WinTitle = winTitle;
    }
}

/// <summary>
/// Central symbol catalog keeps paytable data and art names in one place.
/// </summary>
public static class SlotSymbolCatalog
{
    public static readonly SlotSymbol Seven = new SlotSymbol(
        "seven", "Seven", "slot-symbol1.png", 8, 50, 0, true, "JACKPOT");

    public static readonly SlotSymbol Bar = new SlotSymbol(
        "bar", "Bar", "slot-symbol4.png", 16, 20, 0, false, "THREE BARS");

    public static readonly SlotSymbol Bell = new SlotSymbol(
        "bell", "Bell", "slot-symbol3.png", 24, 10, 1, false, "THREE BELLS");

    public static readonly SlotSymbol Cherry = new SlotSymbol(
        "cherry", "Cherry", "slot-symbol2.png", 34, 5, 0, false, "THREE CHERRIES");

    public static readonly IReadOnlyList<SlotSymbol> All = new[]
    {
        Seven,
        Bar,
        Bell,
        Cherry,
    };
}
