// =============================================================================
// notification-rule-form.util.test.mjs — hàm thuần của màn Quy tắc thông báo (features/main/notification-rule, F-14-02 đợt 1):
// ô phụ thuộc theo loại (Kênh, Số nhắc, Giờ gửi, Mẫu), chữ ô lưới, thân lệnh gửi máy chủ (lessons #13: lệnh Sửa luôn đủ trường), gộp với bản vừa đọc lại (lessons #20),
// vòng lưu có hỏi cảnh báo (R-14-02-9, -18), dòng đăng ký chỉ đọc (R-14-02-16). Mỗi luật có ca ĐỘT BIẾN chứng minh test bắt được (lessons #3).
// Chạy: `node --test scripts/tests/notification-rule-form.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = join(APP, 'features', 'main', 'notification-rule');
const UTIL = join(DIR, 'notification-rule-form.util.ts');
let u;
let m;
const cleanups = [];

before(async () => {
  const a = await loadTs(UTIL);
  u = a.mod;
  cleanups.push(a.cleanup);
  const b = await loadTs(join(DIR, 'notification-rule.model.ts'));
  m = b.mod;
  cleanups.push(b.cleanup);
});
after(() => cleanups.forEach((fn) => fn?.()));

const t = (triggerCode, code, name, channels, extra = {}) => ({
  triggerCode, code, name, group: 1, groupName: 'Nhóm', channels, leadUnit: 0, leadMin: 0, leadMax: 0, leadDefault: null, sendAtRequired: false, sendAtDefault: null, ...extra,
});
/** Danh mục rút gọn đúng luật của máy chủ (NotificationRuleRules). */
const catalog = [
  t(1, 'EV-01', 'Đặt phòng', [0, 1]),
  t(2, 'CHECKIN_REMINDER', 'Nhắc nhận phòng', [0, 1], { leadUnit: 1, leadMin: 0, leadMax: 30, leadDefault: 1, sendAtRequired: true, sendAtDefault: '09:00' }),
  t(4, 'CHECKOUT_REMINDER', 'Nhắc trả phòng', [0, 1], { leadUnit: 2, leadMin: 15, leadMax: 720, leadDefault: 60 }),
  t(5, 'EV-12', 'Hoá đơn', [0]),
  t(7, 'BIRTHDAY_GREETING', 'Sinh nhật', [0, 1], { leadUnit: 1, leadMin: 0, leadMax: 30, leadDefault: 0, sendAtRequired: true, sendAtDefault: '09:00' }),
  t(12, 'HOLD_UNTIL', 'Hạn giữ phòng', [2], { leadUnit: 2, leadMin: 15, leadMax: 1440, leadDefault: 60 }),
];
const channels = [{ id: 0, name: 'Email' }, { id: 1, name: 'SMS' }, { id: 2, name: 'Nội bộ' }];

test('kênh chỉ còn kênh cho phép của loại; đổi loại giữ kênh còn hợp lệ, bỏ kênh không hợp lệ', () => {
  assert.deepEqual(u.channelOptions(catalog, 5, channels), [{ id: 0, name: 'Email' }]);
  assert.deepEqual(u.channelOptions(catalog, 12, channels), [{ id: 2, name: 'Nội bộ' }]);
  assert.deepEqual(u.channelOptions(catalog, null, channels), []);
  assert.equal(u.channelAfterTriggerChange(catalog, 1, 1), 1);
  assert.equal(u.channelAfterTriggerChange(catalog, 5, 1), null);
  assert.equal(u.channelAfterTriggerChange(catalog, 5, 0), 0, 'Email = 0 là giá trị hợp lệ, không bị coi là trống');
  assert.equal(u.channelAfterTriggerChange(catalog, null, 0), null);
});

test('Số nhắc và Giờ gửi: khoá theo loại, điền sẵn 1 / 0 / 60 / 60 và 09:00', () => {
  assert.deepEqual(u.timingDefaults(catalog, 2), { leadOffset: 1, sendAtTime: '09:00' });
  assert.deepEqual(u.timingDefaults(catalog, 7), { leadOffset: 0, sendAtTime: '09:00' });
  assert.deepEqual(u.timingDefaults(catalog, 4), { leadOffset: 60, sendAtTime: null });
  assert.deepEqual(u.timingDefaults(catalog, 12), { leadOffset: 60, sendAtTime: null });
  assert.deepEqual(u.timingDefaults(catalog, 1), { leadOffset: null, sendAtTime: null });
  assert.equal(u.timingRule(catalog, 1).leadLocked, true);
  assert.equal(u.timingRule(catalog, 1).sendAtLocked, true);
  assert.equal(u.timingRule(catalog, 4).leadLocked, false);
  assert.equal(u.timingRule(catalog, 4).sendAtLocked, true);
  assert.equal(u.timingRule(catalog, 2).sendAtLocked, false);
  assert.equal(u.timingRule(catalog, null).leadLocked, true, 'chưa chọn loại ⇒ khoá cả hai');
});

