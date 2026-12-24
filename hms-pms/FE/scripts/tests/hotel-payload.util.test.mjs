// =============================================================================
// hotel-payload.util.test.mjs — canh các HÀM THUẦN dựng lệnh Thêm / Sửa khách sạn (src/app/features/main/hotel/hotel-payload.util.ts).
//   Vì sao: Sửa là PUT thay TOÀN PHẦN (api.yaml EditHotelCommand). Thiếu MỘT khoá — hoặc để `undefined` (JSON.stringify bỏ mất khoá) — là cột nullable bị ghi NULL lặng lẽ: cùng họ lỗi F1 của BE
//   (HotelChangeLog so chuỗi đã cắt ⇒ «lưu OK mà không lưu») và F6 trong README BE «NỢ module Hotel». Test này giữ: (1) Sửa luôn gửi ĐỦ 34 khoá, giá trị trống là `null` tường minh;
//   (2) `reservationRetentionYears` (không có ô nhập) được nạp rồi gửi lại; (3) Thêm KHÔNG có status / defaultServiceCharge / defaultTaxRate / id / confirmDeactivate / channelSync*, kể cả khi
//   `getRawValue()` của form có các ô đó (ô khoá vẫn nằm trong getRawValue); (4) Sửa KHÔNG có initialBusinessDate / channelSync*; (5) ngày `yyyy-MM-dd` theo NGÀY ĐỊA PHƯƠNG.
//   Nguồn kiểm: hotel-payload.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG thêm gói npm, KHÔNG cần Angular / DOM). Danh sách khoá mong đợi chép từ api.yaml `commands:`
//   và được đối chiếu với tệp hợp đồng khi có (ca «hợp đồng không trôi»). Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/hotel-payload.util.test.mjs`.
//   Giới hạn nói thẳng: chỉ kiểm hàm thuần — KHÔNG dựng component / gọi BE thật.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from '../../../../../0.Core/src/Core/FE/tools/fe-overlay-fs.mjs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

let util;
let cleanup;

before(async () => {
  const u = await loadTs(join(APP, 'features', 'main', 'hotel', 'hotel-payload.util.ts'));
  util = u.mod;
  cleanup = u.cleanup;
});

after(() => cleanup?.());

/** Khoá mong đợi (PascalCase như api.yaml → camelCase như JSON gửi lên). */
const lowerFirst = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const SHARED = ['Code', 'Name', 'TaxCode', 'Address', 'Phone', 'Email', 'Fax', 'CompanyName', 'CompanyReportTitle1', 'CompanyReportTitle2', 'Logo', 'LogoImage', 'SettingCheckInTime', 'SettingCheckOutTime',
  'MinutesBlock', 'MaxRoomsPerReservation', 'BatchChunkSize', 'GateCheckTimeoutSeconds', 'GuestImportFileRetentionHours', 'OverbookingLimit', 'CleaningBufferMinutes',
  'ResetHousekeepingOnDayClose', 'CompensationRequiresComplaint', 'ReopenDayWithinHours', 'GateRunTimeoutSeconds', 'DataScanMaxDays', 'CheckInUndoWithinMinutes', 'BookingTerms',
  'ReservationRetentionYears'];
const CREATE_KEYS = [...SHARED, 'InitialBusinessDate', 'ConfirmWarnings'].map(lowerFirst).sort();
const EDIT_KEYS = ['Id', ...SHARED, 'DefaultServiceCharge', 'DefaultTaxRate', 'Status', 'ConfirmWarnings', 'ConfirmDeactivate', 'ExpectedUpdatedDate'].map(lowerFirst).sort();

/** Ảnh logo nhúng hợp lệ (PNG) — R-02-01-9. */
const PNG_LOGO = 'data:image/png;base64,iVBORw0KGgoAAAANSUhEUg==';
const JPEG_LOGO = 'data:image/jpeg;base64,/9j/4AAQSkZJRg==';

