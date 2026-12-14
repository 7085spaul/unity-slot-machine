/**
 * Center-payline rules.
 * Each reel shows three symbols; only the middle row is the played line.
 * A win is three matching symbols on that line.
 * Bonus pays: a cherry pair, and one free spin on three bells.
 */
class PayoutTable {
  /**
   * @param {Array<{id: string, name: string, threePayout: number, jackpot: boolean, freeSpins: number}>} line
   * @param {number} bet
   */
  evaluate(line, bet) {
    const ids = line.map((symbol) => symbol.id);
    const allMatch = ids.every((id) => id === ids[0]);

    if (allMatch) {
      const symbol = line[0];
      return {
        amount: symbol.threePayout * bet,
        title: symbol.lineTitle,
        detail: `${symbol.threePayout} × ${bet}`,
        jackpot: symbol.jackpot,
        freeSpins: symbol.freeSpins,
        kind: "three",
      };
    }

    const cherryCount = ids.filter((id) => id === "cherry").length;
    if (cherryCount === 2) {
      return {
        amount: bet * 2,
        title: "CHERRY PAIR",
        detail: `2 × ${bet}`,
        jackpot: false,
        freeSpins: 0,
        kind: "pair",
      };
    }

    return {
      amount: 0,
      title: "NO WIN",
      detail: "",
      jackpot: false,
      freeSpins: 0,
      kind: "none",
    };
  }
}
