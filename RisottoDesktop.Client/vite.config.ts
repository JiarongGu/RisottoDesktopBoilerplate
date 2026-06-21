import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import checker from 'vite-plugin-checker';
import path from 'path';

// https://vitejs.dev/config/
export default defineConfig({
  base: 'https://app.local/',
  plugins: [
    // Vite uses esbuild for TS/JSX — tell its React plugin to ignore the babel.config.cjs that
    // exists purely for Jest, so the two toolchains don't interfere.
    react({ babel: { babelrc: false, configFile: false } }),
    checker({
      typescript: true,
      overlay: {
        initialIsOpen: false,
        position: 'br',
      },
      enableBuild: false, // Only check during dev, not build (build already checks)
    }),
  ],
  resolve: {
    alias: {
      '@': path.resolve(__dirname, './src'),
    },
  },
  server: {
    port: 3000,
    open: false,
  },
  build: {
    outDir: 'build',
    sourcemap: false, // Disable source maps for faster parsing in production
    minify: 'esbuild', // Use esbuild (default, faster than terser)
    target: 'esnext', // Modern browsers only - smaller bundle
    rollupOptions: {
      input: {
        main: path.resolve(__dirname, 'index.html'),
      },
      output: {
        // Split vendor chunks for better caching. Function form (Vite 8 / rolldown wants a
        // function, not an object).
        manualChunks(id: string) {
          if (!id.includes('node_modules')) return undefined;
          if (id.includes('antd') || id.includes('@ant-design') || id.includes('@rc-component') || id.includes('rc-')) {
            return 'antd';
          }
          if (id.includes('react-dom') || /[\\/]react[\\/]/.test(id)) return 'react-vendor';
          if (id.includes('i18next')) return 'i18n';
          return undefined;
        },
      },
    },
  },
  css: {
    modules: {
      localsConvention: 'camelCase',
    },
  },
});
