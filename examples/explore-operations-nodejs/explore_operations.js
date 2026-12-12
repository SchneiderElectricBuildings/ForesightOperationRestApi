#!/usr/bin/env node

/**
 * Download the REST API specification and list the operations it declares.
 *
 * The specification is served only while an administrator has opened the access window
 * with the Grant specification access command in WorkStation. This script logs on,
 * downloads the YAML from /restapi/yaml, saves it, and prints the operations it finds.
 * It uses a light line-based scan of the OpenAPI 'paths' section, so it needs no YAML
 * library. For full parsing, open the saved file in an OpenAPI tool.
 *
 * Usage:
 *     node explore_operations.js
 *     node explore_operations.js --save restapi.yaml
 *     node explore_operations.js --insecure
 */

import fs from 'node:fs';
import https from 'node:https';
import { URL } from 'node:url';
import { parseArgs } from 'node:util';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';
import dotenv from 'dotenv';

const BASE_URL_ENV = 'FORESIGHT_REST_BASE_URL';
const USER_ENV = 'FORESIGHT_REST_USER';
const PASSWORD_ENV = 'FORESIGHT_REST_PASSWORD';
const HTTP_METHODS = new Set(['get', 'post', 'put', 'patch', 'delete', 'head', 'options']);

const scriptDir = dirname(fileURLToPath(import.meta.url));
dotenv.config({ path: join(scriptDir, '.env') });
dotenv.config({ path: join(process.cwd(), '.env') });

function setting(name) {
  const value = process.env[name];
  return value && value.length ? value : null;
}

function fetchText(url, auth, insecure, timeout) {
  return new Promise((resolve, reject) => {
    const parsed = new URL(url);
    const options = {
      hostname: parsed.hostname,
      port: parsed.port || 443,
      path: parsed.pathname + parsed.search,
      method: 'GET',
      headers: { Authorization: auth },
      rejectUnauthorized: !insecure,
      timeout: timeout * 1000,
    };
    const request = https.request(options, (response) => {
      let raw = '';
      response.on('data', (chunk) => {
        raw += chunk;
      });
      response.on('end', () => {
        resolve({ status: response.statusCode, body: raw });
      });
    });
    request.on('error', reject);
    request.on('timeout', () => {
      request.destroy(new Error('request timed out'));
    });
    request.end();
  });
}

function listOperations(yamlText) {
  const lines = yamlText.split(/\r?\n/);
  const operations = [];
  let inPaths = false;
  let pathsIndent = null;
  let currentPath = null;
  let currentIndent = null;
  for (const raw of lines) {
    if (!raw.trim() || raw.trimStart().startsWith('#')) {
      continue;
    }
    const indent = raw.length - raw.trimStart().length;
    const stripped = raw.trim();
    if (!inPaths) {
      if (stripped === 'paths:') {
        inPaths = true;
        pathsIndent = indent;
      }
      continue;
    }
    // A new top-level section ends the paths block.
    if (indent <= pathsIndent && stripped.endsWith(':') && stripped.includes(':')) {
      const key = stripped.slice(0, -1);
      if (key && !key.startsWith('/')) {
        break;
      }
    }
    const keyMatch = /^(\/[^:]*):\s*$/.exec(stripped);
    if (keyMatch && (currentIndent === null || indent <= currentIndent + 2)) {
      if (indent === pathsIndent + 2) {
        currentPath = keyMatch[1];
        currentIndent = indent;
        continue;
      }
    }
    if (currentPath !== null && indent === currentIndent + 2) {
      const methodMatch = /^([a-z]+):\s*$/.exec(stripped);
      if (methodMatch && HTTP_METHODS.has(methodMatch[1])) {
        operations.push([methodMatch[1].toUpperCase(), currentPath]);
      }
    }
  }
  return operations;
}

function versionOf(yamlText) {
  const match = /^\s*version:\s*['"]?([0-9][0-9.]*)['"]?\s*$/m.exec(yamlText);
  return match ? match[1] : null;
}

function parseOptions(argv) {
  const { values } = parseArgs({
    args: argv,
    options: {
      save: { type: 'string', default: 'restapi.yaml' },
      'base-url': { type: 'string' },
      insecure: { type: 'boolean', default: false },
      timeout: { type: 'string', default: '30' },
      help: { type: 'boolean', short: 'h', default: false },
    },
    allowPositionals: false,
    strict: true,
  });
  return values;
}

function printUsage() {
  console.log('Usage: node explore_operations.js [options]');
  console.log('  --save <file>         where to save the specification (default: restapi.yaml)');
  console.log('  --base-url <url>      overrides FORESIGHT_REST_BASE_URL');
  console.log('  --insecure           skip TLS certificate validation, lab first test only');
  console.log('  --timeout <seconds>  request timeout (default: 30)');
}

async function main() {
  let options;
  try {
    options = parseOptions(process.argv.slice(2));
  } catch (err) {
    console.error(err.message);
    printUsage();
    return 2;
  }
  if (options.help) {
    printUsage();
    return 0;
  }

  const baseUrl = options['base-url'] || setting(BASE_URL_ENV);
  const user = setting(USER_ENV);
  const password = setting(PASSWORD_ENV);
  const missing = [
    [BASE_URL_ENV, baseUrl],
    [USER_ENV, user],
    [PASSWORD_ENV, password],
  ].filter(([, value]) => !value).map(([name]) => name);
  if (missing.length) {
    console.error('set these in your environment or a .env file: ' + missing.join(', '));
    return 2;
  }

  const timeout = Number.parseInt(options.timeout, 10) || 30;
  const auth = 'Basic ' + Buffer.from(`${user}:${password}`).toString('base64');
  const url = baseUrl.replace(/\/+$/, '') + '/restapi/yaml';

  let status;
  let body;
  try {
    ({ status, body } = await fetchText(url, auth, options.insecure, timeout));
  } catch (err) {
    console.error(`network error: ${err.message}`);
    return 1;
  }

  if (status === 403) {
    console.error('HTTP 403: the specification access window is closed.\n'
      + 'Ask an administrator to run Grant specification access on the REST API\n'
      + 'Server Configuration object in WorkStation, then run this again within 3 minutes.');
    return 1;
  }
  if (status === 401) {
    console.error('HTTP 401: credentials rejected. Check the user and password.');
    return 1;
  }
  if (status !== 200 || !body.trim()) {
    console.error(`unexpected response: HTTP ${status}, empty or non-YAML body`);
    return 1;
  }

  fs.writeFileSync(options.save, body, 'utf-8');
  const version = versionOf(body);
  // /any_resource is a placeholder the specification lists first, not an operation of the server.
  const operations = listOperations(body).filter(([, path]) => path !== '/any_resource');

  console.log(`specification version: ${version || 'unknown'}`);
  console.log(`saved to: ${options.save}`);
  console.log(`operations: ${operations.length}`);
  for (const [method, path] of operations) {
    console.log(`  ${method.padEnd(7)} ${path}`);
  }

  return 0;
}

main().then((code) => process.exit(code));
