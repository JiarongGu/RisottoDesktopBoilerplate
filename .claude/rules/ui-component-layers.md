# UI Component Layers (Atomic Design)

The frontend follows a strict atomic layering. The layer is defined by **what a component is allowed
to depend on**, not by its size.

## Layers

| Layer | Location | May import | MUST NOT import |
|-------|----------|-----------|-----------------|
| **L1 — atoms (visual)** | `src/shared/components/visual/` | React, `classnames`, CSS tokens, **antd (here ONLY)** | services, stores, `eventBus`, IPC, i18n, feature modules |
| **L2 — composites** | `src/modules/<feature>/components/` | L1 atoms, hooks, stores (read), i18n | another feature's internals |
| **L3 — connected** | `src/modules/<feature>/` screens/panels | L2 + services/IPC/events/stores | — |

### The golden rule

**Data and side-effects flow DOWN as props/callbacks.** An L1 atom takes `value` + `onChange`; it
never fetches, never reads a store, never calls IPC. This keeps atoms pure, reusable, and verifiable
in plain Chrome with no backend (prevents the "pure-UI crash" class of bug).

### The antd anti-corruption boundary

antd is an **L1 implementation detail**. Atoms in `visual/` may wrap antd; everything else imports
the L1 wrapper from `shared/components/visual`, never antd directly. Enforce with
`no-restricted-imports` in `package.json`'s `eslintConfig` (forbid `antd` globally, re-allow under
`src/shared/components/visual/**`). Introduce as `"warn"` first — existing modules still import antd
directly and migrate incrementally.

## Tokens & styling

- Plain **`.css`** per component (no sass — the boilerplate has no sass dependency).
- Colors: `var(--color-*)` from `src/styles/theme-colors.css` (the single color source).
- Library-specific spacing/motion/mono/skeleton: `var(--vc-*)` from `visual/_tokens.css`.
- BEM with the `vc-` prefix: `.vc-card`, `.vc-card__header`, `.vc-card--interactive`.
- Font size **12px or 14px only** (`--vc-fs-sm` / `--vc-fs-body`). See [[ui-design-rules]].

## Relationship to existing folders

- `shared/components/visual/` (L1) is the **canonical atom set** new work should build on.
- `shared/components/compact/` — pre-existing dense antd-wrapper variants (legacy); keep for existing
  call sites.
- `shared/components/common/` — shared domain widgets (SlideInScreen, TooltipSystem, etc.) — L2-ish.
- `shared/components/dialogs/` — `ConfirmDialog`/`FormDialog`/`InfoDialog` (use these, not raw `Modal`).

## Browse the library

The **Showcase** (`src/modules/showcase`, dev-only "Components" tab) renders every atom in its states
plus a `PropMatrix` harness — the visual-regression surface for the CDP toolkit.
