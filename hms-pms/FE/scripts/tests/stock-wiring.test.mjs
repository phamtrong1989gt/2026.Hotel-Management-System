// =============================================================================
// stock-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Kho #38: NỐI DÂY giữa component / mẫu HTML / service / route / i18n và hàm thuần, đối chiếu MÃ BE thật:
//   (1) service ↔ api.yaml + BỐN controller đọc (A-200, dev 2026-12-15 bỏ hàng tab chung): Stock (3) · StockMovement (5) · StockReconciliation (4) · StockIntegrity (2) = 14 endpoint CHỈ ĐỌC (sổ chỉ ghi thêm), KHÔNG Receive / SearchProducts / GetStock / create / edit / delete / export;
//   (2) quyền: mỗi controller Index (· Detail) = STOCK_ROLE_ACTIONS (quyền «Nhập kho» đã sang StockReceipt/Create — A-197); mỗi màn MỘT route PHẲNG = RouterLink (menu lõi sáng mục khi đường dẫn = route hoặc bắt đầu route + «/»), ba route cũ `stock/<màn>` chỉ còn chuyển hướng giữ truy vấn; KHÔNG còn hàng tab chung;
//   (3) ô lọc `param` (lessons #23) ⊂ thuộc tính lệnh tìm của BE; khoá `<cột>_find` khớp lõi; chip M1 gọi CountInventory, chip M2 gọi Count;
//   (4) «Nhập kho» ở Tồn kho / Sổ biến động mở hộp Phiếu nhập kho (#28) TẠI CHỖ qua `StockReceiptEntry` (dialog-xl, quyền StockReceipt/Create); dòng sổ có số phiếu nhập mở hộp xem phiếu (StockReceipt/Detail) — luồng lập / huỷ phiếu canh ở `stock-receipt-wiring.test.mjs`;
//       (5) DTO / enum FE = BE (gồm ReceiptCancelled = 8 «Huỷ nhập»); (6) i18n vi/en cùng khoá, đủ khoá mã dùng, nhãn KHỚP máy chủ;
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
const movementService = read(DIR, 'movement', 'stock-movement.service.ts');
const reconciliationService = read(DIR, 'reconciliation', 'stock-reconciliation.service.ts');
const integrityService = read(DIR, 'integrity', 'stock-integrity.service.ts');
const model = read(DIR, 'stock.model.ts');
const util = read(DIR, 'stock.util.ts');
const m1 = read(DIR, 'stock.component.ts');
const m1Html = read(DIR, 'stock.component.html');
const m2 = read(DIR, 'movement', 'stock-movement.component.ts');
const m2Html = read(DIR, 'movement', 'stock-movement.component.html');
const m3 = read(DIR, 'movement-detail', 'stock-movement-detail.component.ts');
const m3Html = read(DIR, 'movement-detail', 'stock-movement-detail.component.html');
const m5 = read(DIR, 'reconciliation', 'stock-reconciliation.component.ts');
const m5Html = read(DIR, 'reconciliation', 'stock-reconciliation.component.html');
const m6 = read(DIR, 'reconciliation-detail', 'stock-reconciliation-detail.component.ts');
const m7 = read(DIR, 'integrity', 'stock-integrity.component.ts');
const m7Html = read(DIR, 'integrity', 'stock-integrity.component.html');
const m8 = read(DIR, 'integrity-detail', 'stock-integrity-detail.component.ts');
const roleTarget = read(DIR, 'parts', 'stock-role.ts');
const routeUtil = read(DIR, 'stock-route.util.ts');
const documentTarget = read(DIR, 'parts', 'stock-document.ts');
const routes = read(ROUTES_FILE);
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
const controller = raw(BE, 'Controllers', 'StockController.cs');
const movementController = raw(BE, 'Controllers', 'StockMovementController.cs');
const reconciliationController = raw(BE, 'Controllers', 'StockReconciliationController.cs');
const integrityController = raw(BE, 'Controllers', 'StockIntegrityController.cs');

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

