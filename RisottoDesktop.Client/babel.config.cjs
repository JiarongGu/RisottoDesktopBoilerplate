// Babel config consumed ONLY by Jest (babel-jest auto-discovers it). Vite's React plugin is
// configured with `babelrc:false, configFile:false` in vite.config.ts so it ignores this file —
// Vite keeps using esbuild. Transforms TS/JSX for jest and rewrites Vite's `import.meta.env.*`
// to `process.env.*` so dev-only gates (import.meta.env.DEV) don't crash under CommonJS.
module.exports = {
  presets: [
    ['@babel/preset-env', { targets: { node: 'current' } }],
    ['@babel/preset-react', { runtime: 'automatic' }],
    '@babel/preset-typescript',
  ],
  plugins: ['babel-plugin-transform-vite-meta-env'],
};
