// =============================================================================
// reservation-detail.test.mjs — canh HỘP CHI TIẾT ĐƠN thiết kế lại 2026-12-03 (ui-design-detail.md; dev chốt UI-06-01-10…15):
//   (1) HÀNH VI hàm thuần `reservation.detail.util.ts`: chọn ô / dòng / cột (ô khoá không chọn được, có lý do), «Áp cho n đêm», gõ lại đúng giá cũ ⇒ bỏ nháp, «Tra lại bảng giá»,
//       chênh lệch / tổng theo nháp, thân lệnh EditRoomPrices (nhóm theo phòng-đơn, expectedStatus / expectedUpdatedDate nguyên văn, giá tay ⇒ giá, bảng giá ⇒ null, bỏ đêm bị loại),
//       lý do bắt buộc ≤ 500, nút «Sửa giá» theo quyền / chỉ xem, MỘT nút chính theo trạng thái phòng-đơn, chip lọc, dòng thời gian;
//   (2) NỐI DÂY: thân lệnh / DTO FE ⇔ Command / DTO BE (lessons #13 #23), lệnh giá qua mutation pipe + RequestId một ý định (lessons #22), quyền EditRoomPrice, lỗi máy chủ đúng ô,
//       tab chỉ xem khi đổi khách sạn (A-146 — `frozen`), mảng truyền vào control lõi không dựng mới mỗi vòng kiểm (lessons #31), hộp fullscreen không footer, i18n vi / en.
//   Giới hạn nói thẳng: KHÔNG dựng component Angular (không TestBed) — phần (2) đọc chuỗi mã nguồn. Đột biến thử trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/reservation-detail.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const lower = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const props = (cs) => [...cs.matchAll(/public [\w<>?\[\], ]+ (\w+) \{ get; set; \}/g)].map((m) => lower(m[1])).sort();
const ifaceFields = (text, iface) => [...text.match(new RegExp(`interface ${iface} \\{([^}]*)\\}`))[1].matchAll(/(\w+)\??:/g)].map((m) => m[1]).sort();

let u;
const cleanups = [];
before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

/** Lưới mẫu: ngày HT 06/12. #1021 Đang ở (05/12 đã ghi tiền phòng + trước ngày HT; 06–08 sửa được); #1022 đã trả (FINAL); #1023 thuê giờ (HOURLY); #1024 Đã đặt 07–08. */
const grid = () => ({
  reservationId: 318, systemDate: '2026-12-06T00:00:00', nights: ['2026-12-05T00:00:00', '2026-12-06T00:00:00', '2026-12-07T00:00:00', '2026-12-08T00:00:00'],
  rows: [
    { reservationRoomId: 1021, roomCode: '301', roomTypeId: 5, status: 3, rentalType: 0, checkInTime: '2026-12-05T14:00:00', checkOutTime: '2026-12-09T12:00:00', isDefaultPrice: true, hasManualNights: false,
      updatedDate: '2026-12-03T10:01:02.1234567', rowLockReason: 'NONE', editable: true, rowTotal: 4950000, cells: [
        { date: '2026-12-05T00:00:00', price: 1350000, isManual: false, isPosted: true, lockReason: 'POSTED' },
        { date: '2026-12-06T00:00:00', price: 1200000, isManual: false, isPosted: false, lockReason: 'NONE' },
        { date: '2026-12-07T00:00:00', price: 1200000, isManual: false, isPosted: false, lockReason: 'NONE' },
        { date: '2026-12-08T00:00:00', price: 1200000, isManual: true, isPosted: false, lockReason: 'NONE' }] },
    { reservationRoomId: 1022, roomCode: '302', roomTypeId: 5, status: 4, rentalType: 0, checkInTime: '2026-12-05T14:00:00', checkOutTime: '2026-12-07T12:00:00', isDefaultPrice: true, hasManualNights: false,
      updatedDate: null, rowLockReason: 'FINAL', editable: false, rowTotal: 2100000, cells: [
        { date: '2026-12-05T00:00:00', price: 1050000, isManual: false, isPosted: true, lockReason: 'POSTED' },
        { date: '2026-12-06T00:00:00', price: 1050000, isManual: false, isPosted: false, lockReason: 'NONE' }] },
    { reservationRoomId: 1023, roomCode: '405', roomTypeId: 7, status: 1, rentalType: 1, checkInTime: '2026-12-06T09:00:00', checkOutTime: '2026-12-06T13:00:00', isDefaultPrice: true, hasManualNights: false,
      updatedDate: null, rowLockReason: 'HOURLY', editable: false, rowTotal: 0, cells: [] },
    { reservationRoomId: 1024, roomCode: null, roomTypeId: 9, status: 1, rentalType: 0, checkInTime: '2026-12-07T14:00:00', checkOutTime: '2026-12-09T12:00:00', isDefaultPrice: true, hasManualNights: false,
      updatedDate: '2026-12-02T08:00:00', rowLockReason: 'NONE', editable: true, rowTotal: 1900000, cells: [
        { date: '2026-12-07T00:00:00', price: 950000, isManual: false, isPosted: false, lockReason: 'NONE' },
        { date: '2026-12-08T00:00:00', price: 950000, isManual: false, isPosted: false, lockReason: 'NONE' }] },
  ],
  footerByDate: [], footerTotal: 8950000, total: 4, pageIndex: 1, pageSize: 50,
});

// ───────────── (1) HÀNH VI ─────────────

test('Chọn ô: ô sửa được chọn được (bấm thường = chỉ ô đó, Ctrl/Shift = thêm / bớt); ô KHOÁ không chọn được và trả đúng lý do của máy chủ', () => {
  const g = grid();
  let r = u.pickCell(g, new Set(), '1021|2026-12-06', false);
  assert.deepEqual([...r.picked], ['1021|2026-12-06']);
  r = u.pickCell(g, r.picked, '1024|2026-12-07', true);
  assert.deepEqual([...r.picked].sort(), ['1021|2026-12-06', '1024|2026-12-07']);
  r = u.pickCell(g, r.picked, '1021|2026-12-06', true);
  assert.deepEqual([...r.picked], ['1024|2026-12-07'], 'Ctrl + bấm lại = bỏ chọn');
  r = u.pickCell(g, r.picked, '1024|2026-12-08', false);
  assert.deepEqual([...r.picked], ['1024|2026-12-08'], 'bấm thường thay vùng chọn');
  for (const [key, code] of [['1021|2026-12-05', 'POSTED'], ['1022|2026-12-06', 'FINAL'], ['1023|2026-12-06', 'HOURLY'], ['1024|2026-12-05', 'NOT_IN_STAY']]) {
    const locked = u.pickCell(g, new Set(['1024|2026-12-08']), key, false);
    assert.deepEqual([...locked.picked], ['1024|2026-12-08'], `${key}: ô khoá không làm đổi vùng chọn`);
    assert.deepEqual(locked.skipped, [{ key, code }], `${key}: lý do ${code}`);
  }
});

test('Chọn cả dòng / cả cột: chỉ ô sửa được, ô khoá tự bỏ qua và được liệt kê; dòng thuê giờ báo HOURLY', () => {
  const g = grid();
  const row = u.pickRow(g, new Set(), 1021, false);
  assert.deepEqual([...row.picked].sort(), ['1021|2026-12-06', '1021|2026-12-07', '1021|2026-12-08']);
  assert.deepEqual(row.skipped, [{ key: '1021|2026-12-05', code: 'POSTED' }]);
  assert.equal(u.pickRow(g, new Set(), 1022, false).picked.size, 0, 'phòng-đơn trạng thái cuối: không ô nào');
  assert.equal(u.pickRow(g, new Set(), 1023, false).skipped[0].code, 'HOURLY');
  const col = u.pickColumn(g, new Set(['1024|2026-12-08']), '2026-12-07', true);
  assert.deepEqual([...col.picked].sort(), ['1021|2026-12-07', '1024|2026-12-07', '1024|2026-12-08'], 'cộng dồn với vùng cũ');
  const col6 = u.pickColumn(g, new Set(), '2026-12-06', false);
  assert.deepEqual([...col6.picked], ['1021|2026-12-06']);
  assert.deepEqual(col6.skipped, [{ key: '1022|2026-12-06', code: 'FINAL' }]);
});

test('Áp giá: «Áp cho n đêm» đặt giá TAY cho mọi ô đang chọn; giá sai / âm / lẻ ⇒ không đổi; gõ lại đúng giá cũ ⇒ bỏ nháp; ô KHOÁ không bao giờ nhận nháp', () => {
  const g = grid();
  const picked = new Set(['1021|2026-12-07', '1024|2026-12-07', '1021|2026-12-05']);
  let d = u.applyPrice(g, new Map(), picked, 1100000);
  assert.deepEqual([...d.entries()].sort(), [['1021|2026-12-07', { price: 1100000, manual: true }], ['1024|2026-12-07', { price: 1100000, manual: true }]]);
  for (const bad of [-1, 1.5, '900000', null, 10_000_000_000_000]) assert.equal(u.applyPrice(g, d, picked, bad).size, 2, `giá ${bad} bị bỏ qua`);
  d = u.setCellPrice(g, d, '1021|2026-12-07', 1200000);
  assert.ok(!d.has('1021|2026-12-07'), 'gõ lại đúng giá đã lưu ⇒ bỏ nháp');
  assert.equal(u.setCellPrice(g, d, '1021|2026-12-05', 1).has('1021|2026-12-05'), false, 'ô đã ghi tiền phòng không sửa được');
  assert.equal(u.setCellPrice(g, d, '1022|2026-12-06', 1).has('1022|2026-12-06'), false, 'phòng-đơn trạng thái cuối không sửa được');
  assert.equal(u.setCellPrice(g, d, '1023|2026-12-06', 1).size, d.size, 'thuê giờ không sửa được');
});

test('Tra lại bảng giá: nháp = giá máy chủ xem trước (nguồn bảng giá); đêm đã đúng bảng giá ⇒ bỏ nháp; đêm giá tay về đúng số vẫn là nháp (bỏ cờ giá tay)', () => {
  const g = grid();
  const payload = u.ratePreviewPayload(318, g, new Set(['1021|2026-12-07', '1021|2026-12-08', '1021|2026-12-05']));
  assert.deepEqual(payload.items, [{ reservationRoomId: 1021, expectedStatus: 3, expectedUpdatedDate: '2026-12-03T10:01:02.1234567', nights: [{ date: '2026-12-07', price: null }, { date: '2026-12-08', price: null }] }], 'xem trước tra bảng giá gửi null, bỏ đêm khoá');
  const d = u.applyRateChanges(g, new Map([['1021|2026-12-07', { price: 1, manual: true }]]), [
    { reservationRoomId: 1021, date: '2026-12-07T00:00:00', oldPrice: 1200000, newPrice: 1200000, oldIsManual: false, source: 'RATE' },
    { reservationRoomId: 1021, date: '2026-12-08T00:00:00', oldPrice: 1200000, newPrice: 1200000, oldIsManual: true, source: 'RATE' },
    { reservationRoomId: 1021, date: '2026-12-05T00:00:00', oldPrice: 1350000, newPrice: 1000000, oldIsManual: false, source: 'RATE' },
  ]);
  assert.deepEqual([...d.entries()], [['1021|2026-12-08', { price: 1200000, manual: false }]]);
});

test('Chênh lệch: thanh lưu = n đêm · m phòng · (mới − cũ) · tổng trang mới; hàng tổng theo đêm tính lại theo nháp', () => {
  const g = grid();
  const d = new Map([['1021|2026-12-07', { price: 1100000, manual: true }], ['1024|2026-12-07', { price: 900000, manual: true }], ['1024|2026-12-08', { price: 900000, manual: true }], ['1022|2026-12-06', { price: 1, manual: true }]]);
  const s = u.draftSummary(g, d);
  assert.deepEqual({ nights: s.nights, rooms: s.rooms, diff: s.diff }, { nights: 3, rooms: 2, diff: -100000 - 50000 - 50000 }, 'nháp ở ô khoá bị bỏ qua');
  const f = u.footerWith(g, d);
  assert.equal(f.byDay['2026-12-07'], 1100000 + 900000);
  assert.equal(f.byDay['2026-12-05'], 1350000 + 1050000);
  assert.equal(f.total, 4950000 - 100000 + 2100000 + 0 + 1900000 - 100000);
  assert.equal(s.newTotal, f.total);
  assert.equal(u.rowTotalWith(g.rows[2], d), 0, 'thuê giờ giữ tổng máy chủ');
});

test('Thân EditRoomPrices: một lệnh, nhóm theo phòng-đơn tăng dần, đêm tăng dần; expectedStatus / expectedUpdatedDate NGUYÊN VĂN; giá tay ⇒ giá, bảng giá ⇒ null; bỏ ô khoá + đêm máy chủ đã loại; lý do cắt khoảng trắng', () => {
  const g = grid();
  const d = new Map([['1024|2026-12-08', { price: 900000, manual: true }], ['1021|2026-12-08', { price: 1200000, manual: false }], ['1021|2026-12-06', { price: 1000000, manual: true }],
    ['1021|2026-12-05', { price: 1, manual: true }], ['1024|2026-12-07', { price: 900000, manual: true }]]);
  const p = u.buildPricesPayload(318, g, d, '  Thoả thuận đại lý  ', '2026-12-06T00:00:00', 'rid-1', new Set(['1024|2026-12-07']));
  assert.deepEqual(p, {
    reservationId: 318, reason: 'Thoả thuận đại lý', expectedDate: '2026-12-06', requestId: 'rid-1',
    items: [
      { reservationRoomId: 1021, expectedStatus: 3, expectedUpdatedDate: '2026-12-03T10:01:02.1234567', nights: [{ date: '2026-12-06', price: 1000000 }, { date: '2026-12-08', price: null }] },
      { reservationRoomId: 1024, expectedStatus: 1, expectedUpdatedDate: '2026-12-02T08:00:00', nights: [{ date: '2026-12-08', price: 900000 }] },
    ],
  });
  assert.equal(u.buildPricesPayload(318, g, new Map(), '', null, null).reason, null, 'lý do trống ⇒ null (máy chủ trả REASON_REQUIRED)');
});

test('Lý do bắt buộc ≤ 500; nút «Lưu giá» khoá theo thứ tự đổi khách sạn → đang gửi → không còn đêm → lý do', () => {
  assert.equal(u.priceReasonIssue('   '), 'required');
  assert.equal(u.priceReasonIssue('x'.repeat(501)), 'tooLong');
  assert.equal(u.priceReasonIssue('x'.repeat(500)), null);
  assert.equal(u.priceSaveBlock({ hotelChanged: false, busy: false, nights: 2, reason: '' }), 'required');
  assert.equal(u.priceSaveBlock({ hotelChanged: false, busy: false, nights: 2, reason: 'ok' }), null);
  assert.equal(u.priceSaveBlock({ hotelChanged: true, busy: false, nights: 2, reason: 'ok' }), 'hotelChanged');
  assert.equal(u.priceSaveBlock({ hotelChanged: false, busy: true, nights: 2, reason: 'ok' }), 'busy');
  assert.equal(u.priceSaveBlock({ hotelChanged: false, busy: false, nights: 0, reason: 'ok' }), 'noChange');
});

test('Nút «Sửa giá»: chỉ khi có quyền EditRoomPrice, đơn KHÔNG chỉ xem (gồm khách sạn đã đổi) và trang có ô sửa được; nháp còn hợp lệ được giữ sau nạp lại', () => {
  const g = grid();
  assert.equal(u.priceEditAllowed({ permitted: true, readOnly: false, grid: g }), true);
  assert.equal(u.priceEditAllowed({ permitted: false, readOnly: false, grid: g }), false);
  assert.equal(u.priceEditAllowed({ permitted: true, readOnly: true, grid: g }), false);
  const locked = grid();
  locked.rows = [locked.rows[1], locked.rows[2]];
  assert.equal(u.priceEditAllowed({ permitted: true, readOnly: false, grid: locked }), false, 'chỉ dòng khoá / thuê giờ ⇒ ẩn');
  const reloaded = grid();
  reloaded.rows[0].cells[2].lockReason = 'POSTED';
  const kept = u.pruneDrafts(reloaded, new Map([['1021|2026-12-07', { price: 1, manual: true }], ['1021|2026-12-08', { price: 2, manual: true }], ['9999|2026-12-08', { price: 3, manual: true }]]));
  assert.deepEqual([...kept.keys()], ['1021|2026-12-08'], 'đêm vừa ghi tiền phòng / phòng-đơn rời trang ⇒ bỏ nháp');
  assert.equal(u.editableKeys(g).length, 5);
});

