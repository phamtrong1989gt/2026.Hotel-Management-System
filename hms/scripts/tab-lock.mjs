#!/usr/bin/env node
// tab-lock — KHOÁ nhẹ cho nhiều tab Claude cùng làm MỘT repo phần mềm (D-10 của PMS: mỗi tab một module độc lập).
//
// Vì sao: các tab dùng chung MỘT cây làm việc nên (1) cùng sửa các tệp nối chung (PmsModule.cs, IPmsDbContext.cs, main.routes.ts…) và (2) cùng `dotnet build` / `dotnet test` / `npm run check`
//   (khoá DLL MSB3027 / MSB3021; hai bản dựng đè nhau). Công cụ này cho MỖI tên khoá một người giữ tại một thời điểm; người sau đợi hoặc nhận "BẬN" kèm tên người đang giữ.
//
// Dùng (Node thuần, không npm; chạy ở đâu cũng được — mặc định repo = thư mục tổ tiên GẦN NHẤT của thư mục hiện tại có `app.yaml`, không có thì chính thư mục hiện tại; ép bằng --repo):
//   node scripts/tab-lock.mjs acquire --name build --owner GuestClass [--ttl 1800] [--wait 0]        giữ khoá; 0 = được · 3 = BẬN (in người giữ) · 2 = sai tham số
//   node scripts/tab-lock.mjs acquire --file BE/Modules/App.Modules.PMS/PmsModule.cs --owner GuestClass     khoá TỆP (đường dẫn tính từ repo; không phân biệt hoa thường / dấu gạch)
//   node scripts/tab-lock.mjs beat    --name build --owner GuestClass [--ttl 1800]                  gia hạn khi làm lâu (chỉ người giữ)
//   node scripts/tab-lock.mjs release --name build --owner GuestClass [--force]                     nhả; 0 = nhả · 4 = không phải người giữ (không --force)
//   node scripts/tab-lock.mjs status  [--json]                                                      liệt kê khoá: tên · người giữ · tuổi · còn hạn · trạng thái (sống / hết hạn / chết)
//   node scripts/tab-lock.mjs run     --name build [--owner X] [--wait 1800] [--ttl 3600] -- dotnet build …    giữ khoá SUỐT lệnh rồi nhả (kể cả lệnh lỗi); trả mã thoát của lệnh; đợi quá --wait ⇒ thoát 3
//   node scripts/tab-lock.mjs --selftest                                                            tự kiểm bằng nhiều tiến trình thật trong thư mục tạm (ca thuận + ca phá)
// `--owner` mặc định lấy biến môi trường PT_TAB_OWNER (đặt MỘT lần mỗi tab = tên module). `run` không cần --owner (tự đặt run-<pid>).
// Khoá chết tự dọn: khoá `run` có pid — pid không còn sống ⇒ khoá chết; khoá `acquire` thủ công hết hạn (--ttl) ⇒ bị dọn. Người sau nhận khoá và in một dòng "đã dọn khoá chết của …".
// Trạng thái khoá nằm ở thư mục tạm của máy (os.tmpdir()/pt-tab-locks/<băm đường dẫn repo>/), KHÔNG vào git; đổi bằng biến PT_TAB_LOCK_DIR. Chỉ ghi trong thư mục đó.
// Mã thoát: 0 đạt · 2 sai tham số · 3 BẬN · 4 không phải người giữ · (run) mã thoát của lệnh con.

import crypto from 'node:crypto';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import process from 'node:process';
import { spawn, spawnSync } from 'node:child_process';
import { fileURLToPath, pathToFileURL } from 'node:url';

const sha = (s) => crypto.createHash('sha1').update(s).digest('hex');
const nowMs = () => Date.now();
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

/**
 * Hàm làm gì: tìm thư mục repo phần mềm — tổ tiên gần nhất của `from` có `app.yaml`; không có thì chính `from`.
 * @param {string} from Thư mục bắt đầu. @returns {string} Đường dẫn tuyệt đối (đã `realpath`).
 */
export function findRepo(from) {
  let d = path.resolve(from);
  for (;;) {
    if (fs.existsSync(path.join(d, 'app.yaml'))) return fs.realpathSync(d);
    const up = path.dirname(d);
    if (up === d) return fs.realpathSync(path.resolve(from));
    d = up;
  }
}

