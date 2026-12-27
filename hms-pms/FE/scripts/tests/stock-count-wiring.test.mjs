// =============================================================================
// stock-count-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Kiểm kê (#39): NỐI DÂY giữa component / mẫu HTML / service / route / i18n / script SSO và hàm thuần:
//   (1) service: baseUrl, đường dẫn đang gọi của api.yaml, lệnh ghi qua mutation pipe, KHÔNG Export / Import / Edit chuẩn, KHÔNG còn SearchReview / CountReview (đã gộp danh sách, dev duyệt 2026-12-14);
//   (2) M1 (MỘT danh sách đếm + duyệt): cột theo spec, ô lọc Kho nạp sẵn có `param` (lessons #23), nút dòng Đếm / Duyệt / Xem, mở đúng hộp theo trạng thái (kể cả `?id=`), Đặt ngưỡng theo StockSetting/Edit;
//   (3) M3 màn đếm: ĐẾM MÙ (cột tồn chỉ khi máy chủ đã trả — stockShown), Lưu nháp TRƯỚC đổi chip / tìm / trang / Ghi phiếu, thiếu số đếm thì chỉ ra dòng (L6), Ghi phiếu gửi Lines rỗng, L8 đóng rồi mở màn xem, mỗi việc một RequestIntent;
//   (4) M5 màn xem + hộp Duyệt / Từ chối: lọc Có lệch / Vượt ngưỡng ở máy chủ, nút khoá theo canApprove / canReject, Duyệt mang approveItems(seen); M6: UseThreshold luôn gửi;
//   (5) route + RouterLink khớp script sso-113; lối «Kiểm kê» của màn tồn kho #38; quyền FE ⇔ api.yaml ⇔ script; (6) i18n vi/en cùng khoá, mọi khoá đang dùng có thật.
//   Giới hạn: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `STOCK_COUNT_WIRING_DIR`, `STOCK_COUNT_WIRING_ROUTES`, `STOCK_COUNT_WIRING_STOCK`.
//   Chạy: `node --test scripts/tests/stock-count-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs';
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
const form = read(DIR, 'form', 'stock-count-form.component.ts');
const formHtml = read(DIR, 'form', 'stock-count-form.component.html');
const detail = read(DIR, 'review-detail', 'stock-count-review-detail.component.ts');
const detailHtml = read(DIR, 'review-detail', 'stock-count-review-detail.component.html');
const countLines = read(DIR, 'parts', 'count-lines.component.ts');
const countLinesHtml = read(DIR, 'parts', 'count-lines.component.html');
const viewLines = read(DIR, 'parts', 'count-view-lines.component.ts');
const resolve = read(DIR, 'resolve', 'stock-count-resolve.component.ts');
const threshold = read(DIR, 'threshold', 'stock-count-threshold.component.ts');
const model = read(DIR, 'stock-count.model.ts');
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
const leaves = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`]));

test('service: baseUrl, đường dẫn đang gọi của api.yaml, lệnh ghi qua mutation pipe, không Export / Import / SearchReview', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/StockCount'/);
  for (const p of ['/Count', '/GetById/', '/SearchLines', '/GetFormContext', '/SearchProducts']) assert.ok(service.includes(p), p);
  for (const p of ['/Create', '/SaveDraft', '/AddLine', '/AddAllLines', '/RemoveLine', '/RefreshStock', '/Delete', '/Post', '/ConfirmPost', '/Approve', '/Reject', '/SetThreshold']) {
    assert.match(service, new RegExp(`applyMutationPipe\\(this\\.http\\.post<[^;]+?\\+ '${p}', payload\\)\\)`), p);
  }
  assert.doesNotMatch(service, /\/(Export|Import|Edit|BatchDelete)'/);
  assert.doesNotMatch(service, /SearchReview|CountReview|searchReview|countReview/);
});

test('M1: cột theo spec; ô lọc Kho nạp sẵn có param; chip Count; Lập phiếu khoá khi chưa có ngày hệ thống', () => {
  const keys = [...list.matchAll(/\bcol\('([A-Za-z]+)'/g)].map((x) => x[1]);
  assert.deepEqual(keys, ['id', 'countDate', 'warehouseId', 'status', 'reason', 'lineCount', 'diffLineCount', 'createdUser', 'submittedUser', 'resolvedUser', 'createdDate']);
  assert.match(list, /col\('warehouseId', \{[^}]*type: 'select'[^}]*param: 'warehouseId'/);
  assert.match(list, /col\('countDate', \{[^\n]*findDateRange\(\{ compact: true \}\), param: 'date'/);
  assert.match(list, /initStatusChips\([^;]*this\.service\.count\(/);
  assert.match(list, /disabled: this\.noSystemDate/);
  assert.match(list, /prefillOf\(p\)/);
  assert.match(list, /this\.openId = idOrNull\(p\['id'\]\)/);
  assert.match(listHtml, /diffText\(element\)/, 'Số dòng lệch «—» khi đếm mù');
  assert.doesNotMatch(listHtml, /_find'\)|runSearch|findKey/, 'ô lọc cột là mặc định của lõi');
  assert.doesNotMatch(list, /colSelect|exportSelected|openImportDialog|rowActions/);
});

test('M1 gộp đếm + duyệt: nút dòng theo trạng thái, mở đúng hộp (kể cả ?id=), Đặt ngưỡng theo StockSetting/Edit, không còn màn duyệt riêng', () => {
  assert.equal(existsSync(join(DIR, 'review')), false, 'màn «Duyệt» riêng đã bỏ');
  assert.match(listHtml, /\[actionTemplate\]="actionTpl"/);
  assert.match(listHtml, /'stock-count\.list\.' \+ actionKind\(element\)/);
  assert.match(list, /listActionKind\(row\.status, \{\s*count: this\.hasRole\(this\.roleKey\.Edit\) \|\| this\.hasRole\(this\.roleKey\.Post\), resolve: this\.hasRole\(this\.roleKey\.Approve\) \|\| this\.hasRole\(this\.roleKey\.Reject\),/);
  assert.match(list, /if \(row\.status === STOCK_COUNT_STATUS\.Draft\) this\.openCount\(row\);\s*else this\.openView\(row\);/);
  assert.match(list, /private openById\(id: number\): void \{[\s\S]*?this\.service\.detail\(id\)[\s\S]*?if \(dto\) this\.openRow\(dto\);/, '?id= mở theo trạng thái THẬT');
  assert.match(list, /if \(result === 'view'\) this\.openView\(row\);/, 'L8');
  assert.match(list, /m\.id === STOCK_SETTING_CONTROLLER/);
  assert.match(list, /a\.actionName === 'Edit'/);
  assert.match(list, /\.\.\.\(this\.canSetThreshold \?/);
});

test('M3: đếm mù — cột tồn chỉ khi máy chủ đã trả tồn; Lưu nháp trước khi đổi chip / tìm / trang và ghi', () => {
  assert.match(countLines, /const showStock = this\.lines\.some\(\(l\) => stockShown\(l\)\);/);
  assert.match(countLines, /\.\.\.\(showStock \? \[[\s\S]*?stockShown\(l\) \? l\.expectedStock : null[\s\S]*?stockShown\(l\) \? l\.stockAtPosting : null/);
  assert.match(countLines, /\.\.\.\(showStock \? \[number\('newDiff', [^\n]*stockShown\(l\) && l\.countedQuantity !== null && l\.stockAtPosting !== null/);
  assert.match(form, /private async move\(apply: \(\) => void\): Promise<boolean> \{\s*if \(this\.invalidEdit\) \{ this\.pageBlocked = true; return false; \}\s*if \(this\.dirty && !\(await this\.saveDraft\(true\)\)\) return false;\s*apply\(\);\s*if \(this\.reloading\) this\.reload\(\);\s*else await this\.loadLines\(\);/);
  for (const fn of [/async selectChip\([^{]*\{[^}]*?await this\.moveTo\(/, /async applySearch\([^{]*\{[^}]*?await this\.moveTo\(/, /async changePage\([\s\S]{0,200}?await this\.moveTo\(/]) assert.match(form, fn);
  assert.match(form, /this\.linePaginator\.pageIndex = this\.linePage - 1;/, 'đổi trang bị chặn ⇒ đặt lại chỉ số trang (review #39 minor 9)');
  assert.match(form, /this\.detail = \{ \.\.\.applySavedStamp\(this\.detail, result\.saved\), missingCountLineCount \};\s*this\.lines = mergeSavedLines\(this\.lines, lines, this\.edits\);/, 'lưu ngầm gán mốc MỚI ngay (review #39 major 4)');
  assert.doesNotMatch(form, /await this\.saveDraft\(\)\)/, 'mọi lưu ngầm truyền implicit');
  assert.match(form, /async post\(\)[\s\S]*?await this\.readyToPost\(\)[\s\S]*?const d = this\.detail!;[\s\S]*?postPayload\(d, dateOnly\(d\.systemDate\), \[\], ''\)/, 'Ghi phiếu đọc this.detail SAU lưu ngầm (mốc mới), không mang tồn');
  assert.match(form, /async confirmStock\(\)[\s\S]*?confirmItems\(changed\)[\s\S]*?this\.service\.confirmPost\(/);
  assert.match(form, /for \(let page = 1; page <= STOCK_COUNT_CONFIRM_MAX \/ 100; page\+\+\)/, 'Xác nhận tồn mới đọc hết theo trang (minor 8)');
  const scopes = [...form.matchAll(/this\.newIntent\(`([a-z-]+):\$\{id\}`\)/g)].map((x) => x[1]);
  assert.deepEqual(scopes, ['draft', 'add', 'add-all', 'remove', 'refresh', 'delete', 'post', 'confirm'], 'mỗi việc một ý định');
});

test('M3: ô Số đếm ở chế độ FORM (A-139 (4)); thiếu số đếm không khoá Ghi phiếu (L6); rời Nháp thì đóng, mở màn xem (L8); chọn sản phẩm là thêm (L5)', () => {
  assert.match(countLinesHtml, /<ct-money class="[^"]*" \[options\]="options"/);
  assert.doesNotMatch(countLinesHtml, /<ct-money[^>]*ngModel/);
  assert.match(countLinesHtml, /@if \(countOptions\[row\.id\]; as options\)/);
  assert.match(countLinesHtml, /\[attr\.data-count\]="row\.id" \(keydown\.enter\)="focusNext\(\$event\)"/);
  assert.match(form, /if \(!this\.editable\(line\)\) continue;/, 'chỉ dòng sửa được mới có ô (R-12-04-17)');
  assert.match(form, /new ControlOptions\(\{ form: this\.linesForm, key: 'c' \+ line\.id/);
  assert.match(form, /control\.valueChanges\.subscribe\(\(\) => this\.onCountInput\(line, control\)\)/);
  assert.match(form, /const state = countInputState\(control\.value, control\.errors\);\s*if \(state\.bad\) \{ this\.badInputs\.add\(line\.id\); return; \}/);
  assert.match(form, /return hasInvalidEdit\(this\.edits, this\.badInputs\);/);
  assert.match(form, /if \(this\.invalidEdit\) \{ await this\.revealFormErrors\(this\.linesForm\); return false; \}\s*if \(this\.missing > 0\) \{ await this\.showMissing\(\); return false; \}\s*return this\.saveDraft\(true\);/);
  assert.match(form, /private async showMissing\(\)[\s\S]*?await this\.saveDraft\(true\)[\s\S]*?this\.requireAll = true;\s*this\.filter = 'missing';[\s\S]*?await this\.loadLines\(\)[\s\S]*?await this\.revealFormErrors\(this\.linesForm\);/);
  assert.match(formHtml, /<g-button shape="pill" raised icon="task_alt" \[disabled\]="!canPost"[^>]*\(click\)="post\(\)"/);
  assert.equal([...form.matchAll(/dto\.status !== STOCK_COUNT_STATUS\.Draft\) \{\s*this\.close\('view'\);/g)].length, 1, 'mở phiếu đã rời Nháp ⇒ màn xem');
  assert.match(form, /saved\.status !== STOCK_COUNT_STATUS\.Draft\) \{ this\.close\('view'\); return; \}/);
  assert.match(formHtml, /\(valueChange\)="pickProduct\(\$event\)"/);
  assert.match(form, /async addProduct\([^)]*\): Promise<boolean> \{\s*if \(!this\.detail \|\| \(await this\.blockedByInvalid\(\)\) \|\| !\(await this\.saveDraft\(true\)\)\) return false;/);
});

test('M3: chỉ khoá vùng bảng (ô tìm / chip giữ tiêu điểm); dòng có câu kết quả của máy chủ thì hiện ở bảng đếm', () => {
  assert.doesNotMatch(formHtml, /class="body-modal[^"]*"[^>]*\[attr\.inert\]/);
  assert.equal([...formHtml.matchAll(/\[attr\.inert\]="linesLocked \? '' : null"/g)].length, 2, 'khung rỗng + bảng dòng');
  assert.match(countLinesHtml, /@if \(row\.resultMessage\) \{[^\n]*\{\{ row\.resultMessage \}\}/);
});

test('M5 + Duyệt / Từ chối: lọc ở máy chủ, khoá theo người thứ hai, Duyệt mang tồn hiện tại đã hiện; M6 luôn gửi UseThreshold', () => {
  assert.match(detail, /disabled: !this\.canApprove/);
  assert.match(detail, /disabled: !this\.canReject/);
  assert.match(detail, /items: mode === 'approve' \? approveItems\(this\.seen\) : \[\]/);
  assert.match(detail, /for \(const l of this\.lines\) this\.seen\.set\(l\.id, l\)/);
  assert.match(detail, /return viewLineQuery\(this\.data\.dto\.id, this\.filter, this\.search, this\.linePage, this\.linePageSize\);/);
  assert.match(detail, /dto\.viewDiffLineCount/);
  assert.match(detail, /dto\.overThresholdLineCount/);
  assert.doesNotMatch(detailHtml, /mat-dialog-actions/, 'màn xem không có chân hộp; hành động ở đầu hộp (UI-12-06-1)');
  assert.match(detailHtml, /<app-stock-count-view-lines \[lines\]="lines" \[status\]="detail!\.status"/);
  assert.match(viewLines, /const posted = this\.status === STOCK_COUNT_STATUS\.Posted;/);
  assert.match(resolve, /postPayload\(d, dateOnly\(d\.systemDate\), this\.data\.items, ''\), note/);
  assert.match(resolve, /this\.service\.reject\(/);
  assert.match(threshold, /const draft = \{ useThreshold: use, threshold:/);
});

test('route: danh sách + chuyển hướng stock-count/approve khớp sso-113; lối «Kiểm kê» ở màn tồn kho #38', () => {
  const routes = read(ROUTES_FILE);
  assert.match(routes, /path: 'stock-count',[\s\S]*?import\('\.\/stock-count\/stock-count\.component'\)\.then\(c => c\.StockCountComponent\)/);
  assert.match(routes, /path: 'stock-count\/approve',\s*canActivate: \[[^\n]*parseUrl\(stockCountApproveUrl\(state\.url\)\)\],\s*children: \[\]/);
  assert.doesNotMatch(routes, /StockCountReviewComponent/);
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

// ───────────── Review UX độc lập 2026-12-24 (dev chốt): S6c · S9 · S10 · D5b ─────────────
// Đột biến đã thử 2026-12-24 trên bản sao (STOCK_COUNT_WIRING_DIR / STOCK_COUNT_FE_DIR, đối chứng xanh): dải ngưỡng lại @if (context) · bỏ «—» · bỏ align · bỏ section.g-fg (Lập phiếu, Duyệt) · g-badge · bảng xác nhận bỏ dense / trackBy / align · quay về askConfirm câu dài · đổi dấu «lệch mới» ⇒ mỗi đột biến làm ĐỎ ca của nó.

test('S6c: dải «Ngưỡng duyệt hiện tại» vẽ SẴN (chữ «—» tới khi ngữ cảnh về) — không @if (context) làm danh sách nhảy xuống', () => {
  assert.doesNotMatch(listHtml, /@if \(context\)/);
  assert.match(listHtml, /<div class="g-note g-mb-2" role="status"><mat-icon>tune<\/mat-icon><span class="g-note__body">\{\{ thresholdText \}\}<\/span><\/div>/);
  assert.match(list, /get thresholdText\(\): string \{\s*if \(!this\.context\) return this\.translate\.instant\('stock-count\.review\.thresholdPending'\);/);
  assert.equal(vi['stock-count'].review.thresholdPending, 'Ngưỡng duyệt hiện tại: —');
  assert.ok(en['stock-count'].review.thresholdPending.endsWith('—'));
});

test('S9: cột «Số dòng» và «Số dòng lệch» căn phải', () => {
  assert.match(list, /col\('lineCount', \{ width: '90px', align: 'right',/);
  assert.match(list, /col\('diffLineCount', \{ width: '110px', align: 'right',/);
});

test('S10: ba hộp ghi (Lập phiếu · Đặt ngưỡng · Duyệt / Từ chối) bọc ô nhập trong section.g-fg; nhãn «Quá ngày» là g-status, không g-badge tự dựng', () => {
  for (const [name, html, inside] of [
    ['Lập phiếu', read(DIR, 'create', 'stock-count-create.component.html'), ['controlOptions.warehouseId', 'controlOptions.reason']],
    ['Đặt ngưỡng', read(DIR, 'threshold', 'stock-count-threshold.component.html'), ['controlOptions.useThreshold', 'controlOptions.threshold']],
    ['Duyệt / Từ chối', read(DIR, 'resolve', 'stock-count-resolve.component.html'), ['controlOptions.note']],
  ]) {
    const section = html.match(/<section class="g-fg">([\s\S]*?)<\/section>/)?.[1] ?? '';
    for (const key of inside) assert.ok(section.includes(key), `${name}: ${key} phải nằm trong section.g-fg`);
  }
  assert.doesNotMatch(listHtml, /g-badge/);
  assert.doesNotMatch(detailHtml, /g-badge/);
  assert.match(listHtml, /class="g-status g-status--sm g-status--warn[^"]*"><mat-icon aria-hidden="true">schedule<\/mat-icon>\{\{ 'stock-count\.review\.overdue' \| translate \}\}/);
  assert.match(detailHtml, /class="g-status g-status--sm g-status--warn" title-suffix>[\s\S]*?stock-count\.review\.overdue/);
});

test('D5b: «Xác nhận tồn mới và ghi lại» mở hộp RIÊNG có g-simple-table dense + trackBy theo Id dòng, năm cột, số căn phải — không còn câu dài bốn số', () => {
  const confirmTs = read(DIR, 'confirm', 'stock-count-confirm.component.ts');
  const confirmHtml = read(DIR, 'confirm', 'stock-count-confirm.component.html');
  assert.match(form, /async confirmStock\(\)[\s\S]*?const ok = await this\.askStockChanges\(confirmRows\(changed\)\);/);
  assert.doesNotMatch(form, /stock-count\.confirm\.row/);
  assert.match(read(DIR, 'stock-count.write-base.ts'), /askStockChanges\(rows: readonly StockCountConfirmRow\[\]\)[\s\S]*?this\.dialog\.open\(StockCountConfirmComponent, \{ data: \{ rows \}/);
  assert.match(confirmHtml, /<g-simple-table \[columns\]="columns" \[rows\]="rows" \[trackBy\]="trackBy" caption="stock-count\.confirm\.caption" dense \/>/);
  assert.match(confirmTs, /readonly trackBy = \(_: number, row: StockCountConfirmRow\): number => row\.id;/);
  const keys = [...confirmTs.matchAll(/\{ key: '(\w+)', label: '(stock-count\.confirm\.col\.\w+)'([^}]*)\}/g)];
  assert.deepEqual(keys.map((k) => k[1]), ['productName', 'expected', 'atPosting', 'counted', 'diff']);
  for (const k of keys.slice(1)) assert.match(k[3], /align: 'end'/, `cột ${k[1]} căn phải`);
  assert.deepEqual(Object.keys(vi['stock-count'].confirm.col), ['product', 'expected', 'atPosting', 'counted', 'diff']);
  assert.deepEqual(Object.keys(en['stock-count'].confirm.col), Object.keys(vi['stock-count'].confirm.col));
  assert.match(confirmHtml, /\(click\)="cancel\(\)"/);
  assert.match(confirmTs, /confirm\(\): void \{ this\.dialogRef\.close\(true\); \}/);
  assert.match(confirmTs, /cancel\(\): void \{ this\.dialogRef\.close\(false\); \}/);
});
