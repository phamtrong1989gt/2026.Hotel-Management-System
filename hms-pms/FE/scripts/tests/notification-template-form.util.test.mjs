// =============================================================================
// notification-template-form.util.test.mjs — hàm thuần của hộp Thêm / sửa mẫu thông báo (features/main/notification-template, F-14-01 M2):
// ô phụ thuộc theo loại / kênh, chip biến, chèn tại con trỏ, đếm ký tự Unicode, thân lệnh gửi máy chủ (lessons #13: lệnh Sửa luôn đủ trường), nhận cờ xác nhận.
// Chạy: `node --test scripts/tests/notification-template-form.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = join(APP, 'features', 'main', 'notification-template');
/** Validator «khớp mẫu mang câu» của LÕI — bản thuần, nạp được vào `node --test`. */
const CORE_VALIDATORS = join(dirname(fileURLToPath(import.meta.url)), '..', '..', '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'field-validators.util.ts');

let u;
let model;
let core;
const cleanups = [];

before(async () => {
  const a = await loadTs(join(DIR, 'notification-template-form.util.ts'));
  u = a.mod;
  cleanups.push(a.cleanup);
  const b = await loadTs(join(DIR, 'notification-template.model.ts'));
  model = b.mod;
  cleanups.push(b.cleanup);
  const c = await loadTs(CORE_VALIDATORS);
  core = c.mod;
  cleanups.push(c.cleanup);
});

after(() => cleanups.forEach((fn) => fn?.()));

const catalog = [
  {
    triggerCode: 1, code: 'EV-01', name: 'Đặt phòng thành công', group: 1, groupName: 'Giao dịch',
    channels: [{ channel: 0, maxBodyLength: 20000, hasSubject: true }, { channel: 1, maxBodyLength: 500, hasSubject: false }],
    variables: [
      { name: 'GuestName', meaning: 'Họ tên', channels: [0, 1], bodyOnly: false },
      { name: 'BookingTerms', meaning: 'Điều khoản', channels: [0], bodyOnly: true },
    ],
  },
  {
    triggerCode: 5, code: 'EV-12', name: 'Hoá đơn', group: 1, groupName: 'Giao dịch',
    channels: [{ channel: 0, maxBodyLength: 20000, hasSubject: true }],
    variables: [{ name: 'LookupCode', meaning: 'Mã tra cứu', channels: [0], bodyOnly: false }],
  },
];
const channels = [{ id: 0, name: 'Email' }, { id: 1, name: 'SMS' }, { id: 2, name: 'Nội bộ' }];

test('kênh chỉ còn kênh cho phép của loại; đổi loại giữ kênh hợp lệ, bỏ kênh không hợp lệ (R-14-01-6)', () => {
  assert.deepEqual(u.channelOptions(catalog, 1, channels).map((x) => x.name), ['Email', 'SMS']);
  assert.deepEqual(u.channelOptions(catalog, 5, channels).map((x) => x.id), [0]);
  assert.deepEqual(u.channelOptions(catalog, null, channels), []);
  assert.equal(u.channelAfterTriggerChange(catalog, 5, 1), null);
  assert.equal(u.channelAfterTriggerChange(catalog, 5, 0), 0, 'kênh Email = 0 là giá trị hợp lệ, không được coi là trống');
  assert.equal(u.channelAfterTriggerChange(catalog, null, 0), null);
});

test('ô Loại: nhãn có mã và nhóm', () => {
  assert.equal(u.triggerOptions(catalog)[0].name, 'Đặt phòng thành công (EV-01) · Giao dịch');
});

test('SMS khoá Tiêu đề; chip biến theo loại + kênh; BookingTerms chỉ ở Email và luôn vào Nội dung (R-14-01-7, -11)', () => {
  assert.equal(u.isSubjectLocked(1), true);
  assert.equal(u.isSubjectLocked(0), false);
  assert.equal(u.isSubjectLocked(null), false);
  assert.deepEqual(u.allowedVariables(catalog, 1, 0).map((v) => v.name), ['GuestName', 'BookingTerms']);
  assert.deepEqual(u.allowedVariables(catalog, 1, 1).map((v) => v.name), ['GuestName']);
  assert.deepEqual(u.allowedVariables(catalog, 1, null), []);
  assert.equal(u.variableTarget({ bodyOnly: true }, 'subject', false), 'bodyTemplate');
  assert.equal(u.variableTarget({ bodyOnly: false }, 'subject', false), 'subject');
  assert.equal(u.variableTarget({ bodyOnly: false }, 'subject', true), 'bodyTemplate');
});

test('chèn biến tại con trỏ / thay phần bôi đen / không biết vị trí thì nối cuối', () => {
  const token = u.variableToken('GuestName');
  assert.equal(token, '{{GuestName}}');
  assert.deepEqual(u.insertAt('Chào !', token, 5, 5), { value: 'Chào {{GuestName}}!', caret: 18 });
  assert.equal(u.insertAt('abc', token, 1, 2).value, 'a{{GuestName}}c');
  assert.equal(u.insertAt(null, token).value, token);
  assert.equal(u.insertAt('abc', token, null, null).value, 'abc{{GuestName}}');
});

test('ô Nội dung: trống hoặc vượt giới hạn của kênh ⇒ câu của đặc tả kèm số tối đa, đếm theo ký tự Unicode (R-14-01-8)', () => {
  assert.equal(u.countCharacters('😀'.repeat(500)), 500);
  const sms = u.channelRule(catalog, 1, 1);
  const invalid = { bodyInvalid: { messageKey: 'notification-template.error.body', params: { max: '500' } } };
  assert.equal(u.bodyError('😀'.repeat(500), sms), null);
  assert.deepEqual(u.bodyError('a'.repeat(501), sms), invalid);
  assert.deepEqual(u.bodyError('  \n ', sms), invalid);
  assert.deepEqual(u.bodyError(null, sms), invalid);
  assert.equal(u.bodyError('a'.repeat(99999), null), null, 'chưa biết kênh thì không đoán giới hạn');
  assert.equal(u.bodyError('', null).bodyInvalid.messageKey, 'notification-template.error.bodyRequired');
});

test('ô Tiêu đề: trống, quá 200, có xuống dòng / ngắt dòng Unicode / ký tự điều khiển ⇒ một câu của đặc tả (R-14-01-7)', () => {
  const invalid = { subjectInvalid: { messageKey: 'notification-template.error.subject' } };
  for (const value of [null, '', '   ', 'a'.repeat(201), 'a\nb', 'a\tb', `a${String.fromCharCode(0x2028)}b`, `a${String.fromCharCode(0x85)}b`]) {
    assert.deepEqual(u.subjectError(value), invalid, JSON.stringify(value));
  }
  assert.equal(u.subjectError('a'.repeat(200)), null);
  assert.equal(u.subjectError('Xác nhận đặt phòng {{BookingReference}}'), null);
});

test('ô Mã: validator mẫu CỦA LÕI chấp nhận khoảng trắng hai đầu và chữ thường, từ chối ký tự khác / quá 50 bằng câu của đặc tả (R-14-01-2)', () => {
  const validator = core.patternWithMessage(u.CODE_PATTERN, u.ERROR_CODE_KEY);
  for (const value of ['  TPL_A ', 'tpl_a', 'A'.repeat(50), `  ${'A'.repeat(50)}  `]) assert.equal(validator({ value }), null, value);
  for (const value of ['TPL A', 'TPL-A', 'Đ', 'A'.repeat(51)]) {
    assert.deepEqual(validator({ value }), { patternMessage: { messageKey: 'notification-template.error.code' } }, value);
  }
});

test('Sửa mà chưa nạp được bản đầy đủ thì không cho lưu (lưới không mang nội dung)', () => {
  assert.equal(u.saveBlockedKey(true, false), 'notification-template.error.detailMissing');
  assert.equal(u.saveBlockedKey(true, true), null);
  assert.equal(u.saveBlockedKey(false, false), null);
  // A-140 C7: khách sạn đổi khi hộp mở ⇒ chặn cả Thêm (sẽ tạo ở khách sạn mới) lẫn Sửa, báo trước «chưa nạp bản đầy đủ».
  assert.equal(u.saveBlockedKey(false, false, true), 'notification-template.error.hotelChanged');
  assert.equal(u.saveBlockedKey(true, true, true), 'notification-template.error.hotelChanged');
  assert.equal(u.saveBlockedKey(true, false, true), 'notification-template.error.hotelChanged');
  assert.equal(u.saveBlockedKey(false, true, false), null);
});

test('hộp đã đóng hoặc khách sạn đã đổi ⇒ không gửi ghi / xoá; đổi khách sạn được báo trước (A-140 C7, lessons #25)', () => {
  assert.equal(u.writeGuard({ closed: false, hotelChanged: false }), null);
  assert.equal(u.writeGuard({ closed: true, hotelChanged: false }), 'closed');
  assert.equal(u.writeGuard({ closed: false, hotelChanged: true }), 'hotelChanged');
  assert.equal(u.writeGuard({ closed: true, hotelChanged: true }), 'hotelChanged');
});

/** Chạy vòng lưu với chuỗi phản hồi giả; trả kết quả + các bộ cờ đã gửi + các hộp đã hỏi. */
async function runSave(module, replies, answers = []) {
  const sent = [];
  const asked = [];
  const outcome = await module.saveWithConfirmations({
    send: async (flags) => { sent.push({ ...flags }); return replies[Math.min(sent.length, replies.length) - 1]; },
    read: (response) => response,
    ask: async (kind, message) => { asked.push([kind, message]); return answers[asked.length - 1] === true; },
  });
  return { outcome, sent, asked };
}

const optOut = { ok: false, field: 'ConfirmMissingOptOut', message: 'thiếu' };
const deactivate = { ok: false, field: 'ConfirmDeactivate', message: '2 quy tắc' };
const saved = { ok: true };

test('vòng lưu: hai cảnh báo hỏi lần lượt, lượt gửi sau mang cả cờ đã đồng ý (R-14-01-12, -13)', async () => {
  const run = await runSave(u, [optOut, deactivate, saved], [true, true]);
  assert.deepEqual(run.sent, [{}, { missingOptOut: true }, { missingOptOut: true, deactivate: true }]);
  assert.deepEqual(run.asked, [['missingOptOut', 'thiếu'], ['deactivate', '2 quy tắc']]);
  assert.deepEqual(run.outcome, { response: saved });
});

test('vòng lưu: từ chối ⇒ không gửi lại, không phong bì; lỗi theo ô trả nguyên; người khác đã sửa ⇒ stale', async () => {
  const declined = await runSave(u, [optOut, saved], [false]);
  assert.equal(declined.sent.length, 1);
  assert.deepEqual(declined.outcome, { response: null });

  const declinedSecond = await runSave(u, [optOut, deactivate, saved], [true, false]);
  assert.equal(declinedSecond.sent.length, 2);
  assert.deepEqual(declinedSecond.outcome, { response: null });

  const fieldError = { ok: false, field: 'Code', message: 'Mã đã tồn tại' };
  assert.deepEqual((await runSave(u, [fieldError])).outcome, { response: fieldError });
  const stale = await runSave(u, [{ ok: false, field: 'RowVersion', message: 'đã bị sửa' }]);
  assert.deepEqual(stale.outcome, { response: null, stale: 'đã bị sửa' });
  assert.equal(stale.asked.length, 0);
});

test('vòng lưu: máy chủ vẫn đòi cờ đã gửi ⇒ dừng, không hỏi lần hai, không lặp vô hạn', async () => {
  const run = await runSave(u, [deactivate, deactivate], [true, true, true]);
  assert.equal(run.sent.length, 2);
  assert.equal(run.asked.length, 1);
  assert.deepEqual(run.outcome, { response: deactivate });
});

test('M7: chỉ gửi confirmInUse khi danh sách đếm có mẫu còn quy tắc (cùng điều kiện mở hộp của lõi)', () => {
  assert.equal(u.needsDeactivateConfirm({ status: true, data: [{ count: 2 }] }), true);
  assert.equal(u.needsDeactivateConfirm({ status: true, data: [] }), false);
  assert.equal(u.needsDeactivateConfirm({ status: true, data: [{ count: 0 }] }), false);
  assert.equal(u.needsDeactivateConfirm({ status: false, data: [{ count: 2 }] }), false);
  assert.equal(u.needsDeactivateConfirm(null), false);
});

/** Nạp BẢN SAO đã đột biến của tệp util (tệp thật giữ nguyên). */
async function loadMutant(find, replace) {
  const source = readFileSync(join(DIR, 'notification-template-form.util.ts'), 'utf8');
  assert.ok(source.includes(find), `đột biến phải trúng mã thật: ${find}`);
  const copy = mkdtempSync(join(tmpdir(), 'nt-mutant-'));
  writeFileSync(join(copy, 'notification-template.model.ts'), readFileSync(join(DIR, 'notification-template.model.ts'), 'utf8'));
  writeFileSync(join(copy, 'notification-template-form.util.ts'), source.replace(find, replace));
  const loaded = await loadTs(join(copy, 'notification-template-form.util.ts'));
  cleanups.push(loaded.cleanup, () => rmSync(copy, { recursive: true, force: true }));
  return loaded.mod;
}

test('đột biến: quên giữ cờ đã đồng ý / bỏ câu hỏi / M7 luôn gửi cờ đều bị phép kiểm bắt', async () => {
  const forgetFlags = await loadMutant('flags = { ...flags, [next.kind]: true };', 'flags = { [next.kind]: true };');
  const lost = await runSave(forgetFlags, [optOut, deactivate, saved], [true, true]);
  assert.notDeepEqual(lost.sent[2], { missingOptOut: true, deactivate: true });

  const noAsk = await loadMutant('if (!(await deps.ask(next.kind, reply.message))) return { response: null };', '');
  assert.equal((await runSave(noAsk, [optOut, saved], [false])).sent.length, 2, 'bản đột biến gửi lại dù không hỏi');

  const alwaysConfirm = await loadMutant('&& response.data.some((row) => (row?.count ?? 0) > 0)', '');
  assert.equal(alwaysConfirm.needsDeactivateConfirm({ status: true, data: [] }), true);
});

test('Xem trước chỉ mở khi đủ loại, kênh, nội dung', () => {
  assert.equal(u.canPreview({ triggerCode: 1, channel: 0, bodyTemplate: 'x' }), true);
  assert.equal(u.canPreview({ triggerCode: 1, channel: 0, bodyTemplate: '  ' }), false);
  assert.equal(u.canPreview({ triggerCode: 1, channel: null, bodyTemplate: 'x' }), false);
});

const raw = { code: ' tpl_a ', name: ' Tên ', triggerCode: 1, channel: 1, subject: 'còn sót', bodyTemplate: 'nội dung', isActive: false };

test('lệnh Thêm: Mã chữ hoa, SMS không gửi Tiêu đề, cờ xác nhận mặc định false', () => {
  assert.deepEqual(u.buildCreatePayload(raw), {
    code: 'TPL_A', name: 'Tên', triggerCode: 1, channel: 1, subject: null, bodyTemplate: 'nội dung', isActive: false, confirmMissingOptOut: false,
  });
});

test('lệnh Sửa LUÔN đủ trường; isActive không phải bool ⇒ null (máy chủ đòi), rowVersion giữ bản đã nạp; chỉ cờ đã xác nhận mới true', () => {
  const edit = u.buildEditPayload({ ...raw, channel: 0, code: 'TPL_A' }, 7, 'AAAB', { deactivate: true });
  assert.deepEqual(Object.keys(edit).sort(), [
    'bodyTemplate', 'channel', 'code', 'confirmDeactivate', 'confirmMissingOptOut', 'id', 'isActive', 'name', 'rowVersion', 'subject', 'triggerCode',
  ]);
  assert.equal(edit.channel, 0);
  assert.equal(edit.subject, 'còn sót');
  assert.equal(edit.isActive, false);
  assert.equal(edit.rowVersion, 'AAAB');
  assert.equal(edit.confirmDeactivate, true);
  assert.equal(edit.confirmMissingOptOut, false);
  assert.equal(u.buildEditPayload({ ...raw, isActive: undefined }, 7, undefined).isActive, null);
});

test('tên trường máy chủ trả so không phân biệt hoa thường', () => {
  assert.equal(u.isField('ConfirmDeactivate', model.FIELD_CONFIRM_DEACTIVATE), true);
  assert.equal(u.isField('bodyTemplate', 'BodyTemplate'), true);
  assert.equal(u.isField(undefined, 'BodyTemplate'), false);
});
