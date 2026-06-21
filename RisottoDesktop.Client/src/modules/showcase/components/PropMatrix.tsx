import React from 'react';
import classNames from 'classnames';
import './PropMatrix.css';

/**
 * One axis of variation: a prop name and the values to sweep it across.
 * Pass `{ label, value }` pairs when the value isn't display-friendly (objects, booleans).
 */
export interface PropAxis {
  prop: string;
  values: Array<unknown | { label: string; value: unknown }>;
}

interface PropMatrixProps<P extends object> {
  /** Section heading (usually the component name). */
  title?: string;
  /** The atom under test. */
  component: React.ComponentType<P>;
  /** Props applied to every rendered instance. */
  baseProps?: Partial<P>;
  /** Children handed to every instance (e.g. button label). */
  sample?: React.ReactNode;
  /** Varied down the grid (one labelled row per value). */
  rows?: PropAxis;
  /** Varied across the grid (one labelled column per value). */
  cols?: PropAxis;
  /** Render cells on a dark backing — for atoms meant to sit on artwork/media. */
  onMedia?: boolean;
  className?: string;
}

interface NormalizedValue {
  label: string;
  value: unknown;
}

function normalize(values: PropAxis['values']): NormalizedValue[] {
  return values.map((v) =>
    v !== null && typeof v === 'object' && 'value' in (v as object)
      ? (v as NormalizedValue)
      : { label: String(v), value: v },
  );
}

/**
 * Generic prop-matrix harness — renders a single component across one or two prop axes in a
 * labelled grid, so every variant (and every row×col combination) is visible at once. Storybook-lite
 * for the L1 visual library; pure and props-only (no IPC/state/events), it lives in the dev-only
 * Showcase tab. See .claude/rules/ui-component-layers.md.
 */
export function PropMatrix<P extends object>({
  title,
  component: Component,
  baseProps,
  sample,
  rows,
  cols,
  onMedia,
  className,
}: PropMatrixProps<P>): React.ReactElement {
  const rowValues = rows ? normalize(rows.values) : [{ label: '', value: undefined }];
  const colValues = cols ? normalize(cols.values) : [{ label: '', value: undefined }];

  const buildProps = (rv: NormalizedValue, cv: NormalizedValue): P => {
    const props: Record<string, unknown> = { ...(baseProps as object) };
    if (rows) props[rows.prop] = rv.value;
    if (cols) props[cols.prop] = cv.value;
    return props as P;
  };

  return (
    <section className={classNames('prop-matrix', { 'prop-matrix--on-media': onMedia }, className)}>
      {title && <h3 className="prop-matrix__title">{title}</h3>}

      <div className="prop-matrix__grid">
        {/* Column header row (only when a column axis is present). */}
        {cols && (
          <div className="prop-matrix__head-row">
            <div className="prop-matrix__corner">
              {rows ? `${rows.prop} \\ ${cols.prop}` : cols.prop}
            </div>
            {colValues.map((cv) => (
              <div key={cv.label} className="prop-matrix__col-head">{cv.label}</div>
            ))}
          </div>
        )}

        {rowValues.map((rv) => (
          <div key={rv.label || 'row'} className="prop-matrix__row">
            {rows && <div className="prop-matrix__row-head">{rv.label}</div>}
            {colValues.map((cv) => (
              <div key={cv.label || 'cell'} className="prop-matrix__cell">
                <Component {...buildProps(rv, cv)}>{sample}</Component>
              </div>
            ))}
          </div>
        ))}
      </div>
    </section>
  );
}

export default PropMatrix;
