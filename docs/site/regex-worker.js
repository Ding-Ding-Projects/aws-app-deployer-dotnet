self.onmessage = event => {
  const { id, pattern, flags, texts } = event.data;
  try {
    const safeFlags = flags.replace(/[gy]/g, "");
    const matcher = new RegExp(pattern, safeFlags);
    const matches = texts.map(text => matcher.test(text));
    self.postMessage({ id, ok: true, matches });
  } catch (error) {
    self.postMessage({ id, ok: false, error: error.message });
  }
};
