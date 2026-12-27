// =============================================================================
// customer.util.test.mjs — hàm thuần của module Khách hàng (customer.util.ts): chỉ đọc fail-closed, ô tìm chờ 500 ms, chuẩn hoá + cảnh báo mềm, payload đủ trường, cổng cảnh báo trùng,
// đồng ý nhận thông báo, tạo đối tác từ khách. Dùng ĐÚNG `contact-rules.util` của lõi (không chép luật email / số giấy tờ). Dữ liệu thử là dữ liệu GIẢ.
// Chạy: `node --test scripts/tests/customer.util.test.mjs` (thuộc `npm run check:unit`). Đột biến trên bản sao: đặt `CUSTOMER_UTIL_DIR`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.CUSTOMER_UTIL_DIR || join(APP, 'features', 'main', 'customer');
const KIT = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit);
const contactRules = readFileSync(join(KIT, 'platform', 'core', 'utils', 'contact-rules.util.ts'), 'utf8');
const { mod: u, cleanup } = await loadTs(join(DIR, 'customer.util.ts'), { stubs: { '@core/utils/contact-rules.util': contactRules } });
after(cleanup);

test('Chỉ đọc: chỉ mở khi ĐÃ tải xong VÀ dòng đang hiện + ô lọc đều là khách sạn của vai trò; mỗi trạng thái một lý do', () => {
  assert.equal(u.readOnlyReason(undefined, null, 1, false), 'loading');
  assert.equal(u.readOnlyReason(undefined, null, 1, true), 'loadFailed');
  assert.equal(u.readOnlyReason(null, null, null, false), '', 'tải không kèm ô lọc = khách sạn của vai trò');
  assert.equal(u.readOnlyReason(1, 1, 1, false), '');
  assert.equal(u.readOnlyReason(null, null, 1, true), '', 'đã từng tải xong thì lỗi sau không đổi lý do');
  assert.equal(u.readOnlyReason(2, 2, 1, false), 'otherHotel');
  assert.equal(u.readOnlyReason(2, null, 1, false), 'otherHotel', 'bỏ ô lọc mà chưa tìm: dòng đang hiện vẫn là khách sạn khác');
  assert.equal(u.readOnlyReason(null, 2, 1, false), 'pendingFilter', 'đổi ô lọc mà chưa tìm');
  assert.equal(u.readOnlyReason(1, 2, 1, false), 'pendingFilter');
  assert.equal(u.readOnlyReason(2, null, null, false), 'unknownHotel');
  assert.equal(u.readOnlyReason(null, 2, null, false), 'unknownHotel');
});

test('Dải «Đang xem khách sạn khác» chỉ khi CHẮC CHẮN là khách sạn khác', () => {
  assert.equal(u.isOtherHotelOnScreen(2, 1), true);
  for (const [loaded, current] of [[undefined, 1], [null, 1], [1, 1], [2, null]]) assert.equal(u.isOtherHotelOnScreen(loaded, current), false, `${loaded}/${current}`);
});

test('SearchHotels / ô lọc: dữ liệu lạ ⇒ null (fail-closed)', () => {
  assert.equal(u.currentHotelIdOf([{ id: 3, isCurrent: false }, { id: 4, isCurrent: true }]), 4);
  for (const bad of [null, {}, [], [{ id: 4 }], [{ id: 0, isCurrent: true }], [{ id: 4, isCurrent: 'true' }]]) assert.equal(u.currentHotelIdOf(bad), null, JSON.stringify(bad));
  assert.equal(u.hotelIdFromFilter('7'), 7);
  assert.equal(u.hotelIdFromFilter([7]), 7);
  for (const bad of ['', null, undefined, [1, 2], 'x', -1]) assert.equal(u.hotelIdFromFilter(bad), null);
  assert.equal(u.hotelNameOf([{ id: 2, name: '', displayName: 'B - Hai' }], 2), 'B - Hai');
  assert.equal(u.hotelNameOf([{ id: 2, name: 'Hai' }], 3), '');
});

