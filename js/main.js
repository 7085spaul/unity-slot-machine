/**
 * Boots the page once layout is ready so reel cell height is non-zero.
 */
window.addEventListener("load", () => {
  const game = new SlotGame(
    {
      machine: document.querySelector(".machine"),
      reels: document.querySelectorAll(".reel"),
      lever: document.querySelector("#lever"),
      leverArt: document.querySelector("#lever-art"),
      betDown: document.querySelector("#bet-down"),
      betUp: document.querySelector("#bet-up"),
      sound: document.querySelector("#sound"),
      credits: document.querySelector("#credits"),
      bet: document.querySelector("#bet"),
      win: document.querySelector("#win"),
      free: document.querySelector("#free"),
      status: document.querySelector("#status"),
      modal: document.querySelector("#modal"),
      modalKicker: document.querySelector("#modal-kicker"),
      modalTitle: document.querySelector("#modal-title"),
      modalDetail: document.querySelector("#modal-detail"),
      modalYes: document.querySelector("#modal-yes"),
      modalNo: document.querySelector("#modal-no"),
    },
    new SlotAudio()
  );

  window.slotGame = game;
});
