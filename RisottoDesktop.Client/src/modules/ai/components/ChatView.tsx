import React, { useEffect, useRef, useState } from 'react';
import { Select, Button, Empty } from 'antd';
import { SendOutlined, ClearOutlined } from '@ant-design/icons';
import { useTranslation } from 'react-i18next';
import { aiService } from '../../../shared/services/ipc';
import { eventBus, Module, AiEventType } from '../../../shared/services/eventBus';
import { useAiStore } from '../store/aiStore';
import { handleError } from '../../../shared/utils/errorHandler';
import './ChatView.css';

/**
 * AI chat (cloud-first). Sends a turn via AI/SEND; assistant tokens stream back as AI.STREAM_DELTA
 * events into the store. Endpoints are configured in the AI Settings view.
 */
export const ChatView: React.FC = () => {
  const { t } = useTranslation();
  const {
    endpoints, selectedEndpointId, setEndpoints, setSelectedEndpointId,
    conversationId, messages, streaming, isStreaming,
    addMessage, startStreaming, appendDelta, finishStreaming, resetConversation,
  } = useAiStore();
  const [input, setInput] = useState('');
  const scrollRef = useRef<HTMLDivElement>(null);

  // Load endpoints once.
  useEffect(() => {
    aiService.listEndpoints().then(setEndpoints).catch(handleError);
  }, [setEndpoints]);

  // Subscribe to streaming events for the current conversation.
  useEffect(() => {
    const offDelta = eventBus.subscribe(Module.AI, AiEventType.STREAM_DELTA, (e) => {
      if (e.payload?.conversationId === conversationId) appendDelta(e.payload.text);
    });
    const offDone = eventBus.subscribe(Module.AI, AiEventType.STREAM_DONE, (e) => {
      if (e.payload?.conversationId === conversationId) finishStreaming();
    });
    const offErr = eventBus.subscribe(Module.AI, AiEventType.STREAM_ERROR, (e) => {
      if (e.payload?.conversationId === conversationId) {
        finishStreaming();
        if (e.payload.error) handleError(new Error(e.payload.error));
      }
    });
    return () => {
      offDelta();
      offDone();
      offErr();
    };
  }, [conversationId, appendDelta, finishStreaming]);

  // Auto-scroll on new content.
  useEffect(() => {
    scrollRef.current?.scrollTo({ top: scrollRef.current.scrollHeight });
  }, [messages, streaming]);

  const send = async () => {
    const text = input.trim();
    if (!text || !selectedEndpointId || isStreaming) return;
    addMessage({ role: 'user', content: text });
    setInput('');
    startStreaming();
    try {
      const all = [...useAiStore.getState().messages];
      await aiService.send({ conversationId, endpointId: selectedEndpointId, messages: all });
    } catch (e) {
      finishStreaming();
      handleError(e);
    }
  };

  return (
    <div className="ai-chat">
      <div className="ai-chat__toolbar">
        <Select
          className="ai-chat__endpoint"
          placeholder={t('ai.selectEndpoint')}
          value={selectedEndpointId}
          onChange={setSelectedEndpointId}
          options={endpoints.map((e) => ({ value: e.id, label: `${e.name} · ${e.model}` }))}
          size="small"
        />
        <Button size="small" icon={<ClearOutlined />} onClick={resetConversation}>
          {t('ai.newChat')}
        </Button>
      </div>

      <div className="ai-chat__messages" ref={scrollRef}>
        {messages.length === 0 && !streaming ? (
          <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('ai.empty')} />
        ) : (
          <>
            {messages.map((m, i) => (
              <div key={i} className={`ai-chat__msg ai-chat__msg--${m.role}`}>
                <div className="ai-chat__msg-role">{m.role}</div>
                <div className="ai-chat__msg-content">{m.content}</div>
              </div>
            ))}
            {isStreaming && (
              <div className="ai-chat__msg ai-chat__msg--assistant">
                <div className="ai-chat__msg-role">assistant</div>
                <div className="ai-chat__msg-content">{streaming || '…'}</div>
              </div>
            )}
          </>
        )}
      </div>

      <div className="ai-chat__composer">
        <textarea
          className="ai-chat__input"
          value={input}
          placeholder={endpoints.length ? t('ai.placeholder') : t('ai.noEndpoints')}
          disabled={!selectedEndpointId}
          onChange={(e) => setInput(e.target.value)}
          onKeyDown={(e) => {
            if (e.key === 'Enter' && !e.shiftKey) {
              e.preventDefault();
              void send();
            }
          }}
          rows={2}
        />
        <Button
          type="primary"
          icon={<SendOutlined />}
          loading={isStreaming}
          disabled={!selectedEndpointId || !input.trim()}
          onClick={send}
        >
          {t('ai.send')}
        </Button>
      </div>
    </div>
  );
};

export default ChatView;
