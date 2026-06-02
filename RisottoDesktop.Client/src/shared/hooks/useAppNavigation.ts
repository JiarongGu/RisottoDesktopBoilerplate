/**
 * Lightweight app-level navigation.
 *
 * AppContent registers the real tab-switcher via `registerNavigateToTab()`.
 * Any component can then call `navigateToTab()` to switch the active top-level
 * tab without needing context providers or direct store access.
 */

let _navigateToTab: ((tab: string) => void) | undefined;

/** Register the tab navigation handler (called once in AppContent) */
export function registerNavigateToTab(fn: (tab: string) => void) {
  _navigateToTab = fn;
  return () => { _navigateToTab = undefined; };
}

/** Navigate to a top-level tab from anywhere */
export function navigateToTab(tab: string) {
  _navigateToTab?.(tab);
}
