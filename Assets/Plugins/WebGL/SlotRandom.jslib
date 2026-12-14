mergeInto(LibraryManager.library, {
  SlotRandomWord: function () {
    return globalThis.crypto.getRandomValues(new Uint32Array(1))[0];
  }
});
