#!/usr/bin/env node
// scripts/ui-ops/ui-ops.mjs — NGHIỆM THU HOẠT ĐỘNG giao diện: bấm nút THẬT của hộp Thêm / Sửa trên màn thật (ng serve đang chạy) và soi thân lệnh gửi đi + trạng thái hộp sau mỗi nút.
// Bổ sung cho ui-snap (ảnh tĩnh + thăm dò form): ui-snap KHÔNG bấm Lưu; bộ này bấm «Lưu» · «Lưu & đóng» · «Lưu và thêm mới» với mọi lệnh ghi bị CHỐT CHẶN ở trình duyệt.
//
// AN TOÀN (fail-closed — luật ở guard-policy.mjs, có test): MỌI lệnh ghi của trang (bất kỳ địa chỉ nào) chỉ có ba số phận — trả thành công GIẢ ngay trong trình duyệt (khoá nằm trong `allowWrites` của kịch bản ĐANG CHẠY),
// đi tiếp nếu là POST đăng nhập / làm mới phiên / mở phiên SSO hoặc POST đọc `App/CategoryData` (danh mục khởi động), hoặc bị hủy. Không gì khác tới máy chủ.
// TIỀN KIỂM qua XHR chéo nguồn gốc như FE gửi: 1 POST thử phải được trả giả, 3 lệnh thử (API phần mềm ngoài danh sách · API khác · đường che bằng «%») phải bị hủy — sai ⇒ DỪNG, không bấm gì.
// Chỉ nhận địa chỉ localhost. Dữ liệu giả (nếu kịch bản dùng) chỉ thay phản hồi ĐỌC; phản hồi ghi giả là phong bì thường (KHÔNG mã hoá), khác phản hồi thật.
// Lệnh ghi bị hủy ngoài ý muốn ⇒ run ĐỎ kèm đường dẫn. Ngoại lệ có tên: nhiễu của phần mềm diệt virus (Kaspersky web protection tự POST tới `*.kaspersky-labs.com`) — vẫn bị hủy nhưng chỉ đếm ở report (`ignored`).
// KHÔNG gửi OTP từ phía bộ kiểm; nhưng đăng nhập bằng mật khẩu ĐÚNG khi máy chủ SSO bật OTP thật thì máy chủ có thể tự gửi OTP — dùng máy chủ SSO dev có OTP giả (xem /stack).
// Giới hạn: Service Worker không đi qua chốt; lệnh GET làm đổi dữ liệu (API thiết kế sai) vẫn đi qua. WebSocket không đi qua Fetch nên bộ kiểm chỉ chấp nhận hub `/hubs/sync` (client chỉ nghe) và soi mọi khung GỬI LÊN —
// socket khác, hoặc khung ngoài bắt tay / ping / đóng ⇒ run ĐỎ.
//
// Dùng (từ thư mục hms-pms, ng serve đang chạy ở cổng 4900, có .local/ui-snap.cred):
//   node scripts/ui-ops/ui-ops.mjs                       # mọi kịch bản
//   node scripts/ui-ops/ui-ops.mjs --scenario product    # một hoặc nhiều (phẩy): product · room
//   node scripts/ui-ops/ui-ops.mjs --list
// Cờ (giá trị cách bằng DẤU CÁCH, không dùng --cờ=giá-trị; cờ lạ ⇒ lỗi): --base https://localhost:4900 · --prefix /manage/QUAN_TRI-2038 (mã nơi làm việc trong đường dẫn) ·
//   --out <thư mục trong .local/> (mặc định .local/ui-ops/<YYYYMMDD-HHmm>) · --width 1366 · --height 1000 · --cred-file <tệp trong .local/>
// Ra: nhật ký ĐẠT / LỖI từng bước, ảnh .jpg và report.json (đã che JWT / token / mật khẩu) trong thư mục --out. Mã thoát: 0 mọi bước đạt · 1 có bước LỖI, chốt không hoạt động, lệnh ghi bị hủy ngoài ý muốn,
//   lỗi Console, WebSocket lạ, hoặc không chạy được bước nào · 2 sai đối số.
// Cần chế độ dev của Angular (window.ng) để đặt giá trị form; ô chọn được đặt bằng mã, KHÔNG bấm chuột chọn từng mục (việc đó đã có ở ui-snap --probe-form).
// Viết kịch bản mới: thêm scenarios/<tên>.mjs xuất `{ name, entry, allowWrites, readMock?, run(ctx) }` (xem product.mjs), đăng ký tên ở SCENARIOS (cli.mjs).
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { connectPage, launchBrowser } from './browser.mjs';
import { CliError, parseCli, SCENARIOS } from './cli.mjs';
import { installGuard, probeGuard } from './guard.mjs';
import { makeHelpers } from './helpers.mjs';
import { redact } from './redact.mjs';
import { makeGo, readCredFile } from './session.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const app = path.resolve(here, '..', '..');

