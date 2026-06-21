import React, { useState } from 'react';
import { Modal, Button, Spin } from 'antd';
import { useTranslation } from 'react-i18next';
import { updateService } from '../../../shared/services/ipc';
import { UpdateInfo } from '../../../shared/types/update.types';
import { formatBytes } from '../../../shared/utils/formatBytes';
import { handleError } from '../../../shared/utils/errorHandler';
import './UpdateDialog.css';

interface UpdateDialogProps {
  visible: boolean;
  info: UpdateInfo;
  onClose: () => void;
}

/**
 * Update prompt for the two-phase staged auto-update. Shows the available version + notes, downloads
 * and stages the release (verified against its manifest on the backend), then prompts the user to
 * restart — the native launcher applies the staged update on next start.
 */
export const UpdateDialog: React.FC<UpdateDialogProps> = ({ visible, info, onClose }) => {
  const { t } = useTranslation();
  const [staging, setStaging] = useState(false);
  const [staged, setStaged] = useState(false);

  const download = async () => {
    if (!info.downloadUrl || !info.latestVersion) return;
    setStaging(true);
    try {
      await updateService.download(info.downloadUrl, info.latestVersion);
      setStaged(true);
    } catch (e) {
      handleError(e);
    } finally {
      setStaging(false);
    }
  };

  return (
    <Modal
      open={visible}
      onCancel={staging ? undefined : onClose}
      centered
      maskClosable={!staging}
      closable={!staging}
      title={t('update.title')}
      footer={renderFooter()}
    >
      {staged ? (
        <p>{t('update.stagedMessage', { version: info.latestVersion })}</p>
      ) : (
        <div className="update-dialog__body">
          <p className="update-dialog__version">
            {t('update.availableMessage', {
              current: info.currentVersion,
              latest: info.latestVersion,
            })}
            {info.sizeBytes ? ` · ${formatBytes(info.sizeBytes)}` : ''}
          </p>
          {info.notes && <pre className="update-dialog__notes">{info.notes}</pre>}
          {staging && (
            <div className="update-dialog__progress">
              <Spin /> <span>{t('update.downloading')}</span>
            </div>
          )}
        </div>
      )}
    </Modal>
  );

  function renderFooter(): React.ReactNode {
    if (staged) {
      return [
        <Button key="later" onClick={onClose}>{t('update.later')}</Button>,
        // Restart = close the app; the launcher applies the staged update on next start.
        <Button key="restart" type="primary" onClick={() => window.close()}>
          {t('update.restartNow')}
        </Button>,
      ];
    }
    return [
      <Button key="later" disabled={staging} onClick={onClose}>{t('update.later')}</Button>,
      <Button key="download" type="primary" loading={staging} onClick={download}>
        {t('update.downloadAndInstall')}
      </Button>,
    ];
  }
};

export default UpdateDialog;
