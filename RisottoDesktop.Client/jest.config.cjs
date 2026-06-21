/** Jest config for the React client. Runs *.test.ts(x) under src with jsdom + RTL. */
module.exports = {
  testEnvironment: 'jsdom',
  roots: ['<rootDir>/src'],
  setupFilesAfterEnv: ['<rootDir>/src/setupTests.ts'],
  testMatch: ['**/?(*.)+(test).[jt]s?(x)'],
  moduleNameMapper: {
    // CSS imports carry no behavior in tests — map to a proxy so `import './x.css'` is a no-op.
    '\\.(css|less|scss|sass)$': 'identity-obj-proxy',
  },
  // Transforms come from babel.config.cjs (auto-discovered by babel-jest).
  // A few deps ship ESM-only (`export` syntax) and must be transformed too — by default Jest skips
  // all of node_modules, so allow-list them here.
  transformIgnorePatterns: ['node_modules/(?!(uuid|lodash-es|nanoid)/)'],
  clearMocks: true,
};
