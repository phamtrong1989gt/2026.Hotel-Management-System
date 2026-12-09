// =============================================================================
// stock-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Kho #38: NỐI DÂY giữa component / mẫu HTML / service / route / i18n và hàm thuần, đối chiếu MÃ BE thật:
//   (1) service ↔ api.yaml + StockController: đủ 13 endpoint, lệnh ghi qua mutation pipe, KHÔNG create / edit / delete / export;
//   (2) quyền: StockController = Index · Detail · Receive = STOCK_ROLE_ACTIONS = script sso-106; route `stock` = RouterLink; bốn route trỏ đúng component;
//   (3) ô lọc `param` (lessons #23) ⊂ thuộc tính lệnh tìm của BE; khoá `<cột>_find` khớp lõi; chip M1 gọi CountInventory, chip M2 gọi Count;
//   (4) M4: RequestIntent dùng chung (ghi lần chờ TRƯỚC khi gửi, khép khi settled, bỏ khi rejected), ERR-DUP qua isSameDuplicate, dừng sau await (lessons #25), chặn Lưu tới khi tải xong (#27),
//       thân lệnh ĐỦ trường = ReceiveStockCommand (#13), ô số mang moneyInput 3 lẻ (#18); (5) DTO / enum FE = BE; (6) i18n vi/en cùng khoá, đủ khoá mã dùng, câu lỗi KHỚP máy chủ;
//   (7) lối sửa của BE (`LedgerLink` / `InventoryLink`) trỏ route có thật; KHÔNG Excel / Lịch sử / chọn dòng.
//   Vì sao đọc chuỗi: cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó». Giới hạn: KHÔNG dựng component / gọi BE / xem trình duyệt.
//   Đột biến thử trên BẢN SAO ngoài cây git: đặt `STOCK_WIRING_DIR` (thư mục module FE), `STOCK_WIRING_ROUTES` (main.routes.ts).
//   Chạy: `node --test scripts/tests/stock-wiring.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.STOCK_WIRING_DIR || join(APP, 'features', 'main', 'stock');
const ROUTES_FILE = process.env.STOCK_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const REPO = join(ROOT, '..');
const BE = join(REPO, 'BE', 'Modules', 'App.Modules.PMS');
const SPEC = join(REPO, '_contracts', 'modules', 'Stock');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const read = (...p) => code(raw(...p));

const service = read(DIR, 'stock.service.ts');
const model = read(DIR, 'stock.model.ts');
const util = read(DIR, 'stock.util.ts');
const m1 = read(DIR, 'stock.component.ts');
const m1Html = read(DIR, 'stock.component.html');
const m2 = read(DIR, 'movement', 'stock-movement.component.ts');
const m2Html = read(DIR, 'movement', 'stock-movement.component.html');
const m3 = read(DIR, 'movement-detail', 'stock-movement-detail.component.ts');
const m3Html = read(DIR, 'movement-detail', 'stock-movement-detail.component.html');
const m4 = read(DIR, 'receive', 'stock-receive-form.component.ts');
const m4Html = read(DIR, 'receive', 'stock-receive-form.component.html');
const m5 = read(DIR, 'reconciliation', 'stock-reconciliation.component.ts');
const m5Html = read(DIR, 'reconciliation', 'stock-reconciliation.component.html');
const m6 = read(DIR, 'reconciliation-detail', 'stock-reconciliation-detail.component.ts');
const m7 = read(DIR, 'integrity', 'stock-integrity.component.ts');
const m7Html = read(DIR, 'integrity', 'stock-integrity.component.html');
const m8 = read(DIR, 'integrity-detail', 'stock-integrity-detail.component.ts');
const tabs = read(DIR, 'parts', 'stock-tabs.component.ts');
const routes = read(ROUTES_FILE);
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
const controller = raw(BE, 'Controllers', 'StockController.cs');

