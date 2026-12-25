// =============================================================================
// notification-template-wiring.test.mjs — nối dây màn Mẫu thông báo với máy chủ và i18n:
//   (1) vi / en cùng bộ khoá lá và tham số; (2) hộp Tắt hàng loạt đủ khoá theo `countConfirmI18nKeys` của lõi; (3) MỌI ô lọc của lưới gửi đúng một thuộc tính của lệnh tìm ở máy chủ
//   (khoá = find.param ?? field ?? key — cùng cách `findParamKey` của lõi; lessons #23); (4) đường API và tên trường cờ xác nhận khớp mã máy chủ.
//   Mỗi phép nối dây có ca ĐỘT BIẾN trên bản sao chuỗi chứng minh bắt được (lessons #3).
//   Chạy: `node --test scripts/tests/notification-template-wiring.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const CORE_UI = join(HERE, '..', '..', '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui');
const DIR = join(APP, 'features', 'main', 'notification-template');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');

const read = (path) => readFileSync(path, 'utf8').replace(/\r\n/g, '\n');
const component = read(join(DIR, 'notification-template.component.ts'));
const service = read(join(DIR, 'notification-template.service.ts'));
const searchCommand = read(join(BE, 'Application', 'Command', 'NotificationTemplateSearchPagedCommand.cs'));
const controller = read(join(BE, 'Controllers', 'NotificationTemplateController.cs'));

let core;
let model;
const cleanups = [];

before(async () => {
  const a = await loadTs(join(CORE_UI, 'dialogs', 'count-confirm', 'count-confirm.ts'));
  core = a.mod;
  cleanups.push(a.cleanup);
  const b = await loadTs(join(DIR, 'notification-template.model.ts'));
  model = b.mod;
  cleanups.push(b.cleanup);
});

after(() => cleanups.forEach((fn) => fn?.()));

const vi = JSON.parse(read(join(DIR, 'i18n', 'vi.json')));
const en = JSON.parse(read(join(DIR, 'i18n', 'en.json')));

function leafMap(obj, prefix = '') {
  const out = {};
  for (const [k, v] of Object.entries(obj)) {
    if (v !== null && typeof v === 'object') Object.assign(out, leafMap(v, `${prefix}${k}.`));
    else out[`${prefix}${k}`] = v;
  }
  return out;
}
const params = (s) => [...new Set([...String(s).matchAll(/\{\{\s*(\w+)\s*\}\}/g)].map((m) => m[1]))].sort();