let opts;
try {
  opts = parseCli(process.argv.slice(2), { app, now: new Date(), env: process.env });
} catch (e) {
  if (!(e instanceof CliError)) throw e;
  console.error(e.message);
  process.exit(2);
}
if (opts.help || opts.list) { console.log(opts.list ? SCENARIOS.join('\n') : 'Xem phần đầu tệp scripts/ui-ops/ui-ops.mjs.'); process.exit(0); }

const { base, prefix, out, width, height, wanted, credFile } = opts;
const cred = readCredFile(credFile);
const secrets = [cred.password];
const safe = (s) => redact(s, secrets);

const scenarios = [];
for (const n of wanted) scenarios.push((await import(pathToFileURL(path.join(here, 'scenarios', `${n}.mjs`)).href)).default);

const report = { startedAt: new Date().toISOString(), base, prefix, guardProbe: null, scenarios: [], blocked: [], ignored: { count: 0, sample: [] }, mockedReads: [], sockets: [], consoleErrors: [], exitCode: null };
let current = null;
const check = (name, ok, detail = '') => {
  const d = safe(detail);
  current.checks.push({ name, ok: !!ok, detail: d });
  console.log(`${ok ? 'ĐẠT ' : 'LỖI '} ${name}${d ? ' — ' + d : ''}`.slice(0, 600));
};
const log = (msg) => console.log(`\n=== ${msg} ===`);
/** Gom danh sách chuỗi cho gọn: che bí mật, thay GUID bằng `<guid>`, bỏ trùng, giữ tối đa `max` dòng. */
const uniq = (list, max = 20) => [...new Set(list.map((x) => safe(x).replace(/[0-9A-F]{8}-[0-9A-F-]{27}/gi, '<guid>')))].slice(0, max);

/** Dọn trình duyệt chắc chắn: thoát bình thường, Ctrl+C, SIGTERM, lỗi chưa bắt, hết thời hạn tổng — mỗi đường đều tắt đúng trình duyệt của lần chạy này và xoá hồ sơ tạm. */
const browser = await launchBrowser();
process.on('exit', () => browser.killNow());
for (const sig of ['SIGINT', 'SIGTERM']) process.on(sig, () => { console.error(`\nNhận ${sig} — dọn trình duyệt rồi thoát.`); browser.killNow(); process.exit(130); });
process.on('uncaughtException', (e) => { console.error(`Lỗi chưa bắt: ${safe(e?.stack ?? e)}`); browser.killNow(); process.exit(1); });
process.on('unhandledRejection', (e) => { console.error(`Lời hứa lỗi chưa bắt: ${safe(e?.stack ?? e)}`); browser.killNow(); process.exit(1); });
setTimeout(() => { console.error('Quá thời hạn tổng 10 phút — dừng.'); browser.killNow(); process.exit(1); }, 10 * 60 * 1000).unref();

