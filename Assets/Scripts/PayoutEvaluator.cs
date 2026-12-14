using System.Collections.Generic;

/// <summary>
/// Evaluates only the center payline. Each reel displays three symbols,
/// while the middle row is the played line.
/// </summary>
public static class PayoutEvaluator
{
    public static SlotSpinOutcome Evaluate(IReadOnlyList<SlotSymbol> payline, int bet)
    {
        if (payline == null || payline.Count != 3 || bet <= 0)
        {
            return SlotSpinOutcome.NoWin();
        }

        var first = payline[0];
        if (first != null && first == payline[1] && first == payline[2])
        {
            return new SlotSpinOutcome(
                SlotWinKind.ThreeOfAKind,
                first.ThreeOfAKindMultiplier * bet,
                first.WinTitle,
                first.IsJackpot,
                first.FreeSpinsAwarded);
        }

        int cherryCount = 0;
        foreach (var symbol in payline)
        {
            if (symbol == SlotSymbolCatalog.Cherry)
            {
                cherryCount++;
            }
        }

        if (cherryCount == 2)
        {
            return new SlotSpinOutcome(
                SlotWinKind.CherryPair,
                bet * 2,
                "CHERRY PAIR",
                false,
                0);
        }

        return SlotSpinOutcome.NoWin();
    }
}
