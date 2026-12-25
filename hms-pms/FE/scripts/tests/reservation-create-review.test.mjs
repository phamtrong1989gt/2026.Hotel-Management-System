// =============================================================================
// reservation-create-review.test.mjs — HÀNH VI các hàm thuần sửa theo review độc lập hộp «Tạo đơn» 2026-12-04 (_contracts/modules/Reservation/review-tao-don-2026-12-04.md,
// review #12: thay test regex chuỗi bằng test hành vi). Mỗi khối ghi số mục review:
//   #2 Số người ≤ 100 MỖI PHÒNG (khớp phần chia của rowsToDraftLines — so trên MỌI cặp người × phòng nhỏ) · trần ↑ theo dòng · số chữ số chung;
//   #4 khoá ô qua options.disabled (rowLocks + withDisabled: cùng trạng thái ⇒ CÙNG đối tượng, khác ⇒ đối tượng MỚI — ct-* lõi chỉ chạy lại khi tham chiếu đổi);
//   #5 / #6 ánh xạ trường máy chủ ⇒ ô (dòng lệnh i ⇒ dòng bảng theo loại phòng, kể cả khi một dòng bảng tách hai dòng lệnh) · dòng thiếu giá = lỗi dòng;
//   (#8 câu lỗi dòng NGẮN + câu đủ: hàm `rowErrorView` BỎ ở #117 — ô lõi tự hiện `messageKey`) · #16 quá 366 ngày · #17 giữ phòng sau ngày nhận · #21 NET · #7 badge ngày hệ thống DÙNG CHUNG · #13 nhóm chỉ tên.
//   Đột biến đã chạy (bản sao ngoài git qua RESERVATION_FE_DIR, xem STATE): M1 rowGuestsIssue chia cho 1 (luật TỔNG cũ) · M2 rowLocks bỏ khoá Người ·
//   M3 withDisabled luôn trả đối tượng mới · M4 createServerTarget lấy dòng lệnh CUỐI thay dòng i · M5 rowPriceIssue bỏ điều kiện giá tay · M6 stayTooLong ≥ thay >
//   · M7 (rowErrorView bỏ nhánh quyền giá tay — hàm đã bỏ ở #117) · M8 systemDayText bỏ năm — kết quả 2026-12-04: M1 2 · M2 1 · M3 1 · M4 2 · M5 1 · M6 1 · M7 1 · M8 1 ca đỏ (8 / 8 bắt được).
//   Chạy: `node --test scripts/tests/reservation-create-review.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { readFileSync } from './_component-source.mjs';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
let u;
let d;
let ui;
const cleanups = [];

