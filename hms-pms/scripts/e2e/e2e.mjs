#!/usr/bin/env node
// scripts/e2e/e2e.mjs — KIỂM LUỒNG CHÍNH đầu-cuối (A-237 mục 15): cài một CSDL trống tên `HMS.E2E`, chạy API thật trên đó, đi hết hai ngày của một khách sạn mới, so từng con số.
// GHI THẬT, nhưng chỉ vào `HMS.E2E`: tên CSDL cố định trong mã, máy chủ SQL phải là máy này, API do chính bộ kiểm bật ở cổng riêng 5711 (đang bận thì dừng), và khách sạn đọc được phải là khách sạn thử — sai một điều là không ghi gì.
//
// Cần: SQL Server và SSO dev đang chạy, giao diện `ng serve` ở cổng 4900, tệp .local/ui-snap.cred, bản dựng API. KHÔNG cần tắt API dev: trình duyệt của bộ kiểm tự chuyển cổng 5701 sang 5711.
//   dotnet publish BE/App.Api.PMS -c Debug -o .local/run-e2e
//   node scripts/e2e/e2e.mjs --dll .local/run-e2e/App.Api.PMS.dll
// Cờ: --dll <tệp> (bắt buộc) · --base https://localhost:4900 · --fe-port 4910 (máy chủ giao diện chạy https ở cổng khác, địa chỉ trang giữ nguyên) · --prefix /manage/QUAN_TRI-2038 · --core <thư mục lõi> (mặc định ../../0.Core) · --story channel (kênh bán Hotel Link với máy chủ giả lập trên máy này, thay cho luồng chính) · --keep (giữ CSDL thử lại để xem; lần chạy sau tự xoá)
// Ra: từng dòng ĐẠT / LỖI, ảnh và report.json ở .local/e2e/<giờ chạy>. Mã thoát 0 = mọi bước đạt, 1 = có lỗi, 2 = chưa chạy gì (sai đối số, hoặc một lượt kiểm khác đang chạy: mỗi lúc chỉ một lượt vì dùng chung `HMS.E2E`).
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';
import { openClient } from './client.mjs';
import { isE2eHotels } from './rules.mjs';
import { API_PORT, claimRun, createDb, dropDb, holdLock, readRows, startApi, waitForSync } from './setup.mjs';
import { runStory } from './story.mjs';
import { runChannelStory } from './channel-story.mjs';
import { createSim } from '../hotellink-sim/server.mjs';

const app = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
let opts;
try {
  opts = parseArgs({ options: { dll: { type: 'string' }, base: { type: 'string', default: 'https://localhost:4900' }, 'fe-port': { type: 'string' }, prefix: { type: 'string', default: '/manage/QUAN_TRI-2038' }, core: { type: 'string', default: path.resolve(app, '../../0.Core') }, keep: { type: 'boolean', default: false }, story: { type: 'string', default: 'main' } } }).values;
  if (!['main', 'channel'].includes(opts.story)) throw new Error('--story là main hoặc channel.');
  if (!opts.dll || !fs.existsSync(opts.dll)) throw new Error('Thiếu --dll <đường dẫn App.Api.PMS.dll> hoặc tệp không có.');
  await claimRun();   // chưa giành được thì dừng ở đây: từ dưới trở đi, kể cả bước dọn, lượt này được xoá HMS.E2E
} catch (e) { console.error(e.message); process.exit(2); }

const out = path.join(app, '.local/e2e', new Date().toLocaleString('sv-SE').replace(/[-:]/g, '').replace(' ', '-'));
fs.mkdirSync(out, { recursive: true });
const started = Date.now();
const results = [];
let current = 'chuẩn bị';
const log = (text) => console.log(`      ${text}`);
const scenario = (name) => { current = name; console.log(`\n${name}`); };
const check = (name, ok, detail = '') => { results.push({ scenario: current, name, ok: !!ok, detail: ok ? '' : detail }); console.log(`${ok ? 'ĐẠT ' : 'LỖI '}  ${name}${ok || !detail ? '' : ` — ${detail}`}`); };

/** Mọi tệp log API của lượt chạy này: màn hình của tiến trình và thư mục log. */
const serverLogs = () => [path.join(out, 'api.log'), ...(fs.existsSync(path.join(out, 'logs')) ? fs.readdirSync(path.join(out, 'logs'), { recursive: true }).map((f) => path.join(out, 'logs', f)) : [])]
  .filter((f) => fs.statSync(f).isFile()).map((f) => fs.readFileSync(f, 'utf8')).join('\n');

let api, client, sim;
try {
  scenario('Cài CSDL trống HMS.E2E');
  createDb(app, path.resolve(opts.core), log);
  check('chạy sạch mọi bước cài mới của install-order.json', true);
  if (opts.story === 'channel') {
    // Tài khoản giả của bản giả lập; biến môi trường thắng .env nên API thử không bao giờ gọi Hotel Link thật.
    sim = createSim({ port: 5792, gapSeconds: 1 });
    await sim.listen();
    Object.assign(process.env, { Pms__HotelLink__BaseUrl: 'http://127.0.0.1:5792/v2/external/', Pms__HotelLink__UserName: sim.cfg.user, Pms__HotelLink__Password: sim.cfg.password, Pms__HotelLink__CallGapSeconds: '1', Pms__HotelLink__PublicBaseUrl: `https://localhost:${API_PORT}` });
  }
  api = await startApi(app, path.resolve(opts.dll), path.join(out, 'api.log'));
  check('API khởi động trên CSDL vừa cài (chế độ chặn khi thiếu script)', true);
  await waitForSync(app);
  check('đồng bộ người dùng và quyền từ SSO', true);
  client = await openClient({ app, base: opts.base, prefix: opts.prefix, out, fePort: opts['fe-port'] });
  const hotels = await client.call('GET', 'Hotel/SearchPaged?PageIndex=1&PageSize=50');
  if (hotels?.status !== true || !isE2eHotels(hotels.data?.items ?? hotels.data)) throw new Error(`API không nối vào CSDL thử, hoặc không đọc được danh sách khách sạn (${hotels?.message ?? ''}) — không ghi gì.`);
  const db = { hold: (sql, seconds) => holdLock(app, sql, seconds), rows: (sql) => readRows(app, sql) };
  const tools = { api: client.call, check, screen: client.screen, look: client.look, click: client.click, press: client.press, hover: client.hover, scenario, db };
  await (sim ? runChannelStory({ ...tools, sim: { port: sim.cfg.port, hotelId: sim.cfg.hotelId, key: sim.cfg.key }, serverLogs }) : runStory(tools));
} catch (e) {
  check('chạy hết câu chuyện', false, String(e?.message ?? e));
} finally {
  await client?.close().catch(() => {});
  api?.kill();
  await sim?.close();
  if (!opts.keep) { try { await new Promise((r) => setTimeout(r, 1500)); dropDb(app); } catch (e) { check('dọn CSDL thử', false, e.message); } }
}
const failed = results.filter((r) => !r.ok).length;
fs.writeFileSync(path.join(out, 'report.json'), JSON.stringify({ seconds: Math.round((Date.now() - started) / 1000), failed, results }, null, 1));
console.log(`\n${results.length - failed} đạt, ${failed} lỗi, ${Math.round((Date.now() - started) / 1000)} giây. Ảnh và kết quả: ${out}`);
process.exit(failed ? 1 : 0);
