// =============================================================================
// partner.util.test.mjs — canh các HÀM THUẦN của màn Đối tác (src/app/features/main/partner/partner.util.ts).
//   Vì sao: (1) KHOÁ GHI / XUẤT khi chưa chắc dòng đang hiện thuộc khách sạn của vai trò; (2) dải «chưa có đối tác mặc định» chỉ cho ĐÚNG khách sạn đang xem (R-03-02-27);
//   (3) cảnh báo mềm / email cũ sai dạng (R-03-02-12/13); (4) payload ghi đủ trường; (5) luồng cảnh báo trùng KHÔNG bao giờ tự xác nhận (R-03-02-8…10).
//   Luật email dùng ĐÚNG hàm lõi `isValidEmail` (nạp tệp thật qua overlay), không chép tay.
//   Giới hạn nói thẳng: chỉ hàm thuần — không dựng component / hộp / gọi BE. Chạy: `npm run check:unit` hoặc `node --test scripts/tests/partner.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

// Đột biến thử trên BẢN SAO: đặt `PARTNER_UTIL_DIR` trỏ tới thư mục module sao chép.
const DIR = process.env.PARTNER_UTIL_DIR || join(APP, 'features', 'main', 'partner');

let util;
let rules;
const cleanups = [];

before(async () => {
  const u = await loadTs(join(DIR, 'partner.util.ts'));
  const r = await loadTs(join(APP, 'platform', 'core', 'utils', 'contact-rules.util.ts'));
  util = u.mod;
  rules = r.mod;
  cleanups.push(u.cleanup, r.cleanup);
});
after(() => cleanups.forEach((c) => c()));

test('Khoá ghi / xuất: đang hỏi lại khách sạn của vai trò / chưa tải xong ⇒ khoá; còn lại ghi được', () => {
  assert.equal(util.readOnlyReasonOf(false, true), null);
  assert.equal(util.readOnlyReasonOf(false, false), 'notLoaded');
  assert.equal(util.readOnlyReasonOf(true, true), 'checkingRole');
  assert.equal(util.readOnlyReasonOf(true, false), 'checkingRole');
});

test('Câu nhắc theo lý do: mỗi lý do một khoá riêng, có ở vi / en', () => {
  const reasons = ['checkingRole', 'notLoaded'];
  assert.deepEqual(reasons.map((r) => util.readOnlyHintKey(r)), reasons.map((r) => `partner.readOnlyHint.${r}`));
  assert.equal(util.readOnlyHintKey(null), '');
  for (const lang of ['vi', 'en']) {
    const hints = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8')).partner.readOnlyHint;
    assert.deepEqual(Object.keys(hints).sort(), [...reasons].sort(), lang);
  }
});

test('Hỏi lại khách sạn của vai trò: chỉ tải lại lưới khi khách sạn ĐỔI hoặc trước đó chưa biết', () => {
  assert.equal(util.needsGridReload(3, 3), false);
  assert.equal(util.needsGridReload(3, 4), true);
  assert.equal(util.needsGridReload(3, null), true);
  assert.equal(util.needsGridReload(null, 3), true);
  assert.equal(util.needsGridReload(null, null), true);
});

test('Id khách sạn của vai trò từ SearchHotels: chỉ phần tử `isCurrent === true` có id nguyên dương', () => {
  assert.equal(util.currentHotelIdOf([{ id: 1, isCurrent: false }, { id: 2, isCurrent: true }]), 2);
  assert.equal(util.currentHotelIdOf([{ id: 2, isCurrent: 'true' }]), null);
  assert.equal(util.currentHotelIdOf({}), null);
});

test('Dải thiếu đối tác mặc định: chỉ khi máy chủ trả hasDefault=false cho ĐÚNG khách sạn đang xem', () => {
  const missing = util.defaultStatusOf({ hotelId: 3, hasDefault: false }, null);
  assert.equal(util.isDefaultWarningVisible(missing, null), true);
  assert.equal(util.isDefaultWarningVisible(missing, 4), false, 'câu trả lời của khách sạn khác ⇒ ẩn');
  assert.equal(util.isDefaultWarningVisible(util.defaultStatusOf({ hasDefault: false }, 4), 4), true);
  assert.equal(util.isDefaultWarningVisible(util.defaultStatusOf({ hasDefault: true }, null), null), false);
  assert.equal(util.defaultStatusOf({ hasDefault: 'false' }, null), null);
  assert.equal(util.defaultStatusOf(null, null), null);
  assert.equal(util.isDefaultWarningVisible(null, null), false);
});

