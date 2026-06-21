#!/usr/bin/env node
/**
 * build-manifest.mjs — generate the update manifest for a release build.
 *
 * Walks a published-output directory and writes `manifest.json` listing every file with its
 * install-relative path, size, and SHA-256 — EXCLUDING the native launcher (it can't replace itself,
 * so it's never part of a staged overlay) and the manifest file itself.
 *
 * The app's UpdateService verifies each staged file against this manifest before marking an update
 * ready (see RisottoDesktop/Modules/Update/Services/UpdateService.cs). Ship manifest.json INSIDE the
 * release zip (alongside the app files).
 *
 * Usage:
 *   node devtools/scripts/build-manifest.mjs <publishDir> [--version 2.5] [--out <publishDir>/manifest.json]
 */
import { createHash } from 'node:crypto';
import { readdirSync, statSync, readFileSync, writeFileSync } from 'node:fs';
import { join, relative, sep } from 'node:path';

// DERIVED APPS: match the launcher exe name your build produces.
const LAUNCHER_EXE = 'RisottoDesktop.Launcher.exe';
const MANIFEST_NAME = 'manifest.json';

function parseArgs(argv) {
  const args = { _: [] };
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    if (a === '--version') args.version = argv[++i];
    else if (a === '--out') args.out = argv[++i];
    else args._.push(a);
  }
  return args;
}

function* walk(dir) {
  for (const name of readdirSync(dir)) {
    const full = join(dir, name);
    const st = statSync(full);
    if (st.isDirectory()) yield* walk(full);
    else yield full;
  }
}

function sha256(file) {
  return createHash('sha256').update(readFileSync(file)).digest('hex');
}

const args = parseArgs(process.argv.slice(2));
const publishDir = args._[0];
if (!publishDir) {
  console.error('Usage: node build-manifest.mjs <publishDir> [--version X] [--out path]');
  process.exit(1);
}

const files = [];
for (const file of walk(publishDir)) {
  const rel = relative(publishDir, file).split(sep).join('/'); // forward slashes on the wire
  if (rel === LAUNCHER_EXE || rel === MANIFEST_NAME) continue;
  files.push({ path: rel, size: statSync(file).size, sha256: sha256(file) });
}

files.sort((a, b) => a.path.localeCompare(b.path));

const manifest = { version: args.version ?? null, files };
const out = args.out ?? join(publishDir, MANIFEST_NAME);
writeFileSync(out, JSON.stringify(manifest, null, 2));
console.log(`Wrote ${out} (${files.length} files${args.version ? `, v${args.version}` : ''}).`);