test('Dòng / hồ sơ bị khoá: ẩn danh, đã gộp, khách sạn khác; thiếu cờ isReadOnly ⇒ khoá', () => {
  assert.equal(u.isRowLocked({ isReadOnly: false, isAnonymized: false, mergedIntoId: null }), false);
  for (const row of [null, {}, { isReadOnly: true }, { isReadOnly: false, isAnonymized: true }, { isReadOnly: false, mergedIntoId: 5 }]) assert.equal(u.isRowLocked(row), true, JSON.stringify(row));
  assert.equal(u.recordLock({ mergedIntoId: 5, isAnonymized: true, isReadOnly: true }, false), 'merged');
  assert.equal(u.recordLock({ isAnonymized: true, isReadOnly: true }, false), 'anonymized');
  assert.equal(u.recordLock({ isReadOnly: true }, false), 'otherHotel');
  assert.equal(u.recordLock({ isReadOnly: false }, true), 'screen');
  assert.equal(u.recordLock({ isReadOnly: false }, false), '');
  assert.equal(u.recordLock(null, false), '');
});

test('Tham số của hàng lọc: `find.param` thắng tên cột (Khách sạn ⇒ hotelId), rồi `field`, rồi khoá bỏ `_find` — cùng công thức lõi', () => {
  assert.equal(u.findParamKeyOf({ key: 'hotelName_find', find: { param: 'hotelId' } }), 'hotelId');
  assert.equal(u.findParamKeyOf({ key: 'handler_find', field: 'handlerName' }), 'handlerName');
  assert.equal(u.findParamKeyOf({ key: 'sex_find', find: {} }), 'sex');
  assert.equal(u.findParamKeyOf(null), '');
  const core = readFileSync(join(KIT, 'platform', 'ui', 'table', 'g-table-template', 'g-table-template.component.ts'), 'utf8');
  assert.match(core, /findParamKey\(col: any\): string \{ return col\?\.find\?\.param \|\| col\?\.field \|\| \(col\?\.key \|\| ''\)\.replace\('_find', ''\); \}/, 'lõi đổi công thức ⇒ màn phải đổi theo');
});

test('Ô tìm nhanh: chỉ chạy sau lần gõ CUỐI; Enter chạy ngay một lần; huỷ thì không chạy', () => {
  let runs = 0; let next = 0; const timers = new Map(); const delays = [];
  const d = u.createDebouncer(500, () => runs++, (fn, ms) => { delays.push(ms); timers.set(++next, fn); return next; }, (h) => timers.delete(h));
  const fire = () => { for (const [h, fn] of [...timers]) { timers.delete(h); fn(); } };
  d.push(); d.push(); d.push();
  assert.equal(timers.size, 1, 'mỗi lần gõ đặt lại đồng hồ'); assert.equal(runs, 0); assert.deepEqual([...new Set(delays)], [500]);
  fire(); assert.equal(runs, 1);
  d.push(); d.flush(); assert.equal(runs, 2); assert.equal(timers.size, 0, 'Enter bỏ đồng hồ đang chờ');
  d.push(); d.cancel(); fire(); assert.equal(runs, 2);
});

test('Chuẩn hoá họ tên và số giấy tờ khớp BE (R-03-03-6/19); độ dài tính SAU chuẩn hoá', () => {
  assert.equal(u.normalizeFullName('  Khách   Thử \n Một '), 'Khách Thử Một');
  assert.equal(u.normalizeCard(' 079 123-456 789 '), '079123456789');
  assert.equal(u.normalizeCard('ab-12cd'), 'AB12CD');
  for (const blank of ['', '   ', ' - ', null, undefined]) assert.equal(u.normalizeCard(blank), null, String(blank));
  assert.equal(u.lengthError('a'.repeat(100), 100), null);
  assert.deepEqual(u.lengthError('a'.repeat(101), 100), { customerLength: { messageKey: 'customer.maxLength', params: { n: 100 } } });
  assert.equal(u.lengthError(null, 50), null);
});

test('Ô Loại theo ô Số (R-03-03-22/23): số trống ⇒ khoá + xoá; có số ⇒ mở', () => {
  assert.deepEqual(u.idTypeState(' - '), { enabled: false, clear: true });
  assert.deepEqual(u.idTypeState('A1'), { enabled: true, clear: false });
});