test('Nhãn «Mặc định» chỉ gắn cho dòng isDefault; dòng khác bị xoá nhãn', () => {
  const rows = [{ isDefault: true }, { isDefault: false, defaultTag: 'cũ' }, null];
  util.withDefaultTag(rows, 'Mặc định');
  assert.equal(rows[0].defaultTag, 'Mặc định');
  assert.equal(rows[1].defaultTag, '');
  assert.doesNotThrow(() => util.withDefaultTag(undefined, 'x'));
});

test('Đối tác mặc định: Sửa theo cờ bản ghi (đổi mã không đổi cờ); Thêm chỉ khi CHẮC CHẮN chưa có mặc định và mã KHACH_LE mọi kiểu', () => {
  const add = (code, hotelHasDefault) => util.willBeDefaultPartner({ isEdit: false, recordIsDefault: undefined, code, hotelHasDefault });
  assert.equal(add(' khach_le ', false), true);
  assert.equal(add('KHACH_LE', true), false);
  assert.equal(add('KHACH_LE', null), false);
  assert.equal(add('KHACH_LE2', false), false);
  assert.equal(util.willBeDefaultPartner({ isEdit: true, recordIsDefault: true, code: 'X', hotelHasDefault: true }), true);
  assert.equal(util.willBeDefaultPartner({ isEdit: true, recordIsDefault: false, code: 'KHACH_LE', hotelHasDefault: false }), false);
});

test('Cảnh báo mềm MST / Địa chỉ (R-03-02-13): thiếu sau khi cắt; MST đếm bỏ khoảng trắng và gạch nối; mặc định thì không cảnh báo', () => {
  assert.deepEqual(util.softWarningKeys({ taxCode: '  ', address: null, isDefault: false }), { taxCode: 'partner.warn.manualInvoice', address: 'partner.warn.manualInvoice' });
  for (const ok of ['0101234567', '0101234567-001', '010 123 4567 001']) assert.equal(util.softWarningKeys({ taxCode: ok, address: 'a', isDefault: false }).taxCode, '', ok);
  for (const bad of ['010123456', '01012345678', '010123456789', '01012345678901', '010123456A']) assert.equal(util.softWarningKeys({ taxCode: bad, address: 'a', isDefault: false }).taxCode, 'partner.warn.taxCodeShape', bad);
  assert.deepEqual(util.softWarningKeys({ taxCode: '', address: '', isDefault: true }), { taxCode: '', address: '' });
});

test('Email (R-03-02-12, luật lõi): sai dạng thì chặn; giữ nguyên email cũ sai dạng (kể cả thêm khoảng trắng) thì lưu được và hiện cảnh báo; đổi sang sai khác thì chặn', () => {
  const broken = (value, original) => util.emailRuleBroken(value, original, rules.isValidEmail);
  assert.equal(broken('', 'x@'), false);
  assert.equal(broken('a@b.vn', null), false);
  assert.equal(broken('a@b', null), true);
  assert.equal(broken('abc', null), true);
  assert.equal(broken('  cu-sai@  ', 'cu-sai@'), false);
  assert.equal(broken('moi-sai@', 'cu-sai@'), true);
  assert.equal(util.showsOldEmailWarning(true, 'cu-sai@', ' cu-sai@ '), true);
  assert.equal(util.showsOldEmailWarning(true, 'cu-sai@', 'a@b.vn'), false);
  assert.equal(util.showsOldEmailWarning(true, 'cu-sai@', ''), false);
  assert.equal(util.showsOldEmailWarning(false, 'a@b.vn', 'a@b.vn'), false);
});

test('Payload ghi ĐỦ trường: cắt khoảng trắng, ô trống ⇒ null, status chỉ true thật mới bật, id chỉ khi Sửa, mặc định chưa xác nhận', () => {
  const value = { id: 7, partnerGroupId: '3', code: ' DL01 ', name: ' Cty ', taxCode: ' ', phone: '090', email: '', address: undefined, status: 'false' };
  assert.deepEqual(util.buildWritePayload(value, null, false), { hotelId: null, partnerGroupId: 3, code: 'DL01', name: 'Cty', taxCode: null, phone: '090', email: null, address: null, status: false, confirmWarnings: false });
  const edit = util.buildWritePayload({ ...value, status: true }, 2, true);
  assert.equal(edit.id, 7);
  assert.equal(edit.hotelId, 2);
  assert.equal(edit.status, true);
  assert.deepEqual(util.buildDuplicateQuery(edit), { id: 7, name: 'Cty', taxCode: null, phone: '090' });
  assert.equal('id' in util.buildDuplicateQuery(util.buildWritePayload(value, null, false)), false);
});

