// Builds the classic <script> bundle (core included) that the NuGet content package ships.
import { build } from 'esbuild';

const banner = { js: '/*! DbWebApi client for jQuery 2.0.0 | MIT License | https://github.com/OvermindSolutions/DbWebApi */' };
const common = { entryPoints: ['src/browser.ts'], bundle: true, format: 'iife', target: 'es2020', banner, legalComments: 'none' };

await build({ ...common, outfile: 'dist/dbwebapi-client.js' });
await build({ ...common, outfile: 'dist/dbwebapi-client.min.js', minify: true, sourcemap: true });