test('Cảnh báo mềm mẫu số giấy tờ (R-03-03-21): 0 và 3 đúng 12 số; 1 là 9 hoặc 12; 2 là 6–9 chữ và số; 9 không kiểm', () => {
  for (const type of [0, 3]) {
    assert.equal(u.cardWarningKey(type, '000000000000'), null, `loại ${type}`);
    assert.equal(u.cardWarningKey(type, '000 000-000 000'), null, 'so sau chuẩn hoá');
    assert.equal(u.cardWarningKey(type, '000000000'), 'customer.warn.idTwelve', `loại ${type}`);
  }
  assert.equal(u.cardWarningKey(1, '000000000'), null);
  assert.equal(u.cardWarningKey(1, '000000000000'), null);
  assert.equal(u.cardWarningKey(1, '0000000000'), 'customer.warn.idOldCard');
  assert.equal(u.cardWarningKey(2, 'x00000'), null);
  assert.equal(u.cardWarningKey(2, '00000'), 'customer.warn.idPassport');
  assert.equal(u.cardWarningKey(2, '0000000000'), 'customer.warn.idPassport');
  assert.equal(u.cardWarningKey(9, '1'), null);
  assert.equal(u.cardWarningKey('', '1'), null);
  assert.equal(u.cardWarningKey(null, '1'), null);
  assert.equal(u.cardWarningKey(0, ''), null);
});

test('Điện thoại (R-03-03-11/12): ba cách viết cùng một số chữ số; cảnh báo dưới 8 / trên 15; trống không cảnh báo', () => {
  for (const v of ['0000 000 111', '+84000000111', '(0000) 000.111', '84000000111']) assert.equal(u.phoneDigitCount(v), 10, v);
  assert.equal(u.phoneWarningCount('0000000'), 7);
  assert.equal(u.phoneWarningCount('00000000'), null);
  assert.equal(u.phoneWarningCount('0'.repeat(15)), null);
  assert.equal(u.phoneWarningCount('0'.repeat(16)), 16);
  assert.equal(u.phoneWarningCount('abc'), 0, 'chữ không tính là chữ số');
  assert.equal(u.phoneWarningCount('  '), null);
});

test('Bề rộng hai cột nhận phần dư (Họ tên, Email): màn rộng chia đôi phần dư, màn hẹp giữ bề rộng gốc', () => {
  assert.equal(u.wideColumnWidth(185, 1920), '335px');
  assert.equal(u.wideColumnWidth(200, 1920), '350px');
  assert.equal(u.wideColumnWidth(185, 1366), '185px');
  assert.equal(u.wideColumnWidth(200, 800), '200px');
});

test('Tên mục danh mục theo id: 0 của enum hợp lệ', () => {
  assert.equal(u.categoryNameOf([{ id: 0, name: 'Không' }], 0), 'Không', 'id 0 của enum hợp lệ');
  assert.equal(u.categoryNameOf(null, 1), '');
});

test('Email (R-03-03-14/15): sai dạng chặn khi ĐỔI; email cũ sai giữ nguyên thì lưu được và có cảnh báo', () => {
  assert.equal(u.emailRuleBroken('', null), false);
  assert.equal(u.emailRuleBroken('a@example.com', null), false);
  assert.equal(u.emailRuleBroken('sai', null), true);
  assert.equal(u.emailRuleBroken('cu-sai', ' cu-sai '), false);
  assert.equal(u.emailRuleBroken('moi-sai', 'cu-sai'), true);
  assert.equal(u.showsOldEmailWarning(true, 'cu-sai', 'cu-sai'), true);
  assert.equal(u.showsOldEmailWarning(true, 'cu-sai', 'a@example.com'), false);
  assert.equal(u.showsOldEmailWarning(false, 'a@example.com', 'a@example.com'), false);
});

test('Ngày sinh (R-03-03-10): biên 1900-01-01 và hôm nay UTC+7; chuỗi giữ nguyên phần ngày', () => {
  assert.equal(u.todayVietnamText(Date.UTC(2026, 10, 25, 17, 30)), '2026-11-26', '00:30 giờ Việt Nam đã sang ngày mới');
  assert.equal(u.dateOnlyText('1990-03-04T00:00:00+07:00'), '1990-03-04');
  assert.equal(u.dateOnlyText('1990-03-04 00:00:00'), '1990-03-04');
  assert.equal(u.dateOnlyText(new Date(1990, 2, 4)), '1990-03-04');
  assert.equal(u.dateOnlyText(new Date('x')), null);
  const local = u.toLocalDate('1990-03-04T00:00:00+07:00');
  assert.deepEqual([local.getFullYear(), local.getMonth(), local.getDate(), local.getHours()], [1990, 2, 4, 0]);
  assert.equal(u.dateOnlyText(local), '1990-03-04', 'đi và về không lệch ngày');
  assert.equal(u.toLocalDate(''), null);
  const today = '2026-11-26';
  assert.equal(u.isBirthdayBroken(null, today), false);
  assert.equal(u.isBirthdayBroken('1900-01-01', today), false);
  assert.equal(u.isBirthdayBroken('1899-12-31', today), true);
  assert.equal(u.isBirthdayBroken('2026-11-26', today), false);
  assert.equal(u.isBirthdayBroken('2026-11-27', today), true);
  assert.equal(u.isBirthdayBroken('abc', today), true);
});

