/**
 * NotesView — the example feature UI for the boilerplate.
 *
 * Demonstrates the full frontend stack:
 *  - reading state from a Zustand store with selectors
 *  - calling operations (which call typed IPC) on user actions
 *  - subscribing to backend push events via useEventSubscription
 *  - i18n via react-i18next
 *
 * Delete this module and build your own — the patterns transfer directly.
 */
import React, { useEffect, useMemo, useState } from 'react';
import { Button, Input, List, Empty, Typography, Space, Popconfirm } from 'antd';
import { PlusOutlined, DeleteOutlined, SaveOutlined } from '@ant-design/icons';
import { useTranslation } from 'react-i18next';
import { useNoteStore } from '../store/noteStore';
import { loadNotes, createNote, updateNote, deleteNote } from '../operations/noteOperations';
import { useEventSubscription } from '../../../shared/hooks/useEventSubscription';
import { Module, NoteEventType } from '../../../shared/services/eventBus';
import './NotesView.css';

const { TextArea } = Input;
const { Title, Text } = Typography;

export const NotesView: React.FC = () => {
  const { t } = useTranslation();

  const notes = useNoteStore((s) => s.notes);
  const loading = useNoteStore((s) => s.loading);
  const selectedNoteId = useNoteStore((s) => s.selectedNoteId);
  const setSelectedNoteId = useNoteStore((s) => s.setSelectedNoteId);
  const upsertNote = useNoteStore((s) => s.upsertNote);
  const removeNote = useNoteStore((s) => s.removeNote);

  const [draftTitle, setDraftTitle] = useState('');
  const [draftContent, setDraftContent] = useState('');

  const selectedNote = useMemo(
    () => notes.find((n) => n.id === selectedNoteId),
    [notes, selectedNoteId],
  );

  // Initial load
  useEffect(() => {
    loadNotes();
  }, []);

  // Keep the editor in sync with the selected note
  useEffect(() => {
    setDraftTitle(selectedNote?.title ?? '');
    setDraftContent(selectedNote?.content ?? '');
  }, [selectedNote]);

  // Backend push events keep every window in sync (event-driven UI).
  useEventSubscription(Module.NOTE, NoteEventType.CREATED, (note) => { if (note) upsertNote(note); });
  useEventSubscription(Module.NOTE, NoteEventType.UPDATED, (note) => { if (note) upsertNote(note); });
  useEventSubscription(Module.NOTE, NoteEventType.DELETED, (payload) => { if (payload) removeNote(payload.id); });

  const handleNew = () => {
    setSelectedNoteId(undefined);
    setDraftTitle('');
    setDraftContent('');
  };

  const handleSave = async () => {
    if (selectedNote) {
      await updateNote(selectedNote.id, draftTitle, draftContent);
    } else {
      await createNote(draftTitle, draftContent);
    }
  };

  const handleDelete = async (id: string) => {
    await deleteNote(id);
  };

  return (
    <div className="notes-view">
      <div className="notes-list-panel">
        <div className="notes-list-header">
          <Title level={5} style={{ margin: 0 }}>{t('note.title')}</Title>
          <Button type="primary" size="small" icon={<PlusOutlined />} onClick={handleNew}>
            {t('note.new')}
          </Button>
        </div>
        <List
          loading={loading}
          dataSource={notes}
          locale={{ emptyText: <Empty description={t('note.empty')} /> }}
          renderItem={(note) => (
            <List.Item
              className={note.id === selectedNoteId ? 'notes-list-item selected' : 'notes-list-item'}
              onClick={() => setSelectedNoteId(note.id)}
              actions={[
                <Popconfirm
                  key="del"
                  title={t('note.confirmDelete')}
                  onConfirm={(e) => { e?.stopPropagation(); handleDelete(note.id); }}
                  okText={t('common.yes')}
                  cancelText={t('common.no')}
                >
                  <Button
                    type="text"
                    danger
                    size="small"
                    icon={<DeleteOutlined />}
                    onClick={(e) => e.stopPropagation()}
                  />
                </Popconfirm>,
              ]}
            >
              <List.Item.Meta
                title={note.title || t('note.untitled')}
                description={<Text type="secondary" ellipsis>{note.content}</Text>}
              />
            </List.Item>
          )}
        />
      </div>

      <div className="notes-editor-panel">
        <Space direction="vertical" style={{ width: '100%' }} size="middle">
          <Input
            placeholder={t('note.titlePlaceholder')}
            value={draftTitle}
            onChange={(e) => setDraftTitle(e.target.value)}
          />
          <TextArea
            placeholder={t('note.contentPlaceholder')}
            value={draftContent}
            onChange={(e) => setDraftContent(e.target.value)}
            autoSize={{ minRows: 12 }}
          />
          <Button type="primary" icon={<SaveOutlined />} onClick={handleSave}>
            {selectedNote ? t('note.save') : t('note.create')}
          </Button>
        </Space>
      </div>
    </div>
  );
};
