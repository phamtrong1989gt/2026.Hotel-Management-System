// =============================================================================
// stock-count-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Kiểm kê (#39): NỐI DÂY giữa component / mẫu HTML / service / route / i18n / script SSO và hàm thuần:
//   (1) service: baseUrl, đủ 20 đường dẫn của api.yaml, lệnh ghi qua mutation pipe, KHÔNG Export / Import / Edit chuẩn;
//   (2) M1 / M4: cột theo spec, ô lọc Kho có `param` (lessons #23), chip Count / CountReview, M4 đọc SearchReview + chip mặc định Chờ duyệt, Lập phiếu khoá khi chưa có ngày hệ thống;
//   (3) M3: ĐẾM MÙ (ô tồn / lệch / giá trị lệch đi qua `shown(line)`), Lưu nháp TRƯỚC đổi trang / Ghi phiếu, Ghi phiếu gửi Lines rỗng, Xác nhận dùng confirmItems, ô tiền lỗi khoá (lessons #18), mỗi việc một RequestIntent;
//   (4) M5 + hộp Duyệt / Từ chối: nút khoá theo canApprove / canReject, Duyệt mang approveItems(seen); M6: quyền StockSetting/Edit, UseThreshold luôn gửi;
//   (5) route + RouterLink khớp script sso-113; lối «Kiểm kê» của màn tồn kho #38; quyền FE ⇔ api.yaml ⇔ script; (6) i18n vi/en cùng khoá, mọi khoá đang dùng có thật.
//   Giới hạn: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `STOCK_COUNT_WIRING_DIR`, `STOCK_COUNT_WIRING_ROUTES`, `STOCK_COUNT_WIRING_STOCK`.
//   Chạy: `node --test scripts/tests/stock-count-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.STOCK_COUNT_WIRING_DIR || join(APP, 'features', 'main', 'stock-count');
const ROUTES_FILE = process.env.STOCK_COUNT_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const STOCK_DIR = process.env.STOCK_COUNT_WIRING_STOCK || join(APP, 'features', 'main', 'stock');
const REPO = join(ROOT, '..');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const read = (...p) => code(raw(...p));

