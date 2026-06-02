import React from "react";
import classNames from "classnames";
import { Layout, Button } from "antd";
import {
  FileTextOutlined,
  SettingOutlined,
} from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import "./AppHeader.css";

const { Header } = Layout;

interface AppHeaderProps {
  selectedTab?: string;
  onTabChange?: (tab: string) => void;
}

interface TabItem {
  key: string;
  icon: React.ReactNode;
  label: string;
}

export const AppHeader: React.FC<AppHeaderProps> = ({
  selectedTab,
  onTabChange,
}) => {
  const { t } = useTranslation();

  const tabs: TabItem[] = [
    { key: "notes", icon: <FileTextOutlined />, label: t("header.tabs.notes") },
    {
      key: "settings",
      icon: <SettingOutlined />,
      label: t("header.tabs.settings"),
    },
  ];

  return (
    <Header className="app-header">
      {selectedTab && onTabChange && (
        <div className="app-header-tabs">
          {tabs.map((tab) => {
            const isSelected = selectedTab === tab.key;

            return (
              <Button
                key={tab.key}
                type="text"
                icon={tab.icon}
                onClick={() => onTabChange(tab.key)}
                className={classNames("app-header-tab", {
                  "app-header-tab-selected": isSelected,
                })}
              >
                {tab.label}
              </Button>
            );
          })}
        </div>
      )}
    </Header>
  );
};
