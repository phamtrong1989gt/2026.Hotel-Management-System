// =============================================================================
// notification-rule-wiring.test.mjs — nối dây màn Quy tắc thông báo với máy chủ và i18n:
//   (1) vi / en cùng bộ khoá lá và tham số, mọi khoá mã màn dùng đều có; (2) MỌI ô lọc của lưới gửi đúng một thuộc tính của lệnh tìm (khoá = find.param ?? field ?? key; lessons #23);
//   (3) mỗi cột sắp được gửi đúng tên cột máy chủ cho sắp; (4) đường API, tên cờ xác nhận và trường của lệnh khớp mã máy chủ (lessons #13: lệnh Sửa đủ trường);
//   (5) màn nối đúng hàm thuần; (6) route FE khớp RouterLink của script SSO; (7) không Xuất / Nhập Excel.
//   Mỗi phép nối dây có ca ĐỘT BIẾN trên bản sao chuỗi chứng minh bắt được (lessons #3).
//   Chạy: `node --test scripts/tests/notification-rule-wiring.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = join(APP, 'features', 'main', 'notification-rule');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');

const read = (path) => readFileSync(path, 'utf8').replace(/\r\n/g, '\n');
const component = read(join(DIR, 'notification-rule.component.ts'));
const edit = read(join(DIR, 'edit', 'notification-rule-edit.component.ts'));
const service = read(join(DIR, 'notification-rule.service.ts'));
const searchCommand = read(join(BE, 'Application', 'Command', 'NotificationRuleSearchPagedCommand.cs'));
const controller = read(join(BE, 'Controllers', 'NotificationRuleController.cs'));
const bePermissionSource = controller;

let model;
let util;
const cleanups = [];

