// Mật độ danh sách ở khung 1440 (A-238 / K4-7): tổng bề rộng cột HIỆN MẶC ĐỊNH và chỗ đứng của cột «Trạng thái».
// Đọc khai báo cột thật bằng `_columns.mjs`. Màn nào vượt phải ghi ở bảng ngoại lệ kèm lý do.
import test from 'node:test';
import assert from 'node:assert/strict';
import { listColumns } from './_columns.mjs';

const LIMIT = 1080;
/** Ngoại lệ bề rộng: trần riêng + lý do. Trần là số đo hiện tại — rộng thêm là đỏ. */
const WIDTH_EXCEPTIONS = {
  'reservation/reservation': [1854, 'màn nhiều thông tin — dev chốt ghim cột + cuộn ngang + ô tên đủ rộng'],
  'folio/folio': [1548, 'màn nhiều thông tin — dev chốt ghim cột + cuộn ngang + ô tên đủ rộng'],
  'shift/list/shift-list': [1374, 'hộp tra cứu rộng — cột cuối co theo hộp (lookupFlexWidth)'],
  'shift/close-request/shift-close-request': [1232, 'hộp tra cứu rộng — cột «Lý do» co theo hộp (lookupFlexWidth)'],
  'declaration/declaration': [1229, 'màn Khai báo lưu trú do phiên khác đang sửa — ngoài lượt này'],
  'channel-sync/history/channel-sync-log': [1240, 'hộp dialog-2xl chỉ đọc: ba ô lọc chọn (việc, người chạy, kết quả) phải đọc được chữ đang chọn'],
  'declaration/parts/declaration-police-box': [1600, 'hộp xem trước tệp nộp công an: đúng đủ cột của tệp'],
  'stock/movement/stock-movement': [1288, 'dev chốt mỗi bản ghi một dòng + cuộn ngang (stock decisions #36); ô «Người ghi» là chỗ duy nhất thấy giờ ghi'],
  'room/room': [1084, 'cột «Buồng phòng» để lõi tự tính (đo thật 144px, ước 150); bảng vẫn vừa khung 1366, không cuộn ngang'],
  'customer/customer': [1096, 'cột nút thật 82px (ước 100) + họ tên / email nhận phần dư — xem customer.wiring'],
};
/** Cột «Trạng thái» của từng màn (khoá cột). */
const STATUS_KEY = /^(status|isActive|stateKind|invoiceStatus|level|housekeepingStatus)$/;
/** Số cột nhận diện nhiều nhất được đứng trước «Trạng thái». */
const IDENTITY_MAX = 3;
const STATUS_EXCEPTIONS = {
  'folio/folio': 'nhóm nhận diện của thu ngân dài năm cột (phòng · tên đơn · người đặt · điện thoại · mã) — dev chốt 2026-12-09, trạng thái vẫn trong khung 1440',
};

const lists = listColumns();
const byName = Object.fromEntries(lists.map((l) => [l.name, l]));
const shownKeys = (l) => l.columns.filter((c) => !c.hidden && !['select', 'stt', 'action'].includes(c.key)).map((c) => c.key);

test('bộ đọc thấy đủ các danh sách (không lọt vì đổi cách khai cột)', () => {
  assert.ok(lists.length >= 45, `chỉ thấy ${lists.length} danh sách`);
  for (const name of Object.keys(WIDTH_EXCEPTIONS)) assert.ok(byName[name], `ngoại lệ trỏ vào màn không còn: ${name}`);
});

test('tổng cột hiện mặc định ≤ 1.080px (trừ ngoại lệ có lý do)', () => {
  const over = lists.filter((l) => l.total > (WIDTH_EXCEPTIONS[l.name]?.[0] ?? LIMIT)).map((l) => `${l.name}: ${l.total}`);
  assert.deepEqual(over, []);
});

test('«Trạng thái» đứng ngay sau nhóm cột nhận diện', () => {
  const late = lists.filter((l) => shownKeys(l).findIndex((k) => STATUS_KEY.test(k)) > IDENTITY_MAX && !STATUS_EXCEPTIONS[l.name]).map((l) => l.name);
  assert.deepEqual(late, []);
});

test('Đặt phòng và Folio: giữ người đặt, trạng thái, lưu trú, số dư, phòng và bề rộng ô tên', () => {
  const keep = {
    'reservation/reservation': ['bookingReference', 'ordererFullName', 'status', 'arrival', 'roomCodes', 'totalAmount'],
    'folio/folio': ['roomCodes', 'bookingName', 'ordererFullName', 'status', 'folioBalance', 'arrival', 'departure'],
  };
  for (const [name, keys] of Object.entries(keep)) for (const k of keys) assert.ok(shownKeys(byName[name]).includes(k), `${name}: mất cột ${k}`);
  assert.equal(byName['reservation/reservation'].columns.find((c) => c.key === 'ordererFullName').width, 208);
});

test('cột có chip lối tắt trùng khoá vẫn hiện mặc định', () => {
  const chipColumns = { 'housekeeping/housekeeping': 'housekeepingStatus', 'stock/stock': 'level', 'stock/movement/stock-movement': 'operation', 'complaint/complaint': 'status', 'e-invoice/e-invoice': 'status', 'notification-log/notification-log': 'status' };
  for (const [name, k] of Object.entries(chipColumns)) assert.ok(shownKeys(byName[name]).includes(k), `${name}: ẩn cột đang lọc bằng chip (${k})`);
});
