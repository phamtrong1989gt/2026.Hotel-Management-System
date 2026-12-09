// =============================================================================
// measure-unit-wiring.test.mjs — NỐI DÂY của đơn vị tính THEO KHÁCH SẠN (A-97): màn danh mục (features/main/measure-unit) và hai màn DÙNG nó (product, service).
//   Canh: (1) không còn categoryData.units / [CategorySql] của Unit; (2) lesson #1 — ô lọc Đơn vị ở #findTpl so khoá `unitId_find`, ô lưới hiện `unitName`; (3) đổi vai trò ⇒ bỏ lọc + tải lại;
//   (4) hộp Thêm / Sửa nạp đơn vị qua API có phạm vi; (5) HỢP ĐỒNG với BE: route SearchUnits, quyền Index, tham số `unitIds`, hình MinUnitDTO.
// Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / gọi BE.
// Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `UNIT_WIRING_FEATURES` trỏ tới bản sao thư mục `features` đã bị phá.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const FEATURES = process.env.UNIT_WIRING_FEATURES || join(APP, 'features');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const KIT = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit);
// Bỏ chú thích khối, chú thích dòng và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '').replace(/\r/g, '');
const read = (...p) => code(readFileSync(join(FEATURES, 'main', ...p), 'utf8'));
const be = (...p) => { const f = join(BE, ...p); return existsSync(f) ? code(readFileSync(f, 'utf8')) : null; };
const bodyOf = (text, signature) => {
  const found = new RegExp(`\\n  ${signature}[^\\n]*?(?:\\{[^\\n]*\\}\\n|[\\s\\S]*?\\n  \\};?\\n)`).exec(text)?.[0] ?? '';
  assert.ok(found, `không thấy thân: ${signature}`);
  return found;
};

const CONSUMERS = [
  { name: 'product', constant: 'PRODUCT_UNIT_FILTER_PARAM', controller: 'ProductController.cs', command: 'ProductSearchPagedCommand.cs' },
  { name: 'service', constant: 'SERVICE_UNIT_FILTER_PARAM', controller: 'ServiceController.cs', command: 'ServiceSearchPagedCommand.cs' },
];

