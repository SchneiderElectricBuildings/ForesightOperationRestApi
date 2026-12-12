#!/usr/bin/env node

/**
 * Log on to a Foresight Operation server and read the object tree root.
 *
 * This is the smallest end-to-end check for a REST API client. It logs on with HTTP
 * Basic authentication over HTTPS, keeps the CSPCID session cookie, reads the server
 * object, and lists the children of the server.
 *
 * Usage:
 *     node quickstart.js
 *     node quickstart.js --path "/Server 1"
 *     node quickstart.js --insecure        // trust a self-signed lab certificate, first test only
 */

import https from 'node:https';
import { URL } from 'node:url';
import { parseArgs } from 'node:util';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';
import dotenv from 'dotenv';

const BASE_URL_ENV = 'FORESIGHT_REST_BASE_URL';
const USER_ENV = 'FORESIGHT_REST_USER';
const PASSWORD_ENV = 'FORESIGHT_REST_PASSWORD';

const scriptDir = dirname(fileURLToPath(import.meta.url));
// The environment wins; dotenv does not override an already-set variable.
dotenv.config({ path: join(scriptDir, '.env') });
dotenv.config({ path: join(process.cwd(), '.env') });

function setting(name) {
  const value = process.env[name];
  return value && value.length ? value : null;
}

class ForesightSession {
  constructor(baseUrl, user, password, { insecure = false, timeout = 30 } = {}) {
    this.base = baseUrl.replace(/\/+$/, '') + '/restapi/v1';
    this.timeoutMs = timeout * 1000;
    this.auth = 'Basic ' + Buffer.from(`${user}:${password}`).toString('base64');
    this.rejectUnauthorized = !insecure;
    this.cookie = null;
    this.loggedOn = false;
  }

  send(method, path, body = null) {
    return new Promise((resolve, reject) => {
      const url = new URL(this.base + path);
      const data = body !== null ? JSON.stringify(body) : null;
      const headers = { Accept: 'application/json' };
      if (data !== null) {
        headers['Content-Type'] = 'application/json';
        headers['Content-Length'] = Buffer.byteLength(data);
      }
      if (!this.loggedOn) {
        // Basic only on the first request; later requests ride the CSPCID cookie.
        headers['Authorization'] = this.auth;
      }
      if (this.cookie) {
        headers['Cookie'] = this.cookie;
      }
      const options = {
        hostname: url.hostname,
        port: url.port || 443,
        path: url.pathname + url.search,
        method,
        headers,
        rejectUnauthorized: this.rejectUnauthorized,
        timeout: this.timeoutMs,
      };
      const request = https.request(options, (response) => {
        this.captureCookie(response.headers['set-cookie']);
        let raw = '';
        response.on('data', (chunk) => {
          raw += chunk;
        });
        response.on('end', () => {
          this.loggedOn = true;
          let payload;
          try {
            payload = raw ? JSON.parse(raw) : {};
          } catch {
            payload = { raw };
          }
          resolve({ status: response.statusCode, payload });
        });
      });
      request.on('error', reject);
      request.on('timeout', () => {
        request.destroy(new Error('request timed out'));
      });
      if (data !== null) {
        request.write(data);
      }
      request.end();
    });
  }

  captureCookie(setCookie) {
    if (!setCookie) {
      return;
    }
    for (const entry of setCookie) {
      const match = /^(CSPCID=[^;]*)/.exec(entry);
      if (match && match[1] !== 'CSPCID=') {
        this.cookie = match[1];
      }
    }
  }

  async get(path) {
    const { status, payload } = await this.send('GET', path, null);
    if (status !== 200) {
      const error = new Error(`GET ${path} returned HTTP ${status}`);
      error.httpStatus = status;
      throw error;
    }
    return payload;
  }
}

function parseOptions(argv) {
  const { values } = parseArgs({
    args: argv,
    options: {
      path: { type: 'string', default: '/Server 1' },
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
  console.log('Usage: node quickstart.js [options]');
  console.log('  --path <object path>   list the children of this path (default: /Server 1)');
  console.log('  --base-url <url>       overrides FORESIGHT_REST_BASE_URL');
  console.log('  --insecure            skip TLS certificate validation, lab first test only');
  console.log('  --timeout <seconds>   request timeout (default: 30)');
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

  if (/^http:/i.test(baseUrl)) {
    console.error('the base URL uses http. The REST API answers on HTTPS only, '
      + 'so use https and the HTTPS port of the server.');
    return 1;
  }

  const timeout = Number.parseInt(options.timeout, 10) || 30;
  const session = new ForesightSession(baseUrl, user, password, {
    insecure: options.insecure,
    timeout,
  });

  try {
    const root = await session.get('/objects');
    const object = root.object || {};
    console.log(`logged on. server object: ${object.name} (${object.type})`);

    const encoded = encodeURIComponent(options.path);
    const listing = await session.get(`/objects/children?path=${encoded}`);
    // The server reports an unknown or forbidden path inside an HTTP 200 body.
    const failure = listing.object && listing.object.error;
    if (failure) {
      console.error(`${options.path}: ${failure.message} (id ${failure.id})`);
      return 1;
    }
    const children = (listing.object && listing.object.children) || [];
    console.log(`children of ${options.path}: ${children.length}`);
    for (const child of children) {
      const marker = child.isContainer ? '/' : ' ';
      console.log(`  ${marker} ${child.name}  (${child.type})`);
    }
  } catch (err) {
    if (err.httpStatus === 401) {
      console.error('HTTP 401: credentials rejected, or the session expired. '
        + 'Check the user and password.');
    } else if (err.httpStatus === 400) {
      console.error('HTTP 400: the interface may be disabled, or this is the HTTP port. '
        + 'Use the HTTPS port and confirm the interface is enabled.');
    } else {
      console.error(`network error: ${err.message}. Check the base URL and the certificate `
        + '(use --insecure for a self-signed lab server, first test only).');
    }
    return 1;
  }

  return 0;
}

main().then((code) => process.exit(code));
