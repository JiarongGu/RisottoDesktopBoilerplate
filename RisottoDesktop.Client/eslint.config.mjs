// ESLint 10 flat config. The single enforced project rule is the antd anti-corruption boundary
// (warn-first): antd may only be imported inside src/shared/components/visual/** — everything else
// imports the L1 wrapper from there. See .claude/rules/ui-component-layers.md.
import tseslint from 'typescript-eslint';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';

const antdMessage =
  'antd is an L1-only implementation detail. Import the wrapper from shared/components/visual ' +
  'instead of antd directly. See .claude/rules/ui-component-layers.md.';

export default [
  { ignores: ['build/**', 'node_modules/**', 'coverage/**', '**/*.config.*'] },
  {
    files: ['**/*.{ts,tsx}'],
    languageOptions: {
      parser: tseslint.parser,
      parserOptions: { ecmaFeatures: { jsx: true } },
      globals: { ...globals.browser, ...globals.node, ...globals.jest },
    },
    plugins: {
      '@typescript-eslint': tseslint.plugin,
      'react-hooks': reactHooks,
    },
    rules: {
      'react-hooks/exhaustive-deps': 'off',
      'no-restricted-imports': [
        'warn',
        {
          paths: [{ name: 'antd', message: antdMessage }],
          patterns: [{ group: ['antd/*'], message: antdMessage }],
        },
      ],
    },
  },
  {
    // antd is allowed here ONLY — this is the L1 wrapper layer.
    files: ['src/shared/components/visual/**'],
    rules: { 'no-restricted-imports': 'off' },
  },
];
