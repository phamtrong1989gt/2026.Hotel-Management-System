// =============================================================================
// einvoice-tax-rate-map-wiring.test.mjs — NỐI DÂY của màn «Ánh xạ mức thuế» (module #33, F-09-05): service, quyền khớp script SSO, lưới không phân trang, khung chưa ánh xạ
// (mức lạ không có nút — A-100), mã theo ý định của bốn lệnh ghi, hộp + xác nhận xoá, route, i18n.
// Giới hạn: đọc chuỗi — KHÔNG dựng component / gọi BE / xem trình duyệt.
// Đột biến thử trên BẢN SAO: đặt `EINVOICE_TAX_RATE_MAP_WIRING_DIR` (thư mục module), `EINVOICE_TAX_RATE_MAP_WIRING_ROUTES`.
// Chạy: `node --test scripts/tests/einvoice-tax-rate-map-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.EINVOICE_TAX_RATE_MAP_WIRING_DIR || join(APP, 'features', 'main', 'einvoice-tax-rate-map');
const ROUTES_FILE = process.env.EINVOICE_TAX_RATE_MAP_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const SQL = join(ROOT, '..', 'scripts', 'sql', '2026-11-28_sso-089_einvoice-provider.sql');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const read = (...p) => code(raw(...p));

const model = read(DIR, 'einvoice-tax-rate-map.model.ts');
const service = read(DIR, 'einvoice-tax-rate-map.service.ts');
const page = read(DIR, 'einvoice-tax-rate-map.component.ts');
const pageHtml = read(DIR, 'einvoice-tax-rate-map.component.html');
const dialog = read(DIR, 'edit', 'einvoice-tax-rate-map-edit.component.ts');
const dialogHtml = read(DIR, 'edit', 'einvoice-tax-rate-map-edit.component.html');
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));

