import { useEffect } from 'react';
import {
  eventBus,
  Module,
  Event,
  ModuleEventTypeMap,
} from '../services/eventBus';

/**
 * Hook for subscribing to backend events with proper typing
 * Automatically manages subscription lifecycle
 * Unwraps event payload for convenience
 *
 * STRONGLY TYPED:
 * - eventType must match the Module (e.g. NoteEventType for Module.NOTE)
 * - No string literals allowed
 * - TypeScript enforces correct module + event type combinations
 *
 * @example
 * ```tsx
 * // GOOD - Module.NOTE requires a NoteEventType
 * useEventSubscription(Module.NOTE, NoteEventType.UPDATED, () => {
 *   loadNotes();
 * });
 *
 * // GOOD - payload is type-safe
 * useEventSubscription(Module.JOBS, JobEventType.JOB_PROGRESS, (payload) => {
 *   setProgress(payload.progress);
 * });
 *
 * // BAD - string literals are not allowed
 * useEventSubscription(Module.NOTE, 'UPDATED', () => {}); // TS Error!
 *
 * // BAD - mismatched module and event type
 * useEventSubscription(Module.NOTE, JobEventType.JOB_PROGRESS, () => {}); // TS Error!
 * ```
 */
export function useEventSubscription<
  M extends Module,
  T extends ModuleEventTypeMap[M],
  E extends Event<M, T> = Event<M, T>
>(
  module: M,
  eventType: T,
  handler: (payload: E['payload']) => void,
  deps: React.DependencyList = []
): void {
  useEffect(() => {
    // Wrap handler to unwrap event.payload
    const wrappedHandler = (event: Event<M, T>) => {
      handler(event.payload as E['payload']);
    };

    const unsubscribe = eventBus.subscribe(module, eventType, wrappedHandler);

    return unsubscribe;
     
  }, [module, eventType, ...deps]);
}
