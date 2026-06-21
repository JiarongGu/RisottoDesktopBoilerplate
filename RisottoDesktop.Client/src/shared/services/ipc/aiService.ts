import { BaseModuleService } from '../baseModuleService';
import { AiEndpoint, ChatRequest, SaveEndpointRequest } from '../../types/ai.types';
import { AiIpcRequests } from '../../types/ipc/aiIpcRequests';

/**
 * Type-safe IPC client for the AI backend module. Chat tokens stream back as AI.STREAM_DELTA events
 * (subscribe via eventBus); SEND just dispatches the turn and returns an ack.
 */
export class AiService extends BaseModuleService {
  constructor() {
    super('AI');
  }

  async listEndpoints(): Promise<AiEndpoint[]> {
    return this.sendTypedArray<AiIpcRequests, AiEndpoint>('LIST_ENDPOINTS', undefined, {});
  }

  async saveEndpoint(endpoint: SaveEndpointRequest): Promise<AiEndpoint> {
    return this.sendTypedMessage<AiIpcRequests, AiEndpoint>('SAVE_ENDPOINT', undefined, { endpoint });
  }

  async deleteEndpoint(id: string): Promise<boolean> {
    return this.sendTypedBoolean<AiIpcRequests>('DELETE_ENDPOINT', undefined, { id });
  }

  async send(request: ChatRequest): Promise<{ dispatched: boolean; conversationId: string }> {
    return this.sendTypedMessage<AiIpcRequests, { dispatched: boolean; conversationId: string }>(
      'SEND',
      undefined,
      { request },
    );
  }
}

export const aiService = new AiService();
