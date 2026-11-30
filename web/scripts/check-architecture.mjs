#!/usr/bin/env node
/**
 * Fails if an import crosses a layer boundary the wrong way.
 *
 *   presentation -> application -> domain <- infrastructure
 *
 * Run with: npm run check:architecture
 */
import { readdirSync, readFileSync } from 'node:fs';
import { join, relative, resolve, sep } from 'node:path';

const appRoot = resolve(import.meta.dirname, '../src/app');

/** For each layer: layers it must not import, and packages it must not import. */
const rules = {
  domain: {
    layers: ['application', 'infrastructure', 'presentation'],
    packages: [/^@angular\//, /^primeng/],
  },
  application: {
    layers: ['infrastructure', 'presentation'],
    packages: [/^@angular\/common\/http/, /^primeng/],
  },
  infrastructure: {
    layers: ['application', 'presentation'],
    packages: [/^primeng/],
  },
  presentation: {
    layers: ['infrastructure'],
    packages: [/^@angular\/common\/http/],
  },
};

const importPattern = /^\s*(?:import|export)\s[^'"]*?from\s+['"]([^'"]+)['"]/gm;

function* sourceFiles(dir) {
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const path = join(dir, entry.name);
    if (entry.isDirectory()) yield* sourceFiles(path);
    else if (entry.name.endsWith('.ts') && !entry.name.endsWith('.spec.ts')) yield path;
  }
}

const layerOf = (file) => relative(appRoot, file).split(sep)[0];

const violations = [];
for (const [layer, rule] of Object.entries(rules)) {
  for (const file of sourceFiles(join(appRoot, layer))) {
    for (const [, specifier] of readFileSync(file, 'utf8').matchAll(importPattern)) {
      const target = specifier.startsWith('.') ? layerOf(resolve(file, '..', specifier)) : null;
      if (target && rule.layers.includes(target)) {
        violations.push(`${relative(appRoot, file)}: ${layer} must not import ${target} ('${specifier}')`);
      }
      if (!specifier.startsWith('.') && rule.packages.some((p) => p.test(specifier))) {
        violations.push(`${relative(appRoot, file)}: ${layer} must not import '${specifier}'`);
      }
    }
  }
}

if (violations.length > 0) {
  console.error(`Layer violations:\n  ${violations.join('\n  ')}`);
  process.exit(1);
}
console.log('Layer dependencies OK.');
