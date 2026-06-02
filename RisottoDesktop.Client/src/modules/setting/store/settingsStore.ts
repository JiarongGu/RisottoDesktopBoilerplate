/**
 * Settings store (Zustand + immer).
 *
 * Holds the app's GLOBAL settings (theme, language, log level). When you add a
 * profile system later, profile-scoped settings would live in their own store
 * (or a per-profile slice), keeping this one purely global.
 */
import { create } from 'zustand';
import { immer } from 'zustand/middleware/immer';
import { GlobalSettings } from '../../../shared/services/ipc';

export interface SettingsState {
  globalSettings: GlobalSettings | undefined;
  globalSettingsLoading: boolean;
  logLevel: string;
  error: string | undefined;

  setGlobalSettings: (settings: GlobalSettings | undefined) => void;
  setGlobalSettingsLoading: (loading: boolean) => void;
  setLogLevel: (level: string) => void;
  setError: (error: string | undefined) => void;
  reset: () => void;
}

const initialState = {
  globalSettings: undefined as GlobalSettings | undefined,
  globalSettingsLoading: false,
  logLevel: 'info',
  error: undefined as string | undefined,
};

export const useSettingsStore = create<SettingsState>()(
  immer((set) => ({
    ...initialState,

    setGlobalSettings: (settings) =>
      set((state) => {
        state.globalSettings = settings;
        if (settings?.logLevel) {
          state.logLevel = settings.logLevel;
        }
      }),

    setGlobalSettingsLoading: (loading) =>
      set((state) => {
        state.globalSettingsLoading = loading;
      }),

    setLogLevel: (level) =>
      set((state) => {
        state.logLevel = level;
      }),

    setError: (error) =>
      set((state) => {
        state.error = error;
      }),

    reset: () => set(initialState),
  })),
);
