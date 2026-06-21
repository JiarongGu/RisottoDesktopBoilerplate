import React, { useRef, useState } from 'react';
import classNames from 'classnames';
import './Tooltip.css';

export interface TooltipProps {
  /** The hover text. If empty/undefined, the child is rendered with no tooltip. */
  label?: React.ReactNode;
  /** Which side of the child the bubble appears on. Default 'top'; use 'bottom' for top toolbars. */
  placement?: 'top' | 'bottom';
  /** Horizontal alignment. 'end' right-aligns the bubble to the trigger (use for right-edge buttons
   *  so it doesn't clip off the window). Default 'center'. */
  align?: 'start' | 'center' | 'end';
  /** Hover delay before showing (ms). */
  delay?: number;
  children: React.ReactNode;
  className?: string;
}

/**
 * L1 — pure visual. Tooltip matching the design system (dark surface, sharp radius, 12px text,
 * subtle border, quick fade). Wraps a trigger; shows a positioned bubble on hover/focus.
 * No data binding, no store/IPC.
 */
export const Tooltip: React.FC<TooltipProps> = ({
  label,
  placement = 'top',
  align = 'center',
  delay = 350,
  children,
  className,
}) => {
  const [open, setOpen] = useState(false);
  const timer = useRef<ReturnType<typeof setTimeout> | undefined>(undefined);

  if (label === undefined || label === null || label === '') return <>{children}</>;

  const show = () => {
    timer.current = setTimeout(() => setOpen(true), delay);
  };
  const hide = () => {
    if (timer.current) clearTimeout(timer.current);
    setOpen(false);
  };

  return (
    <span
      className={classNames('vc-tooltip', className)}
      onMouseEnter={show}
      onMouseLeave={hide}
      onFocusCapture={show}
      onBlurCapture={hide}
    >
      {children}
      {open && (
        <span
          role="tooltip"
          className={classNames('vc-tooltip__bubble', `vc-tooltip__bubble--${placement}`, {
            'vc-tooltip__bubble--align-end': align === 'end',
            'vc-tooltip__bubble--align-start': align === 'start',
          })}
        >
          {label}
        </span>
      )}
    </span>
  );
};