test('kiểm Số nhắc theo khoảng của loại, ở biên; câu lỗi theo đơn vị', () => {
  const day = u.timingRule(catalog, 2);
  const out = u.timingRule(catalog, 4);
  const hold = u.timingRule(catalog, 12);
  assert.equal(u.leadError(day, 0), null);
  assert.equal(u.leadError(day, 30), null);
  assert.equal(u.leadError(day, 31).leadInvalid.messageKey, 'notification-rule.error.leadDay');
  assert.equal(u.leadError(day, -1).leadInvalid.messageKey, 'notification-rule.error.leadDay');
  assert.equal(u.leadError(day, null).leadInvalid.messageKey, 'notification-rule.error.leadDay', 'trống ở loại bắt buộc là lỗi');
  assert.equal(u.leadError(day, 1.5).leadInvalid.messageKey, 'notification-rule.error.leadDay', 'số lẻ không hợp lệ');
  assert.equal(u.leadError(out, 15), null);
  assert.equal(u.leadError(out, 14).leadInvalid.messageKey, 'notification-rule.error.leadCheckOut');
  assert.equal(u.leadError(out, 721).leadInvalid.messageKey, 'notification-rule.error.leadCheckOut');
  assert.equal(u.leadError(hold, 1440), null);
  assert.equal(u.leadError(hold, 1441).leadInvalid.messageKey, 'notification-rule.error.leadHold');
  assert.equal(u.leadError(u.timingRule(catalog, 1), null), null, 'loại không dùng ⇒ ô khoá, không lỗi');
});

test('Giờ gửi HH:mm: nhận 00:00–23:59, chuẩn hoá HH:mm:ss, từ chối chữ sai; loại không dùng ⇒ không lỗi', () => {
  const rule = u.timingRule(catalog, 2);
  for (const ok of ['00:00', '09:00', '23:59']) assert.equal(u.sendAtError(rule, ok), null, ok);
  for (const bad of [null, '', '24:00', '09:60', '9:00', '09:00:00', 'abc']) assert.ok(u.sendAtError(rule, bad), `«${bad}»`);
  assert.equal(u.sendAtError(u.timingRule(catalog, 1), null), null);
  assert.equal(u.normalizeSendAt('09:00:00'), '09:00');
  assert.equal(u.normalizeSendAt('9:05'), '09:05');
  assert.equal(u.normalizeSendAt(''), null);
  assert.equal(u.normalizeSendAt(null), null);
});

test('chữ ô lưới: Số nhắc «1 ngày» / «60 phút» / «—»; nhãn Mẫu kèm «ngừng hoạt động»', () => {
  const labels = { day: 'ngày', minute: 'phút', none: '—' };
  assert.equal(u.leadText(1, 1, labels), '1 ngày');
  assert.equal(u.leadText(2, 60, labels), '60 phút');
  assert.equal(u.leadText(0, null, labels), '—');
  assert.equal(u.leadText(1, 0, labels), '0 ngày', '0 là giá trị thật, không phải trống');
  assert.equal(u.templateLabel({ code: 'TPL', name: 'Mẫu', isActive: true }, 'ngừng hoạt động'), 'TPL — Mẫu');
  assert.equal(u.templateLabel({ code: 'TPL', name: 'Mẫu', isActive: false }, 'ngừng hoạt động'), 'TPL — Mẫu (ngừng hoạt động)');
  assert.equal(u.leadLabelKey(1), 'leadOffsetDay');
  assert.equal(u.leadLabelKey(2), 'leadOffsetMinute');
  assert.equal(u.leadLabelKey(0), 'leadOffset');
});

