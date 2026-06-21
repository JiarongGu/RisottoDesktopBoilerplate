import React from 'react';
import { Tabs } from 'antd';
import { useTranslation } from 'react-i18next';
import { ChatView } from './ChatView';
import { AiSettings } from './AiSettings';

/**
 * AI screen — the "Chat" tab. Hosts the chat UI and the endpoint settings as sub-tabs so both the
 * conversation and model configuration live in one place.
 */
export const AiScreen: React.FC = () => {
  const { t } = useTranslation();
  return (
    <div style={{ height: '100%', display: 'flex', flexDirection: 'column' }}>
      <Tabs
        defaultActiveKey="chat"
        style={{ height: '100%' }}
        items={[
          { key: 'chat', label: t('ai.tab.chat'), children: <ChatView /> },
          { key: 'endpoints', label: t('ai.tab.endpoints'), children: <AiSettings /> },
        ]}
      />
    </div>
  );
};

export default AiScreen;
