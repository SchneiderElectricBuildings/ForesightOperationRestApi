#!/usr/bin/env node

/**
 * Read a property value, write a new value, and restore the original.
 *
 * This shows the read and write cycle and the all-or-nothing PATCH. It reads the
 * current value of a property, writes a new value, reads it back, then restores the
 * original so the server is left as it was found, also when a step fails after the
 * write. With --demo-atomic it also shows that a PATCH with one invalid property
 * writes nothing, by sending a different value next to an unknown property.
 *
 * Usage:
 *     node read_write.js --path "/Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint" --value 16
 *     node read_write.js --id <object id> --property Value --value 16
 *     node read_write.js --path "/Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint" --demo-atomic
 *     node read_write.js --path "/Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint" --value 16 --insecure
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
    const payload = await this.send('GET', `/objects?path=${encoded}`, null);
    const object = payload.object || {};
    if (object.error) {
      throw new Error(`cannot resolve '${path}': ${object.error.message}`);
    }
    return object.id;
  }

  async readValue(objectId, prop) {
    const payload = await this.send('GET', `/objects/${objectId}/values?properties=${prop}`, null);
    const object = payload.object || {};
    if (object.error) {
      throw new Error(object.error.message || 'read failed');
    }
    for (const item of object.values || []) {
      if (item.name === prop) {
        return item.value;
      }
    }
    return null;
  }

  async write(objectId, properties) {
    const payload = await this.send('PATCH', `/objects/${objectId}`, { properties });
    return (payload.object && payload.object.propertyErrors) || [];
  }
}

function parseOptions(argv) {
  const { values } = parseArgs({
    args: argv,
    options: {
      path: { type: 'string' },
      id: { type: 'string' },
      property: { type: 'string', default: 'Value' },
      value: { type: 'string' },
      'demo-atomic': { type: 'boolean', default: false },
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
  console.log('Usage: node read_write.js (--path <path> | --id <id>) [options]');
  console.log('  --path <object path>  object to act on, for example /Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint');
  console.log('  --id <object id>      object id, as returned by a listing');
  console.log('  --property <name>     property name (default: Value)');
  console.log('  --value <value>       new value to write, as a string');
  console.log('  --demo-atomic         show that one invalid property in a PATCH writes nothing');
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
  if ((options.path && options.id) || (!options.path && !options.id)) {
    console.error('give exactly one of --path or --id');
    return 2;
  }
  if (!options.value && !options['demo-atomic']) {
    console.error('give --value to write, or --demo-atomic to show the all-or-nothing PATCH');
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
  const session = new ForesightSession(baseUrl, user, password, {
    insecure: options.insecure,
    timeout,
  });

  let objectId = null;
  let original = null;
  let written = false;

  // Writes the original value back and confirms it.
  const restore = async () => {
    const refused = await session.write(objectId, [{ name: property, value: original }]);
    const now = await session.readValue(objectId, property);
    console.log(`restored to: ${now}`);
    if (refused.length || now !== original) {
      console.error('restore refused: ' + (refused.map(
        (e) => `${e.name}=${e.error.id} (${e.error.message})`).join(', ')
        || `the value reads ${now}, not ${original}`));
      return false;
    }
    return true;
  };

  try {
    objectId = options.id || await session.resolveId(options.path);
    original = await session.readValue(objectId, property);
    console.log(`${property} is now: ${original}`);

    if (options.value) {
      const errors = await session.write(objectId, [{ name: property, value: options.value }]);
      if (errors.length) {
        console.error('write refused: ' + errors.map(
          (e) => `${e.name}=${e.error.id} (${e.error.message})`).join(', '));
        return 1;
      }
      written = original !== null;
      const after = await session.readValue(objectId, property);
      console.log(`wrote ${options.value}, read back: ${after}`);
      if (written) {
        written = false;
        if (!(await restore())) {
          return 1;
        }
      }
    }

    if (options['demo-atomic']) {
      // A value that differs from the current one, so an unchanged read-back shows it was not written.
      const number = Number.parseFloat(original);
      const candidate = Number.isFinite(number) ? String(number + 1) : (original !== '1' ? '1' : '0');
      console.log(`\nall-or-nothing PATCH: ${property}=${candidate}, which is valid, and one unknown property`);
      const errors = await session.write(objectId, [
        { name: property, value: candidate },
        { name: 'NoSuchProperty', value: '1' },
      ]);
      for (const e of errors) {
        console.log(`  ${e.name}: ${e.error.id} ${e.error.message}`);
      }
      const value = await session.readValue(objectId, property);
      if (value === original) {
        console.log(`value after the refused batch: ${value} (unchanged, ${candidate} was not written either)`);
      } else {
        console.error(`value after the refused batch: ${value}, the batch was partly written`);
        if (original !== null) {
          await restore();
        }
        return 1;
      }
    }
  } catch (err) {
    if (err.httpStatus) {
      console.error(`HTTP ${err.httpStatus}`);
    } else {
      console.error(`error: ${err.message}`);
    }
    return 1;
  } finally {
    // A step failed between the write and the restore. Put the original back.
    if (written) {
      try {
        await restore();
      } catch (err) {
        console.error(`could not restore ${property} to ${original} (${err.message})`);
      }
    }
  }

  return 0;
}

main().then((code) => process.exit(code));