/** Giá trị thô GIỐNG `form.getRawValue()` của hộp ở chế độ SỬA: đủ ô, kể cả ô khoá và `initialBusinessDate` (ô vô hiệu vẫn nằm trong getRawValue). */
const rawFull = (over = {}) => ({
  id: 7, code: ' HD ', name: ' KS Hải Đăng ', taxCode: ' 0101234567 ', phone: '0912345678', email: 'hd@x.vn', fax: '', address: 'Hà Nội', status: true,
  companyName: 'Cty A', companyReportTitle1: 'T1', companyReportTitle2: null, logo: '/logo.png', logoImage: PNG_LOGO,
  settingCheckInTime: '14:00', settingCheckOutTime: '12:00', minutesBlock: 10, initialBusinessDate: new Date(2026, 10, 22),
  maxRoomsPerReservation: 100, batchChunkSize: 50, gateCheckTimeoutSeconds: 15, guestImportFileRetentionHours: 24, overbookingLimit: null, cleaningBufferMinutes: 0,
  resetHousekeepingOnDayClose: true, compensationRequiresComplaint: false, reopenDayWithinHours: 0, gateRunTimeoutSeconds: 60, dataScanMaxDays: 31, checkInUndoWithinMinutes: 15,
  bookingTerms: null, reservationRetentionYears: 10, defaultServiceCharge: 5, defaultTaxRate: 10,
  ...over,
});

/** Khoá của một đối tượng sau vòng JSON (đúng thứ máy chủ nhận): khoá `undefined` bị JSON.stringify bỏ mất. */
const wireKeys = (obj) => Object.keys(JSON.parse(JSON.stringify(obj))).sort();

test('hợp đồng không trôi: danh sách khoá mong đợi khớp api.yaml commands (khi có tệp hợp đồng)', () => {
  const yaml = join(ROOT, '..', '_contracts', 'modules', 'Hotel', 'api.yaml');
  if (!existsSync(yaml)) return;   // repo không kèm hợp đồng ⇒ chỉ dùng danh sách chép sẵn ở trên
  const text = readFileSync(yaml, 'utf8');
  const fieldsOf = (name) => {
    const m = new RegExp(`${name}:\\s*\\n\\s*fields:\\s*\\[([^\\]]*)\\]`).exec(text);
    assert.ok(m, `không thấy ${name}.fields trong api.yaml`);
    return m[1].split(',').map((s) => lowerFirst(s.trim())).filter(Boolean).sort();
  };
  assert.deepEqual(fieldsOf('CreateHotelCommand'), CREATE_KEYS, 'CreateHotelCommand.fields ≠ danh sách khoá của test — cập nhật hotel-payload.util.ts + test cùng lúc');
  assert.deepEqual(fieldsOf('EditHotelCommand'), EDIT_KEYS, 'EditHotelCommand.fields ≠ danh sách khoá của test — cập nhật hotel-payload.util.ts + test cùng lúc');
});

test('Sửa gửi ĐỦ 36 khoá của EditHotelCommand — kể cả khi form trả giá trị thiếu / trống', () => {
  const full = util.buildEditPayload(rawFull(), 7, false, false);
  assert.deepEqual(Object.keys(full).sort(), EDIT_KEYS);
  assert.deepEqual(wireKeys(full), EDIT_KEYS, 'sau JSON vẫn đủ khoá (không khoá nào là undefined)');
  const empty = util.buildEditPayload({}, 7, false, false);   // raw trống hoàn toàn: mọi khoá phải VẪN có mặt
  assert.deepEqual(wireKeys(empty), EDIT_KEYS);
  for (const [k, v] of Object.entries(empty)) assert.notEqual(v, undefined, `khoá ${k} là undefined ⇒ bị JSON bỏ mất`);
});

test('Sửa: expectedUpdatedDate (A-142) gửi NGUYÊN chuỗi mốc nhận từ máy chủ; thiếu / rỗng ⇒ null TƯỜNG MINH (máy chủ báo thiếu mốc), CF-27 thiếu ⇒ null', () => {
  assert.equal(util.buildEditPayload(rawFull(), 7, false, false, '2026-12-03T10:15:00.1234567').expectedUpdatedDate, '2026-12-03T10:15:00.1234567');
  assert.strictEqual(util.buildEditPayload(rawFull(), 7, false, false).expectedUpdatedDate, null);
  assert.strictEqual(util.buildEditPayload(rawFull(), 7, false, false, '  ').expectedUpdatedDate, null);
  assert.strictEqual(JSON.parse(JSON.stringify(util.buildEditPayload({}, 7, false, false))).expectedUpdatedDate, null, 'khoá vẫn có mặt sau JSON');
  assert.strictEqual(util.buildEditPayload(rawFull({ resetHousekeepingOnDayClose: false }), 7, false, false).resetHousekeepingOnDayClose, false);
  assert.strictEqual(util.buildEditPayload({}, 7, false, false).resetHousekeepingOnDayClose, null, 'ô thiếu ⇒ null TƯỜNG MINH (máy chủ từ chối), KHÔNG tự gán Bật — lessons #13, A-143');
  assert.ok('resetHousekeepingOnDayClose' in JSON.parse(JSON.stringify(util.buildEditPayload({}, 7, false, false))), 'khoá vẫn có mặt sau JSON (null, không undefined)');
});