test('mẫu: đổi loại / kênh mà mẫu đang chọn không còn trong danh sách ⇒ bỏ; rỗng ⇒ khoá Lưu chỉ khi đã nạp xong', () => {
  assert.equal(u.templateAfterOptions(5, [{ id: 5 }, { id: 6 }]), 5);
  assert.equal(u.templateAfterOptions(7, [{ id: 5 }]), null);
  assert.equal(u.templateAfterOptions(null, [{ id: 5 }]), null);
  assert.equal(u.noTemplateAvailable(1, 0, [], true), true);
  assert.equal(u.noTemplateAvailable(1, 0, [], false), false, 'chưa nạp xong chưa khoá');
  assert.equal(u.noTemplateAvailable(1, null, [], true), false, 'chưa chọn kênh');
  assert.equal(u.noTemplateAvailable(1, 0, [{ id: 1 }], true), false);
  assert.equal(u.noTemplateAvailable(0, 0, [], true), true, '0 không phải trống');
});

test('chặn Lưu: khách sạn đã đổi, sửa chưa nạp bản đầy đủ, không có mẫu — theo thứ tự', () => {
  assert.equal(u.saveBlockedKey(true, true, true, true), 'notification-rule.error.hotelChanged');
  assert.equal(u.saveBlockedKey(true, false, false, true), 'notification-rule.error.detailMissing');
  assert.equal(u.saveBlockedKey(false, false, false, true), 'notification-rule.noTemplate');
  assert.equal(u.saveBlockedKey(false, false, false, false), null);
  assert.equal(u.saveBlockedKey(true, true, false, false), null);
});

test('thân lệnh Thêm / Sửa LUÔN đủ trường (lessons #13); Email = 0 và 0 ngày giữ nguyên; isActive không phải bool ⇒ null', () => {
  const raw = { triggerCode: 2, channel: 0, templateId: 9, leadOffset: 0, sendAtTime: '09:00:00', isActive: true };
  assert.deepEqual(u.buildCreatePayload(raw), { triggerCode: 2, channel: 0, templateId: 9, leadOffset: 0, sendAtTime: '09:00', isActive: true, confirmWarnings: false });
  assert.deepEqual(u.buildEditPayload(raw, 5, { warnings: true }), { id: 5, triggerCode: 2, channel: 0, templateId: 9, leadOffset: 0, sendAtTime: '09:00', isActive: true, expectedUpdatedDate: null, confirmWarnings: true });
  assert.equal(u.buildEditPayload({ ...raw, expectedUpdatedDate: '2026-12-01T10:30:00.1234567' }, 5).expectedUpdatedDate, '2026-12-01T10:30:00.1234567', 'mốc gửi NGUYÊN chuỗi (A-140 C2)');
  assert.equal(u.buildEditPayload({ ...raw, isActive: undefined }, 5).isActive, null);
  assert.equal(u.buildEditPayload({ ...raw, isActive: 'true' }, 5).isActive, null);
  assert.equal(u.buildCreatePayload({ ...raw, isActive: undefined }).isActive, false);
  assert.equal(u.buildCreatePayload({ ...raw, leadOffset: '' }).leadOffset, null);
});

test('gộp với bản vừa đọc lại (lessons #20): ô chưa chạm lấy giá trị MỚI của máy chủ, ô đã chạm giữ lựa chọn người dùng', () => {
  const raw = { triggerCode: 2, channel: 0, templateId: 9, leadOffset: 1, sendAtTime: '09:00', isActive: true };
  const fresh = { templateId: 12, leadOffset: 3, sendAtTime: '10:30', isActive: false };

  const untouched = u.mergeWithFresh(raw, new Set(), fresh);
  assert.deepEqual([untouched.templateId, untouched.leadOffset, untouched.sendAtTime, untouched.isActive], [12, 3, '10:30', false], 'không bật lại quy tắc người khác vừa tắt');
  assert.equal(untouched.triggerCode, 2);
  const touched = u.mergeWithFresh(raw, new Set(['isActive', 'leadOffset']), fresh);
  assert.deepEqual([touched.templateId, touched.leadOffset, touched.sendAtTime, touched.isActive], [12, 1, '10:30', true]);
  const all = u.mergeWithFresh(raw, new Set(['templateId', 'leadOffset', 'sendAtTime', 'isActive']), fresh);
  assert.deepEqual([all.templateId, all.leadOffset, all.sendAtTime, all.isActive], [9, 1, '09:00', true]);
  assert.equal(u.mergeWithFresh(raw, new Set(), { templateId: 12 }).leadOffset, null, 'bản đọc thiếu trường ⇒ trống, không giữ chữ cũ');
});

