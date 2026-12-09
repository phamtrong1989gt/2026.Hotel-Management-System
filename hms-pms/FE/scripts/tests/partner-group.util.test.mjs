// =============================================================================
// partner-group.util.test.mjs — canh các HÀM THUẦN của màn Nhóm đối tác (src/app/features/main/partner-group/partner-group.util.ts).
//   Vì sao: (1) CHẾ ĐỘ CHỈ ĐỌC (R-03-01-2, A-93): màn chỉ khoá nút ghi khi ô lọc Khách sạn chọn khách sạn KHÁC khách sạn của vai trò — và KHOÁ khi chưa chắc (fail-closed); (2) PAYLOAD GHI ĐỦ TRƯỜNG (lessons #13):
//   lệnh Sửa có cờ bool KHÔNG-null phía BE (`isOta`, `status`) — thiếu trường ⇒ lặng lẽ tắt cờ OTA / bật lại nhóm đang Ngừng sử dụng; (3) dòng của hộp đếm-trước «Xoá hàng loạt» không ném khi dữ liệu lạ.
//   Nguồn kiểm: partner-group.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG thêm gói npm, KHÔNG cần Angular / DOM). Giới hạn nói thẳng: chỉ hàm thuần — việc màn CÓ gọi hàm đó nằm ở partner-group-wiring.test.mjs.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/partner-group.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

let util;
let cleanup;

before(async () => {
  const u = await loadTs(join(APP, 'features', 'main', 'partner-group', 'partner-group.util.ts'));
  util = u.mod;
  cleanup = u.cleanup;
});

after(() => cleanup?.());

test('hotelIdFromFilter: số / chuỗi số nguyên dương / mảng ĐÚNG một phần tử ⇒ Id; còn lại ⇒ null (= khách sạn của vai trò, không đọc chéo)', () => {
  assert.equal(util.hotelIdFromFilter(2), 2);
  assert.equal(util.hotelIdFromFilter('2'), 2);
  assert.equal(util.hotelIdFromFilter([3]), 3);
  assert.equal(util.hotelIdFromFilter(['4']), 4);
  for (const bad of [undefined, null, '', ' ', 0, -1, 1.5, 'abc', [], [1, 2], {}, true, NaN, Infinity]) {
    assert.equal(util.hotelIdFromFilter(bad), null, `giá trị lạ ${JSON.stringify(bad)} phải ra null`);
  }
});

test('isReadOnlyView: KHÔNG chọn khách sạn / chọn đúng khách sạn của vai trò ⇒ ghi được; chọn khách sạn KHÁC ⇒ CHỈ ĐỌC; chưa biết khách sạn của vai trò mà đang xem khách sạn khác ⇒ KHOÁ (fail-closed)', () => {
  assert.equal(util.isReadOnlyView(null, 1), false, 'không chọn ⇒ khách sạn của vai trò');
  assert.equal(util.isReadOnlyView(null, null), false, 'không chọn, chưa biết vai trò ⇒ vẫn là khách sạn của vai trò, máy chủ quyết');
  assert.equal(util.isReadOnlyView(1, 1), false, 'chọn lại khách sạn đang mở ⇒ mở lại nút ghi');
  assert.equal(util.isReadOnlyView(2, 1), true, 'khách sạn khác ⇒ chỉ đọc');
  assert.equal(util.isReadOnlyView(2, null), true, 'chưa biết khách sạn của vai trò ⇒ KHOÁ, không bao giờ mở nút ghi khi chưa chắc');
});

test('currentHotelIdOf: lấy Id phần tử `isCurrent === true`; dữ liệu lạ / không có / isCurrent không phải true THẬT ⇒ null', () => {
  assert.equal(util.currentHotelIdOf([{ id: 2, isCurrent: false }, { id: 1, isCurrent: true }]), 1);
  assert.equal(util.currentHotelIdOf([{ id: '1', isCurrent: true }]), 1, 'Id chuỗi số vẫn đọc được');
  for (const bad of [undefined, null, 'x', {}, [], [{ id: 1 }], [{ id: 1, isCurrent: 'true' }], [{ id: 0, isCurrent: true }], [null, 5]]) {
    assert.equal(util.currentHotelIdOf(bad), null, `dữ liệu lạ ${JSON.stringify(bad)} phải ra null`);
  }
});

