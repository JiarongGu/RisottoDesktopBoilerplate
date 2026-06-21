import React from 'react';
import classNames from 'classnames';
import './Spinner.css';

export interface SpinnerProps {
  /** Diameter in px. */
  size?: number;
  className?: string;
  label?: string;
}

/**
 * L1 atom: an indeterminate loading spinner. Pure CSS, no antd.
 */
export const Spinner: React.FC<SpinnerProps> = ({ size = 20, className, label }) => (
  <span className={classNames('vc-spinner', className)} role="status" aria-label={label ?? 'Loading'}>
    <span className="vc-spinner__ring" style={{ width: size, height: size }} />
    {label && <span className="vc-spinner__label">{label}</span>}
  </span>
);
