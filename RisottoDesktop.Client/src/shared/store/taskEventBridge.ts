/**
 * Global bridge: backend progress events → taskStore.
 *
 * Call `initTaskEventBridge()` once at app startup (App.tsx does this). It keeps
 * long-running background work visible in the status bar even when the screen
 * that started it is closed.
 *
 * The boilerplate ships with no long-running tasks, so this is a no-op skeleton.
 * When you add a feature that reports progress, subscribe to its progress/complete
 * events here and drive the task store. Example shape:
 *
 *   import { eventBus, Module } from '../services/eventBus';
 *   import { useTaskStore } from './taskStore';
 *
 *   const unsub = eventBus.subscribe(Module.MY_MODULE, MyEventType.PROGRESS, (e) => {
 *     const store = useTaskStore.getState();
 *     const pct = e.payload.total > 0
 *       ? Math.round((e.payload.current / e.payload.total) * 100)
 *       : undefined;
 *     if (store.tasks.some((t) => t.id === MY_TASK_ID)) {
 *       store.updateTask(MY_TASK_ID, { progress: pct });
 *     }
 *   });
 *   return () => unsub();
 */
export function initTaskEventBridge(): () => void {
  // No background tasks wired yet — return a no-op cleanup.
  return () => {};
}