let exitCode = 0;
let guardState = null;   // để nhánh lỗi in được các lệnh đã bị hủy (đăng nhập hỏng thường do một lệnh cần thiết bị hủy nhầm)
try {
  const c = await connectPage(browser.wsUrl, width, height);
  // Chặn tự tải lại của Vite HMR để trang đứng yên khi kiểm.
  await c.send('Page.addScriptToEvaluateOnNewDocument', { source: "(()=>{const N=window.WebSocket; const W=function(u,p){ if(String(p||'').includes('vite')) return {addEventListener(){},removeEventListener(){},send(){},close(){},readyState:0}; return new N(u,p); }; W.CONNECTING=0; W.OPEN=1; W.CLOSING=2; W.CLOSED=3; W.prototype=N.prototype; window.WebSocket=W;})()" });
  let active = null;
  const allow = new Set();   // khoá ghi được trả giả của kịch bản ĐANG CHẠY (chốt đọc tập này mỗi yêu cầu)
  const state = await installGuard(c, { allowWrites: allow, origin: new URL(base).origin, readMock: (key, url) => active?.readMock?.(key, url) ?? null });
  guardState = state;
  const go = makeGo(c, base, cred);
  const route = (p) => prefix + p;

  const [entryPath, entrySel] = scenarios[0].entry;
  await go(route(entryPath), entrySel, 1500);
  const probe = await probeGuard(c, state, allow);
  report.guardProbe = probe;
  console.log(`Chốt chặn ghi: ${probe.ok ? 'ĐẠT (XHR chéo nguồn: POST thử được trả giả; 3 lệnh thử bị hủy)' : 'KHÔNG HOẠT ĐỘNG — dừng, chưa bấm gì: ' + probe.problems.join(' | ')}`);
  if (!probe.ok) { exitCode = 1; throw new Error('chốt chặn ghi không hoạt động'); }
  if (!(await c.ev(`typeof window.ng?.getComponent === 'function'`))) throw new Error('Không có window.ng — cần ứng dụng chạy chế độ dev (ng serve).');
  const consoleBefore = c.errors.length;

  for (const s of scenarios) {
    active = s;
    allow.clear();
    for (const k of s.allowWrites) allow.add(k);
    current = { name: s.name, checks: [] };
    report.scenarios.push(current);
    const h = makeHelpers(c, out);
    const blockedBefore = state.blocked.length;
    try {
      await s.run({ c, h, go, route, check, log, state, out });
    } catch (e) {
      check(`Kịch bản «${s.name}» chạy hết không lỗi`, false, e.message);
    }
    try { await h.closeAll(); } catch { /* trang đã đổi */ }
    const blockedNow = state.blocked.slice(blockedBefore);
    check(`Kịch bản «${s.name}»: không có lệnh ghi nào bị hủy ngoài ý muốn`, blockedNow.length === 0, JSON.stringify(uniq(blockedNow, 8)));
    check(`Kịch bản «${s.name}»: có chạy ít nhất một bước kiểm`, current.checks.length > 1);
  }
  allow.clear();
  current = { name: 'toàn bộ lần chạy', checks: [] };
  report.scenarios.push(current);
  const errs = c.errors.slice(consoleBefore).map(safe);
  check('Không có lỗi Console / ngoại lệ trong trang', errs.length === 0, JSON.stringify(errs.slice(0, 5)));
  check('Trang chỉ mở WebSocket đã biết (hub /hubs/sync — client chỉ nghe; chốt Fetch không canh được WebSocket)', state.unknownSockets.length === 0, JSON.stringify(uniq(state.unknownSockets, 5)));
  check('Không khung nào GỬI LÊN WebSocket ngoài bắt tay / ping / đóng (không gọi hàm của hub)', state.socketSends.length === 0, JSON.stringify(uniq(state.socketSends, 5)));
  report.blocked = uniq(state.blocked);
  report.ignored = { count: state.ignored.length, sample: uniq(state.ignored, 10) };
  report.mockedReads = [...state.mockedReads];
  report.sockets = uniq(state.sockets, 5);
  report.consoleErrors = errs.slice(0, 20);
  const all = report.scenarios.flatMap((s) => s.checks);
  const bad = all.filter((x) => !x.ok);
  console.log(`\nLệnh ghi bị hủy (ngoài danh sách cho phép): ${JSON.stringify(report.blocked)}`);
  console.log(`Nhiễu đã biết của phần mềm diệt virus, bị hủy (không làm run đỏ): ${report.ignored.count} lệnh, mẫu ${JSON.stringify(report.ignored.sample)}`);
  console.log(`Phản hồi đọc đã thay bằng dữ liệu giả: ${JSON.stringify(report.mockedReads)}`);
  console.log(`\nTỔNG: ${all.length - bad.length}/${all.length} đạt${bad.length ? ' | LỖI: ' + bad.map((x) => x.name).join(' || ') : ''}`);
  if (bad.length || all.length === 0) exitCode = 1;
} catch (e) {
  console.log(`DỪNG VÌ LỖI: ${safe(e.message)}`);
  if (guardState) {
    report.blocked = uniq(guardState.blocked);
    console.log(`Lệnh ghi đã bị hủy trước khi dừng: ${JSON.stringify(report.blocked)}`);
  }
  if (exitCode === 0) exitCode = 1;
} finally {
  // Trình duyệt TẮT TRƯỚC khi ghi report: ghi report lỗi (đầy đĩa, quyền) cũng không để trình duyệt chạy mồ côi.
  try { await browser.close(); } catch { browser.killNow(); }
}
try {
  report.exitCode = exitCode;
  fs.mkdirSync(out, { recursive: true });
  fs.writeFileSync(path.join(out, 'report.json'), JSON.stringify(report, null, 2));
} catch (e) {
  console.error(`Không ghi được report.json: ${safe(e.message)}`);
  if (exitCode === 0) exitCode = 1;
}
process.exit(exitCode);