const RAW = {
  id: 5, fullName: '  Khách   Thử ', sex: 0, nationalityId: 3, birthday: '1990-03-04T00:00:00', identificationType: 0, identificationCard: '000 000-000 000', phone: ' 0000 000 111 ',
  email: ' a@example.com ', address: '  ', guestClassId: '', careStaffId: '', note: ' ghi chú ', allowNotification: true,
};

test('Payload Thêm ĐỦ trường: 0 là giá trị thật, trống ⇒ null, điện thoại NGUYÊN VĂN, không id / mốc', () => {
  const before = JSON.stringify(RAW);
  const p = u.buildWritePayload(RAW, { isEdit: false, viewedHotelId: null, id: 5, updatedDate: 'x' });
  assert.deepEqual(p, {
    hotelId: null, fullName: 'Khách Thử', sex: 0, nationalityId: 3, identificationCard: '000000000000', identificationType: 0, phone: ' 0000 000 111 ', email: 'a@example.com', address: null,
    birthday: '1990-03-04', guestClassId: null, careStaffId: null, note: 'ghi chú', confirmWarnings: false, allowNotification: true,
  });
  assert.equal(JSON.stringify(RAW), before, 'không đổi đầu vào');
  assert.equal(u.buildWritePayload({ ...RAW, allowNotification: 'true' }, { isEdit: false, viewedHotelId: 2 }).allowNotification, false);
});

test('Payload Sửa: id + mốc NGUYÊN CHUỖI (7 chữ số thập phân), không allowNotification; xoá số ⇒ xoá loại', () => {
  const stamp = '2026-11-26T10:11:12.1234567+07:00';
  const p = u.buildWritePayload({ ...RAW, identificationCard: ' ', phone: '   ' }, { isEdit: true, viewedHotelId: 2, id: 5, stamp });
  assert.equal(p.id, 5); assert.equal(p.expectedUpdatedDate, stamp); assert.equal(p.hotelId, 2);
  assert.ok(!('allowNotification' in p));
  assert.equal(p.identificationCard, null); assert.equal(p.identificationType, null); assert.equal(p.phone, null);
  assert.equal(u.buildWritePayload(RAW, { isEdit: true, viewedHotelId: null, id: 5, stamp: null }).expectedUpdatedDate, null);
  assert.deepEqual(u.buildDuplicateQuery(p), { id: 5, hotelId: 2, identificationCard: null, nationalityId: 3, phone: null });
});

test('Cảnh báo trùng: chỉ `field = ConfirmWarnings`; chỉ chọn ghi mới gửi lại có xác nhận', async () => {
  assert.equal(u.isDuplicateWarning({ ok: false, field: 'confirmWarnings' }), true);
  for (const m of [null, { ok: true, field: 'ConfirmWarnings' }, { ok: false, field: 'Phone' }, { ok: false }]) assert.equal(u.isDuplicateWarning(m), false);
  const run = async ({ first = { warn: true }, rows = [{ id: 1 }], choice = { action: 'confirm' } } = {}) => {
    const sent = [];
    const outcome = await u.saveWithDuplicateGate({
      send: async (c) => { sent.push(c); return c ? { ok: true } : first; }, isWarning: (r) => r.warn === true, findDuplicates: async () => rows, ask: async () => choice,
    });
    return { sent, outcome };
  };
  assert.deepEqual((await run({ first: { ok: true } })).sent, [false]);
  assert.deepEqual((await run()).sent, [false, true]);
  assert.deepEqual((await run({ choice: { action: 'back' } })), { sent: [false], outcome: { kind: 'back' } });
  assert.deepEqual((await run({ choice: { action: 'use-existing', row: { id: 1 } } })), { sent: [false], outcome: { kind: 'use-existing', row: { id: 1 } } });
  const empty = await run({ rows: [] });
  assert.deepEqual(empty.sent, [false], 'không lấy được danh sách ⇒ KHÔNG tự xác nhận');
  assert.equal(empty.outcome.kind, 'response');
});

