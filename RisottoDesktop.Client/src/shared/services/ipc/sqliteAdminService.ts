import { BaseModuleService } from '../baseModuleService';
import {
  SqliteTableSchema,
  SqliteRowsResult,
  SqliteQueryResult,
  MigrationStatus,
} from '../../types/sqliteAdmin.types';
import { SqliteAdminIpcRequests } from '../../types/ipc/sqliteAdminIpcRequests';

/**
 * Type-safe IPC client for the SQLITE_ADMIN backend module — the built-in SQLite inspector.
 * All operations are read-only; RUN_QUERY rejects writes on the backend.
 */
export class SqliteAdminService extends BaseModuleService {
  constructor() {
    super('SQLITE_ADMIN');
  }

  async listTables(): Promise<string[]> {
    return this.sendTypedArray<SqliteAdminIpcRequests, string>('LIST_TABLES', undefined, {});
  }

  async getSchema(table: string): Promise<SqliteTableSchema> {
    return this.sendTypedMessage<SqliteAdminIpcRequests, SqliteTableSchema>('GET_SCHEMA', undefined, { table });
  }

  async getRows(table: string, limit = 100, offset = 0): Promise<SqliteRowsResult> {
    return this.sendTypedMessage<SqliteAdminIpcRequests, SqliteRowsResult>('GET_ROWS', undefined, {
      table,
      limit,
      offset,
    });
  }

  async runQuery(sql: string): Promise<SqliteQueryResult> {
    return this.sendTypedMessage<SqliteAdminIpcRequests, SqliteQueryResult>('RUN_QUERY', undefined, { sql });
  }

  async getMigrationStatus(): Promise<MigrationStatus> {
    return this.sendTypedMessage<SqliteAdminIpcRequests, MigrationStatus>('MIGRATION_STATUS', undefined, {});
  }
}

export const sqliteAdminService = new SqliteAdminService();
