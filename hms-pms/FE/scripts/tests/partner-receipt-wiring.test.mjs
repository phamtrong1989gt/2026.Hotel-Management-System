// =============================================================================
// partner-receipt-wiring.test.mjs — canh NỐI DÂY của module Thu công nợ đối tác (features/main/partner-receipt, #32) với BE / route / i18n / quy ước:
//   service ↔ controller (8 endpoint, lệnh ghi qua mutation pipe) · thân lệnh FE = Command BE (lessons #13) · ô lọc = lệnh tìm kiếm BE (lessons #23) · lệnh ghi qua RequestIntent + mustStop (lessons #22 / #25)
//   · ô tiền money maxDecimals 0 (lessons #18) · route partner-receipt + quyền = sso-103 · KHÔNG Excel / Thêm / chip / SCSS (UI-08-11-2) · i18n vi / en cùng bộ khoá, câu lỗi khớp máy chủ.
//   Đột biến: đặt `PR_WIRING_DIR` / `PR_WIRING_ROUTES` trỏ BẢN SAO đã sửa (bỏ dòng / đổi khoá ⇒ test đỏ).
//   Chạy: `node --test scripts/tests/partner-receipt-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.PR_WIRING_DIR || join(APP, 'features', 'main', 'partner-receipt');
const ROUTES_FILE = process.env.PR_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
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
const all = files.filter((f) => /\.(ts|html)$/.test(f)).map((f) => [f, read(f)]);
const service = read(DIR, 'partner-receipt.service.ts');
const model = read(DIR, 'partner-receipt.model.ts');
const list = read(DIR, 'partner-receipt.component.ts');
const create = read(DIR, 'create', 'partner-receipt-create-form.component.ts');
const createHtml = read(DIR, 'create', 'partner-receipt-create-form.component.html');
const reverse = read(DIR, 'reverse', 'partner-receipt-reverse-dialog.component.ts');
const debt = read(DIR, 'debt', 'partner-receipt-debt.component.ts');
const controller = read(BE, 'Controllers', 'PartnerReceiptController.cs');
const rules = raw(BE, 'Application', 'PartnerReceiptRules.cs');