test('Sửa: ô tuỳ chọn trống gửi `null` TƯỜNG MINH (không undefined, không chuỗi rỗng)', () => {
  const p = util.buildEditPayload(rawFull({ fax: '', address: '   ', companyName: undefined, logo: null, logoImage: '', overbookingLimit: '', gateRunTimeoutSeconds: undefined, defaultServiceCharge: '', defaultTaxRate: undefined }), 7, false, false);
  for (const k of ['fax', 'address', 'companyName', 'logo', 'logoImage', 'overbookingLimit', 'gateRunTimeoutSeconds', 'defaultServiceCharge', 'defaultTaxRate', 'bookingTerms', 'companyReportTitle2']) {
    assert.strictEqual(p[k], null, `${k} phải là null`);
  }
  const wire = JSON.parse(JSON.stringify(p));
  assert.strictEqual(wire.overbookingLimit, null);
});

test('Logo (R-02-01-9): Sửa GỬI LẠI đường dẫn cũ nguyên giá trị VÀ gửi ảnh nhúng mới — không mất cái nào', () => {
  const p = util.buildEditPayload(rawFull({ logo: '/uploads/logo-cu.png', logoImage: JPEG_LOGO }), 7, false, false);
  assert.equal(p.logo, '/uploads/logo-cu.png', 'đường dẫn cũ không còn ô nhập nhưng PHẢI được gửi lại (PUT toàn phần)');
  assert.equal(p.logoImage, JPEG_LOGO);
  const c = util.buildCreatePayload(rawFull({ logo: null, logoImage: PNG_LOGO }), false);
  assert.strictEqual(c.logo, null);
  assert.equal(c.logoImage, PNG_LOGO);
});

test('Logo (R-02-01-9): ảnh trống / toàn khoảng trắng ⇒ null TƯỜNG MINH (xoá logo), không chuỗi rỗng; khoá luôn có mặt sau JSON', () => {
  for (const empty of ['', '   ', '\n', null, undefined]) {
    const p = util.buildEditPayload(rawFull({ logoImage: empty }), 7, false, false);
    assert.strictEqual(p.logoImage, null, `logoImage ${JSON.stringify(empty)} phải thành null`);
    assert.ok('logoImage' in JSON.parse(JSON.stringify(p)), 'khoá logoImage vẫn có mặt sau JSON (null, không undefined)');
  }
});

test('Logo (R-02-01-9): isSupportedLogoImage — trống / PNG / JPEG nhận; GIF · WEBP · SVG · ICO · chuỗi lạ bị loại (cùng luật loại với máy chủ)', () => {
  for (const ok of [null, undefined, '', '  ', PNG_LOGO, JPEG_LOGO, 'DATA:IMAGE/PNG;BASE64,iVBORw0KGgo=', '  ' + PNG_LOGO + '  ']) assert.equal(util.isSupportedLogoImage(ok), true, `nhận: ${String(ok).slice(0, 30)}`);
  for (const bad of ['data:image/gif;base64,R0lGODlhAQABAAAAACw=', 'data:image/webp;base64,UklGRiQAAABXRUJQ', 'data:image/svg+xml;base64,PHN2Zy8+', 'data:image/x-icon;base64,AAABAAEAEBAA',
    'data:image/jpg;base64,/9j/4AAQ', '/uploads/logo.png', 'iVBORw0KGgoAAAANSUhEUg==', 'data:image/png,iVBORw0KGgo=', 42]) assert.equal(util.isSupportedLogoImage(bad), false, `loại: ${String(bad).slice(0, 30)}`);
});

test('Sửa: reservationRetentionYears (không có ô nhập) được nạp rồi GỬI LẠI nguyên giá trị; trống ⇒ null tường minh', () => {
  assert.equal(util.buildEditPayload(rawFull({ reservationRetentionYears: 10 }), 7, false, false).reservationRetentionYears, 10);
  assert.equal(util.buildEditPayload(rawFull({ reservationRetentionYears: 25 }), 7, false, false).reservationRetentionYears, 25);
  assert.strictEqual(util.buildEditPayload(rawFull({ reservationRetentionYears: null }), 7, false, false).reservationRetentionYears, null);
  assert.strictEqual(util.buildEditPayload(rawFull({ reservationRetentionYears: '' }), 7, false, false).reservationRetentionYears, null);
  assert.ok('reservationRetentionYears' in JSON.parse(JSON.stringify(util.buildEditPayload(rawFull({ reservationRetentionYears: null }), 7, false, false))));
});