test('Lựa chọn ở hộp trùng: dòng chặn thì không bao giờ xác nhận; kết quả lạ ⇒ quay lại', () => {
  assert.deepEqual(u.duplicateChoiceOf({ action: 'confirm' }, false), { action: 'confirm' });
  assert.deepEqual(u.duplicateChoiceOf({ action: 'confirm' }, true), { action: 'back' });
  assert.deepEqual(u.duplicateChoiceOf({ action: 'use-existing', row: { id: 2 } }, true), { action: 'use-existing', row: { id: 2 } });
  for (const r of [undefined, null, 'confirm', true, { action: 'use-existing' }]) assert.deepEqual(u.duplicateChoiceOf(r, false), { action: 'back' }, String(r));
  assert.equal(u.hasBlockingRow([{ isBlocking: false }, { isBlocking: true }]), true);
  assert.equal(u.hasBlockingRow([{ isBlocking: false }]), false);
  assert.deepEqual(u.duplicateRowsOf([{ id: 1 }, { id: 0 }, null]), [{ id: 1 }]);
  assert.deepEqual(u.duplicateRowsOf({}), []);
});

test('«Dùng hồ sơ này»: tìm theo điện thoại khi trùng điện thoại, theo số giấy tờ khi trùng giấy tờ; bỏ mọi bộ lọc', () => {
  const row = { phone: '0000', identificationCard: 'AB1', fullName: 'Khách Thử' };
  assert.deepEqual(u.existingSearchOf({ ...row, matchType: 2 }), { name: 'phoneKeyword', value: '0000' });
  assert.deepEqual(u.existingSearchOf({ ...row, matchType: 0 }), { name: 'cardKeyword', value: 'AB1' });
  assert.deepEqual(u.existingSearchOf({ ...row, matchType: 1 }), { name: 'cardKeyword', value: 'AB1' });
  assert.deepEqual(u.existingSearchOf({ ...row, matchType: 0, identificationCard: null }), { name: 'phoneKeyword', value: '0000' });
  // A-237 mục 3: số đã che không dùng để tìm lại — rơi sang điện thoại rồi họ tên
  assert.deepEqual(u.existingSearchOf({ ...row, matchType: 1, identificationCard: '••••••••1234' }), { name: 'phoneKeyword', value: '0000' });
  assert.deepEqual(u.existingSearchOf({ matchType: 0, phone: null, identificationCard: '••••••••', fullName: 'Khách Thử' }), { name: 'nameKeyword', value: 'Khách Thử' });
  assert.deepEqual(u.existingSearchOf({ matchType: 0, phone: null, identificationCard: null, fullName: 'Khách Thử' }), { name: 'nameKeyword', value: 'Khách Thử' });
  assert.deepEqual(u.paramsForExisting({ pageIndex: 4, pageSize: 30, sortby: 'phone', hotelId: 9, nationalityId: [1], consentSms: 'true', nameKeyword: 'cũ' }, { name: 'cardKeyword', value: 'AB1' }, 50), { pageIndex: 1, pageSize: 30, cardKeyword: 'AB1', sortby: 'phone' });
  assert.equal(u.paramsForExisting({}, { name: 'phoneKeyword', value: 'x' }, 50).pageSize, 50);
  assert.equal(u.hasFailedConsent({ consentFailedChannels: [1] }), true);
  for (const p of [null, {}, { consentFailedChannels: [] }]) assert.equal(u.hasFailedConsent(p), false);
});

test('Đồng ý: dữ liệu lạ ⇒ null; thiếu cờ ⇒ chỉ đọc; chỉ giữ Email + SMS', () => {
  for (const bad of [null, {}, { customerId: 1 }, { channels: [] }]) assert.equal(u.consentSheetOf(bad), null);
  const sheet = u.consentSheetOf({ customerId: 1, channels: [{ channel: 1 }, { channel: 2 }, { channel: 0 }] });
  assert.equal(sheet.isReadOnly, true);
  assert.deepEqual(sheet.channels.map((x) => x.channel), [0, 1]);
  assert.equal(u.consentSheetOf({ customerId: 1, isReadOnly: false, channels: [] }).isReadOnly, false);
});

