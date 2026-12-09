// =============================================================================
// stock-transfer-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Chuyển kho: NỐI DÂY giữa component / mẫu HTML / service / route / i18n và hàm thuần:
//   (1) service: đúng baseUrl và đúng đường dẫn; lệnh ghi qua mutation pipe; KHÔNG create / edit / delete / export;
//   (2) M1: cột + ô lọc (khoá `<cột>_find` đối chiếu tệp lõi — lessons #1), KHÔNG chọn dòng / hàng loạt / Excel / Lịch sử, chặn gọi khi khoảng ngày sai, «Xem» + bấm đúp theo quyền Detail;
//   (3) M2: mã lấy từ `TransferIntent` (khoá người dùng + khách sạn, ghi TRƯỚC khi gửi, khép chỉ khi `settled`); ERR-DUP đi đường riêng; thân lệnh gửi ngày hệ thống + tồn đang hiện; ô số 3 lẻ có đổi câu từ chối; footer theo quyền Create;
//   (4) M3 chỉ đọc; (5) route + RouterLink khớp script SSO; quyền khớp api.yaml + script; (6) i18n vi/en cùng khoá, đủ khoá mã dùng, câu lỗi KHỚP máy chủ.
//   Vì sao đọc chuỗi: cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó». Giới hạn: KHÔNG dựng component / gọi BE / xem trình duyệt.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `STOCK_TRANSFER_WIRING_DIR` (thư mục module), `STOCK_TRANSFER_WIRING_ROUTES`.
//   Chạy: `node --test scripts/tests/stock-transfer-wiring.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.STOCK_TRANSFER_WIRING_DIR || join(APP, 'features', 'main', 'stock-transfer');
const ROUTES_FILE = process.env.STOCK_TRANSFER_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const REPO = join(ROOT, '..');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const read = (...p) => code(raw(...p));

const service = read(DIR, 'stock-transfer.service.ts');
const list = read(DIR, 'stock-transfer.component.ts');
const listHtml = read(DIR, 'stock-transfer.component.html');
const form = read(DIR, 'form', 'stock-transfer-form.component.ts');
const formHtml = read(DIR, 'form', 'stock-transfer-form.component.html');
const detail = read(DIR, 'detail', 'stock-transfer-detail.component.ts');
const detailHtml = read(DIR, 'detail', 'stock-transfer-detail.component.html');
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));

