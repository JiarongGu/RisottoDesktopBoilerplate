import React from 'react';
import classNames from 'classnames';
import './Input.css';

export type InputSize = 'sm' | 'md';

export interface InputProps
  extends Omit<React.InputHTMLAttributes<HTMLInputElement>, 'size' | 'prefix'> {
  /** Control height — md = 28px (default), sm = 24px. Matches the L1 Button sizes. */
  inputSize?: InputSize;
  /** Leading adornment (icon or text). */
  prefix?: React.ReactNode;
  /** Trailing adornment (icon or text). */
  suffix?: React.ReactNode;
  /** Show an error (red) border. */
  invalid?: boolean;
  /** Monospace text (e.g. for regex / URLs). */
  mono?: boolean;
  className?: string;
}

/**
 * L1 — pure visual. Text input: a native <input> styled to the design system (compact 28/24px,
 * sharp radius, 14px, accent focus ring). Forwards value/onChange/ref so it drops into an AntD
 * <Form.Item> unchanged. No data binding, no store/IPC.
 */
export const Input = React.forwardRef<HTMLInputElement, InputProps>(
  (
    { inputSize = 'md', prefix, suffix, invalid = false, mono = false, className, value, onChange, ...rest },
    ref,
  ) => {
    // When controlled (onChange present, e.g. injected by an AntD Form.Item), coerce an undefined
    // value to '' so React doesn't flip the input between uncontrolled→controlled (a console warning).
    const v = onChange !== undefined && value === undefined ? '' : value;
    return (
      <span
        className={classNames(
          'vc-input',
          `vc-input--${inputSize}`,
          { 'vc-input--invalid': invalid, 'vc-input--disabled': rest.disabled },
          className,
        )}
      >
        {prefix && <span className="vc-input__affix">{prefix}</span>}
        <input
          ref={ref}
          className={classNames('vc-input__field', { 'vc-input__field--mono': mono })}
          value={v}
          onChange={onChange}
          {...rest}
        />
        {suffix && <span className="vc-input__affix">{suffix}</span>}
      </span>
    );
  },
);
Input.displayName = 'Input';
