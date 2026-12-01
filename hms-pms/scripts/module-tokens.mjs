#!/usr/bin/env node
// Đo TOKEN THẬT của một module /gen-module: cộng trường `usage` trong bản ghi (jsonl) của
//  (a) các agent con có nhãn `#<số module> - …` (pt-dev / pt-rev, kể cả vòng sửa), và
//  (b) phiên điều phối (phiên chính) trong khoảng thời gian của module.
// Khác `_bmad/tests/agent-cost.mjs` (đo KB kết quả công cụ để so sánh hành vi), tệp này đo số token
// mà API ghi nhận: input, cache ghi, cache đọc, output.
//
// Dùng:
//   node scripts/module-tokens.mjs --module 31 [--name Folio] [--since 2026-11-30T14:50:00Z] [--until ...] [--session <id>] [--save]
// --since / --until: khoảng của PHIÊN CHÍNH (mặc định: từ lúc lệnh /gen-module <số> được gõ trong bản ghi chính đến hiện tại).
// --from <ISO>: chỉ tính agent bắt đầu từ mốc này và phiên chính từ mốc này (tách ĐỢT 2 khỏi đợt 1).
// --save: ghi _contracts/_plan/agent-cost/<số>-<tên>-tokens.json (đối chiếu giữa các module).
// Lưu ý: số ĐÚNG theo bản ghi, nhưng phiên chính có thể xen việc khác ngoài module (gom theo khoảng thời gian);
// quy đổi «tương đương input» dùng hệ số giá công bố (cache đọc 0,1× · cache ghi 1,25× · output 5×) CHỈ để so sánh, không phải hoá đơn.
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const args = process.argv.slice(2);
const opt = (k, d) => { const i = args.indexOf('--' + k); return i >= 0 ? args[i + 1] : d; };
const has = (k) => args.includes('--' + k);
const no = opt('module');
if (!no) { console.error('Thiếu --module <số>'); process.exit(2); }
const appRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const slug = appRoot.replace(/[:\\/ ]/g, '-').replace(/-+/g, '-').replace(/^-/, '');
const projDir = path.join(os.homedir(), '.claude', 'projects');
const cand = fs.readdirSync(projDir).filter((d) => d.toLowerCase() === slug.toLowerCase() || d.toLowerCase().endsWith('hms-pms'));
if (!cand.length) { console.error('Không thấy thư mục dự án trong ' + projDir); process.exit(2); }
const base = path.join(projDir, cand[0]);
let session = opt('session');
if (!session) {
  const dirs = fs.readdirSync(base, { withFileTypes: true }).filter((d) => d.isDirectory() && fs.existsSync(path.join(base, d.name, 'subagents')));
  dirs.sort((a, b) => fs.statSync(path.join(base, b.name)).mtimeMs - fs.statSync(path.join(base, a.name)).mtimeMs);
  session = dirs[0]?.name;
}
if (!session) { console.error('Không thấy phiên'); process.exit(2); }

const readJsonl = (f) => fs.readFileSync(f, 'utf8').split('\n').filter(Boolean).map((l) => { try { return JSON.parse(l); } catch { return null; } }).filter(Boolean);
const zero = () => ({ turns: 0, input: 0, cacheWrite: 0, cacheRead: 0, output: 0 });
function sum(entries, from, to) {
  const byId = new Map();
  for (const o of entries) {
    const u = o.message?.usage; const id = o.message?.id;
    if (!u || !id) continue;
    const t = Date.parse(o.timestamp || '');
    if (from && t < from) continue;
    if (to && t > to) continue;
    const prev = byId.get(id);
    if (!prev || (u.output_tokens ?? 0) >= (prev.output_tokens ?? 0)) byId.set(id, u);
  }
  const r = zero();
  for (const u of byId.values()) {
    r.turns++; r.input += u.input_tokens ?? 0; r.cacheWrite += u.cache_creation_input_tokens ?? 0;
    r.cacheRead += u.cache_read_input_tokens ?? 0; r.output += u.output_tokens ?? 0;
  }
  return r;
}
const add = (a, b) => { for (const k of Object.keys(a)) a[k] += b[k]; return a; };
const equiv = (r) => Math.round(r.input + r.cacheWrite * 1.25 + r.cacheRead * 0.1 + r.output * 5);
const fmt = (n) => n.toLocaleString('vi-VN');

