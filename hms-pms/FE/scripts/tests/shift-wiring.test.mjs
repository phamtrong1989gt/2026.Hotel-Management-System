// =============================================================================
// shift-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Ca làm việc (#26): NỐI DÂY giữa component / mẫu HTML / service / route / i18n / BE / script SSO và hàm thuần.
//   (1) service: đúng baseUrl, MỌI đường dẫn có thật ở ShiftController (api.yaml), lệnh ghi qua mutation pipe, KHÔNG create / edit / delete / export của khung;
//   (2) tham số lọc (lessons #23): khoá `param` của cột / ô lọc đối chiếu thuộc tính của Command BE (OpenedAtFrom / To, Status, Unclosed, ShiftId);
//   (3) thân lệnh: tên trường FE ⊆ thuộc tính Command BE và PHỦ HẾT thuộc tính (client bỏ trường không đổi cờ — lessons #13);
//   (4) mọi lệnh ghi đi qua `sendWithIntent` (RequestIntent — lessons #22), không tự sinh mã; dừng sau await bằng `mustStop` (lessons #25);
//   (5) route `shift` + `shift/close-requests`; quyền ở model = tám + Edit của script sso-094; không SCSS riêng, không Excel / chọn dòng / hàng loạt;
//   (6) i18n vi / en cùng khoá, đủ khoá mã dùng; câu lỗi khớp máy chủ (ShiftRules).
//   Vì sao đọc chuỗi: cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó». Giới hạn: KHÔNG dựng component / gọi BE / xem trình duyệt.
//   Đột biến thử trên BẢN SAO: `SHIFT_WIRING_DIR` (thư mục module), `SHIFT_WIRING_ROUTES`.
//   Chạy: `node --test scripts/tests/shift-wiring.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.SHIFT_WIRING_DIR || join(APP, 'features', 'main', 'shift');
const ROUTES_FILE = process.env.SHIFT_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const REPO = join(ROOT, '..');
const BE = join(REPO, 'BE', 'Modules', 'App.Modules.PMS');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const read = (...p) => code(raw(...p));

function walk(dir) {
  const out = [];
  for (const name of readdirSync(dir)) {
    const full = join(dir, name);
    if (statSync(full).isDirectory()) out.push(...walk(full));
    else out.push(full);
  }
  return out;
}

const files = walk(DIR);
const ts = files.filter((f) => f.endsWith('.ts'));
const html = files.filter((f) => f.endsWith('.html'));
const all = [...ts, ...html].map((f) => [f, read(f)]);
const service = read(DIR, 'shift.service.ts');
const model = read(DIR, 'shift.model.ts');
const controller = read(BE, 'Controllers', 'ShiftController.cs');

