// =============================================================================
// stock-transfer-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Chuyển kho: NỐI DÂY giữa component / mẫu HTML / service / route / i18n và hàm thuần:
//   (1) service: đúng baseUrl và đúng đường dẫn; lệnh ghi qua mutation pipe; KHÔNG create / edit / delete / export;
//   (2) M1: cột + ô lọc do lõi vẽ (chọn nạp sẵn `items`; tham số khớp máy chủ — lessons #23), hàng tab chung của module Kho, KHÔNG chọn dòng / hàng loạt / Excel / Lịch sử, chặn gọi khi khoảng ngày sai, «Xem» + bấm đúp theo quyền Detail;
//   (3) M2: mã lấy từ `RequestIntent` dùng chung (khoá người dùng + khách sạn, ghi TRƯỚC khi gửi, khép chỉ khi `settled`); ERR-DUP đi đường riêng; thân lệnh gửi ngày hệ thống + tồn đang hiện; ô số 3 lẻ có đổi câu từ chối; footer theo quyền Create;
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
const detailSource = read(DIR, 'detail', 'stock-transfer-detail.source.ts');
const entry = read(DIR, 'form', 'stock-transfer-entry.ts');
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));

const leaves = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`]));

test('service: baseUrl, bảy đường dẫn riêng, lệnh ghi qua mutation pipe, không create / edit / delete / export', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/StockTransfer'/);
  for (const path of ['/SearchProducts', '/GetFilterOptions', '/GetFormContext', '/GetStock', '/GetById/', '/GetMovements/', '/CreateStockTransfer']) assert.ok(service.includes(path), path);
  assert.match(service, /applyMutationPipe\(this\.http\.post<[^;]+?\+ '\/CreateStockTransfer', payload\)\)/);
  assert.doesNotMatch(service, /\/(Edit|Delete|Export|BatchDelete|Import)\b/);
});

test('M1: cột theo spec; ô lọc là ô của lõi — chọn NẠP SẴN (items), hai kho chọn nhiều; không tự vẽ ô lọc', () => {
  const keys = [...list.matchAll(/\bcol\('([A-Za-z]+)'/g)].map((x) => x[1]);
  assert.deepEqual(keys, ['id', 'date', 'productId', 'fromWarehouseId', 'toWarehouseId', 'quantity', 'createdUser', 'note', 'createdDate']);
  assert.match(list, /col\('id', \{[^}]*find: \{ \.\.\.findNumber\(\), param: 'id' \}/);
  assert.match(list, /col\('date', \{[^}]*find: findDateRange\(\{ compact: true \}\) \}/);   // cột 170px: bản gọn — ô lọc đứng yên nên hai ô ngày không đủ chỗ (dev 2026-12-27)
  assert.match(list, /col\('productId', \{.*find: \{ type: 'select', param: 'productId', items: \(\) => this\.productFilterOptions \}/);
  assert.match(list, /col\('createdUser', \{.*find: \{ type: 'select', param: 'createdUser', items: \(\) => this\.creatorFilterOptions \}/);
  for (const key of ['fromWarehouseId', 'toWarehouseId']) {
    assert.match(list, new RegExp(`col\\('${key}', \\{.*find: \\{ type: 'select', multi: true, param: '${key}', items: \\(\\) => this\\.warehouseFilterOptions \\}`));
    assert.ok(listHtml.includes(`@case ('${key}')`), `ô lưới ${key}`);
  }
  // ô lọc do lõi vẽ: không #findTpl / headerFind, không ô tìm qua API (mở ra rỗng), không chữ lỗi tự vẽ dưới ô lọc (UL34)
  assert.doesNotMatch(listHtml, /findTpl|headerFind|g-cell-find|ct-select-for-storage|rangeInvalid|g-field__note--warn/);
  assert.doesNotMatch(list, /findSelectApi|select-api/);
  assert.match(list, /col\('note', \{[^}]*hidden: true/);
  assert.match(list, /col\('createdDate', \{[^}]*hidden: true/);
  // A-200 (dev 2026-12-15): không còn hàng tab chung của module Kho — «Chuyển kho» là mục menu phẳng (đứng thứ 3 của nhóm «Kho hàng»).
  assert.doesNotMatch(listHtml, /app-stock-tabs|g-tabs/);
  assert.doesNotMatch(list, /StockTabsComponent|stock-tabs/);
  assert.match(listHtml, /<g-header \[host\]="this" \[icon\]="'swap_horiz'" \/>/);
});

test('M1: tham số của MỌI cột lọc là khoá máy chủ đọc; đổi khách sạn thì bỏ lọc theo Id', () => {
  const command = raw(REPO, 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'Command', 'StockTransferSearchPagedCommand.cs');
  const serverKeys = new Set([...command.matchAll(/public [\w<>?]+\?? (\w+) \{ get; set; \}/g)].map((x) => x[1][0].toLowerCase() + x[1].slice(1)));
  const columns = list.split('\n').filter((line) => /\bcol\('/.test(line) && /\bfind: /.test(line)).map((line) => {
    const key = line.match(/\bcol\('(\w+)'/)[1];
    const field = line.match(/\bfield: '(\w+)'/)?.[1];
    const param = line.match(/\bparam: '(\w+)'/)?.[1];
    return { key, param: param || field || key, range: /findDateRange\(/.test(line) };
  });
  assert.deepEqual(columns.map((c) => c.key), ['id', 'date', 'productId', 'fromWarehouseId', 'toWarehouseId', 'createdUser']);
  for (const column of columns) {
    for (const sent of column.range ? [`${column.param}From`, `${column.param}To`] : [column.param]) assert.ok(serverKeys.has(sent), `cột ${column.key} gửi «${sent}» mà máy chủ không đọc`);
    if (!column.range) assert.match(list, new RegExp(`delete params\\['${column.param}'\\];`), `đổi vai trò phải bỏ lọc ${column.param}`);
  }
});

test('ô lọc Sản phẩm / Người tạo nạp sẵn qua GetFilterOptions (quyền Index); ô chọn của hộp vẫn chỉ sản phẩm chuyển được', () => {
  assert.match(service, /filterOptions\(\)[\s\S]*?\+ '\/GetFilterOptions'/);
  assert.match(service, /get productSearchUrl\(\): string \{\s*return this\.url \+ '\/SearchProducts';/);
  assert.doesNotMatch(form, /filterOptions|GetFilterOptions/);
  assert.doesNotMatch(service + list + read(DIR, 'stock-transfer.model.ts'), /SearchFilterProducts|STOCK_TRANSFER_PRODUCT_FILTER_API/);
  assert.match(list, /override searchPageApi\(\): Observable<any> \{\s*this\.loadWarehouses\(\);\s*this\.loadFilterOptions\(\);/);
  const api = raw(REPO, '_contracts', 'modules', 'StockTransfer', 'api.yaml').replace(/\r\n/g, '\n');
  assert.doesNotMatch(api, /SearchFilterProducts/);
  for (const action of ['GetFilterOptions', 'SearchProducts', 'SearchPaged']) {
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
  assert.match(list, /this\.transferEntry\.openForm\(\{\}, \(extra\) => \{[\s\S]*?super\.openEditDialog\(StockTransferFormComponent, null, 'dialog-lg', undefined, extra\);/);
  assert.match(list, /this\.transferEntry\.openDetail\(row\.id, \(extra\) => super\.openEditDialog\(StockTransferDetailComponent, row, 'dialog-lg', \(\) => undefined, extra\)\);/);
  assert.match(listHtml, /\(rowDblClick\)="openDetail\(\$event\)"/);
  assert.match(list, /get defaultPageSize\(\): number \{ return STOCK_TRANSFER_PAGE_SIZE; \}/);
});

test('lối mở hộp dùng chung: nạp trước rồi mở (openWhenReady), quyền theo controller StockTransfer, không mở hai lần, huỷ khi đổi khách sạn / rời màn', () => {
  assert.match(entry, /openWhenReady\(this\.service\.formContext\(\), \(ready\) => open\(\{ \.\.\.prefill, ready, \.\.\.this\.identity\(\) \}\)/);
  assert.match(entry, /openWhenReady\(loadTransferDetail\(this\.service, id\)/);
  assert.match(entry, /transferRoleKey\(\(action\) => roleKeyOf\(this\.roleContext, 'StockTransfer', action\)\)/);
  assert.match(entry, /if \(this\.busy\) return;/);
  assert.match(entry, /modulePrefix: 'stock-transfer', moduleName: 'StockTransfer'/);
  assert.match(list, /injector\.get\(DestroyRef\)\.onDestroy\(\(\) => this\.transferEntry\.dispose\(\)\);/);
  assert.match(list, /onContextChanged\(change: ContextChange\): void \{\s*this\.transferEntry\.dispose\(\);/);
});

test('M2: mã từ lần chờ theo người dùng + khách sạn (RequestIntent dùng chung, khoá lưu giữ nguyên); ghi trước khi gửi; khép CHỈ khi settled, bỏ CHỈ khi bị từ chối rõ', () => {
  assert.match(form, /this\.intent = new RequestIntent\(appSessionStorage, pendingKey\(this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment\)\);/);
  assert.match(form, /const content = transferFingerprint\(raw\);[\s\S]*?const \{ requestId, ownRepeat \} = this\.intent\.next\(content\);[\s\S]*?createTransfer\(payload\)/);
  assert.match(form, /if \(outcome\.settled\) this\.intent\.settle\(requestId\);\s*else if \(outcome\.rejected\) this\.intent\.reject\(requestId\);\s*if \(outcome\.duplicate\) return this\.showDuplicate\(res, payload, ownRepeat\);/);
  assert.equal([...form.matchAll(/this\.intent\.\w+\(/g)].length, 4, 'chỉ needsCheck, next, settle, reject trên đường gửi — không làm mới / bỏ lần chờ khi nạp ngữ cảnh hay tồn');
  assert.doesNotMatch(form, /newRequestId|TransferIntent/);
  assert.doesNotMatch(read(DIR, 'stock-transfer.util.ts'), /class TransferIntent|parsePendingTransfers/);
  const useNewDate = form.slice(form.indexOf('useNewDate(): void'), form.indexOf('override saveApi'));
  assert.doesNotMatch(useNewDate, /intent/);
  assert.match(useNewDate, /this\.loadContext\(true\)/);
});

test('M2: hai lần gửi chưa rõ kết quả đan nhau ⇒ nhắc kiểm sổ và KHÔNG gửi ở lần bấm đó (decisions #22)', () => {
  assert.match(form, /if \(this\.intent\.needsCheck\(content\)\) \{[^}]*'stock-transfer\.checkLedger'[^}]*\}[^}]*return null;\s*\}\s*const \{ requestId, ownRepeat \} = this\.intent\.next\(content\);/);
});

test('M2: lệnh ném lỗi (không nhận được kết quả) ⇒ ghi chú tại hộp rồi ném tiếp cho footer; không khép / bỏ lần chờ', () => {
  const lost = form.match(/res = await firstValueFrom\(this\.service\.createTransfer\(payload\)\);\s*\} catch \(error\) \{([\s\S]*?)throw error;/)?.[1];
  assert.ok(lost, 'phải bắt lỗi quanh lệnh gửi và ném tiếp');
  assert.match(lost, /this\.topNote = \{ tone: 'warn', text: this\.translate\.instant\('stock-transfer\.resultUnknown'\)/);
  assert.doesNotMatch(lost, /intent/);
});

test('M2: điền sẵn từ nơi gọi (sản phẩm hiện đúng nhãn, kho nguồn), điền kho đích khi chỉ có một, dùng lượt nạp trước một lần', () => {
  assert.match(form, /productId: \[idOrNull\(data\.productId\), \[Validators\.required,/);
  assert.match(formHtml, /\[selectedLabel\]="productLabel"/);
  assert.match(form, /takeReady\(this\.data, \(\) => this\.service\.formContext\(\)\)\.subscribe/);
  assert.match(form, /source\.setValue\(initialSourceId\(context\.warehouses, this\.data\.warehouseId\), \{ emitEvent: false \}\);\s*this\.fillOnlyTarget\(\);/);
  assert.match(form, /get\('fromWarehouseId'\)\?\.valueChanges[^;]*subscribe\(\(\) => \{\s*this\.fillOnlyTarget\(\);/);
  assert.match(form, /autoTargetId\(this\.warehouses, this\.form\.get\('fromWarehouseId'\)\?\.value, target\.value\)/);
});

test('M2: đổi sản phẩm / kho giữ số cũ CHỈ để hiển thị — kiểm thiếu hàng, expectedStock và khoá nút chỉ đọc tồn của đúng cặp', () => {
  assert.match(form, /this\.stockSubscription\?\.unsubscribe\(\);\s*this\.previousStock = this\.shownStock;\s*this\.stock = null;/);
  assert.match(form, /get shownStock\(\): StockTransferStockDTO \| null \{ return this\.stock \?\? this\.previousStock; \}/);
  const rules = form.slice(form.indexOf('private quantityRule('), form.indexOf('get productError('));
  assert.ok(rules.length > 0);
  assert.doesNotMatch(rules, /shownStock|previousStock/);
  const send = form.slice(form.indexOf('private async send('), form.indexOf('private showDuplicate('));
  assert.doesNotMatch(send, /shownStock|previousStock/);
  assert.match(form, /valueClass: 'g-text--muted'/);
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
});

test('M2: ô số 3 chữ số lẻ, cho số âm đi vào để báo đúng câu, đổi câu từ chối; ô sản phẩm tìm ở máy chủ; footer theo Create', () => {
  assert.match(formHtml, /type="money" \[options\]="controlOptions\.quantity" \[maxDecimals\]="3" \[allowNegative\]="true" \[currency\]="unitName"/);
  assert.match(form, /statusChanges[\s\S]*?this\.relabelQuantityRejection\(\)/);
  assert.match(form, /imports: \[SharedModule, CtSelectForApiComponent\]/);
  assert.match(formHtml, /\[dataSource\]="productApiUrl"[\s\S]*?\[errorText\]="productError"/);
  assert.match(formHtml, /\[roleEdit\]="data\.roleKey\.Create"/);
  assert.doesNotMatch(formHtml, /hideSaveNew/);   // D5a (dev chốt review UX 2026-12-24): «Lưu và thêm mới» của lõi BẬT — xem test «D5a» bên dưới
  assert.match(formHtml, /\[jumpToInvalid\]="true"/);   // đợt 4: nút Chuyển kho luôn bấm được, thiếu ô ⇒ nhảy tới ô lỗi
  assert.doesNotMatch(formHtml, /deleteApi/);
  assert.match(formHtml, /controlOptions\.toWarehouseId" \[dataSource\]="targetOptions"/);
  assert.match(formHtml, /controlOptions\.fromWarehouseId" \[dataSource\]="sourceOptions"/);
  assert.match(form, /this\.targetOptions = warehouseOptions\(context\.warehouses, true, suffix\);/);
  assert.match(form, /this\.sourceOptions = warehouseOptions\(context\.warehouses, false, suffix\);/);
  assert.match(form, /expectedDate: \[\{ value: null, disabled: true \}\]/);
});

test('M3: chỉ đọc — footer chỉ «Đóng», bảng sổ kho là g-simple-table gọn; nạp trước rồi mở, khung xương có trễ', () => {
  assert.doesNotMatch(detailHtml, /g-dialog-footer|history|edit/i);
  assert.match(detailHtml, /<g-simple-table \[columns\]="columns" \[rows\]="rows" \[dense\]="true"/);
  assert.equal([...detailHtml.matchAll(/<g-button/g)].length, 1);
  assert.match(detailSource, /forkJoin\(\{ slip: service\.detail\(id\), lines: service\.movements\(id\) \}\)/);
  assert.match(detail, /takeReady\(this\.data, \(\) => loadTransferDetail\(this\.service, this\.data\.dto\.id\)\)/);
  assert.match(detail, /this\.show\(dto, this\.responseAdapter\.payload<StockTransferMovementDTO\[\]>\(lines\) \?\? \[\]\)/);
  assert.match(detailHtml, /\[class\.is-invisible\]="!loadGate\.shown"/);
  assert.equal(vi['stock-transfer'].movementExport, 'Xuất kho');
  assert.equal(vi['stock-transfer'].movementImport, 'Nhập kho');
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

// ───────────── Review UX độc lập 2026-12-24 (dev chốt): S9 cột Sản phẩm một dòng · D5a «Lưu và thêm mới» giữ hai kho ─────────────
// Đột biến đã thử 2026-12-24 trên bản sao (STOCK_TRANSFER_WIRING_DIR, đối chứng xanh): thêm lại hideSaveNew · bỏ giữ Kho nguồn · bỏ xoá Sản phẩm · bỏ xoá Ghi chú · bỏ nhớ hai kho khi gửi · bỏ đọc lại tồn · g-stack hai dòng · title chỉ tên ⇒ mỗi đột biến làm ĐỎ đúng ca của nó.

test('S9: cột Sản phẩm của lưới MỘT dòng — tên đậm + mã nhạt, cắt «…», title đủ chữ (như lưới Tồn kho); không còn g-stack hai dòng', () => {
  const cell = listHtml.match(/@case \('productId'\) \{([\s\S]*?)\n    \}/)?.[1] ?? '';
  assert.match(cell, /<span class="g-text--truncate" \[attr\.title\]="productTitle\(element\)">/);
  assert.match(cell, /g-text--strong">\{\{ element\.productName \|\| '—' \}\}/);
  assert.match(cell, /g-text--xs g-text--muted g-ml-2">\{\{ element\.productCode \}\}/);
  assert.doesNotMatch(cell, /g-stack/);
  assert.match(list, /productTitle\(row: StockTransferDTO\): string \{\s*return productTitle\(row\.productName, row\.productCode\);/);
});

test('D5a: «Lưu và thêm mới» của lõi bật; sau lưu GIỮ Kho nguồn · Kho đích, XOÁ Sản phẩm · Số lượng · Ghi chú (hộp một sản phẩm, không phiếu nhiều dòng)', () => {
  assert.doesNotMatch(formHtml, /hideSaveNew/);
  assert.match(formHtml, /<g-dialog-footer [^>]*\[jumpToInvalid\]="true"/);
  // hai kho của lần gửi được nhớ NGAY khi gửi (trước await) — footer đã form.reset về giá trị lúc mở nên chỉ còn nhớ ở đây
  assert.match(form, /private lastWarehouses: \{ from: unknown; to: unknown \} \| null = null;/);
  assert.match(form, /this\.lastWarehouses = \{ from: raw\.fromWarehouseId, to: raw\.toWarehouseId \};\s*const content = transferFingerprint\(raw\);/);
});

test('D5a (hành vi): afterResetForNext giữ hai kho, xoá sản phẩm (kể cả điền sẵn) · số lượng · ghi chú, bỏ ghi chú đầu thân, đọc lại tồn', () => {
  const body = form.match(/\n  afterResetForNext\(\): void \{([\s\S]*?)\n  \}\n/)?.[1];
  assert.ok(body, 'không thấy afterResetForNext()');
  const run = (lastWarehouses, resetValues) => {
    const values = { ...resetValues };
    const control = (name) => ({ setValue: (v) => { values[name] = v; } });
    const calls = [];
    const self = {
      topNote: { tone: 'warn', text: 'cũ', useNewDate: false }, lastWarehouses, systemDate: '2026-12-24',
      form: { get: (name) => control(name) },
      revalidate: (name) => calls.push(`revalidate:${name}`), loadStock: () => calls.push('loadStock'),
    };
    new Function('dateOnlyToDate', `return function () {${body}\n}`)((s) => `date:${s}`).call(self);
    return { self, values, calls };
  };
  // footer đã form.reset về giá trị lúc mở: sản phẩm điền sẵn từ Tồn kho quay lại, hai kho trống
  const reset = { productId: 7, quantity: null, note: null, fromWarehouseId: null, toWarehouseId: null, expectedDate: null };
  const kept = run({ from: 1, to: 2 }, { ...reset, quantity: 5, note: 'x' });
  assert.equal(kept.values.fromWarehouseId, 1);
  assert.equal(kept.values.toWarehouseId, 2);
  assert.equal(kept.values.productId, null);
  assert.equal(kept.values.quantity, null);
  assert.equal(kept.values.note, null);
  assert.equal(kept.values.expectedDate, 'date:2026-12-24');
  assert.equal(kept.self.topNote, null);
  assert.deepEqual(kept.calls, ['revalidate:toWarehouseId', 'loadStock']);
  // chưa gửi lần nào (không có hai kho nhớ): không đè giá trị footer vừa đặt
  const fresh = run(null, { ...reset, fromWarehouseId: 9, toWarehouseId: 8 });
  assert.equal(fresh.values.fromWarehouseId, 9);
  assert.equal(fresh.values.toWarehouseId, 8);
  assert.equal(fresh.values.productId, null);
});

test('D5a: nhãn nút phụ do lõi cố định «Lưu và thêm mới» (không đổi được) — hộp KHÔNG tự đặt nhãn khác; ghi chú đầu thân không mất nghĩa', () => {
  assert.doesNotMatch(formHtml, /saveNewLabel|saveAndNewLabel/);
  assert.equal(JSON.stringify(vi).includes('Chuyển và chuyển tiếp'), false);
});
