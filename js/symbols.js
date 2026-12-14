/**
 * Symbol catalog.
 * `weight` is the relative chance a reel stops on that symbol.
 * Reels are drawn independently, then the reels animate to those results.
 * Payouts are multipliers of the current bet for three on the center payline.
 */
const SYMBOLS = [
  {
    id: "seven",
    name: "Seven",
    src: "Assets/Resources/Art/slot-symbol1.png",
    weight: 8,
    threePayout: 50,
    jackpot: true,
    freeSpins: 0,
    lineTitle: "JACKPOT",
  },
  {
    id: "bar",
    name: "Bar",
    src: "Assets/Resources/Art/slot-symbol4.png",
    weight: 16,
    threePayout: 20,
    jackpot: false,
    freeSpins: 0,
    lineTitle: "THREE BARS",
  },
  {
    id: "bell",
    name: "Bell",
    src: "Assets/Resources/Art/slot-symbol3.png",
    weight: 24,
    threePayout: 10,
    jackpot: false,
    freeSpins: 1,
    lineTitle: "THREE BELLS",
  },
  {
    id: "cherry",
    name: "Cherry",
    src: "Assets/Resources/Art/slot-symbol2.png",
    weight: 34,
    threePayout: 5,
    jackpot: false,
    freeSpins: 0,
    lineTitle: "THREE CHERRIES",
  },
];
