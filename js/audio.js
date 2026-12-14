/**
 * Small synthesized effects so the reels have feedback without audio files.
 * Playback starts on the first user gesture (browser autoplay rule).
 */
class SlotAudio {
  constructor() {
    this.ctx = null;
    this.muted = false;
    try {
      this.muted = localStorage.getItem("slot-muted") === "1";
    } catch (error) {
      this.muted = false;
    }
    this.tickAt = 0;
  }

  unlock() {
    if (!this.ctx) {
      const AudioCtx = window.AudioContext || window.webkitAudioContext;
      if (!AudioCtx) return;
      this.ctx = new AudioCtx();
    }
    if (this.ctx.state === "suspended") {
      this.ctx.resume();
    }
  }

  toggleMute() {
    this.muted = !this.muted;
    try {
      localStorage.setItem("slot-muted", this.muted ? "1" : "0");
    } catch (error) {
      /* Private browsing can block storage; mute still applies this session. */
    }
    return this.muted;
  }

  tone(frequency, duration, type, gainValue, delay = 0) {
    if (this.muted || !this.ctx) return;
    const start = this.ctx.currentTime + delay;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(frequency, start);
    gain.gain.setValueAtTime(gainValue, start);
    gain.gain.exponentialRampToValueAtTime(0.0001, start + duration);
    osc.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start(start);
    osc.stop(start + duration + 0.02);
  }

  lever() {
    this.tone(180, 0.08, "square", 0.04);
    this.tone(90, 0.12, "triangle", 0.05, 0.04);
  }

  tick() {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    if (now - this.tickAt < 0.045) return;
    this.tickAt = now;
    this.tone(520, 0.03, "square", 0.015);
  }

  reelStop() {
    this.tone(140, 0.09, "triangle", 0.05);
  }

  win(jackpot) {
    const notes = jackpot ? [523, 659, 784, 1046] : [523, 659, 784];
    notes.forEach((note, index) => {
      this.tone(note, 0.18, "square", jackpot ? 0.05 : 0.04, index * 0.09);
    });
  }

  lose() {
    this.tone(196, 0.14, "triangle", 0.03);
  }
}
