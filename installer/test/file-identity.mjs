// The GOG and Mac routes' install identity (keyserver/src/worker.js, recordFile), run as the Worker's own code in Node with a stand-in
// database. Checks what is stored in file_unlocks: a keyed machine hash, a day-salted address hash, a country, and no raw value;
// that an unlock without a machine field still works; and that a database without the table still unlocks.
//   node file-identity.mjs <worker.js>
import { createHmac, randomBytes } from 'node:crypto';
import { copyFileSync, mkdtempSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const [, , workerPath] = process.argv;
const tmp = mkdtempSync(join(tmpdir(), 'file-identity-'));
copyFileSync(workerPath, join(tmp, 'worker.mjs'));
const worker = (await import(pathToFileURL(join(tmp, 'worker.mjs')).href)).default;
const hmac = (keyHex, msg) => createHmac('sha256', Buffer.from(keyHex, 'hex')).update(msg).digest('hex');
const rand = (n) => randomBytes(n).toString('hex');
const master = rand(32), fp = rand(32), release = rand(16), machine = rand(32), ip = '203.0.113.7';

function db({ failFileTable = false } = {}) {
  const rows = [], files = [];
  return {
    rows, files,
    prepare(sql) {
      let args = [];
      const q = {
        bind(...a) { args = a; return q; },
        async first() { return null; },
        async all() { return { results: [] }; },
        async run() {
          if (/INSERT INTO file_unlocks/.test(sql)) { if (failFileTable) throw new Error('no such table: file_unlocks'); files.push(args); }
          else if (/INSERT INTO unlocks/.test(sql)) rows.push(args);
          return {};
        },
      };
      return q;
    },
  };
}
async function ask(d, route, body, headers = { 'CF-Connecting-IP': ip, 'CF-IPCountry': 'de' }) {
  const env = { MASTER_SECRET: master, GOG_FINGERPRINTS: fp, MAC_FINGERPRINTS: fp, DB: d };
  const r = await worker.fetch(new Request('https://unlock.test/v1/unlock', { method: 'POST', headers, body: JSON.stringify({ release, [route]: hmac(fp, `btucu-${route}|${release}`), ...body }) }), env);
  return r.status;
}
let fail = 0;
const check = (what, ok) => { console.log((ok ? 'ok   ' : 'FAIL ') + what); if (!ok) fail++; };

let d = db();
check('a GOG unlock with a machine id answers 200', await ask(d, 'gog', { machine }) === 200);
const [route, rel, at, ok, m, ipDay, country] = d.files[0] || [];
const day = new Date(at * 1000).toISOString().slice(0, 10);
check('one unlocks row (the route label) and one file_unlocks row', d.rows.length === 1 && d.rows[0][0] === 'gog' && d.files.length === 1);
check('file_unlocks holds route, release, ok=1', route === 'gog' && rel === release && ok === 1);
check('machine is the keyed hash of the sent value, not the value', m === hmac(master, 'btucu-machine|' + machine) && m !== machine);
check('ip_day is the keyed hash salted by the UTC day, not the address', ipDay === hmac(master, `btucu-ip|${day}|${ip}`) && !JSON.stringify(d.files).includes(ip));
check('country is Cloudflare\'s, upper case', country === 'DE');
await ask(d, 'gog', { machine });
check('the same machine twice stores the same machine hash', d.files[1][4] === m);
await ask(d, 'gog', { machine: rand(32) });
check('another machine stores another hash', d.files[2][4] !== m);

d = db();
check('a Mac unlock with no machine field still answers 200', await ask(d, 'mac', {}, {}) === 200);
check('it stores machine, ip_day and country as null', d.files[0][0] === 'mac' && d.files[0][4] === null && d.files[0][5] === null && d.files[0][6] === null);
d = db();
await ask(d, 'gog', { machine: 'not-hex' });
check('a malformed machine field is stored as null, and the unlock still answers', d.files.length === 1 && d.files[0][4] === null);

d = db({ failFileTable: true });
check('a database without file_unlocks still unlocks: 200, the plain row kept', await ask(d, 'gog', { machine }) === 200 && d.rows.length === 1);
d = db();
const bad = await (async () => { const env = { MASTER_SECRET: master, GOG_FINGERPRINTS: fp, DB: d }; const r = await worker.fetch(new Request('https://unlock.test/v1/unlock', { method: 'POST', headers: { 'CF-Connecting-IP': ip }, body: JSON.stringify({ release, gog: rand(32), machine }) }), env); return r.status; })();
check('control: a refused proof answers 403 and is recorded with ok=0', bad === 403 && d.files.length === 1 && d.files[0][3] === 0);

console.log(fail ? `${fail} FAILED` : 'all passed');
process.exit(fail ? 1 : 0);
