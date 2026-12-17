import { fileURLToPath } from 'node:url';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  // Test against the core's source, so the tests need no build first.
  resolve: { alias: { 'dbwebapi-client': fileURLToPath(new URL('../core/src/index.ts', import.meta.url)) } },
  test: { environment: 'jsdom', include: ['test/**/*.test.ts'] },
});
