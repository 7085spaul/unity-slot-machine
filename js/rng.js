/**
 * Fair reel draws.
 * Each call uses a fresh 32-bit value from the Web Crypto generator,
 * so results are not tied to the animation frame or a seeded Math.random sequence.
 */
class SlotRng {
  /** Uniform float in [0, 1). */
  nextUnit() {
    const buffer = new Uint32Array(1);
    crypto.getRandomValues(buffer);
    return buffer[0] / 4294967296;
  }

  /**
   * @param {{ weight: number }[]} entries
   * @returns the chosen entry. Weights are relative, not required to sum to 1.
   */
  pickWeighted(entries) {
    const total = entries.reduce((sum, entry) => sum + entry.weight, 0);
    let roll = this.nextUnit() * total;
    for (const entry of entries) {
      roll -= entry.weight;
      if (roll < 0) return entry;
    }
    return entries[entries.length - 1];
  }

  /** Fair coin for the double-or-nothing bonus. */
  chance(probability) {
    return this.nextUnit() < probability;
  }
}
