// The unlock server's own code (keyserver/src/worker.js) on 127.0.0.1, with a stand-in database and a stand-in for Valve: any ticket is
// taken for one account's. Throwaway secrets only. Logs one line a request: which route, which platform, the answer.
//   node linux-replace.mjs <worker.js> <master.txt> <fingerprints, one a line> <port> <log>
import { appendFileSync, copyFileSync, mkdtempSync, readFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const [, , workerPath, master, prints, port, log] = process.argv;
const copy = join(mkdtempSync(join(tmpdir(), 'linux-replace-')), 'worker.mjs');
copyFileSync(workerPath, copy);
const worker = (await import(pathToFileURL(copy).href)).default;
const ID = '7656119' + '0'.repeat(10);
globalThis.fetch = async () => new Response(JSON.stringify({ response: { params: { result: 'OK', steamid: ID, ownersteamid: ID, vacbanned: false, publisherbanned: false } } }));
const q = { bind: () => q, first: async () => null, all: async () => ({ results: [] }), run: async () => ({}) };
const known = readFileSync(prints, 'utf8').trim().split(/\s+/).join(',');
const env = { MASTER_SECRET: readFileSync(master, 'utf8').trim(), STEAM_WEBAPI_KEY: 'x', LINUX_FINGERPRINTS: known, MAC_FINGERPRINTS: known, DB: { prepare: () => q } };
createServer(async (req, res) => {
  let body = '';
  for await (const c of req) body += c;
  const r = await worker.fetch(new Request('http://unlock.test' + req.url, { method: req.method, body }), env);
  const b = JSON.parse(body);
  appendFileSync(log, `${b.steam ? 'steam ' + (b.steam.length > 400 ? 'ticket' : 'short') : b.linux || b.mac ? 'files' : '?'} ${b.platform || '-'} ${r.status}\n`);
  res.writeHead(r.status, { 'content-type': 'application/json' });
  res.end(await r.text());
}).listen(Number(port), '127.0.0.1');