test('vi và en cùng khoá lá, cùng tham số; mọi khoá mã màn dùng đều tồn tại', () => {
  const a = leafMap(vi);
  const b = leafMap(en);
  assert.deepEqual(Object.keys(a).sort(), Object.keys(b).sort());
  for (const key of Object.keys(a)) assert.deepEqual(params(a[key]), params(b[key]), key);

  const sources = ['notification-template.component.ts', 'notification-template.component.html', 'edit/notification-template-edit.component.ts',
    'edit/notification-template-edit.component.html', 'preview/notification-template-preview.component.html', 'notification-template-form.util.ts'].map((f) => read(join(DIR, f))).join('\n');
  const used = [...sources.matchAll(/['"](notification-template\.[A-Za-z0-9_.-]+[A-Za-z0-9])['"]/g)].map((m) => m[1]);
  assert.ok(used.length > 15, 'phép quét khoá phải thấy khoá thật');
  for (const key of used) {
    const found = a[key] !== undefined || Object.keys(a).some((k) => k.startsWith(`${key}.`));
    assert.ok(found, `thiếu khoá i18n ${key}`);
  }
  for (const key of ['confirm.ok', 'confirm.cancel', 'confirm.optOut.title', 'confirm.deactivate.title']) assert.ok(a[`notification-template.${key}`], key);
});

test('hộp Tắt hàng loạt (M7) đủ năm khoá của lõi và nhận đúng tham số', () => {
  const flat = leafMap(vi);
  const keys = core.countConfirmI18nKeys('notification-template.confirm.deactivateBulk');
  for (const key of keys) assert.ok(flat[key], key);
  assert.deepEqual(params(flat['notification-template.confirm.deactivateBulk.line']), ['code', 'n']);
  assert.deepEqual(params(flat['notification-template.confirm.deactivateBulk.title']), ['n']);
});

/** Khoá tham số mà mỗi ô lọc của lưới ghi ra (find.param ?? field ?? key). */
function filterParams(source) {
  const block = source.slice(source.indexOf('override columnConfigs'), source.indexOf('colAction(),'));
  const columns = block.split(/\n {4}col\('/).slice(1);
  return columns.filter((text) => /find(\s*:|Text\(|Bool\(|Select\()/.test(text) && /find:/.test(text)).map((text) => {
    const key = /^([A-Za-z]+)'/.exec(text)[1];
    return /param:\s*'([A-Za-z]+)'/.exec(text)?.[1] ?? /\bfield:\s*'([A-Za-z]+)'/.exec(text)?.[1] ?? key;
  });
}
const commandProps = new Set([...searchCommand.matchAll(/public\s+[\w<>?]+\s+(\w+)\s*\{\s*get;/g)].map((m) => m[1].toLowerCase()));
const unknownParams = (source) => filterParams(source).filter((p) => !commandProps.has(p.toLowerCase()));

test('mỗi ô lọc gửi đúng thuộc tính của NotificationTemplateSearchPagedCommand; đột biến bỏ `param` bị bắt', () => {
  assert.deepEqual([...filterParams(component)].sort(), ['channel', 'code', 'isActive', 'name', 'subject', 'triggerCode']);
  assert.deepEqual(unknownParams(component), []);
  const mutated = component.replace(", param: 'triggerCode'", '');
  assert.notEqual(mutated, component);
  assert.deepEqual(unknownParams(mutated), ['triggerName']);
});

/** Kiểu ô lọc khai ở cột Trạng thái (`isActive`). */
function statusFilterType(source) {
  const column = source.slice(source.indexOf("col('isActive'"), source.indexOf("col('updatedDate'"));
  return /find:\s*\{\s*type:\s*'(\w+)'/.exec(column)?.[1] ?? /find:\s*find(\w+)\(/.exec(column)?.[1] ?? null;
}

test('ô lọc Trạng thái dùng kiểu `status` của lõi (nhãn «Sử dụng / Không sử dụng»), gửi isActive true / false cho thuộc tính bool? của lệnh tìm', () => {
  assert.equal(statusFilterType(component), 'status');
  assert.equal(statusFilterType(component.replace(/find: \{ type: 'status'[^}]*\},/, 'find: findBool(),')), 'Bool', 'đột biến quay về ô «Có / Không» bị thấy');
  assert.match(searchCommand, /public bool\? IsActive \{/);

  const cell = read(join(CORE_UI, 'table', 'g-cell-find', 'g-cell-find.component.ts'));
  const status = /@case \('status'\) \{ (<ct-select-for-bool[^>]*>)/.exec(cell)?.[1] ?? '';
  // Lõi 7.2: nhãn đi qua flagLabel() — cột không khai trueLabel / falseLabel ở FindDef thì status giữ «Sử dụng / Không sử dụng».
  assert.ok(status.includes('(ngModelChange)="onValueChange($event)"') && status.includes('flagLabel(true)') && status.includes('flagLabel(false)'), 'lõi vẽ status bằng ct-select-for-bool, nhãn qua flagLabel, cùng đường phát giá trị như bool');
  assert.ok(cell.includes("this.ftype === 'status') return on ? 'Sử dụng' : 'Không sử dụng'"), 'status không khai nhãn riêng thì giữ «Sử dụng / Không sử dụng»');
  const select = read(join(CORE_UI, 'forms', 'ct-select-for-bool', 'ct-select-for-bool.component.ts'));
  assert.match(select, /trueLabel: string = 'Sử dụng'/);
  assert.match(select, /falseLabel: string = 'Không sử dụng'/);
});

/** Tham số `sortby` mỗi cột gửi (`field ?? key`, trừ cột được màn đổi tên ở handleSortData — cùng cách `handleSortData` của lõi) mà máy chủ không cho sắp. */
function unsortable(source) {
  const service = read(join(BE, 'Application', 'NotificationTemplateService.cs'));
  const allowed = new Set([...(/_sortableFields[\s\S]*?\{([\s\S]*?)\};/.exec(service)?.[1] ?? '').matchAll(/"(\w+)"/g)].map((m) => m[1].toLowerCase()));
  const renamed = new Map([...source.matchAll(/active === '(\w+)' \? \{ \.\.\.e, active: '(\w+)' \}/g)].map((m) => [m[1], m[2]]));
  const block = source.slice(source.indexOf('override columnConfigs'), source.indexOf('colAction(),'));
  return block.split(/\n {4}col\('/).slice(1).map((text) => {
    const key = /^([A-Za-z]+)'/.exec(text)[1];
    return renamed.get(key) ?? /\bfield:\s*'([A-Za-z]+)'/.exec(text)?.[1] ?? key;
  }).filter((p) => !allowed.has(p.toLowerCase()));
}

test('mỗi cột sắp được gửi đúng tên cột máy chủ cho sắp; đột biến bỏ đổi tên cột Loại bị bắt', () => {
  assert.deepEqual(unsortable(component), []);
  const mutated = component.replace("active: 'TriggerCode'", "active: 'triggerName'");
  assert.notEqual(mutated, component);
  assert.deepEqual(unsortable(mutated), ['triggerName']);
});

/** Đường GET / POST riêng của dịch vụ FE không có action tương ứng ở controller. */
function missingRoutes(source) {
  const routes = new Set([...controller.matchAll(/\[Http(?:Get|Post|Put|Delete)\("([A-Za-z]+)/g)].map((m) => m[1]));
  const called = [...source.matchAll(/['"`](?:\$\{this\.url\})?\/([A-Z][A-Za-z]+)/g)].map((m) => m[1]).filter((p) => p !== 'Api');
  return called.filter((p) => !routes.has(p));
}

test('đường API của dịch vụ FE khớp controller; tên cờ xác nhận khớp lệnh máy chủ', () => {
  assert.deepEqual(missingRoutes(service), []);
  assert.ok(service.includes("'/api/main/NotificationTemplate'"));
  assert.deepEqual(missingRoutes(service.replace("'/BatchDeactivate'", "'/BatchDisable'")), ['BatchDisable']);

  const create = read(join(BE, 'Application', 'Command', 'CreateNotificationTemplateCommand.cs'));
  const edit = read(join(BE, 'Application', 'Command', 'EditNotificationTemplateCommand.cs'));
  const bulk = read(join(BE, 'Application', 'Command', 'NotificationTemplateBatchDeactivateRequest.cs'));
  assert.ok(create.includes(` ${model.FIELD_CONFIRM_MISSING_OPT_OUT} {`));
  assert.ok(edit.includes(` ${model.FIELD_CONFIRM_DEACTIVATE} {`));
  assert.ok(edit.includes(` ${model.FIELD_ROW_VERSION} {`));
  assert.ok(bulk.includes(` ${model.FIELD_CONFIRM_IN_USE} {`));
  assert.ok(service.includes('confirmInUse'));
});

/** Chỗ màn dùng hàm thuần của vòng lưu / M7 / lỗi máy chủ — thiếu một chỗ là hàm đã kiểm không được màn gọi. */
function unwired(edit, list) {
  return [
    ['vòng lưu', /saveWithConfirmations<[\s\S]*?ask: \(kind, message\) => this\.askWarning\(kind, message\)/.test(edit)],
    ['chặn lưu khi chưa nạp bản đầy đủ', /saveBlockedKey\(isEdit, this\.detailLoaded[,)]/.test(edit)],
    ['đặt cờ đã nạp theo phản hồi GetById', /this\.detailLoaded = this\.responseAdapter\.mutation\(rs\)\.ok/.test(edit)],
    ['lỗi máy chủ theo ô dùng hàm lõi', /placeServerFieldError\(this\.form, result\.field, result\.message\)/.test(edit)],
    ['M7', /needsConfirm = needsDeactivateConfirm\(res\)/.test(list) && /batchDeactivate\(rows, needsConfirm\)/.test(list)],
    // A-140 C7 (khuôn notification-rule): đổi khách sạn khi hộp / lưới đang mở.
    ['hộp: nhận đổi khách sạn', /override onContextChanged[\s\S]*?currentDepartment !== this\.openedDepartment[\s\S]*?this\.hotelChanged = true/.test(edit)],
    ['hộp: chặn Lưu khi đổi khách sạn', /saveBlockedKey\(isEdit, this\.detailLoaded, this\.hotelChanged\)/.test(edit)],
    ['hộp: không gửi khi đóng / đổi khách sạn', /send: \(flags\) => \{\s*[^\n]*\n\s*if \(this\.closed \|\| this\.hotelChanged\) return Promise\.resolve\(null\);/.test(edit) && /onDestroy\(\(\) => \(this\.closed = true\)\)/.test(edit)],
    ['hộp: xoá chặn khi đóng / đổi khách sạn', /override deleteApi[\s\S]*?writeGuard\(\{ closed: this\.closed, hotelChanged: this\.hotelChanged \}\)[\s\S]*?done\(null\)/.test(edit) && /checkDelete[\s\S]*?const guard = writeGuard\(/.test(edit)],
    ['lưới: lượt khách sạn', /override onContextChanged[\s\S]*?this\.hotelTurn\+\+;[\s\S]*?this\.listData = \[\];/.test(list)],
    ['lưới: lô bắt đầu ở lượt cũ không gửi', /override confirmBulk[\s\S]*?this\.sameTurn\(turn, \(\) => apiCall\(ids, note\)\)/.test(list)
      && /sameTurn\(turn, \(\) => this\.service\.batchActivate\(rows\)\)/.test(list) && /sameTurn\(turn, \(\) => this\.service\.batchDeactivate\(rows, needsConfirm\)\)/.test(list)
      && /turn === this\.hotelTurn \? call\(\) : EMPTY/.test(list)],
  ].filter(([, ok]) => !ok).map(([name]) => name);
}

test('màn nối đúng các hàm thuần; đột biến bỏ từng chỗ bị bắt', () => {
  const edit = read(join(DIR, 'edit', 'notification-template-edit.component.ts'));
  assert.deepEqual(unwired(edit, component), []);
  assert.deepEqual(unwired(edit.replace('saveBlockedKey(isEdit, this.detailLoaded, this.hotelChanged)', 'null'), component), ['chặn lưu khi chưa nạp bản đầy đủ', 'hộp: chặn Lưu khi đổi khách sạn']);
  assert.deepEqual(unwired(edit.replace('placeServerFieldError(this.form,', 'showFieldError(this.form,'), component), ['lỗi máy chủ theo ô dùng hàm lõi']);
  assert.deepEqual(unwired(edit, component.replace('batchDeactivate(rows, needsConfirm)', 'batchDeactivate(rows, true)')), ['M7', 'lưới: lô bắt đầu ở lượt cũ không gửi']);
});

test('đổi khách sạn khi hộp / lưới đang mở (A-140 C7): mỗi chỗ nối có đột biến bị bắt', () => {
  const edit = read(join(DIR, 'edit', 'notification-template-edit.component.ts'));
  const mutate = (source, from, to) => {
    const out = source.replace(from, to);
    assert.notEqual(out, source, `đột biến phải đổi mã: ${from}`);
    return out;
  };
  assert.deepEqual(unwired(mutate(edit, 'this.hotelChanged = true;', ''), component), ['hộp: nhận đổi khách sạn']);
  assert.deepEqual(unwired(mutate(edit, 'saveBlockedKey(isEdit, this.detailLoaded, this.hotelChanged)', 'saveBlockedKey(isEdit, this.detailLoaded)'), component), ['hộp: chặn Lưu khi đổi khách sạn']);
  assert.deepEqual(unwired(mutate(edit, 'if (this.closed || this.hotelChanged) return Promise.resolve(null);', ''), component), ['hộp: không gửi khi đóng / đổi khách sạn']);
  assert.deepEqual(unwired(mutate(edit, 'if (writeGuard({ closed: this.closed, hotelChanged: this.hotelChanged })) { done(null); return; }', ''), component), ['hộp: xoá chặn khi đóng / đổi khách sạn']);
  assert.deepEqual(unwired(mutate(edit, 'const guard = writeGuard(', 'const guard = ('), component), ['hộp: xoá chặn khi đóng / đổi khách sạn']);
  assert.deepEqual(unwired(edit, mutate(component, 'this.hotelTurn++;', '')), ['lưới: lượt khách sạn']);
  assert.deepEqual(unwired(edit, mutate(component, 'this.sameTurn(turn, () => apiCall(ids, note))', 'apiCall(ids, note)')), ['lưới: lô bắt đầu ở lượt cũ không gửi']);
  assert.deepEqual(unwired(edit, mutate(component, 'this.sameTurn(turn, () => this.service.batchActivate(rows))', 'this.service.batchActivate(rows)')), ['lưới: lô bắt đầu ở lượt cũ không gửi']);
  assert.deepEqual(unwired(edit, mutate(component, 'turn === this.hotelTurn ? call() : EMPTY', 'call()')), ['lưới: lô bắt đầu ở lượt cũ không gửi']);
});

test('hộp hiện dải «khách sạn đã đổi» như hộp Quy tắc (A-145); đột biến bỏ dải bị bắt', () => {
  const html = read(join(DIR, 'edit', 'notification-template-edit.component.html'));
  const band = (source) => /@if \(hotelChanged\) \{\s*<div class="g-note g-note--error">[\s\S]*?'notification-template\.error\.hotelChanged' \| translate/.test(source);
  assert.equal(band(html), true);
  assert.equal(band(html.replace('@if (hotelChanged) {', '@if (false) {')), false);
});

test('route FE đăng ký đúng RouterLink của script SSO', () => {
  const routes = read(join(APP, 'features', 'main', 'main.routes.ts'));
  assert.match(routes, /path: 'notification-template',[\s\S]{0,300}NotificationTemplateComponent/);
  const sql = read(join(ROOT, '..', 'scripts', 'sql', '2026-11-29_sso-091_notification-template.sql'));
  assert.ok(sql.includes("N'notification-template'"));
});