test('hotelNameOf: tên khách sạn theo Id; thiếu name ⇒ displayName; không thấy / Id null / dữ liệu lạ ⇒ chuỗi rỗng', () => {
  const list = [{ id: 1, name: 'Khach san Mot', displayName: 'KS1 - Khach san Mot' }, { id: 2, displayName: 'KS2 - Khach san Hai' }];
  assert.equal(util.hotelNameOf(list, 1), 'Khach san Mot');
  assert.equal(util.hotelNameOf(list, 2), 'KS2 - Khach san Hai');
  assert.equal(util.hotelNameOf(list, 9), '');
  assert.equal(util.hotelNameOf(list, null), '');
  assert.equal(util.hotelNameOf('lạ', 1), '');
  assert.equal(util.hotelNameOf(undefined, 1), '');
});

test('buildWritePayload: payload ĐỦ trường — luôn có code, name, isOta, status (boolean THẬT) và hotelId; `id` CHỈ khi Sửa', () => {
  const edit = util.buildWritePayload({ id: 5, code: 'OTA', name: 'Khach OTA', isOta: true, status: false }, 1, true);
  assert.deepEqual(edit, { hotelId: 1, code: 'OTA', name: 'Khach OTA', isOta: true, status: false, id: 5 });
  assert.deepEqual(Object.keys(edit).sort(), ['code', 'hotelId', 'id', 'isOta', 'name', 'status'], 'đủ SÁU khoá của EditPartnerGroupCommand');

  const add = util.buildWritePayload({ id: 0, code: 'DAI_LY', name: 'Dai ly', isOta: false, status: true }, null, false);
  assert.deepEqual(add, { hotelId: null, code: 'DAI_LY', name: 'Dai ly', isOta: false, status: true });
  assert.ok(!('id' in add), 'Thêm không gửi id');

  const noId = util.buildWritePayload({ code: 'A', name: 'B', isOta: false, status: true }, null, true);
  assert.ok(!('id' in noId), 'Sửa nhưng không có Id hợp lệ ⇒ không bịa id');
});

test('buildWritePayload: cờ bool KHÔNG bao giờ rơi thành «bật» lặng lẽ — chỉ `true` thật mới ra true; thiếu / null / chuỗi ⇒ false; code / name thiếu ⇒ chuỗi rỗng (để máy chủ báo bắt buộc)', () => {
  for (const loose of [undefined, null, 'true', 1, 'on', {}]) {
    const p = util.buildWritePayload({ code: 'A', name: 'B', isOta: loose, status: loose }, null, false);
    assert.equal(p.isOta, false, `isOta=${JSON.stringify(loose)} không được thành true`);
    assert.equal(p.status, false, `status=${JSON.stringify(loose)} không được thành true`);
    assert.equal(typeof p.isOta, 'boolean');
    assert.equal(typeof p.status, 'boolean');
  }
  const empty = util.buildWritePayload({}, null, false);
  assert.equal(empty.code, '');
  assert.equal(empty.name, '');
  const before = { id: 3, code: 'X', name: 'Y', isOta: true, status: true };
  const snapshot = JSON.stringify(before);
  util.buildWritePayload(before, 1, true);
  assert.equal(JSON.stringify(before), snapshot, 'không đổi đầu vào');
});

test('bulkLineParams: nội suy dòng hộp đếm-trước xoá hàng loạt {code, name, n}; dòng lạ không ném, n không hữu hạn ⇒ 0', () => {
  assert.deepEqual(util.bulkLineParams({ id: 2, code: 'OTA', name: 'Khach OTA', count: 5 }), { code: 'OTA', name: 'Khach OTA', n: 5 });
  assert.deepEqual(util.bulkLineParams({ code: 'A', name: 'B', count: NaN }), { code: 'A', name: 'B', n: 0 });
  assert.deepEqual(util.bulkLineParams(null), { code: '', name: '', n: 0 });
  assert.deepEqual(util.bulkLineParams('lạ'), { code: '', name: '', n: 0 });
  assert.deepEqual(util.bulkLineParams({ code: 7, name: null, count: '3' }), { code: '', name: '', n: 0 });
});

