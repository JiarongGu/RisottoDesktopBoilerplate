import React from 'react';
import classNames from 'classnames';
import { LoadingOutlined } from '@ant-design/icons';
import { Tooltip } from '../Tooltip/Tooltip';
import './Button.css';

export type ButtonVariant = 'solid' | 'soft' | 'outline' | 'ghost' | 'text';
export type ButtonTone = 'primary' | 'neutral' | 'danger' | 'success';
export type ButtonSize = 'sm' | 'md';

export interface ButtonProps {
  variant?: ButtonVariant;
  tone?: ButtonTone;
  size?: ButtonSize;
  icon?: React.ReactNode;
  /** Icon after the label. */
  iconRight?: React.ReactNode;
  loading?: boolean;
  disabled?: boolean;
  /** Full-width. */
  block?: boolean;
  type?: 'button' | 'submit';
  onClick?: (e: React.MouseEvent) => void;
  children?: React.ReactNode;
  title?: string;
  ariaLabel?: string;
  /** Styled L1 hover tooltip (preferred over the native `title`). */
  tooltip?: React.ReactNode;
  /** Tooltip side — default 'bottom' (most toolbars sit at the top of the view). */
  tooltipPlacement?: 'top' | 'bottom';
  /** Tooltip horizontal align — 'end' for right-edge buttons so the bubble doesn't clip off-window. */
  tooltipAlign?: 'start' | 'center' | 'end';
  className?: string;
}

/**
 * L1 — pure visual. The button: variant × tone × size, theme-token driven. A native button
 * (not Ant Design) for full visual control. No data binding, no store/IPC.
 */
export const Button: React.FC<ButtonProps> = ({
  variant = 'solid',
  tone = 'primary',
  size = 'md',
  icon,
  iconRight,
  loading = false,
  disabled = false,
  block = false,
  type = 'button',
  onClick,
  children,
  title,
  ariaLabel,
  tooltip,
  tooltipPlacement = 'bottom',
  tooltipAlign = 'center',
  className,
}) => {
  const iconOnly = icon !== undefined && children === undefined && iconRight === undefined;
  const btn = (
    <button
      type={type}
      className={classNames(
        'vc-btn',
        `vc-btn--${variant}`,
        `vc-btn--${tone}`,
        `vc-btn--${size}`,
        {
          'vc-btn--block': block,
          'vc-btn--icon-only': iconOnly,
          'vc-btn--loading': loading,
        },
        className,
      )}
      disabled={disabled || loading}
      onClick={onClick}
      title={title}
      aria-label={ariaLabel}
    >
      {loading ? (
        <LoadingOutlined className="vc-btn__spin" />
      ) : (
        icon && <span className="vc-btn__icon">{icon}</span>
      )}
      {children !== undefined && <span className="vc-btn__label">{children}</span>}
      {iconRight && <span className="vc-btn__icon">{iconRight}</span>}
    </button>
  );
  return tooltip ? (
    <Tooltip label={tooltip} placement={tooltipPlacement} align={tooltipAlign}>
      {btn}
    </Tooltip>
  ) : (
    btn
  );
};
