// =============================================================================
// shift-cash-movement-wiring.test.mjs — canh NỐI DÂY của module Nộp két và chi tiền mặt (#27) giữa component / mẫu HTML / service / route / i18n / BE / script SSO và hàm thuần.
//   (1) service: đúng baseUrl, MỌI đường dẫn có thật ở ShiftCashMovementController (8 endpoint, api.yaml), lệnh ghi qua mutation pipe, KHÔNG create / edit / delete / export của khung;
//   (2) tham số đọc: khoản của ca và khoản chờ chỉ gửi trang / cỡ trang (không còn trang riêng có ô lọc — A-181);
//   (3) thân lệnh: trường FE = thuộc tính Command BE (đủ, không thừa — lessons #13);
//   (4) mọi lệnh ghi qua `sendWithIntent` (lessons #22), dừng sau await bằng `mustStop` (lessons #25), ô tiền `type="money"` với `maxDecimals` 0 (lessons #18);
//   (5) hai đường dẫn cũ chuyển về «Ca làm việc», menu ẩn (sso-123); quyền ở model = sáu hành động của script sso-100; không SCSS riêng, không Excel / chọn dòng / hàng loạt; tiền trong két CHỈ hộp ghi đọc, theo quyền Shift/Close;
//   (6) i18n vi / en cùng khoá, đủ khoá mã dùng; câu lỗi khớp máy chủ (ShiftCashMovementRules).
//   Đột biến thử trên BẢN SAO: `SCM_WIRING_DIR` (thư mục module), `SCM_WIRING_ROUTES`. Chạy: `node --test scripts/tests/shift-cash-movement-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.SCM_WIRING_DIR || join(APP, 'features', 'main', 'shift-cash-movement');
const ROUTES_FILE = process.env.SCM_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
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
const service = read(DIR, 'shift-cash-movement.service.ts');
const model = read(DIR, 'shift-cash-movement.model.ts');
const pending = read(DIR, 'pending', 'shift-cash-movement-pending-dialog.component.ts');
const pendingHtml = read(DIR, 'pending', 'shift-cash-movement-pending-dialog.component.html');
const SHIFT_DIR = join(APP, 'features', 'main', 'shift');
const block = read(SHIFT_DIR, 'parts', 'shift-activity-block.component.ts');
const blockHtml = read(SHIFT_DIR, 'parts', 'shift-activity-block.component.html');
const mine = read(SHIFT_DIR, 'mine', 'shift-mine.component.ts');
const page = read(SHIFT_DIR, 'shift.component.ts');
const addForm = read(DIR, 'add', 'shift-cash-movement-add-form.component.ts');
const addHtml = read(DIR, 'add', 'shift-cash-movement-add-form.component.html');
const note = read(DIR, 'note', 'shift-cash-movement-note-dialog.component.ts');
const controller = read(BE, 'Controllers', 'ShiftCashMovementController.cs');
const rules = read(BE, 'Application', 'ShiftCashMovementRules.cs');