test('Đồng ý: câu phụ đúng trạng thái; chỉ gửi kênh ĐÃ ĐỔI', () => {
  assert.equal(u.consentMetaKey({ changedDate: null, isDefaultRow: true, isAllowed: false }), 'customer.consent.metaNone');
  assert.equal(u.consentMetaKey({ changedDate: 'd', isDefaultRow: true, isAllowed: false }), 'customer.consent.metaDefault');
  assert.equal(u.consentMetaKey({ changedDate: 'd', isDefaultRow: true, isAllowed: true, changedUserName: 'A' }), 'customer.consent.metaChanged', 'dòng mới tạo ở trạng thái đồng ý không phải «mặc định chưa đồng ý»');
  assert.equal(u.consentMetaKey({ changedDate: 'd', isDefaultRow: false, isAllowed: false, changedUserName: null }), 'customer.consent.metaChangedNoUser');
  const rows = [{ channel: 0, isAllowed: false }, { channel: 1, isAllowed: true }];
  assert.deepEqual(u.changedConsents(rows, { 0: false, 1: true }), []);
  assert.deepEqual(u.changedConsents(rows, { 0: true, 1: true }), [{ channel: 0, isAllowed: true }]);
  assert.deepEqual(u.changedConsents(rows, { 1: false }), [{ channel: 1, isAllowed: false }]);
  assert.deepEqual(u.changedConsents(rows, { 0: null, 1: 'false' }), []);
});

test('Tạo đối tác (R-03-03-55): điền sẵn Mã KH{id}, Tên, Điện thoại; ba ô và nhóm để trống', () => {
  assert.deepEqual(u.partnerPrefill({ id: 12, fullName: 'Khách Thử', phone: ' 0000 ' }), { partnerGroupId: null, code: 'KH12', name: 'Khách Thử', phone: '0000', taxCode: null, email: null, address: null });
  assert.equal(u.partnerPrefill({ id: 1, fullName: 'a'.repeat(250) }).name.length, 200);
  const p = u.buildPartnerPayload({ partnerGroupId: '4', code: ' KH1 ', name: ' Tên ', phone: '', taxCode: ' ', email: null }, 1, null);
  assert.deepEqual(p, { customerId: 1, hotelId: null, partnerGroupId: 4, code: 'KH1', name: 'Tên', phone: null, taxCode: null, email: null, address: null, confirmWarnings: false });
  assert.deepEqual(u.buildPartnerDuplicateQuery(p), { name: 'Tên', taxCode: null, phone: null });
  assert.equal(u.groupOptionsOf({}), null);
  assert.deepEqual(u.groupOptionsOf([{ id: 1 }, { id: 0 }]), [{ id: 1 }]);
  // Hạng khách (SearchGuestClasses): không phải mảng ⇒ null («không tải được»), bỏ phần tử lạ, giữ cả hạng đã Ngừng sử dụng.
  assert.equal(u.guestClassOptionsOf(null), null);
  assert.equal(u.guestClassOptionsOf({ id: 1 }), null);
  assert.deepEqual(u.guestClassOptionsOf([{ id: 2, status: false }, null, { id: 0 }, 'x']), [{ id: 2, status: false }]);
  assert.deepEqual(u.createdPartnerOf({ id: 3, name: 'Tên', phone: '0' }), { id: 3, name: 'Tên' });
  for (const bad of [null, {}, { id: 3 }, { id: 0, name: 'x' }]) assert.equal(u.createdPartnerOf(bad), null);
});

/** Giàn của bộ nạp hạng khách: mỗi lời gọi mạng nằm trong `calls`, ca tự trả lời bằng `done`; `shown` là danh sách đang hiện. */
function guestClassHarness() {
  const h = { calls: [], shown: [], failed: false };
  h.loader = u.createGuestClassLoader(
    (hotelId, done) => h.calls.push({ hotelId, done }),
    (options, failed) => { h.shown = options; h.failed = failed; },
  );
  return h;
}

