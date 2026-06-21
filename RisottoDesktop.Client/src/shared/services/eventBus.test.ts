/**
 * Tests for EventBus batching/unbundling.
 * Verifies subscribe/emit/cleanup/error-handling on the boilerplate's NOTE and JOBS modules.
 */

// Runner: Jest. describe/it/expect/beforeEach are Jest globals; alias `vi` to `jest` so the
// vitest-style API (vi.fn / vi.clearAllMocks) used below maps onto Jest.
const vi = jest;
import { eventBus, Module, NoteEventType, JobEventType } from './eventBus';

describe('EventBus Batch Unbundling', () => {
  beforeEach(() => {
    eventBus.clear();
    vi.clearAllMocks();
  });

  it('should receive and emit individual events normally', () => {
    const handler = vi.fn();
    eventBus.subscribe(Module.NOTE, NoteEventType.CREATED, handler);

    eventBus.emit({ module: Module.NOTE, type: NoteEventType.CREATED, payload: { id: '123' } });

    expect(handler).toHaveBeenCalledTimes(1);
    expect(handler).toHaveBeenCalledWith({
      module: Module.NOTE,
      type: NoteEventType.CREATED,
      payload: { id: '123' },
    });
  });

  it('should handle multiple subscriptions correctly', () => {
    const handler1 = vi.fn();
    const handler2 = vi.fn();

    eventBus.subscribe(Module.NOTE, NoteEventType.CREATED, handler1);
    eventBus.subscribe(Module.NOTE, NoteEventType.CREATED, handler2);

    eventBus.emit({ module: Module.NOTE, type: NoteEventType.CREATED, payload: { id: '456' } });

    expect(handler1).toHaveBeenCalledTimes(1);
    expect(handler2).toHaveBeenCalledTimes(1);
  });

  it('should only call handlers for matching module and type', () => {
    const noteHandler = vi.fn();
    const jobHandler = vi.fn();

    eventBus.subscribe(Module.NOTE, NoteEventType.CREATED, noteHandler);
    eventBus.subscribe(Module.JOBS, JobEventType.JOB_PROGRESS, jobHandler);

    eventBus.emit({ module: Module.NOTE, type: NoteEventType.CREATED, payload: { id: '789' } });

    expect(noteHandler).toHaveBeenCalledTimes(1);
    expect(jobHandler).not.toHaveBeenCalled();
  });

  it('should handle cleanup function correctly', () => {
    const handler = vi.fn();
    const cleanup = eventBus.subscribe(Module.NOTE, NoteEventType.CREATED, handler);

    eventBus.emit({ module: Module.NOTE, type: NoteEventType.CREATED, payload: { id: 'abc' } });
    expect(handler).toHaveBeenCalledTimes(1);

    cleanup();
    eventBus.emit({ module: Module.NOTE, type: NoteEventType.CREATED, payload: { id: 'def' } });
    expect(handler).toHaveBeenCalledTimes(1); // still 1, not 2
  });

  it('should preserve event data through emit', () => {
    const handler = vi.fn();
    eventBus.subscribe(Module.JOBS, JobEventType.JOB_PROGRESS, handler);

    const expectedPayload = { jobId: 'job-123', progress: 75, step: 'compress' };
    eventBus.emit({ module: Module.JOBS, type: JobEventType.JOB_PROGRESS, payload: expectedPayload });

    expect(handler).toHaveBeenCalledWith({
      module: Module.JOBS,
      type: JobEventType.JOB_PROGRESS,
      payload: expectedPayload,
    });
  });

  it('should handle errors in handlers gracefully', () => {
    const throwingHandler = vi.fn(() => {
      throw new Error('Handler error');
    });
    const normalHandler = vi.fn();

    eventBus.subscribe(Module.NOTE, NoteEventType.CREATED, throwingHandler);
    eventBus.subscribe(Module.NOTE, NoteEventType.CREATED, normalHandler);

    expect(() => {
      eventBus.emit({ module: Module.NOTE, type: NoteEventType.CREATED, payload: { id: 'error-test' } });
    }).not.toThrow();

    expect(throwingHandler).toHaveBeenCalled();
    expect(normalHandler).toHaveBeenCalled();
  });

  it('should track subscription counts correctly', () => {
    const cleanup1 = eventBus.subscribe(Module.NOTE, NoteEventType.CREATED, vi.fn());
    const cleanup2 = eventBus.subscribe(Module.NOTE, NoteEventType.CREATED, vi.fn());

    expect(eventBus.getSubscriptionCount(Module.NOTE, NoteEventType.CREATED)).toBe(2);

    cleanup1();
    expect(eventBus.getSubscriptionCount(Module.NOTE, NoteEventType.CREATED)).toBe(1);

    cleanup2();
    expect(eventBus.getSubscriptionCount(Module.NOTE, NoteEventType.CREATED)).toBe(0);
  });

  it('should clear all subscriptions when clear() is called', () => {
    eventBus.subscribe(Module.NOTE, NoteEventType.CREATED, vi.fn());
    eventBus.subscribe(Module.JOBS, JobEventType.JOB_PROGRESS, vi.fn());

    expect(eventBus.getSubscriptionCount()).toBeGreaterThan(0);

    eventBus.clear();
    expect(eventBus.getSubscriptionCount()).toBe(0);
  });
});
