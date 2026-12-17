import type { DbParameters } from './types.js';

const isPlainObject = (value: unknown): value is Record<string, unknown> =>
  typeof value === 'object' && value !== null && !Array.isArray(value) && !(value instanceof Date);

function divide(container: DbParameters, rows: readonly Record<string, unknown>[]): DbParameters {
  for (const row of rows) {
    for (const name of Object.keys(row)) {
      if (!(name in container)) container[name] = rows.map((r) => r[name]);
    }
  }
  return container;
}

/**
 * Turns arrays of objects into one array per property, which is how Oracle PL/SQL associative array
 * parameters are passed: `{ items: [{ id: 1, qty: 2 }, { id: 3, qty: 4 }] }` becomes `{ id: [1, 3], qty: [2, 4] }`.
 * Other values are copied as they are. A top-level array is divided the same way.
 */
export function flattenOracleParams(source: DbParameters | readonly Record<string, unknown>[]): DbParameters {
  if (Array.isArray(source)) return divide({}, source as Record<string, unknown>[]);

  const result: DbParameters = {};
  const deferred: Record<string, unknown>[][] = [];
  for (const [name, value] of Object.entries(source)) {
    if (Array.isArray(value) && value.length > 0 && value.every(isPlainObject)) deferred.push(value);
    else result[name] = value;
  }
  // Scalar parameters win over properties of the same name inside an array.
  for (const rows of deferred) divide(result, rows);
  return result;
}
