/**
 * AI chat store — Zustand + immer. Holds the current conversation's messages, the streaming
 * assistant buffer, and the configured endpoints. The chat view subscribes; the AI event bridge
 * appends streamed deltas.
 */
import { create } from 'zustand';
import { immer } from 'zustand/middleware/immer';
import { AiEndpoint, ChatMessage } from '../../../shared/types/ai.types';

export interface AiState {
  endpoints: AiEndpoint[];
  selectedEndpointId: string | undefined;
  conversationId: string;
  messages: ChatMessage[];
  /** Live assistant text while a turn is streaming (empty when idle). */
  streaming: string;
  isStreaming: boolean;

  setEndpoints: (endpoints: AiEndpoint[]) => void;
  setSelectedEndpointId: (id: string | undefined) => void;
  addMessage: (message: ChatMessage) => void;
  startStreaming: () => void;
  appendDelta: (text: string) => void;
  finishStreaming: () => void;
  resetConversation: () => void;
}

const newConversationId = () => `c-${Math.round(performance.now())}-${Math.floor(performance.timeOrigin)}`;

export const useAiStore = create<AiState>()(
  immer((set) => ({
    endpoints: [],
    selectedEndpointId: undefined,
    conversationId: newConversationId(),
    messages: [],
    streaming: '',
    isStreaming: false,

    setEndpoints: (endpoints) =>
      set((state) => {
        state.endpoints = endpoints;
        if (!state.selectedEndpointId && endpoints.length > 0) {
          state.selectedEndpointId = endpoints[0].id;
        }
      }),

    setSelectedEndpointId: (id) =>
      set((state) => {
        state.selectedEndpointId = id;
      }),

    addMessage: (message) =>
      set((state) => {
        state.messages.push(message);
      }),

    startStreaming: () =>
      set((state) => {
        state.isStreaming = true;
        state.streaming = '';
      }),

    appendDelta: (text) =>
      set((state) => {
        state.streaming += text;
      }),

    finishStreaming: () =>
      set((state) => {
        if (state.streaming) {
          state.messages.push({ role: 'assistant', content: state.streaming });
        }
        state.streaming = '';
        state.isStreaming = false;
      }),

    resetConversation: () =>
      set((state) => {
        state.conversationId = newConversationId();
        state.messages = [];
        state.streaming = '';
        state.isStreaming = false;
      }),
  })),
);