test('Danh mục đơn vị tính: đổi vai trò (account) ⇒ tải lại lưới; không gửi hotelId; câu trợ giúp nói theo khách sạn', () => {
  const list = read('measure-unit', 'measure-unit.component.ts');
  // A-140 C7: cùng đơn vị ⇒ tải lại; đơn vị khác ⇒ bỏ dòng + xoá lọc (hành vi đo ở catalog-edit-stamp.test.mjs).
  const ctx = bodyOf(list, 'protected override onContextChanged\\(change: ContextChange\\)');
  assert.match(ctx, /if \(change\.kind !== 'account'\) return;/);
  assert.match(ctx, /if \(department === this\.loadedDepartment\) \{\s*this\.search\(\);\s*return;/);
  assert.match(ctx, /this\.setDefaultFind\(\);/);
  for (const file of ['measure-unit.component.ts', 'measure-unit.service.ts', 'measure-unit.model.ts']) assert.doesNotMatch(read('measure-unit', file), /hotelId/i, file);
  for (const [lang, phrase] of [['vi', 'của khách sạn đang mở'], ['en', 'of the current hotel']]) {
    const text = JSON.parse(readFileSync(join(FEATURES, 'main', 'measure-unit', 'i18n', `${lang}.json`), 'utf8'))['measure-unit'].helpBody;
    assert.ok(text.includes(phrase), `${lang}: ${text.slice(0, 80)}`);
  }
});

for (const { name, constant, controller, command } of CONSUMERS) {
  const list = () => read(name, `${name}.component.ts`);
  const listHtml = () => read(name, `${name}.component.html`);
  const edit = () => read(name, 'edit', `${name}-edit.component.ts`);

  test(`${name}: lưới hiện unitName máy chủ trả; ô lọc chọn nhiều so ĐÚNG khoá unitId_find (lesson #1) và ghi tham số ${constant}`, () => {
    assert.match(list(), new RegExp(`col\\('unitId', \\{ field: 'unitName'[^\\n]*cell: cellText\\(\\), find: \\{ \\.\\.\\.findNumber\\(\\), param: ${constant} \\} \\}\\)`));
    assert.match(listHtml(), /\[headerFind\]="findTpl"/);
    assert.match(listHtml(), /@if \(col\.key === 'unitId_find'\) \{\s*<ct-select-for-storage class="input-sm mb-0" \[multiline\]="true" \[isNumber\]="true" valueField="id" nameField="name" \[dataSource\]="unitFilterOptions"\s*\[ngModel\]="params\['unitIds'\]" \(ngModelChange\)="setFindValue\(col, \$event\)" \(enter\)="runSearch\(\)">/);
    assert.deepEqual([...listHtml().matchAll(/col\.key === '(\w+)'/g)].map((m) => m[1]), ['unitId_find']);
    // Nhánh còn lại giữ ô lọc mặc định của lõi, khoá tham số đọc cả find.param.
    assert.match(listHtml(), /<g-cell-find \[col\]="col" \[type\]="col\.find_type" \[value\]="params\[findKey\(col\)\]" \(valueChange\)="setFindValue\(col, \$event\)" \[search\]="runSearch"/);
    assert.match(bodyOf(list(), 'findKey\\(col: any\\): string'), /return col\?\.find\?\.param \|\| this\.getParamKey\(col\);/);
    assert.match(readFileSync(join(KIT, 'platform', 'ui', 'base', 'base-main-module.component.ts'), 'utf8'), /c\.key \+ '_find'/, 'lõi không còn dựng khoá <cột>_find');
  });

  test(`${name}: đơn vị nạp qua SearchUnits (không categoryData); đổi vai trò ⇒ bỏ lọc, nạp lại, tải lại lưới`, () => {
    for (const text of [list(), listHtml(), edit()]) assert.doesNotMatch(text, /categoryData[^\n]*units|cellCategory\('units'\)|findSelect\('units'/);
    assert.match(list(), /createUnitOptionsLoader\(\s*\(done\) => this\.service\.searchUnits\(\)/);
    assert.match(bodyOf(list(), 'private loadUnits\\(\\): void'), /if \(this\.hasRole\(this\.roleKey\.Index\)\) this\.unitLoader\.load\(\);/);
    assert.match(bodyOf(list(), 'override searchPageApi\\(\\)'), /this\.loadUnits\(\);\s*return super\.searchPageApi\(\);/);
    const changed = bodyOf(list(), 'protected override onContextChanged\\(change: ContextChange\\)');
    assert.match(changed, new RegExp(`applyUnitListContext\\(change, this\\.params as unknown as Record<string, unknown>, ${constant}, this\\.unitLoader\\)`));
    // A-142: nhánh `account` thành khối (đổi khách sạn ⇒ tăng hotelTurn, bỏ dòng) nhưng hành vi giữ nguyên: đổi vai trò ⇒ LUÔN search() (ở mức khối account, KHÔNG lồng trong nhánh đổi đơn vị); còn lại reload ⇒ loadUnits().
    assert.match(changed, /if \(change\.kind === 'account'\) \{[\s\S]*?\n {6}this\.search\(\);[^\n]*\n {4}\} else if \(reload\) this\.loadUnits\(\);/);
  });

  test(`${name}: hộp Thêm / Sửa nạp đơn vị lúc mở, lọc đơn vị ngừng (giữ đơn vị đang gắn), hộp Thêm bỏ đơn vị lạc danh sách mới, lỗi hiện ghi chú`, () => {
    assert.match(edit(), /createUnitOptionsLoader\(\s*\(done\) => this\.service\.searchUnits\(\)/);
    assert.match(bodyOf(edit(), 'ngOnInit\\(\\)'), /\n {4}this\.unitLoader\.load\(\);/);   // trong THÂN ngOnInit, không phải ở onContextChanged
    assert.match(edit(), /return this\.unitMemo\.get\(this\.units, numOrNull\(this\.form\?\.get\('unitId'\)\?\.value\) \?\? this\.data\?\.dto\?\.unitId \?\? null\);/);
    assert.match(edit(), /if \(state === 'ready' && this\.isCreate && control\?\.value != null && !unitInOptions\(options, control\.value\)\) control\.setValue\(null\);/);
    assert.match(bodyOf(edit(), 'protected override onContextChanged\\(change: ContextChange\\)'), /if \(!reloadsUnitOptions\(change\)\) return;\s*this\.unitLoader\.reset\(\);\s*this\.unitLoader\.load\(\);/);
    assert.match(read(name, 'edit', `${name}-edit.component.html`) + edit(), /note\.unitsFailed/);
    for (const lang of ['vi', 'en']) assert.ok(JSON.parse(readFileSync(join(FEATURES, 'main', name, 'i18n', `${lang}.json`), 'utf8'))[name].note.unitsFailed, `${lang}: thiếu note.unitsFailed`);
  });

  test(`${name}: HỢP ĐỒNG với BE — route SearchUnits (GET, quyền Index), tham số lọc unitIds ↔ UnitIds, hình MinUnitDTO ↔ UnitOption`, (t) => {
    assert.match(read(name, `${name}.service.ts`), /searchUnits\(\): Observable<ApiResponseData<UnitOption\[\]>> \{\s*return this\.applyDefaultPipe\(this\.http\.get<ApiResponseData<UnitOption\[\]>>\([^)]*\/SearchUnits/);
    const ctrl = be('Controllers', controller);
    if (ctrl === null) return t.skip('repo không kèm BE');
    assert.match(ctrl, /\[AuthorizePermission\("Index"\)\]\s*\[HttpGet\("SearchUnits"\)\]\s*public async Task<APIResponse<List<MinUnitDTO>>> SearchUnits\(CancellationToken ct\)/);
    assert.match(be('Application', 'Command', command), /List<int>\?? UnitIds/);
    const dto = [...be('Application', 'DTO', 'MinUnitDTO.cs').matchAll(/public [\w<>?]+ (\w+) \{ get; set; \}/g)].map((m) => m[1][0].toLowerCase() + m[1].slice(1)).sort();
    const shape = /export interface UnitOption \{([\s\S]*?)\n\}/.exec(code(readFileSync(join(FEATURES, 'shared', 'unit-options.util.ts'), 'utf8')))?.[1] ?? '';
    assert.deepEqual([...shape.matchAll(/^\s*(\w+)\??:/gm)].map((m) => m[1]).sort(), dto);
  });
}

test('BE: Unit là entity theo khách sạn — không [CategorySql] (không còn categoryData.Units)', (t) => {
  const unit = be('Domain', 'Unit.cs');
  if (unit === null) return t.skip('repo không kèm BE');
  assert.doesNotMatch(unit, /CategorySql/);
  assert.match(unit, /class Unit : IAggregateRoot, IHotelScoped/);
});