/** Hàm làm gì: thư mục chứa khoá của một repo. Biến PT_TAB_LOCK_DIR đổi gốc (dùng cho kiểm thử). */
export function lockDir(repo) {
  const root = process.env.PT_TAB_LOCK_DIR || path.join(os.tmpdir(), 'pt-tab-locks');
  const dir = path.join(root, sha(path.resolve(repo).toLowerCase()).slice(0, 12));
  fs.mkdirSync(dir, { recursive: true });
  return dir;
}

/** Hàm làm gì: chuẩn hoá tên khoá TỆP: tương đối repo, dấu `/`, chữ thường (Windows không phân biệt hoa thường). */
export function fileLockName(repo, file) {
  const abs = path.isAbsolute(file) ? file : path.join(repo, file);
  return 'file:' + path.relative(repo, abs).split(path.sep).join('/').replace(/\\/g, '/').toLowerCase();
}

const lockPath = (dir, name) => path.join(dir, sha(name).slice(0, 16) + '.json');

function pidAlive(pid) {
  if (!Number.isInteger(pid) || pid <= 0) return false;
  try { process.kill(pid, 0); return true; } catch (e) { return e.code === 'EPERM'; }
}

/** Hàm làm gì: đọc một khoá; null nếu không có / hỏng. */
function readLock(p) {
  try { return JSON.parse(fs.readFileSync(p, 'utf8')); } catch { return null; }
}

/** Hàm làm gì: trạng thái của một khoá đã đọc: `live` (còn hiệu lực) | `expired` (quá hạn) | `dead` (khoá `run` mà tiến trình đã chết). */
export function lockState(l, t = nowMs()) {
  if (!l) return 'dead';
  if (l.mode === 'run' && !pidAlive(l.pid)) return 'dead';
  if (t > l.expiresAt) return 'expired';
  return 'live';
}

const fmtAge = (ms) => (ms < 90_000 ? `${Math.round(ms / 1000)}s` : `${Math.round(ms / 60_000)} phút`);
const busyMsg = (l, t = nowMs()) => `BẬN: khoá «${l.name}» do «${l.owner}» giữ ${fmtAge(t - l.acquiredAt)} (còn hạn ${fmtAge(Math.max(0, l.expiresAt - t))}${l.mode === 'run' ? `; lệnh pid ${l.pid}` : ''}) — đợi (--wait) hoặc làm việc khác`;

/**
 * Hàm làm gì: thử giữ khoá MỘT lần (nguyên tử: tạo tệp `wx`). Khoá chết / hết hạn của người khác được dọn rồi thử lại; cùng chủ thì gia hạn.
 * @param {{dir:string,name:string,owner:string,ttlMs:number,mode:'manual'|'run',pid?:number}} a
 * @returns {{ok:true,cleaned?:object}|{ok:false,holder:object}} Tác dụng phụ: ghi / đổi tên tệp trong `dir`.
 */
export function tryAcquire({ dir, name, owner, ttlMs, mode, pid }) {
  const p = lockPath(dir, name);
  let cleaned;
  for (let i = 0; i < 6; i++) {
    const rec = { name, owner, mode, pid: pid ?? process.pid, host: os.hostname(), acquiredAt: nowMs(), expiresAt: nowMs() + ttlMs };
    try {
      fs.writeFileSync(p, JSON.stringify(rec), { flag: 'wx' });
      return { ok: true, cleaned };
    } catch (e) {
      if (e.code !== 'EEXIST') throw e;
    }
    const cur = readLock(p);
    if (cur && cur.owner === owner && cur.mode === mode && mode === 'manual') {   // cùng chủ: gia hạn (vào lại không bị chặn)
      fs.writeFileSync(p, JSON.stringify({ ...cur, expiresAt: nowMs() + ttlMs }));
      return { ok: true };
    }
    const st = lockState(cur);
    if (st === 'live') return { ok: false, holder: cur };
    // chết / hết hạn: đổi tên (chỉ MỘT tiến trình thắng) rồi thử tạo lại
    try { fs.renameSync(p, `${p}.stale-${nowMs()}-${process.pid}-${i}`); cleaned = cur ?? { name, owner: '(tệp hỏng)' }; } catch { /* tiến trình khác đã dọn */ }
  }
  return { ok: false, holder: readLock(p) ?? { name, owner: '(không đọc được)', acquiredAt: nowMs(), expiresAt: nowMs(), mode: 'manual' } };
}

