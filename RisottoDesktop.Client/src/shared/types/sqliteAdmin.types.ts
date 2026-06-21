/**
 * SQLite admin domain types — mirror of RisottoDesktop.Modules.SqliteAdmin.Models.
 * Read-only views over the workspace database for the built-in DB inspector.
 */

export interface SqliteColumnInfo {
  cid: number;
  name: string;
  type: string;
  notNull: boolean;
  defaultValue?: string;
  /** Primary-key position (0 = not part of the PK). */
  primaryKey: number;
}

export interface SqliteIndexInfo {
  name: string;
  unique: boolean;
  /** "c" (CREATE INDEX), "u" (UNIQUE), "pk" (primary key). */
  origin: string;
  partial: boolean;
}

export interface SqliteTableSchema {
  table: string;
  columns: SqliteColumnInfo[];
  indexes: SqliteIndexInfo[];
}

/** A row is a column→value map; values may be null. */
export type SqliteRow = Record<string, unknown>;

export interface SqliteRowsResult {
  table: string;
  columns: string[];
  rows: SqliteRow[];
  total: number;
  limit: number;
  offset: number;
}

export interface SqliteQueryResult {
  columns: string[];
  rows: SqliteRow[];
  rowCount: number;
  /** True if the result was truncated to the safety cap. */
  truncated: boolean;
}

export interface AppliedMigration {
  version: number;
  description?: string;
  appliedAt?: string;
}

export interface PendingMigration {
  version: number;
  description?: string;
}

export interface MigrationStatus {
  applied: AppliedMigration[];
  pending: PendingMigration[];
}
