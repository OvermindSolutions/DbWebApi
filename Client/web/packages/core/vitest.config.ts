import { defineConfig } from 'vitest/config';

export default defineConfig({
  test: {
    projects: [
      { test: { name: 'unit', include: ['test/**/*.test.ts'], exclude: ['test/**/*.e2e.test.ts'], environment: 'node' } },
      { test: { name: 'e2e', include: ['test/**/*.e2e.test.ts'], environment: 'node', testTimeout: 30000 } },
    ],
  },
});
