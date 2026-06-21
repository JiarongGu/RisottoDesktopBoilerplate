import React from 'react';
import classNames from 'classnames';
import './Card.css';

export interface CardProps {
  /** Optional header content (title row). */
  title?: React.ReactNode;
  /** Optional actions rendered at the right of the header. */
  extra?: React.ReactNode;
  /** Hover affordance + pointer cursor. */
  interactive?: boolean;
  className?: string;
  onClick?: () => void;
  children?: React.ReactNode;
}

/**
 * L1 atom: a surface container with an optional header. Pure — props in, callbacks out.
 */
export const Card: React.FC<CardProps> = ({ title, extra, interactive, className, onClick, children }) => (
  <div
    className={classNames('vc-card', { 'vc-card--interactive': interactive }, className)}
    onClick={onClick}
  >
    {(title || extra) && (
      <div className="vc-card__header">
        <div className="vc-card__title">{title}</div>
        {extra && <div className="vc-card__extra">{extra}</div>}
      </div>
    )}
    <div className="vc-card__body">{children}</div>
  </div>
);
