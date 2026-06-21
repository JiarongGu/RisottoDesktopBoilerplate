import React, { useState } from 'react';
import {
  Button,
  Input,
  Textarea,
  Tooltip,
  Card,
  Badge,
  Spinner,
  EmptyState,
} from '../../../shared/components/visual';
import { PropMatrix } from './PropMatrix';
import './ShowcaseView.css';

/**
 * Component showcase (dev-only "Components" tab) — renders every L1 atom in its states so the
 * visual library is browsable and serves as a visual-regression surface for the CDP toolkit.
 * As you add atoms to shared/components/visual, add a section here.
 */
export const ShowcaseView: React.FC = () => {
  const [text, setText] = useState('');

  return (
    <div className="showcase">
      <h2 className="showcase__heading">Component Library (L1 atoms)</h2>

      <Section title="Button">
        <div className="showcase__row">
          <Button variant="solid" tone="primary">Solid</Button>
          <Button variant="soft" tone="primary">Soft</Button>
          <Button variant="outline" tone="neutral">Outline</Button>
          <Button variant="ghost" tone="neutral">Ghost</Button>
          <Button variant="text" tone="primary">Text</Button>
          <Button variant="solid" tone="danger">Danger</Button>
          <Button variant="solid" tone="primary" size="sm">Small</Button>
        </div>
      </Section>

      <Section title="Input / Textarea">
        <div className="showcase__col">
          <Input placeholder="Type here…" value={text} onChange={(e) => setText(e.target.value)} />
          <Textarea placeholder="Multi-line…" rows={3} />
        </div>
      </Section>

      <Section title="Badge">
        <div className="showcase__row">
          <Badge tone="neutral">Neutral</Badge>
          <Badge tone="primary">Primary</Badge>
          <Badge tone="success">Success</Badge>
          <Badge tone="warning">Warning</Badge>
          <Badge tone="danger">Danger</Badge>
        </div>
      </Section>

      <Section title="Card">
        <div className="showcase__row">
          <Card title="Plain card">Body content.</Card>
          <Card title="Interactive" interactive extra={<Badge tone="primary">new</Badge>}>
            Hover me.
          </Card>
        </div>
      </Section>

      <Section title="Tooltip / Spinner">
        <div className="showcase__row">
          <Tooltip label="Helpful hint">
            <Button variant="outline" tone="neutral">Hover for tooltip</Button>
          </Tooltip>
          <Spinner label="Loading…" />
        </div>
      </Section>

      <Section title="EmptyState">
        <Card>
          <EmptyState
            title="Nothing here yet"
            description="EmptyState is the canonical empty/landing placeholder."
            action={<Button variant="solid" tone="primary" size="sm">Create</Button>}
          />
        </Card>
      </Section>

      <Section title="Prop Matrix (variant × tone)">
        <PropMatrix
          component={Button}
          sample="Button"
          rows={{ prop: 'variant', values: ['solid', 'soft', 'outline', 'ghost', 'text'] }}
          cols={{ prop: 'tone', values: ['primary', 'neutral', 'danger'] }}
        />
        <PropMatrix
          title="Badge (tone)"
          component={Badge}
          sample="Badge"
          cols={{ prop: 'tone', values: ['neutral', 'primary', 'success', 'warning', 'danger'] }}
        />
      </Section>
    </div>
  );
};

const Section: React.FC<{ title: string; children: React.ReactNode }> = ({ title, children }) => (
  <section className="showcase__section">
    <h3 className="showcase__section-title">{title}</h3>
    {children}
  </section>
);

export default ShowcaseView;