test('Sửa: số 0 và công tắc false là GIÁ TRỊ THẬT (không bị đổi thành null / mặc định)', () => {
  const p = util.buildEditPayload(rawFull({ reopenDayWithinHours: 0, cleaningBufferMinutes: 0, overbookingLimit: 0, resetHousekeepingOnDayClose: false, compensationRequiresComplaint: false, status: false }), 7, false, false);
  assert.strictEqual(p.reopenDayWithinHours, 0);
  assert.strictEqual(p.cleaningBufferMinutes, 0);
  assert.strictEqual(p.overbookingLimit, 0);
  assert.strictEqual(p.resetHousekeepingOnDayClose, false);
  assert.strictEqual(p.compensationRequiresComplaint, false);
  assert.strictEqual(p.status, false, 'Status false (Ngừng sử dụng) phải gửi đúng false, không được bật lại');
  assert.strictEqual(util.buildEditPayload(rawFull({ status: true }), 7, false, false).status, true);
});

test('Sửa KHÔNG có initialBusinessDate / channelSync* dù form có ô initialBusinessDate (khoá) và raw mang channelSync*', () => {
  const p = util.buildEditPayload(rawFull({ initialBusinessDate: new Date(2026, 0, 1), channelSyncEnabled: true, channelSyncChangedAt: '2026-01-01', channelSyncReason: 'x' }), 7, false, false);
  for (const k of ['initialBusinessDate', 'channelSyncEnabled', 'channelSyncChangedAt', 'channelSyncReason']) assert.ok(!(k in p), `${k} không thuộc EditHotelCommand`);
});

test('Sửa: id lấy từ tham số (không từ raw), hai cờ xác nhận đi đúng chỗ', () => {
  const p = util.buildEditPayload(rawFull({ id: 999 }), 7, true, true);
  assert.equal(p.id, 7);
  assert.strictEqual(p.confirmWarnings, true);
  assert.strictEqual(p.confirmDeactivate, true);
  const q = util.buildEditPayload(rawFull(), 7, false, false);
  assert.strictEqual(q.confirmWarnings, false);
  assert.strictEqual(q.confirmDeactivate, false);
});

test('Thêm gửi ĐÚNG 31 khoá của CreateHotelCommand — KHÔNG status / default* / id / confirmDeactivate / channelSync* dù getRawValue có các ô khoá', () => {
  const p = util.buildCreatePayload(rawFull({ status: true, defaultServiceCharge: 5, defaultTaxRate: 10, channelSyncEnabled: false }), false);
  assert.deepEqual(Object.keys(p).sort(), CREATE_KEYS);
  assert.deepEqual(wireKeys(p), CREATE_KEYS);
  for (const k of ['status', 'defaultServiceCharge', 'defaultTaxRate', 'id', 'confirmDeactivate', 'channelSyncEnabled', 'channelSyncChangedAt', 'channelSyncReason']) assert.ok(!(k in p), `${k} không thuộc CreateHotelCommand`);
  assert.strictEqual(p.confirmWarnings, false);
  assert.strictEqual(util.buildCreatePayload(rawFull(), true).confirmWarnings, true);
});

test('chuẩn hoá chuỗi: Code / Name / MST / giờ được cắt khoảng trắng; chuỗi tuỳ chọn toàn khoảng trắng ⇒ null', () => {
  const p = util.buildCreatePayload(rawFull({ code: '  HD ', name: ' A  ', taxCode: ' 123 ', settingCheckInTime: ' 14:00 ', email: '  ', phone: ' 09 ' }), false);
  assert.equal(p.code, 'HD');
  assert.equal(p.name, 'A');
  assert.equal(p.taxCode, '123');
  assert.equal(p.settingCheckInTime, '14:00');
  assert.strictEqual(p.email, null);
  assert.equal(p.phone, ' 09 ', 'chuỗi tuỳ chọn có nội dung giữ NGUYÊN (máy chủ chuẩn hoá)');
});

