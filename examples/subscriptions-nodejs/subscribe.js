#!/usr/bin/env node

/**
 * Subscribe to a value and receive changes by long poll.
 *
 * This creates a subscription on one property, polls it, and prints each value change.
 * The first poll returns the current value. Each later poll waits up to 10 seconds and
 * returns as soon as the value changes. The subscription is deleted on exit.
 *
 * Usage:
 *     node subscribe.js --path "/Server 1/REST API Examples/AHU-1/Sensors/Supply Air Temperature"
 *     node subscribe.js --id <object id> --polls 20
 *     node subscribe.js --path "/Server 1/REST API Examples/AHU-1/Sensors/Supply Air Temperature" --insecure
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
    const object = (await this.send('GET', `/objects?path=${encoded}`, null)).object || {};
    if (object.error) {
      throw new Error(`cannot resolve '${path}': ${object.error.message}`);
    }
    return object.id;
  }
}

function parseOptions(argv) {
  const { values } = parseArgs({
    args: argv,
    options: {
      path: { type: 'string' },
      id: { type: 'string' },
      property: { type: 'string', default: 'Value' },
      polls: { type: 'string', default: '12' },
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
  console.log('Usage: node subscribe.js (--path <path> | --id <id>) [options]');
  console.log('  --path <object path>  object to subscribe to');
  console.log('  --id <object id>      object id, as returned by a listing');
  console.log('  --property <name>     property name (default: Value)');
  console.log('  --polls <n>           how many long polls before exiting (default: 12)');
  console.log('  --base-url <url>      overrides FORESIGHT_REST_BASE_URL');
  console.log('  --insecure           skip TLS certificate validation, lab first test only');
  console.log('  --timeout <seconds>  request timeout (default: 30, raised to at least 15)');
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

  const baseUrl = options['base-url'] || setting(BASE_URL_ENV);
  const user = setting(USER_ENV);
  const password = setting(PASSWORD_ENV);
  if (!baseUrl || !user || !password) {
    console.error(`set ${BASE_URL_ENV}, ${USER_ENV} and ${PASSWORD_ENV} `
      + 'in your environment or a .env file');
    return 2;
  }

  const timeout = Math.max(Number.parseInt(options.timeout, 10) || 30, 15);
  const property = options.property;
  const polls = Number.parseInt(options.polls, 10) || 12;
  const session = new ForesightSession(baseUrl, user, password, {
    insecure: options.insecure,
    timeout,
  });
  let subscriptionId = null;
  // Ctrl+C lets the current poll finish, at most 10 s, then the subscription is deleted.
  let interrupted = false;
  process.on('SIGINT', () => {
    if (interrupted) {
      process.exit(130);
    }
    interrupted = true;
    console.error('\ninterrupted, deleting the subscription after the current poll');
  });

  try {
    const objectId = options.id || await session.resolveId(options.path);
    const created = await session.send('POST', '/subscriptions', {
      subscriptions: [{ objectProperty: { id: objectId, name: property } }],
    });
    const subscription = created.subscriptions || {};
    subscriptionId = subscription.subscriptionId;
    const refused = subscription.subscriptionErrors || [];
    if (refused.length) {
      // A refused item, for example an id that does not exist, comes back here and is never polled.
      for (const e of refused) {
        const err = e.error || {};
        console.error(`subscription refused for ${e.name}: ${err.message} (id ${err.id})`);
      }
      return 1;
    }
    if (!subscriptionId) {
      console.error(`could not create a subscription: ${JSON.stringify(created)}`);
      return 1;
    }
    console.log(`subscription ${subscriptionId} created on ${property}`);
    console.log(`polling up to ${polls} times, each poll waits up to 10 s for a change`);

    for (let poll = 1; poll <= polls; poll += 1) {
      if (interrupted) {
        return 130;
      }
      const result = await session.send('GET', `/subscriptions/${subscriptionId}`);
      const sub = result.subscriptions || {};
      if (sub.error) {
        console.error(`poll ${poll}: ${sub.error.message} (id ${sub.error.id})`);
        return 1;
      }
      const items = sub.items || [];
      if (items.length) {
        for (const item of items) {
          const pv = item.propertyValue || {};
          console.log(`poll ${poll}: ${pv.value}  at ${item.propertyPath}`);
        }
      } else if (poll === 1) {
        // The first poll returns the current value of every subscribed property. Nothing back means
        // the server accepted a property it will never deliver, usually a misspelled name.
        console.error(`poll 1 returned no value. Check that ${property} is a property of the object.`);
        return 1;
      } else {
        console.log(`poll ${poll}: no change`);
      }
    }
    if (interrupted) {
      return 130;
    }
  } catch (err) {
    if (err.httpStatus) {
      console.error(`HTTP ${err.httpStatus}`);
    } else {
      console.error(`error: ${err.message}`);
    }
    return 1;
  } finally {
    if (subscriptionId) {
      try {
        await session.send('DELETE', `/subscriptions/${subscriptionId}`);
        console.log(`subscription ${subscriptionId} deleted`);
      } catch {
        // best effort on cleanup
      }
    }
  }

  return 0;
}

main().then((code) => process.exit(code));
