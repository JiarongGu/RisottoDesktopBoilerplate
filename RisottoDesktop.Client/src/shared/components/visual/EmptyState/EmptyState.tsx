import React from 'react';
import classNames from 'classnames';
import './EmptyState.css';

export interface EmptyStateProps {
  /** Optional icon/illustration node. */
  icon?: React.ReactNode;
  title?: React.ReactNode;
  description?: React.ReactNode;
  /** Optional action (e.g. a Button). */
  action?: React.ReactNode;
  className?: string;
}

/**
 * L1 atom: a "no data" / empty placeholder. Pure presentational — build hero/landing screens with
 * this rather than antd's <Empty> (per ui-design-rules).
 */
export const EmptyState: React.FC<EmptyStateProps> = ({ icon, title, description, action, className }) => (
  <div className={classNames('vc-empty', className)}>
    {icon && <div className="vc-empty__icon">{icon}</div>}
    {title && <div className="vc-empty__title">{title}</div>}
    {description && <div className="vc-empty__desc">{description}</div>}
    {action && <div className="vc-empty__action">{action}</div>}
  </div>
);
