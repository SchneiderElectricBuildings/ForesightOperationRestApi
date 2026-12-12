#!/usr/bin/env node

/**
 * Force a value, optionally until a time, then release it.
 *
 * This shows the force lifecycle. It reads the current value, forces a new value,
 * confirms the forced flag, optionally forces until a time a few seconds ahead, then
 * releases the force and confirms the value returned to its normal source.
 *
 * A force has real-world effect. This example releases what it forces, also when a step
 * fails after the force, and confirms the release by reading the forced flag again.
 *
 * Usage:
 *     node force_unforce.js --path "/Server 1/REST API Examples/AHU-1/Commands/Supply Fan Speed Command" --value 90
 *     node force_unforce.js --id <object id> --value 90 --until-seconds 30
 *     node force_unforce.js --path "/Server 1/REST API Examples/AHU-1/Commands/Supply Fan Speed Command" --value 90 --insecure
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
dotenv.config({ path: join(scriptDir, '.env') });
dotenv.config({ path: join(process.cwd(), '.env') });

function setting(name) {
  const value = process.env[name];
  return value && value.length ? value : null;
}

function sleep(ms) {
  return new Promise((resolve) => setTimeout(resolve, ms));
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

  async send(method, path, body = null) {
    try {
      return await this.sendOnce(method, path, body);
    } catch (err) {
      // An idle session ends after 180 seconds, and the server refuses a request that still
      // carries its cookie. Drop the cookie and log on again, once.
      if (err.httpStatus !== 401 || !this.loggedOn) {
        throw err;
      }
      this.cookie = null;
      this.loggedOn = false;
      return this.sendOnce(method, path, body);
    }
  }

  sendOnce(method, path, body = null) {
    return new Promise((resolve, reject) => {
      const url = new URL(this.base + path);
      const data = body !== null ? JSON.stringify(body) : null;
      const headers = { Accept: 'application/json' };
      if (data !== null) {
        headers['Content-Type'] = 'application/json';
        headers['Content-Length'] = Buffer.byteLength(data);
      }
      if (!this.loggedOn) {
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
          if (response.statusCode !== 200) {
            const error = new Error(`HTTP ${response.statusCode}`);
            error.httpStatus = response.statusCode;
            reject(error);
            return;
          }
          let payload;
          try {
            payload = raw ? JSON.parse(raw) : {};
          } catch {
            payload = { raw };
          }
          resolve(payload);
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

  async resolveId(path) {
    const encoded = encodeURIComponent(path);
    const object = (await this.send('GET', `/objects?path=${encoded}`, null)).object || {};
    if (object.error) {
      throw new Error(`cannot resolve '${path}': ${object.error.message}`);
    }
    return object.id;
  }

  async read(objectId, prop) {
    const object = (await this.send('GET', `/objects/${objectId}/values?properties=${prop}`, null)).object || {};
    if (object.error) {
      throw new Error(object.error.message || 'read failed');
    }
    for (const item of object.values || []) {
      if (item.name === prop) {
        return item;
      }
    }
    return null;
  }

  async write(objectId, prop) {
    const payload = await this.send('PATCH', `/objects/${objectId}`, { properties: [prop] });
    return (payload.object && payload.object.propertyErrors) || [];
  }
}

function describe(item) {
  if (!item) {
    return 'none';
  }
  const forced = item.isForced ? ' (forced)' : '';
  return `${item.value}${forced}`;
}

function utcSeconds(secondsAhead) {
  const when = new Date(Date.now() + secondsAhead * 1000);
  return when.toISOString().replace(/\.\d{3}Z$/, 'Z');
}

function parseOptions(argv) {
  const { values } = parseArgs({
    args: argv,
    options: {
      path: { type: 'string' },
      id: { type: 'string' },
      property: { type: 'string', default: 'Value' },
      value: { type: 'string' },
      'until-seconds': { type: 'string' },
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
  console.log('Usage: node force_unforce.js (--path <path> | --id <id>) --value <value> [options]');
  console.log('  --path <object path>    object to act on');
  console.log('  --id <object id>        object id, as returned by a listing');
  console.log('  --property <name>       property name (default: Value)');
  console.log('  --value <value>         value to force, as a string (required)');
  console.log('  --until-seconds <n>     force until n seconds ahead, then let the server release it');
  console.log('  --base-url <url>        overrides FORESIGHT_REST_BASE_URL');
  console.log('  --insecure             skip TLS certificate validation, lab first test only');
  console.log('  --timeout <seconds>    request timeout (default: 30)');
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
  if ((options.path && options.id) || (!options.path && !options.id)) {
    console.error('give exactly one of --path or --id');
    return 2;
  }
  if (!options.value) {
    console.error('--value is required');
    return 2;
  }

  const baseUrl = options['base-url'] || setting(BASE_URL_ENV);
  const user = setting(USER_ENV);
  const password = setting(PASSWORD_ENV);
  if (!baseUrl || !user || !password) {
    console.error(`set ${BASE_URL_ENV}, ${USER_ENV} and ${PASSWORD_ENV} `
      + 'in your environment or a .env file');
    return 2;
  }

  const timeout = Number.parseInt(options.timeout, 10) || 30;
  const property = options.property;
  const untilSeconds = options['until-seconds']
    ? Number.parseInt(options['until-seconds'], 10) : null;
  const session = new ForesightSession(baseUrl, user, password, {
    insecure: options.insecure,
    timeout,
  });

  let objectId = null;
  let forced = false;

  // Unforces the value and confirms the forced flag is gone.
  const release = async () => {
    const refused = await session.write(objectId, { name: property, forceState: 'unforce' });
    if (refused.length) {
      console.error('unforce refused: ' + refused.map((e) => `${e.name}=${e.error.id}`).join(', '));
      return false;
    }
    const after = await session.read(objectId, property);
    console.log(`${property} released: ${describe(after)}`);
    return !(after && after.isForced);
  };

  try {
    objectId = options.id || await session.resolveId(options.path);
    const before = await session.read(objectId, property);
    console.log(`${property} before: ${describe(before)}`);

    const prop = { name: property, value: options.value, forceState: 'force' };
    if (untilSeconds) {
      prop.forceUntil = utcSeconds(untilSeconds);
      console.log(`forcing ${options.value} until ${prop.forceUntil}`);
    } else {
      console.log(`forcing ${options.value}`);
    }

    const errors = await session.write(objectId, prop);
    if (errors.length) {
      console.error('force refused: ' + errors.map(
        (e) => `${e.name}=${e.error.id} (${e.error.message})`).join(', '));
      return 1;
    }
    forced = true;
    console.log(`${property} forced: ${describe(await session.read(objectId, property))}`);

    if (untilSeconds) {
      const wait = untilSeconds + 5;
      console.log(`waiting ${wait} s for the server to release the timed force...`);
      await sleep(wait * 1000);
      const after = await session.read(objectId, property);
      console.log(`${property} after the window: ${describe(after)}`);
      if (after && after.isForced) {
        console.error('the server did not release the timed force, releasing it now');
        return 1;
      }
      forced = false;
    } else {
      if (!(await release())) {
        return 1;
      }
      forced = false;
    }
  } catch (err) {
    if (err.httpStatus) {
      console.error(`HTTP ${err.httpStatus}`);
    } else {
      console.error(`error: ${err.message}`);
    }
    return 1;
  } finally {
    // Whatever happened after the force, do not leave it in place.
    if (forced) {
      try {
        if (!(await release())) {
          console.error(`the force is still in place. Release ${property} in WorkStation.`);
        }
      } catch (err) {
        console.error(`could not release the force (${err.message}). Release ${property} in WorkStation.`);
      }
    }
  }

  return 0;
}

main().then((code) => process.exit(code));