test('MỘT nút chính theo trạng thái phòng-đơn + ≤ 2 nút phụ + menu ⋮ (Mở Folio cuối); thiếu quyền nút chính ⇒ nút phụ lên thay; không quyền ⇒ trống', () => {
  const all = () => true;
  assert.deepEqual(u.roomActionPlan({ status: 1, roomId: null }, all), { primary: 'assign', secondary: ['editRoom'], menu: ['roomType', 'cancel', 'noShow', 'folio'], disabled: {} });
  assert.deepEqual(u.roomActionPlan({ status: 1, roomId: 301 }, all), { primary: 'checkIn', secondary: ['reassign', 'editRoom'], menu: ['roomType', 'noShow', 'cancel', 'folio'], disabled: {} });
  assert.deepEqual(u.roomActionPlan({ status: 3, roomId: 301 }, all), { primary: 'checkOut', secondary: ['move', 'editRoom'], menu: ['roomType', 'undo', 'folio'], disabled: {} });
  for (const status of [0, 2, 4]) assert.deepEqual(u.roomActionPlan({ status, roomId: 301 }, all), { primary: 'undo', secondary: [], menu: ['folio'], disabled: {} });
  const noCheckOut = (op) => op !== 'checkOut' && op !== 'roomType';
  assert.deepEqual(u.roomActionPlan({ status: 3, roomId: 301 }, noCheckOut), { primary: 'move', secondary: ['editRoom'], menu: ['undo', 'folio'], disabled: {} });
  assert.deepEqual(u.roomActionPlan({ status: 4, roomId: 301 }, () => false), { primary: null, secondary: [], menu: [], disabled: {} }, 'đổi khách sạn / thiếu quyền ⇒ không nút');
});

test('Chip lọc / dải đầu / Thanh toán / Lịch sử: tham số chip đúng một status; Huỷ và Không đến không số; màu số dư; 4 thẻ luôn đủ (mặc định 0); hoàn tiền âm; loại lô từ action', () => {
  assert.deepEqual(u.roomChipParams('cancel'), { status: 2 });
  assert.deepEqual(u.roomChipParams('noShow'), { status: 0 });
  assert.deepEqual(u.roomChipParams('unassigned'), { unassigned: true });
  assert.deepEqual(u.roomChipParams('all'), {});
  const counts = { total: 4, booked: 2, checkin: 1, checkout: 1, unassigned: 1, noGuest: 2 };
  assert.equal(u.roomChipCount('booked', counts), 2);
  assert.equal(u.roomChipCount('cancel', counts), null, 'gộp chưa biết, chưa đếm riêng ⇒ dấu chờ');
  assert.equal(u.roomChipCount('cancel', { ...counts, cancelOrNoShow: 0 }), 0, 'vòng 7: gộp 0 ⇒ Huỷ = 0 chắc chắn (không «–»)');
  assert.equal(u.roomChipCount('noShow', { ...counts, cancelOrNoShow: 0 }), 0);
  assert.equal(u.roomChipCount('cancel', { ...counts, cancelOrNoShow: 3, cancel: 2, noShow: 1 }), 2, 'BE 2026-12-03: số RIÊNG của GetRoomCounts');
  assert.equal(u.roomChipCount('noShow', { ...counts, cancelOrNoShow: 3, cancel: 2, noShow: 1 }), 1);
  assert.equal(u.roomChipCount('noShow', { ...counts, cancelOrNoShow: 3, cancel: 3, noShow: 0 }), 0, 'số riêng 0 là 0 (không rơi về dấu chờ)');
  assert.equal(u.roomChipCount('noShow', { ...counts, cancelOrNoShow: 3 }), null, 'API cũ (chưa có số riêng) + gộp > 0 ⇒ dấu chờ');
  assert.equal(u.balanceTone(0), 'success');
  assert.equal(u.balanceTone(150000), 'error');
  assert.equal(u.balanceTone(-3750000), 'warn');
  assert.equal(u.balanceTone(null), null);
  assert.equal(u.batchOpOfAction('M06-BATCH_AUTO_ASSIGN'), 6);
  assert.equal(u.batchOpOfAction('M06-BATCH_IMPORT_GUESTS'), 7);
  assert.equal(u.batchOpOfAction('ChangeRoom'), null);
  const groups = u.groupHistoryByDay([{ key: 'a', at: '2026-12-06T09:12:00' }, { key: 'b', at: '2026-12-06T08:05:00' }, { key: 'c', at: '2026-12-05T15:05:00' }]);
  assert.deepEqual(groups.map((g) => [g.day, g.items.length]), [['2026-12-06', 2], ['2026-12-05', 1]]);
  assert.deepEqual(u.mergeHistory([{ key: 'a' }], [{ key: 'a' }, { key: 'b' }]).map((x) => x.key), ['a', 'b']);
  assert.equal(u.historyKindsParam('PRICE', ['LOG', 'PRICE']), 'PRICE');
  assert.equal(u.historyKindsParam('BATCH', ['LOG']), null, 'loại không được xem ⇒ mọi loại được xem');
});

// ───────────── (2) NỐI DÂY ─────────────

test('Hợp đồng: thân lệnh sửa giá FE PHỦ ĐÚNG EditRoomPrices{Command,Item,Night} BE; DTO đọc FE ⇔ DTO BE (lưới · kết quả · tiền · thanh toán · lịch sử)', () => {
  const model = raw(DIR, 'reservation.detail.model.ts');
  for (const [iface, cs] of [['EditRoomPricesPayload', 'EditRoomPricesCommand'], ['EditRoomPricesItem', 'EditRoomPricesItem'], ['EditRoomPricesNight', 'EditRoomPricesNight']]) {
    assert.deepEqual(ifaceFields(model, iface), props(raw(BE, 'Application', 'Command', `${cs}.cs`)), `${iface} ⇔ ${cs}`);
  }
  for (const name of ['ReservationPriceGridDTO', 'ReservationPriceGridRowDTO', 'ReservationPriceGridCellDTO', 'ReservationPriceGridDayTotalDTO', 'ReservationRoomPricesResultDTO', 'ReservationRoomPriceChangeDTO',
    'ReservationRoomPriceExcludedDTO', 'ReservationMoneySummaryDTO', 'ReservationTransactionDTO', 'ReservationFolioDTO', 'ReservationTransactionListDTO', 'ReservationHistoryChangeDTO', 'ReservationHistoryItemDTO', 'ReservationHistoryPageDTO']) {
    assert.deepEqual(ifaceFields(model, name), props(raw(BE, 'Application', 'DTO', `${name}.cs`)), `${name} ⇔ DTO BE`);
  }
  const ctl = raw(BE, 'Controllers', 'ReservationController.cs');
  for (const action of ['PreviewRoomPrices', 'EditRoomPrices']) assert.match(ctl, new RegExp(`\\[AuthorizePermission\\("EditRoomPrice"\\)\\]\\s*\\[HttpPost\\("${action}"\\)\\]`), `${action} theo quyền EditRoomPrice`);
  const svc = code(raw(DIR, 'reservation.service.ts'));
  for (const post of ['PreviewRoomPrices', 'EditRoomPrices']) {
    const at = svc.indexOf(`'/${post}'`);
    assert.ok(at > 0 && svc.lastIndexOf('applyMutationPipe', at) > svc.lastIndexOf('applyDefaultPipe', at), `${post} qua applyMutationPipe (không retry)`);
  }
  for (const path of ['/GetPriceGrid', '/GetTransactions/', '/GetHistory', '/GetMoneySummary/']) assert.ok(svc.includes(path), `service gọi ${path}`);
  assert.match(code(raw(DIR, 'reservation.model.ts')), /'EditRoomPrice',/, 'EditRoomPrice ở RESERVATION_ROLE_ACTIONS (fail-closed khi chưa seed)');
});