const leaves = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`]));
/** Thuộc tính public của một lớp C# (camelCase). */
const csProps = (file) => [...raw(file).matchAll(/public\s+(?!class\b|enum\b|interface\b|static\b|async\b|override\b)[\w<>?,[\]]+\s+(\w+)\s*(?:\{|\r?\n\s*\{)/g)].map((x) => x[1].charAt(0).toLowerCase() + x[1].slice(1));
/** Trường của một interface TS trong stock.model.ts. */
const tsFields = (name) => {
  const body = new RegExp(`export interface ${name}(?: extends (\\w+))? \\{([\\s\\S]*?)\\n\\}`).exec(model);
  assert.ok(body, `thiếu interface ${name}`);
  const own = [...body[2].matchAll(/^\s+(\w+)\??:/gm)].map((x) => x[1]);
  return body[1] ? [...tsFields(body[1]), ...own] : own;
};
/** Giá trị số của enum C# theo tên thành viên. */
const csEnum = (file, name) => {
  const block = new RegExp(`enum ${name}[^{]*\\{([\\s\\S]*?)\\}`).exec(raw(file));
  assert.ok(block, `thiếu enum ${name}`);
  return Object.fromEntries([...block[1].matchAll(/(\w+)\s*=\s*(\d+)/g)].map((x) => [x[1], Number(x[2])]));
};
/** Các khoá i18n `stock.xxx` viết NGUYÊN VĂN trong mã (bỏ khoá ghép bằng `${`). */
const usedKeys = (...texts) => [...new Set(texts.flatMap((t) => [...t.matchAll(/['"`](stock\.[A-Za-z0-9.-]+)['"`]/g)].map((x) => x[1])))].filter((k) => !k.endsWith('.'));

test('service: baseUrl + đủ endpoint của api.yaml ↔ StockController; lệnh ghi qua mutation pipe; không create / edit / delete / export', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/Stock'/);
  const actions = [...raw(SPEC, 'api.yaml').matchAll(/^\s+- action: (\w+)/gm)].map((x) => x[1]);
  assert.equal(actions.length, 13, 'api.yaml khai 13 endpoint');
  const httpRoutes = [...controller.matchAll(/\[Http(?:Get|Post)\("(\w+)/g)].map((x) => x[1]);
  assert.deepEqual([...httpRoutes].sort(), [...actions].sort(), 'controller = api.yaml');
  for (const a of actions.filter((x) => x !== 'SearchPaged')) assert.ok((service + model).includes(`/${a}`), `service / model thiếu /${a}`);
  assert.match(service, /extends BaseCrudService</, 'SearchPaged lấy từ BaseCrudService');
  assert.match(service, /applyMutationPipe\(this\.http\.post<[^;]+?\+ '\/Receive', payload\)\)/);
  assert.doesNotMatch(service, /\/(Edit|Delete|Export|BatchDelete|Import|Create)\b/);
});

test('quyền: controller = Index · Detail · Receive = STOCK_ROLE_ACTIONS = script sso-106; route `stock` = RouterLink; bốn route trỏ component có thật', () => {
  const perms = [...new Set([...controller.matchAll(/AuthorizePermission\("(\w+)"\)/g)].map((x) => x[1]))].sort();
  assert.deepEqual(perms, ['Detail', 'Index', 'Receive']);
  assert.match(model, /STOCK_ROLE_ACTIONS = \['Index', 'Detail', 'Receive'\] as const/);
  const sso = raw(REPO, 'scripts', 'sql', '2026-12-01_sso-106_stock.sql');
  for (const a of perms) assert.match(sso, new RegExp(`\\(N'Stock', N'${a}'`), `script thiếu ${a}`);
  assert.match(sso, /N'Stock', 'KHOHANG'[^\n]*N'stock'/, 'RouterLink = stock');
  const expected = {
    'stock': ['./stock/stock.component', 'StockComponent'],
    'stock/movement': ['./stock/movement/stock-movement.component', 'StockMovementComponent'],
    'stock/reconciliation': ['./stock/reconciliation/stock-reconciliation.component', 'StockReconciliationComponent'],
    'stock/integrity': ['./stock/integrity/stock-integrity.component', 'StockIntegrityComponent'],
  };
  for (const [path, [file, cls]] of Object.entries(expected)) {
    const block = new RegExp(`path: '${path.replace('/', '\\/')}',[\\s\\S]*?import\\('${file.replace(/\//g, '\\/').replace(/\./g, '\\.')}'\\)\\.then\\(c => c\\.${cls}\\)`).exec(routes);
    assert.ok(block, `route ${path} → ${cls}`);
  }
  for (const c of [m1, m2, m3, m4, m5, m6, m7, m8]) assert.match(c, /moduleName = 'Stock'/);
  for (const t of ['stock', 'stock\', \'movement', 'stock\', \'reconciliation', 'stock\', \'integrity']) assert.ok(tabs.includes(`['${t}']`), `tab ${t}`);
});

test('M1: cột theo spec; Key ở tiêu đề cột Sản phẩm; Tình trạng chọn nhiều đồng bộ chip; chip đếm qua CountInventory; tên cột sắp đổi về chữ BE', () => {
  const keys = [...m1.matchAll(/\bcol\('([A-Za-z]+)'/g)].map((x) => x[1]);
  assert.deepEqual(keys, ['productName', 'warehouseName', 'unitName', 'stock', 'minimumInventory', 'maximumInventory', 'level']);
  assert.match(m1, /col\('productName', \{[^}]*find: \{ \.\.\.findText\(\), param: 'key' \}/);
  assert.match(m1, /col\('level', \{[^}]*find: \{ \.\.\.findNumber\(\), param: 'level' \}/);
  assert.match(m1, /initStatusChips\(\{ param: 'level', multi: true \}, \(\) => this\.levelOptions, \(p\) => this\.service\.countInventory\(p\)\)/);
  assert.match(m1, /params\['sortby'\] = inventorySortBy\(params\['sortby'\]\);\s*return this\.service\.searchInventory\(params\)/);
  assert.match(m1Html, /@case \('level_find'\)/);
  assert.match(m1Html, /\[ngModel\]="levelValue"/);
  assert.match(m1Html, /\(ngModelChange\)="setAsOfDate\(\$event\)"/);
  assert.match(m1Html, /\(ngModelChange\)="setWarehouses\(\$event\)"/);
  assert.match(m1Html, /\(ngModelChange\)="setByWarehouse\(\$event\)"/);
  assert.match(m1Html, /\(rowDblClick\)="openMovement\(\$event\)"/);
  assert.match(m1, /role: this\.roleKey\.Receive, out: false, show: \(el: StockInventoryDTO\) => receiveAllowed\(el\)/);
  assert.match(m1, /openReceive\(row: StockInventoryDTO\): void \{\s*if \(!receiveAllowed\(row\)\) return;/);
  const cmd = csProps(join(BE, 'Application', 'Command', 'StockInventorySearchCommand.cs'));
  for (const p of ['key', 'level', 'asOfDate', 'warehouseId', 'byWarehouse']) assert.ok(cmd.includes(p), `lệnh BE thiếu ${p}`);
  for (const p of ['asOfDate', 'warehouseId', 'byWarehouse']) assert.ok(m1.includes(`params['${p}']`), `M1 không ghi tham số ${p}`);
});

test('M2 / M5 / M7: `param` của ô lọc ⊂ thuộc tính lệnh tìm của BE (lessons #23); khoá `<cột>_find` khớp lõi; khoảng ngày sai chặn gọi', () => {
  const base = readFileSync(join(REPO, '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'base', 'base-main-module.component.ts'), 'utf8');
  assert.match(base, /key: c\.key \+ '_find'/, 'lõi đổi cách đặt khoá hàng lọc ⇒ xem lại #findTpl');
  const params = (src) => [...new Set([...src.matchAll(/find: [^\n]*?param: '(\w+)'/g)].map((x) => x[1]))];
  const ledger = csProps(join(BE, 'Application', 'Command', 'StockMovementSearchPagedCommand.cs'));
  for (const p of params(m2)) assert.ok(ledger.includes(p), `M2 param ${p} không có ở lệnh BE`);
  assert.deepEqual(params(m2).sort(), ['productId', 'source', 'type', 'warehouseId']);
  const recon = csProps(join(BE, 'Application', 'Command', 'StockReconciliationSearchCommand.cs'));
  for (const p of params(m5)) assert.ok(recon.includes(p), `M5 param ${p} không có ở lệnh BE`);
  assert.deepEqual(params(m5).sort(), ['productId', 'type', 'warehouseId']);
  const integ = csProps(join(BE, 'Application', 'Command', 'StockIntegritySearchCommand.cs'));
  for (const p of params(m7)) assert.ok(integ.includes(p), `M7 param ${p} không có ở lệnh BE`);
  assert.ok(m7.includes("params['date']") && integ.includes('date'));
  for (const p of ['dateFrom', 'dateTo']) assert.ok(ledger.includes(p) && recon.includes(p), `khoảng ngày ${p}`);
  for (const k of ['warehouseName_find', 'type_find', 'isAuto_find']) assert.ok(m2Html.includes(`@case ('${k}')`), `M2 #findTpl ${k}`);
  for (const k of ['warehouseName_find', 'type_find']) assert.ok(m5Html.includes(`@case ('${k}')`), `M5 #findTpl ${k}`);
  assert.ok(m7Html.includes("@case ('checkCode_find')"));
  for (const c of [m2, m5]) assert.match(c, /searchPage\(\): void \{\s*this\.rangeInvalid = dateRangeInvalid\([^)]*\);\s*if \(this\.rangeInvalid\) \{[\s\S]*?return;\s*\}\s*super\.searchPage\(\);/);
  assert.match(m2, /initStatusChips\(\{ param: 'type', multi: true \}, \(\) => this\.typeOptions, \(p\) => this\.service\.count\(p\)\)/);
  assert.doesNotMatch(m5 + m7, /initStatusChips/, 'M5 / M7 không chip (UI-12-05-2)');
  assert.match(m5, /return this\.service\.searchReconciliation\(/);
  assert.match(m7, /return this\.service\.searchIntegrity\(/);
  assert.match(m7, /initCheckParrams\(\): boolean \{[\s\S]*?return this\.systemDate !== null && !integrityDateInvalid\(/);
  assert.match(m7Html, /\[disabled\]="dateLocked"/);
});

test('M4: RequestIntent dùng chung — ghi lần chờ TRƯỚC khi gửi, khép khi settled, bỏ khi rejected; ERR-DUP qua isSameDuplicate; dừng sau await; chặn Lưu tới khi tải xong', () => {
  assert.match(m4, /from '\.\.\/\.\.\/\.\.\/shared\/request-intent\.util'/);
  assert.match(m4, /new RequestIntent\(appSessionStorage, pendingKey\(STOCK_INTENT_PREFIX, this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment, STOCK_INTENT_SCOPE\)\)/);
  const send = /private async send\(\)[\s\S]*?\n  \}/.exec(m4)?.[0] ?? '';
  const iNext = send.indexOf('this.intent.next(receiveFingerprint(raw))');
  const iCall = send.indexOf('this.service.receive(payload)');
  const iStop = send.indexOf('mustStop(');
  assert.ok(iNext > 0 && iCall > iNext, 'mã lấy từ RequestIntent TRƯỚC khi gọi API');
  assert.ok(iStop > iCall, 'dừng sau await');
  assert.match(send, /buildReceivePayload\(raw, this\.systemDate, attempt\.requestId\)/);
  assert.match(send, /if \(outcome\.settled\) this\.intent\.settle\(attempt\.requestId\);\s*else if \(outcome\.rejected\) this\.intent\.reject\(attempt\.requestId\);/);
  assert.match(send, /UNSAVED_CHANGES_DIALOG_ID/);
  assert.match(send, /if \(outcome\.duplicate\) return this\.showDuplicate\(/);
  assert.match(m4, /isSameDuplicate\(attempt, false, movementMatches\(movement, sent\)\)/);
  assert.match(m4, /receiveBlocked\(this\.contextState === 'ready', this\.systemDate, typeof this\.stock\?\.stock === 'number'\)/);
  assert.match(raw(DIR, 'receive', 'stock-receive-form.component.ts'), /\{ validators: \[\(\) => this\.groupRule\(\)\] \}\);\s*\/\/ FORM-REQ-NA:/);
  assert.match(m4, /if \(change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(\);/);
  assert.match(m4Html, /<ct-field type="money" \[options\]="controlOptions\.quantity" \[maxDecimals\]="3"/);
  assert.match(m4, /quantityMessageOfRejection\(rejected\?\.messageKey\)/);
  assert.match(m4Html, /\[roleEdit\]="data\.roleKey\.Receive"/);
  assert.match(m4Html, /\[saveApi\]="saveApi"/);
  assert.match(m4Html, /\(click\)="useNewDate\(\)"/);
  assert.match(m4Html, /\[selectedLabel\]="productLabel"/);
});

test('M4: thân lệnh ĐỦ trường = ReceiveStockCommand của BE (lessons #13); không HotelId / Type', () => {
  const cmd = csProps(join(BE, 'Application', 'Command', 'ReceiveStockCommand.cs')).sort();
  assert.deepEqual(tsFields('ReceiveStockPayload').sort(), cmd);
  const build = /export function buildReceivePayload[\s\S]*?\n\}/.exec(util)?.[0] ?? '';
  for (const f of cmd) assert.match(build, new RegExp(`\\b${f}\\b`), `buildReceivePayload thiếu ${f}`);
  assert.doesNotMatch(build, /hotelId|\btype\b/i);
});

test('DTO FE = DTO BE (đủ trường); enum FE = enum BE', () => {
  const dto = (f) => join(BE, 'Application', 'DTO', `${f}.cs`);
  for (const name of ['StockInventoryDTO', 'StockMovementDTO', 'StockReconciliationDTO', 'StockIntegrityIssueDTO', 'StockReceiveResultDTO', 'StockReceiveStockDTO', 'StockProductOptionDTO', 'StockWarehouseOptionDTO', 'StockFormContextDTO']) {
    const fe = tsFields(name);
    for (const p of csProps(dto(name))) assert.ok(fe.includes(p), `${name} thiếu ${p}`);
  }
  const detail = tsFields('StockMovementDetailDTO');
  for (const p of [...csProps(dto('StockMovementDTO')), ...csProps(dto('StockMovementDetailDTO'))]) assert.ok(detail.includes(p), `StockMovementDetailDTO thiếu ${p}`);
  const domain = join(BE, 'Domain');
  const level = csEnum(join(domain, 'EStockLevel.cs'), 'EStockLevel');
  assert.match(model, new RegExp(`STOCK_LEVEL = \\{ Disabled: ${level.Disabled}, Negative: ${level.Negative}, BelowMinimum: ${level.BelowMinimum}, AboveMaximum: ${level.AboveMaximum}, Normal: ${level.Normal} \\}`));
  const type = csEnum(join(domain, 'StockMovement.cs'), 'EStockMovementType');
  assert.match(model, new RegExp(`STOCK_MOVEMENT_TYPE = \\{ Import: ${type.Import}, Export: ${type.Export}, Adjustment: ${type.Adjustment} \\}`));
  const kind = csEnum(join(domain, 'EStockSourceKind.cs'), 'EStockSourceKind');
  assert.match(model, new RegExp(`STOCK_SOURCE_KIND = \\{ Sale: ${kind.Sale}, PartialReturn: ${kind.PartialReturn}, SaleCancelled: ${kind.SaleCancelled}, ReturnCancelled: ${kind.ReturnCancelled} \\}`));
  const issue = csEnum(join(BE, 'Application', 'NightAuditIssueLevel.cs'), 'NightAuditIssueLevel');
  assert.match(model, new RegExp(`STOCK_ISSUE_LEVEL = \\{ Block: ${issue.Block}, HighWarning: ${issue.HighWarning}, ReasonWarning: ${issue.ReasonWarning}, Warning: ${issue.Warning} \\}`));
  const collector = raw(BE, 'Application', 'StockIntegrityCollector.cs');
  const checks = ['CheckWrongDate', 'CheckPendingCount', 'CheckNegative', 'CheckMismatch'].map((c) => new RegExp(`${c} = "([^"]+)"`).exec(collector)[1]);
  assert.match(model, new RegExp(`STOCK_INTEGRITY_CHECKS = \\[${checks.map((c) => `'${c}'`).join(', ')}\\] as const`));
  const rules = raw(BE, 'Application', 'StockRules.cs');
  assert.match(model, new RegExp(`STOCK_SOURCE = \\{ Manual: ${/SourceManual = (\d+)/.exec(rules)[1]}, Auto: ${/SourceAuto = (\d+)/.exec(rules)[1]} \\}`));
});

test('lối sửa của BE trỏ route CÓ THẬT ở main.routes.ts và có trong danh sách cho phép', () => {
  const collector = raw(BE, 'Application', 'StockIntegrityCollector.cs');
  const links = [...collector.matchAll(/"\/main\/([a-z/-]+)\?/g)].map((x) => x[1]);
  assert.ok(links.includes('stock/movement') && links.includes('stock'));
  for (const l of links.filter((x) => x.startsWith('stock') && !x.startsWith('stock-count'))) {
    assert.match(util, new RegExp(`STOCK_FIX_ROUTES: readonly string\\[\\] = \\[[^\\]]*'${l.replace('/', '\\/')}'`), `lối sửa ${l}`);
    assert.ok(routes.includes(`path: '${l}'`), `route ${l} chưa có`);
  }
  assert.match(m7, /resolveStockFixLink\(row\.fixLink, row\.productName\)/);
  assert.match(m8, /resolveStockFixLink\(this\.data\.dto\.fixLink, this\.data\.dto\.productName\)/);
});

test('màn chỉ đọc: KHÔNG chọn dòng / hàng loạt / Excel / Lịch sử / Thêm ở mọi màn (decisions #3; UI-12-01-9, UI-12-02-9, UI-12-05-7)', () => {
  for (const c of [m1, m2, m5, m7]) {
    assert.doesNotMatch(c, /colSelect|exportBtn|importBtn|addBtn|historyPageAction|historyRowAction|bulkActions|exportExcel/);
  }
  for (const c of [m3, m6, m8]) assert.doesNotMatch(c, /saveApi|deleteApi/);
  assert.doesNotMatch(m3Html, /g-dialog-footer/);
  assert.match(m2, /pageBtn\('add_box', [^)]*\), \(\) => this\.openReceive\(\), \{ role: this\.roleKey\.Receive, primary: true, out: true \}\)/);
  assert.match(m2, /show: \(el: StockMovementDTO\) => el\.isAuto === true/);
  assert.match(m5, /rowBtn\('receipt_long'[\s\S]*?out: true, readSafe: true,\s*\}\)/, 'Xem giao dịch luôn hiện (UI-12-05-9)');
});

test('i18n: vi / en cùng khoá; đủ khoá mã dùng; câu lỗi KHỚP câu máy chủ', () => {
  assert.deepEqual(leaves(en).sort(), leaves(vi).sort());
  const viKeys = new Set(leaves(vi).map((k) => k));
  const all = [service, util, m1, m1Html, m2, m2Html, m3, m3Html, m4, m4Html, m5, m5Html, m6, m7, m7Html, m8, tabs];
  for (const k of usedKeys(...all)) assert.ok(viKeys.has(k), `thiếu khoá ${k}`);
  for (const prefix of ['levels', 'types', 'sources', 'sourceKinds', 'issueLevels']) assert.ok(vi.stock[prefix]['0'], `danh mục ${prefix}`);
  const rules = raw(BE, 'Application', 'StockRules.cs');
  const tr = raw(BE, 'Application', 'StockTransferRules.cs');
  const msg = (src, name) => new RegExp(`${name} = "([^"]+)"`).exec(src)[1];
  assert.equal(vi.stock.err.quantityPositive, msg(rules, 'MsgQuantityNotPositive'));
  assert.equal(vi.stock.err.quantityTooLarge, msg(rules, 'MsgQuantityTooLarge'));
  assert.equal(vi.stock.err.quantityScale, msg(rules, 'MsgQuantityScale'));
  assert.equal(vi.stock.err.warehouseRequired, msg(rules, 'MsgWarehouseRequired'));
  assert.equal(vi.stock.err.productRequired, msg(tr, 'MsgProductRequired'));
  assert.equal(vi.stock.err.range, msg(tr, 'MsgRangeInvalid'));
  assert.equal(vi.stock.noSystemDate, msg(tr, 'MsgNoSystemDate'));
  for (const [id, text] of Object.entries(csEnumDisplay(join(BE, 'Domain', 'EStockLevel.cs')))) assert.equal(vi.stock.levels[id], text, `Tình trạng ${id}`);
  for (const [id, text] of Object.entries(csEnumDisplay(join(BE, 'Domain', 'EStockSourceKind.cs')))) assert.equal(vi.stock.sourceKinds[id], text, `Nguồn dòng ${id}`);
});

/** Nhãn `[Display(Name)]` của enum C# theo giá trị. */
function csEnumDisplay(file) {
  return Object.fromEntries([...raw(file).matchAll(/\[Display\(Name = "([^"]+)"\)\]\s*\w+ = (\d+)/g)].map((x) => [x[2], x[1]]));
}

test('tệp mẫu HTML không còn chỗ giữ chỗ khuôn (`{{` lạc, `${`)', () => {
  for (const html of [m1Html, m2Html, m3Html, m4Html, m5Html, m7Html]) {
    assert.doesNotMatch(html, /\$\{/);
    assert.equal((html.match(/\{\{/g) ?? []).length, (html.match(/\}\}/g) ?? []).length);
  }
  assert.ok(existsSync(join(DIR, 'integrity-detail', 'stock-integrity-detail.component.html')));
});
