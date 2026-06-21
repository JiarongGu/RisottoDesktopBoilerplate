import React from 'react';
import classNames from 'classnames';
import './Badge.css';

export type BadgeTone = 'neutral' | 'primary' | 'success' | 'warning' | 'danger';

export interface BadgeProps {
  tone?: BadgeTone;
  className?: string;
  children?: React.ReactNode;
}

/**
 * L1 atom: a small status/count pill. Pure presentational.
 */
export const Badge: React.FC<BadgeProps> = ({ tone = 'neutral', className, children }) => (
  <span className={classNames('vc-badge', `vc-badge--${tone}`, className)}>{children}</span>
);