/**
 * Hàm làm gì: nhả khoá nếu `owner` đúng chủ (hoặc `force`). @returns {'released'|'absent'|'not-owner'}
 */
export function releaseLock({ dir, name, owner, force }) {
  const p = lockPath(dir, name);
  const cur = readLock(p);
  if (!fs.existsSync(p)) return 'absent';
  if (!force && cur && cur.owner !== owner) return 'not-owner';
  try { fs.unlinkSync(p); } catch { /* đã bị dọn */ }
  return 'released';
}

/** Hàm làm gì: liệt kê khoá hiện có (kèm trạng thái). */
export function listLocks(dir) {
  const t = nowMs();
  return fs.readdirSync(dir).filter((f) => f.endsWith('.json')).map((f) => readLock(path.join(dir, f))).filter(Boolean)
    .map((l) => ({ ...l, state: lockState(l, t), ageMs: t - l.acquiredAt, leftMs: l.expiresAt - t })).sort((a, b) => a.name.localeCompare(b.name));
}

/** Hàm làm gì: đợi tới khi giữ được khoá hoặc hết `waitMs`. @returns kết quả `tryAcquire` cuối. */
async function acquireWait(args, waitMs) {
  const end = nowMs() + waitMs;
  let r = tryAcquire(args);
  while (!r.ok && nowMs() < end) { await sleep(Math.min(1000, Math.max(100, end - nowMs()))); r = tryAcquire(args); }
  return r;
}

function parseArgs(argv) {
  const o = { _: [], rest: [] };
  const flags = new Set(['force', 'json']);
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    if (a === '--') { o.rest = argv.slice(i + 1); break; }
    if (a.startsWith('--')) { const k = a.slice(2); if (flags.has(k)) o[k] = true; else o[k] = argv[++i]; } else o._.push(a);
  }
  return o;
}

/**
 * Hàm làm gì: chạy một lệnh CLI của công cụ. @param {string[]} argv Đối số sau `node tab-lock.mjs`. @returns {Promise<number>} Mã thoát. Tác dụng phụ: in ra stdout / stderr.
 */