const leaves = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`]));

test('service: baseUrl, sáu đường dẫn riêng, lệnh ghi qua mutation pipe, không create / edit / delete / export', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/StockTransfer'/);
  for (const path of ['/SearchProducts', '/GetFormContext', '/GetStock', '/GetById/', '/GetMovements/', '/CreateStockTransfer']) assert.ok(service.includes(path), path);
  assert.match(service, /applyMutationPipe\(this\.http\.post<[^;]+?\+ '\/CreateStockTransfer', payload\)\)/);
  assert.doesNotMatch(service, /\/(Edit|Delete|Export|BatchDelete|Import)\b/);
});

test('M1: cột theo spec; ô lọc kho khớp khoá `<cột>_find` mà lõi dựng', () => {
  const base = readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'base', 'base-main-module.component.ts'), 'utf8');
  assert.match(base, /key: c\.key \+ '_find'/, 'lõi đổi cách đặt khoá hàng lọc ⇒ xem lại #findTpl');
  const keys = [...list.matchAll(/\bcol\('([A-Za-z]+)'/g)].map((x) => x[1]);
  assert.deepEqual(keys, ['id', 'date', 'productId', 'fromWarehouseId', 'toWarehouseId', 'quantity', 'createdUser', 'note', 'createdDate']);
  for (const key of ['fromWarehouseId', 'toWarehouseId']) {
    const block = listHtml.slice(listHtml.indexOf(`@case ('${key}_find')`));
    assert.ok(listHtml.includes(`@case ('${key}_find')`), `${key}_find`);
    assert.ok(block.slice(0, 400).includes(`params['${key}']`), `ô lọc ${key} ghi đúng tham số`);
    assert.ok(listHtml.includes(`@case ('${key}')`), `ô lưới ${key} (không hậu tố)`);
  }
  // ô ngày = ô khoảng của lõi (không cho Từ > Đến); KHÔNG chữ lỗi tự vẽ dưới ô lọc (kinds/list.md «Lỗi của ô lọc», UL34 chu-loi-tu-ve)
  assert.doesNotMatch(listHtml, /rangeInvalid|g-field__note--warn/);
  assert.match(list, /col\('date', \{[^}]*find: findDateRange\(\)/);
  assert.match(list, /col\('productId', \{[^}]*find: findSelectApi\(STOCK_TRANSFER_PRODUCT_FILTER_API, \{ param: 'productId' \}\)/);
  assert.match(list, /col\('note', \{[^}]*hidden: true/);
  assert.match(list, /col\('createdDate', \{[^}]*hidden: true/);
});

test('M1: tham số của MỌI cột lọc trùng khoá ô lọc ghi và khoá máy chủ đọc', () => {
  const base = readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'base', 'base-main-module.component.ts'), 'utf8');
  assert.match(base, /return col\.field \|\| col\.key\.replace\('_find', ''\);/, 'lõi đổi cách suy tên tham số lọc ⇒ xem lại khai báo cột');
  const command = raw(REPO, 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'Command', 'StockTransferSearchPagedCommand.cs');
  const serverKeys = new Set([...command.matchAll(/public [\w<>?]+\?? (\w+) \{ get; set; \}/g)].map((x) => x[1][0].toLowerCase() + x[1].slice(1)));
  const columns = list.split('\n').filter((line) => /\bcol\('/.test(line) && /\bfind: /.test(line)).map((line) => {
    const key = line.match(/\bcol\('(\w+)'/)[1];
    const field = line.match(/\bfield: '(\w+)'/)?.[1];
    const param = line.match(/\bparam: '(\w+)'/)?.[1];
    return { key, param: param || field || key, range: /findDateRange\(\)/.test(line) };
  });
  assert.deepEqual(columns.map((c) => c.key), ['date', 'productId', 'fromWarehouseId', 'toWarehouseId']);
  for (const column of columns) {
    for (const sent of column.range ? [`${column.param}From`, `${column.param}To`] : [column.param]) assert.ok(serverKeys.has(sent), `cột ${column.key} gửi «${sent}» mà máy chủ không đọc`);
  }
  for (const key of ['fromWarehouseId', 'toWarehouseId']) {
    const start = listHtml.indexOf(`@case ('${key}_find')`);
    const block = listHtml.slice(start, listHtml.indexOf('</ct-select-for-storage>', start));
    const read = block.match(/\[ngModel\]="params\['(\w+)'\]"/)[1];
    assert.equal(read, columns.find((c) => c.key === key).param, `ô lọc ${key}: đọc «${read}» phải trùng khoá ghi`);
    assert.match(list, new RegExp(`delete params\\['${read}'\\];`), `đổi vai trò phải bỏ lọc ${read}`);
  }
  assert.match(list, /delete params\['productId'\];/);
  assert.match(list, /findKey\(col: any\): string \{\s*return col\?\.find\?\.param \|\| this\.getParamKey\(col\);/);
});

test('ô lọc Sản phẩm dùng đường gồm cả sản phẩm đã ngừng; ô của hộp dùng đường chỉ sản phẩm chuyển được; cả hai quyền Index', () => {
  const model = read(DIR, 'stock-transfer.model.ts');
  assert.match(model, /STOCK_TRANSFER_PRODUCT_FILTER_API = 'api\/main\/StockTransfer\/SearchFilterProducts';/);
  assert.match(service, /get productSearchUrl\(\): string \{\s*return this\.url \+ '\/SearchProducts';/);
  assert.doesNotMatch(form, /SearchFilterProducts|STOCK_TRANSFER_PRODUCT_FILTER_API/);
  const api = raw(REPO, '_contracts', 'modules', 'StockTransfer', 'api.yaml').replace(/\r\n/g, '\n');
  for (const action of ['SearchFilterProducts', 'SearchProducts', 'SearchPaged']) {
    assert.match(api, new RegExp(`- action: ${action}\\n(?:    .*\\n)*?    permission: Index\\n`), action);
  }
});

test('M1: chỉ đọc — không chọn dòng, hàng loạt, Excel, Lịch sử, Sửa / Xoá, chip trạng thái', () => {
  assert.doesNotMatch(list, /colSelect|bulkActions|exportBtn|importBtn|historyPageAction|historyRowAction|editRow|deleteRow|addBtn|initStatusChips/);
  assert.doesNotMatch(listHtml, /g-status-chips/);
});

test('M1: khoảng ngày sai thì KHÔNG gọi máy chủ; «Chuyển kho» theo Create, «Xem» và bấm đúp theo Detail', () => {
  assert.match(list, /override searchPage\(\): void \{\s*this\.rangeInvalid = dateRangeInvalid\([^;]+;\s*if \(this\.rangeInvalid\) \{[^}]*return;\s*\}\s*super\.searchPage\(\);/);
  assert.match(list, /pageBtn\('swap_horiz'[^\n]*role: this\.roleKey\.Create/);
  assert.match(list, /rowBtn\('visibility'[\s\S]*?role: this\.roleKey\.Detail/);
  assert.match(list, /openDetail\(row[^)]*\): void \{\s*if \(!row \|\| !this\.hasRole\(this\.roleKey\.Detail\)\) return;/);
  assert.match(list, /openEditDialog\(StockTransferFormComponent, null, 'dialog-lg'\)/);
  assert.match(list, /openEditDialog\(StockTransferDetailComponent, row, 'dialog-lg', \(\) => undefined\)/);
  assert.match(listHtml, /\(rowDblClick\)="openDetail\(\$event\)"/);
  assert.match(list, /get defaultPageSize\(\): number \{ return STOCK_TRANSFER_PAGE_SIZE; \}/);
});

test('M2: mã từ lần chờ theo người dùng + khách sạn; ghi trước khi gửi; khép CHỈ khi settled, bỏ CHỈ khi bị từ chối rõ; đọc lại dữ liệu không đụng lần chờ', () => {
  assert.match(form, /this\.intent = new TransferIntent\(appSessionStorage, pendingKey\(this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment\)\);/);
  assert.match(form, /const \{ requestId, ownRepeat \} = this\.intent\.next\(transferFingerprint\(raw\)\);[\s\S]*?createTransfer\(payload\)/);
  assert.match(form, /if \(outcome\.settled\) this\.intent\.settle\(requestId\);\s*else if \(outcome\.rejected\) this\.intent\.reject\(requestId\);\s*if \(outcome\.duplicate\) return this\.showDuplicate\(res, payload, ownRepeat\);/);
  assert.equal([...form.matchAll(/this\.intent\.\w+\(/g)].length, 3, 'chỉ next, settle, reject trên đường gửi — không làm mới / bỏ lần chờ khi nạp ngữ cảnh hay tồn');
  assert.doesNotMatch(form, /newRequestId/);
  const useNewDate = form.slice(form.indexOf('useNewDate(): void'), form.indexOf('override saveApi'));
  assert.doesNotMatch(useNewDate, /intent/);
  assert.match(useNewDate, /this\.loadContext\(true\)/);
});

test('M2: ERR-DUP không báo như vừa chuyển — câu từ phiếu máy chủ trả; không chắc là chính lần đang làm thì giữ hộp, cảnh báo và đọc lại tồn', () => {
  const dup = form.slice(form.indexOf('private showDuplicate('), form.indexOf('private applyChangedStock('));
  assert.match(dup, /const slip = result\?\.transfer;\s*const view = duplicateView\(slip, sent, ownRepeat\);/);
  assert.match(dup, /stock-transfer\.duplicate\.\$\{view\}/);
  assert.match(dup, /this\.slipParams\(slip, result\?\.unitName\)/);
  assert.match(dup, /if \(view === 'same'\) return \{ \.\.\.res, message: text \};\s*this\.topNote = \{ tone: 'warn', text, useNewDate: false \};\s*this\.loadStock\(\);[\s\S]*?return null;/);
  assert.doesNotMatch(dup, /successText|stock-transfer\.success|getRawValue/);
  for (const dictionary of [vi, en]) {
    const d = dictionary['stock-transfer'].duplicate;
    for (const p of ['{{created}}']) assert.ok(d.check.includes(p), `check thiếu ${p}`);
    for (const kind of ['same', 'changed', 'check']) for (const p of ['{{id}}', '{{quantity}}', '{{unit}}', '{{product}}', '{{from}}', '{{to}}', '{{note}}']) assert.ok(d[kind].includes(p), `${kind} thiếu ${p}`);
  }
  assert.match(vi['stock-transfer'].duplicate.same, /đã được ghi ở lần gửi trước/);
  assert.match(vi['stock-transfer'].duplicate.changed, /CHƯA được ghi/);
  assert.match(vi['stock-transfer'].duplicate.check, /\(tạo lúc \{\{created\}\}\)[\s\S]*Nếu đây là một lần chuyển mới, bấm «Chuyển kho» lần nữa/);
  assert.match(en['stock-transfer'].duplicate.check, /If this is a new transfer, press «Transfer stock» again/);
  assert.match(dup, /created: formatDmyHm\(slip\.createdDate\)/);
});

test('M2: thân lệnh gửi ngày hệ thống đã đọc + tồn kho nguồn đang hiện; lỗi theo ô trả về footer; toast có đối tượng', () => {
  assert.match(form, /const raw = this\.form\.getRawValue\(\) as TransferFormValues;/);
  assert.match(form, /buildTransferPayload\(raw, this\.systemDate, this\.stock\?\.fromStock \?\? null, requestId\)/);
  assert.match(form, /if \(outcome\.field\) return res;/);
  assert.match(form, /message: this\.successText\(/);
  assert.match(form, /transferBlocked\(this\.systemDate, this\.enough, this\.stock\?\.fromStock \?\? null\)/);
  assert.match(form, /get\('fromWarehouseId'\)\?\.valueChanges[\s\S]*?this\.revalidate\('toWarehouseId'\);\s*this\.loadStock\(\);/);
  assert.match(form, /this\.stockSubscription\?\.unsubscribe\(\);\s*this\.stock = null;/);
});

test('M2: ô số 3 chữ số lẻ, cho số âm đi vào để báo đúng câu, đổi câu từ chối; ô sản phẩm tìm ở máy chủ; footer theo Create', () => {
  assert.match(formHtml, /type="money" \[options\]="controlOptions\.quantity" \[maxDecimals\]="3" \[allowNegative\]="true" \[currency\]="unitName"/);
  assert.match(form, /statusChanges[\s\S]*?this\.relabelQuantityRejection\(\)/);
  assert.match(form, /imports: \[SharedModule, CtSelectForApiComponent\]/);
  assert.match(formHtml, /\[dataSource\]="productApiUrl"[\s\S]*?\[errorText\]="productError"/);
  assert.match(formHtml, /\[roleEdit\]="data\.roleKey\.Create"/);
  assert.match(formHtml, /\[hideSaveNew\]="true"/);
  assert.doesNotMatch(formHtml, /jumpToInvalid|deleteApi/);
  assert.match(formHtml, /controlOptions\.toWarehouseId" \[dataSource\]="targetOptions"/);
  assert.match(formHtml, /controlOptions\.fromWarehouseId" \[dataSource\]="sourceOptions"/);
  assert.match(form, /this\.targetOptions = warehouseOptions\(context\.warehouses, true, suffix\);/);
  assert.match(form, /this\.sourceOptions = warehouseOptions\(context\.warehouses, false, suffix\);/);
  assert.match(form, /expectedDate: \[\{ value: null, disabled: true \}\]/);
});

test('M3: chỉ đọc — footer chỉ «Đóng», bảng sổ kho là g-simple-table', () => {
  assert.doesNotMatch(detailHtml, /g-dialog-footer|history|edit/i);
  assert.match(detailHtml, /<g-simple-table \[columns\]="columns" \[rows\]="rows"/);
  assert.equal([...detailHtml.matchAll(/<g-button/g)].length, 1);
  assert.match(detail, /forkJoin\(\{ slip: this\.service\.detail\(id\), lines: this\.service\.movements\(id\) \}\)/);
  assert.match(detail, /this\.show\(dto, this\.responseAdapter\.payload<StockTransferMovementDTO\[\]>\(lines\) \?\? \[\]\)/);
});

test('route + quyền: RouterLink khớp script SSO; ba hành động khớp api.yaml và script', () => {
  const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
  assert.match(routes, /path: 'stock-transfer',[\s\S]*?StockTransferComponent/);
  const sqlDir = join(REPO, 'scripts', 'sql');
  const script = readdirSync(sqlDir).find((f) => f.endsWith('_stock-transfer.sql'));
  assert.ok(script, 'thiếu script SSO');
  const sql = raw(sqlDir, script);
  assert.match(sql, /N'stock-transfer', 0, 1\)/);
  const inSql = [...sql.matchAll(/\(N'StockTransfer', N'([A-Za-z]+)',/g)].map((x) => x[1]).sort();
  const api = raw(REPO, '_contracts', 'modules', 'StockTransfer', 'api.yaml');
  const inApi = [...new Set([...api.matchAll(/^\s+permission: ([A-Za-z]+)/gm)].map((x) => x[1]))].sort();
  const model = read(DIR, 'stock-transfer.model.ts');
  const inFe = [...model.match(/STOCK_TRANSFER_ROLE_ACTIONS = \[([^\]]+)\]/)[1].matchAll(/'([A-Za-z]+)'/g)].map((x) => x[1]).sort();
  assert.deepEqual(inSql, ['Create', 'Detail', 'Index']);
  assert.deepEqual(inApi, inSql);
  assert.deepEqual(inFe, inSql);
  assert.match(list, /override moduleName = 'StockTransfer';/);
});

test('i18n: vi / en cùng bộ khoá; mọi khoá mã dùng đều có', () => {
  assert.deepEqual(leaves(vi).sort(), leaves(en).sort());
  const known = new Set(leaves(vi));
  const files = [];
  const walk = (dir) => readdirSync(dir).forEach((n) => { const p = join(dir, n); if (statSync(p).isDirectory()) walk(p); else if (/\.(ts|html)$/.test(n)) files.push(p); });
  walk(DIR);
  const used = new Set(files.flatMap((f) => [...code(readFileSync(f, 'utf8')).matchAll(/'(stock-transfer\.[A-Za-z0-9_.-]+[A-Za-z0-9])'|"(stock-transfer\.[A-Za-z0-9_.-]+[A-Za-z0-9])"|title="(stock-transfer\.[A-Za-z0-9_.-]+)"|errorTitle="(stock-transfer\.[A-Za-z0-9_.-]+)"/g)].map((x) => x[1] || x[2] || x[3] || x[4])));
  for (const key of ['err.quantityPositive', 'err.quantityTooLarge', 'err.quantityScale', 'helpBody', 'modal-detail', 'duplicate.same', 'duplicate.check', 'duplicate.changed', 'duplicate.unknown']) used.add(`stock-transfer.${key}`);
  const missing = [...used].filter((k) => !known.has(k));
  assert.deepEqual(missing, []);
  assert.ok(used.size > 30, `chỉ thấy ${used.size} khoá — biểu thức dò hỏng?`);
});

test('i18n vi: câu lỗi KHỚP nguyên văn câu của máy chủ (StockTransferRules)', () => {
  const file = join(REPO, 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'StockTransferRules.cs');
  assert.ok(existsSync(file));
  const rules = raw(file);
  const server = (name) => rules.match(new RegExp(`${name} = "([^"]+)";`))[1];
  const err = vi['stock-transfer'].err;
  const pairs = {
    productRequired: 'MsgProductRequired', sourceRequired: 'MsgSourceRequired', targetRequired: 'MsgTargetRequired', sameWarehouse: 'MsgSameWarehouse',
    quantityPositive: 'MsgQuantityNotPositive', quantityTooLarge: 'MsgQuantityTooLarge', quantityScale: 'MsgQuantityScale', noteTooLong: 'MsgNoteTooLong', range: 'MsgRangeInvalid',
  };
  for (const [key, name] of Object.entries(pairs)) assert.equal(err[key], server(name), key);
  assert.equal(vi['stock-transfer'].noSystemDate, server('MsgNoSystemDate'));
  assert.equal(err.insufficient, 'Kho nguồn chỉ còn {{stock}} {{unit}}; không chuyển được {{quantity}}.');
});