const beProps = (file) => [...read(BE, 'Application', 'Command', file).matchAll(/public\s+[\w<>?\[\]]+\s+(\w+)\s*\{\s*get;/g)].map((m) => m[1]);
const camel = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const ifaceProps = (name) => {
  const body = new RegExp(`export interface ${name} \\{([\\s\\S]*?)\\n\\}`).exec(model)?.[1] ?? '';
  return [...body.matchAll(/^\s*(\w+)\??:/gm)].map((m) => m[1]);
};

// ── (1) service ────────────────────────────────────────────────────────────
test('service: baseUrl api/main/Shift; mọi đường dẫn FE có thật ở ShiftController', () => {
  assert.match(service, /\/api\/main\/Shift/);
  const paths = [...service.matchAll(/this\.url \+ '\/(\w+)'|`\$\{this\.url\}\/(\w+)\//g)].map((m) => m[1] ?? m[2]);
  assert.ok(paths.length >= 16, `thiếu đường dẫn: ${paths.join(',')}`);
  const routes = [...controller.matchAll(/\[Http(?:Get|Post)\("(\w+)/g)].map((m) => m[1]);
  assert.equal(routes.length, 18, 'ShiftController phải đúng 18 endpoint (api.yaml)');
  for (const p of paths) assert.ok(routes.includes(p), `ShiftController không có ${p}`);
});

test('service: lệnh ghi qua mutation pipe, KHÔNG create / edit / delete / export / import', () => {
  for (const name of ['open', 'editOpening', 'viewDifference', 'forceViewDifference', 'closeShift', 'withdrawClose', 'approve', 'reject', 'forceClose', 'saveSetting']) {
    const m = new RegExp(`${name}\\([^)]*\\)[^{]*\\{\\s*return this\\.(applyMutationPipe|applyDefaultPipe)`).exec(service);
    assert.ok(m, `không thấy hàm ${name}`);
    assert.equal(m[1], 'applyMutationPipe', `${name} phải qua applyMutationPipe`);
  }
  assert.doesNotMatch(service, /\/(create|edit|delete|export|import)\b/i);
});

// ── (2) tham số lọc (lessons #23) ──────────────────────────────────────────
test('tham số lọc: khoá FE khớp thuộc tính Command BE', () => {
  const shift = beProps('ShiftSearchPagedCommand.cs');
  for (const k of ['openedAtFrom', 'openedAtTo', 'status', 'unclosed', 'userId']) assert.ok(shift.map(camel).includes(k), `ShiftSearchPagedCommand thiếu ${k}`);
  const list = read(DIR, 'shift.component.ts');
  assert.match(list, /find: \{ \.\.\.findDateRange\(\), param: 'openedAt' \}/, 'cột openedAt phải khai param = openedAt (→ openedAtFrom / openedAtTo)');
  assert.match(list, /params\['status'\]/);
  assert.match(list, /params\['unclosed'\]/);
  const requests = beProps('ShiftCloseRequestSearchPagedCommand.cs').map(camel);
  for (const k of ['status', 'shiftId']) assert.ok(requests.includes(k), `ShiftCloseRequestSearchPagedCommand thiếu ${k}`);
  const requestList = read(DIR, 'close-request', 'shift-close-request.component.ts');
  assert.match(requestList, /col\('shiftId', \{[^}]*find: findNumber\(\)/, 'ô lọc Mã ca dùng khoá shiftId của cột');
  assert.match(requestList, /\['status'\] = SHIFT_REQUEST_STATUS\.Pending/, 'mặc định Chờ duyệt (R-10-03-17)');
});

// ── (3) thân lệnh ──────────────────────────────────────────────────────────
test('thân lệnh: tên trường FE ⇄ thuộc tính Command BE (cả hai chiều)', () => {
  const pairs = [
    ['OpenShiftPayload', 'OpenShiftCommand.cs'], ['EditOpeningPayload', 'EditShiftOpeningCommand.cs'], ['ViewDifferencePayload', 'ShiftViewDifferenceCommand.cs'],
    ['ClosePayload', 'CloseShiftCommand.cs'], ['WithdrawPayload', 'WithdrawShiftCloseCommand.cs'], ['DecidePayload', 'DecideShiftCloseRequestCommand.cs'],
    ['ForceClosePayload', 'ForceCloseShiftCommand.cs'], ['SaveSettingPayload', 'SaveShiftSettingCommand.cs'],
  ];
  for (const [iface, file] of pairs) {
    const fe = ifaceProps(iface).sort();
    const be = beProps(file).map(camel).sort();
    assert.deepEqual(fe, be, `${iface} ≠ ${file}`);
  }
});

// ── (4) RequestId theo ý định + dừng sau await ─────────────────────────────
test('mọi lệnh ghi đi qua sendWithIntent (không tự sinh mã); SAU MỖI lần gửi có kiểm huỷ qua mustStop kèm hộp «bỏ thay đổi» của lõi (lessons #25)', () => {
  const writers = ['open/shift-open-form.component.ts', 'edit-opening/shift-edit-opening-form.component.ts', 'note/shift-note-dialog.component.ts', 'force/shift-force-form.component.ts', 'setting/shift-setting-form.component.ts', 'mine/shift-mine.component.ts'];
  for (const rel of writers) {
    const src = read(DIR, ...rel.split('/'));
    assert.doesNotMatch(src, /newRequestId|randomUUID|Math\.random/, `${rel} không được tự sinh requestId`);
    assert.match(src, /UNSAVED_CHANGES_DIALOG_ID/, `${rel}: phải xét hộp «bỏ thay đổi» của lõi`);
    const sends = [...src.matchAll(/sendWithIntent\(/g)];
    assert.ok(sends.length >= 1, `${rel} phải gửi qua sendWithIntent`);
    for (const m of sends) {
      const after = src.slice(m.index, m.index + 700);
      assert.match(after, /(?:mustStop\(|\bstop\(\))/, `${rel}: không thấy kiểm huỷ (mustStop) ngay SAU lần gửi tại vị trí ${m.index}`);
    }
  }
  const setting = read(DIR, 'setting', 'shift-setting-form.component.ts');
  assert.match(setting, /await firstValueFrom\(this\.service\.setting\(\)\);\s*\n\s*if \(stop\(\)\)/, 'bản đọc lại tham số: dừng NGAY sau await');
  const intent = read(DIR, 'shift.intent.ts');
  assert.match(intent, /intent\.next\(fingerprint\)/);
  assert.match(intent, /outcome\.settled\) intent\.settle/);
  assert.match(intent, /outcome\.rejected\) intent\.reject/);
});

test('ERR-DUP: mọi hộp dùng isSameDuplicate (dupIsSame) — không báo «đã lưu» khi nội dung đã đổi (lessons #22)', () => {
  assert.match(read(DIR, 'shift.intent.ts'), /isSameDuplicate\(sent\.attempt/);
  for (const rel of ['open/shift-open-form.component.ts', 'edit-opening/shift-edit-opening-form.component.ts', 'note/shift-note-dialog.component.ts', 'force/shift-force-form.component.ts', 'setting/shift-setting-form.component.ts', 'mine/shift-mine.component.ts']) {
    const src = read(DIR, ...rel.split('/'));
    const sends = [...src.matchAll(/sendWithIntent\(/g)].length;
    const guards = [...src.matchAll(/(?:kind|outcome) === 'dup' && !dupIsSame\(sent\)/g)].length;
    assert.ok(guards >= 1, `${rel}: thiếu chốt dupIsSame`);
    assert.ok(guards >= sends, `${rel}: mỗi lần gửi phải có chốt ERR-DUP (${guards} chốt / ${sends} lần gửi)`);
  }
});

test('đếm mù: màn Ca của tôi chỉ hiện sáu số từ kết quả Xem chênh lệch; ShiftCurrentDTO không có trường kỳ vọng', () => {
  const current = ifaceProps('ShiftCurrentDTO');
  for (const banned of ['expectedCash', 'difference', 'totalCashIn', 'totalCashOut', 'totalDrop', 'totalPayout', 'lastViewedCountedCash']) assert.ok(!current.includes(banned), `ShiftCurrentDTO có ${banned}`);
  const mine = read(DIR, 'mine', 'shift-mine.component.html');
  assert.match(mine, /<app-shift-difference-panel \[result\]="viewed"/);
  assert.doesNotMatch(mine, /current\?\.(expectedCash|difference)/);
});

test('lệnh Đóng gửi expectedCashSeen = ExpectedCash của lần Xem cuối', () => {
  const src = read(DIR, 'mine', 'shift-mine.component.ts');
  assert.match(src, /buildClosePayload\(\{ \.\.\.raw, countedCash: viewed\.countedCash \}, viewed\.expectedCash/);
});

// ── (5) route, quyền, giao diện ────────────────────────────────────────────
test('route: shift + shift/close-requests; RouterLink khớp script SSO', () => {
  const routes = read(ROUTES_FILE);
  assert.match(routes, /path: 'shift',[\s\S]*?ShiftComponent/);
  assert.match(routes, /path: 'shift\/close-requests',[\s\S]*?ShiftCloseRequestComponent/);
  const sql = existsSync(join(REPO, 'scripts', 'sql', '2026-11-29_sso-094_shift.sql')) ? raw(REPO, 'scripts', 'sql', '2026-11-29_sso-094_shift.sql') : '';
  assert.match(sql, /N'Shift', 'THUN', N'Ca làm việc'[^\n]*N'shift'/, 'RouterLink của controller Shift phải là shift');
});

test('quyền: SHIFT_ROLE_ACTIONS = hành động ở script sso-094 = quyền của ShiftController', () => {
  const sql = raw(REPO, 'scripts', 'sql', '2026-11-29_sso-094_shift.sql');
  const sqlActions = [...sql.matchAll(/\(N'Shift', N'(\w+)'/g)].map((m) => m[1]).sort();
  const feActions = [...model.matchAll(/export const SHIFT_ROLE_ACTIONS = \[([^\]]+)\]/g)][0][1].match(/'(\w+)'/g).map((s) => s.replaceAll("'", '')).sort();
  assert.deepEqual(feActions, sqlActions);
  const ctrl = [...new Set([...controller.matchAll(/AuthorizePermission\("(\w+)"\)/g)].map((m) => m[1]))].sort();
  assert.deepEqual(ctrl, sqlActions);
});

test('giao diện: không SCSS riêng, không Excel / chọn dòng / hàng loạt / Lịch sử; báo cáo in bằng window.print', () => {
  assert.equal(files.filter((f) => /\.s?css$/.test(f)).length, 0, 'không CSS riêng (UI/UX hoãn)');
  for (const [f, src] of all) {
    assert.doesNotMatch(src, /exportExcel|importExcel|bulkAction|selection\.|basePageActions\.export/i, `${f}: không Excel / hàng loạt`);
  }
  const list = read(DIR, 'shift.component.ts');
  assert.doesNotMatch(list, /colCheck|selectColumn|hasSelect/);
  assert.match(read(DIR, 'report', 'shift-report.component.ts'), /window\.print\(\)/);
  assert.match(read(DIR, 'shift.component.ts'), /canForceClose\(/);
  assert.match(read(DIR, 'close-request', 'shift-close-request.component.ts'), /canDecide\(/);
});

// ── (6) i18n ───────────────────────────────────────────────────────────────
function flat(obj, prefix = '') {
  return Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? flat(v, `${prefix}${k}.`) : [`${prefix}${k}`]));
}

test('i18n: vi / en cùng khoá, đủ khoá mã dùng', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  const viKeys = flat(vi).sort();
  assert.deepEqual(viKeys, flat(en).sort(), 'vi / en lệch khoá');
  const have = new Set(viKeys);
  const used = new Set();
  for (const [, src] of all) for (const m of src.matchAll(/['"`](shift\.[A-Za-z0-9_.-]+)['"`]/g)) used.add(m[1]);
  const missing = [...used].filter((k) => !k.endsWith('.') && !have.has(k) && ![...have].some((h) => h.startsWith(`${k}.`)));
  assert.deepEqual(missing, [], `khoá thiếu ở i18n: ${missing.join(', ')}`);
});

test('i18n: câu lỗi KHỚP máy chủ (ShiftRules)', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json')).shift;
  const rules = raw(BE, 'Application', 'ShiftRules.cs');
  for (const text of [vi.err.openingCash, vi.err.countedCash, vi.err.newEqualsOld, vi.err.range, vi.err.threshold, vi.err.limit, vi.err.recount, vi.err.hours, vi.openDuplicate.replace('.', '')]) {
    if (text === vi.openDuplicate.replace('.', '')) continue;   // câu ERR-DUP do máy chủ trả ở CommandRequestGuard
    assert.ok(rules.includes(text), `câu «${text}» không có ở ShiftRules.cs`);
  }
});
