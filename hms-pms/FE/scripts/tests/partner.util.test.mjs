// =============================================================================
// partner.util.test.mjs — canh các HÀM THUẦN của màn Đối tác (src/app/features/main/partner/partner.util.ts).
//   Vì sao: (1) CHẾ ĐỘ CHỈ ĐỌC khi xem khách sạn khác, KHOÁ khi chưa chắc (R-03-02-2); (2) dải «chưa có đối tác mặc định» chỉ cho ĐÚNG khách sạn đang xem (R-03-02-27);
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

test('Chỉ đọc: không chọn / chọn đúng khách sạn của vai trò ⇒ ghi được; khách sạn khác hoặc CHƯA BIẾT khách sạn của vai trò ⇒ khoá', () => {
  assert.equal(util.isReadOnlyView(null, null), false);
  assert.equal(util.isReadOnlyView(null, 3), false);
  assert.equal(util.isReadOnlyView(3, 3), false);
  assert.equal(util.isReadOnlyView(4, 3), true);
  assert.equal(util.isReadOnlyView(3, null), true);
});

test('Chỉ đọc theo LƯỢT TẢI: ô lọc đổi mà chưa tìm ⇒ khoá cả hai chiều; chưa tải lượt nào ⇒ khoá; dải nhãn theo dòng đang hiện', () => {
  const own = 3;
  const other = 4;
  // (dòng đang hiện, ô lọc, lý do khoá — null = ghi được, hiện dải nhãn khách sạn khác)
  const cases = [
    [other, null, 'pendingSearch', true],   // đang xem B, chọn «Tất cả» chưa tìm ⇒ vẫn là dòng của B
    [other, own, 'pendingSearch', true],    // đang xem B, chọn khách sạn của mình chưa tìm
    [other, other, 'otherHotel', true],
    [null, other, 'pendingSearch', false],  // dòng của mình, chọn B chưa tìm ⇒ khoá (chưa chắc) nhưng KHÔNG dán nhãn B lên dòng của mình
    [own, other, 'pendingSearch', false],
    [other, 5, 'pendingSearch', true],      // B → C chưa tìm
    [null, null, null, false],
    [null, own, null, false],
    [own, null, null, false],
    [own, own, null, false],
    [undefined, null, 'notLoaded', false],  // chưa có lượt tải thành công
    [undefined, other, 'notLoaded', false],
  ];
  for (const [loaded, filter, reason, banner] of cases) {
    const label = `loaded=${loaded} filter=${filter}`;
    assert.equal(util.readOnlyReasonOf(false, loaded, filter, own), reason, label);
    assert.equal(util.isOtherHotelOnScreen(loaded, own), banner, label);
    assert.equal(util.readOnlyReasonOf(true, loaded, filter, own), 'checkingRole', `đang hỏi lại vai trò ⇒ khoá (${label})`);
  }
  // Chưa biết khách sạn của vai trò: không nói «khách sạn khác»; không chọn gì thì ghi được (máy chủ quyết khách sạn).
  assert.equal(util.readOnlyReasonOf(false, other, other, null), 'unknownRoleHotel');
  assert.equal(util.readOnlyReasonOf(false, other, null, null), 'pendingSearch');
  assert.equal(util.readOnlyReasonOf(false, null, other, null), 'pendingSearch');
  assert.equal(util.readOnlyReasonOf(false, null, null, null), null);
});

test('Câu nhắc theo lý do: mỗi lý do một khoá riêng; chỉ `otherHotel` dùng câu «đang xem khách sạn khác» (vi / en)', () => {
  const reasons = ['checkingRole', 'notLoaded', 'pendingSearch', 'otherHotel', 'unknownRoleHotel'];
  const keys = reasons.map((r) => util.readOnlyHintKey(r));
  assert.deepEqual(keys, reasons.map((r) => `partner.readOnlyHint.${r}`));
  assert.equal(util.readOnlyHintKey(null), '');
  for (const [lang, marker] of [['vi', 'Đang xem khách sạn khác'], ['en', 'Viewing another hotel']]) {
    const hints = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8')).partner.readOnlyHint;
    assert.deepEqual(Object.keys(hints).sort(), [...reasons].sort(), lang);
    assert.deepEqual(reasons.filter((r) => hints[r].includes(marker)), ['otherHotel'], lang);
    assert.match(hints.pendingSearch, lang === 'vi' ? /Tải lại/ : /Reload/);
  }
});

test('Hỏi lại khách sạn của vai trò: chỉ tải lại lưới khi khách sạn ĐỔI hoặc trước đó chưa biết', () => {
  assert.equal(util.needsGridReload(3, 3), false);
  assert.equal(util.needsGridReload(3, 4), true);
  assert.equal(util.needsGridReload(3, null), true);
  assert.equal(util.needsGridReload(null, 3), true);
  assert.equal(util.needsGridReload(null, null), true);
});

test('Id khách sạn từ ô lọc / SearchHotels: chỉ số nguyên dương; mảng nhiều phần tử và giá trị lạ ⇒ null', () => {
  assert.equal(util.hotelIdFromFilter(5), 5);
  assert.equal(util.hotelIdFromFilter('5'), 5);
  assert.equal(util.hotelIdFromFilter([5]), 5);
  for (const bad of [[5, 6], [], '', ' ', 0, -1, 1.5, 'x', null, undefined]) assert.equal(util.hotelIdFromFilter(bad), null, JSON.stringify(bad));
  assert.equal(util.currentHotelIdOf([{ id: 1, isCurrent: false }, { id: 2, isCurrent: true }]), 2);
  assert.equal(util.currentHotelIdOf([{ id: 2, isCurrent: 'true' }]), null);
  assert.equal(util.currentHotelIdOf({}), null);
  assert.equal(util.hotelNameOf([{ id: 2, name: '', displayName: 'KS - B' }], 2), 'KS - B');
  assert.equal(util.hotelNameOf([{ id: 2, name: 'B' }], 3), '');
});

test('Dải thiếu đối tác mặc định: chỉ khi máy chủ trả hasDefault=false cho ĐÚNG khách sạn đang xem', () => {
  const missing = util.defaultStatusOf({ hotelId: 3, hasDefault: false }, null);
  assert.equal(util.isDefaultWarningVisible(missing, null), true);
  assert.equal(util.isDefaultWarningVisible(missing, 4), false, 'đổi ô lọc ⇒ ẩn tới khi có câu trả lời mới');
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