test('mốc khoá lạc quan lấy từ CHÍNH bản vừa đọc lại (A-140 C2): updatedDate, chưa sửa thì createdDate; giữ nguyên chuỗi; không có ⇒ null (máy chủ từ chối)', () => {
  const raw = { triggerCode: 2, channel: 0, templateId: 9, leadOffset: 1, sendAtTime: '09:00', isActive: true, expectedUpdatedDate: 'cũ' };
  assert.equal(u.mergeWithFresh(raw, new Set(['isActive']), { updatedDate: '2026-12-01T10:30:00.1234567', createdDate: '2026-11-01T08:00:00' }).expectedUpdatedDate, '2026-12-01T10:30:00.1234567');
  assert.equal(u.mergeWithFresh(raw, new Set(), { updatedDate: null, createdDate: '2026-11-01T08:00:00.5' }).expectedUpdatedDate, '2026-11-01T08:00:00.5');
  assert.equal(u.mergeWithFresh(raw, new Set(), {}).expectedUpdatedDate, null, 'không giữ mốc cũ của form');
  assert.equal(u.freshStamp({ updatedDate: new Date(0) }), null, 'không qua Date (mất độ chính xác)');
  const sent = u.buildEditPayload(u.mergeWithFresh(raw, new Set(), { updatedDate: '2026-12-01T10:30:00.1234567' }), 5);
  assert.equal(sent.expectedUpdatedDate, '2026-12-01T10:30:00.1234567');
});

async function runSave(u, replies, answer) {
  const sent = [];
  const asked = [];
  const outcome = await u.saveWithConfirmations({
    send: async (flags) => { sent.push(flags); return replies[Math.min(sent.length - 1, replies.length - 1)]; },
    read: (r) => r,
    ask: async (message) => { asked.push(message); return answer; },
  });
  return { sent, asked, outcome };
}

test('vòng lưu có hỏi cảnh báo: đòi cờ ⇒ hỏi MỘT lần rồi gửi lại kèm cờ; từ chối ⇒ không gửi lại; lỗi theo ô và thành công đi thẳng', async () => {
  const warn = { ok: false, field: 'ConfirmWarnings', message: 'A\nB' };

  const yes = await runSave(u, [warn, { ok: true }], true);
  assert.deepEqual(yes.sent, [{}, { warnings: true }]);
  assert.deepEqual(yes.asked, ['A\nB'], 'nhiều câu cùng MỘT hộp');
  assert.deepEqual(yes.outcome.response, { ok: true });

  const no = await runSave(u, [warn], false);
  assert.deepEqual(no.sent, [{}]);
  assert.equal(no.outcome.response, null);

  const stillAsks = await runSave(u, [warn, warn], true);
  assert.equal(stillAsks.sent.length, 2, 'đã gửi cờ mà vẫn bị đòi ⇒ dừng, không vòng lặp');
  assert.equal(stillAsks.asked.length, 1);

  const field = await runSave(u, [{ ok: false, field: 'TemplateId', message: 'x' }], true);
  assert.equal(field.sent.length, 1);
  assert.equal(field.asked.length, 0);
  assert.equal((await runSave(u, [{ ok: true }], true)).asked.length, 0);
});

