// scripts/e2e/setup.mjs — tạo / xoá CSDL thử `HMS.E2E` và bật / tắt API PMS nối vào nó. Không bao giờ đụng CSDL khác (tên cố định ở rules.mjs).
import fs from 'node:fs';
import net from 'node:net';
import os from 'node:os';
import path from 'node:path';
import { spawn, spawnSync } from 'node:child_process';
import { E2E_DB, maskSecret, prepareScript, toE2eConnection } from './rules.mjs';

/** Cổng của API thử, khác cổng 5701 của API dev để hai bên chạy cùng lúc. */
export const API_PORT = 5711;

/** Cổng giữ chỗ: lượt kiểm đang chạy nghe ở đây để lượt khác biết mà dừng. Không ai gửi gì vào cổng này. */
export const LOCK_PORT = 5712;

const MAIN = 'ConnectionStrings__OperationalConnection';

/** Đọc MỌI chuỗi kết nối của máy dev trong `BE/App.Api.PMS/.env` và đổi sang CSDL thử. Mật khẩu chỉ nằm trong bộ nhớ và biến môi trường của tiến trình con. */
function readConnections(app) {
  const env = fs.readFileSync(path.join(app, 'BE/App.Api.PMS/.env'), 'utf8').split(/\r?\n/).map((l) => /^((?:ConnectionStrings__\w+)|(?:DataSources__\w+__Connection))=(.+)$/.exec(l)).filter(Boolean);
  const all = Object.fromEntries(env.map(([, key, value]) => [key, toE2eConnection(value)]));
  if (!all[MAIN]) throw new Error(`BE/App.Api.PMS/.env chưa có ${MAIN}.`);
  return all;
}
const readTarget = (app) => readConnections(app)[MAIN];

function sqlcmd(target, db, args) {
  const auth = target.user ? ['-U', target.user] : ['-E'];
  const r = spawnSync('sqlcmd', ['-S', target.server, '-d', db, ...auth, '-C', '-b', '-I', '-f', '65001', ...args], {
    env: { ...process.env, SQLCMDPASSWORD: target.password }, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], timeout: 300000,
  });
  if (r.status !== 0) throw new Error(maskSecret(`${r.stdout ?? ''}${r.stderr ?? ''}${r.error ?? ''}`.trim().slice(-1500), target.password));
  return r.stdout;
}

const dbExists = (target) => /\b1\b/.test(sqlcmd(target, 'master', ['-h', '-1', '-W', '-Q', `SET NOCOUNT ON; SELECT COUNT(*) FROM sys.databases WHERE name = N'${E2E_DB}'`]));

/** Xoá CSDL thử nếu có. */
export function dropDb(app) {
  const target = readTarget(app);
  if (!dbExists(target)) return false;
  sqlcmd(target, 'master', ['-Q', `ALTER DATABASE [${E2E_DB}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [${E2E_DB}];`]);
  return true;
}

/** Tạo mới CSDL thử theo đúng trình tự cài mới của `install-order.json` (nên lần chạy này cũng là lần kiểm trình tự cài đặt). */
export function createDb(app, core, log) {
  const target = readTarget(app);
  if (dropDb(app)) log(`đã xoá ${E2E_DB} của lần chạy trước`);
  sqlcmd(target, 'master', ['-Q', `CREATE DATABASE [${E2E_DB}] COLLATE Vietnamese_100_CI_AS; ALTER DATABASE [${E2E_DB}] SET RECOVERY SIMPLE;`]);
  const order = JSON.parse(fs.readFileSync(path.join(app, 'scripts/sql/install-order.json'), 'utf8')).freshInstall;
  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'pms-e2e-'));
  try {
    order.forEach((rel, i) => {
      const src = rel.startsWith('0.Core/') ? path.join(core, rel.slice('0.Core/'.length)) : path.join(app, rel);
      const file = path.join(tmp, `${String(i + 1).padStart(2, '0')}.sql`);
      fs.writeFileSync(file, prepareScript(fs.readFileSync(src, 'utf8')));
      const out = sqlcmd(target, E2E_DB, ['-i', file]);
      if (i === order.length - 1 && !out.includes('ĐỦ')) throw new Error(`Cài xong nhưng còn thiếu script:\n${out.slice(-1500)}`);
      log(`${i + 1}/${order.length} ${path.basename(rel)}`);
    });
  } finally {
    fs.rmSync(tmp, { recursive: true, force: true });
  }
}

/** Đọc CSDL thử: mỗi dòng một chuỗi. Chỉ để đối chiếu, không ghi. */
export const readRows = (app, sql) => sqlcmd(readTarget(app), E2E_DB, ['-h', '-1', '-W', '-Q', `SET NOCOUNT ON; ${sql}`]).split(/\r?\n/).map((x) => x.trim()).filter(Boolean);

