/**
 * SettingsProvider — loads global settings on mount and keeps them fresh.
 *
 * Loaded BEFORE AppLoader in the provider hierarchy so settings are available
 * (and the theme is correct) before the app UI renders.
 */
import React, { useEffect } from 'react';
import { eventBus, Module, SettingsEventType } from '../services/eventBus';
import * as settingsOps from '../../modules/setting/operations/settingsOperations';
import logger from '../utils/logger';

interface SettingsProviderProps {
  children: React.ReactNode;
}

export const SettingsProvider: React.FC<SettingsProviderProps> = ({ children }) => {
  // Load global settings once on mount.
  useEffect(() => {
    void settingsOps.loadGlobalSettings();
  }, []);

  // Reload when the backend reports a settings change.
  useEffect(() => {
    const unsubscribe = eventBus.subscribe(
      Module.SETTING,
      SettingsEventType.GLOBAL_SETTINGS_CHANGED,
      () => {
        logger.info('[SettingsProvider] Global settings changed, reloading...');
        void settingsOps.loadGlobalSettings();
      },
    );
    return () => unsubscribe();
  }, []);

  return <>{children}</>;
};