before(async () => {
  const create = await loadTs(join(DIR, 'reservation.create.util.ts'));
  const detail = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  const uiUtil = await loadTs(join(DIR, 'reservation.ui.util.ts'));
  u = create.mod;
  d = detail.mod;
  ui = uiUtil.mod;
  cleanups.push(create.cleanup, detail.cleanup, uiUtil.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const key = (e) => (e ? Object.keys(e)[0] : null);

test('#2 Số người ≤ 100 MỖI PHÒNG: 26 phòng Family 104 người hợp lệ; luật ô KHỚP phần chia gửi máy chủ (rowsToDraftLines) trên mọi cặp người × phòng', () => {
  assert.equal(u.rowGuestsIssue(104, 26), null, 'ảnh review: 26 phòng Family 104 người bị chặn sai ở luật cũ');
  assert.equal(u.rowGuestsIssue(2600, 26), null, '100 người × 26 phòng = trần');
  assert.equal(key(u.rowGuestsIssue(2601, 26)), 'adults', 'một phòng 101 người');
  assert.equal(key(u.rowGuestsIssue(101, 1)), 'adults');
  assert.equal(u.rowGuestsIssue(100, 0), null, 'số phòng 0 (ô khoá) ⇒ chia cho 1');
  assert.equal(key(u.rowGuestsIssue(-1, 3)), 'adults');
  assert.equal(key(u.rowGuestsIssue(2.5, 3)), 'adults');
  assert.equal(u.rowGuestsIssue('', 3), null, 'trống hợp lệ');
  assert.equal(u.rowGuestsIssue(null, 3), null);
  // Luật ô ⇔ dòng lệnh: ô hợp lệ ⇔ MỌI dòng lệnh có adults ≤ 100 (máy chủ ValidateCreate: Adults 0…100 mỗi dòng)
  for (let count = 1; count <= 6; count++) {
    for (let guests = 0; guests <= 620; guests += 7) {
      const lines = u.rowsToDraftLines([{ roomTypeId: 5, count, guests, manualOpen: false, manualPrice: null, manualPriceReason: '' }]);
      const serverOk = lines.every((l) => l.adults >= 0 && l.adults <= 100);
      assert.equal(u.rowGuestsIssue(guests, count) === null, serverOk, `người ${guests} / phòng ${count}`);
      assert.equal(lines.reduce((s, l) => s + l.count * l.adults, 0), guests, 'tổng người gửi đi giữ nguyên');
    }
  }
  assert.equal(u.MAX_GUESTS_PER_ROOM, 100);
  assert.equal(u.guestsRowMax(26), 2600, 'trần ↑ của dòng = số phòng × 100');
  assert.equal(u.guestsRowMax(0), 100);
  assert.equal(u.guestsColumnDigits(10), 3, 'số chữ số CHUNG = 100 × CF-10, trần 3 (bề rộng ô vừa cột 9.5rem)');
  assert.equal(u.guestsColumnDigits(1), 3);
  assert.equal(u.guestsColumnDigits(null), 3);
});

test('#4 Khoá ô của dòng: Số người khoá khi Số phòng 0; Số phòng khoá khi hết phòng mà chưa chọn (còn số ⇒ mở để giảm); options MỚI chỉ khi trạng thái đổi', () => {
  assert.deepEqual(u.rowLocks(0, 5), { count: false, guests: true }, 'chưa chọn phòng ⇒ Người khoá');
  assert.deepEqual(u.rowLocks(2, 5), { count: false, guests: false });
  assert.deepEqual(u.rowLocks(0, 0), { count: true, guests: true }, 'hết phòng + chưa chọn ⇒ Số phòng khoá');
  assert.deepEqual(u.rowLocks(0, -3), { count: true, guests: true }, 'đã đặt vượt từ trước');
  assert.deepEqual(u.rowLocks(2, 0), { count: false, guests: false }, 'hết phòng nhưng đang chọn ⇒ MỞ để giảm');
  assert.deepEqual(u.rowLocks(0, null), { count: true, guests: true }, 'loại không còn trong tồn');
  assert.deepEqual(u.rowLocks('x', 3), { count: false, guests: true }, 'ô sai ⇒ coi như 0');
  // withDisabled: ct-* lõi (ct-form-control-base.initOptions) đặt lại disable() / enable() theo options.disabled ở ngOnChanges ⇒ PHẢI đổi tham chiếu khi đổi trạng thái
  const base = { key: 'guests', label: '', min: 0 };
  const locked = ui.withDisabled(base, true);
  assert.notEqual(locked, base, 'khoá ⇒ đối tượng MỚI (ngOnChanges chạy)');
  assert.equal(locked.disabled, true);
  assert.equal(locked.key, 'guests', 'giữ mọi trường khác');
  assert.equal(base.disabled, undefined, 'không sửa đối tượng cũ');
  assert.equal(ui.withDisabled(locked, true), locked, 'cùng trạng thái ⇒ CÙNG đối tượng (không dựng lại ô đang gõ)');
  const open = ui.withDisabled(locked, false);
  assert.notEqual(open, locked);
  assert.equal(open.disabled, false);
  assert.equal(ui.withDisabled(base, false), base, 'chưa khoá + mở ⇒ giữ');
  assert.equal(ui.withDisabled(null, true), null);
  // Mô phỏng vòng đời: chuỗi đổi số phòng 0 → 2 → 0 cho đúng chuỗi tham chiếu (mỗi lần đổi trạng thái ⇒ một tham chiếu mới)
  let options = { count: { key: 'count' }, guests: { key: 'guests' } };
  const seen = [];
  for (const c of [0, 0, 2, 3, 0]) {
    const l = u.rowLocks(c, 4);
    const g = ui.withDisabled(options.guests, l.guests);
    if (g !== options.guests) { options = { ...options, guests: g }; seen.push(g.disabled); }
  }
  assert.deepEqual(seen, [true, false, true], 'khoá → mở → khoá, mỗi lần đổi đúng một lần');
});

test('#6 Dòng đang chọn thiếu giá khi thuê ngày ⇒ lỗi dòng «Chưa có giá»; giá tay / thuê giờ / chưa chọn ⇒ không lỗi', () => {
  assert.deepEqual(u.rowPriceIssue(2, 0, 'missing', false), { priceMissing: { messageKey: 'reservation.create.err.priceMissing' } });
  assert.equal(u.rowPriceIssue(2, 0, 'missing', true), null, 'đã nhập giá tay');
  assert.equal(u.rowPriceIssue(0, 0, 'missing', false), null, 'chưa chọn phòng');
  assert.equal(u.rowPriceIssue(2, 1, 'missing', false), null, 'thuê giờ (máy chủ báo THIEU_MOC_GIO)');
  for (const kind of ['flat', 'from', 'none', 'noGroup', 'hour']) assert.equal(u.rowPriceIssue(2, 0, kind, false), null, kind);
  // gắn với priceView thật
  assert.equal(key(u.rowPriceIssue(1, 0, u.priceView(0, [{ date: '2026-12-01', price: null }], false, true).kind, false)), 'priceMissing', 'một đêm thiếu giá');
  assert.equal(u.rowPriceIssue(1, 0, u.priceView(0, [{ date: '2026-12-01', price: 900 }], false, true).kind, false), null);
});

test('#5 / #6 Trường lỗi máy chủ ⇒ ô: dòng lệnh i ⇒ DÒNG BẢNG theo loại phòng (một dòng bảng có thể là hai dòng lệnh)', () => {
  // Hai loại: loại 5 có 3 phòng 7 người (chia 3 / 2 / 2 ⇒ HAI dòng lệnh), loại 9 một phòng
  const rows = [
    { roomTypeId: 5, count: 3, guests: 7, manualOpen: false, manualPrice: null, manualPriceReason: '' },
    { roomTypeId: 9, count: 1, guests: 2, manualOpen: false, manualPrice: null, manualPriceReason: '' },
  ];
  const lines = u.rowsToDraftLines(rows);
  assert.deepEqual(lines.map((l) => l.roomTypeId), [5, 5, 9], 'dòng lệnh: loại 5 tách hai');
  assert.deepEqual(u.createServerTarget('THIEU_GIA', 'Lines[2].Count', 0, lines), { kind: 'row', roomTypeId: 9, control: 'count' }, 'dòng lệnh 2 = loại 9 (KHÔNG phải dòng bảng 2)');
  assert.deepEqual(u.createServerTarget('ERR', 'Lines[1].Adults', 0, lines), { kind: 'row', roomTypeId: 5, control: 'guests' });
  assert.deepEqual(u.createServerTarget('ERR', 'Lines[0].ManualPriceReason', 0, lines), { kind: 'row', roomTypeId: 5, control: 'manualPrice' });
  assert.deepEqual(u.createServerTarget('ERR', 'CheckInTime', 0, lines), { kind: 'form', field: 'stayFrom' });
  assert.deepEqual(u.createServerTarget('ERR', 'CheckOutTime', 0, lines), { kind: 'form', field: 'stayTo' });
  assert.deepEqual(u.createServerTarget('ERR', 'CheckOutTime', 1, lines), { kind: 'form', field: 'stayHours' });
  assert.deepEqual(u.createServerTarget('ERR', 'HoldUntil', 0, lines), { kind: 'form', field: 'holdUntil' });
  assert.deepEqual(u.createServerTarget('ERR', 'DepositServiceId', 0, lines), { kind: 'form', field: 'depositServiceId' });
  assert.deepEqual(u.createServerTarget('ERR', 'Lines[3].Count', 0, lines), { kind: 'lines' });
  assert.deepEqual(u.createServerTarget('ERR', 'Lines[0].Count', 0, [{ roomTypeId: null }]), { kind: 'lines' }, 'dòng lệnh không có loại hợp lệ ⇒ không đoán');
});

test('#16 quá 366 ngày ⇒ lỗi ô Ngày trả (khớp ReservationRules.StayTooLong, so PHẦN NGÀY) · #17 Giữ phòng đến SAU ngày nhận ⇒ cảnh báo mềm', () => {
  assert.equal(u.MAX_STAY_NIGHTS, 366);
  assert.equal(u.stayTooLong('2026-01-01', '2027-01-02'), false, '366 ngày ⇒ được');
  assert.equal(u.stayTooLong('2026-01-01', '2027-01-03'), true, '367 ngày ⇒ lỗi');
  assert.equal(u.stayTooLong(new Date(2026, 0, 1, 23, 0), '2027-01-02T01:00'), false, 'giờ không tính');
  assert.equal(u.stayTooLong('2028-01-01', '2029-01-02'), true, 'năm nhuận: 2028 có 366 ngày ⇒ 367');
  assert.equal(u.stayTooLong(null, '2027-01-03'), false);
  assert.equal(u.holdAfterCheckIn(true, '2026-12-03T10:00', '2026-12-02T14:00'), true);
  assert.equal(u.holdAfterCheckIn(true, '2026-12-02T20:00', '2026-12-02T14:00'), false, 'cùng ngày nhận ⇒ không cảnh báo');
  assert.equal(u.holdAfterCheckIn(false, '2026-12-09T10:00', '2026-12-02T14:00'), false, 'không tạm giữ');
  assert.equal(u.holdAfterCheckIn(true, null, '2026-12-02T14:00'), false);
});

test('#21 Tổng ước tính NET: mọi đêm có giá của dòng đang chọn đều NET; giá tay luôn NET; dòng chưa chọn không tính', () => {
  assert.equal(u.selectedNightsNet([{ count: 1, manualOpen: false, nights: [{ isNET: true }, { isNET: null }] }]), true, 'thiếu cờ ⇒ coi như NET (máy chủ cũ)');
  assert.equal(u.selectedNightsNet([{ count: 1, manualOpen: false, nights: [{ isNET: true }, { isNET: false }] }]), false);
  assert.equal(u.selectedNightsNet([{ count: 1, manualOpen: true, nights: [{ isNET: false }] }]), true, 'giá tay luôn NET (R-06-02-13)');
  assert.equal(u.selectedNightsNet([{ count: 0, manualOpen: false, nights: [{ isNET: false }] }]), true, 'dòng chưa chọn');
});

test('#7 Badge «Ngày HT» DÙNG CHUNG hộp chi tiết / Tạo đơn: «thứ dd/MM/yyyy»; #13 Nhóm đối tác CHỈ tên ở hộp Tạo đơn', () => {
  const dow = (i) => ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'][i];
  assert.equal(d.systemDayText('2026-12-01T00:00:00', dow), 'T3 01/12/2026', 'ví dụ dev: T3 01/12/2026');
  assert.equal(d.systemDayText('2026-12-06', dow), 'CN 06/12/2026');
  assert.equal(d.systemDayText(null, dow), null);
  assert.equal(d.systemDayText('x', dow), null);
  const rows = [{ id: 1, code: 'KHACH_LE', name: 'Khách lẻ' }, { id: 2, code: 'OTA', name: null }, { id: 3, code: 'X', name: 'Ngừng', status: false }];
  assert.deepEqual(ui.partnerGroupChoices(rows, 'name'), [{ id: 1, name: 'Khách lẻ' }, { id: 2, name: 'OTA' }], 'không «KHACH_LE · …»; tên trống ⇒ mã; Ngừng bỏ');
  assert.deepEqual(ui.partnerGroupChoices(rows), [{ id: 1, name: 'KHACH_LE · Khách lẻ' }, { id: 2, name: 'OTA' }], 'mặc định giữ «Mã · Tên» cho hộp khác (Đổi nhóm)');
});

test('Bề rộng cột: Số phòng đủ stepper + câu ngắn cùng hàng, Loại phòng còn ≥ 200 px trong cột trái ≈ 780 px', () => {
  const fixed = u.fixedColumnsPx(u.CREATE_COLUMN_WIDTHS);
  assert.ok(780 - fixed >= 200, `còn ${780 - fixed} px`);
  assert.ok(parseFloat(u.CREATE_COLUMN_WIDTHS.count) * 16 >= 170, 'stepper sm (~86 px) + «Chưa có giá» (~70 px) + khoảng cách');
});

test('#103 (ĐỔI 2026-12-04 theo dev — thay #98) Thuê NGÀY: giờ MẶC ĐỊNH từ CẤU HÌNH, CHO CHỌN TAY — ô giờ mở (Tạo đơn + Thêm / Sửa phòng-đơn), giờ chuẩn, đổi ngày không ghi đè giờ đã chọn', () => {
  assert.deepEqual(u.standardTimes('13:00', '11:00'), { timeIn: '13:00', timeOut: '11:00' });
  assert.deepEqual(u.standardTimes(null, ''), { timeIn: '14:00', timeOut: '12:00' }, 'thiếu ⇒ 14:00 / 12:00 (khớp BE StandardTimes)');
  assert.deepEqual(u.standardTimes('25:00', 'x'), { timeIn: '14:00', timeOut: '12:00' }, 'sai ⇒ mặc định');
  assert.deepEqual(u.stayTimeLocks(0), { stayFrom: false, timeIn: false, timeOut: false }, 'thuê ngày ⇒ hai ô giờ MỞ (#103)');
  assert.deepEqual(u.stayTimeLocks(1), { stayFrom: false, timeIn: false, timeOut: false }, 'thuê giờ ⇒ Giờ nhận nhập được');
  assert.deepEqual(u.stayTimeLocks(0, true), { stayFrom: true, timeIn: true, timeOut: false }, 'đã Check-in ⇒ Ngày nhận + Giờ nhận khoá, Giờ trả chọn được');
  assert.deepEqual(u.stayTimeLocks(1, true), { stayFrom: true, timeIn: true, timeOut: false }, 'giờ + đã Check-in ⇒ Giờ trả vẫn sửa được');
  // Sửa phòng-đơn thuê ngày (#103): ô giờ có giá trị ⇒ GIỮ (đổi ngày không ghi đè); ô trống ⇒ ngày giữ ⇒ giờ đang lưu, đổi ngày ⇒ giờ chuẩn (khớp BE EditStamp khi thiếu giờ)
  assert.equal(u.editDayTime(0, new Date(2026, 11, 3), '15:30', '2026-12-01T13:00:00', '14:00'), null, 'đã có giờ (người dùng chọn) ⇒ không ghi đè khi đổi ngày');
  assert.equal(u.editDayTime(0, '2026-12-01', null, '2026-12-01T13:00:00', '14:00'), '13:00', 'ô trống, ngày không đổi ⇒ giờ đang lưu');
  assert.equal(u.editDayTime(0, new Date(2026, 11, 3), '', '2026-12-01T13:00:00', '14:00'), '14:00', 'ô trống, đổi ngày ⇒ giờ chuẩn');
  assert.equal(u.editDayTime(0, '2026-12-03', null, null, '12:00'), '12:00');
  assert.equal(u.editDayTime(1, '2026-12-03', null, '2026-12-01T13:00', '14:00'), null, 'thuê giờ ⇒ không đổi ô');
  assert.equal(u.editDayTime(0, null, null, '2026-12-01T13:00', '14:00'), null, 'chưa có ngày ⇒ không đổi ô');
});

test('#98 nối dây: ô giờ khoá qua options.disabled (không control.disable), chú thích giờ chuẩn, về Theo ngày ⇒ giờ chuẩn; hộp phòng-đơn khoá Ngày / Giờ nhận đã Check-in cùng cách', () => {
  const src = (...p) => readFileSync(join(DIR, ...p), 'utf8');
  const ts = src('create', 'reservation-create-form.component.ts');
  const html = src('create', 'reservation-create-form.component.html');
  assert.match(ts, /const locks = stayTimeLocks\(this\.rentalType\);\s*if \(this\.controlOptions\.timeIn\) this\.controlOptions\.timeIn = withDisabled\(this\.controlOptions\.timeIn, locks\.timeIn\);\s*if \(this\.controlOptions\.timeOut\) this\.controlOptions\.timeOut = withDisabled\(this\.controlOptions\.timeOut, locks\.timeOut\);/);
  assert.match(ts, /this\.form\.patchValue\(\{ timeIn: this\.stdTimes\.timeIn, timeOut: this\.stdTimes\.timeOut \}, \{ emitEvent: false \}\);\s*\}\s*this\.syncTimeLocks\(\);/, 'về Theo ngày ⇒ giờ chuẩn + khoá');
  assert.match(ts, /this\.stdTimes = standardTimes\(this\.context\.checkInTimeStandard, this\.context\.checkOutTimeStandard\);/);
  assert.ok(!/time(In|Out)'?\)?\??\.(disable|enable)\(/.test(ts), 'không control.disable() ô giờ');
  for (const f of ['timeIn', 'timeOut']) assert.match(html, new RegExp('<ct-field data-field="' + f + '" type="time" \\[options\\]="controlOptions\\.' + f + '" \\[labelTooltip\\]="stdTimeHint" />'), f + ': chú thích giờ chuẩn, ô ở chỗ cũ');
  const room = src('room', 'reservation-room-form.component.ts');
  const roomHtml = src('room', 'reservation-room-form.component.html');
  assert.ok(!/\.(disable|enable)\(\{ emitEvent: false \}\)/.test(room), 'hộp phòng-đơn: không control.disable() (lõi bật lại — review #4)');
  assert.match(room, /const locks = stayTimeLocks\([^;]*this\.mode === 'edit' && this\.checkedIn\);/);
  assert.match(room, /this\.syncStayLocks\(\);\s*this\.refreshCheckOutMin\(\);\s*this\.revalidateStay\(\);/, 'khoá theo kiểu thuê sau khi điền form');
  assert.match(room, /stayTo: \(\) => \{ this\.syncEditTimes\(\); changed\(\); \}/, 'đổi ngày trả ⇒ giờ chuẩn (sửa phòng-đơn thuê ngày)');
  for (const f of ['timeIn', 'timeOut']) assert.match(roomHtml, new RegExp('data-field="' + f + '" type="time" \\[options\\]="controlOptions\\.' + f + '" \\[labelTooltip\\]="stdTimeHint"'));
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(src('i18n', lang + '.json')).reservation.create.hint.stdTime?.trim(), lang + ': hint.stdTime');
});

test('Dev chốt 2026-12-04 — giá tay / sửa giá: quyền đúng chỗ; khoá ô đêm nói cách xử lý (POSTED ⇒ huỷ giao dịch ở Folio, PAST ⇒ ngày đã qua); lô Thêm phòng thuê ngày dùng giờ chuẩn', () => {
  // lô Thêm phòng: phần NGÀY + giờ chuẩn (khớp BE StayStamp)
  assert.equal(u.stayStampOf(0, '2026-12-05T09:30', '14:00'), '2026-12-05T09:30', '#103: giờ chọn tay GIỮ');
  assert.equal(u.stayStampOf(0, '2026-12-07T18:00', '12:00'), '2026-12-07T18:00');
  assert.equal(u.stayStampOf(0, '2026-12-07', '12:00'), '2026-12-07T12:00', 'chỉ ngày ⇒ giờ chuẩn');
  assert.equal(u.stayStampOf(1, '2026-12-05T09:30', '14:00'), '2026-12-05T09:30', 'thuê giờ giữ giờ');
  assert.equal(u.stayStampOf(0, null, '14:00'), null);
  assert.equal(u.stayStampOf(0, 'x', '14:00'), 'x', 'sai dạng ⇒ giữ (máy chủ báo lỗi)');
  const src = (...p) => readFileSync(join(DIR, ...p), 'utf8');
  const batch = src('batch', 'reservation-batch-form.component.ts');
  assert.match(batch, /checkInTime: stayStampOf\(this\.data\.rentalType, toStamp\(v\['checkInTime'\]\), this\.stdTimes\.timeIn\), checkOutTime: stayStampOf\(this\.data\.rentalType, toStamp\(v\['checkOutTime'\]\), this\.stdTimes\.timeOut\),/);
  assert.match(src('batch', 'reservation-batch-form.component.html'), /controlOptions\.checkInTime" \[labelTooltip\]="dayTimeHint"/);
  // quyền: ✎ Tạo đơn / Thêm phòng theo SetManualPrice; «Sửa giá» hộp chi tiết theo EditRoomPrice
  assert.match(src('create', 'reservation-create-form.component.ts'), /get canManualPrice\(\): boolean \{ return this\.hasRole\(this\.data\.roleKey\?\.SetManualPrice\); \}/);
  assert.match(src('room', 'reservation-room-form.component.ts'), /get canManualPrice\(\): boolean \{ return this\.hasRole\(this\.data\.roleKey\?\.SetManualPrice\); \}/);
  assert.match(src('detail', 'reservation-detail.component.ts'), /get priceEditPermitted\(\): boolean \{ return this\.hasRole\(this\.data\.roleKey\.EditRoomPrice\); \}/);
  // câu khoá ô đêm (tooltip lưới + danh sách đêm bị loại ở hộp lưu giá dùng cùng khoá reservation.price.lock.*)
  for (const lang of ['vi', 'en']) {
    const j = JSON.parse(src('i18n', lang + '.json')).reservation;
    assert.ok(j.price.lock.POSTED.includes('Folio') && j.price.lock.POSTED.includes('{{day}}'), lang + ': POSTED nói huỷ giao dịch ở Folio');
    assert.ok(j.price.lock.PAST.includes('{{date}}'), lang + ': PAST');
    assert.ok(j.batch.dayTimeHint?.trim(), lang + ': batch.dayTimeHint');
  }
  const vi = JSON.parse(src('i18n', 'vi.json')).reservation.price.lock;
  assert.match(vi.POSTED, /huỷ giao dịch tiền phòng ở Folio trước khi sửa giá/);
  assert.match(vi.PAST, /ngày đã qua .* không sửa được/);
});
