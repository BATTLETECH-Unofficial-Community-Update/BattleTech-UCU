// The unlock server's Linux route (keyserver/src/worker.js, fileUnlock with the Linux route), run as the Worker's own code in Node with a
// stand-in database (no Cloudflare, no network, no real secret or fingerprint). Proofs are computed here from the formulas in the
// design (HMAC-SHA256, key = the install's fingerprint, "btucu-linux|" + the release id; share = HMAC(master, "btucu-share-linux|" +
// release id)), not by the installer's code. The Mac and GOG routes' own answers are checked too, and each route against the others.
//   node linux-worker.mjs <worker.js> <fingerprint hex of a synthetic Linux install>     (the fingerprint is never printed)
import { createHmac, randomBytes } from 'node:crypto';
import { copyFileSync, mkdtempSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const [, , workerPath, linuxFp] = process.argv;
const tmp = mkdtempSync(join(tmpdir(), 'linux-worker-'));
copyFileSync(workerPath, join(tmp, 'worker.mjs'));   // the file as it is; .mjs so Node reads it as a module
const worker = (await import(pathToFileURL(join(tmp, 'worker.mjs')).href)).default;
const hmac = (keyHex, msg) => createHmac('sha256', Buffer.from(keyHex, 'hex')).update(msg).digest('hex');
const rand = (n) => randomBytes(n).toString('hex');
const master = rand(32), otherFp = rand(32), gogFp = rand(32), macFp = rand(32), release = rand(16);

function db(settings = {}, retired = []) {
  const rows = [], files = [];
  return {
    rows, files,
    prepare(sql) {
      let args = [];
      const q = {
        bind(...a) { args = a; return q; },
        async first() { return /FROM retired/.test(sql) && retired.includes(args[0]) ? { r: 1 } : null; },
        async all() { return { results: Object.entries(settings).map(([key, value]) => ({ key, value })) }; },
        async run() { if (/INSERT INTO unlocks/.test(sql)) rows.push(args); if (/INSERT INTO file_unlocks/.test(sql)) files.push(args); return {}; },
      };
      return q;
    },
  };
}
async function ask(env, body) {
  const r = await worker.fetch(new Request('https://unlock.test/v1/unlock', { method: 'POST', body: JSON.stringify(body) }), env);
  return { status: r.status, body: await r.json() };
}
let fail = 0;
const check = (what, ok) => { console.log((ok ? 'ok   ' : 'FAIL ') + what); if (!ok) fail++; };
const linuxProof = (fp, rel = release) => hmac(fp, 'btucu-linux|' + rel);
const macProof = (fp, rel = release) => hmac(fp, 'btucu-mac|' + rel);
const gogProof = (fp, rel = release) => hmac(fp, 'btucu-gog|' + rel);
const linuxShare = hmac(master, 'btucu-share-linux|' + release), macShare = hmac(master, 'btucu-share-mac|' + release), gogShare = hmac(master, 'btucu-share|' + release);
const E = (over = {}, d = db()) => ({ MASTER_SECRET: master, DB: d, ...over });
let d, env, a;

// The Linux route.
d = db(); env = E({ LINUX_FINGERPRINTS: `${otherFp},${linuxFp}` }, d);
a = await ask(env, { release, linux: linuxProof(linuxFp) });
check(`a Linux fingerprint in LINUX_FINGERPRINTS is accepted: ${a.status}, the release's Linux share (label btucu-share-linux|)`, a.status === 200 && a.body.share === linuxShare);
check('the Linux share is neither the Mac share nor the release\'s ordinary share', linuxShare !== macShare && linuxShare !== gogShare);
check('the unlock is recorded as the "linux" route, with no proof and no fingerprint in the record', d.rows.length === 1 && d.rows[0][0] === 'linux' && !JSON.stringify(d.rows).includes(linuxFp));
a = await ask(env, { release, linux: linuxProof(linuxFp), machine: 'ab'.repeat(32) });
check('a machine hash is stored only keyed again (file_unlocks, route linux, not the value sent)', d.files.length === 2 && d.files[1][0] === 'linux' && d.files[1][4] !== 'ab'.repeat(32) && /^[0-9a-f]{64}$/.test(d.files[1][4]));
a = await ask(env, { release, linux: linuxProof(rand(32)) });
check(`control: a fingerprint the server doesn't hold is refused: ${a.status} ${a.body.error}`, a.status === 403 && a.body.error === 'linux');
a = await ask(env, { release, linux: linuxProof(linuxFp, rand(16)) });
check('control: a proof for another release is refused', a.status === 403 && a.body.error === 'linux');
const good = linuxProof(linuxFp); const flipped = good.slice(0, 63) + (good[63] === '0' ? '1' : '0');
a = await ask(env, { release, linux: flipped });
check('a proof with one bit wrong is refused', a.status === 403 && a.body.error === 'linux');
a = await ask(env, { release, linux: good.slice(0, 63) });
check('a proof of 63 digits is a bad request', a.status === 400 && a.body.error === 'bad-request');
env = E({ LINUX_FINGERPRINTS: otherFp });
a = await ask(env, { release, linux: linuxProof(linuxFp) });
check('control: the same proof, with the Linux fingerprint left out of the list, is refused', a.status === 403 && a.body.error === 'linux');
for (const unset of [undefined, '', 'not-a-fingerprint']) {
  env = E({ ...(unset === undefined ? {} : { LINUX_FINGERPRINTS: unset }), GOG_FINGERPRINTS: linuxFp, MAC_FINGERPRINTS: linuxFp });
  a = await ask(env, { release, linux: linuxProof(linuxFp) });
  check(`LINUX_FINGERPRINTS ${unset === undefined ? 'unset' : `"${unset}"`} (the same fingerprint in the GOG and Mac lists): the Linux route is off: ${a.status} ${a.body.error}`, a.status === 503 && a.body.error === 'linux-off');
}
env = E({ LINUX_FINGERPRINTS: linuxFp }, db({ linux: 'off', linux_message: 'switched off' }));
a = await ask(env, { release, linux: linuxProof(linuxFp) });
check(`its own off switch (settings linux, linux_message): ${a.status} ${a.body.error} "${a.body.message}"`, a.status === 503 && a.body.error === 'linux-off' && a.body.message === 'switched off');
env = E({ LINUX_FINGERPRINTS: linuxFp, MAC_FINGERPRINTS: macFp, GOG_FINGERPRINTS: gogFp }, db({ gog: 'off', mac: 'off' }));
a = await ask(env, { release, linux: linuxProof(linuxFp) });
check('the GOG and Mac off switches do not switch Linux off', a.status === 200 && a.body.share === linuxShare);
env = E({ LINUX_FINGERPRINTS: linuxFp, MAC_FINGERPRINTS: macFp, GOG_FINGERPRINTS: gogFp }, db({ linux: 'off' }));
a = await ask(env, { release, mac: macProof(macFp) });
check('the Linux off switch does not switch Mac off', a.status === 200 && a.body.share === macShare);
a = await ask(env, { release, gog: gogProof(gogFp) });
check('the Linux off switch does not switch GOG off', a.status === 200 && a.body.share === gogShare);
env = E({ LINUX_FINGERPRINTS: linuxFp }, db({}, [release]));
a = await ask(env, { release, linux: linuxProof(linuxFp) });
check(`a retired release is withdrawn: ${a.status} ${a.body.error}`, a.status === 410 && a.body.error === 'release');
env = E({ LINUX_FINGERPRINTS: linuxFp }, db({ open: 'false' }));
a = await ask(env, { release, linux: linuxProof(linuxFp) });
check(`the open/closed switch applies: ${a.status} ${a.body.error}`, a.status === 503 && a.body.error === 'closed');

// The routes against each other.
env = E({ LINUX_FINGERPRINTS: linuxFp, MAC_FINGERPRINTS: macFp, GOG_FINGERPRINTS: gogFp });
a = await ask(env, { release, linux: macProof(macFp) });
check(`a Mac proof sent in the "linux" field is refused: ${a.status} ${a.body.error}`, a.status === 403 && a.body.error === 'linux');
a = await ask(env, { release, linux: gogProof(gogFp) });
check(`a GOG proof sent in the "linux" field is refused: ${a.status} ${a.body.error}`, a.status === 403 && a.body.error === 'linux');
a = await ask(env, { release, mac: linuxProof(linuxFp) });
check(`a Linux proof sent in the "mac" field is refused: ${a.status} ${a.body.error}`, a.status === 403 && a.body.error === 'mac');
a = await ask(env, { release, gog: linuxProof(linuxFp) });
check(`a Linux proof sent in the "gog" field is refused: ${a.status} ${a.body.error}`, a.status === 403 && a.body.error === 'gog');
a = await ask(env, { release, linux: macProof(linuxFp) });
check('a proof made with the Linux fingerprint and the Mac label, in the "linux" field, is refused', a.status === 403 && a.body.error === 'linux');
a = await ask(env, { release, linux: gogProof(linuxFp) });
check('a proof made with the Linux fingerprint and the GOG label, in the "linux" field, is refused', a.status === 403 && a.body.error === 'linux');
a = await ask(env, { release, mac: macProof(macFp) });
check('control: the Mac route still answers a Mac proof with the Mac share', a.status === 200 && a.body.share === macShare);
a = await ask(env, { release, gog: gogProof(gogFp) });
check('control: the GOG route still answers a GOG proof with the ordinary share', a.status === 200 && a.body.share === gogShare);
env = E({ MAC_FINGERPRINTS: linuxFp });
a = await ask(env, { release, mac: macProof(linuxFp) });
check('a Linux fingerprint put in MAC_FINGERPRINTS by mistake gets the Mac share for a mac proof, never the Linux share', a.status === 200 && a.body.share === macShare && a.body.share !== linuxShare);
a = await ask(env, { release, linux: linuxProof(linuxFp) });
check('...and that list does not make the Linux route accept it', a.status === 503 && a.body.error === 'linux-off');
env = E({ GOG_FINGERPRINTS: gogFp, MAC_FINGERPRINTS: macFp });
a = await ask(env, { release, linux: linuxProof(gogFp) });
check('a GOG fingerprint in GOG_FINGERPRINTS does not open the Linux route', a.status === 503 && a.body.error === 'linux-off');
a = await ask(env, { release, linux: linuxProof(macFp) });
check('a Mac fingerprint in MAC_FINGERPRINTS does not open the Linux route', a.status === 503 && a.body.error === 'linux-off');
console.log(fail === 0 ? 'ALL OK' : `FAILED: ${fail} check(s)`);
process.exit(fail);
