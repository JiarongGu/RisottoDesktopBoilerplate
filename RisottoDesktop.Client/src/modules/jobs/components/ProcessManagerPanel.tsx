import React, { useCallback, useEffect } from 'react';
import { Button, Progress, Tag, Empty, Tooltip } from 'antd';
import {
  PauseOutlined,
  CaretRightOutlined,
  CloseOutlined,
  ReloadOutlined,
  DeleteOutlined,
  FolderOpenOutlined,
} from '@ant-design/icons';
import { useTranslation } from 'react-i18next';
import { useJobStore } from '../store/jobStore';
import { jobService, systemService } from '../../../shared/services/ipc';
import { Job, JobStatus, isTerminalStatus } from '../../../shared/types/job.types';
import { handleError } from '../../../shared/utils/errorHandler';
import './ProcessManagerPanel.css';

const STATUS_COLOR: Record<JobStatus, string> = {
  queued: 'default',
  running: 'processing',
  paused: 'warning',
  completed: 'success',
  failed: 'error',
  cancelled: 'default',
};

/**
 * Process Manager — the user-facing view of the durable job queue (downloads, AI tasks, etc.).
 * Reads the global jobStore (kept live by taskEventBridge) and drives the JobService for actions.
 */
export const ProcessManagerPanel: React.FC = () => {
  const { t } = useTranslation();
  const jobs = useJobStore((s) => s.jobs);
  const setJobs = useJobStore((s) => s.setJobs);

  const refresh = useCallback(async () => {
    try {
      setJobs(await jobService.getJobs());
    } catch (e) {
      handleError(e);
    }
  }, [setJobs]);

  useEffect(() => {
    void refresh();
  }, [refresh]);

  const topLevel = jobs.filter((j) => !j.parentJobId);

  return (
    <div className="process-manager">
      <div className="process-manager__header">
        <h3>{t('processManager.title')}</h3>
        <div className="process-manager__header-actions">
          <Button size="small" icon={<ReloadOutlined />} onClick={refresh}>
            {t('common.refresh')}
          </Button>
          <Button size="small" onClick={() => jobService.clearCompleted().then(refresh).catch(handleError)}>
            {t('processManager.clearCompleted')}
          </Button>
        </div>
      </div>

      {topLevel.length === 0 ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('processManager.empty')} />
      ) : (
        <div className="process-manager__list">
          {topLevel.map((job) => (
            <JobRow key={job.id} job={job} onChanged={refresh} />
          ))}
        </div>
      )}
    </div>
  );
};

const JobRow: React.FC<{ job: Job; onChanged: () => void }> = ({ job, onChanged }) => {
  const { t } = useTranslation();
  const act = (fn: () => Promise<unknown>) => () => fn().then(onChanged).catch(handleError);

  const percent = job.total > 0 ? Math.round((job.progress / job.total) * 100) : undefined;
  const terminal = isTerminalStatus(job.status);

  return (
    <div className="process-manager__row">
      <div className="process-manager__row-main">
        <span className="process-manager__label">{job.title ?? job.type}</span>
        <Tag color={STATUS_COLOR[job.status]}>{t(`processManager.status.${job.status}`)}</Tag>
      </div>

      {job.status === 'running' || job.status === 'queued' ? (
        <Progress
          percent={percent ?? 0}
          status={percent === undefined ? 'active' : undefined}
          size="small"
          showInfo={percent !== undefined}
        />
      ) : null}

      {job.error && <div className="process-manager__error">{job.error}</div>}

      <div className="process-manager__actions">
        {job.status === 'running' && (
          <Tooltip title={t('processManager.pause')}>
            <Button size="small" type="text" icon={<PauseOutlined />} onClick={act(() => jobService.pause(job.id))} />
          </Tooltip>
        )}
        {job.status === 'paused' && (
          <Tooltip title={t('processManager.resume')}>
            <Button size="small" type="text" icon={<CaretRightOutlined />} onClick={act(() => jobService.resume(job.id))} />
          </Tooltip>
        )}
        {!terminal && (
          <Tooltip title={t('processManager.cancel')}>
            <Button size="small" type="text" icon={<CloseOutlined />} onClick={act(() => jobService.cancel(job.id))} />
          </Tooltip>
        )}
        {(job.status === 'failed' || job.status === 'cancelled') && (
          <Tooltip title={t('processManager.retry')}>
            <Button size="small" type="text" icon={<ReloadOutlined />} onClick={act(() => jobService.retry(job.id))} />
          </Tooltip>
        )}
        {job.resultPath && (
          <Tooltip title={t('processManager.openFolder')}>
            <Button
              size="small"
              type="text"
              icon={<FolderOpenOutlined />}
              onClick={act(() => systemService.openFileInExplorer(job.resultPath!))}
            />
          </Tooltip>
        )}
        {terminal && (
          <Tooltip title={t('processManager.remove')}>
            <Button
              size="small"
              type="text"
              icon={<DeleteOutlined />}
              onClick={act(() => jobService.remove(job.id))}
            />
          </Tooltip>
        )}
      </div>
    </div>
  );
};

export default ProcessManagerPanel;
