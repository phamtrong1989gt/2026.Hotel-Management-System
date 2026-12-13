// =============================================================================
// reservation-surcharge.test.mjs — R-06-05-31 / R-06-07-48 (dev 2026-12-13): phụ phí đến sớm / về muộn thu tại chỗ.
//   (1) HÀM THUẦN `surcharge/surcharge.util.ts`: đọc xem trước Folio → việc cần hiện; lệnh một dòng (trang 1); đọc kết quả lô.
//   (2) Nối dây ở mã / mẫu: Check-out gọi EAL_OUT và bỏ dòng cảnh báo trùng; Check-in chỉ hỏi phòng thuê ngày + có quyền; hộp nhỏ ghi EAL_IN.
//   Giới hạn nói thẳng: KHÔNG dựng component Angular, KHÔNG gọi API.
//   Chạy: `node --test scripts/tests/reservation-surcharge.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { loadTs, APP } from './_ts-loader.mjs';

const DIR = join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
let u;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'surcharge', 'surcharge.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const row = (over = {}) => ({ reservationRoomId: 7, selectable: true, total: 200000, chargedHours: 3, priceBasis: 'EAL', notice: null, rowCode: null, rowMessage: null, ...over });
const preview = (rows, over = {}) => ({ serviceId: 5, systemDate: '2026-12-13T00:00:00', notConfiguredMessage: null, rows, ...over });

test('Xem trước → khối: chưa gán dịch vụ / trong ân hạn ⇒ ẩn; đã ghi; thiếu giá; có số tiền (kèm vượt mốc)', () => {
  assert.equal(u.readSurcharge(null, 7).kind, 'none');
  assert.equal(u.readSurcharge(preview([], { serviceId: null, notConfiguredMessage: 'Chưa gán' }), 7).kind, 'none', 'chưa gán dịch vụ ⇒ ẩn (dev chốt)');
  assert.equal(u.readSurcharge(preview([]), 7).kind, 'none', 'trong ân hạn ⇒ máy chủ không liệt kê');
  assert.equal(u.readSurcharge(preview([row({ reservationRoomId: 8 })]), 7).kind, 'none', 'chỉ đọc dòng của ĐÚNG phòng');
  assert.equal(u.readSurcharge(preview([row({ rowCode: 'TRUNG', selectable: false })]), 7).kind, 'posted');
  assert.deepEqual(u.readSurcharge(preview([row({ rowCode: 'THIEU_MOC_GIO', rowMessage: 'Thiếu mốc', selectable: false, total: null })]), 7), { kind: 'noPrice', message: 'Thiếu mốc' });
  assert.equal(u.readSurcharge(preview([row({ rowCode: 'CHUA_CO_GIO_RA', selectable: false })]), 7).kind, 'none');
  assert.deepEqual(u.readSurcharge(preview([row({ notice: 'VUOT_MOC_CAO_NHAT' })]), 7), { kind: 'amount', line: { total: 200000, hours: 3, overMax: true, basis: 'EAL', systemDate: '2026-12-13T00:00:00' } });
});

test('Lệnh ghi: một dòng, trang 1, đúng số đang hiện; giờ trả chỉ đi cùng phụ phí về muộn', () => {
  const line = { total: 200000, hours: 3, overMax: false, basis: 'EAL', systemDate: '2026-12-13T00:00:00' };
  const out = u.surchargePayload('EAL_OUT', 3, 7, line, '2026-12-13T14:20', 'r-1');
  assert.deepEqual(out, { bindingCode: 'EAL_OUT', reservationId: 3, checkoutTime: '2026-12-13T14:20', page: 1, note: null,
    lines: [{ reservationRoomId: 7, expectedTotal: 200000, expectedPriceBasis: 'EAL' }], retryOfRequestId: null, expectedDate: '2026-12-13T00:00:00', requestId: 'r-1' });
  assert.equal(u.surchargePayload('EAL_IN', 3, 7, line, '2026-12-13T10:00', 'r-2').checkoutTime, null);
  assert.deepEqual(u.surchargeParams('EAL_IN', 3, 7), { bindingCode: 'EAL_IN', reservationId: 3, reservationRoomId: 7, checkoutTime: null, pageIndex: 1, pageSize: 10 });
});

test('Kết quả lô: đã ghi · số vừa đổi / người khác vừa ghi ⇒ đọc lại · còn lại là lỗi', () => {
  const lot = (result, resultCode = null) => ({ rows: [{ result, resultCode }] });
  assert.equal(u.surchargePostState(lot(1)), 'done');
  assert.equal(u.surchargePostState(lot(2, 'CAN_XAC_NHAN_LAI')), 'stale');
  assert.equal(u.surchargePostState(lot(2, 'TRUNG')), 'stale');
  assert.equal(u.surchargePostState(lot(3, 'THIEU_GIA')), 'failed');
  assert.equal(u.surchargePostState(null), 'failed');
});

test('Nối dây: Check-out hỏi EAL_OUT và bỏ cảnh báo trùng; Check-in chỉ hỏi phòng thuê ngày có quyền; hộp nhỏ ghi EAL_IN', () => {
  const out = raw('check-out', 'reservation-check-out-form.component.ts');
  const outHtml = raw('check-out', 'reservation-check-out-form.component.html');
  assert.match(out, /providers: \[ReservationService, FolioService\]/);
  assert.match(out, /surchargeParams\('EAL_OUT', p\.reservationId, p\.reservationRoomId, stamp\)/);
  assert.match(out, /w !== covered/);
  // thử màn thật 2026-12-13: phòng rời trước ngày trả đã có câu «không tính phụ phí» ⇒ cũng phải bỏ cảnh báo «chưa có phụ phí về muộn»
  assert.match(out, /const earlyLeave = this\.precheck\?\.rentalType === 0 && this\.beforeDeparture;/);
  assert.match(out, /&& !earlyLeave \? null : this\.precheck\?\.lateFeeWarning/);
  assert.match(outHtml, /<app-surcharge-block direction="out"/);
  assert.match(outHtml, /@for \(w of attention; track w\)/);
  const checkIn = raw('check-in', 'reservation-check-in-form.component.ts');
  assert.match(checkIn, /if \(this\.data\.room\.rentalType !== 0\) return false;\s*const key = roleKeyOf\(this\.roleContext, 'Folio', 'PostRoomCharge'\);/);
  assert.ok(checkIn.indexOf('await this.earlyFeeOffer()') > checkIn.indexOf('await sendWithIntent('), 'chỉ hỏi SAU khi Check-in thành công');
  assert.match(raw('surcharge', 'early-fee-dialog.component.ts'), /surchargePayload\('EAL_IN', d\.reservationId, d\.reservationRoomId, this\.line, null, ''\)/);
});

test('Chữ trên màn không lộ mã kỹ thuật (vi / en)', () => {
  for (const lang of ['vi', 'en']) {
    const j = JSON.parse(raw('i18n', `${lang}.json`)).reservation;
    const texts = [...Object.values(j.surcharge), ...Object.values(j.checkIn.vs), ...Object.values(j.checkOut.vs)];
    for (const text of texts) assert.doesNotMatch(text, /EAL_(IN|OUT)/, `${lang}: ${text}`);
  }
});
