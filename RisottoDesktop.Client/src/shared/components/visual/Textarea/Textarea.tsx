import React from 'react';
import classNames from 'classnames';
import './Textarea.css';

export interface TextareaProps
  extends Omit<React.TextareaHTMLAttributes<HTMLTextAreaElement>, 'size'> {
  /** Show an error (red) border. */
  invalid?: boolean;
  /** Monospace text. */
  mono?: boolean;
  /** Disable manual resize (auto = native). */
  resize?: 'none' | 'vertical' | 'both';
  className?: string;
}

/**
 * L1 — pure visual. A native <textarea> styled to the design system (sharp radius, 14px, accent
 * focus ring). Forwards value/onChange/ref so it drops into an AntD <Form.Item> unchanged.
 * No data binding, no store/IPC.
 */
export const Textarea = React.forwardRef<HTMLTextAreaElement, TextareaProps>(
  ({ invalid = false, mono = false, resize = 'vertical', className, value, onChange, ...rest }, ref) => {
    const v = onChange !== undefined && value === undefined ? '' : value;
    return (
      <textarea
        ref={ref}
        className={classNames(
          'vc-textarea',
          {
            'vc-textarea--invalid': invalid,
            'vc-textarea--mono': mono,
            'vc-textarea--disabled': rest.disabled,
          },
          className,
        )}
        style={{ resize }}
        value={v}
        onChange={onChange}
        {...rest}
      />
    );
  },
);
Textarea.displayName = 'Textarea';
