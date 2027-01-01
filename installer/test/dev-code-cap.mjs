// A developer's access code has no daily cap; every other code keeps 30 a day. Runs the Worker's own code in Node
// with a stand-in database: no network, no real code or secret.
//   node dev-code-cap.mjs <worker.js>
import { createHash, createHmac, generateKeyPairSync, randomBytes } from 'node:crypto';
import { copyFileSync, mkdtempSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const tmp = mkdtempSync(join(tmpdir(), 'dev-cap-'));
copyFileSync(process.argv[2], join(tmp, 'worker.mjs'));
const worker = (await import(pathToFileURL(join(tmp, 'worker.mjs')).href)).default;
const master = randomBytes(32).toString('hex'), release = randomBytes(16).toString('hex');
const DEV = 'ABCDEFGHJKLMNPQRSTUV', PLAIN = 'VUTSRQPNMLKJHGFEDCBA';
const sha = (s) => createHash('sha256').update(s).digest('hex');
const share = createHmac('sha256', Buffer.from(master, 'hex')).update('btucu-share|' + release).digest('hex');
const jwk = JSON.stringify(generateKeyPairSync('rsa', { modulusLength: 2048 }).privateKey.export({ format: 'jwk' }));

function env(used, { devOnly = false, revoked = 0, limited = false } = {}) {
  const DB = { prepare(sql) {
    let args = [];
    const q = {
      bind(...a) { args = a; return q; },
      async first() {
        const isDev = args[0] === sha(DEV);
        if (/COUNT\(\*\)/.test(sql)) return { n: used };
        if (/JOIN developers/.test(sql)) return isDev ? { name: 'dev', revoked, dlc: '' } : null;
        if (/FROM developers/.test(sql)) return isDev ? { d: 1 } : null;
        if (/FROM codes/.test(sql)) return { revoked };
        if (/FROM dev_only/.test(sql)) return devOnly ? { d: 1 } : null;
        return null;
      },
      async all() { return { results: [] }; },
      async run() { return {}; },
    };
    return q;
  } };
  return { MASTER_SECRET: master, DEV_SIGNING_KEY: jwk, DB, LIMITER: { limit: async () => ({ success: !limited }) } };
}
async function ask(e, code, path = '/v1/unlock') {
  const r = await worker.fetch(new Request('https://unlock.test' + path, { method: 'POST', body: JSON.stringify({ release, code }) }), e);
  return { status: r.status, body: await r.json() };
}
let fail = 0;
const check = (what, ok) => { console.log((ok ? 'ok   ' : 'FAIL ') + what); if (!ok) fail++; };
let a = await ask(env(30), DEV);
check('a developer code at 30 unlocks gets the share', a.status === 200 && a.body.share === share);
a = await ask(env(30), PLAIN);
check('an ordinary code at 30 is refused (429)', a.status === 429 && a.body.error === 'slow-down');
a = await ask(env(29), PLAIN);
check('an ordinary code at 29 gets the share', a.status === 200 && a.body.share === share);
a = await ask(env(30), DEV, '/v1/dev-token');
check('a developer token is issued at 30', a.status === 200 && /^UCUDEV1\./.test(a.body.token));
a = await ask(env(0), PLAIN, '/v1/dev-token');
check('an ordinary code gets no developer token', a.status === 403);
a = await ask(env(30, { revoked: 1 }), DEV);
check('a revoked developer code is refused', a.status === 403 && a.body.error === 'code');
a = await ask(env(0, { devOnly: true }), PLAIN);
check('a developer-only release refuses an ordinary code', a.status === 403 && a.body.error === 'dev-only');
a = await ask(env(30, { devOnly: true }), DEV);
check('a developer-only release opens for a developer code', a.status === 200);
a = await ask(env(0, { limited: true }), DEV);
check('the per-IP limit still applies to a developer code', a.status === 429);
process.exit(fail ? 1 : 0);