const beProps = (file) => [...read(BE, 'Application', 'Command', file).matchAll(/public\s+[\w<>?\[\]]+\s+(\w+)\s*\{\s*get;/g)].map((m) => m[1]);
const camel = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const ifaceProps = (name) => {
  const body = new RegExp(`export interface ${name} \\{([\\s\\S]*?)\\n\\}`).exec(model)?.[1] ?? '';
  return [...body.matchAll(/^\s*(\w+)\??:/gm)].map((m) => m[1]);
};

// ── (1) service ──
test('service: baseUrl api/main/ShiftCashMovement; mọi đường dẫn FE có thật ở controller (8 endpoint)', () => {
  assert.match(service, /\/api\/main\/ShiftCashMovement'/);
  const paths = [...service.matchAll(/this\.url \+ '\/(\w+)'|`\$\{this\.url\}\/(\w+)\//g)].map((m) => m[1] ?? m[2]);
  const routes = [...controller.matchAll(/\[Http(?:Get|Post)\("(\w+)/g)].map((m) => m[1]);
  assert.equal(routes.length, 8, 'controller phải đúng 8 endpoint (api.yaml)');
  for (const p of paths) assert.ok(routes.includes(p), `controller không có ${p}`);
  for (const r of ['GetContext', 'SearchPending', 'GetById', 'Add', 'Void', 'Confirm', 'Reject']) assert.ok(paths.includes(r), `service thiếu ${r}`);
});

test('service: lệnh ghi qua applyMutationPipe (không retry); không gọi create / edit / delete / export của khung', () => {
  for (const p of ['Add', 'Void', 'Confirm', 'Reject']) assert.match(service, new RegExp(`applyMutationPipe\\(this\\.http\\.post<[^>]+>+\\(this\\.url \\+ '/${p}'`), `${p} phải qua mutation pipe`);
  for (const [f, text] of all) assert.doesNotMatch(text, /\.service\.(create|edit|delete|export|import)\w*\(/, `${f} gọi CRUD khung`);
});

// ── (2) tham số đọc ──
test('khoản của ca và khoản chờ: chỉ gửi trang / cỡ trang (≤ trần 100 của máy chủ)', () => {
  assert.match(mine, /this\.cashService\.searchPaged\(\{ pageIndex: 1, pageSize: MOVEMENT_PAGE_SIZE \}\)/);
  assert.match(mine, /const MOVEMENT_PAGE_SIZE = 100;/);
  assert.match(pending, /this\.service\.searchPending\(\{ pageIndex: 1, pageSize: PENDING_PAGE_SIZE \}\)/);
  assert.match(pending, /const PENDING_PAGE_SIZE = 100;/);
  assert.match(pendingHtml, /total > rows\.length/, 'thiếu dòng thì phải nói');
});

// ── (3) thân lệnh ──
test('thân lệnh: trường FE = thuộc tính Command BE (đủ, không thừa — lessons #13)', () => {
  const pairs = [['AddPayload', 'AddShiftCashMovementCommand.cs'], ['VoidPayload', 'VoidShiftCashMovementCommand.cs'], ['DecidePayload', 'DecideShiftCashMovementCommand.cs']];
  for (const [iface, file] of pairs) assert.deepEqual(ifaceProps(iface).sort(), beProps(file).map(camel).sort(), `${iface} ≠ ${file}`);
});

test('độ dài ô chữ kiểm theo giá trị ĐÃ CẮT (Q2): không Validators.maxLength; lý do / ghi chú 500, người nhận 200', () => {
  for (const [f, text] of all) assert.doesNotMatch(text, /Validators\.maxLength/, `${f} còn Validators.maxLength (đếm cả khoảng trắng)`);
  assert.match(addForm, /reason: \[this\.isDrop \?[^\n]*trimmedMaxLength\(c\.value, SCM_TEXT_MAX\)/);
  assert.match(addForm, /recipient: \[null, \[[^\n]*trimmedMaxLength\(c\.value, SCM_RECIPIENT_MAX\)/);
  assert.match(note, /note: \[null, \[[^\n]*trimmedMaxLength\(c\.value, SCM_TEXT_MAX\)/);
  for (const file of ['AddShiftCashMovementCommand.cs', 'VoidShiftCashMovementCommand.cs', 'DecideShiftCashMovementCommand.cs']) {
    const text = read(BE, 'Application', 'Command', file);
    assert.equal((text.match(/\[MaxLength\(/g) ?? []).length, 1, `${file}: chỉ RequestId mang [MaxLength]`);
  }
});

// ── (4) ý định + dừng sau await + ô tiền ──
test('mọi lệnh ghi qua sendWithIntent + mustStop; không tự sinh mã', () => {
  for (const text of [addForm, note]) {
    assert.match(text, /sendWithIntent\(this\.intent, fingerprintOf\(draft\)/);
    assert.match(text, /mustStop\(this\.destroyed, turn, this\.roleContext\.currentDepartment/);
    assert.match(text, /newCashIntent\(/);
  }
  for (const [f, text] of all) assert.doesNotMatch(text, /randomUUID|Math\.random/, `${f} tự sinh mã`);
  assert.match(addForm, /`add:\$\{data\.type\}`/, 'ý định Ghi theo loại');
  assert.match(note, /`\$\{data\.kind\}:\$\{data\.dto\?\.id \?\? 0\}`/, 'ý định riêng mỗi (loại, khoản)');
});

test('ô tiền: type="money" maxDecimals 0; luật ô xét hợp lệ bằng isValidAmount (lessons #18); Người nhận CHỈ ở Nộp két', () => {
  assert.match(addHtml, /<ct-field type="money" \[options\]="controlOptions\.amount" \[maxDecimals\]="0"/);
  assert.match(addForm, /isValidAmount\(value\)/);
  assert.match(addHtml, /@if \(isDrop\) \{\s*<div class="g-form-row g-form-row--1">\s*<ct-field type="text" \[options\]="controlOptions\.recipient"/);
  assert.match(addForm, /buildAddPayload\(this\.data\.type,/);
});

test('ngữ cảnh: bản đọc lại chỉ gộp khi cùng khách sạn; đổi khách sạn ⇒ đóng hộp chờ và đếm lại (lessons #25)', () => {
  assert.match(addForm, /sameHotelTurn\(turn, this\.roleContext\.currentDepartment\)/);
  assert.match(pending, /protected override onContextChanged[\s\S]*?!sameHotel\(this\.openedHotel[\s\S]*?this\.close\(\)/);
  assert.match(page, /protected override onContextChanged[\s\S]*?this\.payoutCount = 0;\s*this\.loadCounts\(\);/);
});

test('nút dòng gắn đúng điều kiện: Huỷ = canVoid · Xác nhận / Từ chối = canDecide + quyền · hai nút ghi theo ca và quyền Add', () => {
  assert.match(block, /!this\.readOnly\(\) && this\.canVoid\(\) && canVoidRow\(row\)/);
  assert.match(blockHtml, /@if \(voidable\(row\)\)/);
  assert.match(blockHtml, /@if \(!readOnly\(\) && canAdd\(\)\)/);
  assert.match(mine, /!this\.isPending && this\.hasRole\(this\.cashRole\['Add'\]\)/);
  assert.match(pending, /canConfirm\(row[^)]*\)[^\n]*canDecide\(row\) && this\.hasRole\(this\.data\.roleKey\['Confirm'\]\)/);
  assert.match(pending, /canReject\(row[^)]*\)[^\n]*canDecide\(row\) && this\.hasRole\(this\.data\.roleKey\['Reject'\]\)/);
  assert.match(pendingHtml, /@if \(canConfirm\(row\)\)/);
  assert.match(pendingHtml, /@if \(canReject\(row\)\)/);
});

test('bấm «Huỷ» trên dòng không mở luôn hộp xem; khoản đã huỷ / bị từ chối gạch số tiền', () => {
  assert.match(block, /askVoid\(event: Event[\s\S]*?event\.stopPropagation\(\);\s*this\.voidMovement\.emit\(row\);/);
  assert.match(blockHtml, /\(click\)="askVoid\(\$event, row\)"/);
  assert.match(blockHtml, /@if \(struck\(row\)\) \{\s*<del /);
});

// ── (5) route / quyền / phạm vi ──
test('hai đường dẫn cũ chuyển về «Ca làm việc»; menu ẩn (sso-123); quyền model = sáu hành động của sso-100', () => {
  const routes = read(ROUTES_FILE);
  for (const path of ["'shift-cash-movement'", "'shift-cash-movement\\/pending'"]) assert.match(routes, new RegExp(`path: ${path},\\s*canActivate: \\[[^\\n]*shiftCashUrl\\(state\\.url\\)`), `route ${path} phải chuyển hướng`);
  assert.doesNotMatch(routes, /import\('\.\/shift-cash-movement\//, 'không còn trang riêng của module');
  const hide = raw(REPO, 'scripts', 'sql', '2026-12-13_sso-123_shift-cash-movement-hide-menu.sql');
  assert.match(hide, /UPDATE adm\.RoleController SET IsShow = 0/);
  assert.doesNotMatch(hide, /SET[^\n]*(ActionName|HashRole)\s*=|(INSERT|DELETE)\s+(INTO\s+|FROM\s+)?adm\.RoleDetail/);
  const sql = raw(REPO, 'scripts', 'sql', '2026-12-01_sso-100_shift-cash-movement.sql');
  const actions = [...sql.matchAll(/\(N'ShiftCashMovement', N'(\w+)'/g)].map((x) => x[1]);
  assert.deepEqual(actions, ['Index', 'Detail', 'Add', 'Void', 'Confirm', 'Reject']);
  assert.match(model, /SCM_ROLE_ACTIONS = \['Index', 'Detail', 'Add', 'Void', 'Confirm', 'Reject'\]/);
  assert.match(sql, /N'shift-cash-movement', 0, 1\)/, 'RouterLink = route FE');
});

test('không SCSS riêng, không Excel / chọn dòng / hàng loạt, không tổng nộp / chi', () => {
  assert.equal(files.some((f) => /\.s?css$/.test(f)), false);
  for (const [f, text] of all) {
    assert.doesNotMatch(text, /openImportDialog|exportExcel|batchActions|selection|colSelect/, `${f}`);
    assert.doesNotMatch(text, /totalDrop|totalPayout/i, `${f} đọc tổng nộp / chi`);
  }
});

test('tiền trong két: CHỈ hộp ghi đọc, qua phiếu đóng ca và chỉ khi người mở có quyền Shift/Close (R-10-08-9, A-181)', () => {
  for (const [f, text] of all) if (!/add-form\.component/.test(f)) assert.doesNotMatch(text, /expectedCash/i, `${f} đọc tiền kỳ vọng`);
  assert.match(addForm, /this\.data\.showDrawer \? this\.shiftService\.closeSheet\(\) : of\(null\)/);
  assert.match(addForm, /loadAll\([\s\S]*?\['sheet'\]\)/, 'phiếu lỗi không được chặn việc ghi');
  assert.match(mine, /showDrawer: this\.hasRole\(this\.roleKey\.Close\)/);
});

// ── (6) i18n ──
test('i18n vi / en cùng bộ khoá; mọi khoá shift-cash-movement.* mã dùng đều có; câu lỗi khớp máy chủ', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'))['shift-cash-movement'];
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'))['shift-cash-movement'];
  const flat = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? flat(v, `${p}${k}.`) : [`${p}${k}`]));
  assert.deepEqual(flat(vi).sort(), flat(en).sort());
  const viKeys = new Set(flat(vi));
  const used = new Set();
  for (const [, text] of [...all, ['', blockHtml], ['', mine]]) for (const x of text.matchAll(/'shift-cash-movement\.([\w.-]+)'/g)) used.add(x[1]);
  for (const k of used) if (!/\.$/.test(k)) assert.ok(viKeys.has(k) || [...viKeys].some((v) => v.startsWith(`${k}.`)), `thiếu khoá ${k}`);
  for (const k of ['void.title', 'confirm.title', 'reject.title', 'void.ok', 'confirm.ok', 'reject.ok', 'void.done', 'confirm.done', 'reject.done', 'typeValue.drop', 'approvalValue.rejected',
    'typeInline.drop', 'typeInline.payout', 'note.voidLabel', 'form.payoutReason', 'form.reason', 'form.saveDrop', 'form.savePayout', 'form.saveDropEmpty', 'form.savePayoutEmpty']) assert.ok(viKeys.has(k), k);
  assert.doesNotMatch(JSON.stringify(vi), /[Nn]ộp két/, 'chữ trên màn là «Nộp quỹ»');
  assert.match(rules, new RegExp(vi.err.amount.replace(/\./g, '\\.')));
  assert.match(rules, new RegExp(vi.err.pendingClose.replace(/\./g, '\\.')));
  assert.ok(existsSync(join(DIR, 'i18n', 'en.json')));
});
