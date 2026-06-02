import React from "react";
import { GlobalSettingsTab } from "./GlobalSettingsTab";
import "./SettingsView.css";

/**
 * Settings view. The boilerplate has a single global-settings tab.
 * Add more tabs (e.g. a profile tab) here when you grow the app.
 */
export const SettingsView: React.FC = () => {
  return (
    <div className={"settings-view-container"}>
      <div className={"settings-view-content-wrapper"}>
        <GlobalSettingsTab />
      </div>
    </div>
  );
};
