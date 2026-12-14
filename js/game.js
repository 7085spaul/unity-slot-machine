/**
 * Play-money slot session.
 * Credits, bet, free spins, and the double-or-nothing choice live here.
 * Reel animation does not decide the outcome — SlotRng does, before the spin.
 */
class SlotGame {
  constructor(dom, audio) {
    this.dom = dom;
    this.audio = audio;
    this.rng = new SlotRng();
    this.payouts = new PayoutTable();
    this.reels = [...dom.reels].map((node) => new Reel(node, this.rng));
    this.bets = [10, 50, 100];
    this.betIndex = 0;
    this.credits = 1000;
    this.lastWin = 0;
    this.freeSpins = 0;
    this.busy = false;
    this.modalResolver = null;

    this.bind();
    this.reels.forEach((reel) => reel.showResting());
    this.updateHud();
    this.setStatus("Pull the lever");
  }

  get bet() {
    return this.bets[this.betIndex];
  }

  bind() {
    this.dom.lever.addEventListener("click", () => this.spin());
    this.dom.betDown.addEventListener("click", () => this.stepBet(-1));
    this.dom.betUp.addEventListener("click", () => this.stepBet(1));
    this.dom.sound.addEventListener("click", () => this.onToggleSound());
    this.dom.modalYes.addEventListener("click", () => this.closeModal(true));
    this.dom.modalNo.addEventListener("click", () => this.closeModal(false));

    window.addEventListener("keydown", (event) => {
      if (event.repeat) return;
      if (!this.dom.modal.hidden) {
        if (event.key === "Enter") this.closeModal(true);
        if (event.key === "Escape") this.closeModal(false);
        return;
      }
      if (event.key === " " || event.key === "Enter") {
        event.preventDefault();
        this.spin();
      } else if (event.key === "ArrowLeft") {
        this.stepBet(-1);
      } else if (event.key === "ArrowRight") {
        this.stepBet(1);
      } else if (event.key === "m" || event.key === "M") {
        this.onToggleSound();
      }
    });

    const refresh = () => {
      if (this.busy) return;
      this.reels.forEach((reel) => reel.showResting());
    };
    window.addEventListener("resize", refresh);
    this.syncSoundButton();
  }

  stepBet(direction) {
    if (this.busy) return;
    this.betIndex = (this.betIndex + direction + this.bets.length) % this.bets.length;
    this.updateHud();
    this.setStatus(`Bet ${this.bet}`);
  }

  onToggleSound() {
    this.audio.unlock();
    this.audio.toggleMute();
    this.syncSoundButton();
  }

  syncSoundButton() {
    this.dom.sound.classList.toggle("is-muted", this.audio.muted);
    this.dom.sound.setAttribute("aria-pressed", this.audio.muted ? "false" : "true");
    this.dom.sound.setAttribute("aria-label", this.audio.muted ? "Unmute" : "Mute");
  }

  setStatus(text) {
    this.dom.status.textContent = text;
  }

  updateHud() {
    this.dom.credits.textContent = String(this.credits);
    this.dom.bet.textContent = String(this.bet);
    this.dom.win.textContent = String(this.lastWin);
    this.dom.free.textContent = this.freeSpins > 0 ? `Free spins ${this.freeSpins}` : "";
    const locked = this.busy;
    this.dom.lever.disabled = locked;
    this.dom.betDown.disabled = locked;
    this.dom.betUp.disabled = locked;
  }