test('đột biến vòng lưu: bản sao util bỏ bước hỏi / bỏ cờ thì ca trên đỏ (test không mù)', async () => {
  const src = readFileSync(UTIL, 'utf8');
  const find = 'if (!(await deps.ask(reply.message))) return { response: null };';
  assert.ok(src.includes(find));
  const dir = mkdtempSync(join(tmpdir(), 'nr-mut-'));
  try {
    writeFileSync(join(dir, 'notification-rule.model.ts'), readFileSync(join(DIR, 'notification-rule.model.ts'), 'utf8'));
    writeFileSync(join(dir, 'notification-rule-form.util.ts'), src.replace(find, ''));
    const mutated = await loadTs(join(dir, 'notification-rule-form.util.ts'));
    try {
      const no = await runSave(mutated.mod, [{ ok: false, field: 'ConfirmWarnings', message: 'A' }, { ok: true }], false);
      assert.equal(no.sent.length, 2, 'bản đột biến gửi lại dù người dùng từ chối — test gốc (sent = 1) sẽ đỏ');
    } finally {
      mutated.cleanup?.();
    }
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
});

test('ERR-STATE (Field = ExpectedUpdatedDate) ⇒ vòng lưu trả stale = câu máy chủ, response null (hộp hiện dải «Nạp lại», A-145) — ở lượt đầu và ở lượt gửi lại kèm cờ; lỗi khác không stale', async () => {
  const stale = { ok: false, field: 'ExpectedUpdatedDate', message: 'Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại' };
  const first = await runSave(u, [stale], true);
  assert.deepEqual(first.outcome, { response: null, stale: stale.message });
  assert.equal(first.asked.length, 0);
  const afterConfirm = await runSave(u, [{ ok: false, field: 'ConfirmWarnings', message: 'A' }, { ...stale, field: 'expectedupdateddate' }], true);
  assert.deepEqual(afterConfirm.outcome, { response: null, stale: stale.message });
  const other = await runSave(u, [{ ok: false, field: 'TemplateId', message: 'x' }], true);
  assert.equal(other.outcome.stale, undefined);
  assert.equal(u.isStaleReply({ ok: true, field: 'ExpectedUpdatedDate' }), false);
  assert.equal(m.FIELD_EXPECTED_UPDATED_DATE, 'ExpectedUpdatedDate');
});

test('đột biến stale: bản sao util bỏ nhận ERR-STATE thì ca stale đỏ (test không mù)', async () => {
  const src = readFileSync(UTIL, 'utf8');
  const find = "if (isStaleReply(reply)) return { response: null, stale: reply.message ?? '' };";
  assert.ok(src.includes(find));
  const dir = mkdtempSync(join(tmpdir(), 'nr-mut-stale-'));
  try {
    writeFileSync(join(dir, 'notification-rule.model.ts'), readFileSync(join(DIR, 'notification-rule.model.ts'), 'utf8'));
    writeFileSync(join(dir, 'notification-rule-form.util.ts'), src.replace(find, ''));
    const mutated = await loadTs(join(dir, 'notification-rule-form.util.ts'));
    try {
      const stale = { ok: false, field: 'ExpectedUpdatedDate', message: 'x' };
      const run = await runSave(mutated.mod, [stale], true);
      assert.equal(run.outcome.stale, undefined, 'bản đột biến không trả stale — test gốc sẽ đỏ');
    } finally {
      mutated.cleanup?.();
    }
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
});

test('Bật hàng loạt cần hỏi khi máy chủ trả Field = ConfirmWarnings (không phân biệt hoa thường), không hỏi ở lỗi khác', () => {
  assert.equal(u.bulkNeedsConfirm({ ok: false, field: 'ConfirmWarnings' }), true);
  assert.equal(u.bulkNeedsConfirm({ ok: false, field: 'confirmwarnings' }), true);
  assert.equal(u.bulkNeedsConfirm({ ok: false, field: 'ConfirmInUse' }), false);
  assert.equal(u.bulkNeedsConfirm({ ok: true, field: 'ConfirmWarnings' }), false);
  assert.equal(u.bulkNeedsConfirm({ ok: false }), false);
  assert.equal(m.FIELD_CONFIRM_WARNINGS, 'ConfirmWarnings');
});

test('hộp / trang đã đóng hoặc khách sạn đã đổi ⇒ không gửi ghi / xoá; sau hộp cảnh báo Bật hàng loạt chỉ gửi khi Xác nhận + chưa đóng + đúng lượt (lessons #25)', () => {
  assert.equal(u.writeGuard({ closed: false, hotelChanged: false }), null);
  assert.equal(u.writeGuard({ closed: true, hotelChanged: false }), 'closed');
  assert.equal(u.writeGuard({ closed: false, hotelChanged: true }), 'hotelChanged');
  assert.equal(u.writeGuard({ closed: true, hotelChanged: true }), 'hotelChanged', 'đổi khách sạn được báo trước');
  assert.equal(u.canSendConfirmedBulk(true, { closed: false, turnMatches: true }), true);
  assert.equal(u.canSendConfirmedBulk(false, { closed: false, turnMatches: true }), false, 'Từ chối ⇒ không gửi');
  assert.equal(u.canSendConfirmedBulk(true, { closed: true, turnMatches: true }), false, 'trang đã huỷ trong lúc hộp mở');
  assert.equal(u.canSendConfirmedBulk(true, { closed: false, turnMatches: false }), false, 'đã đổi khách sạn');
});

test('dòng đăng ký của module khác chỉ đọc; tên dòng ở bảng kết quả hàng loạt', () => {
  assert.equal(u.isEditable({ isRegistered: true }), false);
  assert.equal(u.isEditable({ isRegistered: false }), true);
  assert.equal(u.isEditable(null), false);
  assert.equal(u.ruleDisplayName({ triggerName: 'Đặt phòng', channelName: 'Email', id: 3 }), 'Đặt phòng — Email');
  assert.equal(u.ruleDisplayName({ triggerCodeText: 'MOC', id: 3 }), 'MOC');
});