export async function main(argv) {
  const o = parseArgs(argv);
  const cmd = o._[0];
  if (!['acquire', 'release', 'beat', 'status', 'run'].includes(cmd)) { console.error('Lệnh: acquire | release | beat | status | run  (xem đầu tệp)'); return 2; }
  const repo = o.repo ? fs.realpathSync(path.resolve(o.repo)) : findRepo(process.cwd());
  const dir = lockDir(repo);
  if (cmd === 'status') {
    const L = listLocks(dir);
    if (o.json) console.log(JSON.stringify(L, null, 2));
    else if (!L.length) console.log(`không có khoá nào (repo ${repo})`);
    else for (const l of L) console.log(`${l.state === 'live' ? 'SỐNG ' : l.state === 'expired' ? 'HẾT HẠN' : 'CHẾT '} ${l.name} · ${l.owner} · ${l.mode} · giữ ${fmtAge(l.ageMs)} · ${l.leftMs > 0 ? 'còn ' + fmtAge(l.leftMs) : 'quá hạn ' + fmtAge(-l.leftMs)}`);
    return 0;
  }
  const name = o.file ? fileLockName(repo, o.file) : o.name;
  if (!name) { console.error('Thiếu --name hoặc --file'); return 2; }
  const ttlMs = Math.max(1, Number(o.ttl ?? (cmd === 'run' ? 3600 : 1800))) * 1000;
  if (cmd === 'run') {
    if (!o.rest.length) { console.error('Thiếu lệnh sau `--`'); return 2; }
    const owner = o.owner || process.env.PT_TAB_OWNER || `run-${process.pid}`;
    const r = await acquireWait({ dir, name, owner, ttlMs, mode: 'run', pid: process.pid }, Math.max(0, Number(o.wait ?? 1800)) * 1000);
    if (!r.ok) { console.error(busyMsg(r.holder)); return 3; }
    if (r.cleaned) console.error(`đã dọn khoá chết của «${r.cleaned.owner}» (${name})`);
    let code = 1;
    const release = () => releaseLock({ dir, name, owner, force: false });
    // Windows: `npm` / `dotnet` cần shell (tệp .cmd); đường dẫn tệp thật (vd node.exe có dấu cách) chạy trực tiếp để KHÔNG vỡ vì dấu cách. Đối số có dấu cách: người gọi tự bọc nháy.
    // Tệp thật KHÔNG phải .exe (vd `node_modules/.bin/ngc` là shim sh không đuôi, trên Windows chỉ bản `.cmd` cạnh nó chạy được — trước đây thoát 127,
    // _pending 2026-11-21 `tab-lock-run-khong-chay-shim-node-modules-bin`) ⇒ dùng bản .cmd qua shell.
    let cmd0 = o.rest[0];
    let useShell = process.platform === 'win32' && !fs.existsSync(cmd0);
    if (process.platform === 'win32' && !useShell && !/\.(exe|com)$/i.test(cmd0)) {
      if (/\.(cmd|bat)$/i.test(cmd0)) { cmd0 = path.resolve(cmd0); useShell = true; }
      else if (fs.existsSync(cmd0 + '.cmd')) { cmd0 = path.resolve(cmd0 + '.cmd'); useShell = true; }
    }
    // Bọc nháy cả đối số có ký tự shell | & < > ^ ( ) % (vd bộ lọc dotnet "A|B" — không bọc thì cmd hiểu `|` là đường ống).
    const quote = (a) => (/[\s"|&<>^()%]/.test(a) ? `"${a.replace(/"/g, '\\"')}"` : a);
    // Qua shell: ghép MỘT chuỗi lệnh (đối số có dấu cách được bọc nháy) — truyền mảng đối số cùng `shell: true` bị Node cảnh báo DEP0190.
    const child = useShell
      ? spawn([cmd0, ...o.rest.slice(1)].map(quote).join(' '), { stdio: 'inherit', shell: true, cwd: process.cwd() })
      : spawn(cmd0, o.rest.slice(1), { stdio: 'inherit', cwd: process.cwd() });
    const forward = () => { try { child.kill(); } catch { /* đã thoát */ } };
    process.on('SIGINT', forward); process.on('SIGTERM', forward);
    code = await new Promise((res) => { child.on('exit', (c) => res(c ?? 1)); child.on('error', () => res(127)); });
    release();
    return code;
  }
  const owner = o.owner || process.env.PT_TAB_OWNER;
  if (!owner) { console.error('Thiếu --owner (hoặc biến PT_TAB_OWNER) — tên ổn định của tab / module'); return 2; }
  if (cmd === 'acquire') {
    const r = await acquireWait({ dir, name, owner, ttlMs, mode: 'manual' }, Math.max(0, Number(o.wait ?? 0)) * 1000);
    if (!r.ok) { console.error(busyMsg(r.holder)); return 3; }
    if (r.cleaned) console.error(`đã dọn khoá chết của «${r.cleaned.owner}» (${name})`);
    console.log(`đã giữ khoá «${name}» cho «${owner}» (hạn ${Math.round(ttlMs / 1000)}s)`);
    return 0;
  }
  if (cmd === 'beat') {
    const p = lockPath(dir, name); const cur = readLock(p);
    if (!cur || cur.owner !== owner) { console.error(`không giữ khoá «${name}»${cur ? ` (đang là «${cur.owner}»)` : ''}`); return 4; }
    fs.writeFileSync(p, JSON.stringify({ ...cur, expiresAt: nowMs() + ttlMs }));
    console.log(`đã gia hạn «${name}» thêm ${Math.round(ttlMs / 1000)}s`);
    return 0;
  }
  const r = releaseLock({ dir, name, owner, force: Boolean(o.force) });
  if (r === 'not-owner') { console.error(`không phải người giữ khoá «${name}» — dùng --force nếu chắc chắn`); return 4; }
  console.log(r === 'absent' ? `khoá «${name}» không có (đã nhả hoặc đã dọn)` : `đã nhả khoá «${name}»`);
  return 0;
}

// ───────────────────────────── tự kiểm ─────────────────────────────
const SELF = fileURLToPath(import.meta.url);
const run = (env, args, opts = {}) => spawnSync(process.execPath, [SELF, ...args], { encoding: 'utf8', env: { ...process.env, ...env }, ...opts });

/**
 * Hàm làm gì: tự kiểm bằng tiến trình thật (kho giả + thư mục khoá trong thư mục tạm). @returns {Promise<number>} Số ca SAI (0 = đạt). Tác dụng phụ: in từng ca.
 */
export async function selftest() {
  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'tablock-'));
  const repo = path.join(tmp, 'repo'); fs.mkdirSync(path.join(repo, 'BE'), { recursive: true }); fs.writeFileSync(path.join(repo, 'app.yaml'), 'code: X\n');
  const env = { PT_TAB_LOCK_DIR: path.join(tmp, 'locks'), PT_TAB_OWNER: '' };
  const A = (...a) => run(env, [...a, '--repo', repo]);
  let bad = 0;
  const check = (label, ok, extra = '') => { console.log(`${ok ? 'OK ' : 'SAI'} ${label}${ok ? '' : ' → ' + extra}`); if (!ok) bad++; };

  let r = A('acquire', '--name', 'build', '--owner', 'tabA');
  check('tab A giữ khoá build', r.status === 0, r.stderr);
  r = A('acquire', '--name', 'build', '--owner', 'tabB');
  check('CA PHÁ: tab B xin cùng khoá ⇒ BẬN (3) và nêu tên người giữ', r.status === 3 && r.stderr.includes('tabA'), r.stderr + r.status);
  r = A('acquire', '--name', 'other', '--owner', 'tabB');
  check('khoá khác tên độc lập', r.status === 0, r.stderr);
  r = A('acquire', '--name', 'build', '--owner', 'tabA');
  check('cùng chủ vào lại ⇒ gia hạn, không bị chặn', r.status === 0, r.stderr);
  r = A('release', '--name', 'build', '--owner', 'tabB');
  check('CA PHÁ: người không giữ nhả ⇒ 4', r.status === 4, r.stderr + r.status);
  r = A('release', '--name', 'build', '--owner', 'tabA');
  check('chủ nhả được', r.status === 0, r.stderr);
  r = A('acquire', '--name', 'build', '--owner', 'tabB');
  check('sau khi nhả, tab B giữ được', r.status === 0, r.stderr);
  A('release', '--name', 'build', '--owner', 'tabB'); A('release', '--name', 'other', '--owner', 'tabB');

  r = A('acquire', '--file', 'BE\\Modules\\PmsModule.cs', '--owner', 'tabA');
  const r2 = A('acquire', '--file', 'be/modules/pmsmodule.cs', '--owner', 'tabB');
  check('khoá TỆP: hai cách viết đường dẫn (gạch ngược / hoa thường) là MỘT khoá', r.status === 0 && r2.status === 3, r.stderr + r2.stderr);
  A('release', '--file', 'BE/Modules/PmsModule.cs', '--owner', 'tabA');

  A('acquire', '--name', 'ttl', '--owner', 'tabA', '--ttl', '1');
  await sleep(1300);
  r = A('acquire', '--name', 'ttl', '--owner', 'tabB');
  check('khoá thủ công HẾT HẠN ⇒ tab sau nhận và báo đã dọn', r.status === 0 && r.stderr.includes('đã dọn khoá chết của «tabA»'), r.stderr + r.status);
  A('release', '--name', 'ttl', '--owner', 'tabB');

  A('acquire', '--name', 'w', '--owner', 'tabA', '--ttl', '2');
  const t0 = nowMs();
  r = A('acquire', '--name', 'w', '--owner', 'tabB', '--wait', '6');
  check('--wait: đợi tới khi người giữ hết hạn rồi nhận', r.status === 0 && nowMs() - t0 >= 1000, `${r.status} ${nowMs() - t0}ms ${r.stderr}`);
  A('release', '--name', 'w', '--owner', 'tabB');

  r = run(env, ['run', '--name', 'build', '--repo', repo, '--', process.execPath, '-e', 'process.exit(7)']);
  const s = A('status', '--json');
  check('run: trả mã thoát của lệnh con (7) và NHẢ khoá dù lệnh lỗi', r.status === 7 && JSON.parse(s.stdout).length === 0, `${r.status} ${s.stdout}`);

  r = run(env, ['run', '--name', 'quote', '--repo', repo, '--', 'echo', 'a|b&c']);
  check('run qua shell: đối số có | và & KHÔNG bị shell hiểu là đường ống / nối lệnh', r.status === 0 && r.stdout.includes('a|b&c'), `${r.status} ${r.stdout} ${r.stderr}`);

  // shim `.bin/<tool>` (tệp sh không đuôi + bản .cmd cạnh nó; đường dẫn có dấu cách): chạy được qua `run` (Windows; nơi khác không có khái niệm này)
  if (process.platform === 'win32') {
    const sd = fs.mkdtempSync(path.join(os.tmpdir(), 'tl shim '));
    fs.mkdirSync(path.join(sd, 'bin'));
    fs.writeFileSync(path.join(sd, 'bin', 'tool'), '#!/bin/sh\necho shim-sh\n');
    fs.writeFileSync(path.join(sd, 'bin', 'tool.cmd'), '@echo shim-cmd\r\n');
    r = run(env, ['run', '--name', 'shim', '--repo', repo, '--', path.join(sd, 'bin', 'tool')]);
    check('run: shim .bin không đuôi (có bản .cmd cạnh) chạy được, không thoát 127', r.status === 0 && r.stdout.includes('shim-cmd'), `${r.status} ${r.stdout} ${r.stderr}`);
    fs.rmSync(sd, { recursive: true, force: true });
  }

  // hai tiến trình xin CÙNG khoá cùng lúc: đúng MỘT thắng
  const two = await Promise.all([0, 1].map((i) => new Promise((res) => {
    const c = spawn(process.execPath, [SELF, 'acquire', '--name', 'race', '--owner', `r${i}`, '--repo', repo], { env: { ...process.env, ...env }, stdio: 'ignore' });
    c.on('exit', (code) => res(code));
  })));
  check('đua nguyên tử: hai tiến trình cùng xin ⇒ đúng một 0 và một 3', two.slice().sort().join() === '0,3', two.join());
  A('release', '--name', 'race', '--owner', 'r0', '--force');

  // khoá run mà tiến trình bị giết ⇒ khoá chết, tab sau dọn
  const holder = spawn(process.execPath, [SELF, 'run', '--name', 'dead', '--repo', repo, '--', process.execPath, '-e', 'setTimeout(()=>{},60000)'], { env: { ...process.env, ...env }, stdio: 'ignore' });
  await sleep(1200);
  const busy = A('acquire', '--name', 'dead', '--owner', 'tabB');
  holder.kill('SIGKILL');
  spawnSync(process.platform === 'win32' ? 'taskkill' : 'kill', process.platform === 'win32' ? ['/PID', String(holder.pid), '/F', '/T'] : ['-9', String(holder.pid)], { stdio: 'ignore' });
  await sleep(800);
  const after = A('acquire', '--name', 'dead', '--owner', 'tabB');
  check('KHOÁ CHẾT: đang chạy ⇒ BẬN; giết tiến trình giữ ⇒ tab sau nhận khoá và báo đã dọn', busy.status === 3 && after.status === 0 && after.stderr.includes('đã dọn khoá chết'), `${busy.status}/${after.status} ${after.stderr}`);
  A('release', '--name', 'dead', '--owner', 'tabB', '--force');

  r = run(env, ['acquire', '--name', 'x', '--repo', repo]);
  check('thiếu --owner ⇒ 2', r.status === 2, String(r.status));
  r = run(env, ['status', '--repo', repo]);
  check('status không khoá ⇒ 0', r.status === 0 && r.stdout.includes('không có khoá'), r.stdout);

  fs.rmSync(tmp, { recursive: true, force: true });
  console.log(bad === 0 ? 'SELFTEST: mọi ca đúng kỳ vọng' : `SELFTEST: ${bad} ca SAI`);
  return bad;
}

if (process.argv[1] && pathToFileURL(path.resolve(process.argv[1])).href === import.meta.url) {
  if (process.argv.includes('--selftest')) process.exit(await selftest() === 0 ? 0 : 1);
  process.exit(await main(process.argv.slice(2)));
}
