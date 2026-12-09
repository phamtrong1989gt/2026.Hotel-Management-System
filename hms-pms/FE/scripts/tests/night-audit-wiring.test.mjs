// =============================================================================
// night-audit-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module «Ngày hệ thống» (MOD-11 · F-11-01): NỐI DÂY route ↔ trang ↔ hộp M1 ↔ service ↔ hàm thuần ↔ i18n.
//   Vì sao đọc chuỗi: rẻ nhất để bắt «quên nối» (route đổi, trang không mở hộp, hộp không gọi hàm trạng thái, thiếu khoá dịch). Giới hạn nói thẳng: KHÔNG dựng component / gọi BE; hình trên trình duyệt: CHƯA KIỂM.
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
const dialog = read('detail', 'night-audit-detail.component.ts');
const dialogHtml = read('detail', 'night-audit-detail.component.html');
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

test('trang CHỈ mở hộp (hộp mới gọi API) khi có quyền Index, và kiểm SAU khi lớp nền nạp quyền', () => {
  const init = method(page, 'override ngOnInit\\(\\)');
  for (const allowed of [true, false]) {
    const calls = [];
    init.call({
      roleKey: {},
      __super() { calls.push('super'); this.roleKey = { Index: 'hash-index' }; },
      hasRole(key) { calls.push(`hasRole:${key}`); return allowed; },
      openDate() { calls.push('open'); },
    });
    assert.deepEqual(calls, allowed ? ['super', 'hasRole:hash-index', 'open'] : ['super', 'hasRole:hash-index']);
  }
});

test('hộp M1 nối đủ đầu – cuối: mở hộp là nạp; nạp được thì dựng bốn hàng; mẫu vẽ đúng hàng đó và đúng nút đầu hộp', () => {
  assert.match(dialog, /ngOnInit\(\) \{\s*this\.reload\(\);\s*\}/, 'mở hộp phải đọc dữ liệu');
  assert.match(dialog, /if \(this\.loadState === 'ready' && dto\) this\.show\(dto\);/, 'đọc được phải dựng bốn hàng');
  assert.match(dialogHtml, /<ct-info \[options\]="infoOptions" layout="inline"/, 'mẫu phải vẽ bốn hàng vừa dựng');
  assert.match(dialogHtml, /<g-dialog-header [^>]*\[actions\]="headerActions"/, 'nút «Tải lại» phải nằm ở đầu hộp');
});

test('route `night-audit` nạp đúng trang; trang tự mở hộp M1 `dialog-md`, đóng được bằng Esc / nền', () => {
  assert.match(routes, /path: 'night-audit',\s*loadComponent: \(\) => import\('\.\/night-audit\/night-audit\.component'\)\.then\(c => c\.NightAuditComponent\)/);
  assert.match(page, /ngOnInit\(\) \{\s*super\.ngOnInit\(\);\s*if \(this\.hasRole\(this\.roleKey\.Index\)\) this\.openDate\(\);/);
  assert.match(page, /openEditDialogAny\(NightAuditDetailComponent, null, 'dialog-md'[\s\S]*?disableClose: false/);
  assert.match(page, /override moduleName = 'NightAudit';/);
  assert.match(pageHtml, /\[actionLabel\]="hasRole\(roleKey\.Index\) \? 'night-audit\.open' : ''" \(action\)="openDate\(\)"/);
});

test('service đọc GET /api/main/NightAudit/CurrentDate qua pipe đọc; lệnh ghi CHỈ là CloseDay / ReopenDay (đợt 2); không gửi HotelId', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/NightAudit'/);
  assert.match(service, /applyDefaultPipe\(this\.http\.get<.+>\(this\.url \+ '\/CurrentDate'\)\)/);
  assert.deepEqual([...service.matchAll(/http\.(post|put|delete|patch)<.+?>\(this\.url \+ '\/(\w+)'/g)].map((m) => `${m[1]} ${m[2]}`), ['post CloseDay', 'post ReopenDay', 'post SetDate', 'post Scan', 'post ScanDay']);
  assert.doesNotMatch(service, /hotelId/i);
});

test('hộp M1: đủ bốn trạng thái thân, nối đúng hàm thuần, nút Tải lại ở đầu, chân hộp chỉ Đóng, KHÔNG nút Lịch sử / Đóng ngày', () => {
  // Thân hộp chọn theo `loadState`: đúng BA lần gán — đang nạp · kết quả của hàm trạng thái · lỗi HTTP. Bỏ phép gán (gọi hàm mà không dùng) hoặc gán đè ⇒ đỏ.
  assert.deepEqual([...dialog.matchAll(/this\.loadState = ([^;]+);/g)].map((m) => m[1]), ["'loading'", 'nightAuditViewState(result.ok, dto)', "'error'"]);
  assert.match(dialog, /nightAuditHotelLabel\(dto\.hotelCode, dto\.hotelName\)/);
  assert.match(dialog, /nightAuditLagText\(dto\.lagDays\)/);
  assert.match(dialog, /nightAuditLagWarning\(dto\.lagDays\)/);
  assert.match(dialog, /'night-audit\.reload'\), icon: 'refresh', click: \(\) => this\.reload\(\)/);
  assert.match(dialog, /value: dto\.businessDate, type: 'date', valueClass: 'g-text--strong'/);
  for (const state of ['loading', 'error', 'empty']) assert.match(dialogHtml, new RegExp(`@case \\('${state}'\\)`));
  assert.match(dialogHtml, /@default \{\s*<ct-info \[options\]="infoOptions"[^>]*\/>\s*@if \(warning\)/, 'trạng thái ready phải rơi vào nhánh @default chứa bốn hàng + ghi chú');
  assert.match(dialogHtml, /<g-error-state[^>]*\(retry\)="reload\(\)"/);
  assert.match(dialogHtml, /<g-empty-state icon="event_busy" title="night-audit\.noDate"/);
  assert.match(dialogHtml, /@if \(warning\) \{\s*<div class="g-note g-note--warn">/);
  assert.equal((dialogHtml.match(/<mat-dialog-actions[\s\S]*?<\/mat-dialog-actions>/)?.[0].match(/<g-button/g) ?? []).length, 1);
  assert.doesNotMatch(dialog + dialogHtml, /openHistory|historyPageAction|CloseDay|ReopenDay|SetDate|closeDay|reopen/, 'hộp M1 chỉ đọc: không nút Lịch sử / Đóng ngày (UI-11-01-5)');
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
  assert.equal(vi.warnBehind, 'Ngày hệ thống trễ {{n}} ngày so với ngày đồng hồ. Đóng ngày sẽ báo cảnh báo cần lý do (NA-37).');
});