const leaves = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`]));
function body(source, signature) {
  const start = source.indexOf(signature);
  assert.ok(start >= 0, `không thấy ${signature}`);
  const open = source.indexOf('{', start + signature.length - 1);
  let depth = 0;
  for (let i = open; i < source.length; i++) {
    if (source[i] === '{') depth++;
    else if (source[i] === '}' && --depth === 0) return source.slice(open, i + 1);
  }
  throw new Error(`không khớp ngoặc ${signature}`);
}
const before = (text, a, b) => { assert.ok(text.indexOf(a) >= 0, a); assert.ok(text.indexOf(b) >= 0, b); assert.ok(text.indexOf(a) < text.indexOf(b), `${a} phải đứng trước ${b}`); };

test('service: baseUrl, năm đường dẫn; lệnh ghi qua mutation pipe; xoá mang requestId trên tham số', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/EInvoiceTaxRateMap'/);
  for (const path of ['/GetOverview', '/CreateEInvoiceTaxRateMap', '/Edit', '/Delete/', '/SeedDefault']) assert.ok(service.includes(path), path);
  assert.match(service, /applyMutationPipe\(this\.http\.delete<[^;]+?\+ '\/Delete\/' \+ id, \{ params \}\)\)/);
  assert.match(service, /new HttpParams\(\)\.set\('requestId', requestId\)/);
  assert.match(service, /'\/SeedDefault', \{ requestId \}\)\)/);
  assert.match(service, /applyMutationPipe\(this\.http\.post<[^;]+?'\/CreateEInvoiceTaxRateMap', payload\)\)/);
});

test('quyền khớp script SSO, fail-closed; mỗi nút theo đúng quyền', () => {
  const actions = [...raw(SQL).matchAll(/\(N'EInvoiceTaxRateMap', N'([A-Za-z]+)'/g)].map((x) => x[1]);
  assert.deepEqual(actions, ['Index', 'Create', 'Edit', 'Delete', 'SeedDefault']);
  assert.match(model, /EINVOICE_TAX_RATE_MAP_ROLE_ACTIONS = \['Index', 'Create', 'Edit', 'Delete', 'SeedDefault'\]/);
  assert.match(page, /for \(const a of EINVOICE_TAX_RATE_MAP_ROLE_ACTIONS\) this\.roleKey\[a\] \?\?= `__no-role-\$\{a\}__`/);
  assert.match(page, /moduleName = 'EInvoiceTaxRateMap'/);
  assert.match(page, /pageBtn\('add', this\.t\('add'\), \(\) => this\.openMap\(null\), \{ role: this\.roleKey\.Create, primary: true \}\)/);
  assert.match(page, /pageBtn\('playlist_add'[^\n]*role: this\.roleKey\.SeedDefault, show: !!this\.overview\?\.canSeedDefault, disabled: this\.seeding/);
  assert.match(page, /editRow\(\(el: EInvoiceTaxRateMapDTO\) => this\.openMap\(el\), this\.roleKey\.Edit\)/);
  assert.match(body(page, 'openMap(row'), /if \(row \? !\(this\.hasRole\(this\.roleKey\.Edit\) \|\| this\.hasRole\(this\.roleKey\.Delete\)\) : !this\.canCreate\) return;/);
  assert.match(page, /get canSeed\(\): boolean \{ return !!this\.overview\?\.canSeedDefault && this\.hasRole\(this\.roleKey\.SeedDefault\); \}/);
  assert.match(dialogHtml, /\[roleEdit\]="isEdit \? data\.roleKey\.Edit : data\.roleKey\.Create" \[roleDelete\]="isEdit \? data\.roleKey\.Delete : ''"/);
});

test('lưới: đọc GetOverview (phong bì lỗi ⇒ trạng thái lỗi), không phân trang / hàng tìm / chọn dòng / Excel, không sắp', () => {
  const api = body(page, 'override searchPageApi(): Observable<any>');
  assert.match(api, /this\.service\.overview\(\)/);
  assert.match(api, /if \(!overview\) throw new Error/);
  assert.match(api, /data: overview\.items, totalRecord: overview\.items\.length, page: 1/);
  const keys = [...page.matchAll(/\bcol\('([A-Za-z]+)', \{([^}]*)\}/g)];
  assert.deepEqual(keys.map((x) => x[1]), ['taxRate', 'taxRateType', 'createdDate', 'updatedDate']);
  for (const [, key, opts] of keys) assert.match(opts, /sortable: false/, key);
  // «Loại thuế suất» là pill XÁM của lõi (cellPill, có icon — UL25), KHÔNG vẽ tay `.g-badge` và không khai bề rộng (lõi tự tính — UL27); chữ dịch LÚC VẼ qua textKey.
  assert.match(keys.find((x) => x[1] === 'taxRateType')[2], /^\s*sortable: false, cell: cellPill\(EINVOICE_TAX_RATE_TYPE_PILL\)\s*$/);
  assert.doesNotMatch(pageHtml, /g-badge|taxRateType/);
  const pills = readFileSync(join(DIR, 'einvoice-tax-rate-map.pills.ts'), 'utf8');
  const entries = [...code(pills).matchAll(/\b(\d): \{ text: '([^']+)', textKey: 'einvoice-tax-rate-map\.type\.(\d)', icon: '([a-z_]+)', color: 'muted' as const \}/g)];
  assert.deepEqual(entries.map((e) => e[1]), ['0', '1', '2', '3', '4', '5']);
  for (const [, id, text, keyId] of entries) {
    assert.equal(keyId, id, `textKey của loại ${id} trỏ nhầm loại`);
    assert.equal(text, vi['einvoice-tax-rate-map'].type[id], `chữ mặc định của pill loại ${id} lệch bản dịch vi`);
  }
  assert.doesNotMatch(page, /colSelect|find:|exportBtn|importBtn|bulk/);
  assert.doesNotMatch(pageHtml, /mat-paginator|g-table-footer/);
  assert.match(pageHtml, /\[isShowFindRow\]="false"/);
  assert.match(pageHtml, /<g-table-template\b[^>]*\sfitContent[\s>]/, 'lưới cao theo nội dung — trang không cuộn dọc vì khung cố định 700px');
  // Đầu trang chỉ có «Thêm» và «Thêm ba mức phổ biến» — không nút Tải lại riêng (lưới lõi đã có), không nút lạ nào khác.
  assert.deepEqual([...page.matchAll(/\bpageBtn\('([A-Za-z_]+)'/g)].map((x) => x[1]), ['add', 'playlist_add']);
  assert.doesNotMatch(page, /icon: 'refresh'|t\('reload'\)/);
});

test('khung «chưa ánh xạ» đứng TRÊN lưới; mức lạ chỉ có chữ «Sửa tay», không nút; mức ánh xạ được mới có nút (khi có quyền Create) và điền sẵn mức', () => {
  before(pageHtml, 'einvoice-tax-rate-map.unmappedTitle', '<g-table-template');
  assert.match(pageHtml, /<g-simple-table class="pms-table-bordered"[^>]*\[columns\]="unmappedColumns" \[rows\]="overview\.unmapped" \[trackBy\]="trackUnmapped" caption="einvoice-tax-rate-map\.unmappedCaption">/);
  assert.doesNotMatch(pageHtml, /<table\b/);
  assert.match(page, /key: 'transactionCount', label: 'einvoice-tax-rate-map\.transactionCount', type: 'number'/, 'số giao dịch có phân cách nghìn, canh phải');
  // Lần nạp đầu giữ chỗ cho thẻ (lưới không nhảy); đọc hỏng thì bỏ khung chờ.
  assert.match(pageHtml, /\} @else if \(!loadFailed\) \{\s*<section class="g-card g-card--titled" aria-busy="true">[\s\S]*?<g-skeleton /);
  assert.match(body(page, 'override searchPageApi(): Observable<any>'), /this\.loadFailed = false;/);
  assert.match(page, /tap\(\{ error: \(\) => \{ this\.loadFailed = true;/);
  assert.match(page, /imports: \[SharedModule, GEmptyStateComponent, GSkeletonComponent\]/);
  assert.match(pageHtml, /@if \(!row\.canMap\) \{\s*<span class="g-text--muted">\{\{ 'einvoice-tax-rate-map\.editByHand' \| translate \}\}<\/span>\s*\} @else if \(canCreate\) \{\s*<g-button [^>]*\(click\)="openMap\(null, row\.taxRate\)"/);
  assert.equal([...pageHtml.matchAll(/openMap\(null, row\.taxRate\)/g)].length, 1);
  assert.match(body(page, 'openMap(row'), /command: row \? \{ id: row\.id \} : null, presetRate/);
});

test('«Thêm ba mức phổ biến»: chặn bấm đôi, mã theo ý định lấy trước khi gửi, khép / bỏ theo kết cục, ERR-DUP không bao giờ báo «đã thêm»', () => {
  const seed = body(page, 'seed(): void');
  assert.match(seed, /if \(this\.seeding \|\| !this\.hasRole\(this\.roleKey\.SeedDefault\)\) return;/);
  before(seed, 'intent.next(SEED_FINGERPRINT)', 'this.service.seedDefault(attempt.requestId)');
  assert.match(seed, /if \(outcome\.settled\) intent\.settle\(attempt\.requestId\);\s*else if \(outcome\.rejected\) intent\.reject\(attempt\.requestId\);/);
  assert.match(seed, /if \(outcome\.duplicate\) this\.gSnack\.warn\(\{ title: this\.t\('seedRecorded'\) \}\);\s*else if \(outcome\.ok\) this\.gSnack\.success/, 'ERR-DUP luôn là cảnh báo, không toast thành công nêu mức');
  assert.doesNotMatch(page, /isSameDuplicate/);
  assert.match(page, /pendingKey\(this\.modulePrefix, this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment, 'seed'\)/);
  assert.match(body(page, 'protected override onContextChanged('), /this\.seedIntent = this\.newSeedIntent\(\);/);
});

test('hộp: hai ô, loại không chọn sẵn, mức khoá khi sửa; mã lưu và mã xoá RIÊNG, theo người dùng + khách sạn; ERR-DUP luôn giữ hộp + nạp lại; đóng giữa lúc gửi vẫn nạp lại', () => {
  assert.match(dialog, /taxRateType: \[row\?\.taxRateType \?\? null, \[Validators\.required\]\]/);
  // Loại lọc theo mức: lọc ngay lúc mở (trước khi footer chụp giá trị lúc tạo) và mỗi lần đổi mức; «Lưu và thêm mới» bỏ trống mức.
  before(body(dialog, 'ngOnInit(): void'), 'this.syncTypes();', 'valueChanges.subscribe(() => this.syncTypes())');
  const sync = body(dialog, 'private syncTypes(): void');
  assert.match(sync, /allowedTaxRateTypes\(this\.form\.getRawValue\(\)\.taxRate\)/);
  assert.match(sync, /pickTaxRateType\(allowed, type\.value\)/);
  assert.match(body(dialog, 'afterResetForNext(): void'), /this\.form\.get\('taxRate'\)!\.reset\(null\);/);
  assert.match(body(dialog, 'ngOnDestroy(): void'), /this\.rateSub\?\.unsubscribe\(\);/);
  assert.match(dialog, /isTaxRateUnmappable\(c\.value\)/);
  assert.match(dialog, /if \(row\) this\.form\.get\('taxRate'\)!\.disable/);
  assert.match(dialog, /this\.saveIntent = this\.newIntent\(row \? `edit:\$\{row\.id\}` : 'create'\);\s*this\.removeIntent = this\.newIntent\(`delete:\$\{row\?\.id \?\? 0\}`\);/);
  assert.match(dialog, /pendingKey\('einvoice-tax-rate-map', this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment, scope\)/);
  const send = body(dialog, 'private async send(): Promise<any>');
  before(send, 'this.saveIntent.next(', 'this.service.createMap(');
  assert.match(send, /if \(outcome\.settled\) this\.saveIntent\.settle\(attempt\.requestId\);\s*else if \(outcome\.rejected\) this\.saveIntent\.reject\(attempt\.requestId\);/);
  assert.match(send, /if \(outcome\.duplicate\) \{\s*this\.data\.onRecorded\?\.\(\);\s*this\.topNote = \{ tone: 'warn', text: this\.t\('duplicateCheck'\) \};\s*return null;\s*\}/);
  before(send, 'if (outcome.duplicate)', 'if (outcome.ok) return result?.item ? { ...saved, data: result.item } : saved;');
  // Sửa mà loại giữ nguyên: không báo «đã đổi».
  assert.match(send, /const unchanged = !!row && payload\.taxRateType === row\.taxRateType;/);
  assert.match(send, /this\.t\(unchanged \? 'unchanged' : row \? 'edited' : 'added'/);
  // A-145: mốc đọc ở LÚC GỬI từ `data.dto` hiện tại; «Lưu» giữ hộp trả BẢN GHI (item) để footer thay data.dto bằng bản có mốc mới; ERR-STATE ⇒ nạp lại dòng vào hộp.
  assert.match(send, /const row = this\.data\.dto;[\s\S]*?buildEditPayload\(row, raw, ''\)/);
  assert.match(send, /if \(outcome\.code === EINVOICE_TAX_RATE_MAP_CODES\.ErrState && row\) \{\s*[\s\S]*?await this\.reloadRow\(row\.id, /);
  const reload = body(dialog, 'private async reloadRow(id: number, message: string): Promise<void>');
  assert.match(reload, /this\.service\.getById\(id\)/);
  assert.match(reload, /if \(this\.destroyed\) return;/);
  assert.match(reload, /this\.data\.dto = fresh;\s*this\.form\.patchValue\(\{ taxRateType: fresh\.taxRateType \}\);/);
  assert.equal(model.match(/ErrState: 'ERR-STATE'/)?.length, 1);
  assert.match(model, /expectedUpdatedDate: string \| null;/);
  assert.doesNotMatch(dialog, /isSameDuplicate/);
  assert.match(send, /saveIntent.reject\(attempt\.requestId\);[\s\S]*?if \(this\.destroyed\) \{\s*if \(outcome\.ok\) this\.data\.onRecorded\?\.\(\);\s*return null;\s*\}\s*if \(outcome\.duplicate\)/);
  assert.match(body(dialog, 'ngOnDestroy(): void'), /this\.destroyed = true;/);
  assert.match(body(dialog, 'override deleteApi = (done: (res: any) => void): void =>'), /this\.saving = false;\s*if \(this\.destroyed\) \{\s*if \(outcome\.ok\) this\.data\.onRecorded\?\.\(\);\s*return;\s*\}/);
  assert.match(dialog, /if \(!this\.form\.valid\) return this\.errorResult/);
  assert.match(dialogHtml, /\[attr\.inert\]="saving \? '' : null"/);
  assert.match(dialogHtml, /\[maxDecimals\]="4"/);
  assert.match(dialogHtml, /@if \(zeroRate\)/);
  // Mức khoá khi Sửa: chữ chỉ đọc (ct-info), KHÔNG dựng ô khoá — theme lõi tô ô khoá giống hệt ô sửa được; Thêm vẫn là ô tiền.
  assert.match(dialogHtml, /@if \(isEdit\) \{\s*<ct-info layout="stacked" \[options\]="rateInfo" \/>\s*\} @else \{\s*<ct-field type="money" \[options\]="controlOptions\.taxRate"/);
  // Chữ dựng sẵn (dòng «Mức thuế» chỉ đọc, tên loại) dựng ở ngOnInit và DỰNG LẠI khi đổi ngôn ngữ lúc hộp đang mở; thôi theo dõi khi đóng.
  const build = body(dialog, 'private buildRateInfo(): void');
  assert.match(build, /this\.rateInfo = row \? \[\{ label: `\$\{this\.modulePrefix\}\.taxRate`, value: formatRate\(row\.taxRate\)[^\]]*hint: this\.t\('taxRateLockedNote'\)[^\]]*\] : \[\];/);
  before(body(dialog, 'ngOnInit(): void'), 'this.buildRateInfo();', 'this.translate.onLangChange.subscribe(');
  assert.match(body(dialog, 'ngOnInit(): void'), /this\.langSub = this\.translate\.onLangChange\.subscribe\(\(\) => \{ this\.syncTypes\(\); this\.buildRateInfo\(\); this\.cdr\.markForCheck\(\); \}\);/);
  assert.match(body(dialog, 'ngOnDestroy(): void'), /this\.langSub\?\.unsubscribe\(\);/);
  assert.match(dialog, /get rateNote\(\): string \{ return this\.t\('taxRateNote'\); \}/);
  // UL22 (lõi 2026-11-30): hộp thêm / sửa đủ nút của lõi — KHÔNG ẩn nút phụ, nhãn nút chính mặc định (bỏ saveLabel «Lưu» cũ).
  assert.doesNotMatch(dialogHtml, /hideSaveNew|saveLabel/);
  assert.match(dialogHtml, /<g-dialog-footer\b[^>]*\[saveApi\]="saveApi"/);
  assert.match(body(dialog, 'protected override onContextChanged('), /change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(\)/);
});

test('xoá: hỏi xác nhận của footer (câu hỏi + hậu quả), mã xoá lấy trước khi gửi, thành công / không còn dòng thì đóng, bị từ chối giữ hộp', () => {
  assert.match(dialogHtml, /\[deleteApi\]="deleteApi" \[confirmMessage\]="deleteMessage"/);
  assert.match(dialog, /return `\$\{this\.t\('deleteTitle', \{ rate: formatRate\(this\.data\.dto\?\.taxRate\) \}\)\}\\n\$\{this\.t\('deleteMessage'\)\}`;/);
  const remove = body(dialog, 'override deleteApi = (done: (res: any) => void): void =>');
  before(remove, 'this.removeIntent.next(deleteFingerprint(row.id))', 'this.service.removeMap(row.id, attempt.requestId)');
  assert.match(remove, /if \(outcome\.settled\) this\.removeIntent\.settle\(attempt\.requestId\);\s*else if \(outcome\.rejected\) this\.removeIntent\.reject\(attempt\.requestId\);/);
  assert.match(remove, /if \(outcome\.ok\) \{\s*done\(\(\) => \{ this\.gSnack\.success/);
  assert.match(remove, /EINVOICE_TAX_RATE_MAP_CODES\.NotFound\) \{\s*done\(\(\) => \{ this\.gSnack\.warn\(\{ title: outcome\.message \}\); this\.close\(res\); \}\);/);
  assert.match(remove, /\} else \{\s*done\(res\);/);
  assert.match(remove, /error: \(\) => \{ this\.saving = false; done\(null\);/);
});

test('route + RouterLink khớp script SSO', () => {
  assert.match(read(ROUTES_FILE), /path: 'einvoice-tax-rate-map',\s*loadComponent: \(\) => import\('\.\/einvoice-tax-rate-map\/einvoice-tax-rate-map\.component'\)\.then\(c => c\.EInvoiceTaxRateMapComponent\)/);
  assert.match(raw(SQL), /N'einvoice-tax-rate-map'/);
});

test('i18n: vi / en cùng khoá; đủ khoá dùng; sáu loại thuế suất và câu đúng tệp chức năng', () => {
  assert.deepEqual(leaves(vi).sort(), leaves(en).sort());
  const have = new Set(leaves(vi));
  const all = [page, pageHtml, dialog, dialogHtml].join('\n');
  const used = new Set([
    ...[...all.matchAll(/'(einvoice-tax-rate-map\.[A-Za-z0-9.]+[A-Za-z0-9])'/g)].map((x) => x[1]),
    ...[...(page + dialog).matchAll(/\bthis\.t\('([A-Za-z0-9.]+[A-Za-z0-9])'/g)].map((x) => `einvoice-tax-rate-map.${x[1]}`),
  ]);
  for (const key of used) assert.ok(have.has(key), key);
  for (let i = 0; i < 6; i++) assert.ok(have.has(`einvoice-tax-rate-map.type.${i}`), `type.${i}`);
  for (const key of ['title', 'helpTitle', 'helpBody', 'taxRate', 'taxRateType', 'createdDate', 'updatedDate', 'edited', 'added', 'unchanged', 'unmappedCaption', 'taxRateLockedNote', 'taxRateNote']) assert.ok(have.has(`einvoice-tax-rate-map.${key}`), key);
  const t = vi['einvoice-tax-rate-map'];
  assert.deepEqual(Object.values(t.type), ['0%', '5%', '8%', '10%', 'Không chịu thuế', 'Không kê khai, không nộp thuế']);
  // Không hiện tên kỹ thuật của loại thuế trên màn (cả hai ngôn ngữ).
  for (const bundle of [vi, en]) assert.doesNotMatch(JSON.stringify(bundle), /Percent\d|KCT_|KKKNT_/);
  assert.equal(t.taxRateUnmappable, 'Mức thuế chỉ nhận 0, 5, 8 hoặc 10');
  assert.equal(t.deleteMessage, 'Hoá đơn đã ký không đổi. Nháp có dòng thuộc mức này sẽ bị chặn lập và ký cho tới khi thêm lại ánh xạ.');
  assert.equal(t.editByHand, 'Sửa tay trên hoá đơn');
});