test('Nhận ra cảnh báo trùng đúng phong bì; lựa chọn M4 lạ ⇒ quay lại; «Dùng đối tác này» không có nghĩa khi Sửa', () => {
  assert.equal(util.isDuplicateWarning({ ok: false, field: 'ConfirmWarnings' }), true);
  assert.equal(util.isDuplicateWarning({ ok: false, field: 'confirmWarnings' }), true);
  assert.equal(util.isDuplicateWarning({ ok: true, field: 'ConfirmWarnings' }), false);
  assert.equal(util.isDuplicateWarning({ ok: false, field: 'Code' }), false);
  assert.equal(util.isDuplicateWarning({ ok: false }), false);
  assert.equal(util.duplicateChoiceOf('confirm', true), 'confirm');
  assert.equal(util.duplicateChoiceOf('use-existing', false), 'use-existing');
  assert.equal(util.duplicateChoiceOf('use-existing', true), 'back');
  for (const odd of [undefined, null, '', true, 'x']) assert.equal(util.duplicateChoiceOf(odd, false), 'back');
  assert.deepEqual(util.duplicateRowsOf({}), []);
  assert.equal(util.duplicateRowsOf([{ id: 1 }, null, { id: 0 }]).length, 1);
});

/** Chạy cổng cảnh báo trùng với phản hồi giả; trả kết cục + nhật ký lời gọi. */
async function runGate({ responses, rows = [{ id: 1 }], choice = 'confirm' }) {
  const calls = [];
  const queue = [...responses];
  const outcome = await util.saveWithDuplicateGate({
    send: async (confirm) => { calls.push(`send:${confirm}`); return queue.shift(); },
    isWarning: (r) => r === 'warn',
    findDuplicates: async () => { calls.push('find'); return rows; },
    ask: async () => { calls.push('ask'); return choice; },
  });
  return { outcome, calls };
}

test('Luồng lưu: không cảnh báo ⇒ gửi MỘT lần chưa xác nhận, không hỏi', async () => {
  for (const response of ['ok', 'lỗi trường']) {
    const { outcome, calls } = await runGate({ responses: [response] });
    assert.deepEqual(outcome, { kind: 'response', response });
    assert.deepEqual(calls, ['send:false']);
  }
});

test('Luồng lưu: cảnh báo + «Vẫn tạo mới / Vẫn lưu» ⇒ gửi lại CÓ xác nhận, đúng thứ tự', async () => {
  const { outcome, calls } = await runGate({ responses: ['warn', 'ok'] });
  assert.deepEqual(outcome, { kind: 'response', response: 'ok' });
  assert.deepEqual(calls, ['send:false', 'find', 'ask', 'send:true']);
});

test('Luồng lưu: «Quay lại» / «Dùng đối tác này» ⇒ KHÔNG gửi lần hai', async () => {
  for (const choice of ['back', 'use-existing']) {
    const { outcome, calls } = await runGate({ responses: ['warn'], choice });
    assert.deepEqual(outcome, { kind: choice });
    assert.deepEqual(calls, ['send:false', 'find', 'ask']);
  }
});

test('Luồng lưu: không lấy được danh sách trùng ⇒ KHÔNG tự xác nhận, trả câu cảnh báo của máy chủ', async () => {
  const { outcome, calls } = await runGate({ responses: ['warn'], rows: [] });
  assert.deepEqual(outcome, { kind: 'response', response: 'warn' });
  assert.deepEqual(calls, ['send:false', 'find']);
});

test('Danh sách nhóm: không phải mảng ⇒ null (không kết luận «chưa có nhóm»); mảng rỗng ⇒ []', () => {
  assert.equal(util.groupOptionsOf(null), null);
  assert.equal(util.groupOptionsOf({}), null);
  assert.deepEqual(util.groupOptionsOf([]), []);
  assert.equal(util.groupOptionsOf([{ id: 1 }, { id: -1 }, null]).length, 1);
});

test('Dòng hộp đếm-trước: tham số nội suy; dòng lạ không ném', () => {
  assert.deepEqual(util.bulkLineParams({ code: 'A', name: 'B', count: 2 }), { code: 'A', name: 'B', n: 2 });
  assert.deepEqual(util.bulkLineParams(null), { code: '', name: '', n: 0 });
});