const beProps = (file) => [...read(BE, 'Application', 'Command', file).matchAll(/public\s+[\w<>?\[\]]+\s+(\w+)\s*\{\s*get;/g)].map((x) => x[1]);
const camel = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const ifaceProps = (name) => {
  const body = new RegExp(`export interface ${name}(?: extends \\w+)? \\{([\\s\\S]*?)\\n\\}`).exec(model)?.[1] ?? '';
  return [...body.matchAll(/^\s*(\w+)\??:/gm)].map((x) => x[1]);
};

test('service: baseUrl api/main/PartnerReceipt; mọi đường dẫn FE có thật ở controller (8 endpoint)', () => {
  assert.match(service, /\/api\/main\/PartnerReceipt'/);
  const paths = [...service.matchAll(/this\.url \+ '\/(\w+)'|`\$\{this\.url\}\/(\w+)\//g)].map((x) => x[1] ?? x[2]);
  const routes = [...controller.matchAll(/\[Http(?:Get|Post)\("(\w+)/g)].map((x) => x[1]);
  assert.equal(routes.length, 8, 'controller phải đúng 8 endpoint (api.yaml)');
  for (const p of paths) assert.ok(routes.includes(p), `controller không có ${p}`);
  for (const r of ['GetPartnerDebt', 'SearchReceivables', 'SearchReceipts', 'GetById', 'GetCreateContext', 'Create', 'Reverse']) assert.ok(paths.includes(r), `service thiếu ${r}`);
});

/** Kiểm lệnh ghi qua mutation pipe trên văn bản service (dùng lại cho ca đột biến). */
const checkMutationPipe = (text) => {
  for (const p of ['Create', 'Reverse']) assert.match(text, new RegExp(`applyMutationPipe\\(this\\.http\\.post<[^>]+>+\\(this\\.url \\+ '/${p}'`), `${p} phải qua mutation pipe`);
};
/** Kiểm ô lọc M1 khai `param` = khoá BE (lessons #23). */
const checkFindParams = (text) => {
  for (const key of ['code', 'name']) assert.match(text, new RegExp(`col\\('${key}'[^\\n]*param: '${key}'`), `cột ${key} phải khai param`);
};
/** Kiểm lưới phân bổ là control CON của form footer + luật nhóm ⇒ nút Xác nhận khoá đúng (R-08-11-41). */
const checkAllocGroup = (text) => {
  assert.match(text, /this\.form\.addControl\('alloc', this\.allocForm\)/);
  assert.match(text, /this\.form\.addValidators\(\(\) => allocationGroupError\(this\.summary\)\)/);
  assert.match(text, /this\.form\.setControl\('alloc', group\)/);
};

test('service: lệnh ghi qua applyMutationPipe (không retry); không gọi CRUD / export của khung', () => {
  checkMutationPipe(service);
  for (const [f, text] of all) assert.doesNotMatch(text, /\.service\.(create|edit|delete|export|import)\(/, `${f} gọi CRUD khung`);
});

test('ô lọc M1: khoá FE = thuộc tính lệnh tìm kiếm BE (lessons #23)', () => {
  assert.deepEqual(beProps('PartnerDebtSearchPagedCommand.cs').map(camel).sort(), ['code', 'name']);
  checkFindParams(list);
  assert.deepEqual(beProps('PartnerReceivableSearchPagedCommand.cs').map(camel).sort(), ['onlyOutstanding', 'partnerId']);
  assert.match(debt, /receivables\(\{ partnerId: [^}]*onlyOutstanding: this\.onlyOutstanding/);
});

test('thân lệnh: trường FE = thuộc tính Command BE (đủ, không thừa — lessons #13)', () => {
  assert.deepEqual(ifaceProps('CreatePayload').sort(), beProps('CreatePartnerReceiptCommand.cs').map(camel).sort());
  assert.deepEqual(ifaceProps('ReversePayload').sort(), beProps('ReversePartnerReceiptCommand.cs').map(camel).sort());
  assert.deepEqual(ifaceProps('AllocationInput').sort(), beProps('PartnerReceiptAllocationInput.cs').map(camel).sort());
});

test('lệnh ghi qua sendWithIntent + mustStop; ExpectedDate lấy từ ngày hệ thống lúc mở hộp', () => {
  for (const text of [create, reverse]) {
    assert.match(text, /sendWithIntent\(this\.intent, fingerprintOf\(draft\)/);
    assert.match(text, /mustStop\(this\.destroyed, turn, this\.roleContext\.currentDepartment/);
    assert.doesNotMatch(text, /newIntentId|crypto\.randomUUID/);
  }
  assert.match(create, /buildCreatePayload\(this\.data\.partnerId, [^;]*this\.context\?\.systemDate/);
  assert.match(reverse, /this\.expectedDate = data\.partner\?\.systemDate/);
});

test('ô tiền: type="money" maxDecimals 0 cho Số tiền và mọi ô phân bổ (lessons #18); luật ô dùng isValidAmount / allocationValid', () => {
  assert.equal((createHtml.match(/type="money"[^>]*\[maxDecimals\]="0"/g) ?? []).length, 2);
  assert.match(create, /isValidAmount\(value\)/);
  assert.match(create, /allocationValid\(c\.value, outstanding\)/);
  assert.doesNotMatch(create, /Validators\.maxLength/);
});

test('route partner-receipt + quyền model = bốn hành động của sso-103 (không Export)', () => {
  const routes = read(ROUTES_FILE);
  assert.match(routes, /path: 'partner-receipt',[\s\S]*?partner-receipt\/partner-receipt\.component'\)\.then\(c => c\.PartnerReceiptComponent\)/);
  assert.match(model, /PR_ROLE_ACTIONS = \['Index', 'Detail', 'Create', 'Reverse'\]/);
  const perms = [...controller.matchAll(/AuthorizePermission\("(\w+)"\)/g)].map((x) => x[1]);
  assert.deepEqual([...new Set(perms)].sort(), ['Create', 'Detail', 'Index', 'Reverse']);
  const sql = raw(REPO, 'scripts', 'sql', '2026-12-01_sso-103_partner-receipt.sql');
  for (const a of ['Index', 'Detail', 'Create', 'Reverse']) assert.match(sql, new RegExp(`N'${a}'`), `sso-103 thiếu ${a}`);
  assert.doesNotMatch(sql, /N'Export'/);
});

test('không SCSS riêng, không Excel / Thêm / chip trạng thái / chọn dòng (UI-08-11-2, R-08-11-52)', () => {
  assert.equal(files.some((f) => /\.s?css$/.test(f)), false);
  for (const [f, text] of all) {
    assert.doesNotMatch(text, /exportBtn|importBtn|addBtn|colSelect|statusChips|exportExcel/, `${f}`);
  }
});

test('i18n vi / en cùng bộ khoá; câu lỗi khớp máy chủ', () => {
  const flat = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (typeof v === 'object' ? flat(v, `${p}${k}.`) : [`${p}${k}`]));
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  assert.deepEqual(flat(vi).sort(), flat(en).sort());
  const viKeys = new Set(flat(vi));
  const used = new Set(all.flatMap(([, text]) => [...text.matchAll(/'(partner-receipt\.[\w.]+)'/g)].map((x) => x[1])));
  for (const k of used) assert.ok(viKeys.has(k) || [...viKeys].some((v) => v.startsWith(`${k}.`)), `thiếu khoá ${k}`);
  const t = vi['partner-receipt'];
  assert.ok(rules.includes(`"${t.err.amountZero}"`), 'câu số tiền 0 khớp MsgAmountZero');
  assert.ok(rules.includes(`"${t.err.tooMany}"`), 'câu quá 200 dòng khớp MsgAllocationTooMany');
  assert.ok(rules.includes(`"${t.err.noService}"`), 'câu chưa cấu hình dịch vụ khớp MsgNoPaymentService');
});

test('lưới phân bổ là control con của form footer + luật nhóm ⇒ nút Xác nhận khoá khi vượt / quá 200 / sai', () => {
  checkAllocGroup(create);
});

// ── ĐỘT BIẾN THẬT (lessons #3): mỗi kiểm phải ĐỎ trên văn bản đã phá trong bộ nhớ — chứng minh test không «mù» ──
test('đột biến: đổi khoá param ô lọc / bỏ mutation pipe / tháo lưới khỏi form / bỏ luật nhóm ⇒ kiểm tương ứng ĐỎ', () => {
  const swap = (text, from, to) => {
    assert.ok(text.includes(from), `không tìm thấy chuỗi để đột biến: ${from}`);
    return text.split(from).join(to);
  };
  const cases = [
    [checkFindParams, swap(list, "param: 'code'", "param: 'maDoiTac'")],
    [checkMutationPipe, swap(service, "applyMutationPipe(this.http.post<ApiResponseData<PartnerReceiptSaveResultDTO>>(this.url + '/Reverse'", "applyDefaultPipe(this.http.post<ApiResponseData<PartnerReceiptSaveResultDTO>>(this.url + '/Reverse'")],
    [checkAllocGroup, swap(create, "this.form.addControl('alloc', this.allocForm);", '')],
    [checkAllocGroup, swap(create, 'this.form.addValidators(() => allocationGroupError(this.summary));', '')],
  ];
  for (const [check, mutated] of cases) assert.throws(() => check(mutated), assert.AssertionError);
});