/** Một kết nối khác giữ khoá `lockSql` trong `seconds` giây rồi nhả (rollback). Trả về khi khoá ĐÃ được giữ; `done` xong khi kết nối đóng. */
export async function holdLock(app, lockSql, seconds) {
  const target = readTarget(app);
  const mark = `e2e-giu-khoa-${process.pid}-${Date.now()}`;
  const auth = target.user ? ['-U', target.user] : ['-E'];
  let released = false;
  // Nhãn đặt SAU câu khoá: thấy nhãn trong sys.dm_exec_requests nghĩa là khoá đã nằm trong tay kết nối này.
  const sql = `SET NOCOUNT ON; SET XACT_ABORT ON; BEGIN TRAN; ${lockSql} DECLARE @m varbinary(128) = CAST(N'${mark}' AS varbinary(128)); SET CONTEXT_INFO @m; WAITFOR DELAY '00:00:${String(seconds).padStart(2, '0')}'; ROLLBACK;`;
  const child = spawn('sqlcmd', ['-S', target.server, '-d', E2E_DB, ...auth, '-C', '-b', '-I', '-Q', sql], { env: { ...process.env, SQLCMDPASSWORD: target.password }, windowsHide: true, stdio: 'ignore' });
  const done = new Promise((resolve, reject) => child.once('exit', (code) => { released = true; if (code === 0) resolve(); else reject(new Error(`Kết nối giữ khoá dừng với mã ${code}`)); }));
  done.catch(() => {});
  for (let i = 0; i < 20; i++) {
    if (released) await done;
    if (readRows(app, `SELECT COUNT(*) FROM sys.dm_exec_requests WHERE CAST(context_info AS nvarchar(64)) LIKE N'${mark}%' AND command = 'WAITFOR'`)[0] === '1') return { done };
    await new Promise((r) => setTimeout(r, 50));
  }
  child.kill();
  throw new Error('Không giữ được khoá để thử hai người cùng lúc.');
}

const portOpen = (port) => new Promise((resolve) => {
  const s = net.connect(port, '127.0.0.1');
  s.once('connect', () => { s.destroy(); resolve(true); });
  s.once('error', () => resolve(false));
});

/** Cổng của API thử phải trống: đang bận nghĩa là một lượt kiểm khác còn chạy. */
async function assertPortFree(port = API_PORT) {
  if (await portOpen(port)) throw new Error(`Cổng ${port} đang bận: một lượt kiểm khác còn chạy, hoặc lượt trước chưa tắt hẳn.`);
}

/**
 * Giành `HMS.E2E` cho lượt này; phải gọi TRƯỚC mọi thao tác với CSDL thử, kể cả bước dọn. CSDL thử là một cho cả máy, nên lượt đến sau phải dừng.
 * Giữ bằng một cổng nghe vì chỉ một tiến trình mở được, và hệ điều hành tự nhả khi tiến trình dừng, kể cả bị tắt ngang.
 * API của lượt bị tắt ngang có thể vẫn nối vào CSDL ⇒ cổng API bận cũng dừng. Trả về hàm nhả chỗ.
 */
export async function claimRun({ lockPort = LOCK_PORT, apiPort = API_PORT } = {}) {
  const holder = net.createServer((s) => s.destroy());
  await new Promise((resolve, reject) => {
    holder.once('error', (e) => reject(e.code === 'EADDRINUSE' ? new Error(`Một lượt kiểm khác đang chạy (cổng giữ chỗ ${lockPort} đang bận). Chờ lượt đó xong rồi chạy lại.`) : e));
    holder.listen(lockPort, '127.0.0.1', resolve);
  });
  holder.unref();
  const release = () => new Promise((resolve) => holder.close(resolve));
  try { await assertPortFree(apiPort); } catch (e) { await release(); throw e; }
  return release;
}

/** Bật API (bản dựng ở `dll`) nối vào CSDL thử. Cổng 5701 đang bận ⇒ dừng, không tắt tiến trình của ai. Trả về tiến trình con. */
export async function startApi(app, dll, logFile) {
  await assertPortFree();
  const connections = Object.fromEntries(Object.entries(readConnections(app)).map(([key, c]) => [key, c.connection]));
  const out = fs.openSync(logFile, 'w');
  const child = spawn('dotnet', [dll], {
    cwd: path.join(app, 'BE/App.Api.PMS'), windowsHide: true, stdio: ['ignore', out, out],
    env: { ...process.env, ASPNETCORE_URLS: `https://localhost:${API_PORT}`, ...connections, LogStorage__Root: path.join(path.dirname(logFile), 'logs'), Pms__SchemaCheck__Mode: 'Block' },
  });
  for (let i = 0; i < 180; i++) {
    if (child.exitCode !== null) throw new Error(`API dừng ngay lúc khởi động (mã ${child.exitCode}), xem ${logFile}`);
    if (await portOpen(API_PORT)) return child;
    await new Promise((r) => setTimeout(r, 1000));
  }
  child.kill();
  throw new Error(`API không mở cổng ${API_PORT} sau 180 giây, xem ${logFile}`);
}

/** Chờ API chép đơn vị, người dùng và quyền từ SSO vào CSDL thử (đăng nhập trước lúc này thì bị báo không có quyền). */
export async function waitForSync(app) {
  const target = readTarget(app);
  for (let i = 0; i < 60; i++) {
    const n = Number(sqlcmd(target, E2E_DB, ['-h', '-1', '-W', '-Q', 'SET NOCOUNT ON; SELECT CASE WHEN EXISTS (SELECT 1 FROM adm.Department) AND EXISTS (SELECT 1 FROM adm.RoleDetail) AND EXISTS (SELECT 1 FROM adm.UserRole) THEN 1 ELSE 0 END']).trim());
    if (n === 1) return;
    await new Promise((r) => setTimeout(r, 2000));
  }
  throw new Error('Quá 2 phút mà API chưa đồng bộ xong người dùng và quyền từ SSO.');
}
