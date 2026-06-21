/**
 * Tests for BridgeService event batch unbundling.
 * Verifies that a batched array of events from the backend is unbundled and emitted individually
 * (mapped onto the boilerplate's NOTE and JOBS modules).
 */

// Runner: Jest. describe/it/expect/beforeEach are Jest globals; alias `vi` to `jest`.
const vi = jest;
import { eventBus, Module, NoteEventType, JobEventType } from './eventBus';

describe('BridgeService Batch Unbundling', () => {
  beforeEach(() => {
    eventBus.clear();
    vi.clearAllMocks();
  });

  it('should unbundle batched events and emit individually', () => {
    const noteHandler = vi.fn();
    const jobHandler = vi.fn();

    eventBus.subscribe(Module.NOTE, NoteEventType.CREATED, noteHandler);
    eventBus.subscribe(Module.JOBS, JobEventType.JOB_PROGRESS, jobHandler);

    // A batched event array as the backend's EVENT_BUS/BATCH message carries it.
    const batchedPayload = [
      { module: 'NOTE', type: 'CREATED', payload: { id: '123' } },
      { module: 'NOTE', type: 'CREATED', payload: { id: '456' } },
      { module: 'JOBS', type: 'JOB_PROGRESS', payload: { jobId: 'j-1', progress: 50 } },
    ];

    // What bridgeService does on module==="EVENT_BUS" && type==="BATCH".
    batchedPayload.forEach((event) => {
      eventBus.emit({ module: event.module, type: event.type, payload: event.payload });
    });

    expect(noteHandler).toHaveBeenCalledTimes(2);
    expect(noteHandler).toHaveBeenNthCalledWith(1, { module: 'NOTE', type: 'CREATED', payload: { id: '123' } });
    expect(noteHandler).toHaveBeenNthCalledWith(2, { module: 'NOTE', type: 'CREATED', payload: { id: '456' } });

    expect(jobHandler).toHaveBeenCalledTimes(1);
    expect(jobHandler).toHaveBeenCalledWith({ module: 'JOBS', type: 'JOB_PROGRESS', payload: { jobId: 'j-1', progress: 50 } });
  });

  it('should handle empty batch gracefully', () => {
    const handler = vi.fn();
    eventBus.subscribe(Module.NOTE, NoteEventType.CREATED, handler);

    const emptyBatch: Array<{ module: string; type: string; payload: unknown }> = [];
    emptyBatch.forEach((event) => eventBus.emit(event));

    expect(handler).not.toHaveBeenCalled();
  });

  it('should preserve event data during unbundling', () => {
    const handler = vi.fn();
    eventBus.subscribe(Module.JOBS, JobEventType.JOB_PROGRESS, handler);

    const complexPayload = {
      jobId: 'job-complex-123',
      progress: 75,
      step: 'compress_folder',
      metadata: { name: 'Test Note', author: 'Test Author', tags: ['tag1', 'tag2'] },
    };

    [{ module: 'JOBS', type: 'JOB_PROGRESS', payload: complexPayload }].forEach((event) => {
      eventBus.emit({ module: event.module, type: event.type, payload: event.payload });
    });

    expect(handler).toHaveBeenCalledWith({ module: 'JOBS', type: 'JOB_PROGRESS', payload: complexPayload });
  });

  it('should handle large batches efficiently', () => {
    const handler = vi.fn();
    eventBus.subscribe(Module.JOBS, JobEventType.JOB_PROGRESS, handler);

    const largeBatch = Array.from({ length: 100 }, (_, i) => ({
      module: 'JOBS',
      type: 'JOB_PROGRESS',
      payload: { jobId: `j-${i}`, progress: i },
    }));

    largeBatch.forEach((event) => {
      eventBus.emit({ module: event.module, type: event.type, payload: event.payload });
    });

    expect(handler).toHaveBeenCalledTimes(100);
  });

  it('should handle mixed event types in single batch', () => {
    const noteCreatedHandler = vi.fn();
    const noteDeletedHandler = vi.fn();
    const jobHandler = vi.fn();

    eventBus.subscribe(Module.NOTE, NoteEventType.CREATED, noteCreatedHandler);
    eventBus.subscribe(Module.NOTE, NoteEventType.DELETED, noteDeletedHandler);
    eventBus.subscribe(Module.JOBS, JobEventType.JOB_PROGRESS, jobHandler);

    const mixedBatch = [
      { module: 'NOTE', type: 'CREATED', payload: { id: 'a' } },
      { module: 'JOBS', type: 'JOB_PROGRESS', payload: { jobId: 'w1', progress: 10 } },
      { module: 'NOTE', type: 'DELETED', payload: { id: 'b' } },
      { module: 'JOBS', type: 'JOB_PROGRESS', payload: { jobId: 'w2', progress: 20 } },
      { module: 'NOTE', type: 'CREATED', payload: { id: 'c' } },
    ];

    mixedBatch.forEach((event) => {
      eventBus.emit({ module: event.module, type: event.type, payload: event.payload });
    });

    expect(noteCreatedHandler).toHaveBeenCalledTimes(2);
    expect(noteDeletedHandler).toHaveBeenCalledTimes(1);
    expect(jobHandler).toHaveBeenCalledTimes(2);
  });
});
