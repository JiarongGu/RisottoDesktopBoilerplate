/**
 * Settings operations — business logic for global settings.
 * Calls the typed IPC client, updates the store, and surfaces errors/notifications.
 */
import { useSettingsStore } from "../store/settingsStore";
import { logger } from "../../../shared/utils/logger";
import { notification } from "../../../shared/utils/notification";
import { handleError } from "../../../shared/utils/errorHandler";
import { settingsService } from "../../../shared/services/ipc";
import { executeWithDelayedLoading } from "../../../shared/utils/delayedLoading";

/**
 * Load global settings from backend. Called on app init / settings view mount.
 */
export async function loadGlobalSettings(): Promise<void> {
  const { setGlobalSettings, setGlobalSettingsLoading, setLogLevel, setError } =
    useSettingsStore.getState();

  executeWithDelayedLoading(
    async () => {
      setError(undefined);
      try {
        const settings = await settingsService.getGlobalSettings();
        setGlobalSettings(settings);
        setLogLevel(settings?.logLevel || logger.getCurrentLevelName());
      } catch (error: unknown) {
        logger.error("[settingsOperations] Failed to load global settings:", error);
        setError(error instanceof Error ? error.message : "Failed to load global settings");
        setLogLevel(logger.getCurrentLevelName());
        handleError(error);
      }
    },
    setGlobalSettingsLoading,
    200,
  );
}

/**
 * Update the log level (store + backend).
 */
export async function updateLogLevel(
  level: string,
  t: (key: string, params?: any) => string,
): Promise<void> {
  useSettingsStore.getState().setLogLevel(level);
  try {
    await settingsService.updateGlobalSetting("logLevel", level);
    notification.success(t("settings.notifications.logLevelChanged", { level }));
  } catch (error: unknown) {
    notification.error(t("settings.notifications.logLevelFailed"));
    logger.error("[settingsOperations] Failed to save log level:", error);
    handleError(error);
  }
}

/**
 * Reset saved window state (window re-centers on next restart).
 */
export async function resetWindowState(t: (key: string) => string): Promise<void> {
  try {
    await settingsService.resetWindowState();
    notification.success(t("settings.notifications.windowStateReset"));
  } catch (error: unknown) {
    notification.error(t("settings.notifications.windowStateResetFailed"));
    logger.error("[settingsOperations] Failed to reset window state:", error);
    handleError(error);
  }
}
