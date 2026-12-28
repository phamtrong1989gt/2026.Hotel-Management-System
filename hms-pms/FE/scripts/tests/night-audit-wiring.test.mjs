// =============================================================================
// night-audit-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module «Ngày hệ thống» (MOD-11 · F-11-01): NỐI DÂY route ↔ trang (M1 ngay trên trang) ↔ service ↔ hàm thuần ↔ i18n.
//   Vì sao đọc chuỗi: rẻ nhất để bắt «quên nối» (route đổi, trang không đọc ngày, không gọi hàm trạng thái, thiếu khoá dịch). Giới hạn nói thẳng: KHÔNG dựng component / gọi BE; hình trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `NIGHT_AUDIT_DIR` (thư mục module) và `NIGHT_AUDIT_ROUTES` (main.routes.ts) trỏ tới bản sao.
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/night-audit-wiring.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import ts from 'typescript';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.NIGHT_AUDIT_DIR || join(APP, 'features', 'main', 'night-audit');
const ROUTES_FILE = process.env.NIGHT_AUDIT_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));

const service = read('night-audit.service.ts');
const page = read('night-audit.component.ts');
const pageHtml = read('night-audit.component.html');
const util = read('night-audit.util.ts');
const routes = code(readFileSync(ROUTES_FILE, 'utf8'));

const walk = (dir) => readdirSync(dir).flatMap((f) => (statSync(join(dir, f)).isDirectory() ? walk(join(dir, f)) : [join(dir, f)]));
const moduleCode = walk(DIR).filter((f) => /\.(ts|html)$/.test(f)).map((f) => code(readFileSync(f, 'utf8'))).join('\n');
const { mod: utilMod, cleanup } = await loadTs(join(DIR, 'night-audit.util.ts'));
after(cleanup);
globalThis.failClosedRoleKeys = utilMod.failClosedRoleKeys;   // thân initGetRoleKey gọi hàm thuần thật của module
const flat = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['night-audit'];

/**
 * Hàm làm gì: lấy THÂN THẬT của một phương thức trong mã component rồi dựng thành hàm chạy được với `this` giả (`super.x()` → `this.__super()`), để thử HÀNH VI mà không dựng Angular.
 * Tham số: `text` mã đã bỏ chú thích; `signature` regex của dòng khai phương thức. Trả về: hàm. Ném: khi không thấy phương thức (test đỏ). Tác dụng phụ: không.
 */
