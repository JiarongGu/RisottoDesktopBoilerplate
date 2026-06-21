import React from 'react';
import { render } from '@testing-library/react';
import { PropMatrix } from '../PropMatrix';

// Plain stub atom — keeps the test off antd so it exercises only PropMatrix's grid logic.
const Stub: React.FC<{ variant?: string; tone?: string; children?: React.ReactNode }> = ({
  variant,
  tone,
  children,
}) => (
  <div data-testid="cell" data-variant={variant} data-tone={tone}>
    {children}
  </div>
);

describe('PropMatrix', () => {
  it('renders one cell per row × column combination', () => {
    const { getAllByTestId } = render(
      <PropMatrix
        component={Stub}
        sample="x"
        rows={{ prop: 'variant', values: ['solid', 'soft', 'outline'] }}
        cols={{ prop: 'tone', values: ['primary', 'danger'] }}
      />,
    );
    expect(getAllByTestId('cell')).toHaveLength(3 * 2);
  });

  it('passes the swept values down as the named props', () => {
    const { container } = render(
      <PropMatrix
        component={Stub}
        sample="x"
        rows={{ prop: 'variant', values: ['solid'] }}
        cols={{ prop: 'tone', values: ['danger'] }}
      />,
    );
    const cell = container.querySelector('[data-testid="cell"]');
    expect(cell?.getAttribute('data-variant')).toBe('solid');
    expect(cell?.getAttribute('data-tone')).toBe('danger');
  });

  it('renders column headers from the col axis', () => {
    const { getByText } = render(
      <PropMatrix
        component={Stub}
        cols={{ prop: 'tone', values: ['primary', 'success'] }}
      />,
    );
    expect(getByText('primary')).toBeTruthy();
    expect(getByText('success')).toBeTruthy();
  });

  it('renders a single row when only a column axis is given', () => {
    const { getAllByTestId } = render(
      <PropMatrix
        component={Stub}
        cols={{ prop: 'tone', values: ['a', 'b', 'c'] }}
      />,
    );
    expect(getAllByTestId('cell')).toHaveLength(3);
  });
});
