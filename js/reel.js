/**
 * One vertical reel.
 * The window shows three symbols. Index 1 of the resting strip is the payline.
 * The stop is chosen first; the strip is then built so the animation lands on it.
 */
class Reel {
  constructor(root, rng) {
    this.root = root;
    this.rng = rng;
    this.strip = document.createElement("div");
    this.strip.className = "strip";
    this.root.appendChild(this.strip);
    this.visible = [SYMBOLS[3], SYMBOLS[2], SYMBOLS[1]];
    this.current = this.visible[1];
    this.spinning = false;
    this.reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  }

  randomSymbol() {
    return this.rng.pickWeighted(SYMBOLS);
  }

  /** Draw the current three symbols, centered, with no motion. */
  showResting() {
    const cellH = this.cellHeight();
    if (cellH <= 0) return;
    this.render([this.visible[0], this.visible[1], this.visible[2]], cellH);
    this.strip.style.transform = "translateY(0px)";
    this.strip.style.filter = "none";
  }

  cellHeight() {
    return this.root.getBoundingClientRect().height / 3;
  }

  render(symbols, cellH) {
    this.strip.replaceChildren();
    for (const symbol of symbols) {
      const cell = document.createElement("div");
      cell.className = "cell";
      cell.style.height = `${cellH}px`;
      const img = document.createElement("img");
      img.src = symbol.src;
      img.alt = symbol.name;
      img.draggable = false;
      cell.appendChild(img);
      this.strip.appendChild(cell);
    }
  }

  /**
   * Spin and stop with `target` on the center payline.
   * The first three cells stay the symbols already on screen, so the reel
   * does not jump when the new strip is attached.
   */
  spinTo(target, duration, onCross, easeFn) {
    const cellH = this.cellHeight();
    const loops = this.reducedMotion ? 2 : 8;
    const landing = 1 + loops * SYMBOLS.length;
    const strip = new Array(landing + 2);

    strip[0] = this.visible[0];
    strip[1] = this.visible[1];
    strip[2] = this.visible[2];
    for (let i = 3; i < strip.length; i += 1) {
      strip[i] = this.randomSymbol();
    }

    const above = this.randomSymbol();
    const below = this.randomSymbol();
    strip[landing - 1] = above;
    strip[landing] = target;
    strip[landing + 1] = below;

    this.render(strip, cellH);
    this.strip.style.transform = "translateY(0px)";
    this.spinning = true;

    // Distance that puts `landing` in the middle row (row index 1).
    const distance = (landing - 1) * cellH;
    const ease = this.reducedMotion ? (t) => t : (easeFn || reelEase);

    return this.animate(distance, duration, cellH, ease, onCross).then(() => {
      this.visible = [above, target, below];
      this.current = target;
      this.spinning = false;
      this.strip.style.filter = "none";
      this.markPayline();
    });
  }

  markPayline(hit = false) {
    const cells = this.strip.children;
    if (cells.length < 2) return;
    cells[1].classList.toggle("is-hit", hit);
  }

  animate(distance, duration, cellH, ease, onCross) {
    return new Promise((resolve) => {
      const start = performance.now();
      let lastCell = 0;

      const step = (now) => {
        const t = Math.min(1, (now - start) / duration);
        const y = distance * ease(t);
        this.strip.style.transform = `translateY(${-y}px)`;

        const cell = Math.floor(y / cellH + 0.001);
        if (cell !== lastCell) {
          lastCell = cell;
          if (onCross) onCross();
        }

        const moving = t > 0.06 && t < 0.9;
        this.strip.style.filter = moving ? "blur(1.4px)" : "none";

        if (t < 1) {
          requestAnimationFrame(step);
        } else {
          this.strip.style.transform = `translateY(${-distance}px)`;
          resolve();
        }
      };

      requestAnimationFrame(step);
    });
  }
}

/**
 * Slow start, fast cruise, long settle.
 * Output is 0 at t=0 and 1 at t=1, so the reel ends on a symbol boundary.
 */
function reelEase(t) {
  if (t < 0.18) {
    const u = t / 0.18;
    return 0.08 * u * u;
  }
  if (t < 0.58) {
    const u = (t - 0.18) / 0.4;
    return 0.08 + 0.6 * u;
  }
  const u = (t - 0.58) / 0.42;
  return 0.68 + 0.32 * (1 - (1 - u) ** 3);
}

/** Last reel crawls into the payline when the first two already match. */
function anticipateEase(t) {
  if (t < 0.4) return reelEase(t / 0.4) * 0.72;
  const u = (t - 0.4) / 0.6;
  return 0.72 + 0.28 * (1 - (1 - u) ** 4);
}