function method(text, signature) {
  const found = new RegExp(`${signature} \\{\\r?\\n([\\s\\S]*?)\\r?\\n  \\}`).exec(text);
  assert.ok(found, `không thấy phương thức /${signature}/`);
  const body = found[1].replace(/super\.\w+\(\);/g, 'this.__super();');
  const js = ts.transpileModule(`function run() {\n${body}\n}`, { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  return new Function(`${js}\nreturn run;`)();
}

test('quyền fail-closed (RD-75): controller đã khai mà thiếu RoleAction ⇒ khoá giả cho Index · Detail · CloseDay · ReopenDay; có quyền thì giữ nguyên; chưa khai controller thì không đụng', () => {
  const guard = method(page, 'override initGetRoleKey\\(\\)');
  const run = (roleControllers, roleKey) => {
    const self = { moduleName: 'NightAudit', categoryData: { roleControllers }, roleKey: {}, __super() { this.roleKey = { ...roleKey }; } };
    guard.call(self);
    return self.roleKey;
  };
  assert.deepEqual(run([{ id: 'NightAudit' }], {}), { Index: '__no-role-Index__', Detail: '__no-role-Detail__', CloseDay: '__no-role-CloseDay__', ReopenDay: '__no-role-ReopenDay__', SetDate: '__no-role-SetDate__', ScanIndex: '__no-role-ScanIndex__', ScanRun: '__no-role-ScanRun__', ScanExport: '__no-role-ScanExport__' });
  assert.equal(run([{ id: 'NightAudit' }], { Index: 'hash-index' }).Index, 'hash-index');
  assert.deepEqual(run([{ id: 'Zone' }], {}), {});
});

test('trang CHỈ đọc ngày khi có quyền Index, và kiểm SAU khi lớp nền nạp quyền', () => {
  const init = method(page, 'override ngOnInit\\(\\)');
  for (const allowed of [true, false]) {
    const calls = [];
    init.call({
      __super() { calls.push('super'); },
      get canViewDate() { calls.push('canViewDate'); return allowed; },
      restore() { calls.push('restore'); },
      reload() { calls.push('reload'); },
    });
    assert.deepEqual(calls, allowed ? ['super', 'canViewDate', 'restore', 'reload'] : ['super', 'canViewDate']);
  }
  assert.match(page, /get canViewDate\(\): boolean \{ return this\.hasRole\(this\.roleKey\.Index\); \}/);
});

test('route `night-audit` nạp đúng trang; trang hiện ngày NGAY TRÊN TRANG (không còn hộp tự bật che nút)', () => {
  assert.match(routes, /path: 'night-audit',\s*loadComponent: \(\) => import\('\.\/night-audit\/night-audit\.component'\)\.then\(c => c\.NightAuditComponent\)/);
  assert.match(page, /override moduleName = 'NightAudit';/);
  assert.doesNotMatch(page + pageHtml, /openEditDialog|NightAuditDetailComponent|MatDialog/);
});

test('lối vào theo quyền: đúng bốn màn con đúng quyền; «Đóng ngày» theo CloseDay và ẩn khi khách sạn chưa có ngày', () => {
  assert.deepEqual([...page.matchAll(/\{ screen: '([a-z-]+)', role: '(\w+)'/g)].map((m) => `${m[1]}:${m[2]}`), ['log:Index', 'reopen:ReopenDay', 'set-date:SetDate', 'scan:ScanIndex']);
  assert.match(page, /get links\(\): NightAuditLink\[\] \{ return LINKS\.filter\(\(link\) => this\.hasRole\(this\.roleKey\[link\.role\]\)\); \}/);
  assert.match(page, /get canCloseDay\(\): boolean \{ return this\.hasRole\(this\.roleKey\.CloseDay\) && this\.loadState !== 'empty'; \}/);
  assert.match(pageHtml, /@if \(canCloseDay\) \{\s*<g-button[^>]*\(click\)="go\('close'\)">\{\{ closeLabel \}\}/);
  assert.match(pageHtml, /@for \(link of links; track link\.screen\)[\s\S]*?\(click\)="go\(link\.screen\)"/);
});

test('service đọc GET /api/main/NightAudit/CurrentDate qua pipe đọc; lệnh ghi CHỈ là CloseDay / ReopenDay (đợt 2); không gửi HotelId', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/NightAudit'/);
  assert.match(service, /applyDefaultPipe\(this\.http\.get<.+>\(this\.url \+ '\/CurrentDate'\)\)/);
  assert.deepEqual([...service.matchAll(/http\.(post|put|delete|patch)<.+?>\(this\.url \+ '\/(\w+)'/g)].map((m) => `${m[1]} ${m[2]}`), ['post CloseDay', 'post ReopenDay', 'post SetDate', 'post Scan', 'post ScanDay']);
  assert.doesNotMatch(service, /hotelId/i);
});

test('M1 trên trang: đủ bốn trạng thái, nối đúng hàm thuần, «Tải lại» ở đầu trang, đã có ngày thì không quay về trạng thái nạp', () => {
  // `loadState` gán đúng BỐN lần — bản chụp còn dùng được · đang nạp lần đầu · kết quả của hàm trạng thái · lỗi HTTP.
  assert.deepEqual([...page.matchAll(/this\.loadState = ([^;]+);/g)].map((m) => m[1]), ["'ready'", "'loading'", 'nightAuditViewState(result.ok, dto)', "'error'"]);
  assert.match(page, /if \(!this\.current\) this\.loadState = 'loading';/);
  assert.match(page, /nightAuditHotelLabel\(this\.current\?\.hotelCode, this\.current\?\.hotelName\)/);
  assert.match(page, /nightAuditLagText\(this\.current\?\.lagDays\)/);
  assert.match(page, /nightAuditLagWarning\(this\.current\?\.lagDays\)/);
  assert.match(page, /'night-audit\.reload'\), \(\) => this\.reload\(\), \{ role: this\.roleKey\.Index/);
  for (const state of ['loading', 'error', 'empty']) assert.match(pageHtml, new RegExp(`@case \\('${state}'\\)`));
  assert.match(pageHtml, /<g-error-state[^>]*\(retry\)="reload\(\)"/);
  assert.match(pageHtml, /<g-empty-state icon="event_busy" title="night-audit\.noDate"/);
  assert.match(pageHtml, /@if \(lagWarning; as w\) \{\s*<div class="g-note g-note--warn/);
  // Đợt 3: ô chọn ngày cần Date ⇒ DUY NHẤT hàm dayAsDate (set-date util, dựng theo ngày lịch địa phương) được dựng Date; nơi khác vẫn cấm.
  assert.doesNotMatch(moduleCode.replace(/export function dayAsDate\([\s\S]*?\n\}/, ''), /openHistory|historyPageAction|new Date\(/);
});

test('i18n: vi và en cùng bộ khoá; mọi khoá `night-audit.*` mã dùng đều có; nhãn đúng chữ của F-11-01', () => {
  const vi = flat('vi');
  assert.deepEqual(Object.keys(flat('en')).sort(), Object.keys(vi).sort());
  const used = new Set([...(moduleCode + util).matchAll(/'night-audit\.([A-Za-z-]+)'|"night-audit\.([A-Za-z-]+)"/g)].map((m) => m[1] ?? m[2]));
  assert.ok(used.size >= 12, `chỉ thấy ${used.size} khoá — bộ dò khoá hỏng?`);
  for (const key of used) assert.ok(key in vi, `thiếu khoá night-audit.${key}`);
  assert.ok('title' in vi, 'g-header đọc night-audit.title');
  assert.equal(vi.noDate, 'Khách sạn chưa có ngày hệ thống');
  assert.equal(vi.lagEqual, 'Bằng ngày đồng hồ');
  assert.equal(vi.lagBehind, 'Trễ {{n}} ngày');
  assert.equal(vi.warnBehind, 'Ngày hệ thống trễ {{n}} ngày so với ngày đồng hồ. Đóng ngày sẽ báo cảnh báo cần lý do.');
});
