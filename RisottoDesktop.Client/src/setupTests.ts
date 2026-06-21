import '@testing-library/jest-dom';

// ── jsdom gaps that real components rely on (see .claude/rules/test-coverage-priorities.md) ──

// ThemeContext (and antd) call matchMedia; jsdom doesn't implement it.
if (!window.matchMedia) {
  window.matchMedia = (query: string): MediaQueryList =>
    ({
      matches: false,
      media: query,
      onchange: null,
      addEventListener: () => {},
      removeEventListener: () => {},
      addListener: () => {},
      removeListener: () => {},
      dispatchEvent: () => false,
    }) as unknown as MediaQueryList;
}

// jsdom has no layout engine — scrollIntoView is undefined.
if (!Element.prototype.scrollIntoView) {
  Element.prototype.scrollIntoView = () => {};
}
