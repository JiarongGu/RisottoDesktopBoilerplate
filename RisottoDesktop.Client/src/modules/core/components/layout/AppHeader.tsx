import React from "react";
import classNames from "classnames";
import { Layout, Button } from "antd";
import {
  FileTextOutlined,
  SettingOutlined,
  DatabaseOutlined,
  UnorderedListOutlined,
  BugOutlined,
  AppstoreOutlined,
  MessageOutlined,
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
    { key: "chat", icon: <MessageOutlined />, label: t("header.tabs.chat") },
    { key: "tasks", icon: <UnorderedListOutlined />, label: t("header.tabs.tasks") },
    { key: "database", icon: <DatabaseOutlined />, label: t("header.tabs.database") },
    // DevTools tab is dev-only (the interceptor it reads is only installed in dev).
    ...(import.meta.env.DEV
      ? [
          { key: "devtools", icon: <BugOutlined />, label: t("header.tabs.devtools") },
          { key: "showcase", icon: <AppstoreOutlined />, label: t("header.tabs.showcase") },
        ]
      : []),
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