test('readOnlyReasonOf theo LƯỢT TẢI (A-140 C7, lessons #14): ô lọc đổi sang khách sạn khác mà CHƯA bấm tìm ⇒ chỉ đọc (pendingSearch); quay ô lọc về ⇒ ghi được; đã tải khách sạn khác ⇒ otherHotel; fail-closed khi đang hỏi lại / chưa tải / chưa biết khách sạn của vai trò', () => {
  // Đã tải khách sạn của vai trò (null = vai trò), vai trò = 1.
  assert.equal(util.readOnlyReasonOf(false, null, null, 1), null, 'đúng khách sạn của vai trò ⇒ ghi được');
  assert.equal(util.readOnlyReasonOf(false, null, 1, 1), null, 'chọn chính khách sạn của vai trò ⇒ ghi được');
  assert.equal(util.readOnlyReasonOf(false, null, 2, 1), 'pendingSearch', 'ô lọc đổi chưa tìm ⇒ dòng đang hiện vẫn của khách sạn 1 nhưng KHOÁ (không biết người dùng định ghi khách sạn nào)');
  assert.equal(util.readOnlyReasonOf(false, 2, 2, 1), 'otherHotel', 'đã tải khách sạn 2 ⇒ chỉ đọc');
  assert.equal(util.readOnlyReasonOf(false, 2, null, 1), 'pendingSearch', 'xoá ô lọc mà chưa tìm ⇒ dòng đang hiện vẫn của khách sạn 2 ⇒ vẫn KHOÁ');
  assert.equal(util.readOnlyReasonOf(false, 1, null, 1), null);
  assert.equal(util.readOnlyReasonOf(true, null, null, 1), 'checkingRole');
  assert.equal(util.readOnlyReasonOf(false, undefined, null, 1), 'notLoaded');
  assert.equal(util.readOnlyReasonOf(false, 2, 2, null), 'unknownRoleHotel');
  assert.equal(util.readOnlyReasonOf(false, null, null, null), null, 'không chọn + chưa biết vai trò: máy chủ dùng khách sạn của vai trò ⇒ ghi được');
});

test('isOtherHotelOnScreen / readOnlyHintKey / needsGridReload', () => {
  assert.equal(util.isOtherHotelOnScreen(undefined, 1), false);
  assert.equal(util.isOtherHotelOnScreen(2, 1), true);
  assert.equal(util.isOtherHotelOnScreen(null, 1), false);
  assert.equal(util.readOnlyHintKey(null), '');
  assert.equal(util.readOnlyHintKey('otherHotel'), 'partner-group.readOnlyHint');
  assert.equal(util.readOnlyHintKey('pendingSearch'), 'partner-group.readOnlyHints.pendingSearch');
  assert.deepEqual([util.needsGridReload(null, 1), util.needsGridReload(1, 2), util.needsGridReload(1, 1)], [true, true, false]);
});

test('listFailureMessage (review A-140): status false + câu ⇒ câu của máy chủ (đã cắt); thành công / phong bì lạ / không câu ⇒ \'\' (không báo)', () => {
  const tooMany = 'Khách sạn đang xem có hơn 1000 nhóm đối tác khớp bộ lọc — hãy lọc hẹp hơn theo Mã / Tên';
  assert.equal(util.listFailureMessage({ ok: false, message: ' ' + tooMany + ' ' }), tooMany);
  assert.equal(util.listFailureMessage({ ok: true, message: 'Thành công' }), '');
  assert.equal(util.listFailureMessage({ ok: false, message: '' }), '');
  assert.equal(util.listFailureMessage({ ok: false }), '');
  assert.equal(util.listFailureMessage({ ok: undefined, message: 'x' }), '', 'không chắc là lỗi ⇒ không báo');
  assert.equal(util.listFailureMessage(null), '');
});

test('writeHotelIdOf (A-145): hộp ghi gửi khách sạn ĐÃ BIẾT — đang xem khách sạn của vai trò (viewed = null) ⇒ gửi khách sạn của vai trò (KHÁC null, máy chủ đối chiếu ⇒ 403 khi vai trò đổi giữa chừng); chỉ null khi chưa biết cả hai', () => {
  assert.equal(util.writeHotelIdOf(null, 7), 7, 'xem khách sạn của vai trò ⇒ gửi Id vai trò, không gửi null');
  assert.equal(util.writeHotelIdOf(undefined, 7), 7);
  assert.equal(util.writeHotelIdOf(9, 7), 9, 'lượt tải đọc chéo ⇒ khách sạn của dòng đang hiện (lưới đã chỉ đọc, máy chủ vẫn 403)');
  assert.equal(util.writeHotelIdOf(7, null), 7);
  assert.equal(util.writeHotelIdOf(null, null), null, 'chưa biết gì ⇒ null (hộp còn chặn bằng sameHotel)');
  assert.equal(util.writeHotelIdOf(0, -3), null, 'Id không dương ⇒ bỏ');
  const payload = util.buildWritePayload({ code: 'A', name: 'B', isOta: false, status: true }, util.writeHotelIdOf(null, 7), false);
  assert.equal(payload.hotelId, 7, 'payload Thêm mang khách sạn của vai trò');
});