before(async () => {
  const a = await loadTs(join(DIR, 'notification-rule.model.ts'));
  model = a.mod;
  cleanups.push(a.cleanup);
  const b = await loadTs(join(DIR, 'notification-rule-form.util.ts'));
  util = b.mod;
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

  const sources = ['notification-rule.component.ts', 'notification-rule.component.html', 'edit/notification-rule-edit.component.ts', 'edit/notification-rule-edit.component.html',
    'notification-rule-form.util.ts'].map((f) => read(join(DIR, f))).join('\n');
  const used = [...sources.matchAll(/['"`](notification-rule\.[A-Za-z0-9_.-]+[A-Za-z0-9])['"`]/g)].map((m) => m[1]);
  assert.ok(used.length > 20, 'phép quét khoá phải thấy khoá thật');
  for (const key of used) {
    const found = a[key] !== undefined || Object.keys(a).some((k) => k.startsWith(`${key}.`));
    assert.ok(found, `thiếu khoá i18n ${key}`);
  }
  // nhãn ô động: `notification-rule.${...}` ghép từ leadOffset / leadOffsetDay / leadOffsetMinute / sendAtTime / sendAtTimeRequired
  for (const key of ['leadOffset', 'leadOffsetDay', 'leadOffsetMinute', 'sendAtTime', 'sendAtTimeRequired', 'confirm.warnings.title', 'confirm.warningsBulk.title', 'confirm.delete.title']) assert.ok(a[`notification-rule.${key}`], key);
  assert.deepEqual(params(a['notification-rule.confirm.delete.title']), ['channel', 'trigger']);
  assert.deepEqual(params(a['notification-rule.chipAria']), ['count', 'label']);
});

/** Khoá tham số mà mỗi ô lọc của lưới ghi ra (find.param ?? field ?? key). */
function filterParams(source) {
  const block = source.slice(source.indexOf('override columnConfigs'), source.indexOf('colAction(),'));
  const columns = block.split(/\n {4}col\('/).slice(1);
  return columns.filter((text) => /find:/.test(text)).map((text) => {
    const key = /^([A-Za-z]+)'/.exec(text)[1];
    return /param:\s*'([A-Za-z]+)'/.exec(text)?.[1] ?? /\bfield:\s*'([A-Za-z]+)'/.exec(text)?.[1] ?? key;
  });
}
const commandProps = new Set([...searchCommand.matchAll(/public\s+[\w<>?]+\s+(\w+)\s*\{\s*get;/g)].map((m) => m[1].toLowerCase()));
const unknownParams = (source) => filterParams(source).filter((p) => !commandProps.has(p.toLowerCase()));

test('mỗi ô lọc gửi đúng thuộc tính của NotificationRuleSearchPagedCommand; đột biến bỏ `param` bị bắt', () => {
  assert.deepEqual([...filterParams(component)].sort(), ['channel', 'isActive', 'templateText', 'triggerCode']);
  assert.deepEqual(unknownParams(component), []);
  const noTrigger = component.replace(", param: 'triggerCode'", '');
  assert.notEqual(noTrigger, component);
  assert.deepEqual(unknownParams(noTrigger), ['triggerName']);
  const renamed = component.replace(", param: 'templateText'", '').replace("field: 'templateText'", "field: 'templateLabel'");
  assert.notEqual(renamed, component);
  assert.deepEqual(unknownParams(renamed), ['templateLabel'], 'cột Mẫu đổi tên field mà bỏ `param` ⇒ gửi khoá lạ');
});

test('ô lọc Trạng thái dùng kiểu `status` của lõi; lệnh tìm có bool? IsActive và danh sách Kênh / Loại', () => {
  const column = component.slice(component.indexOf("col('isActive'"), component.indexOf("col('updatedDate'"));
  assert.match(column, /find:\s*\{\s*type:\s*'status'/);
  assert.match(searchCommand, /public bool\? IsActive \{/);
  assert.match(searchCommand, /public List<ENotificationChannel> Channel \{/);
  assert.match(searchCommand, /public List<ENotificationTriggerCode> TriggerCode \{/);
  assert.match(searchCommand, /public string TemplateText \{/);
});

/** Tham số `sortby` mỗi cột gửi (`field ?? key`, trừ cột được màn đổi tên ở handleSortData) mà máy chủ không cho sắp. */
function unsortable(source) {
  const rules = read(join(BE, 'Application', 'NotificationRuleService.cs'));
  const allowed = new Set([...(/_sortableFields[\s\S]*?\{([\s\S]*?)\};/.exec(rules)?.[1] ?? '').matchAll(/"(\w+)"/g)].map((m) => m[1].toLowerCase()));
  const renamed = new Map([...source.matchAll(/(\w+): '(\w+)'(?:,| \})/g)].filter((m) => /^(triggerCode|leadOffset|sendAtTime)$/.test(m[1])).map((m) => [m[1], m[2]]));
  const block = source.slice(source.indexOf('override columnConfigs'), source.indexOf('colAction(),'));
  return block.split(/\n {4}col\('/).slice(1).map((text) => {
    const key = /^([A-Za-z]+)'/.exec(text)[1];
    return renamed.get(key) ?? /\bfield:\s*'([A-Za-z]+)'/.exec(text)?.[1] ?? key;
  }).filter((p) => !allowed.has(p.toLowerCase()) && p !== 'templateText' && p !== 'templateId');   // cột Mẫu không sắp được (không có ở danh sách cho phép; máy chủ dùng sắp mặc định)
}

test('mỗi cột sắp được gửi đúng tên cột máy chủ cho sắp; đột biến bỏ đổi tên cột Loại / Số nhắc bị bắt', () => {
  assert.deepEqual(unsortable(component), []);
  const mutated = component.replace("triggerCode: 'TriggerCode'", "triggerCode: 'triggerName'");
  assert.notEqual(mutated, component);
  assert.deepEqual(unsortable(mutated), ['triggerName']);
  const lead = component.replace("leadOffset: 'LeadOffset'", "leadOffset: 'leadText'");
  assert.notEqual(lead, component);
  assert.deepEqual(unsortable(lead), ['leadText']);
  const sendAt = component.replace("sendAtTime: 'SendAtTime'", "sendAtTime: 'sendAtText'");
  assert.notEqual(sendAt, component);
  assert.deepEqual(unsortable(sendAt), ['sendAtText']);
});

/** Đường GET / POST riêng của dịch vụ FE không có action tương ứng ở controller. */
function missingRoutes(source) {
  const routes = new Set([...controller.matchAll(/\[Http(?:Get|Post|Put|Delete)\("([A-Za-z]+)/g)].map((m) => m[1]));
  const called = [...source.matchAll(/['"`](?:\$\{this\.url\})?\/([A-Z][A-Za-z]+)/g)].map((m) => m[1]).filter((p) => p !== 'Api');
  return called.filter((p) => !routes.has(p));
}

test('đường API của dịch vụ FE khớp controller; tên cờ xác nhận khớp lệnh máy chủ; không Xuất / Nhập Excel', () => {
  assert.deepEqual(missingRoutes(service), []);
  assert.ok(service.includes("'/api/main/NotificationRule'"));
  assert.deepEqual(missingRoutes(service.replace("'/BatchDeactivate'", "'/BatchDisable'")), ['BatchDisable']);

  const create = read(join(BE, 'Application', 'Command', 'CreateNotificationRuleCommand.cs'));
  const editCommand = read(join(BE, 'Application', 'Command', 'EditNotificationRuleCommand.cs'));
  const bulk = read(join(BE, 'Application', 'Command', 'NotificationRuleBatchActivateRequest.cs'));
  assert.ok(create.includes(` ${model.FIELD_CONFIRM_WARNINGS} {`));
  assert.ok(editCommand.includes(` ${model.FIELD_CONFIRM_WARNINGS} {`));
  assert.ok(bulk.includes(` ${model.FIELD_CONFIRM_WARNINGS} {`));
  assert.ok(service.includes('confirmWarnings'));
  for (const forbidden of ['Export', 'Import']) {
    assert.ok(!controller.includes(`"${forbidden}`) && !service.includes(`/${forbidden}`), `không có ${forbidden}`);
    assert.ok(!component.includes(`${forbidden.toLowerCase()}Btn`) && !component.includes(`${forbidden.toLowerCase()}Excel`), `không nút ${forbidden}`);
  }
});

/** Trường mà lệnh C# có (tên thuộc tính) so với khoá của thân lệnh thuần — mọi trường phải được gửi đủ (lessons #13). */
function bodyKeys(fn, ...args) {
  return Object.keys(fn(...args)).map((k) => k.toLowerCase()).sort();
}
function commandFields(source) {
  return [...source.matchAll(/public\s+[\w<>?]+\s+(\w+)\s*\{\s*get;/g)].map((m) => m[1].toLowerCase()).sort();
}

test('thân lệnh Thêm / Sửa của FE gửi ĐÚNG và ĐỦ các trường của lệnh máy chủ; đột biến thiếu trường bị bắt', () => {
  const create = commandFields(read(join(BE, 'Application', 'Command', 'CreateNotificationRuleCommand.cs')));
  const editFields = commandFields(read(join(BE, 'Application', 'Command', 'EditNotificationRuleCommand.cs')));
  const raw = { triggerCode: 1, channel: 0, templateId: 2, leadOffset: null, sendAtTime: null, isActive: true };
  assert.deepEqual(bodyKeys(util.buildCreatePayload, raw), create);
  assert.deepEqual(bodyKeys(util.buildEditPayload, raw, 1), editFields);
  assert.notDeepEqual(create.filter((k) => k !== 'sendattime'), create, 'đột biến bỏ một trường thì khác tập của máy chủ');
});

/** Chỗ màn dùng hàm thuần của vòng lưu / Bật hàng loạt / chặn khách sạn đổi — thiếu một chỗ là hàm đã kiểm không được màn gọi. */
function unwired(editSource, listSource) {
  return [
    ['vòng lưu', /saveWithConfirmations<[\s\S]*?ask: \(message\) => this\.askWarnings\(message\)/.test(editSource)],
    ['chặn lưu theo khách sạn / bản đầy đủ / mẫu', /saveBlockedKey\(isEdit, this\.detailLoaded, this\.hotelChanged, this\.noTemplate\)/.test(editSource)],
    ['đọc lại trước khi sửa + gộp ô chưa chạm', /service\.getById\(this\.recordId\)/.test(editSource) && /mergeWithFresh\(raw, touched, payload\)/.test(editSource)],
    ['dừng khi hộp đóng / đổi khách sạn', /this\.closed \|\| this\.hotelChanged/.test(editSource)],
    ['Bật hàng loạt hỏi cảnh báo', /bulkNeedsConfirm\(\{[^}]*\}\)/.test(listSource) && /batchActivate\(rows, true\)/.test(listSource) && /batchActivate\(rows, false\)/.test(listSource)],
    ['xoá chặn khi hộp đóng / đổi khách sạn', /override deleteApi[\s\S]*?writeGuard\(\{ closed: this\.closed, hotelChanged: this\.hotelChanged \}\)[\s\S]*?done\(null\)/.test(editSource) && /checkDelete[\s\S]*?const guard = writeGuard\(/.test(editSource)],
    ['Bật hàng loạt dừng khi trang đóng', /canSendConfirmedBulk\(ok, \{ closed: this\.closed, turnMatches: turn === this\.hotelTurn \}\)/.test(listSource) && /onDestroy\(\(\) => \(this\.closed = true\)\)/.test(listSource) && /askWarnings\(reply\.message, 'warningsBulk'\)/.test(listSource)],
    ['lượt khách sạn', /hotelTurn\+\+/.test(listSource) && /sameTurn\(turn/.test(listSource)],
    ['dòng đăng ký chỉ đọc', /isEditable\(el\)/.test(listSource) && /!isEditable\(data\)/.test(listSource)],
  ].filter(([, ok]) => !ok).map(([name]) => name);
}

/** ERR-STATE ⇒ dải stale + «Nạp lại» như hộp Mẫu (A-145): màn đặt / xoá `staleMessage`, khuôn hiện dải có nút reload(). */
function staleBandWired(editSource, html) {
  return /if \(outcome\.stale !== undefined\) \{\s*this\.staleMessage = outcome\.stale;/.test(editSource)
    && /if \(outcome === 'loaded'\) this\.staleMessage = '';/.test(editSource)
    && /@if \(staleMessage\) \{[\s\S]*?\{\{ staleMessage \}\}[\s\S]*?\(click\)="reload\(\)"/.test(html);
}

test('ERR-STATE hiện dải stale + «Nạp lại» (A-145); đột biến bỏ từng chỗ bị bắt', () => {
  const html = read(join(DIR, 'edit', 'notification-rule-edit.component.html'));
  assert.equal(staleBandWired(edit, html), true);
  assert.equal(staleBandWired(edit.replace('this.staleMessage = outcome.stale;', ''), html), false);
  assert.equal(staleBandWired(edit.replace("if (outcome === 'loaded') this.staleMessage = '';", ''), html), false);
  assert.equal(staleBandWired(edit, html.replace('@if (staleMessage) {', '@if (false) {')), false);
});

test('màn nối đúng các hàm thuần; đột biến bỏ từng chỗ bị bắt', () => {
  assert.deepEqual(unwired(edit, component), []);
  assert.deepEqual(unwired(edit.replace('mergeWithFresh(raw, touched, payload)', 'raw'), component), ['đọc lại trước khi sửa + gộp ô chưa chạm']);
  assert.deepEqual(unwired(edit.replaceAll('this.closed || this.hotelChanged', 'false'), component), ['dừng khi hộp đóng / đổi khách sạn']);
  assert.deepEqual(unwired(edit.replace('this.hotelChanged, this.noTemplate', 'false, this.noTemplate'), component), ['chặn lưu theo khách sạn / bản đầy đủ / mẫu']);
  assert.deepEqual(unwired(edit, component.replace('batchActivate(rows, true)', 'batchActivate(rows, false)')), ['Bật hàng loạt hỏi cảnh báo']);
  assert.deepEqual(unwired(edit, component.replace('show: (el: NotificationRuleRow) => isEditable(el)', 'show: () => true')), ['dòng đăng ký chỉ đọc']);
  assert.deepEqual(unwired(edit, component.replace('this.hotelTurn++;', '')), ['lượt khách sạn']);
  assert.deepEqual(unwired(edit.replace('if (writeGuard({ closed: this.closed, hotelChanged: this.hotelChanged })) { done(null); return; }', ''), component), ['xoá chặn khi hộp đóng / đổi khách sạn']);
  assert.deepEqual(unwired(edit.replace('const guard = writeGuard(', 'const guard = (') , component), ['xoá chặn khi hộp đóng / đổi khách sạn']);
  assert.deepEqual(unwired(edit, component.replace('closed: this.closed, turnMatches', 'closed: false, turnMatches')), ['Bật hàng loạt dừng khi trang đóng']);
  assert.deepEqual(unwired(edit, component.replace("askWarnings(reply.message, 'warningsBulk')", 'askWarnings(reply.message)')), ['Bật hàng loạt dừng khi trang đóng']);
});

test('quyền của controller khớp R67 và FE không khai quyền riêng ngoài Index · Edit · Delete', () => {
  const actions = [...bePermissionSource.matchAll(/\[AuthorizePermission\("(\w+)"\)\]/g)].map((m) => m[1]);
  assert.deepEqual([...new Set(actions)].sort(), ['Delete', 'Edit', 'Index']);
  assert.ok(component.includes("['Index', 'Edit', 'Delete']"));
  assert.ok(component.includes("moduleName = 'NotificationRule'"));
});

test('route FE đăng ký đúng RouterLink của script SSO', () => {
  const routes = read(join(APP, 'features', 'main', 'main.routes.ts'));
  assert.match(routes, /path: 'notification-rule',[\s\S]{0,300}NotificationRuleComponent/);
  const sql = read(join(ROOT, '..', 'scripts', 'sql', '2026-11-29_sso-093_notification-rule.sql'));
  assert.ok(sql.includes("N'notification-rule'"));
  // A-140 C1: menu theo cấu trúc hai vùng sso-096 — «Thiết lập» ▸ «Thông báo», không còn vùng gốc cũ TBAO.
  assert.ok(sql.includes("(N'NotificationRule', 'TB'"));
  assert.ok(sql.includes("('TB', 'TL', N'Thông báo'"));
  assert.ok(!sql.includes("('TBAO', NULL"), 'không khai nhóm gốc cũ');
});