test('Hộp «Lưu giá theo đêm»: kế thừa ReservationWriteBase, MỘT ý định theo đơn, gửi qua this.write; xem trước ở máy chủ khi mở; NIGHT_LOCKED / THIEU_GIA ⇒ hiện lại, không gửi lại đêm đó; lỗi gắn ô ⇒ đúng ô; nút khoá theo hotelChanged + lý do', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-price-save.component.ts'));
  const html = code(raw(DIR, 'detail', 'reservation-price-save.component.html'));
  assert.match(ts, /extends ReservationWriteBase/);
  assert.match(ts, /this\.intent = this\.newIntent\(`room-prices:\$\{data\.reservationId\}`\);/, 'RequestId sinh khi mở hộp, giữ khi bấm lại (một ý định / đơn)');
  assert.match(ts, /reason: \['', \[Validators\.required, Validators\.maxLength\(PRICE_REASON_MAX\)\]\]/, 'lý do bắt buộc ≤ 500 (lỗi đỏ trên ô)');
  assert.match(ts, /this\.write<ReservationRoomPricesResultDTO>\(this\.intent, draft, \(requestId\) => this\.service\.editRoomPrices\(\{ \.\.\.draft, requestId \}\)/);
  assert.match(ts, /if \(this\.block !== null\) \{ this\.form\.markAllAsTouched\(\); return; \}/, 'không gửi khi còn lý do khoá');
  assert.match(ts, /if \(code === 'NIGHT_LOCKED' \|\| code === 'THIEU_GIA'\) \{\s*this\.absorbExcluded\(sent\.saved\);/);
  assert.match(ts, /buildPricesPayload\(this\.data\.reservationId, this\.data\.grid, this\.data\.drafts, this\.form\.get\('reason'\)\?\.value, this\.data\.expectedDate, requestId, this\.excludedKeys\)/, 'thân gửi bỏ đêm máy chủ đã loại');
  assert.match(ts, /if \(field && placeServerFieldError\(this\.form, field, this\.lastOutcome\?\.message\)\)/, 'lỗi máy chủ gắn ô ⇒ dưới đúng ô');
  assert.match(ts, /if \(sent\.kind === 'state' \|\| sent\.kind === 'day'\) \{\s*this\.dialogRef\?\.close\(\{ kind: 'stale'/, 'ERR-STATE / ERR-DAY ⇒ đóng để nạp lại lưới (RequestId mới do intent)');
  assert.match(ts, /this\.service\.previewRoomPrices\(this\.payload\(null\)\)/, 'xem trước không mang RequestId');
  assert.match(html, /<g-button shape="pill" raised icon="save" \[disabled\]="hotelChanged \|\| block !== null" \(click\)="save\(\)">/);
  const base = code(raw(DIR, 'reservation.write-base.ts'));
  assert.match(base, /this\.lastOutcome = sent\.outcome;\s*const kind = outcomeKind\(/, 'write giữ kết cục (mã / ô) cho hộp đặt lỗi đúng ô');
});

test('Hộp đơn: Sửa giá theo quyền EditRoomPrice + không chỉ xem; ô nhập trong lưới là FormControl (không [ngModel]); Lưu khoá khi khách sạn đổi / ô sai; rời khi còn nháp ⇒ hỏi (canClose + disableClose)', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  assert.match(code(raw(DIR, 'detail', 'reservation-price-edit.ts')), /get priceEditPermitted\(\): boolean \{ return this\.hasRole\(this\.data\.roleKey\.EditRoomPrice\); \}/);
  assert.match(code(raw(DIR, 'detail', 'reservation-price-edit.ts')), /get priceEditVisible\(\): boolean \{ return !this\.editing && this\.nightsToggle\.all && priceEditAllowed\(\{ permitted: this\.priceEditPermitted, readOnly: this\.readOnly, grid: this\.grid \}\); \}/);
  assert.match(ts, /get readOnly\(\): boolean \{ return this\.hotelChanged \|\| \(this\.reservation\?\.readOnly \?\? true\); \}/, 'đổi khách sạn ⇒ chỉ xem');
  assert.match(html, /@if \(priceEditVisible\) \{ <g-button [^>]*\(click\)="startEdit\(\)">/);
  assert.match(html, /<ct-money class="input-sm mb-0" \[options\]="priceOptions\[c\.key\]"/);
  assert.ok(!/<ct-money[^>]*ngModel/.test(html), 'không ct-money gắn [ngModel] (validator tiền của lõi mất — lessons #18)');
  assert.match(code(raw(DIR, 'detail', 'reservation-price-edit.ts')), /get saveOpenBlocked\(\): boolean \{ return this\.hotelChanged \|\| this\.summary\.nights === 0 \|\| this\.badCells\.size > 0; \}/);
  assert.match(html, /\[disabled\]="saveOpenBlocked" \(click\)="openSave\(\)"/);
  assert.match(html, /<g-dialog-header [^>]*\[canClose\]="canCloseDialog"/, 'UL26: × hỏi qua [canClose]');
  assert.match(code(raw(DIR, 'detail', 'reservation-price-edit.ts')), /readonly canCloseDialog = async \(\): Promise<boolean> => \(this\.editing && this\.drafts\.size > 0 \? this\.confirmDropDrafts\(\) : true\);/);
  assert.match(code(raw(DIR, 'detail', 'reservation-price-edit.ts')), /this\.dialogRef\.disableClose = this\.editing && this\.drafts\.size > 0;/, 'Esc / bấm nền không đóng khi còn nháp');
  assert.match(ts, /goRooms\(page: number\): void \{\s*if \(this\.hotelChanged \|\| this\.editing/, 'phân trang khoá khi đang sửa giá (nháp chỉ trong trang)');
  assert.match(code(raw(DIR, 'detail', 'reservation-price-edit.ts')), /if \(result\?\.kind === 'saved'\) \{\s*this\.exitEdit\(\);\s*this\.changed\(\);/, 'lưu xong ⇒ thoát chế độ + nạp lại lưới / dải đầu / Lịch sử');
  assert.match(code(raw(DIR, 'detail', 'reservation-price-edit.ts')), /this\.service\.previewRoomPrices\(ratePreviewPayload\(this\.data\.id, this\.grid, this\.picked\)\)/, '«Tra lại bảng giá» lấy giá của máy chủ');
});

test('Đổi khách sạn khi hộp mở (A-146): tab Giao dịch / Lịch sử CHỈ XEM (frozen — không nạp lại); bảng điều khiển ẩn MỌI nút ghi kể cả Hoàn tác; nút ghi đầu hộp ẩn', () => {
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(html, /<app-reservation-transactions-tab [^>]*\[frozen\]="hotelChanged"/);
  assert.match(html, /<app-reservation-history-tab [^>]*\[frozen\]="hotelChanged"/);
  for (const f of ['reservation-transactions-tab.component.ts', 'reservation-history-tab.component.ts']) {
    const tab = code(raw(DIR, 'detail', f));
    assert.match(tab, /load\([^)]*\): void \{\s*if \(this\.frozen\) return;/, `${f}: không nạp khi khách sạn đã đổi`);
    assert.match(tab, /if \(this\.frozen \|\| mustStop\(this\.destroyed, turn, this\.roleContext\.currentDepartment, false\)\) return;/, `${f}: bỏ phản hồi về sau khi đổi khách sạn`);
  }
  assert.match(html, /@if \(hotelChanged\) \{\s*<div class="g-note" role="status"><mat-icon>lock<\/mat-icon><span class="g-note__body">\{\{ 'reservation\.panel\.readOnlyHotel' \| translate \}\}<\/span><\/div>\s*\} @else \{\s*@let plan = roomPlan;/, 'đổi khách sạn ⇒ không vẽ thanh thao tác phòng');
  assert.match(ts, /undoAllowed\(room: ReservationRoomDTO\): boolean \{\s*if \(this\.hotelChanged\) return false;/);
  assert.match(ts, /protected override onContextChanged\(change: ContextChange\): void \{\s*if \(dialogContextReaction\(change, this\.openedDepartment, this\.roleContext\.currentDepartment\) !== 'lock'\) return;\s*this\.hotelChanged = true;/);
  for (const getter of ['editAllowed', 'addRoomAllowed', 'partnerAllowed']) assert.match(ts, new RegExp(`get ${getter}\\(\\): boolean \\{ return canEditReservation\\(this\\.readOnly\\)`), `${getter} theo readOnly (gồm hotelChanged)`);
  assert.match(html, /@if \(hotelChanged\) \{ <span class="g-text--error" role="alert">\{\{ 'reservation\.price\.hotelChanged' \| translate \}\}<\/span> \}/, 'đang sửa giá: giữ nháp, câu «không lưu được»');
});

test('Bố cục theo thiết kế: fullscreen KHÔNG footer, 4 tab đúng thứ tự (UI-06-01-11), lưới g-simple-table cột đầu dính + hàng tổng, bảng điều khiển 340 px, chỉ lớp / control lõi; mảng vào control lõi không dựng mới mỗi vòng (lessons #31)', () => {
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.ok(!/<mat-dialog-actions|<g-dialog-footer/.test(html), 'UL10: hộp toàn màn hình không footer');
  assert.match(code(raw(DIR, 'reservation.component.ts')), /this\.dialog\.open\(ReservationDetailComponent, \{[\s\S]*?panelClass: \['dialog-fullscreen'\]/);
  assert.deepEqual([...html.matchAll(/<ng-template gTab="(\w+)">/g)].map((m) => m[1]), ['rooms', 'transactions', 'info', 'history']);
  assert.match(html, /<g-tabs variant="folder" styleClass="pms-tabs-joined" lazy preserveContent/, 'vòng 5: tab kiểu folder (dev chốt) · #121: tab liền khung nội dung');
  // v2 V2-8 (decisions #108): khối dính trái 5 cột (#111: 6 — + Số dư Folio; #113: lại 5) · nhóm dính phải 4 cột Tổng → Tiền DV → Đã TT → Số dư Folio (#113) · tiêu đề / hàng tổng dính = thuộc tính LÕI (trước: CSS ::ng-deep nth-child tự quản)
  assert.match(html, /<g-simple-table #rvGrid class="pms-table-m3 pms-table-bordered" \[columns\]="gridColumns" \[rows\]="gridRows"[^>]*dense fixed \[framed\]="false" rowClickable[^>]*\s+\[stickyStart\]="\(editing \? 5 : 6\) - \(groupedByType \? 1 : 0\)" \[stickyEnd\]="gridStickyEnd" stickyHeader stickyFooter \[cellSpan\]="cellSpanOf"\s+\[\(findValue\)\]="gridFind" \(findChange\)="onFind\(\$event\)" findDebounce="400" emptyText="reservation\.grid\.noMatch"\s+\[footer\]="gridFooter"/, 'V2-8 / #113 / #114: khối dính (dính phải theo khung) / tiêu đề / hàng lọc trong cột / hàng tổng của lõi');
  assert.match(html, /<div class="g-sidebar rv-split">/);
});

test('Vòng 2 (dev xem màn thật «vỡ nhiều»): A đầu hộp chỉ nút phụ · ⋮ · Sửa đơn · C tab không huy hiệu · E cột đêm cố định · F chú giải + phân trang một hàng · G Lưu trú nhãn / giá trị, một câu khi chưa có khách', () => {
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.ok(!html.includes('[actions]="headerActions"'), 'A: không đưa cả 10 action cho lõi trải ngang (lõi coi action không khai out là NÚT)');
  assert.match(html, /<span class="g-cluster rv-head-actions" header-actions>[\s\S]*@if \(a\.out && !a\.primary && a\.show !== false\)[\s\S]*\[matMenuTriggerFor\]="rvHeaderMenu"[\s\S]*@if \(a\.out === false && a\.show !== false\)[\s\S]*@if \(a\.primary && a\.show !== false\)/, 'A: thứ tự nút phụ · ⋮ · nút chính');
  // dev 2026-12-04 (decisions #100): «Đổi nhóm» (groups) GỘP vào «Đổi đối tác» (handshake) — không còn mục riêng
  for (const icon of ['handshake', 'library_add', 'auto_awesome', 'group_add', 'download', 'refresh']) assert.ok(ts.includes(`{ icon: '${icon}', out: false,`), `A: ${icon} vào menu ⋮`);
  assert.ok(!ts.includes(`{ icon: 'groups', out: false,`), 'A: không còn mục «Đổi nhóm» riêng (decisions #100)');
  for (const icon of ['receipt_long', 'add', 'edit_note']) assert.match(ts, new RegExp(`\\{ icon: '${icon}', label: [^}]*out: true`), `A: ${icon} là nút`);
  assert.ok(!/badge: total/.test(ts), 'C: không huy hiệu số trên tab');
  // E / vòng 3 mục 1–2: mọi cột có độ rộng cố định (Phòng-đơn 280 · đêm 110 · Tổng 130), bảng rộng ĐÚNG tổng cột (không giãn, không để Phòng-đơn = 0 rồi đè cột đêm), không hàng nhóm tháng trống
  assert.match(ts, /\{ key: 'room', label: 'reservation\.grid\.colRoom', width: grouped \? [\s\S]*? : `\$\{GRID_LEFT_COLS\[1\]\.width\}px`, find: single \? undefined : \{ \.\.\.findText\(\{ placeholder: 'reservation\.grid\.findRoom', maxLength: RESERVATION_KEYWORD_MAX \}\), param: 'roomCode' \} \}/, 'E / vòng 6: cột Phòng cố định (khối dính trái từ GRID_LEFT_COLS); #114 ô lọc cột');
  assert.match(ts, /width: `\$\{this\.nightWidth\}px`,\s*\.\.\.\(n\.today \? \{ headerClass: 'g-simple-table__tone--muted', headerTooltip: 'reservation\.grid\.todayTip' \} : \{\}\),\s*value:/, 'E: cột đêm 110 px, KHÔNG group (bỏ hàng tháng trống)');
  assert.ok(!/group: \{ key: 'reservation\.grid\.group'/.test(ts), 'vòng 3 mục 2: không hàng nhóm tháng');
  // v2 V2-7: bảng không còn tự ép bề rộng (--rv-grid-w / leftVars) — «Loại phòng» nhận phần dư qua --rv-type-w (màn đo), Tổng 130 px
  assert.ok(!/gridWidthPx|leftVars|--rv-grid-w/.test(ts + html), 'V2-7 / V2-8: bỏ bề rộng bảng + vị trí dính tự tính');
  assert.match(html, /<div class="g-table-wrap rv-grid"[^>]*>/, 'V2-5: khung bảng con .g-table-wrap của lõi (#113: + aria-busy khi nạp lại)');
  assert.match(html, /<g-table-footer class="rv-footer"[^>]*>\s*<span footer-idle class="rv-legend"[\s\S]*?<mat-paginator footer-paginator/, 'F: chú giải trái (khe footer-idle) + phân trang lõi phải cùng hàng');
  // v2 V2-10: Lưu trú = ct-info inline 3 dòng; «Mở Folio» = giá trị bấm được của dòng Folio (ct-info click — chevron lõi), MỘT điểm nối openFolio()
  assert.match(html, /<div class="rv-time">\s*@for \(x of stayInfo\.slice\(0, 2\); track \$index\)/, 'G / #144: Nhận → Trả một hàng');
  assert.match(html, /\{\{ stayInfo\[2\]\.value \}\}[\s\S]*?\{\{ stayInfo\[3\]\.label \}\} <strong class="g-num" \[ngClass\]="stayInfo\[3\]\.valueClass">\{\{ panelFolioText \}\}<\/strong>/, 'G: dòng người + dòng Folio phòng');
  assert.match(html, /@if \(folioAllowed\) \{ <g-button class="pms-title-action" type="text" size="sm" icon="open_in_new" \(click\)="openFolio\(\)">\{\{ 'reservation\.panel\.openFolioShort' \| translate \}\}<\/g-button> \}/, 'G: «Mở Folio» cùng hàng Folio phòng, theo quyền');
  assert.match(ts, /if \(this\.folioAllowed\) \{\s*folio\.value = t\('reservation\.panel\.folioOpen', \{ v: this\.folioWords\(balance\) \}\);\s*folio\.click = \(\) => this\.openFolio\(\);\s*\}/, 'G: Mở Folio cùng hàng Folio phòng (theo quyền)');
  assert.match(html, /<div class="rv-guests-head">\s*<h4[^>]*>[\s\S]*?reservation\.panel\.guests[\s\S]*?<span class="rv-guests-acts">[\s\S]*?guestDialog\('pick'\)[\s\S]*?guestDialog\('new'\)/, 'G: tiêu đề Khách + hai nút MỘT hàng');
  assert.ok(!/g-note--warn/.test(html.slice(html.indexOf('rv-guests-head'))), 'G: khu Khách không box cam');
  assert.ok(!/ordererEmail \|\| '—'/.test(html), 'B: email trống không hiện «· —»');
  // I. MỘT lớp khoảng cách theo khuôn lõi: mat-dialog-content giữ padding / nền của dialog-fullscreen; dải đầu và bảng điều khiển là g-card; KHÔNG khung bọc cả cụm tab;
  //    style riêng nằm trong component (không ở styles.scss toàn cục), không đặt padding 0 cho nội dung hộp.
  assert.match(html, /<mat-dialog-content class="rv-content">\s*<div class="g-stack g-stack--lg rv-fill">/, 'vòng 5–6: thân hộp là cột flex; MỘT khoảng chuẩn (g-stack--lg) giữa dải đầu và tab');
  assert.match(html, /<div class="g-card g-card--band rv-band" summary-band /, 'V2-1: dải đầu ở khe [summary-band] của g-dialog-header, lớp lõi g-card--band');
  assert.ok(html.indexOf('summary-band') < html.indexOf('</g-dialog-header>'), 'V2-1: dải nằm TRONG đầu hộp');
  assert.match(html, /<aside class="g-card rv-panel pms-card-raised"/, '#121: thẻ nổi như bản mẫu đã duyệt');
  assert.ok(!/\brv-(tabs|pane|body)\b/.test(html), 'không lớp bọc / padding tự chế');
  assert.ok(!/rv-content[^}]*padding/.test((readFileSync(join(DIR, 'detail', 'reservation-detail.component.ts'), 'utf8').match(/styles: \[`([\s\S]*?)`\]/) ?? [])[1] ?? ''), 'rv-content (vòng 5: cột flex) KHÔNG đổi padding khuôn hộp');
  const tsRaw = readFileSync(join(DIR, 'detail', 'reservation-detail.component.ts'), 'utf8');
  const css = (tsRaw.match(/styles: \[`([\s\S]*?)`\]/) ?? [])[1] ?? '';
  for (const rule of ['.g-sidebar.rv-split { grid-template-columns: minmax(0, 1fr) 340px;',
    '.rv-band { display: flex; flex-flow: row wrap;',   // v3.12: ba khối co theo nội dung (thay 8 ô bằng nhau của #111)
    '.rv-band__cell { display: flex; flex-direction: column;', '.rv-grid > g-list-toolbar { flex: 0 0 auto; }']) assert.ok(css.includes(rule), `style component có ${rule}`);
  assert.ok(!/\.rv-top|\.rv-band__fig|\.rv-band__money/.test(css), 'v2: bỏ hàng công cụ tự dựng + ô tiền gộp');
  assert.ok(!/!important|padding:\s*0\s*;\s*max-height/.test(css), 'không !important, không bỏ padding khuôn hộp');
  assert.ok(!/\.rv-/.test(readFileSync(join(ROOT, 'src', 'styles.scss'), 'utf8')), 'styles.scss toàn cục không chứa lớp của màn');
  assert.match(html, /@for \(n of shownCols; track n\.key\) \{\s*<ng-template \[gSimpleCell\]="n\.key"/, 'ô đêm vẽ bằng gSimpleCell theo cột sinh lúc chạy');
  assert.ok(!/\[roleCheck\]="hasRole\.bind\(this\)"/.test(html), 'đầu hộp lọc bằng show (không hàm bind mới mỗi vòng)');
  for (const binding of ['[roomOptions]="historyRoomOptions"', '[chips]="roomToolbar.chips ? shownRoomChips : []"', 'stayInfo.slice(0, 2)', '[options]="box.options"', '@for (column of infoBoxes; track $index)', '@for (a of headerActions; track a.icon)']) assert.ok(html.includes(binding), `${binding} là trường / bộ nhớ đệm`);
  assert.match(ts, /this\.shownRoomChips = visibleChips\(this\.roomChips, this\.isRoomChipActive\);/, 'chip đang vẽ dựng khi đổi số / đổi chip (không lọc trong getter)');
  assert.match(ts, /if \(this\.headerCache\?\.key === key\) return this\.headerCache\.actions;/, 'headerActions giữ mảng khi không đổi');
  assert.match(ts, /if \(this\.planCache\?\.key === key\) return this\.planCache\.plan;/, 'roomPlan giữ đối tượng khi không đổi');
  assert.ok(!/get (stayInfo|historyRooms|footerLabel)\(\)(?![^\n]*return this\.host\.)/.test(ts + code(raw(DIR, 'detail', 'reservation-price-save.component.ts')) + code(raw(DIR, 'detail', 'reservation-transactions-tab.component.ts'))),
    'không getter trả mảng / đối tượng mới cho [input] của control lõi');
  for (const f of ['reservation-detail.component.html', 'reservation-transactions-tab.component.html', 'reservation-history-tab.component.html', 'reservation-price-save.component.html']) {
    const h = code(raw(DIR, 'detail', f));
    for (const m of h.matchAll(/<span class="g-status[^"]*"[^>]*>([\s\S]*?)<\/span>/g)) assert.match(m[1], /<mat-icon/, `${f}: UL25 pill trạng thái có icon`);
    assert.ok(!/style="/.test(h), `${f}: không style nội tuyến`);
  }
});

test('i18n: mọi khoá hộp chi tiết (kể cả khoá ghép động) có ở CẢ vi + en', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  const get = (o, k) => k.split('.').reduce((a, p) => (a && typeof a === 'object' ? a[p] : undefined), o);
  const keys = new Set();
  for (const f of ['reservation-detail.component.html', 'reservation-detail.component.ts', 'reservation-transactions-tab.component.html', 'reservation-transactions-tab.component.ts',
    'reservation-history-tab.component.html', 'reservation-history-tab.component.ts', 'reservation-price-save.component.html', 'reservation-price-save.component.ts']) {
    for (const m of raw(DIR, 'detail', f).matchAll(/["'](reservation\.[\w.-]+)["']/g)) if (!m[1].endsWith('.')) keys.add(m[1]);
  }
  for (const k of ['all', 'booked', 'checkin', 'checkout', 'cancel', 'noShow', 'unassigned', 'noGuest']) keys.add(`reservation.chip.${k}`);
  for (let d = 0; d < 7; d++) keys.add(`reservation.grid.dow.${d}`);
  for (const k of ['NONE', 'POSTED', 'PAST', 'FINAL', 'HOURLY', 'NOT_IN_STAY']) keys.add(`reservation.price.lock.${k}`);
  for (const k of ['success', 'error', 'warn']) keys.add(`reservation.band.balance.${k}`);
  for (const k of ['UndoCheckIn', 'UndoCheckOut', 'UndoCancel']) keys.add(`reservation.panel.undo.${k}`);
  for (let k = 1; k < 4; k++) keys.add(`reservation.tx.kind.${k}`);
  for (const k of ['LOG', 'MONEY', 'PRICE', 'MOVE', 'BATCH']) keys.add(`reservation.history.kind.${k}`);
  assert.ok(keys.size > 200, `đủ khoá để kiểm (${keys.size})`);
  for (const k of keys) {
    assert.equal(typeof get(vi, k), 'string', `vi thiếu ${k}`);
    assert.equal(typeof get(en, k), 'string', `en thiếu ${k}`);
  }
});

test('Vòng 3 (ảnh 25.png): cột dính nền đặc + trên ô cuộn + bóng khi đã cuộn, bảng rộng đúng tổng cột; tự cuộn tới HÔM NAY; «Tầng» không lặp; Khách một hàng; cảnh báo một dòng tông warn; dòng 2 Đối tác không trống', () => {
  // hàm thuần: bề rộng bảng = tổng cột cố định (30 đêm cuộn ngang, 1 đêm không giãn), vị trí cuộn tới hôm nay (chừa một đêm trước)
  assert.equal(u.gridWidth(30), u.GRID_ROOM_WIDTH + 116 + 30 * 110 + u.GRID_END_WIDTH, 'bề rộng bảng = khối dính trái + «Nhận / Trả» (#121) + đêm + nhóm dính phải (#113: Tổng · Tiền DV · Đã TT · Số dư Folio)');
  assert.equal(u.gridWidth(1), u.GRID_ROOM_WIDTH + 116 + 110 + u.GRID_END_WIDTH);
  assert.equal(u.gridWidth(0), u.GRID_ROOM_WIDTH + 116 + u.GRID_END_WIDTH);
  assert.equal(u.todayScrollLeft(-1), 0, 'không có hôm nay trong trang ⇒ đầu lưới');
  assert.equal(u.todayScrollLeft(0), 0);
  assert.equal(u.todayScrollLeft(1), 0, '#149: «Nhận / Trả» dính cùng khối trái ⇒ đêm trước hôm nay đã đứng ngay sau khối, không cần cuộn');
  assert.equal(u.todayScrollLeft(10), 9 * 110, 'hôm nay là cột 11 ⇒ cuộn 9 cột đêm, đêm trước hôm nay vẫn thấy');
  assert.equal(u.floorLabel('Tầng 2', 'Tầng'), 'Tầng 2', 'không «Tầng Tầng 2»');
  assert.equal(u.floorLabel('tầng trệt', 'Tầng'), 'tầng trệt');
  assert.equal(u.floorLabel('2', 'Tầng'), 'Tầng 2');
  assert.equal(u.floorLabel('  ', 'Tầng'), '');
  assert.equal(u.floorLabel(null, 'Floor'), '');
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const css = (readFileSync(join(DIR, 'detail', 'reservation-detail.component.ts'), 'utf8').match(/styles: \[`([\s\S]*?)`\]/) ?? [])[1] ?? '';
  // v2 V2-8 (decisions #108): cột dính nền đặc / trên ô cuộn / bóng mép / dòng chọn tô cả khối = PHẦN CỦA LÕI ([stickyStart] [stickyEnd] stickyHeader stickyFooter) — màn KHÔNG còn ::ng-deep vào bảng
  assert.ok(!/::ng-deep \.g-table|nth-child|rv-grid--scrolled|rv-grid--more|--rv-l\d/.test(css), 'V2-8: hết CSS dính tự quản');
  assert.equal((css.match(/::ng-deep/g) ?? []).length, 3, 'chỉ còn 3 dòng ::ng-deep cũ cho thân tab giãn tới đáy (không thêm mới)');
  assert.match(css, /scrollbar-color: var\(--g-color-outline-variant\) var\(--g-color-surface-container-low\);/, 'rãnh thanh cuộn cùng nền hàng tổng (DT-D2 — scrollbar-color di truyền)');
  assert.match(ts, /if \(this\.gridFrame\) this\.gridFrame\.style\.scrollbarWidth = 'thin';/, 'thanh cuộn mảnh (scrollbar-width KHÔNG di truyền ⇒ đặt lên khung của lõi)');
  assert.ok(!/\[scope='colgroup'\]/.test(css), 'không còn luật cho hàng nhóm tháng');
  const core = readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'simple-table', 'g-simple-table.component.scss'), 'utf8');
  assert.match(core, /\.g-simple-table__row-tone > \.g-simple-table__sticky:not\(\.g-simple-table__tone\) \{ background: inherit; \}/, 'lõi: dòng đang chọn tô cả cột dính');
  assert.match(core, /\.g-simple-table--shadow-start > \.g-table-lite/, 'lõi: bóng mép khối dính khi có nội dung cuộn dưới');
  // tự cuộn tới hôm nay mỗi lần nạp trang lưới (DT-14) — khung = .g-simple-table__scroll của lõi; khối dính = 5 cột với «Loại phòng» đang rộng typePx; gỡ khi đóng
  assert.match(ts, /this\.gridFrame = this\.gridHost\.querySelector<HTMLElement>\('\.g-simple-table__scroll'\);/);
  assert.match(ts, /const block = GRID_ROOM_WIDTH - GRID_LEFT_COLS\[3\]\.width \+ this\.typePx;\s*frame\.scrollLeft = todayScrollLeft\(this\.shownCols\.findIndex\(\(n\) => n\.day === sys\), this.shownCols.length, frame.clientWidth, block, stickyEndWidth\(this\.gridStickyEnd\), this\.timesWidth\);/, '#114: nhóm dính phải ĐANG áp');
  // #109 mục 6: CHỈ mở hộp / đổi trang / đổi lọc mới cuộn; nạp lại sau thao tác ghi chỉ đo lại (giữ vị trí) — canh chi tiết ở reservation-detail-109.test.mjs
  assert.match(ts, /this\.buildGridColumns\(\);\s*if \(scrollToday\) \{\s*this\.scrollPending = true;\s*if \(this\.gridFrame\) setTimeout\(\(\) => \{ this\.fitGrid\(\); this\.scrollToToday\(\); \}, 0\);/, 'đổi trang / lọc: đo lại rồi cuộn');
  assert.match(ts, /ngOnDestroy\(\): void \{[\s\S]*?this\.unbindGrid\(\);/);
  // «Tầng» không lặp; dòng 2 Đối tác luôn có chữ
  assert.match(html, /<span class="g-text--xs g-text--muted g-text--truncate" \[attr\.title\]="panelSub">\{\{ panelSub \}\}<\/span>/);
  assert.match(ts, /const floor = floorLabel\(r\.floorName, this\.translate\.instant\('reservation\.panel\.floorPrefix'\)\);/);
  // #111 ô 2: dòng phụ Đối tác CHỈ nhóm, qua hàm thuần partnerBandSub (luật trùng tên — vòng 7 — thử hành vi ở reservation-detail-111.test.mjs)
  assert.match(ts, /get partnerSub\(\): string \{ return this\.reservation \? partnerBandSub\(this\.reservation\.partnerName, this\.reservation\.partnerGroupName\) : ''; \}/, 'vòng 7: nhóm trùng tên đối tác ⇒ bỏ dòng (không lặp «Nhóm: Khách lẻ»)');
  assert.equal(u.partnerBandSub('Khách lẻ', 'Khách lẻ'), '');
  // Khách một hàng; cảnh báo mỗi câu một dòng (icon cùng dòng, tông warn của lõi)
  assert.match(css, /\.rv-guests-head \{ display: flex; align-items: center; gap: var\(--g-space-1\); flex-wrap: nowrap; \}/);
  assert.match(css, /\.rv-guests-head > \.rv-guests-acts \{ display: flex; flex: 0 0 auto; flex-wrap: nowrap;/);
  const guests = html.slice(html.indexOf('rv-guests-head'));
  assert.deepEqual([...guests.matchAll(/<li class="g-meta-list__row g-meta-list__row--warn"><mat-icon aria-hidden="true">(group_add|person_off)<\/mat-icon><span class="g-meta-list__value g-text--xs">/g)].map((m) => m[1]), ['person_off', 'person_off', 'group_add'], 'chưa có khách (#121: cả lúc đang nạp phòng 0 khách lẫn đã nạp) + sức chứa: icon cùng dòng chữ, tông warn');
});

test('Vòng 4 (dev): nhóm tiền dính PHẢI; khung lưới giới hạn cao, cuộn trong khung, tiêu đề dính trên + hàng tổng dính dưới + bốn góc trên cùng; cột đầu MỘT dòng, không mã #id; dòng ~36 px', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const css = (readFileSync(join(DIR, 'detail', 'reservation-detail.component.ts'), 'utf8').match(/styles: \[`([\s\S]*?)`\]/) ?? [])[1] ?? '';
  // 1. Nhóm tiền dính phải (v2 V2-8: [stickyEnd] của lõi — #145: Tiền DV · Tiền thanh toán · Số dư Folio, không còn cột «Tổng» — nền đặc theo dòng thường / chọn / rê, tiêu đề + hàng tổng cũng dính, bóng khi còn nội dung phía sau)
  assert.match(code(html), /\[stickyEnd\]="gridStickyEnd"/, '#114: dính phải theo khung (cả nhóm hoặc chỉ «Số dư Folio»)');
  assert.ok(!/key: 'total'|GRID_TOTAL_WIDTH/.test(ts), '#145: bỏ cột «Tổng»');
  // 2. Cuộn trong khung; tiêu đề dính trên, hàng tổng dính dưới (stickyHeader / stickyFooter của lõi — host thành cột flex: màn chỉ giới hạn cao CHÍNH thẻ <g-simple-table>)
  assert.ok(!/max-height|100vh/.test(css), 'vòng 5 (dev «luôn FULL»): KHÔNG max-height / trừ số cứng — chiều cao bằng flex');
  assert.match(css, /\.rv-grid > g-simple-table \{ flex: 1 1 auto; min-height: 0; \}/, 'khung lưới giãn tới đáy, cuộn bên trong (khung cuộn của lõi)');
  assert.match(code(html), /stickyHeader stickyFooter/);
  // 3. Cột đầu MỘT dòng: không .rv-room__line / hai dòng; không mã #id hiển thị; chữ sau pill co «…» + tooltip đủ; dòng 36 px
  const cell = html.slice(html.indexOf('gSimpleCell="room"'), html.indexOf('</ng-template>', html.indexOf('gSimpleCell="room"')));
  assert.ok(!/rv-room__line|#\{\{ row\.id \}\}/.test(cell), 'một dòng, không mã phòng-đơn nội bộ');
  assert.match(cell, /<button type="button" class="rv-code g-text--strong"/, 'vòng 6: cột Phòng — nút mã (điểm vào bàn phím)');
  assert.match(ts, /\{ key: 'type', label: 'reservation\.grid\.colType', width: [\s\S]*?ellipsis: true, value: \(row\) => row\.typeName \|\| null, find: single \? undefined : this\.typeFind \}/, 'vòng 6: cột Loại phòng = chữ của lõi (cắt «…» + title); #114 ô chọn lọc cột');
  assert.ok(!/\.rv-room/.test(css), 'vòng 6: bỏ .rv-room*');
  assert.ok(!/mat-icon\.mat-icon \{ font-size: 14px/.test(css), 'vòng 6: không ghi đè cỡ icon');
  assert.match(css, /\.rv-cell \{ display: flex; align-items: center; justify-content: flex-end; gap: var\(--g-space-1\); min-height: 27px; \}/, 'dòng ~36 px (ô 27 + đệm dense của lõi)');
  assert.match(ts, /const subText = \[row\.roomTypeName \?\? room\?\.roomTypeName \?\? '', hourlyText\]\.filter/, 'chữ sau pill: loại (· giờ); khách/sức chứa tách riêng, không id');
  assert.ok(!/reservation\.room\.id|row\.id \}\} ·/.test(cell));
  assert.equal(u.GRID_ROOM_WIDTH, 40 + 132 + 128 + 116 + 84, 'vòng 6 / #113: khối dính trái = tổng 5 cột (Số dư Folio sang nhóm dính phải); #114b cột Phòng 132');
  // stayRange tạm suy đã bỏ (GetById trả Arrival / Departure)
  assert.ok(!/stayRange/.test(ts));
});

test('Vòng 5 (dev «luôn FULL»): thân hộp / vùng tab / khung lưới GIÃN tới đáy bằng flex (không max-height số cứng), hàng đệm đưa hàng tổng xuống đáy khung; hàng công cụ khuôn g-list-toolbar, không ghi đè chip; tự cuộn hôm nay 4 ca; ô đầu «0/2» warn', () => {
  // 3. Tự cuộn tới hôm nay, 30 đêm: không bao giờ để cột hôm nay bị cột dính che. #145: khối trái 500 + nhóm dính phải 344 px ⇒ khung NHỎ NHẤT còn thấy
  //    «đêm trước + hôm nay» = 500 (#114b — cột Phòng 132) + 2 × 110 + 344 = 1064 px; #121: cả nhóm tiền chỉ còn dính từ 1180 px (cột «Nhận / Trả») — khung hẹp hơn chỉ «Số dư Folio» dính (#114)
  const vp = 1180;
  assert.equal(u.gridStickyEnd(vp), 3, 'khung nhỏ nhất còn dính cả ba cột tiền');
  assert.equal(u.todayScrollLeft(0, 30, vp), 0, 'hôm nay là đêm đầu ⇒ đầu lưới');
  assert.ok(u.todayVisible(u.todayScrollLeft(0, 30, vp), 0, vp));
  assert.equal(u.todayScrollLeft(15, 30, vp), 14 * 110, 'đêm giữa ⇒ đêm trước hôm nay ngay sau cột dính');
  assert.ok(u.todayVisible(u.todayScrollLeft(15, 30, vp), 15, vp));
  assert.equal(u.todayScrollLeft(29, 30, vp), 28 * 110, 'đêm cuối');
  assert.ok(u.todayVisible(u.todayScrollLeft(29, 30, vp), 29, vp));
  assert.equal(u.todayScrollLeft(-1, 30, vp), 0, 'ngoài khoảng (trước) ⇒ đầu lưới');
  assert.equal(u.todayScrollLeft(30, 30, vp), 0, 'ngoài khoảng (sau) ⇒ đầu lưới');
  assert.ok(!u.todayVisible(183, 0, vp), 'cuộn 183 px khi hôm nay là đêm đầu ⇒ cột dính che (ảnh 26.png) — hàm kiểm bắt được');
  // #113: «khung hẹp» = đủ khối trái + MỘT đêm + nhóm phải nhưng không đủ hai đêm — #149 (khối 500 + «Nhận / Trả» 116, nhóm 344): 1070 … 1179 ⇒ 1100 px
  assert.equal(u.todayScrollLeft(5, 30, 1100), 5 * 110, 'khung hẹp (không đủ chỗ đêm trước + hôm nay) ⇒ hôm nay ngay sau cột dính');
  assert.ok(u.todayVisible(u.todayScrollLeft(5, 30, 1100), 5, 1100));
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const css = (readFileSync(join(DIR, 'detail', 'reservation-detail.component.ts'), 'utf8').match(/styles: \[`([\s\S]*?)`\]/) ?? [])[1] ?? '';
  // 1. Full chiều cao bằng flex
  assert.match(css, /mat-dialog-content\.rv-content \{ display: flex; flex-direction: column; overflow: hidden; \}/);
  assert.match(css, /\.rv-fill \{ flex: 1 1 auto; min-height: 0; display: flex; flex-direction: column; \}/);
  assert.match(css, /\.rv-fill > g-tabs ::ng-deep \.mat-mdc-tab-body-wrapper \{ flex: 1 1 auto; min-height: 0; \}/);
  assert.match(css, /\.g-sidebar\.rv-split \{ grid-template-columns: minmax\(0, 1fr\) 340px; grid-template-rows: minmax\(0, 1fr\); align-items: stretch; height: 100%; \}/);
  assert.match(css, /\.rv-grid \{[^}]*flex: 1 1 auto; min-height: 0; display: flex; flex-direction: column;/);
  assert.match(css, /\.rv-panel \{ min-height: 0; overflow: auto; \}/, 'panel cao bằng vùng chính, cuộn trong');
  assert.ok(!/max-height|100vh|calc\(100vh/.test(css), 'không max-height / không trừ số cứng');
  assert.match(html, /<div class="rv-fill">\s*<g-tabs /, 'vùng tab giãn tới đáy');
  for (const tab of ['app-reservation-transactions-tab', 'app-reservation-history-tab']) assert.match(html, new RegExp(`<div class="rv-scroll(?: g-stack)?">\\s*<${tab}`), `${tab}: full chiều cao, cuộn trong (không card trong khung folder)`);
  assert.match(html, /<ng-template gTab="info">\s*<div class="rv-scroll">\s*<div class="g-grid-3">/, '#121: tab Thông tin — ba cột thẻ trong khung cuộn');
  // hàng đệm: rows = rowViews + 1; cao = phần trống của khung (ResizeObserver) ⇒ hàng tổng ở đáy khung khi ít dòng
  assert.match(ts, /this\.gridRows = shown\.length \? \[\.\.\.shown, FILLER_ROW\] : \[\];/, '#151: dòng phòng (kèm dòng nhóm) rồi tới hàng đệm');
  assert.match(ts, /const filler = Math\.max\(0, Math\.floor\(host\.clientHeight - bar - \(table\.offsetHeight - this\.fillerPx\)\)\);/, 'v2: host (g-simple-table) − thanh cuộn ngang − (bảng − hàng đệm)');
  assert.match(css, /\.rv-filler \{ display: block; height: var\(--rv-filler-h, 0px\); \}/, 'v2: hàng đệm cao nhờ ô của màn (không ::ng-deep vào <td> của lõi)');
  assert.match(ts, /if \(this\.editing \|\| row\.filler \|\| this\.roomsLoading\) return;/, 'hàng đệm không chọn được (#113: lưới đang nạp lại cũng không)');
  assert.match(ts, /cellTone: \(_v, row\) => \(row\.filler \? null :/);
  // 2. Hàng công cụ = g-list-toolbar của LÕI không [host] (v2 V2-5 — đóng GAP «không dùng thẳng được»); không ghi đè chip.
  //    #113 (dev CHỐT A1): ô tìm của LÕI luôn hiện bên phải (searchLabel bắt buộc để lõi vẽ ô) — THAY nút «Tìm» + ô nổi; ô tự dựng vẫn cấm
  assert.match(html, /<g-list-toolbar \[chips\]="roomToolbar\.chips \? shownRoomChips : \[\]" \[isChipActive\]="isRoomChipActive" \(chipSelect\)="selectRoomChip\(\$event\)"[\s>]/);
  assert.ok(!/<div class="rv-top"|g-status-chips class="status-chips--flush"/.test(html), 'v2: không còn hàng tự dựng');
  assert.ok(!/status-chips \{|\.rv-toolbar__search|\.rv-pagesize/.test(css), 'không ghi đè .status-chips / ô tìm / ô cỡ trang');
  const top = html.slice(html.indexOf('<g-list-toolbar'), html.indexOf('</g-list-toolbar>'));
  assert.ok(!/<ct-textbox|<ct-select/.test(top), 'không ô nhập tự dựng trên hàng công cụ (#113: chỉ ô tìm của lõi)');
  assert.match(top, /<span class="g-cluster rv-nowrap" toolbar-actions>/, 'nút ở khe toolbar-actions của lõi');
  assert.ok(!/gPopover|rvSearchPop/.test(html), '#113: bỏ nút «Tìm» + ô nổi');
  assert.ok(html.indexOf('<g-list-toolbar') > html.indexOf('<div class="g-table-wrap rv-grid"') && html.indexOf('<g-list-toolbar') < html.indexOf('<g-simple-table #rvGrid'), 'hàng công cụ TRONG khung bảng con, trên bảng');
  assert.ok(!/<ct-select-for-storage/.test(html.slice(html.indexOf('rv-pager'))), 'cỡ trang = nút + menu');
  // 4. Ô đầu: «0/2» warn + tooltip «Chưa có khách», không chữ dài
  assert.match(html, /<span class="g-cluster g-cluster--end rv-nowrap" \[class\.g-text--warn\]="row\.noGuest" \[matTooltip\]="row\.noGuest \? \('reservation\.grid\.noGuestTip' \| translate\) : ''">/);
  assert.ok(!/'reservation\.grid\.noGuest' \| translate/.test(html), 'không còn chữ «chưa có khách» dài trong ô');
});

test('Vòng 5 (bổ sung): control LÕI như trang danh sách — g-table-footer + mat-paginator footer-paginator (không phân trang tự dựng), chọn lô qua SelectionModel của footer; tab kiểu folder', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  assert.ok(!/rv-pager|pagerText|reservation\.grid\.perPage|goRooms\(roomsPage [+-] 1\)/.test(html + ts), 'không còn phân trang tự dựng');
  assert.match(html, /<mat-paginator footer-paginator class="paginator-table" \[length\]="roomsTotal" \[pageIndex\]="roomsPage - 1" \[pageSize\]="roomsPageSize" \[pageSizeOptions\]="pageSizeOptions"\s*\[disabled\]="hotelChanged" showFirstLastButtons/);
  assert.match(ts, /onRoomsPage\(event: PageEvent\): void \{\s*if \(event\.pageSize !== this\.roomsPageSize\) \{ this\.setPageSize\(event\.pageSize\); return; \}\s*this\.goRooms\(event\.pageIndex \+ 1\);/);
  assert.match(ts, /readonly pageSizeOptions: number\[\] = \[\.\.\.DETAIL_PAGE_SIZES\];/, 'cỡ trang 20 / 50 / 100 (máy chủ chỉ nhận ba mức)');
  assert.match(html, /<g-table-footer class="rv-footer" \[selection\]="batchSelection" \[total\]="roomsTotal"/);
  assert.match(ts, /if \(this\.bulkCache\?\.key === state\) return this\.bulkCache\.items;/, 'menu lô giữ mảng khi không đổi');
  assert.match(ts, /if \(!this\.batchSyncing && this\.batchSelection\.isEmpty\(\) && this\.batchSelected\.size > 0\) \{ this\.batchSelected = new Set<number>\(\); this\.batchLimitHit = false;/, '✕ Bỏ chọn của footer xoá tập chọn lô thật');
  assert.match(ts, /this\.batchSelection\.setSelection\(\.\.\.this\.batchSelected\);/, 'footer đếm đúng tập chọn lô');
  assert.ok(!/class="rv-top__left">\s*<span class="g-badge g-badge--primary">/.test(html), 'không còn thanh lô tự dựng trên hàng công cụ');
  assert.match(html, /<g-tabs variant="folder" styleClass="pms-tabs-joined" lazy preserveContent/);
  assert.ok(!/tabs-pill/.test(html + ts), 'bỏ kiểu pill');
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json')).reservation;
  for (const k of ['pager', 'pagerEmpty', 'perPage', 'pageSize']) assert.equal(vi.grid[k], undefined, `xoá khoá thừa grid.${k}`);
});

test('Vòng 6 (ảnh 27.png): thuộc tính phòng-đơn là CỘT riêng thẳng hàng, cùng dính trái thành một khối; nội dung ô theo lớp lõi, không ghi đè cỡ icon; một khoảng giữa dải đầu và tab; panel không mã nội bộ', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const css = (readFileSync(join(DIR, 'detail', 'reservation-detail.component.ts'), 'utf8').match(/styles: \[`([\s\S]*?)`\]/) ?? [])[1] ?? '';
  // 1. năm cột riêng theo thứ tự, độ rộng từ MỘT nguồn (GRID_LEFT_COLS) — vị trí dính cộng dồn
  // #111 mục 9 thêm «Số dư Folio» vào khối dính; #113 (dev CHỐT) chuyển nó sang nhóm dính PHẢI ⇒ khối trái lại 5 cột; cột riêng sau đêm: Tiền DV · Đã TT · Số dư Folio
  assert.deepEqual(u.GRID_LEFT_COLS.map((c) => c.key), ['sel', 'room', 'status', 'type', 'guests']);
  assert.deepEqual([0, 1, 2, 3, 4, 5].map((i) => u.leftOffset(i)), [0, 40, 172, 300, 416, 500], '#114b: cột Phòng 132');
  assert.equal(u.GRID_ROOM_WIDTH, u.leftOffset(5));
  const keys = [...ts.matchAll(/\{ key: '(sel|room|status|type|guests|times|service|paid|folio)', label: 'reservation\.grid\.col(\w+)'/g)].map((m) => m[1]);
  assert.deepEqual(keys, ['sel', 'room', 'status', 'type', 'guests', 'times', 'service', 'paid', 'folio'], 'các cột riêng, đúng thứ tự, có tiêu đề (#121: «Nhận / Trả» sau «Khách»)');
  for (const k of ['sel', 'room', 'status', 'guests', 'times', 'service', 'paid', 'folio']) assert.match(html, new RegExp(`<ng-template gSimpleCell="${k}" \\[gSimpleCellRows\\]="gridRows" let-row>`), `ô ${k} vẽ bằng template riêng`);
  // v2: Loại phòng — chữ thường (cột ellipsis của lõi + title); template CHỈ để hàng đệm vẽ rỗng (giá trị null của lõi là «—» — ảnh v108 có «—» lạc giữa khung)
  assert.match(html, /<ng-template gSimpleCell="type" \[gSimpleCellRows\]="gridRows" let-row>\s*@if \(!row\.filler\) \{ <span \[attr\.title\]="row\.typeName \|\| null">\{\{ row\.typeName \|\| '—' \}\}<\/span> \}\s*<\/ng-template>/);
  // v2 V2-8: khối dính 5 cột = [stickyStart]="5" của lõi (đo bề rộng lúc chạy) — hết --rv-l1..5 / nth-child; nhãn hàng tổng ở cột Trạng thái (128 px đủ «Tổng theo đêm» — ô dính nền đặc che chữ tràn)
  assert.ok(!/leftVars|--rv-l\d|nth-child/.test(ts), 'V2-8: hết vị trí dính tự tính');
  assert.match(html, /\[stickyStart\]="\(editing \? 5 : 6\) - \(groupedByType \? 1 : 0\)"/, '#113: 5 cột dính trái (Số dư Folio sang nhóm phải)');
  assert.match(html, /footerLabelColumn="status"/);
  // 2. nội dung ô theo lớp lõi; không ghi đè cỡ icon / font
  assert.match(html, /<span class="g-status g-status--sm" \[ngClass\]="row\.statusTone"><mat-icon aria-hidden="true">\{\{ row\.statusIcon \}\}<\/mat-icon>\{\{ row\.statusText \}\}<\/span>/);
  assert.match(html, /@if \(row\.noGuest\) \{ <mat-icon class="g-icon-baseline pms-icon-inline" aria-hidden="true">person_off<\/mat-icon> \}<span>\{\{ row\.guestsText \}\}<\/span>/, '#121: cột «Khách» chỉ có icon khi CHƯA có khách');
  assert.ok(!/>person<\/mat-icon><span>\{\{ row\.guestsText/.test(html), '#121: bỏ icon người lặp ở mọi dòng');
  assert.ok(!/font-size: 14px|width: 14px|\.rv-room|\.rv-cell mat-icon|\.rv-legend mat-icon|\.rv-band__label mat-icon/.test(css), 'không ghi đè cỡ icon 14px, không .rv-room*');
  assert.ok(!/stickyFirstColumn/.test(html), 'khối dính 5 cột bằng stickyStart (không phải cờ cũ một cột)');
  // 3. một khoảng chuẩn giữa dải đầu và tab
  assert.match(html, /<div class="g-stack g-stack--lg rv-fill">/);
  // 4. panel: không mã phòng-đơn nội bộ
  assert.match(ts, /return \[r\.roomTypeName, floor\]\.filter\(\(x\) => !!x\)\.join\(' · '\);/);
  assert.ok(!/subId/.test(ts) && JSON.parse(raw(DIR, 'i18n', 'vi.json')).reservation.panel.subId === undefined, 'không còn «Phòng-đơn #id»');
});

test('Vòng 7 — 1 · 2: nút chính THEO ĐIỀU KIỆN (chưa có khách ⇒ «Khách mới» chính, Check-in HIỆN nhưng khoá + lý do), lý do chặn theo thứ tự máy chủ, nút phụ vừa MỘT hàng', () => {
  const all = () => true;
  const noGuest = { reason: 'Phòng-đơn chưa có khách trong phòng.', fix: 'guestNew' };
  // chưa có khách: «Khách mới» chính · Check-in khoá ngay sau · các nút phụ cũ dồn sau (fitPanelActions đẩy vào ⋮ khi chật)
  const plan = u.roomActionPlan({ status: 1, roomId: 301 }, all, (op) => (op === 'checkIn' ? noGuest : null));
  assert.equal(plan.primary, 'guestNew', 'chưa có khách ⇒ «Khách mới» là nút chính');
  assert.deepEqual(plan.secondary, ['checkIn', 'reassign']);
  assert.equal(plan.disabled.checkIn, noGuest.reason, 'Check-in khoá, tooltip = CÙNG câu với dòng cảnh báo');
  assert.ok(!plan.menu.includes('guestNew') && plan.menu[0] === 'editRoom', 'không lặp nút gỡ chặn trong ⋮');
  // không có quyền ghi khách ⇒ không có nút gỡ ⇒ KHÔNG tô đặc nút nào; Check-in vẫn hiện khoá
  const noWrite = u.roomActionPlan({ status: 1, roomId: 301 }, (op) => op !== 'guestNew', (op) => (op === 'checkIn' ? noGuest : null));
  assert.equal(noWrite.primary, null);
  assert.equal(noWrite.secondary[0], 'checkIn');
  // lý do chặn không có thao tác gỡ (tạm giữ / ngày / thiếu giấy tờ)
  const hold = u.roomActionPlan({ status: 1, roomId: 301 }, all, (op) => (op === 'checkIn' ? { reason: 'tạm giữ', fix: u.CHECK_IN_FIX.hold } : null));
  assert.equal(hold.primary, null);
  assert.deepEqual(hold.disabled, { checkIn: 'tạm giữ' });
  // không chặn ⇒ như cũ
  assert.deepEqual(u.roomActionPlan({ status: 1, roomId: 301 }, all, () => null).disabled, {});
  // thứ tự kiểm = máy chủ (tạm giữ → ngày → không khách → thiếu giấy tờ); chưa biết ⇒ không chặn
  const base = { isHold: false, checkInDay: '2026-12-01', systemDay: '2026-12-01', presentGuests: 1, missingDocs: 0 };
  assert.equal(u.checkInBlock(base), null);
  assert.equal(u.checkInBlock({ ...base, presentGuests: 0 }), 'noGuest');
  assert.equal(u.checkInBlock({ ...base, presentGuests: 0, isHold: true }), 'hold', 'tạm giữ trước');
  assert.equal(u.checkInBlock({ ...base, presentGuests: 0, checkInDay: '2026-12-05' }), 'date', 'ngày trước không khách');
  assert.equal(u.checkInBlock({ ...base, missingDocs: 2 }), 'missingDoc');
  assert.equal(u.checkInBlock({ ...base, presentGuests: null, missingDocs: null }), null, 'chưa biết số khách ⇒ không chặn (máy chủ kiểm lại)');
  assert.equal(u.checkInBlock({ ...base, systemDay: null, checkInDay: '2026-12-05' }), null);
  assert.deepEqual(u.CHECK_IN_FIX, { hold: null, date: null, noGuest: 'guestNew', missingDoc: null });
  // MỘT hàng: nút chính + nút phụ vừa ngân sách; nút không vừa ⇒ đầu ⋮; nút khoá luôn ngoài
  const label = (op) => ({ checkIn: 'Check-in', reassign: 'Xếp lại phòng', editRoom: 'Sửa phòng', guestNew: 'Khách mới', checkOut: 'Check-out', move: 'Đổi phòng' })[op] ?? op;
  const fit = u.fitPanelActions(u.roomActionPlan({ status: 1, roomId: 301 }, all), label);
  assert.equal(fit.primary, 'checkIn');
  assert.deepEqual(fit.secondary, ['reassign'], '«Check-in · Xếp lại phòng · Sửa phòng» không vừa 340 px ⇒ Sửa phòng vào ⋮');
  assert.equal(fit.menu[0], 'editRoom');
  const used = (p) => (p.primary ? u.panelButtonWidth(label(p.primary)) : 0) + p.secondary.reduce((s, op) => s + 8 + u.panelButtonWidth(label(op)), 0);
  assert.ok(used(fit) <= u.PANEL_ACTION_BUDGET);
  const fitGuest = u.fitPanelActions(plan, label);
  assert.deepEqual([fitGuest.primary, ...fitGuest.secondary], ['guestNew', 'checkIn'], '«Khách mới · Check-in (khoá) · ⋮» một hàng');
  assert.ok(used(fitGuest) <= u.PANEL_ACTION_BUDGET);
  for (const status of [1, 3]) {
    const p = u.fitPanelActions(u.roomActionPlan({ status, roomId: 301 }, all), label);
    assert.ok(used(p) <= u.PANEL_ACTION_BUDGET && p.secondary.length <= 2, `trạng thái ${status}: vừa một hàng`);
  }
  // nối dây: kế hoạch dùng lý do chặn Check-in + fitPanelActions; nút khoá có tooltip lý do; hàng không xuống dòng
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  assert.match(ts, /fitPanelActions\(roomActionPlan\(room, can, \(op\) => \(op === 'checkIn' \? stop : null\), \{ folioInHeader: this\.folioAllowed \}\), \(op\) => this\.opLabel\(op, room\)\)/, 'S9: đầu hộp đã có nút Folio ⇒ bảng điều khiển bỏ «Mở Folio phòng»');
  assert.match(ts, /const reason = kind === 'noGuest' \? this\.noGuestText\(room\)/, 'tooltip Check-in = câu cảnh báo «chưa có khách»');
  assert.match(html, /<span class="g-meta-list__value g-text--xs">\{\{ noGuestText\(room\) \}\}<\/span>/, 'dòng cảnh báo dùng CÙNG hàm');
  assert.match(html, /@if \(plan\.disabled\[op\]; as why\) \{\s*<g-button type="outlined" size="sm" \[icon\]="opIcon\(op\)" \[disabled\]="true" \[matTooltip\]="why"/);
  assert.match(ts, /case 'guestNew': return this\.guestWriteAllowed\(room\);/);
  assert.match(ts, /case 'guestNew': return this\.guestDialog\('new'\);/);
  const css = (readFileSync(join(DIR, 'detail', 'reservation-detail.component.ts'), 'utf8').match(/styles: \[`([\s\S]*?)`\]/) ?? [])[1] ?? '';
  assert.match(css, /\.rv-actions \{ flex-wrap: nowrap; \}/);
  assert.match(html, /<div class="g-cluster rv-actions" role="toolbar"/);
});

test('Vòng 7 — 3 · 8: tiêu đề canh theo nội dung cột (chữ trái · số phải · ô chọn giữa); tiêu đề đêm MỘT dòng, hôm nay «T3 01/12 •» + tông + title «Hôm nay»', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  const css = (readFileSync(join(DIR, 'detail', 'reservation-detail.component.ts'), 'utf8').match(/styles: \[`([\s\S]*?)`\]/) ?? [])[1] ?? '';
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const colOf = (key) => (ts.match(new RegExp(`\\{ key: '${key}', label: 'reservation\\.grid\\.col\\w+'[^\\n]*\\}`)) ?? [''])[0];
  assert.match(colOf('sel'), /align: 'center'/, 'ô chọn canh giữa');
  assert.match(colOf('guests'), /align: 'end'/, 'Khách «0/2» là số ⇒ canh phải (lõi gắn g-num cho cả tiêu đề)');
  for (const k of ['room', 'status', 'type']) assert.ok(!/align:/.test(colOf(k)), `${k}: chữ ⇒ canh trái mặc định`);
  assert.match(html, /<span class="g-cluster g-cluster--end rv-nowrap" \[class\.g-text--warn\]="row\.noGuest"/, 'nội dung Khách dồn phải theo tiêu đề');
  assert.ok(!/th:nth-child\(n\+6\):not\(:last-child\) \{ text-align: center/.test(css), 'tiêu đề đêm KHÔNG ép giữa — theo cột số (phải)');
  assert.deepEqual([...css.matchAll(/([^\n{}]+)\{[^}]*white-space: pre[^}]*\}/g)].map((m) => m[1].trim()), ['.rv-note'], 'tiêu đề không còn xuống dòng «hôm nay» — chỉ đoạn Ghi chú (#121) giữ xuống dòng người gõ');
  for (const lang of ['vi', 'en']) {
    const g = JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation.grid;
    assert.equal(g.nightToday, '{{dow}} {{day}} •', `${lang}: hôm nay một dòng có chấm`);
    assert.ok(!/\n/.test(g.nightToday) && g.todayTip?.trim());
  }
  // v2 V2-8: tông + chú thích tiêu đề hôm nay = column.headerClass / headerTooltip của LÕI (đóng GAP-5 — không gắn lớp lên <th> sau khi vẽ)
  assert.match(ts, /\.\.\.\(n\.today \? \{ headerClass: 'g-simple-table__tone--muted', headerTooltip: 'reservation\.grid\.todayTip' \} : \{\}\)/, '#121: đầu cột hôm nay nền trung tính');
  assert.match(ts, /today: day === sys, label: \{ key: head,/);
  assert.ok(!/markToday|rv-th-today|querySelector\('table > thead/.test(ts + css), 'hết đánh dấu <th> bằng DOM');
});

test('Vòng 7 — 4 · 5 · 6 · 7: dải đầu chia theo nội dung, không lặp «Nhóm: x»; «Đã cân» / «Chưa ghi Folio»; chip Huỷ / Không đến có số; cảnh báo sức chứa số thật', () => {
  const css = (readFileSync(join(DIR, 'detail', 'reservation-detail.component.ts'), 'utf8').match(/styles: \[`([\s\S]*?)`\]/) ?? [])[1] ?? '';
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  // dev 2026-12-04 (decisions #100 B): ô ĐẦU hẹp «Trạng thái»; v2 V2-1 (decisions #108): 7 ô CÙNG khuôn — Tiền phòng · Đã thu · Số dư Folio tách ô riêng
  // v3.12 (dev CHỐT 2026-12-11): ba khối «Khách · Lưu trú · Tiền» co theo nội dung (thay 8 ô bằng nhau của #111)
  assert.match(css, /\.rv-band \{ display: flex; flex-flow: row wrap; align-items: stretch;/);
  assert.ok(!/reservation\.band\.group/.test(ts) && JSON.parse(raw(DIR, 'i18n', 'vi.json')).reservation.band.group === undefined, 'không lặp «Nhóm: Khách lẻ»');
  // 5. câu dưới Số dư Folio
  assert.equal(u.balanceNoteKey({ balance: 0, roomPlanned: 31_200_000, roomPosted: 0 }), 'notPosted', 'chưa ghi gì ⇒ «Chưa ghi Folio» (không hiểu nhầm đã trả đủ)');
  assert.equal(u.balanceNoteKey({ balance: 0, roomPlanned: 2_000_000, roomPosted: 2_000_000 }), 'success', 'đã ghi + thu đủ ⇒ «Đã cân»');
  assert.equal(u.balanceNoteKey({ balance: 0, roomPlanned: 0, roomPosted: 0 }), 'success');
  assert.equal(u.balanceNoteKey({ balance: 500, roomPlanned: 1, roomPosted: 0 }), 'error');
  assert.equal(u.balanceNoteKey(null), null);
  // dev chốt 2026-12-03: màu / tooltip / dấu trừ của Số dư Folio ở dải đầu = CÙNG hàm balanceView với cột Số dư của danh sách (0 ⇒ muted — «Chưa ghi Folio» không tô xanh)
  assert.match(ts, /get balanceShown\(\) \{\s*const m = this\.moneySummary;\s*const value = this\.moneyFailed \? null : m\?\.balance \?\? 0;\s*return \{ \.\.\.totalView\(value, nothingPosted\(m\?\.balance, m\?\.paidNet\)\), text: this\.money\(value === null \? null : Math\.abs\(value\)\) \};/, 'dải đầu dùng CÙNG hàm với cột «Tổng» của danh sách (decisions #94.6)');
  assert.match(code(raw(DIR, 'detail', 'reservation-detail.component.html')), /\[ngClass\]="balanceClass" \[matTooltip\]="balanceShown\.tipKey \? \(balanceShown\.tipKey \| translate\) : ''">\{\{ balanceShown\.text \}\}/);
  for (const lang of ['vi', 'en']) {
    const b = JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation.band.balance;
    assert.ok(b.notPosted?.trim() && b.success?.trim(), `${lang}: balance.notPosted / success`);
  }
  assert.equal(JSON.parse(raw(DIR, 'i18n', 'vi.json')).reservation.band.balance.success, 'Đã cân', 'bỏ chữ «Sạch» khó hiểu');
  // 6. chip Huỷ / Không đến: số RIÊNG của GetRoomCounts (BE 2026-12-03) — KHÔNG còn hai lượt SearchRooms cỡ trang 1
  assert.match(ts, /count: roomChipCount\(key, this\.counts\)/);
  assert.doesNotMatch(code(ts), /splitCounts|loadSplitCounts/, 'bỏ đếm riêng phía FE');
  assert.doesNotMatch(code(ts), /pageIndex: 1, pageSize: 1, status/, 'không gọi SearchRooms cỡ trang 1 để đếm');
  const countsDto = raw(BE, 'Application', 'DTO', 'ReservationRoomCountsDTO.cs');
  assert.match(countsDto, /public int Cancel \{ get; set; \}/);
  assert.match(countsDto, /public int NoShow \{ get; set; \}/);
  // 7. sức chứa số thật — trường `capacity` của GetRoomGuests (BE 2026-12-03), không bóc số từ câu máy chủ
  assert.deepEqual(u.capacityFacts(1, 0, 2, 0), { guests: 2, capacity: 1 });
  assert.deepEqual(u.capacityFacts(2, 3, 1, 0), { guests: 3, capacity: 2 }, 'khách đang ở vượt ⇒ lấy số đang ở');
  assert.equal(u.capacityFacts(null, 0, 2, 0), null, 'API cũ chưa có số ⇒ giữ câu máy chủ');
  assert.equal(u.capacityFacts(undefined, 0, 2, 0), null);
  assert.match(ts, /capacityFacts\(list\.capacity, /, 'đọc trường capacity, không truyền câu cảnh báo');
  assert.match(raw(BE, 'Application', 'DTO', 'ReservationRoomGuestsDTO.cs'), /public int\? Capacity \{ get; set; \}/);
  assert.equal(JSON.parse(raw(DIR, 'i18n', 'vi.json')).reservation.panel.capacity, '{{n}} khách > sức chứa {{cap}}{{type}}');
  assert.match(code(raw(DIR, 'detail', 'reservation-detail.component.html')), /@if \(capacityText; as cap\) \{/);
});

test('Vòng 7 — 9 · 10: hộp Tạo đơn định dạng tiền bằng bộ định dạng LÕI (formatMoneyVi «1.000.000» — không «1,000,000»); công tắc 2 × 2; Đặt cọc lên cột phải', async () => {
  const ts = raw(DIR, 'create', 'reservation-create-form.component.ts');
  const html = code(raw(DIR, 'create', 'reservation-create-form.component.html'));
  assert.match(ts, /money\(value: number \| null \| undefined\): string \{ return value === null \|\| value === undefined \? '—' : formatMoneyVi\(value, \{ maxDecimals: 0 \}\); \}/);
  assert.ok(!/formatNumber\(|LOCALE_ID|toLocaleString|Intl\.NumberFormat/.test(ts), 'không định dạng số theo LOCALE_ID / tự dựng (en-US ⇒ dấu phẩy)');
  assert.ok(!/\|\s*number\b/.test(html), 'không pipe number (theo LOCALE_ID en-US ⇒ «1,000,000»)');
  for (const expr of ['money(m.price)', 'money($any(p).price)', 'money(s.total)', 'money(dv.deposit)', 'money(dv.remaining)']) assert.ok(html.includes(expr), `tiền qua money(): ${expr}`);
  assert.equal((ts.match(/const fmt = \(n: number\) => this\.money\(n\);/g) ?? []).length, 2, 'popup giá tay + tooltip giá từng đêm cùng bộ định dạng');
  const { mod: money } = await loadTs(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts'));   // lõi (kho tách: ../../0.Core)
  assert.equal(money.formatMoneyVi(1_000_000, { maxDecimals: 0 }), '1.000.000', 'bộ định dạng lõi ra dấu chấm (cùng chữ với hộp chi tiết / lưới)');
  // toàn module (ngoài thư mục nhóm B đang sửa): không còn pipe number / formatNumber cho tiền
  for (const file of ['reservation.component.html', 'detail/reservation-detail.component.html', 'detail/reservation-transactions-tab.component.html', 'create/reservation-manual-price-dialog.component.html']) {
    assert.ok(!/\|\s*number\b/.test(code(raw(DIR, file))), `${file}: không pipe number`);
  }
  // 10 (vòng 8 thay 2 × 2): hàng 1 ba công tắc + Giữ phòng đến cùng hàng; hàng 2 FOLIO Main + Ghi chú một dòng; Đặt cọc cột phải
  assert.ok(html.indexOf('data-section="deposit"') > html.indexOf('<aside'), 'Đặt cọc trong cột phải');
});

test('Vòng 7 — 11 · 12 (đổi #119): trang danh sách — mã đơn không bị cắt (codeLength lõi + «Tạm giữ» thành icon có tooltip), ô lọc khoảng ngày gọn (bề rộng bảng kiểm ở reservation-list.test)', () => {
  const ts = raw(DIR, 'reservation.component.ts');
  const html = code(raw(DIR, 'reservation.component.html'));
  assert.match(ts, /col\('bookingReference', \{ width: '148px', codeLength: 13,/);
  assert.ok(!/<span class="g-badge"[^>]*>\{\{ 'reservation\.hold' \| translate \}\}/.test(html), 'không còn huy hiệu chữ «Tạm giữ» trong ô mã');
  assert.match(html, /@if \(element\.isHold\) \{\s*<mat-icon class="g-icon-baseline pms-icon-inline"[^>]*\[matTooltip\]="\(element\.isHoldOverdue \? 'reservation\.holdOverdueTip' : 'reservation\.holdTip'\) \| translate/);
  // decisions #94.2 mục B: Nhận / Trả / Đêm gộp thành «Lưu trú»; #119: ô lọc ngày NHẬN dùng dạng gọn của lõi (ngày trả ở ngăn «Bộ lọc»)
  assert.match(ts, /col\('arrival', \{ label: 'reservation\.list\.colStay', width: '248px'[^\n]*find: findDateRange\(\{ compact: true \}\)/, 'Lưu trú: ô lọc khoảng ngày NHẬN dạng gọn');
  for (const lang of ['vi', 'en']) {
    const r = JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation;
    assert.ok(r.holdTip?.includes('{{at}}') && r.holdOverdueTip?.includes('{{at}}'), `${lang}: holdTip / holdOverdueTip`);
  }
});

test('Vòng 8 — 1 (+ ĐỔI #105, #83 thay review #26 — decisions #106 mục 3; BỐ CỤC #120 — bản mẫu dev chốt 2026-12-09): ba công tắc của đơn ở đầu khối Chọn phòng, ô phụ thuộc NGAY DƯỚI công tắc của nó; Ghi chú = thẻ riêng một ô; Tab theo DOM', () => {
  const html = code(raw(DIR, 'create', 'reservation-create-form.component.html'));
  const section = (name) => html.slice(html.indexOf(`data-section="${name}"`), html.indexOf('</section>', html.indexOf(`data-section="${name}"`)));
  const rooms = section('rooms');
  const note = section('note');
  const options = rooms.slice(rooms.indexOf('data-row="options"'), rooms.indexOf('@if (context && !context.hasRoomDayBinding)'));
  assert.match(rooms, /<div class="g-grid-3" data-row="options" \[class\.g-mb-2\]="holdShown">\s*<div class="ct-toggle-field"><ct-field type="toggle" \[options\]="controlOptions\.isBreakfast" \/><\/div>\s*<div class="g-stack g-stack--sm g-min-w-0">\s*<div class="ct-toggle-field"><ct-field type="toggle" \[options\]="controlOptions\.isVisitors" \/><\/div>\s*@if \(bookingNameShown\) \{\s*<ct-field data-field="bookingName" [^>]*\/>\s*\}\s*<\/div>\s*<div class="g-stack g-stack--sm g-min-w-0">\s*<div class="ct-toggle-field"><ct-field type="toggle" \[options\]="controlOptions\.isHold" \/><\/div>\s*@if \(holdShown\) \{ <ct-field data-field="holdUntil" type="datetime"[^>]*\/> \}\s*<\/div>\s*<\/div>/, 'ba cột bằng nhau; Tên đặt phòng dưới Khách đoàn, Giữ phòng đến dưới Tạm giữ (CHỈ khi bật — #83)');
  assert.ok(rooms.indexOf('data-row="options"') > 0 && rooms.indexOf('data-row="options"') < rooms.indexOf('<g-simple-table'), 'công tắc đứng TRƯỚC bảng phòng (đầu khối)');
  // DEV CHỐT 2026-12-04 (decisions #105): S4 bỏ công tắc FOLIO Main khỏi form TẠO. #120: Ghi chú đứng MỘT MÌNH trong thẻ không tiêu đề.
  assert.match(note, /^data-section="note">\s*<div class="g-form-row g-form-row--1">\s*<ct-field data-field="note" \[options\]="controlOptions\.note" prefixIcon="notes" \/>\s*<\/div>\s*$/, 'thẻ Ghi chú chỉ một ô');
  assert.ok(!/autoMoveToMain/.test(html), 'S4: không còn công tắc «Tự động chuyển qua FOLIO Main» ở form tạo');
  // #83 (dev nhắc lại 2026-12-04 — decisions #106 mục 3) THAY review #26: ẩn khi chưa Tạm giữ (không khoá qua options.disabled); tắt ⇒ xoá giá trị + lỗi
  const ts = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  assert.match(ts, /get holdShown\(\): boolean \{ return this\.form\.get\('isHold'\)\?\.value === true; \}/);
  assert.ok(!/controlOptions\.holdUntil\.disabled = true|withDisabled\(this\.controlOptions\.holdUntil/.test(ts), 'ô ẩn thay cho khoá');
  assert.match(ts, /private onHoldChanged\(\): void \{[\s\S]*?control\?\.setValue\(null, \{ emitEvent: false \}\);[\s\S]*?control\?\.updateValueAndValidity\(\{ emitEvent: false \}\);/, 'tắt Tạm giữ ⇒ xoá giá trị + lỗi');
  assert.match(rooms, /<ct-field data-field="holdUntil" type="datetime" \[options\]="controlOptions\.holdUntil"[^>]*\[note\]="holdWarnText" noteMode="float"/, 'review #17: cảnh báo «sau ngày nhận» = ghi chú NỔI của lõi (không đẩy hàng)');
  assert.ok(!/textarea/.test(rooms + note), 'không ô nhiều dòng ở khối Chọn phòng / Ghi chú');
  const order = [...(options + note).matchAll(/(?:controlOptions\.(\w+)|data-field="(\w+)")/g)].map((m) => m[1] ?? m[2]).filter((x, i, a) => a.indexOf(x) === i);
  assert.deepEqual(order, ['isBreakfast', 'isVisitors', 'bookingName', 'isHold', 'holdUntil', 'note'], 'thứ tự DOM = thứ tự Tab: công tắc rồi ô của nó');
  // CREATE_FIELD_ORDER đọc thẳng từ mã (tệp util kéo nhiều import — không nạp) — thứ tự các chuỗi trong mảng
  const fieldOrder = (code(raw(DIR, 'reservation.create.util.ts')).match(/CREATE_FIELD_ORDER = \[([\s\S]*?)\] as const/)?.[1].match(/'(\w+)'/g) ?? []).map((x) => x.slice(1, -1));
  assert.deepEqual(fieldOrder.slice(fieldOrder.indexOf('onlineCode'), fieldOrder.indexOf('ordererFullName') + 1), ['onlineCode', 'bookingName', 'holdUntil', 'count', 'note', 'ordererFullName'], 'CREATE_FIELD_ORDER: … Mã đặt phòng → Tên đặt phòng → Giữ phòng đến → Số phòng → Ghi chú → Người đặt');
});

test('Vòng 8 — 2: «Khách mới» đã là nút chính của panel ⇒ ẩn nút chữ trùng ở đầu khu Khách (giữ «Khách cũ»); nút chính khác ⇒ hiện như cũ', () => {
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const head = html.slice(html.indexOf('<span class="rv-guests-acts">'), html.indexOf('</span>', html.indexOf("guestDialog('new')")) + 7);
  assert.match(head, /<g-button type="text" size="sm" icon="person_search" \(click\)="guestDialog\('pick'\)">/, '«Khách cũ» luôn hiện');
  assert.match(head, /@if \(roomPlan\.primary !== 'guestNew'\) \{\s*<g-button type="text" size="sm" icon="person_add" \(click\)="guestDialog\('new'\)">/, '«Khách mới» chữ chỉ khi KHÔNG phải nút chính');
  assert.equal((html.match(/guestDialog\('new'\)/g) ?? []).length, 1, 'không thêm đường mở hộp khách mới khác (nút chính đi qua runRoomOp)');
  // điều kiện dựa vào ĐÚNG kế hoạch nút của panel: chưa có khách ⇒ nút chính guestNew (ẩn nút chữ); có khách ⇒ nút chính khác (hiện)
  const block = { reason: 'x', fix: 'guestNew' };
  assert.equal(u.roomActionPlan({ status: 1, roomId: 301 }, () => true, (op) => (op === 'checkIn' ? block : null)).primary, 'guestNew');
  assert.equal(u.roomActionPlan({ status: 1, roomId: 301 }, () => true, () => null).primary, 'checkIn');
});

test('Vòng 8b: bảng «Chọn phòng» MỘT dòng mỗi loại phòng — «tên · n người» cùng dòng (sức chứa chữ mờ, title câu đầy đủ), cột ellipsis lõi (không xuống dòng) ⇒ dòng dense', () => {
  const html = code(raw(DIR, 'create', 'reservation-create-form.component.html'));
  const ts = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  const cell = html.slice(html.indexOf('<ng-template gSimpleCell="name" let-row>'), html.indexOf('</ng-template>', html.indexOf('<ng-template gSimpleCell="name" let-row>')));
  assert.ok(!/g-stack/.test(cell), 'không xếp hai dòng (g-stack) trong ô Loại phòng');
  // khoảng trắng giữa hai span bị Angular gộp mất (ảnh 23:30 «Standard đơn· 1 người») ⇒ &nbsp; nằm TRONG span thứ hai
  assert.match(cell, /<span class="g-text--strong">\{\{ row\.name \}\}<\/span><span class="g-text--sm g-text--muted">&nbsp;· \{\{ 'reservation\.create\.capacityShort' \| translate: \{ n: row\.capacity \} \}\}<\/span>/);
  assert.match(cell, /\[attr\.title\]="row\.name \+ ' · ' \+ \('reservation\.create\.capacityLine' \| translate: \{ n: row\.capacity \}\)"/);
  assert.match(ts, /\{ key: 'name', label: 'reservation\.create\.col\.roomType', ellipsis: true, cellTone: tone \}/, 'tên dài cắt «…» (g-cell-ellipsis), dòng không cao thêm');
  assert.match(html, /<g-simple-table \[columns\]="roomColumns" [^>]*\bdense\b/, 'dòng theo dense của lõi');
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation.create.capacityShort?.includes('{{n}}'), `${lang}: capacityShort`);
});

test('Vòng 8c: Tóm tắt — gợi ý ngắn «Chọn ít nhất 1 phòng…» là MỘT dòng chữ mờ có icon (không g-note — box chỉ cho cảnh báo dài); GIỮ dòng «Lưu trú» (lễ tân đọc báo giá)', () => {
  const html = code(raw(DIR, 'create', 'reservation-create-form.component.html'));
  // 2026-12-05 (UL34 — Validate = CHỈ lõi): chưa bấm Lưu ⇒ MỘT dòng chữ mờ có icon; bấm Lưu mà chưa chọn phòng (needRoomAlert) ⇒ hộp g-note--error kèm NOFIELD-OK
  // (lỗi của CẢ bảng chọn phòng, không thuộc một ô) — thay «cùng dòng đổi tông lỗi» (chữ lỗi tự vẽ).
  assert.match(html, /@if \(s\.rooms === 0\) \{\s*@if \(needRoomAlert\) \{\s*<div class="g-note g-note--error" role="alert"><mat-icon>error<\/mat-icon><span class="g-note__body">\{\{ 'reservation\.create\.sum\.needRoom' \| translate \}\}<\/span><\/div>\s*\} @else \{\s*<p class="g-cluster g-m-0 g-text--sm g-text--muted" role="status"><mat-icon class="g-icon-baseline" aria-hidden="true">info<\/mat-icon><span>\{\{ 'reservation\.create\.sum\.needRoom' \| translate \}\}<\/span><\/p>/);
  assert.match(raw(DIR, 'create', 'reservation-create-form.component.html'), /<!-- NOFIELD-OK: [^>]*-->\s*<div class="g-note g-note--error" role="alert"><mat-icon>error<\/mat-icon><span class="g-note__body">\{\{ 'reservation\.create\.sum\.needRoom'/, 'hộp lỗi «chưa chọn phòng» khai NOFIELD-OK');
  assert.ok(!/needRoomError|\[ngClass\]="needRoom/.test(html), 'không còn dòng chữ đổi tông lỗi');
  assert.match(html, /'reservation\.create\.sum\.stay' \| translate/, 'giữ dòng «Lưu trú» trong Tóm tắt');
  assert.match(html, /<div class="g-note g-note--warn" role="status"><mat-icon>price_check<\/mat-icon>/, 'cảnh báo thiếu giá (dài) vẫn là box warn');
});

test('Vòng 9 (dev 2026-12-04 «LUÔN ƯU TIÊN validate CHUẨN FORM») — hành vi: mỗi luật ⇒ ĐÚNG ô lỗi; «ĐT hoặc Email» trên CẢ HAI ô; tồn thật chặn Số phòng; ô lỗi đầu theo thứ tự Tab', async () => {
  const { mod: c } = await loadTs(join(DIR, 'reservation.create.util.ts'));
  const key = (e) => (e ? Object.keys(e)[0] : null);
  const msg = (e) => (e ? Object.values(e)[0].messageKey : null);
  // Điện thoại / Email (R-06-02-18…20 — cùng phoneError / emailError của luật máy chủ)
  assert.equal(msg(c.ordererPhoneIssue('eweqweweqwewqe324wqee', '')), 'reservation.create.err.phone', 'ảnh 28: chữ trong ô ĐT ⇒ ô ĐT đỏ');
  assert.equal(msg(c.ordererEmailIssue('34233243', '')), 'reservation.create.err.email', 'ảnh 29: email sai định dạng ⇒ ô Email đỏ dù ĐT trống');
  assert.equal(msg(c.ordererPhoneIssue('', '')), 'reservation.create.err.contact', 'thiếu cả hai ⇒ lỗi trên ô ĐT');
  assert.equal(msg(c.ordererEmailIssue('', '')), 'reservation.create.err.contact', '… VÀ trên ô Email');
  assert.equal(c.ordererPhoneIssue('', 'a@b.vn'), null, 'gõ email ⇒ ô ĐT hết lỗi «ĐT hoặc email»');
  assert.equal(c.ordererEmailIssue('', '0912345678'), null, 'gõ ĐT ⇒ ô Email hết lỗi');
  assert.equal(c.ordererPhoneIssue('+84 912-345-678', ''), null);
  // Giữ phòng đến: ct-datetime của lõi chỉ hiện khoá required ⇒ câu holdPast ở khoá required
  assert.deepEqual(c.holdUntilIssue(true, '2026-12-01T08:00', '2026-12-01T09:00'), { required: { messageKey: 'reservation.create.err.holdPast' } });
  assert.equal(c.holdUntilIssue(false, '2026-12-01T08:00', '2026-12-01T09:00'), null, 'không Tạm giữ ⇒ không kiểm');
  assert.equal(c.holdUntilIssue(true, '2026-12-02T08:00', '2026-12-01T09:00'), null);
  // Số giờ / Số phòng / Số người
  assert.equal(key(c.hoursIssue(1, 0)), 'hours');
  assert.equal(c.hoursIssue(0, 0), null, 'thuê ngày ⇒ ô Số giờ không kiểm');
  assert.equal(key(c.rowCountIssue(-1)), 'count');
  assert.equal(c.rowCountIssue(0), null);
  assert.equal(key(c.rowGuestsIssue(101, 1)), 'adults', '1 phòng 101 người ⇒ lỗi');
  assert.equal(c.rowGuestsIssue(104, 26), null, 'review #2: 26 phòng Family 104 người (4 / phòng) hợp lệ — luật MỖI PHÒNG, không phải tổng dòng');
  assert.equal(key(c.rowGuestsIssue(201, 2)), 'adults', '2 phòng 201 người ⇒ một phòng 101');
  assert.equal(c.rowGuestsIssue(2, 1), null);
  // Dev chốt 2026-12-04: phòng không đủ ⇒ KHÔNG tạo được — Số phòng > còn trống THẬT ⇒ lỗi trên ô «Chỉ còn n phòng»
  assert.deepEqual(c.rowCountOverIssue(4, 3), { countOver: { messageKey: 'reservation.create.err.countOver', params: { n: 3 } } });
  assert.equal(key(c.rowCountOverIssue(1, 0)), 'countNone', 'hết phòng ⇒ «Hết phòng trống»');
  assert.equal(key(c.rowCountOverIssue(1, -3)), 'countNone', 'đã vượt sẵn ⇒ không đặt thêm');
  assert.equal(c.rowCountOverIssue(3, 3), null);
  assert.equal(c.rowCountOverIssue(0, 0), null, 'chưa chọn ⇒ không lỗi');
  assert.equal(c.rowRoomMax(3, 10, 0), 3, 'trần stepper = còn trống thật (không cộng CF-16)');
  // Lỗi không gắn ô
  assert.equal(c.createFormLevelError({ systemDate: null, totalRooms: 1, maxRooms: 10 }), 'noSystemDate');
  assert.equal(c.createFormLevelError({ systemDate: 'x', totalRooms: 0, maxRooms: 10 }), 'lines');
  assert.equal(c.createFormLevelError({ systemDate: 'x', totalRooms: 11, maxRooms: 10 }), 'limit');
  assert.equal(c.createFormLevelError({ systemDate: 'x', totalRooms: 2, maxRooms: 10 }), null);
  // Ô lỗi ĐẦU theo thứ tự Tab
  const bad = new Set(['paymentId', 'ordererEmail', 'partnerId']);
  assert.equal(c.firstInvalidField(c.CREATE_FIELD_ORDER, (f) => bad.has(f)), 'partnerId');
  assert.equal(c.firstInvalidField(c.CREATE_FIELD_ORDER, () => false), null);
  // «Còn trống» không số âm
  assert.deepEqual(c.availableView(-3, 4), { shown: 0, total: 4, over: 3, none: true }, '«0 / 4 · vượt 3»');
  assert.deepEqual(c.availableView(0, 4), { shown: 0, total: 4, over: 0, none: true }, '«0 / 4 · hết phòng»');
  assert.deepEqual(c.availableView(2, 4), { shown: 2, total: 4, over: 0, none: false });
});

test('Vòng 9 + review 2026-12-04 — nối dây hộp Tạo đơn: validator trên TỪNG ô (câu nghiệp vụ riêng), KHÔNG hộp g-note--error cho lỗi thuộc ô; lỗi máy chủ KHÔNG gắn ô ở CHÂN hộp; bấm Lưu đánh dấu mọi ô + con trỏ ĐÚNG dòng lỗi; nút Lưu không khoá vì lỗi', () => {
  const ts = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  const html = code(raw(DIR, 'create', 'reservation-create-form.component.html'));
  // 1. validator của ô (luật = hàm thuần, test hành vi ở reservation-create-review.test.mjs)
  assert.match(ts, /ordererPhone: \['', \(ctl: AbstractControl\) => ordererPhoneIssue\(ctl\.value, this\.form\?\.get\('ordererEmail'\)\?\.value\)\]/);
  assert.match(ts, /ordererEmail: \['', \(ctl: AbstractControl\) => ordererEmailIssue\(ctl\.value, this\.form\?\.get\('ordererPhone'\)\?\.value\)\]/);
  assert.match(ts, /ordererPhone: \(\) => this\.form\.get\('ordererEmail'\)\?\.updateValueAndValidity\(\{ emitEvent: false \}\),\s*ordererEmail: \(\) => this\.form\.get\('ordererPhone'\)\?\.updateValueAndValidity\(\{ emitEvent: false \}\),/, 'gõ một ô ⇒ chạy lại kiểm ô kia');
  assert.match(ts, /paymentId: \[null, \[Validators\.required, \(ctl: AbstractControl\) => \(positiveId\(ctl\.value\) \? null : createFieldError\('payment', 'required'\)\)\]\]/, 'review #15: Thanh toán — câu nghiệp vụ riêng (giữ dấu *)');
  assert.match(ts, /ordererFullName: \['', \[Validators\.required, \(ctl: AbstractControl\) => \(cleaned\(ctl\.value\) === null \? createFieldError\('name', 'required'\) : null\), Validators\.maxLength\(100\)\]\]/, 'review #15: Họ tên — câu riêng');
  assert.match(ts, /stayHours: \[1, \(ctl: AbstractControl\) => hoursIssue\(this\.rentalType, ctl\.value\)\]/);
  assert.match(ts, /guests: \[0, \(ctl: AbstractControl\) => rowGuestsIssue\(ctl\.value, ctl\.parent\?\.get\('count'\)\?\.value\)\]/, 'review #2: ô Người kiểm MỖI PHÒNG theo số phòng của dòng');
  assert.match(ts, /\(ctl: AbstractControl\) => rowCountOverIssue\(ctl\.value, row\.stock \? row\.stock\.available : null\),\s*\(ctl: AbstractControl\) => this\.rowPriceError\(row, ctl\.value\),/, 'review #6: dòng thiếu giá = validator của dòng');
  // 2026-12-05 (UL34): câu đủ theo quyền giá tay nằm trong lỗi của ô (messageKey) — ct-stepper lõi tự hiện, không chữ lỗi tự vẽ
  assert.match(ts, /const issue = rowPriceIssue\(value, this\.rentalType, this\.price\(row\)\.kind, row\.manualOpen\);\s*return issue && !this\.canManualPrice \? createFieldError\('priceMissingNoManual', 'priceMissing'\) : issue;/);
  assert.match(ts, /row\.quoteMissing = [\s\S]*?;\s*this\.revalidateCount\(row\);/, 'tồn / giá mới ⇒ chạy lại luật dòng (SAU khi gắn báo giá)');
  assert.match(ts, /if \(count\.invalid\) count\.markAsTouched\(\);/);
  assert.ok(!/overbookLimitExceeded|overbookingLimit|overbookCount|overbook\(row\)/.test(ts + html), 'bỏ hẳn đường «đặt vượt» (review #18)');
  // 2. không hộp cho lỗi thuộc ô — chỉ còn: chưa có ngày hệ thống · vượt trần CF-10 · dải lỗi máy chủ ở CHÂN hộp
  assert.ok(!/errorAt|errorKey|revealError/.test(ts + html), 'không còn đường «một lỗi đầu ⇒ hộp»');
  assert.equal([...html.matchAll(/g-note--error/g)].length, 4, 'chỉ 4 chỗ: chưa có ngày hệ thống · vượt trần CF-10 · dải chân hộp · «chưa chọn phòng» sau khi bấm Lưu (NOFIELD — 2026-12-05)');
  const content = html.slice(html.indexOf('<mat-dialog-content>'), html.indexOf('</mat-dialog-content>'));
  assert.ok(!/topNote/.test(content), 'review #8: dải lỗi máy chủ KHÔNG ở đầu nội dung (không đẩy khối)');
  assert.match(html, /<mat-dialog-actions align="end">[\s\S]*@if \(topNote\) \{\s*<div class="g-note g-flex-1"/, 'dải lỗi máy chủ ở chân hộp, trái cụm nút');
  assert.match(html, /@if \(roomsLimitKey; as key\) \{\s*<div class="g-note g-note--error" role="alert" data-note="limit">/, '#120 A4: hộp vượt trần là đích cuộn khi bấm Đặt phòng');
  assert.ok(!/data-warn="orderer"/.test(html), 'không hộp cuối khối Người đặt');
  // 2026-12-05 (UL34 — Validate = CHỈ lõi): lỗi ô Số phòng / Số người do ct-stepper của LÕI tự hiện (trong bảng: viền đỏ + tooltip — không chèn dòng, review #8); không chữ / icon lỗi tự vẽ
  assert.ok(!/rowError\(|g-text--error" role="alert" \[matTooltip\]="ge\./.test(html), 'không còn câu lỗi dòng tự vẽ');
  assert.ok(!/rowError\(/.test(ts), 'không còn getter câu lỗi dòng');
  assert.ok(!/\[style\.visibility\]/.test(html), 'review #24: chỗ dành sẵn = lớp lõi is-invisible');
  // 3. bấm Lưu: mọi ô touched, con trỏ tới ĐÚNG dòng lỗi (review #19), không khoá nút
  // 2026-12-05 (UL31 — Validate = CHỈ lõi): không cờ attempted, không vòng tìm ô lỗi đầu tự viết — lõi focusFirstInvalid nhảy tới ô lỗi ĐẦU theo DOM (kể cả ô của dòng bảng)
  assert.match(ts, /private async validateAll\(\): Promise<boolean> \{\s*this\.form\.get\('holdUntil'\)\?\.updateValueAndValidity\(\{ emitEvent: false \}\);/);
  assert.match(ts, /if \(this\.form\.invalid \|\| this\.rows\.some\(\(r\) => r\.form\.invalid\)\) \{ await this\.revealFieldErrors\(\); return false; \}/);
  assert.match(ts, /private revealFieldErrors\(\): Promise<void> \{\s*return revealInvalidFields\(\[this\.form, \.\.\.this\.rows\.map\(\(row\) => row\.form\)\], this\.host, this\.cdr, this\.destroyed\);/, '#117: một hàm chung revealInvalidFields (write-base) — form + từng dòng bảng');
  assert.ok(!/\battempted\b|firstInvalidField|focusFirstInvalidRow/.test(ts), 'bỏ cờ attempted + vòng nhảy ô tự viết');
  assert.match(ts, /this\.focusAt\(\x60\[data-row="\$\{roomTypeId\}"\] \[data-field="\$\{control\}"\]\x60, true, 0\);/, 'con trỏ theo data-row của dòng');
  assert.match(html, /<span \[attr\.data-row\]="row\.roomTypeId">\s*<ct-stepper data-field="count"/);
  assert.match(ts, /if \(!\(await this\.validateAll\(\)\)\) return;/);
  assert.ok(!/\[disabled\]="[^"]*(errorKey|invalid)/.test(html), 'nút Lưu KHÔNG khoá vì lỗi (bấm để thấy lỗi)');
  // 4. lỗi máy chủ có field ⇒ đúng ô (ánh xạ thuần createServerTarget — review #5 / #6) + khung chung các hộp ghi
  assert.match(ts, /if \(this\.applyServerTarget\(createServerTarget\(sent\.outcome\.code, sent\.outcome\.field, this\.rentalType, d\.lines\), sent\.outcome\.message\)\) return;/);
  assert.match(code(raw(DIR, 'reservation.write-base.ts')), /if \(sent\.outcome\.field && placeServerFieldError\(this\.form, this\.serverFieldName\(sent\.outcome\.field\), sent\.outcome\.message\)\) return \{ done: false, kind, saved \};/);
  // 5. khoá ô qua options.disabled (review #4) — KHÔNG control.disable() / enable() gọi tay ở dòng bảng
  assert.ok(!/(?:guests|count)\.(?:disable|enable)\(/.test(ts), 'không khoá ô dòng bằng control.disable() (lõi bật lại ở ngOnChanges)');
  assert.match(ts, /const locks = rowLocks\(row\.form\.get\('count'\)\?\.value, row\.stock \? row\.stock\.available : null\);\s*const count = withDisabled\(row\.options\.count, locks\.count\);\s*const guests = withDisabled\(row\.options\.guests, locks\.guests\);\s*if \(count !== row\.options\.count \|\| guests !== row\.options\.guests\) row\.options = \{ \.\.\.row\.options, count, guests \};/);
  // ảnh 29: gợi ý Họ tên · Còn trống · nhãn nút · stepper trần theo dòng
  assert.ok(!/hint\.orderer'/.test(html) && /data-field="ordererFullName"[^>]*\[labelTooltip\]="'reservation\.create\.hint\.ordererName' \| translate"/.test(html), 'bỏ gợi ý «Tên hoặc SĐT»');
  assert.match(html, /\[max\]="maxCount\(row\)" \[digits\]="countDigits"/);
  assert.match(html, /\[max\]="guestsMaxOf\(row\)" \[digits\]="guestsDigits"/, 'review #2: trần ô Người = số phòng × 100');
  assert.match(html, /'reservation\.create\.availableOver' \| translate: \{ over: av\.over \}/);
  assert.match(html, /'reservation\.create\.overbookedTip' \| translate: \{ n: av\.over, total: av\.total \}/, 'tổng số phòng nằm ở chú thích, ô chỉ ghi chữ ngắn (dev 2026-12-31)');
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json')).reservation.create;
  assert.equal(vi.saveClose, 'Đặt phòng');
  assert.equal(vi.saveOpen, 'Đặt phòng & mở đơn', 'nhãn nói đúng hành vi: lưu rồi mở hộp chi tiết đơn vừa tạo (onCreated(id, true))');
  for (const lang of ['vi', 'en']) {
    const c = JSON.parse(raw(DIR, 'i18n', lang + '.json')).reservation.create;
    for (const k of ['countOver', 'countNone', 'priceMissing', 'priceMissingNoManual', 'stayTooLong', 'name', 'payment']) assert.ok(c.err[k]?.trim(), lang + ': err.' + k);
    assert.deepEqual(Object.keys(c.rowErr), ['manualPrice'], lang + ': #117 chỉ còn rowErr.manualPrice (html dùng); 6 câu ngắn cũ của rowErrorView đã bỏ cùng hàm');
    assert.ok(c.rowErr.manualPrice?.trim(), lang + ': rowErr.manualPrice');
    for (const k of ['availableOver', 'availableNone', 'overbookedTip', 'holdAfterCheckIn', 'noCreateRole', 'customerHitsCount', 'sysDateTip']) assert.ok(c[k]?.trim(), lang + ': ' + k);
    assert.ok(c.hint.ordererName?.trim() && c.hint.orderer === undefined, lang + ': hint.ordererName');
  }
  // hộp giá tay: validator, không hộp
  const dlg = code(raw(DIR, 'create', 'reservation-manual-price-dialog.component.html'));
  assert.ok(!/g-note--error|errorKey/.test(dlg));
});

test('Vòng 10 (BE decisions #95 «không đặt vượt»): HET_PHONG gắn vào ĐÚNG ô — Tạo đơn (Số phòng của MỌI dòng thiếu + làm mới tồn), Thêm / Sửa phòng-đơn (Loại phòng · Ngày nhận · Ngày trả / Số giờ), đổi loại phòng (ô mới + xem trước)', async () => {
  const { mod: c } = await loadTs(join(DIR, 'reservation.create.util.ts'));
  // ánh xạ thuần
  const rows = [{ roomTypeId: 3 }, { roomTypeId: 5 }, { roomTypeId: 7 }];
  const shortages = [
    { lineIndex: 0, field: 'Lines[0].Count', roomTypeId: 5, requested: 3, available: 1, message: 'Loại Deluxe chỉ còn 1 phòng trống từ 01/12 đến 02/12' },
    { lineIndex: 1, field: 'Lines[1].Count', roomTypeId: 7, requested: 2, available: 0, message: 'Loại Suite chỉ còn 0 phòng trống từ 01/12 đến 02/12' },
    { lineIndex: 2, field: 'Lines[2].Count', roomTypeId: 99, requested: 1, available: 0, message: 'loại đã biến mất' },
  ];
  assert.deepEqual(c.stockShortageTargets(shortages, rows), [{ row: 1, message: shortages[0].message }, { row: 2, message: shortages[1].message }], 'mỗi loại thiếu ⇒ ô Số phòng của dòng đó, câu của mục');
  assert.deepEqual(c.stockShortageTargets(null, rows), []);
  assert.equal(c.NO_ROOMS_CODE, 'HET_PHONG');
  assert.equal(c.roomServerField('CheckOutTime', false), 'stayTo', 'EditRoom gia hạn ⇒ ô Ngày trả');
  assert.equal(c.roomServerField('CheckOutTime', true), 'stayHours', 'thêm phòng thuê giờ ⇒ ô Số giờ');
  assert.equal(c.roomServerField('CheckInTime', false), 'stayFrom');
  assert.equal(c.roomServerField('RoomTypeId', false), 'RoomTypeId', 'AddRoom ⇒ ô roomTypeId (lõi hạ chữ đầu)');
  assert.equal(c.sensitiveServerField('RoomTypeId'), 'target', 'ChangeRoomType ⇒ ô Loại phòng mới');
  assert.equal(c.sensitiveServerField('Reason'), 'Reason');
  // nối dây
  const create = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  assert.match(create, /if \(sent\.outcome\.code === NO_ROOMS_CODE && this\.applyStockShortages\(result\?\.stockShortages\)\) return;/, 'HET_PHONG xử lý TRƯỚC đường field chung (field Lines[i].Count không phải tên ô)');
  assert.match(create, /for \(const t of targets\) this\.setRowServerError\(this\.rows\[t\.row\], 'count', t\.message\);/, 'lỗi máy chủ lên ô Số phòng của MỌI dòng thiếu (câu ngắn «Không đủ phòng» + câu đủ ở tooltip — review #8)');
  assert.match(create, /private setRowServerError\(row: CreateRoomRowVm, control: 'count' \| 'guests' \| 'manualPrice', message: string\): void \{\s*placeServerFieldError\(row\.form, control, message\);\s*\}/, '#115: lỗi máy chủ của dòng bằng bộ LÕI (không setErrors tay)');
  assert.doesNotMatch(create, /\.setErrors\(/, '#115: hộp Tạo đơn không setErrors tay');
  assert.match(create, /this\.reload\$\.next\(true\);/, 'làm mới tồn của bảng');
  const base = code(raw(DIR, 'reservation.write-base.ts'));
  assert.match(base, /protected serverFieldName\(field: string\): string \{ return field; \}/);
  assert.match(code(raw(DIR, 'room', 'reservation-room-form.component.ts')), /protected override serverFieldName\(field: string\): string \{ return roomServerField\(field, this\.mode === 'add' && this\.rentalType === RENTAL\.Hour\); \}/);
  const sens = code(raw(DIR, 'sensitive', 'reservation-sensitive-form.component.ts'));
  assert.match(sens, /protected override serverFieldName\(field: string\): string \{ return sensitiveServerField\(field\); \}/);
  assert.match(sens, /\(c\) => \(this\.stockIssue && this\.stockIssue\.target === c\.value \? \{ server: this\.stockIssue\.message \} : null\)/, 'stockError xem trước ⇒ lỗi trên ô Loại phòng mới');
  assert.match(sens, /this\.stockIssue = this\.mode === 'roomType' && p\?\.stockError \? \{ target: this\.form\.get\('target'\)\?\.value, message: p\.stockError \} : null;/);
  assert.ok(!/p\.stockWarning|p\.stockError \}\)/.test(sens), 'bỏ dòng ảnh hưởng «Vượt n phòng» / lỗi tồn ở danh sách ảnh hưởng');
  // DTO FE ⇔ BE
  const model = raw(DIR, 'reservation.command.model.ts');
  const be = raw(BE, 'Application', 'DTO', 'ReservationStockShortageDTO.cs');
  assert.deepEqual(ifaceFields(model, 'ReservationStockShortageDTO'), props(be), 'ReservationStockShortageDTO FE ⇔ BE');
  assert.match(raw(BE, 'Application', 'DTO', 'ReservationSaveResultDTO.cs'), /List<ReservationStockShortageDTO>\? StockShortages/);
  assert.match(model, /stockShortages\?: ReservationStockShortageDTO\[\] \| null/);
  // spec
  assert.ok(!/CF-10 \/ CF-16\)/.test(raw(ROOT, '..', '_contracts', 'modules', 'Reservation', 'screens.yaml')), 'screens.yaml: trần Số phòng không còn CF-16');   // ROOT (không DIR — DIR là bản sao khi chạy đột biến)
});
