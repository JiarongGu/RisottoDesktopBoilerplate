/**
 * AI domain types — mirror of RisottoDesktop.Modules.Ai.Models.
 * Cloud-first chat: streamed via AI events (see eventBus Module.AI).
 */

// camelCase (backend uses plain string constants).
export type AiProviderKind = 'anthropic' | 'openAiCompatible';
export type ChatRole = 'system' | 'user' | 'assistant';

export interface ChatMessage {
  role: ChatRole;
  content: string;
}

export interface AiEndpoint {
  id: string;
  name: string;
  providerKind: AiProviderKind;
  baseUrl: string;
  model: string;
  /** True if an API key is stored (the key itself never leaves the backend). */
  hasApiKey: boolean;
}

export interface SaveEndpointRequest {
  id?: string;
  name: string;
  providerKind: AiProviderKind;
  baseUrl: string;
  model: string;
  /** Plaintext key; empty leaves an existing key unchanged. */
  apiKey?: string;
}

export interface ChatRequest {
  conversationId: string;
  endpointId: string;
  messages: ChatMessage[];
}

/** Payload of AI.STREAM_DELTA. */
export interface AiStreamDelta {
  conversationId: string;
  text: string;
}

/** Payload of AI.STREAM_DONE / STREAM_ERROR. */
export interface AiStreamEnd {
  conversationId: string;
  error?: string;
}