// (a) agent con
const subDir = path.join(base, session, 'subagents');
const agents = [];
for (const f of fs.readdirSync(subDir).filter((x) => x.endsWith('.meta.json'))) {
  const meta = JSON.parse(fs.readFileSync(path.join(subDir, f), 'utf8'));
  if (!new RegExp('^#' + no + '\\b').test(meta.description || '')) continue;
  const jf = path.join(subDir, f.replace('.meta.json', '.jsonl'));
  if (!fs.existsSync(jf)) continue;
  const entries = readJsonl(jf);
  const stamps = entries.map((e) => Date.parse(e.timestamp || '')).filter(Number.isFinite);
  agents.push({ label: meta.description, type: meta.agentType, model: meta.model, first: new Date(Math.min(...stamps)).toISOString(), last: new Date(Math.max(...stamps)).toISOString(), ...sum(entries) });
}
const fromAt = opt('from') ? Date.parse(opt('from')) : null;
if (fromAt) { for (let i = agents.length - 1; i >= 0; i--) if (Date.parse(agents[i].first) < fromAt) agents.splice(i, 1); }
agents.sort((a, b) => a.first.localeCompare(b.first));

// (b) phiên chính
const mainFile = path.join(base, session + '.jsonl');
const main = readJsonl(mainFile);
let since = opt('since') ? Date.parse(opt('since')) : (fromAt || null);
if (!since) {
  const re = new RegExp('Tham số\\*\\* \\(`' + no + '`\\)');
  const hit = main.find((o) => o.type === 'user' && re.test(JSON.stringify(o.message?.content ?? '')));
  since = hit ? Date.parse(hit.timestamp) : null;
}
const until = opt('until') ? Date.parse(opt('until')) : null;
const mainSum = since ? sum(main, since, until) : zero();

const total = zero();
for (const a of agents) add(total, a);
add(total, mainSum);

console.log(`Module #${no} — phiên ${session.slice(0, 8)} — đo theo bản ghi (token API thật, không phải KB)`);
console.log('');
console.log('Nguồn'.padEnd(34), 'lượt'.padStart(5), 'input'.padStart(10), 'cache ghi'.padStart(12), 'cache đọc'.padStart(14), 'output'.padStart(9), '≈ tương đương input'.padStart(22));
const row = (name, r) => console.log(name.padEnd(34), String(r.turns).padStart(5), fmt(r.input).padStart(10), fmt(r.cacheWrite).padStart(12), fmt(r.cacheRead).padStart(14), fmt(r.output).padStart(9), fmt(equiv(r)).padStart(22));
for (const a of agents) row(`${a.label} (${a.type})`, a);
row(`phiên điều phối${since ? ' từ ' + new Date(since).toISOString().slice(0, 16) : ' (chưa xác định mốc)'}`, mainSum);
console.log('-'.repeat(110));
row('TỔNG', total);
console.log('');
console.log(`Output ${fmt(total.output)} token · đọc lại từ cache ${fmt(total.cacheRead)} · ghi cache ${fmt(total.cacheWrite)} · input mới ${fmt(total.input)}`);

if (has('save')) {
  const name = opt('name', 'Module');
  const out = path.join(appRoot, '_contracts', '_plan', 'agent-cost', `${no}-${name}${opt('suffix', '')}-tokens.json`);
  fs.writeFileSync(out, JSON.stringify({ module: no, name, measuredAt: new Date().toISOString(), session, since: since ? new Date(since).toISOString() : null, agents, main: mainSum, total, equivInput: equiv(total) }, null, 1));
  console.log('Đã ghi ' + out);
}
