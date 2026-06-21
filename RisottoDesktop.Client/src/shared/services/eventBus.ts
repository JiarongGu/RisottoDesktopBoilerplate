/**
 * Event Bus - Centralized event subscription pattern for backend-to-frontend events
 * Supports typed events with compile-time safety
 */

import type { Note } from "../types/note.types";
import type { Job, JobProgressEvent } from "../types/job.types";
import type { AiStreamDelta, AiStreamEnd } from "../types/ai.types";

// Module names matching backend ModuleNames
export enum Module {
  APP = "APP",
  SYSTEM = "SYSTEM",
  DROP_ZONE = "DROP_ZONE",
  SETTING = "SETTING",
  // Process system: durable job queue (Process Manager). DOWNLOAD has no events of its own —
  // downloads run as jobs, so progress arrives on the JOBS module.
  JOBS = "JOBS",
  // AI engine — streamed chat tokens.
  AI = "AI",
  // Example feature module (boilerplate). Add your own module names here.
  NOTE = "NOTE",
}

// Core event types
export enum SystemEventType {
  APPLICATION_STARTED = "APPLICATION_STARTED",
  APPLICATION_SHUTDOWN = "APPLICATION_SHUTDOWN",
  LOG_LEVEL_CHANGED = "LOG_LEVEL_CHANGED",
}

// Drop zone event types
export enum DropZoneEventType {
  DRAG_ENTER = "DRAG_ENTER",
  DRAG_LEAVE = "DRAG_LEAVE",
  FILE_DROP = "FILE_DROP",
}

// Settings event types
export enum SettingsEventType {
  WINDOW_STATE_RESET = "WINDOW_STATE_RESET",
  GLOBAL_SETTINGS_CHANGED = "GLOBAL_SETTINGS_CHANGED",
}

// Note event types (example feature)
export enum NoteEventType {
  CREATED = "CREATED",
  UPDATED = "UPDATED",
  DELETED = "DELETED",
}

// Job event types (Process Manager)
export enum JobEventType {
  JOB_UPDATED = "JOB_UPDATED",
  JOB_PROGRESS = "JOB_PROGRESS",
  JOBS_CHANGED = "JOBS_CHANGED",
}

// AI streaming event types
export enum AiEventType {
  STREAM_DELTA = "STREAM_DELTA",
  STREAM_DONE = "STREAM_DONE",
  STREAM_ERROR = "STREAM_ERROR",
}

// Map each module to its valid event type enum
export interface ModuleEventTypeMap {
  [Module.APP]: never; // No events currently emitted from APP module
  [Module.SYSTEM]: SystemEventType;
  [Module.DROP_ZONE]: DropZoneEventType;
  [Module.SETTING]: SettingsEventType;
  [Module.JOBS]: JobEventType;
  [Module.AI]: AiEventType;
  [Module.NOTE]: NoteEventType;
}

// Event payload type mapping
export interface EventPayloadMap {
  // System events
  [Module.SYSTEM]: {
    [SystemEventType.APPLICATION_STARTED]: void;
    [SystemEventType.APPLICATION_SHUTDOWN]: void;
    [SystemEventType.LOG_LEVEL_CHANGED]: { level: string };
  };

  // Drop zone events
  [Module.DROP_ZONE]: {
    [DropZoneEventType.DRAG_ENTER]: { zoneId: string };
    [DropZoneEventType.DRAG_LEAVE]: { zoneId: string };
    [DropZoneEventType.FILE_DROP]: { zoneId: string; files: string[] };
  };

  // Settings events
  [Module.SETTING]: {
    [SettingsEventType.WINDOW_STATE_RESET]: void;
    [SettingsEventType.GLOBAL_SETTINGS_CHANGED]: {
      theme: string;
      annotationLevel: string;
      logLevel: string;
      language: string;
      lastUpdated: string;
    };
  };

  // Job events (Process Manager)
  [Module.JOBS]: {
    [JobEventType.JOB_UPDATED]: Job;
    [JobEventType.JOB_PROGRESS]: JobProgressEvent;
    [JobEventType.JOBS_CHANGED]: Job[];
  };

  // AI streaming events
  [Module.AI]: {
    [AiEventType.STREAM_DELTA]: AiStreamDelta;
    [AiEventType.STREAM_DONE]: AiStreamEnd;
    [AiEventType.STREAM_ERROR]: AiStreamEnd;
  };

  // Note events (example feature)
  [Module.NOTE]: {
    [NoteEventType.CREATED]: Note;
    [NoteEventType.UPDATED]: Note;
    [NoteEventType.DELETED]: { id: string };
  };
}

// Generic event structure
export interface Event<M extends Module = Module, T extends string = string> {
  module: M;
  type: T;
  payload?: M extends keyof EventPayloadMap
    ? T extends keyof EventPayloadMap[M]
      ? EventPayloadMap[M][T]
      : unknown
    : unknown;
}

// Subscription handler - receives typed Event
type EventHandler<M extends Module, T extends string> = (
  event: Event<M, T>,
) => void;

/**
 * Event Bus for backend-to-frontend event streaming
 */
class EventBus {
  private handlers: Map<string, Set<EventHandler<any, any>>> = new Map();

  /**
   * Subscribe to specific module and event type
   * Handler receives typed Event with payload property
   * Returns cleanup function for use in React useEffect
   */
  subscribe<M extends Module, T extends string>(
    module: M,
    type: T,
    handler: EventHandler<M, T>,
  ): () => void {
    const key = this.getEventKey(module, type);

    let handlers = this.handlers.get(key);

    if (!handlers) {
      handlers = new Set();
      this.handlers.set(key, handlers);
    }

    handlers.add(handler);

    // Return cleanup function
    return () => {
      const handlers = this.handlers.get(key);
      if (handlers) {
        handlers.delete(handler);

        // If no more handlers, remove the key
        if (handlers.size === 0) {
          this.handlers.delete(key);
        }
      }
    };
  }

  /**
   * Emit an event to all subscribers
   * Called by bridge service when receiving backend events
   */
  emit<M extends Module, T extends string>(event: Event<M, T>): void {
    const key = this.getEventKey(event.module, event.type);
    const handlers = this.handlers.get(key);

    if (handlers && handlers.size > 0) {
      handlers.forEach((handler) => {
        try {
          handler(event);
        } catch (error) {
                  }
      });
    }
  }

  /**
   * Get the key for storing handlers
   * Format: "MODULE.TYPE"
   */
  private getEventKey(module: string, type: string): string {
    return `${module}.${type}`;
  }

  /**
   * Clear all subscriptions (useful for testing)
   */
  clear(): void {
    this.handlers.clear();
  }

  /**
   * Get subscription count for debugging
   */
  getSubscriptionCount(module?: string, type?: string): number {
    if (module && type) {
      const key = this.getEventKey(module, type);
      return this.handlers.get(key)?.size || 0;
    }

    let total = 0;
    this.handlers.forEach((handlers) => {
      total += handlers.size;
    });
    return total;
  }
}

// Export singleton instance
export const eventBus = new EventBus();

// Combined EventType for convenience
export const EventType = {
  ...SystemEventType,
  ...DropZoneEventType,
  ...SettingsEventType,
  ...JobEventType,
  ...AiEventType,
  ...NoteEventType,
} as const;
