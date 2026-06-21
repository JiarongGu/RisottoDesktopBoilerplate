import React, { useEffect, useMemo, useState } from 'react';
import { Tabs, Button, Input, Empty, Tag } from 'antd';
import { ipcLog, eventLog, IpcEntry, EventEntry } from '../../../shared/services/devInterceptor';
import './DevToolsPanel.css';

/**
 * In-app DevTools panel — a live viewer over the dev interceptor's IPC + event ring buffers
 * (window.__app). Dev-only: only mounted when import.meta.env.DEV. Complements the CDP `devtools/`
 * toolkit for when you're clicking around the running app rather than driving it headlessly.
 *
 * It polls the shared ring buffers (they're mutated in place by the interceptor) on a light interval.
 */
export const DevToolsPanel: React.FC = () => {
  const [, setTick] = useState(0);
  const [filter, setFilter] = useState('');

  // The interceptor mutates ipcLog/eventLog arrays in place; poll to re-render.
  useEffect(() => {
    const id = window.setInterval(() => setTick((n) => n + 1), 500);
    return () => window.clearInterval(id);
  }, []);

  const f = filter.trim().toLowerCase();
  const matches = (s: string) => !f || s.toLowerCase().includes(f);

  const ipc = useMemo(
    () => [...ipcLog].reverse().filter((e) => matches(`${e.module}.${e.type}`)),
    [filter, ipcLog.length],
  );
  const events = useMemo(
    () => [...eventLog].reverse().filter((e) => matches(`${e.module}.${e.type}`)),
    [filter, eventLog.length],
  );

  const clear = () => {
    ipcLog.length = 0;
    eventLog.length = 0;
    setTick((n) => n + 1);
  };

  return (
    <div className="devtools">
      <div className="devtools__toolbar">
        <Input
          allowClear
          placeholder="Filter by module.type…"
          value={filter}
          onChange={(e) => setFilter(e.target.value)}
          className="devtools__filter"
        />
        <Button size="small" onClick={clear}>Clear</Button>
      </div>
      <Tabs
        defaultActiveKey="ipc"
        items={[
          { key: 'ipc', label: `IPC (${ipc.length})`, children: <IpcList entries={ipc} /> },
          { key: 'events', label: `Events (${events.length})`, children: <EventList entries={events} /> },
        ]}
      />
    </div>
  );
};

const time = (t: number) => new Date(t).toLocaleTimeString(undefined, { hour12: false });

const IpcList: React.FC<{ entries: IpcEntry[] }> = ({ entries }) => {
  if (entries.length === 0) return <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="No IPC traffic" />;
  return (
    <div className="devtools__log">
      {entries.map((e, i) => (
        <div key={i} className="devtools__row">
          <span className="devtools__time">{time(e.t)}</span>
          {e.ok === undefined ? (
            <Tag color="processing">…</Tag>
          ) : e.ok ? (
            <Tag color="success">{e.ms}ms</Tag>
          ) : (
            <Tag color="error">err</Tag>
          )}
          <code className="devtools__name">{e.module}.{e.type}</code>
          {e.error && <span className="devtools__err">{e.error}</span>}
          <details className="devtools__detail">
            <summary>payload / result</summary>
            <pre>{JSON.stringify({ payload: e.payload, result: e.result }, null, 2)}</pre>
          </details>
        </div>
      ))}
    </div>
  );
};

const EventList: React.FC<{ entries: EventEntry[] }> = ({ entries }) => {
  if (entries.length === 0) return <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="No events" />;
  return (
    <div className="devtools__log">
      {entries.map((e, i) => (
        <div key={i} className="devtools__row">
          <span className="devtools__time">{time(e.t)}</span>
          <Tag color="blue">EVT</Tag>
          <code className="devtools__name">{e.module}.{e.type}</code>
          <details className="devtools__detail">
            <summary>payload</summary>
            <pre>{JSON.stringify(e.payload, null, 2)}</pre>
          </details>
        </div>
      ))}
    </div>
  );
};

export default DevToolsPanel;