  async spin() {
    if (this.busy || !this.dom.modal.hidden) return;
    this.audio.unlock();

    const free = this.freeSpins > 0;
    if (!free && this.credits < this.bets[0]) {
      const refill = await this.showModal({
        kicker: "Play credits",
        title: "OUT OF CREDITS",
        detail: "Add 1000 credits and keep playing?",
      });
      if (refill) {
        this.credits = 1000;
        this.lastWin = 0;
        this.updateHud();
        this.setStatus("Credits added");
      }
      return;
    }
    if (!free && this.credits < this.bet) {
      this.setStatus("Lower the bet");
      return;
    }

    this.busy = true;
    this.lastWin = 0;
    if (free) this.freeSpins -= 1;
    else this.credits -= this.bet;
    this.dom.machine.classList.remove("is-win", "is-jackpot");
    this.dom.machine.classList.add("is-spinning");
    this.reels.forEach((reel) => reel.markPayline(false));
    this.updateHud();
    this.setStatus(free ? "Free spin" : "Spinning");
    this.audio.lever();
    this.dom.leverArt.classList.add("is-pulled");

    // Results are fixed before the reels move.
    const results = [0, 1, 2].map(() => this.rng.pickWeighted(SYMBOLS));
    const durations = [1500, 2000, 2550];
    const tease = results[0].id === results[1].id;
    if (tease) durations[2] += 900;

    await Promise.all(
      this.reels.map((reel, index) => {
        const duration = reel.reducedMotion ? 350 + index * 80 : durations[index];
        const ease = tease && index === 2 ? anticipateEase : null;
        return reel.spinTo(results[index], duration, () => this.audio.tick(), ease).then(() => {
          this.audio.reelStop();
        });
      })
    );

    const outcome = this.payouts.evaluate(results, this.bet);
    this.dom.machine.classList.remove("is-spinning");
    this.dom.leverArt.classList.remove("is-pulled");

    if (outcome.freeSpins) this.freeSpins += outcome.freeSpins;

    if (outcome.amount > 0) {
      this.credits += outcome.amount;
      this.lastWin = outcome.amount;
      this.dom.machine.classList.add("is-win");
      if (outcome.jackpot) this.dom.machine.classList.add("is-jackpot");
      this.reels.forEach((reel) => reel.markPayline(true));
      this.audio.win(outcome.jackpot);
      const bonus = outcome.freeSpins ? "  ·  Free spin" : "";
      this.setStatus(`${outcome.title}  +${outcome.amount}${bonus}`);
      this.updateHud();
      await this.offerGamble(outcome);
    } else {
      this.audio.lose();
      this.setStatus("No win");
    }

    this.busy = false;
    this.updateHud();

    if (this.freeSpins > 0) {
      window.setTimeout(() => this.spin(), 650);
    }
  }

  /**
   * Classic take-or-gamble prompt.
   * YES risks the whole current win at 1:1. NO keeps it.
   * A win can be gambled again, up to five times.
   */
  async offerGamble(outcome) {
    let stake = outcome.amount;
    for (let round = 0; round < 5; round += 1) {
      const risk = await this.showModal({
        kicker: outcome.jackpot ? "Jackpot" : "Winner",
        title: round === 0 ? outcome.title : "DOUBLED",
        detail: `+${stake} credits. Double or nothing?`,
      });
      if (!risk) return;

      const won = this.rng.chance(0.5);
      if (!won) {
        this.credits -= stake;
        this.lastWin = 0;
        this.dom.machine.classList.remove("is-win", "is-jackpot");
        this.reels.forEach((reel) => reel.markPayline(false));
        this.updateHud();
        this.setStatus("Gamble lost");
        await this.showModal({
          kicker: "Gamble",
          title: "NO LUCK",
          detail: "The win was lost.",
          acknowledge: true,
        });
        return;
      }

      this.credits += stake;
      stake *= 2;
      this.lastWin = stake;
      this.updateHud();
      this.setStatus(`Doubled to ${stake}`);
      outcome = { ...outcome, jackpot: false, title: "DOUBLED" };
    }
  }

  showModal({ kicker, title, detail, acknowledge = false }) {
    this.dom.modalKicker.textContent = kicker;
    this.dom.modalTitle.textContent = title;
    this.dom.modalDetail.textContent = detail;
    this.dom.modalYes.hidden = false;
    this.dom.modalNo.hidden = acknowledge;
    this.dom.modal.hidden = false;
    return new Promise((resolve) => {
      this.modalResolver = resolve;
    });
  }

  closeModal(accepted) {
    if (!this.modalResolver) return;
    this.dom.modal.hidden = true;
    const resolve = this.modalResolver;
    this.modalResolver = null;
    resolve(accepted);
  }
}
