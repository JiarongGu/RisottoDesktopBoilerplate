/**
 * Module names for routing IPC messages
 */
export type ModuleName =
  | 'APP' // Application-level messages (ping, version, webview lifecycle)
  | 'SETTING'
  | 'SYSTEM'
  | 'DROP_ZONE' // WinForms drop zone overlay management
  | 'JOBS' // Durable job queue (Process Manager)
  | 'DOWNLOAD' // HTTP download service
  | 'SQLITE_ADMIN' // Built-in SQLite DB inspector
  | 'UPDATE' // Two-phase staged auto-update
  | 'AI' // AI engine (LLM chat + endpoints)
  | 'NOTE'; // Example feature module (boilerplate). Add your own module names here.

/**
 * Message types for module-based routing
 */
export type MessageType = string;

/**
 * IPC message sent to backend (module-based routing)
 * @template TPayload - Type of the payload data (defaults to unknown for type safety)
 */
export interface BridgeMessage<TPayload = unknown> {
  id: string;
  module: ModuleName;
  type: MessageType;
  profileId?: string;
  payload?: TPayload;
}

/**
 * Error details from backend OperationException
 * Backend sends: { code: "ERROR_CODE", parameters: { key: "value" } }
 */
export interface ErrorDetails {
  code: string;
  parameters?: Record<string, string>;
}

/**
 * IPC response from backend
 * @template TData - Type of the response data (defaults to unknown for type safety)
 */
export interface BridgeResponse<TData = unknown> {
  id: string;
  success: boolean;
  data?: TData;
  error?: string;
  errorDetails?: ErrorDetails;
}