const service = read(DIR, 'stock-count.service.ts');
const list = read(DIR, 'stock-count.component.ts');
const listHtml = read(DIR, 'stock-count.component.html');
const review = read(DIR, 'review', 'stock-count-review.component.ts');
const form = read(DIR, 'form', 'stock-count-form.component.ts');
const formHtml = read(DIR, 'form', 'stock-count-form.component.html');
const detail = read(DIR, 'review-detail', 'stock-count-review-detail.component.ts');
const resolve = read(DIR, 'resolve', 'stock-count-resolve.component.ts');
const threshold = read(DIR, 'threshold', 'stock-count-threshold.component.ts');
const model = read(DIR, 'stock-count.model.ts');
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
const leaves = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`]));

test('service: baseUrl, đủ đường dẫn của api.yaml, lệnh ghi qua mutation pipe, không Export / Import', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/StockCount'/);
  for (const p of ['/Count', '/SearchReview', '/CountReview', '/GetById/', '/SearchLines', '/GetFormContext', '/SearchProducts']) assert.ok(service.includes(p), p);
  for (const p of ['/Create', '/SaveDraft', '/AddLine', '/AddAllLines', '/RemoveLine', '/RefreshStock', '/Delete', '/Post', '/ConfirmPost', '/Approve', '/Reject', '/SetThreshold']) {
    assert.match(service, new RegExp(`applyMutationPipe\\(this\\.http\\.post<[^;]+?\\+ '${p}', payload\\)\\)`), p);
  }
  assert.doesNotMatch(service, /\/(Export|Import|Edit|BatchDelete)'/);
});

test('M1: cột theo spec; ô lọc Kho có param; chip Count; Lập phiếu khoá khi chưa có ngày hệ thống; mở từ #38 / NA-27', () => {
  const keys = [...list.matchAll(/\bcol\('([A-Za-z]+)'/g)].map((x) => x[1]);
  assert.deepEqual(keys, ['id', 'countDate', 'warehouseId', 'status', 'reason', 'lineCount', 'diffLineCount', 'createdUser', 'submittedUser', 'resolvedUser', 'createdDate']);
  assert.match(list, /col\('warehouseId', \{[^}]*param: 'warehouseId'/);
  assert.match(list, /col\('countDate', \{[^}]*param: 'date'/);
  assert.match(list, /initStatusChips\([^;]*this\.service\.count\(/);
  assert.match(list, /disabled: this\.noSystemDate/);
  assert.match(list, /prefillOf\(p\)/);
  assert.match(list, /this\.openId = idOrNull\(p\['id'\]\)/);
  assert.match(listHtml, /@case \('warehouseId_find'\)/);
  assert.match(listHtml, /diffText\(element\)/, 'Số dòng lệch «—» khi đếm mù');
  assert.doesNotMatch(list, /colSelect|exportSelected|openImportDialog/);
});

test('M4: đọc SearchReview + CountReview, chip mặc định Chờ duyệt, Đặt ngưỡng theo quyền StockSetting/Edit', () => {
  assert.match(review, /return this\.service\.searchReview\(/);
  assert.match(review, /this\.service\.countReview\(/);
  assert.match(review, /p\['status'\] = \[STOCK_COUNT_STATUS\.PendingApproval\]/);
  assert.match(review, /m\.id === STOCK_SETTING_CONTROLLER/);
  assert.match(review, /a\.actionName === 'Edit'/);
  assert.match(review, /\.\.\.\(this\.canSetThreshold \?/);
});

test('M3: đếm mù ở ô tồn / lệch / giá trị lệch; Lưu nháp trước khi đổi trang và ghi; Ghi phiếu không mang tồn', () => {
  for (const cell of ['qty(line.expectedStock)', 'qty(line.expectedDifference)', 'money(line.differenceValue)']) {
    assert.ok(formHtml.includes(`shown(line) ? ${cell} : '—'`), cell);
  }
  assert.match(form, /shown\(line: StockCountLineDTO\): boolean \{ return stockShown\(line\); \}/);
  // review #39 major 4 / minor 9: đổi trang / ghi lưu nháp NGẦM (saveDraft(true): không nạp lại trang cũ, gán mốc mới ngay); bị chặn ⇒ đặt lại chỉ số trang.
  assert.match(form, /async changePage\([^)]*\): Promise<void> \{\s*if \(this\.invalidEdit\) \{ this\.blockPageChange\(\); return; \}\s*if \(this\.dirty && !\(await this\.saveDraft\(true\)\)\) \{ this\.blockPageChange\(false\); return; \}\s*this\.linePage = event\.pageIndex \+ 1;/);
  assert.match(form, /private blockPageChange\(showNote = true\): void \{[\s\S]*?this\.linePaginator\.pageIndex = this\.linePage - 1;/);
  assert.match(form, /async applyLineFilter\(\): Promise<void> \{\s*if \(this\.invalidEdit\) \{ this\.pageBlocked = true; return; \}\s*if \(this\.dirty && !\(await this\.saveDraft\(true\)\)\) return;/);
  assert.match(form, /async post\(\)[\s\S]*?await this\.saveDraft\(true\)[\s\S]*?const d = this\.detail!;[\s\S]*?postPayload\(d, dateOnly\(d\.systemDate\), \[\], ''\)/, 'Ghi phiếu đọc this.detail SAU lưu ngầm (mốc mới)');
  assert.match(form, /this\.detail = applySavedStamp\(this\.detail, result\.saved\);\s*this\.lines = mergeSavedLines\(this\.lines, lines, this\.edits\);[\s\S]*?if \(!implicit\) this\.reload\(\);/);
  assert.doesNotMatch(form, /await this\.saveDraft\(\)\)/, 'mọi lưu ngầm truyền implicit');
  assert.match(form, /async confirmStock\(\)[\s\S]*?confirmItems\(changed\)[\s\S]*?this\.service\.confirmPost\(/);
  // A-139 (4): ô Số đếm ở chế độ FORM (validator moneyInput của lõi có hiệu lực), mỗi lần gõ đi qua countInputState; ô sai giữ bản sửa cũ.
  assert.match(formHtml, /<ct-money class="input-sm" \[options\]="countOptions\[line\.id\]"/);
  assert.doesNotMatch(formHtml, /<ct-money[^>]*ngModel/);
  assert.match(formHtml, /<form \[formGroup\]="linesForm"/);
  assert.match(form, /new ControlOptions\(\{ form: this\.linesForm, key: 'c' \+ line\.id/);
  assert.match(form, /control\.valueChanges\.subscribe\(\(\) => this\.onCountInput\(line, control\)\)/);
  assert.match(form, /const state = countInputState\(control\.value, control\.errors\);\s*if \(state\.bad\) \{ this\.badInputs\.add\(line\.id\); return; \}/);
  assert.match(form, /return hasInvalidEdit\(this\.edits, this\.badInputs\);/);
  assert.match(form, /for \(let page = 1; page <= STOCK_COUNT_CONFIRM_MAX \/ 100; page\+\+\)/, 'Xác nhận tồn mới đọc hết theo trang (minor 8)');
  const scopes = [...form.matchAll(/this\.newIntent\(`([a-z-]+):\$\{id\}`\)/g)].map((x) => x[1]);
  assert.deepEqual(scopes, ['draft', 'add', 'add-all', 'remove', 'refresh', 'delete', 'post', 'confirm'], 'mỗi việc một ý định');
  assert.match(formHtml, /@if \(editable\(line\)\)/);
});

test('M5 + Duyệt / Từ chối: khoá theo người thứ hai, Duyệt mang tồn hiện tại đã hiện; M6 luôn gửi UseThreshold', () => {
  assert.match(detail, /disabled: !this\.canApprove/);
  assert.match(detail, /disabled: !this\.canReject/);
  assert.match(detail, /items: mode === 'approve' \? approveItems\(this\.seen\) : \[\]/);
  assert.match(detail, /for \(const l of this\.lines\) this\.seen\.set\(l\.id, l\)/);
  assert.match(resolve, /postPayload\(d, dateOnly\(d\.systemDate\), this\.data\.items, ''\), note/);
  assert.match(resolve, /this\.service\.reject\(/);
  assert.match(threshold, /const draft = \{ useThreshold: use, threshold:/);
});

test('route + RouterLink khớp sso-113; lối «Kiểm kê» ở màn tồn kho #38', () => {
  const routes = read(ROUTES_FILE);
  assert.match(routes, /path: 'stock-count',[\s\S]*?import\('\.\/stock-count\/stock-count\.component'\)\.then\(c => c\.StockCountComponent\)/);
  assert.match(routes, /path: 'stock-count\/approve',[\s\S]*?StockCountReviewComponent/);
  const sql = raw(REPO, 'scripts', 'sql', '2026-12-01_sso-113_stock-count.sql');
  assert.match(sql, /\(N'StockCount', 'KHOHANG', N'Kiểm kê', N'[^']+', 2, N'fact_check', N'stock-count', 0, 1\)/);
  const stock = read(STOCK_DIR, 'stock.component.ts');
  assert.match(stock, /rowBtn\('fact_check', \(el: StockInventoryDTO\) => this\.openCount\(el\), \{[^}]*role: this\.countCreateRole/);
  assert.match(stock, /m\.id === 'StockCount'[\s\S]*?a\.actionName === 'Create'\)\?\.hashRole \?\? '__no-role-StockCount-Create__'/, 'nút «Kiểm kê» theo quyền StockCount/Create, fail-closed');
  assert.match(stock, /'stock-count'\], \{ queryParams \}/);
  assert.match(read(STOCK_DIR, 'stock.util.ts'), /STOCK_FIX_ROUTES: readonly string\[\] = \[[^\]]*'stock-count', 'stock-count\/approve'\]/);
});

test('quyền FE ⇔ api.yaml ⇔ script SSO', () => {
  const api = raw(REPO, '_contracts', 'modules', 'StockCount', 'api.yaml');
  const sql = raw(REPO, 'scripts', 'sql', '2026-12-01_sso-113_stock-count.sql');
  const fe = [...model.matchAll(/STOCK_COUNT_ROLE_ACTIONS = \[([^\]]+)\]/g)][0][1].split(',').map((x) => x.trim().replace(/'/g, ''));
  const apiPerms = new Set([...api.matchAll(/permission: ([A-Za-z]+)/g)].map((x) => x[1]));
  for (const p of fe) {
    assert.ok(apiPerms.has(p), `api.yaml thiếu ${p}`);
    assert.match(sql, new RegExp(`\\(N'StockCount', N'${p}'`), `sso-113 thiếu ${p}`);
  }
  assert.match(sql, /\(N'StockSetting', N'Edit'/);
});

test('i18n: vi / en cùng bộ khoá; mọi khoá «stock-count.…» đang dùng có thật', () => {
  assert.deepEqual(leaves(vi).sort(), leaves(en).sort());
  const have = new Set(leaves(vi));
  const files = [];
  const walk = (d) => { for (const n of readdirSync(d)) { const p = join(d, n); if (statSync(p).isDirectory()) walk(p); else if (/\.(ts|html)$/.test(n)) files.push(p); } };
  walk(DIR);
  const used = new Set();
  for (const f of files) for (const mm of readFileSync(f, 'utf8').matchAll(/'stock-count\.([A-Za-z.-]+[A-Za-z])'/g)) used.add(`stock-count.${mm[1]}`);
  const missing = [...used].filter((k) => !have.has(k) && ![...have].some((h) => h.startsWith(`${k}.`)));
  assert.deepEqual(missing, []);
});
