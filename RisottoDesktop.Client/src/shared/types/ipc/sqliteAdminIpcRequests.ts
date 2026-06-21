/**
 * Type-safe IPC request payload map for the SQLITE_ADMIN module (built-in DB inspector).
 */
export interface SqliteAdminIpcRequests {
  LIST_TABLES: Record<string, never>;
  GET_SCHEMA: { table: string };
  GET_ROWS: { table: string; limit?: number; offset?: number };
  RUN_QUERY: { sql: string };
  MIGRATION_STATUS: Record<string, never>;
}
