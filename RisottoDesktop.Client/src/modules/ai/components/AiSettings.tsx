import React, { useEffect, useState } from 'react';
import { Button, Input, Select, Table, Popconfirm, Space } from 'antd';
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons';
import { useTranslation } from 'react-i18next';
import { aiService } from '../../../shared/services/ipc';
import { AiEndpoint, AiProviderKind, SaveEndpointRequest } from '../../../shared/types/ai.types';
import { handleError } from '../../../shared/utils/errorHandler';
import './AiSettings.css';

const PROVIDER_OPTIONS: { value: AiProviderKind; label: string }[] = [
  { value: 'anthropic', label: 'Anthropic' },
  { value: 'openAiCompatible', label: 'OpenAI-compatible' },
];

const EMPTY: SaveEndpointRequest = {
  name: '',
  providerKind: 'openAiCompatible',
  baseUrl: '',
  model: '',
  apiKey: '',
};

/**
 * AI endpoint management — add/edit/remove configured LLM endpoints. API keys are write-only (stored
 * encrypted on the backend; never read back).
 */
export const AiSettings: React.FC = () => {
  const { t } = useTranslation();
  const [endpoints, setEndpoints] = useState<AiEndpoint[]>([]);
  const [form, setForm] = useState<SaveEndpointRequest>(EMPTY);

  const refresh = () => aiService.listEndpoints().then(setEndpoints).catch(handleError);

  useEffect(() => {
    void refresh();
  }, []);

  const save = async () => {
    if (!form.name.trim() || !form.baseUrl.trim() || !form.model.trim()) return;
    try {
      await aiService.saveEndpoint(form);
      setForm(EMPTY);
      await refresh();
    } catch (e) {
      handleError(e);
    }
  };

  const remove = async (id: string) => {
    try {
      await aiService.deleteEndpoint(id);
      await refresh();
    } catch (e) {
      handleError(e);
    }
  };

  return (
    <div className="ai-settings">
      <h3 className="ai-settings__title">{t('ai.endpoints')}</h3>

      <Table
        size="small"
        rowKey="id"
        pagination={false}
        dataSource={endpoints}
        columns={[
          { title: t('ai.field.name'), dataIndex: 'name' },
          { title: t('ai.field.provider'), dataIndex: 'providerKind' },
          { title: t('ai.field.model'), dataIndex: 'model' },
          { title: t('ai.field.baseUrl'), dataIndex: 'baseUrl', ellipsis: true },
          {
            title: '',
            key: 'actions',
            width: 48,
            render: (_, r) => (
              <Popconfirm title={t('ai.removeConfirm')} onConfirm={() => remove(r.id)}>
                <Button size="small" type="text" icon={<DeleteOutlined style={{ color: 'var(--color-error)' }} />} />
              </Popconfirm>
            ),
          },
        ]}
      />

      <h4 className="ai-settings__subtitle">{t('ai.addEndpoint')}</h4>
      <Space direction="vertical" className="ai-settings__form" size={8}>
        <Input
          placeholder={t('ai.field.name')}
          value={form.name}
          onChange={(e) => setForm({ ...form, name: e.target.value })}
        />
        <Select
          className="ai-settings__provider"
          value={form.providerKind}
          options={PROVIDER_OPTIONS}
          onChange={(v) => setForm({ ...form, providerKind: v })}
        />
        <Input
          placeholder={t('ai.field.baseUrlHint')}
          value={form.baseUrl}
          onChange={(e) => setForm({ ...form, baseUrl: e.target.value })}
        />
        <Input
          placeholder={t('ai.field.model')}
          value={form.model}
          onChange={(e) => setForm({ ...form, model: e.target.value })}
        />
        <Input.Password
          placeholder={t('ai.field.apiKey')}
          value={form.apiKey}
          onChange={(e) => setForm({ ...form, apiKey: e.target.value })}
        />
        <Button type="primary" icon={<PlusOutlined />} onClick={save}>
          {t('common.save')}
        </Button>
      </Space>
    </div>
  );
};

export default AiSettings;
