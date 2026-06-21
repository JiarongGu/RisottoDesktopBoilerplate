import { BaseModuleService } from '../baseModuleService';
import { UpdateInfo, UpdateState } from '../../types/update.types';
import { UpdateIpcRequests } from '../../types/ipc/updateIpcRequests';

/**
 * Type-safe IPC client for the UPDATE backend module (two-phase staged auto-update).
 * CHECK queries GitHub Releases; DOWNLOAD stages + verifies the release (applies on next launch).
 */
export class UpdateService extends BaseModuleService {
  constructor() {
    super('UPDATE');
  }

  async check(): Promise<UpdateInfo> {
    return this.sendTypedMessage<UpdateIpcRequests, UpdateInfo>('CHECK', undefined, {});
  }

  async download(downloadUrl: string, version: string): Promise<UpdateState> {
    return this.sendTypedMessage<UpdateIpcRequests, UpdateState>('DOWNLOAD', undefined, {
      downloadUrl,
      version,
    });
  }

  async getState(): Promise<UpdateState> {
    return this.sendTypedMessage<UpdateIpcRequests, UpdateState>('GET_STATE', undefined, {});
  }
}

export const updateService = new UpdateService();