/** Các action của MỘT controller trong api.yaml: `root` (Stock) hoặc khối `- name: <Controller>` của `extraControllers`. */
function specActions(name) {
  const apiYaml = raw(SPEC, 'api.yaml');
  const extra = apiYaml.indexOf('\nextraControllers:');
  const part = name === 'Stock' ? apiYaml.slice(0, extra) : (() => {
    const from = apiYaml.indexOf(`\n  - name: ${name}\n`, extra);
    assert.ok(from > 0, `api.yaml thiếu khối ${name}`);
    const next = apiYaml.indexOf('\n  - name: ', from + 5);
    return apiYaml.slice(from, next < 0 ? undefined : next);
  })();
  return [...part.matchAll(/^\s+- action: (\w+)/gm)].map((x) => x[1]);
}
/** Route `[HttpGet("X…")]` của một controller C#. */
const httpRoutes = (src) => [...src.matchAll(/\[Http(?:Get|Post)\("(\w+)/g)].map((x) => x[1]);

test('service: baseUrl + đủ endpoint của api.yaml ↔ BỐN controller đọc (Stock · StockMovement · StockReconciliation · StockIntegrity); không create / edit / delete / export', () => {
  const expected = [
    ['Stock', controller, service, '/api/main/Stock', 3],
    ['StockMovement', movementController, movementService, '/api/main/StockMovement', 5],
    ['StockReconciliation', reconciliationController, reconciliationService, '/api/main/StockReconciliation', 4],
    ['StockIntegrity', integrityController, integrityService, '/api/main/StockIntegrity', 2],
  ];
  for (const [name, ctl, svc, url, count] of expected) {
    assert.match(svc, new RegExp(`serverAPI \\+ '${url.replace(/\//g, '\\/')}'`), `${name}: baseUrl`);
    const actions = specActions(name);
    assert.equal(actions.length, count, `api.yaml khai ${count} endpoint của controller ${name}`);
    assert.deepEqual([...httpRoutes(ctl)].sort(), [...actions].sort(), `${name}: controller = api.yaml`);
    assert.match(ctl, new RegExp(`class ${name}Controller : BaseController<StockMovement, IStockService>`), `${name}: một IStockService dùng chung`);
    assert.match(svc, /extends BaseCrudService</, `${name}: lớp nền`);
    assert.doesNotMatch(svc, /\/(Receive|SearchProducts|GetStock|Edit|Delete|Export|BatchDelete|Import|Create)\b/);
    assert.doesNotMatch(svc, /applyMutationPipe|\.post</, `${name} chỉ đọc — không có lệnh ghi`);
  }
  // Tên action CŨ của controller Stock đã bỏ ở mọi nơi (đổi hợp đồng CÓ CHỦ Ý): SearchPaged · Count · GetById · GetFilterOptions chuyển sang StockMovement; Reconciliation / Integrity đổi tên.
  assert.deepEqual(httpRoutes(controller).sort(), ['CountInventory', 'GetFormContext', 'SearchInventory']);
  for (const old of ['SearchReconciliation', 'GetReconciliationById', 'SearchIntegrity']) {
    assert.doesNotMatch(controller + movementController + reconciliationController + integrityController, new RegExp(`\\[Http(?:Get|Post)\\("${old}`), `BE còn route cũ ${old}`);
    assert.doesNotMatch(service + movementService + reconciliationService + integrityService, new RegExp(`/${old}\\b`), `FE còn gọi ${old}`);
  }
  // Từng hàm service gọi đúng route của controller của MÀN đó.
  for (const a of ['SearchInventory', 'CountInventory', 'GetFormContext']) assert.ok(service.includes(`/${a}`), `StockService thiếu /${a}`);
  for (const a of ['Count', 'GetFilterOptions', 'GetById', 'GetFormContext']) assert.ok(movementService.includes(`/${a}`), `StockMovementService thiếu /${a}`);
  for (const a of ['GetFilterOptions', 'GetById', 'GetFormContext']) assert.ok(reconciliationService.includes(`/${a}`), `StockReconciliationService thiếu /${a}`);
  assert.ok(integrityService.includes('/GetFormContext'));
  for (const sourceOfOther of [movementService, reconciliationService, integrityService]) assert.doesNotMatch(sourceOfOther, /\/(SearchInventory|CountInventory)\b/);
  assert.doesNotMatch(service, /productSearchUrl|searchProducts\(/, 'ô chọn sản phẩm của Stock đã bỏ (nhập kho nạp mọi sản phẩm qua StockReceipt/GetFormContext)');
  assert.doesNotMatch(service, /\/(Count|GetFilterOptions|GetById|SearchPaged)\b/, 'controller Stock chỉ còn M1');
});

test('quyền: mỗi controller đúng Index (· Detail) = STOCK_ROLE_ACTIONS; MỖI màn một route PHẲNG = RouterLink (sso-106 + sso-130); ba route cũ chỉ chuyển hướng; không route con của `stock`', () => {
  const perms = (src) => [...new Set([...src.matchAll(/AuthorizePermission\("(\w+)"\)/g)].map((x) => x[1]))].sort();
  assert.deepEqual(perms(controller), ['Index']);
  assert.deepEqual(perms(movementController), ['Detail', 'Index']);
  assert.deepEqual(perms(reconciliationController), ['Detail', 'Index']);
  assert.deepEqual(perms(integrityController), ['Index']);
  for (const src of [controller, movementController, reconciliationController, integrityController]) {
    // MỖI action ĐÚNG MỘT quyền (R67): số [AuthorizePermission] = số [Http*].
    assert.equal([...src.matchAll(/AuthorizePermission\(/g)].length, httpRoutes(src).length);
  }
  assert.match(model, /STOCK_ROLE_ACTIONS = \['Index', 'Detail'\] as const/);
  const sso106 = raw(REPO, 'scripts', 'sql', '2026-12-01_sso-106_stock.sql');
  const sso130 = raw(REPO, 'scripts', 'sql', '2026-12-15_sso-130_stock-tach-controller.sql');
  assert.match(sso106, /\(N'Stock', N'Index'/);
  assert.match(sso106, /N'Stock', 'KHOHANG'[^\n]*N'stock'/, 'RouterLink = stock');
  for (const [ctl, acts, link] of [['StockMovement', ['Index', 'Detail'], 'stock-movement'], ['StockReconciliation', ['Index', 'Detail'], 'stock-reconciliation'], ['StockIntegrity', ['Index'], 'stock-integrity']]) {
    for (const a of acts) assert.match(sso130, new RegExp(`\\(N'${ctl}', N'${a}'`), `sso-130 thiếu ${ctl}/${a}`);
    assert.match(sso130, new RegExp(`\\(N'${ctl}', 'KH', [^\\n]*N'${link}'`), `RouterLink ${ctl} = ${link}`);
  }
  // Thứ tự menu bảy mục + sao chép quyền (không cấp cho vai trò chưa có quyền Kho) + không thu quyền.
  assert.match(sso130, /\(N'Stock', 1\), \(N'StockReceipt', 2\), \(N'StockTransfer', 3\), \(N'StockCount', 4\), \(N'StockMovement', 5\), \(N'StockReconciliation', 6\), \(N'StockIntegrity', 7\)/);
  assert.match(sso130, /\(N'Stock', N'Index',  N'StockMovement',\s+N'Index'\)/);
  assert.match(sso130, /\(N'Stock', N'Detail', N'StockReconciliation', N'Detail'\)/);
  assert.doesNotMatch(sso130.replace(/\/\*[\s\S]*?\*\//g, ''), /\bDELETE\b/i, 'sso-130 không xoá dòng nào / không thu quyền (khối rollback nằm trong chú thích)');
  const expected = {
    'stock': ['./stock/stock.component', 'StockComponent'],
    'stock-movement': ['./stock/movement/stock-movement.component', 'StockMovementComponent'],
    'stock-reconciliation': ['./stock/reconciliation/stock-reconciliation.component', 'StockReconciliationComponent'],
    'stock-integrity': ['./stock/integrity/stock-integrity.component', 'StockIntegrityComponent'],
  };
  for (const [path, [file, cls]] of Object.entries(expected)) {
    const block = new RegExp(`path: '${path}',[\\s\\S]*?import\\('${file.replace(/\//g, '\\/').replace(/\./g, '\\.')}'\\)\\.then\\(c => c\\.${cls}\\)`).exec(routes);
    assert.ok(block, `route ${path} → ${cls}`);
  }
  // Ba đường dẫn CŨ chỉ chuyển hướng (giữ truy vấn): không còn loadComponent.
  for (const screen of ['movement', 'reconciliation', 'integrity']) {
    const block = new RegExp(`path: 'stock\\/${screen}',\\s*canActivate: \\[\\(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot\\) => inject\\(Router\\)\\.parseUrl\\(stockLegacyRouteUrl\\(state\\.url\\)\\)\\],\\s*children: \\[\\]`).exec(routes);
    assert.ok(block, `route cũ stock/${screen} phải là chuyển hướng giữ truy vấn`);
  }
  assert.match(routes, /import \{ stockLegacyRouteUrl \} from '\.\/stock\/stock-route\.util';/);
  for (const [c, name] of [[m1, 'Stock'], [m2, 'StockMovement'], [m3, 'StockMovement'], [m5, 'StockReconciliation'], [m6, 'StockReconciliation'], [m7, 'StockIntegrity'], [m8, 'StockIntegrity']]) {
    assert.match(c, new RegExp(`moduleName = '${name}'`));
  }
  // Mỗi màn gọi service của CONTROLLER của nó.
  for (const [c, svc] of [[m1, 'StockService'], [m2, 'StockMovementService'], [m3, 'StockMovementService'], [m5, 'StockReconciliationService'], [m6, 'StockReconciliationService'], [m7, 'StockIntegrityService'], [m8, 'StockIntegrityService']]) {
    assert.match(c, new RegExp(`providers: \\[${svc}\\b`), `providers ${svc}`);
    assert.match(c, new RegExp(`super\\(injector, ${svc}\\b`), `super ${svc}`);
  }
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
  // UI-12-01-7 (2026-12-15): tham số VW-13 nằm ở hàng lọc của lưới — không còn hàng ô riêng, cột Kho luôn hiện.
  assert.match(m1Html, /@case \('warehouseName_find'\)[\s\S]*?\(valueChange\)="setWarehouseChoice\(\$event\)"/);
  assert.match(m1Html, /@case \('stock_find'\)[\s\S]*?\(valueChange\)="setAsOfDate\(\$event\)"/);
  assert.doesNotMatch(m1Html, /g-form-row|ct-slide-toggle|<ct-date/);
  assert.match(m1, /col\('warehouseName', \{.*find: \{ type: 'select', param: 'warehouseId', placeholder: 'stock\.warehouseSum', items: \(\) => this\.warehouseChoices \}/);
  assert.match(m1, /col\('stock', \{.*find: \{ \.\.\.findDate\(\), param: 'asOfDate' \}/);
  assert.match(m1, /c\.key === 'warehouseName' \|\| c\.key === 'stock'/);
  assert.match(m1, /normalizeWarehouseParams\(this\.params/);
  assert.match(m1Html, /\(rowDblClick\)="openMovement\(\$event\)"/);
  // Ô Sản phẩm MỘT dòng (tên đậm + mã nhạt cạnh nhau, cắt «…» + title «Tên · Mã»), không còn hai dòng xếp dọc (dev 2026-12-16: «để 1 hàng chữ thôi cho row nó gọn»).
  const productCase = /@case \('productName'\) \{([\s\S]*?)\n    \}/.exec(m1Html)?.[1] ?? '';
  assert.match(productCase, /<span class="g-text--truncate" \[attr\.title\]="productTitle\(element\)">/);
  assert.match(productCase, /g-text--strong">\{\{ element\.productName \|\| '—' \}\}<\/span><span class="g-text--xs g-text--muted g-ml-2">\{\{ element\.productCode \}\}<\/span>/);
  assert.doesNotMatch(productCase, /g-stack|<div/);
  assert.match(m1, /productTitle\(row: StockInventoryDTO\): string \{/);
  assert.match(m1, /role: this\.receiptEntry\.roleKey\['Create'\], out: false, show: \(el: StockInventoryDTO\) => receiveAllowed\(el\)/);
  assert.match(m1, /openReceive\(row: StockInventoryDTO\): void \{\s*if \(!receiveAllowed\(row\)\) return;/);
  const cmd = csProps(join(BE, 'Application', 'Command', 'StockInventorySearchCommand.cs'));
  for (const p of ['key', 'level', 'asOfDate', 'warehouseId', 'byWarehouse']) assert.ok(cmd.includes(p), `lệnh BE thiếu ${p}`);
  assert.ok(m1.includes(`params['asOfDate']`), 'M1 không ghi tham số asOfDate');
  assert.match(m1, /applyWarehouseChoice\(this\.params/);
  for (const p of ['warehouseId', 'byWarehouse']) assert.ok(util.includes(`params['${p}']`), `ô chọn kho không ghi tham số ${p}`);
});

test('M2 / M5 / M7: `param` của ô lọc ⊂ thuộc tính lệnh tìm của BE (lessons #23); khoá `<cột>_find` khớp lõi; khoảng ngày sai chặn gọi', () => {
  const base = readFileSync(join(REPO, '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'base', 'base-main-module.component.ts'), 'utf8');
  assert.match(base, /key: c\.key \+ '_find'/, 'lõi đổi cách đặt khoá hàng lọc ⇒ xem lại #findTpl');
  const params = (src) => [...new Set([...src.matchAll(/find: [^\n]*?param: '(\w+)'/g)].map((x) => x[1]))];
  const ledger = csProps(join(BE, 'Application', 'Command', 'StockMovementSearchPagedCommand.cs'));
  for (const p of params(m2)) assert.ok(ledger.includes(p), `M2 param ${p} không có ở lệnh BE`);
  assert.deepEqual(params(m2).sort(), ['createdUser', 'operationGroup', 'productId', 'warehouseId']);
  const recon = csProps(join(BE, 'Application', 'Command', 'StockReconciliationSearchCommand.cs'));
  for (const p of params(m5)) assert.ok(recon.includes(p), `M5 param ${p} không có ở lệnh BE`);
  assert.deepEqual(params(m5).sort(), ['productId', 'type', 'warehouseId']);
  const integ = csProps(join(BE, 'Application', 'Command', 'StockIntegritySearchCommand.cs'));
  for (const p of params(m7)) assert.ok(integ.includes(p), `M7 param ${p} không có ở lệnh BE`);
  assert.ok(m7.includes("params['date']") && integ.includes('date'));
  for (const p of ['dateFrom', 'dateTo']) assert.ok(ledger.includes(p) && recon.includes(p), `khoảng ngày ${p}`);
  // M2: ô lọc do LÕI vẽ với danh sách nạp sẵn (dev chốt 2026-12-13) — không ô tìm qua API, không #findTpl tự viết.
  assert.doesNotMatch(m2Html, /_find'|headerFind/);
  assert.doesNotMatch(m2 + m5, /select-api|findSelectApi|SearchFilterProducts/);
  for (const p of ['productId', 'warehouseId', 'operationGroup', 'createdUser']) assert.match(m2, new RegExp(`find: \\{ type: 'select', (?:multi: true, )?param: '${p}', items: \\(\\) => this\\.\\w+ \\}`), `M2 ô lọc ${p}`);
  assert.match(m2, /col\('date', \{[^}]*find: findDateRange\(\{ compact: true \}\) \}/);
  assert.match(m2, /this\.service\.filterOptions\(\)/);
  // M5 «Kho» / «Loại», M7 «Kiểm»: ô lọc chọn của LÕI với danh sách nạp sẵn — không #findTpl tự viết.
  assert.doesNotMatch(m5Html + m7Html, /_find'|headerFind|findTpl/);
  assert.match(m5, /find: \{ type: 'select', multi: true, param: 'warehouseId', items: \(\) => this\.warehouseFilterOptions \}/);
  assert.match(m5, /find: \{ type: 'select', param: 'type', items: \(\) => this\.typeOptions \}/);
  assert.match(m7, /find: \{ type: 'select', param: 'checkCode', isNumber: false, items: \(\) => this\.checkOptions \}/);
  for (const c of [m2, m5]) assert.match(c, /searchPage\(\): void \{\s*this\.rangeInvalid = dateRangeInvalid\([^)]*\);\s*if \(this\.rangeInvalid\) \{[\s\S]*?return;\s*\}\s*super\.searchPage\(\);/);
  assert.match(m2, /initStatusChips\(\{ param: 'operationGroup', multi: true \}, \(\) => this\.groupOptions, \(p\) => this\.service\.count\(p\)\)/);
  assert.doesNotMatch(m5 + m7, /initStatusChips/, 'M5 / M7 không chip (UI-12-05-2)');
  // M5 / M7 đọc SearchPaged của BaseCrudService (controller StockReconciliation / StockIntegrity) — không còn hàm service riêng cho lưới.
  assert.match(m5, /override searchPageApi\(\): Observable<any> \{\s*this\.loadWarehouses\(\);\s*this\.loadFilterOptions\(\);\s*return super\.searchPageApi\(\);/);
  assert.doesNotMatch(m7, /searchPageApi/);
  assert.doesNotMatch(m5 + m7, /searchReconciliation|searchIntegrity/);
  assert.match(m7, /initCheckParrams\(\): boolean \{[\s\S]*?return this\.systemDate !== null && !integrityDateInvalid\(/);
  assert.match(m7Html, /\[disabled\]="dateLocked"/);
  // Ô Ngày kiểm nằm TRONG hàng công cụ của lưới (khe [toolbar-actions] của lõi, cùng hàng chip «Tất cả»), không đứng riêng một hàng / không chia lưới 4 cột (dev 2026-12-16 «ngày kiểm to đùng», «cho vào bar trạng thái»).
  assert.match(m7Html, /<g-table-template [^>]*>\s*(?:<!--[\s\S]*?-->\s*)?<ct-date toolbar-actions /);
  assert.doesNotMatch(m7Html, /g-form-row|si-toolbar/);
  assert.doesNotMatch(m7, /styleUrl|styles:/);
});

test('DTO FE = DTO BE (đủ trường); enum FE = enum BE', () => {
  const dto = (f) => join(BE, 'Application', 'DTO', `${f}.cs`);
  for (const name of ['StockInventoryDTO', 'StockMovementDTO', 'StockReconciliationDTO', 'StockIntegrityIssueDTO', 'StockWarehouseOptionDTO', 'StockFormContextDTO']) {
    const fe = tsFields(name);
    for (const p of csProps(dto(name))) assert.ok(fe.includes(p), `${name} thiếu ${p}`);
  }
  assert.ok(tsFields('StockMovementDTO').includes('stockReceiptId'), 'dòng sổ mang số phiếu nhập (A-197)');
  assert.doesNotMatch(model, /StockReceiveStockDTO|ReceiveStockPayload|StockReceiveResultDTO/, 'DTO / lệnh Nhập kho một sản phẩm đã bỏ');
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
  for (const [name, file] of [['STOCK_OPERATION', 'EStockOperation'], ['STOCK_OPERATION_GROUP', 'EStockOperationGroup']]) {
    const members = Object.entries(csEnum(join(domain, `${file}.cs`), file)).map(([k, v]) => `${k}: ${v}`).join(', ');
    assert.match(model, new RegExp(`${name} = \\{ ${members} \\}`), name);
  }
});

test('lối sửa của BE trỏ route CÓ THẬT ở main.routes.ts và có trong danh sách cho phép', () => {
  const collector = raw(BE, 'Application', 'StockIntegrityCollector.cs');
  const links = [...collector.matchAll(/"\/main\/([a-z/-]+)\?/g)].map((x) => x[1]);
  assert.ok(links.includes('stock-movement') && links.includes('stock'), 'FixLink của BE trỏ route PHẲNG (A-200)');
  assert.ok(!links.some((x) => /^stock\/(movement|reconciliation|integrity)$/.test(x)), 'FixLink không còn route con cũ');
  const newDay = raw(BE, 'Application', 'StockNewDayReopenCheck.cs');
  assert.ok(!/"\/main\/stock\/(movement|reconciliation|integrity)/.test(collector + newDay), 'BE không còn FixLink cũ');
  for (const l of links.filter((x) => x.startsWith('stock') && !x.startsWith('stock-count'))) {
    assert.match(util, new RegExp(`STOCK_FIX_ROUTES: readonly string\\[\\] = \\[[^\\]]*'${l.replace('/', '\\/')}'`), `lối sửa ${l}`);
    assert.ok(routes.includes(`path: '${l}'`), `route ${l} chưa có`);
  }
  assert.doesNotMatch(util, /STOCK_FIX_ROUTES[^\n]*'stock\/movement'/, 'danh sách cho phép chỉ còn route phẳng');
  assert.match(m7, /resolveStockFixLink\(row\.fixLink, row\.productName\)/);
  assert.match(m8, /resolveStockFixLink\(this\.data\.dto\.fixLink, this\.data\.dto\.productName\)/);
});

test('màn chỉ đọc: KHÔNG chọn dòng / hàng loạt / Excel / Lịch sử / Thêm ở mọi màn (decisions #3; UI-12-01-9, UI-12-02-9, UI-12-05-7)', () => {
  for (const c of [m1, m2, m5, m7]) {
    assert.doesNotMatch(c, /colSelect|exportBtn|importBtn|addBtn|historyPageAction|historyRowAction|bulkActions|exportExcel/);
  }
  for (const c of [m3, m6, m8]) assert.doesNotMatch(c, /saveApi|deleteApi/);
  assert.doesNotMatch(m3Html, /g-dialog-footer/);
  assert.match(m2, /pageBtn\('add_box', [^)]*\), \(\) => this\.openReceive\(\), \{ role: this\.receiptEntry\.roleKey\['Create'\], primary: true, out: true \}\)/);
  assert.match(m2Html, /hasRole\(receiptRole\['Create'\]\) \? 'stock-receipt\.receive' : ''/, 'ô trống «Nhập kho» theo quyền StockReceipt/Create');
  assert.match(m2, /show: \(el: StockMovementDTO\) => el\.isAuto === true/);
  assert.match(m5, /rowBtn\('receipt_long'[\s\S]*?out: true, readSafe: true,\s*\}\)/, 'Xem giao dịch luôn hiện (UI-12-05-9)');
});

test('i18n: vi / en cùng khoá; đủ khoá mã dùng; câu lỗi KHỚP câu máy chủ', () => {
  assert.deepEqual(leaves(en).sort(), leaves(vi).sort());
  const viKeys = new Set(leaves(vi).map((k) => k));
  const all = [service, movementService, reconciliationService, integrityService, util, m1, m1Html, m2, m2Html, m3, m3Html, m5, m5Html, m6, m7, m7Html, m8, roleTarget];
  for (const k of usedKeys(...all)) assert.ok(viKeys.has(k), `thiếu khoá ${k}`);
  for (const prefix of ['levels', 'types', 'operations', 'operationGroups', 'sourceKinds', 'issueLevels']) assert.ok(vi.stock[prefix]['0'], `danh mục ${prefix}`);
  for (const [prefix, file] of [['operations', 'EStockOperation'], ['operationGroups', 'EStockOperationGroup']]) {
    assert.deepEqual(vi.stock[prefix], csEnumDisplay(join(BE, 'Domain', `${file}.cs`)), `nhãn ${prefix} = BE`);
  }
  // Khoá ghép từ mã kiểm / loại chứng từ không lộ ra ở usedKeys ⇒ kiểm riêng.
  const collectorSrc = raw(BE, 'Application', 'StockIntegrityCollector.cs');
  for (const c of ['CheckWrongDate', 'CheckPendingCount', 'CheckNegative', 'CheckMismatch']) {
    const code = new RegExp(`${c} = "([^"]+)"`).exec(collectorSrc)[1];
    assert.ok(vi.stock.checks[code], `tên kiểm ${code}`);
    assert.doesNotMatch(vi.stock.checks[code] + en.stock.checks[code], /NA-\d|[A-Z]{2,}_[A-Z]/, `tên kiểm ${code} không chứa mã`);
  }
  for (const kind of ['transfer', 'receipt', 'count', 'transaction']) assert.match(vi.stock.documents[kind], /\{\{id\}\}/, `chứng từ ${kind}`);
  assert.equal(vi.stock.operations['8'], 'Huỷ nhập', 'ReceiptCancelled — khớp [Display] của BE (kiểm ở trên)');
  assert.ok(vi.stock.viewReceipt && en.stock.viewReceipt);
  // A-200: không còn hàng tab ⇒ không còn khoá `stock.tabs.*`; tiêu đề màn = tên mục menu «Kho hàng» (Tồn kho · Sổ biến động · Đối soát kho · Kiểm toàn vẹn kho).
  assert.equal('tabs' in vi.stock || 'tabs' in en.stock, false, 'stock.tabs còn sót');
  assert.deepEqual([vi.stock.title, vi.stock.movement.title, vi.stock.reconciliation.title, vi.stock.integrity.title], ['Tồn kho', 'Sổ biến động', 'Đối soát kho', 'Kiểm toàn vẹn kho']);
  assert.equal(new Set([vi.stock.title, vi.stock.movement.title, vi.stock.reconciliation.title, vi.stock.integrity.title]).size, 4, 'mỗi màn một tiêu đề riêng — không còn «Tồn kho» / «Đối soát kho» lặp ở màn khác');
  assert.equal(new Set([en.stock.title, en.stock.movement.title, en.stock.reconciliation.title, en.stock.integrity.title]).size, 4);
  assert.doesNotMatch(JSON.stringify(vi) + JSON.stringify(en), /\btab\b/i, 'không chữ «tab» trên màn');
  // Khoá của hộp «Nhập kho» một sản phẩm đã gỡ khỏi Stock (nay ở namespace `stock-receipt`).
  for (const gone of ['receive', 'receiveNext', 'form', 'productSearch', 'stockCurrent', 'stockAfter', 'stillNegative', 'success', 'saved', 'duplicate', 'receipt']) assert.equal(gone in vi.stock, false, `stock.${gone} còn sót`);
  for (const gone of ['quantityPositive', 'quantityTooLarge', 'quantityScale', 'warehouseRequired', 'productRequired', 'noteTooLong']) assert.equal(gone in vi.stock.err, false, `stock.err.${gone} còn sót`);
  const tr = raw(BE, 'Application', 'StockTransferRules.cs');
  const msg = (src, name) => new RegExp(`${name} = "([^"]+)"`).exec(src)[1];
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
  for (const html of [m1Html, m2Html, m3Html, m5Html, m7Html]) {
    assert.doesNotMatch(html, /\$\{/);
    assert.equal((html.match(/\{\{/g) ?? []).length, (html.match(/\}\}/g) ?? []).length);
  }
  assert.ok(existsSync(join(DIR, 'integrity-detail', 'stock-integrity-detail.component.html')));
});

test('M2: thứ tự cột; MỖI BẢN GHI MỘT DÒNG (Sản phẩm = tên + mã, Người ghi = tên + giờ ghi), Ghi lúc ẩn mặc định; mọi cột khai bề rộng; khoá lưu cấu hình MỚI; cột số canh phải', () => {
  const columns = [...m2.matchAll(/\bcol\('([A-Za-z]+)', \{([^\n]*)/g)].map((x) => [x[1], x[2]]);
  assert.deepEqual(columns.map((x) => x[0]), ['date', 'productName', 'warehouseName', 'operation', 'document', 'stockChange', 'createdDate', 'createdUser', 'note']);
  assert.deepEqual(columns.filter((x) => x[1].includes('hidden: true')).map((x) => x[0]), ['createdDate', 'note']);
  // Giờ ghi phải THẤY được: cột ẩn dùng ô ngày-giờ; ô «Người ghi» vẽ giờ dd/MM/yyyy HH:mm CẠNH tên, trên MỘT dòng (ô createdDate của lõi chỉ vẽ ngày). Dev 2026-12-16: không xếp hai dòng làm cao hàng.
  assert.match(m2, /col\('createdDate', \{ width: '\d+px', hidden: true, cell: cellDateTime\(\) \}\)/);
  assert.doesNotMatch(m2, /cellCreatedDate/);
  const creatorCell = /@case \('createdUser'\) \{[\s\S]*?\n    \}/.exec(m2Html)?.[0] ?? '';
  assert.match(creatorCell, /<div class="g-flex g-text--truncate">/);
  assert.doesNotMatch(creatorCell, /g-stack/);
  assert.match(creatorCell, /'stock\.systemUser' \| translate/);
  assert.match(creatorCell, /\{\{ element\.createdDate \| date: 'dd\/MM\/yyyy HH:mm' \}\}/);
  // Mỗi bản ghi MỘT dòng (decisions #36): cột Sản phẩm ghim vẽ tên + mã cạnh nhau ⇒ bảng cuộn ngang ở 1366, KHÔNG còn ép tổng bề rộng vào khung 1055px.
  const shown = columns.filter((x) => !x[1].includes('hidden: true')).map((x) => Number(/width: '(\d+)px'/.exec(x[1])?.[1] ?? Number.NaN));
  assert.ok(shown.every((w) => w > 0), 'mọi cột hiện mặc định khai bề rộng');
  assert.match(m2, /col\('productName', \{[^}]*sticky: true/);
  assert.match(m2Html, /<span class="g-text--truncate" \[attr\.title\]="productTitle\(element\)"><span class="g-text--strong">\{\{ element\.productName \|\| '—' \}\}<\/span><span class="g-text--xs g-text--muted g-ml-2">\{\{ element\.productCode \}\}<\/span><\/span>/);
  assert.doesNotMatch(m2Html, /g-stack/);
  assert.match(m2, /tableColumnSettingKey = 'StockMovementV3'/);
  const transfer = read(DIR, '..', 'stock-transfer', 'stock-transfer.component.ts');
  for (const [source, keys] of [[m1, ['stock', 'minimumInventory', 'maximumInventory']], [m2, ['stockChange']], [m5, ['quantity', 'itemQuantity']], [transfer, ['quantity']]]) {
    for (const k of keys) assert.match(source, new RegExp(`col\\('${k}', \\{[^}]*align: 'right'`), `canh phải ${k}`);
  }
  assert.doesNotMatch(m1, /minDecimals/, 'không bù số 0');
});

test('M1 «Làm mới» (R-12-01-19): cả nút ↻ của bảng lẫn «Tải lại» ở đầu trang đọc lại ngày hệ thống + kho rồi mới tính lại lưới, không xoá ngày tra người dùng chọn', () => {
  const refresh = /  refresh\(\): void \{[\s\S]*?\n  \}/.exec(m1)?.[0] ?? '';
  assert.match(refresh, /this\.contextSubscription\?\.unsubscribe\(\);\s*this\.contextLoaded = false;\s*this\.search\(\);/);
  assert.doesNotMatch(refresh, /asOfDate|systemDate = null/);
  assert.match(m1, /override headerActions = this\.buildHeaderActions\(\);/);
  assert.match(m1, /\{ action: \[\{ icon: 'refresh', tooltip: this\.translate\.instant\('stock\.reload'\), click: \(\) => this\.refresh\(\) \}\] \}/);
  assert.match(m1, /onLangChange\.pipe\(takeUntilDestroyed\(injector\.get\(DestroyRef\)\)\)\.subscribe\(\(\) => \{ this\.headerActions = this\.buildHeaderActions\(\); \}\)/);
  assert.doesNotMatch(m1, /tooltip: 'Tải lại'/);
  assert.match(m1, /this\.basePageActions\.map\(\(a\) => \(a\.icon === 'refresh' \? \{ \.\.\.a, click: \(\) => this\.refresh\(\) \} : a\)\)/);
});

test('M5: ô Ngày bản gọn của lõi, một dòng mỗi bản ghi (Sản phẩm = tên + mã cạnh nhau, cắt chữ, cột ghim), mọi cột khai bề rộng, khoá lưu cấu hình MỚI', () => {
  const shown = [...m5.matchAll(/\bcol\('([A-Za-z]+)', \{([^\n]*)/g)].filter((x) => !x[2].includes('hidden: true'));
  assert.deepEqual(shown.map((x) => x[1]), ['date', 'productName', 'warehouseName', 'type', 'quantity', 'sourceKind'], '«Mã giao dịch» ẩn mặc định (dev 2026-12-24 chốt review UX S1c) — «Xem giao dịch» là lối mở');
  const widths = shown.map((x) => Number(/width: '(\d+)px'/.exec(x[2])?.[1] ?? Number.NaN));
  assert.ok(widths.every((w) => w > 0), 'mọi cột hiện mặc định khai bề rộng');
  assert.match(m5, /col\('date', \{[^\n]*findDateRange\(\{ compact: true \}\)/);
  assert.match(m5, /col\('productName', \{[^}]*sticky: true/);
  assert.match(m5Html, /<span class="g-text--truncate" \[attr\.title\]="productTitle\(element\)"><span class="g-text--strong">\{\{ element\.productName \|\| '—' \}\}<\/span><span class="g-text--xs g-text--muted g-ml-2">\{\{ element\.productCode \}\}<\/span><\/span>/);
  assert.doesNotMatch(m5Html, /g-stack/);
  assert.match(m5, /tableColumnSettingKey = 'StockReconciliationV3'/);
});

test('S1c (dev 2026-12-24): Đối soát kho — «Mã giao dịch» ẩn mặc định, nút «Xem giao dịch» còn; tiêu đề chi tiết «Dòng kho · {sản phẩm} · {ngày}» không Id; hộp chi tiết không dòng Id nội bộ / Mã đối tượng', () => {
  assert.match(m5, /col\('transactionId', \{ width: '100px', hidden: true,/);
  assert.match(m5, /rowBtn\('receipt_long', \(el: StockReconciliationDTO\) => this\.openTransaction\(el\)/, 'nút «Xem giao dịch» là lối mở của Mã giao dịch');
  assert.match(m6, /translate\.instant\('stock\.reconciliationDetail\.title', \{ product: row\?\.productName \?\? '', date: formatDmy\(row\?\.date\) \}\)/);
  assert.doesNotMatch(m6, /row\('transactionId'|row\('referenceTransactionItemId'/, 'bỏ hai dòng Id nội bộ khỏi hộp chi tiết dòng kho');
  assert.doesNotMatch(m8, /row\('objectId'/, 'bỏ «Mã đối tượng» khỏi hộp chi tiết vướng');
  for (const lang of ['vi', 'en']) {
    const title = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8')).stock.reconciliationDetail.title;
    assert.doesNotMatch(title, /\{\{id\}\}/, `${lang}: tiêu đề không còn {{id}}`);
    assert.match(title, /\{\{product\}\}[\s\S]*\{\{date\}\}/, `${lang}: tiêu đề nêu sản phẩm và ngày`);
  }
  assert.doesNotMatch(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8'), /Xóa|xóa|Hủy|hủy/, 'S11: chính tả «Xoá» / «Huỷ»');
});

test('M1 nút trang «Nhập kho»; M2 menu trang «Phiếu kiểm kê» và cột Chứng từ mở đúng đích theo quyền', () => {
  assert.match(m1, /pageBtn\('add_box', this\.translate\.instant\('stock-receipt\.receive'\), \(\) => this\.openNewReceive\(\), \{ role: this\.receiptEntry\.roleKey\['Create'\], primary: true, out: true \}\)/);
  assert.match(m1, /openNewReceive\(\): void \{\s*this\.receiptEntry\.openForm\(\{\}, \(extra\) => super\.openEditDialog\(StockReceiptFormComponent, null, 'dialog-xl', undefined, extra\)\);\s*\}/);
  assert.match(m1, /this\.receiptEntry\.openForm\(\{ productId: row\.productId, warehouseId: this\.rowWarehouseId\(row\) \}, \(extra\) => super\.openEditDialog\(StockReceiptFormComponent, null, 'dialog-xl', undefined, extra\)\)/);
  assert.match(m2, /pageBtn\('fact_check', this\.translate\.instant\('stock\.countSlips'\), \(\) => this\.openCounts\(\)/);
  assert.match(m2Html, /@case \('document'\)/);
  assert.match(m2, /canOpenDocument/);
  assert.match(m2, /documentRoleKey\(this\.roleContext, /);
});

test('M2: đóng hộp «Nhập kho» / «Chuyển kho» ⇒ đọc lại danh sách ô lọc (người ghi / sản phẩm mới) cùng lưới', () => {
  assert.match(m2, /reloadAfterWriteDialog = \(\): void => \{\s*if \(this\.viewGone\) return;\s*this\.filterOptionsSubscription\?\.unsubscribe\(\);\s*this\.filterOptionsLoaded = false;\s*this\.searchPage\(\);\s*\};/);
  assert.match(m2, /this\.receiptEntry\.openForm\(\{\}, \(extra\) => super\.openEditDialog\(StockReceiptFormComponent, null, 'dialog-xl', this\.reloadAfterWriteDialog, extra\)\)/);
  assert.match(m2, /super\.openEditDialog\(StockTransferFormComponent, null, 'dialog-lg', this\.reloadAfterWriteDialog, extra\)/);
});

test('dòng sổ có số phiếu nhập: pill «Huỷ nhập», chứng từ «Phiếu nhập #n» mở hộp xem phiếu (StockReceipt/Detail) ở M2 và M3 (A-197)', () => {
  assert.match(m2, /\[STOCK_OPERATION\.ReceiptCancelled\]: \{ text: 'Huỷ nhập', textKey: 'stock\.operations\.8', icon: 'block', color: 'muted' as const \}/);
  assert.match(m2, /else if \(ref\.kind === 'receipt'\) this\.openReceiptSlip\(row\);/);
  assert.match(m2, /rowBtn\('post_add', \(el: StockMovementDTO\) => this\.openReceiptSlip\(el\), \{[^}]*role: this\.receiptEntry\.roleKey\['Detail'\][^}]*show: \(el: StockMovementDTO\) => !!el\.stockReceiptId/);
  assert.match(m2, /this\.receiptEntry\.openDetail\(id, \(extra\) => super\.openEditDialog\(StockReceiptDetailComponent, slip as any, 'dialog-lg'/);
  assert.match(m3, /if \(row\.stockReceiptId && this\.hasRole\(this\.receiptEntry\.roleKey\['Detail'\]\)\) actions\.push\(pageBtn\('post_add', this\.translate\.instant\('stock\.viewReceipt'\)/);
  assert.match(m3, /this\.openEditDialog\(StockReceiptDetailComponent, \{ id, date: row\.date \}, 'dialog-lg', \(changed: unknown\) => \{\s*if \(changed !== true \|\| this\.destroyed\) return;\s*this\.changed = true;\s*this\.reload\(\);\s*\}, extra\)/);
  assert.match(m3, /closeDialog = \(\): void => this\.close\(this\.changed \? true : null\);/);
  assert.match(m2, /super\.openEditDialog\(StockMovementDetailComponent, row, 'dialog-lg', \(changed: unknown\) => \{ if \(changed === true\) this\.reloadAfterWriteDialog\(\); \}\)/);
  assert.match(documentTarget, /receipt: \['StockReceipt', 'Detail'\]/);
});

test('M3: tiêu đề dùng tên Nghiệp vụ (cùng cột lưới); «Số lượng» dùng dấu trừ như «Thay đổi tồn»', () => {
  assert.match(m3, /const kind = operation === null \|\| operation === undefined \? `stock\.types\.\$\{row\?\.type \?\? 0\}` : `stock\.operations\.\$\{operation\}`;/);
  assert.match(m3, /row\('quantity', minusNumber\(dto\.quantity, number\)\)/);
});

test('M7 / M8: không mã kỹ thuật trên màn; không nút «Làm mới» riêng — biểu tượng làm mới của lưới đọc lại ngày hệ thống', () => {
  assert.doesNotMatch(m7 + m8, /col\('issueCode'|field: 'issueCode'|row\.issueCode/);
  assert.match(m7Html, /@case \('checkCode'\)/);
  assert.match(m7, /checkNameKey\(/);
  assert.match(m8, /checkNameKey\(/);
  assert.doesNotMatch(m7Html, /stock\.refresh|icon="refresh"[^>]*\(click\)="refresh\(\)"/);
  assert.match(m7, /override headerActions = this\.buildHeaderActions\(\);/);
  assert.match(m7, /\{ action: \[\{ icon: 'refresh', tooltip: this\.translate\.instant\('stock\.reload'\), click: \(\) => this\.refresh\(\) \}\] \}/);
  assert.match(m7, /onLangChange\.pipe\(takeUntilDestroyed\(injector\.get\(DestroyRef\)\)\)\.subscribe\(\(\) => \{ this\.headerActions = this\.buildHeaderActions\(\); \}\)/);
  assert.doesNotMatch(m7, /tooltip: 'Tải lại'/);
  assert.match(m7, /refresh\(\): void \{[^}]*this\.contextLoaded = false;[^}]*this\.loadContext\(\);/);
});

test('chuyển kho (#40) mở TẠI CHỖ từ Tồn kho và Sổ biến động: điền sẵn sản phẩm + kho của dòng, quyền theo StockTransfer; dòng chuyển kho mở được phiếu', () => {
  assert.match(m1, /rowBtn\('swap_horiz', \(el: StockInventoryDTO\) => this\.openTransfer\(el\)[^\n]*show: \(el: StockInventoryDTO\) => receiveAllowed\(el\)/);
  assert.match(m1, /const prefill = \{ productId: row\.productId, productLabel: productLabel\(row\.productCode, row\.productName\), warehouseId: this\.rowWarehouseId\(row\) \};/);
  assert.match(m1, /this\.transferEntry\.openForm\(prefill, \(extra\) => super\.openEditDialog\(StockTransferFormComponent, null, 'dialog-lg', undefined, extra\)\);/);
  assert.match(m2, /this\.transferEntry\.openForm\(\{\}, \(extra\) => super\.openEditDialog\(StockTransferFormComponent, null, 'dialog-lg', this\.reloadAfterWriteDialog, extra\)\);/);
  for (const source of [m1, m2]) {
    assert.doesNotMatch(source, /'stock-transfer'\]/, 'không còn điều hướng sang danh sách phiếu');
    assert.match(source, /providers: \[Stock(?:Movement)?Service, StockTransferService, StockReceiptService\]/);
    assert.match(source, /onContextChanged\(change: ContextChange\): void \{\s*this\.transferEntry\.dispose\(\);/);
  }
  assert.match(m2, /rowBtn\('swap_horiz', \(el: StockMovementDTO\) => this\.openTransferSlip\(el\), \{[^}]*role: this\.transferEntry\.roleKey\['Detail'\][^}]*show: \(el: StockMovementDTO\) => !!el\.transferId/);
  assert.match(m3, /if \(row\.transferId && this\.hasRole\(this\.transferEntry\.roleKey\['Detail'\]\)\) actions\.push\(pageBtn\('swap_horiz', this\.translate\.instant\('stock\.viewTransfer'\)/);
  assert.match(m3, /this\.openEditDialog\(StockTransferDetailComponent, \{ id, date: row\.date \}, 'dialog-lg', \(\) => undefined, extra\)/);
});

test('A-200: KHÔNG còn hàng tab chung ở mọi màn Kho; mỗi màn tiêu đề + biểu tượng = mục menu; bấm sang màn khác kiểm quyền của controller ĐÍCH', () => {
  const dir = join(DIR, '..');
  assert.equal(existsSync(join(DIR, 'parts', 'stock-tabs.component.ts')), false, 'stock-tabs.component.ts phải xoá');
  const screens = [
    ['stock', m1Html, 'inventory_2', 'stock.component.ts'], ['movement', m2Html, 'receipt_long', ''], ['reconciliation', m5Html, 'fact_check', ''], ['integrity', m7Html, 'rule', ''],
    ['stock-receipt', read(dir, 'stock-receipt', 'stock-receipt.component.html'), 'post_add', ''], ['stock-transfer', read(dir, 'stock-transfer', 'stock-transfer.component.html'), 'swap_horiz', ''],
  ];
  for (const [name, html, icon] of screens) {
    assert.doesNotMatch(html, /app-stock-tabs|g-tabs/, `${name}: còn hàng tab`);
    assert.match(html, new RegExp(`<g-header \\[host\\]="this" \\[icon\\]="'${icon}'`), `${name}: biểu tượng ${icon} = biểu tượng mục menu`);
    // Không bọc đệm thêm quanh đầu trang: g-header liền ngay phần dưới (không host `g-stack g-mb-2` của hàng tab cũ).
    assert.doesNotMatch(html, /g-stack--xs g-mb-2/, `${name}: còn khoảng cách của hàng tab cũ`);
  }
  for (const f of ['stock-receipt/stock-receipt.component.ts', 'stock-transfer/stock-transfer.component.ts']) assert.doesNotMatch(read(dir, f), /StockTabsComponent|stock-tabs/, f);
  for (const c of [m1, m2, m3, m5, m6, m7, m8]) assert.doesNotMatch(c, /StockTabsComponent|stock-tabs|mainTabIndex|STOCK_MAIN_TABS/);
  // Tiêu đề: M1 / Phiếu nhập / Chuyển kho lấy `<prefix>.title`; ba màn tách có `[title]` riêng — không còn tiêu đề «Tồn kho» của module cho màn khác.
  assert.match(m2Html, /\[title\]="'stock\.movement\.title' \| translate"/);
  assert.match(m5Html, /\[title\]="'stock\.reconciliation\.title' \| translate"/);
  assert.match(m7Html, /\[title\]="'stock\.integrity\.title' \| translate"/);
  // Sang màn Kho khác = controller khác ⇒ kiểm quyền của controller ĐÍCH (fail-closed), không mượn `roleKey.Index` của màn nguồn.
  assert.match(roleTarget, /return roleKeyOf\(roleContext, controller, action\) \?\? `__no-role-\$\{controller\}-\$\{action\}__`;/);
  assert.match(m1, /get movementRole\(\): string \{ return stockRoleKey\(this\.roleContext, 'StockMovement', 'Index'\); \}/);
  assert.match(m1, /rowBtn\('timeline', [^\n]*role: this\.movementRole,/);
  assert.match(m1, /openMovement\(row: StockInventoryDTO \| null\): void \{\s*if \(!row \|\| !this\.hasRole\(this\.movementRole\)\) return;\s*void this\.router\.navigate\(\['\/manage', this\.roleContext\.currentRoleCodePath, 'stock-movement'\], \{ queryParams: \{ productId: row\.productId \} \}\);/);
  assert.match(m2, /get stockRole\(\): string \{ return stockRoleKey\(this\.roleContext, 'Stock', 'Index'\); \}/);
  assert.match(m2, /rowBtn\('inventory', [^\n]*role: this\.stockRole,/);
  assert.match(m2, /openInventory\(row: StockMovementDTO\): void \{\s*if \(!this\.hasRole\(this\.stockRole\)\) return;/);
  assert.match(m3, /pageBtn\('inventory', [^\n]*role: stockRoleKey\(this\.roleContext, 'Stock', 'Index'\)/);
  assert.doesNotMatch(m1 + m2, /\['stock', 'movement'\]|'stock', 'movement'/, 'không còn route con cũ');
});

test('route cũ `stock/<màn>` chỉ chuyển hướng bằng hàm thuần `stockLegacyRouteUrl` (không import gì; hành vi canh ở stock-util.test.mjs)', () => {
  assert.match(routeUtil, /export function stockLegacyRouteUrl\(url: string\): string/);
  assert.doesNotMatch(routeUtil, /^import /m, 'hàm thuần, không import — nạp cùng main.routes.ts không kéo mã màn Kho');
  assert.equal((routes.match(/stockLegacyRouteUrl\(state\.url\)/g) ?? []).length, 3, 'ba route cũ dùng chung một hàm');
});