test('bookingTerms: GIỮ nguyên xuống dòng; toàn khoảng trắng / xuống dòng ⇒ null (R-02-01-22)', () => {
  assert.equal(util.buildEditPayload(rawFull({ bookingTerms: 'Điều 1\nĐiều 2' }), 7, false, false).bookingTerms, 'Điều 1\nĐiều 2');
  assert.strictEqual(util.buildEditPayload(rawFull({ bookingTerms: ' \n \n ' }), 7, false, false).bookingTerms, null);
});

test('số: ô số ra chuỗi được ép về số; chuỗi rỗng / không phải số ⇒ null; 0 giữ là 0', () => {
  assert.strictEqual(util.numOrNull('15'), 15);
  assert.strictEqual(util.numOrNull(15), 15);
  assert.strictEqual(util.numOrNull(0), 0);
  assert.strictEqual(util.numOrNull('0'), 0);
  assert.strictEqual(util.numOrNull(''), null);
  assert.strictEqual(util.numOrNull(null), null);
  assert.strictEqual(util.numOrNull(undefined), null);
  assert.strictEqual(util.numOrNull('abc'), null);
  assert.strictEqual(util.numOrNull(NaN), null);
});

test('minutesBlock bắt buộc: trống ⇒ mặc định 10 (không bao giờ null)', () => {
  assert.strictEqual(util.buildEditPayload(rawFull({ minutesBlock: null }), 7, false, false).minutesBlock, 10);
  assert.strictEqual(util.buildCreatePayload(rawFull({ minutesBlock: '' }), false).minutesBlock, 10);
  assert.strictEqual(util.buildEditPayload(rawFull({ minutesBlock: 0 }), 7, false, false).minutesBlock, 0, '0 phút ân hạn là giá trị hợp lệ');
});

test('ngày bắt đầu: yyyy-MM-dd theo NGÀY ĐỊA PHƯƠNG (không ISO UTC, không lệch ngày cuối ngày)', () => {
  assert.equal(util.formatLocalDate(new Date(2026, 10, 22, 23, 59, 59)), '2026-11-22');
  assert.equal(util.formatLocalDate(new Date(2026, 0, 5, 0, 0, 0)), '2026-01-05', 'đệm số 0 ở tháng / ngày');
  assert.equal(util.buildCreatePayload(rawFull({ initialBusinessDate: new Date(2026, 10, 22, 23, 30) }), false).initialBusinessDate, '2026-11-22');
  assert.equal(util.toStartDateString('2026-11-22T10:00:00'), '2026-11-22', 'chuỗi không múi giờ hiểu là giờ địa phương');
  assert.equal(util.toStartDateString(null), '');
  assert.equal(util.toStartDateString(undefined), '');
  assert.equal(util.toStartDateString('không phải ngày'), '');
  assert.equal(util.toStartDateString(new Date('x')), '');
});

test('todayInVietnam: ngày hôm nay theo UTC+7 bất kể múi giờ máy', () => {
  const d1 = util.todayInVietnam(Date.UTC(2026, 10, 21, 18, 0, 0));   // 22/11 01:00 giờ VN
  assert.deepEqual([d1.getFullYear(), d1.getMonth(), d1.getDate()], [2026, 10, 22]);
  const d2 = util.todayInVietnam(Date.UTC(2026, 10, 21, 16, 59, 59)); // 21/11 23:59:59 giờ VN
  assert.deepEqual([d2.getFullYear(), d2.getMonth(), d2.getDate()], [2026, 10, 21]);
  assert.equal(d1.getHours(), 0);
});

test('parseDeactivateMessage: bỏ câu dẫn của máy chủ, tách «Bảng — n», cộng tổng', () => {
  const msg = 'Khách sạn còn bản ghi tham chiếu, cần xác nhận Ngừng sử dụng:\nReservation — 12\nRoomType — 3\n';
  const r = util.parseDeactivateMessage(msg);
  assert.deepEqual(r.rows, [{ table: 'Reservation', n: 12 }, { table: 'RoomType', n: 3 }]);
  assert.equal(r.total, 15);
  assert.equal(r.rawLines.length, 3);
});

test('parseDeactivateMessage: khuôn lạ / rỗng ⇒ không có dòng bảng (nơi gọi hiện nguyên văn)', () => {
  assert.deepEqual(util.parseDeactivateMessage('Còn nhiều bản ghi').rows, []);
  assert.deepEqual(util.parseDeactivateMessage('').rows, []);
  assert.deepEqual(util.parseDeactivateMessage(undefined).rawLines, []);
  assert.equal(util.parseDeactivateMessage('X — abc').rows.length, 0, 'số bản ghi không phải số ⇒ không nhận');
});
