import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { Table, Tabs, Input, Button, Tag, Empty, Spin, Alert } from 'antd';
import { useTranslation } from 'react-i18next';
import { sqliteAdminService } from '../../../shared/services/ipc';
import {
  SqliteRow,
  SqliteRowsResult,
  SqliteQueryResult,
  MigrationStatus,
} from '../../../shared/types/sqliteAdmin.types';
import { handleError } from '../../../shared/utils/errorHandler';
import './SqliteAdminPanel.css';

const PAGE_SIZE = 100;

/**
 * Built-in SQLite management UI: table browser + read-only query runner + migration status.
 * A boilerplate dev/admin tool over the workspace database. Read-only by construction (writes are
 * rejected on the backend).
 */
export const SqliteAdminPanel: React.FC = () => {
  const { t } = useTranslation();
  const [tables, setTables] = useState<string[]>([]);
  const [selectedTable, setSelectedTable] = useState<string>();

  const loadTables = useCallback(async () => {
    try {
      const list = await sqliteAdminService.listTables();
      setTables(list);
      setSelectedTable((cur) => cur ?? list[0]);
    } catch (e) {
      handleError(e);
    }
  }, []);

  useEffect(() => {
    void loadTables();
  }, [loadTables]);

  return (
    <div className="sqlite-admin">
      <aside className="sqlite-admin__sidebar">
        <div className="sqlite-admin__sidebar-title">{t('sqliteAdmin.tables')}</div>
        {tables.length === 0 ? (
          <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('sqliteAdmin.noTables')} />
        ) : (
          <ul className="sqlite-admin__table-list">
            {tables.map((name) => (
              <li
                key={name}
                className={
                  'sqlite-admin__table-item' +
                  (name === selectedTable ? ' sqlite-admin__table-item--active' : '')
                }
                onClick={() => setSelectedTable(name)}
              >
                {name}
              </li>
            ))}
          </ul>
        )}
      </aside>

      <section className="sqlite-admin__content">
        <Tabs
          defaultActiveKey="browse"
          items={[
            {
              key: 'browse',
              label: t('sqliteAdmin.tab.browse'),
              children: <BrowseTab table={selectedTable} />,
            },
            {
              key: 'query',
              label: t('sqliteAdmin.tab.query'),
              children: <QueryTab />,
            },
            {
              key: 'migrations',
              label: t('sqliteAdmin.tab.migrations'),
              children: <MigrationsTab />,
            },
          ]}
        />
      </section>
    </div>
  );
};

// ── Browse tab ──────────────────────────────────────────────────────────────

const BrowseTab: React.FC<{ table?: string }> = ({ table }) => {
  const { t } = useTranslation();
  const [data, setData] = useState<SqliteRowsResult>();
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    setPage(1);
  }, [table]);

  useEffect(() => {
    if (!table) {
      setData(undefined);
      return;
    }
    let cancelled = false;
    setLoading(true);
    sqliteAdminService
      .getRows(table, PAGE_SIZE, (page - 1) * PAGE_SIZE)
      .then((res) => {
        if (!cancelled) setData(res);
      })
      .catch(handleError)
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [table, page]);

  const columns = useMemo(() => toAntdColumns(data?.columns ?? []), [data?.columns]);

  if (!table) return <Empty description={t('sqliteAdmin.selectTable')} />;

  return (
    <Spin spinning={loading}>
      <Table
        size="small"
        rowKey={(_, i) => String(i)}
        columns={columns}
        dataSource={data?.rows ?? []}
        pagination={{
          current: page,
          pageSize: PAGE_SIZE,
          total: data?.total ?? 0,
          showSizeChanger: false,
          onChange: setPage,
        }}
        scroll={{ x: 'max-content' }}
      />
    </Spin>
  );
};

// ── Query tab ───────────────────────────────────────────────────────────────

const QueryTab: React.FC = () => {
  const { t } = useTranslation();
  const [sql, setSql] = useState('SELECT name FROM sqlite_master WHERE type = \'table\';');
  const [result, setResult] = useState<SqliteQueryResult>();
  const [error, setError] = useState<string>();
  const [running, setRunning] = useState(false);

  const run = useCallback(async () => {
    setRunning(true);
    setError(undefined);
    try {
      setResult(await sqliteAdminService.runQuery(sql));
    } catch (e) {
      setResult(undefined);
      setError(e instanceof Error ? e.message : String(e));
    } finally {
      setRunning(false);
    }
  }, [sql]);

  const columns = useMemo(() => toAntdColumns(result?.columns ?? []), [result?.columns]);

  return (
    <div className="sqlite-admin__query">
      <Input.TextArea
        value={sql}
        onChange={(e) => setSql(e.target.value)}
        rows={4}
        spellCheck={false}
        className="sqlite-admin__query-input"
      />
      <div className="sqlite-admin__query-actions">
        <Button type="primary" loading={running} onClick={run}>
          {t('sqliteAdmin.run')}
        </Button>
        <span className="sqlite-admin__query-hint">{t('sqliteAdmin.readOnlyHint')}</span>
      </div>
      {error && <Alert type="error" showIcon message={error} className="sqlite-admin__query-error" />}
      {result && (
        <>
          {result.truncated && (
            <Alert type="warning" showIcon message={t('sqliteAdmin.truncated')} className="sqlite-admin__query-error" />
          )}
          <Table
            size="small"
            rowKey={(_, i) => String(i)}
            columns={columns}
            dataSource={result.rows}
            pagination={false}
            scroll={{ x: 'max-content', y: 360 }}
          />
        </>
      )}
    </div>
  );
};

// ── Migrations tab ────────────────────────────────────────────────────────────

const MigrationsTab: React.FC = () => {
  const { t } = useTranslation();
  const [status, setStatus] = useState<MigrationStatus>();

  useEffect(() => {
    sqliteAdminService.getMigrationStatus().then(setStatus).catch(handleError);
  }, []);

  if (!status) return <Spin />;

  return (
    <div className="sqlite-admin__migrations">
      <div className="sqlite-admin__migration-group">
        <h4>
          {t('sqliteAdmin.applied')} <Tag color="green">{status.applied.length}</Tag>
        </h4>
        {status.applied.map((m) => (
          <div key={m.version} className="sqlite-admin__migration-row">
            <code>{m.version}</code>
            <span>{m.description}</span>
            {m.appliedAt && <span className="sqlite-admin__migration-date">{m.appliedAt}</span>}
          </div>
        ))}
      </div>
      <div className="sqlite-admin__migration-group">
        <h4>
          {t('sqliteAdmin.pending')} <Tag color={status.pending.length ? 'orange' : 'default'}>{status.pending.length}</Tag>
        </h4>
        {status.pending.length === 0 ? (
          <span className="sqlite-admin__migration-uptodate">{t('sqliteAdmin.upToDate')}</span>
        ) : (
          status.pending.map((m) => (
            <div key={m.version} className="sqlite-admin__migration-row">
              <code>{m.version}</code>
              <span>{m.description}</span>
            </div>
          ))
        )}
      </div>
    </div>
  );
};

// ── helpers ───────────────────────────────────────────────────────────────────

function toAntdColumns(columns: string[]) {
  return columns.map((col) => ({
    title: col,
    dataIndex: col,
    key: col,
    ellipsis: true,
    render: (value: unknown) => renderCell(value),
  }));
}

function renderCell(value: unknown): React.ReactNode {
  if (value === null || value === undefined) return <span className="sqlite-admin__null">NULL</span>;
  if (typeof value === 'object') return JSON.stringify(value);
  return String(value);
}

export default SqliteAdminPanel;