test('Hạng khách — bộ nạp: một lần mỗi khách sạn; phản hồi MUỘN bị bỏ kể cả cùng khoá null; lỗi ⇒ lượt sau nạp lại', () => {
  const h = guestClassHarness();
  h.loader.load(null);
  h.loader.load(null);
  assert.deepEqual(h.calls.map((c) => c.hotelId), [null]);
  // Khoá null trước và sau khi làm mới tài khoản: phản hồi của lượt CŨ về sau cùng không được đè danh sách mới.
  h.loader.reset();
  h.loader.load(null);
  h.calls[1].done([{ id: 2 }]);
  h.calls[0].done([{ id: 1 }]);
  assert.deepEqual(h.shown, [{ id: 2 }]);
  // Đổi khách sạn khi lượt trước còn bay.
  h.loader.load(5);
  assert.deepEqual(h.shown, [], 'đổi khách sạn ⇒ bỏ ngay danh sách cũ');
  h.loader.load(null);
  h.calls[3].done([{ id: 3 }]);
  h.calls[2].done([{ id: 50 }]);
  assert.deepEqual(h.shown, [{ id: 3 }]);
  // Bỏ mà không nạp lại (vd mất quyền): phản hồi đang bay không hiện.
  h.loader.load(6);
  h.loader.reset();
  h.calls[4].done([{ id: 60 }]);
  assert.deepEqual(h.shown, []);
  // Lỗi ⇒ cờ lỗi + nạp lại cùng khách sạn; lỗi MUỘN không xoá khoá của lượt mới.
  h.loader.load(7);
  h.calls[5].done(null);
  assert.equal(h.failed, true);
  h.loader.load(7);
  assert.equal(h.calls.length, 7);
  assert.equal(h.failed, false);
  h.loader.load(8);
  h.calls[6].done(null);
  assert.equal(h.failed, false);
  h.loader.load(8);
  assert.equal(h.calls.length, 8);
});

test('Hạng khách — đổi ngữ cảnh: `account` bỏ hạng đang lọc của khách sạn cũ và vô hiệu lượt bay; «Tải lại tất cả» nạp lại, giữ bộ lọc; đồng bộ ngầm không làm gì', () => {
  assert.equal(u.reloadsGuestClasses({ kind: 'account' }), true);
  assert.equal(u.reloadsGuestClasses({ kind: 'catalog', manual: true }), true);
  assert.equal(u.reloadsGuestClasses({ kind: 'catalog', manual: false }), false);
  assert.equal(u.reloadsGuestClasses({ kind: 'catalog', keys: ['units'] }), false);

  const account = guestClassHarness();
  account.loader.load(null);
  const params = { guestClassId: 12, hotelId: 2, fullName: 'a' };
  assert.equal(u.applyGuestClassContext({ kind: 'account' }, params, account.loader), true);
  assert.deepEqual(params, { hotelId: 2, fullName: 'a' });
  account.calls[0].done([{ id: 12 }]);
  assert.deepEqual(account.shown, [], 'phản hồi trước lúc làm mới tài khoản bị bỏ');
  account.loader.load(null);
  assert.equal(account.calls.length, 2);

  const manual = guestClassHarness();
  manual.loader.load(null);
  manual.calls[0].done([{ id: 1 }]);
  const kept = { guestClassId: 1 };
  assert.equal(u.applyGuestClassContext({ kind: 'catalog', manual: true }, kept, manual.loader), true);
  assert.deepEqual(kept, { guestClassId: 1 });
  manual.loader.load(null);
  assert.equal(manual.calls.length, 2);

  const silent = guestClassHarness();
  silent.loader.load(null);
  silent.calls[0].done([{ id: 1 }]);
  assert.equal(u.applyGuestClassContext({ kind: 'catalog' }, { guestClassId: 1 }, silent.loader), false);
  silent.loader.load(null);
  assert.equal(silent.calls.length, 1);
  assert.deepEqual(silent.shown, [{ id: 1 }]);
});

test('Thêm gửi khách sạn ĐANG THẤY (rỗng ⇒ khách sạn của vai trò); Sửa chỉ gửi khách sạn đang xem', () => {
  const hotelOf = (context) => u.buildWritePayload(RAW, context).hotelId;
  assert.equal(hotelOf({ isEdit: false, viewedHotelId: null, currentHotelId: 3 }), 3);
  assert.equal(hotelOf({ isEdit: false, viewedHotelId: 2, currentHotelId: 3 }), 2);
  assert.equal(hotelOf({ isEdit: false, viewedHotelId: null, currentHotelId: null }), null);
  assert.equal(hotelOf({ isEdit: false, viewedHotelId: null }), null);
  assert.equal(hotelOf({ isEdit: true, viewedHotelId: null, currentHotelId: 3, id: 5 }), null);
  assert.equal(hotelOf({ isEdit: true, viewedHotelId: 2, currentHotelId: 3, id: 5 }), 2);
});
