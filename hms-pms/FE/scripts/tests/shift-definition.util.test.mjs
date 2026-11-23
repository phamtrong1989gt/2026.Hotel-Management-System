// =============================================================================
// shift-definition.util.test.mjs — canh các HÀM THUẦN của module Danh mục ca (src/app/features/main/shift-definition/shift-definition.util.ts; MOD-10 · F-10-09):
//   giờ «HH:mm» + «qua nửa đêm» (R-10-09-6 / 7), kiểm form (R-10-09-4 / 6 / 7 / 9), quyết định hộp xác nhận ConfirmUsed — CHỈ khi đổi Tên / Giờ của ca có UsedCount > 0 (R-10-09-13, prep-prompt «DEV CHỐT» mục 3),
//   payload Sửa ĐỦ trường + mốc `expectedUpdatedDate` GIỮ NGUYÊN CHUỖI (R-10-09-16; lessons #13), RequestId theo ý định (R-10-09-15), đọc phong bì kết quả (RequestId MỚI sau Thành công / ERR-STATE, KHÔNG đổi ở lỗi khác).
//   Nguồn kiểm: shift-definition.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG Angular / DOM). Giới hạn nói thẳng: chỉ kiểm hàm thuần — nối dây vào màn do shift-definition-wiring.test.mjs canh.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/shift-definition.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

let util;
let cleanup;

before(async () => {
  const u = await loadTs(join(APP, 'features', 'main', 'shift-definition', 'shift-definition.util.ts'));
  util = u.mod;
  cleanup = u.cleanup;
});

after(() => cleanup?.());

const ok = { name: 'Ca sáng', startTime: '06:00', endTime: '14:00', order: 1 };
const dto = { id: 7, name: 'Ca sáng', startTime: '06:00', endTime: '14:00', order: 1, isActive: true, isOvernight: false, usedCount: 2, updatedDate: '2026-11-23T08:05:03.1234567+07:00' };

test('giờ: normalizeTime nhận H:mm / HH:mm hợp lệ về HH:mm; sai định dạng / ngoài 00:00–23:59 / có giây / không phải chuỗi ⇒ null', () => {
  assert.equal(util.normalizeTime('06:00'), '06:00');
  assert.equal(util.normalizeTime('6:05'), '06:05');
  assert.equal(util.normalizeTime(' 23:59 '), '23:59');
  assert.equal(util.normalizeTime('00:00'), '00:00');
  for (const bad of ['24:00', '12:60', '12:5', '12:30:00', '1230', 'ab:cd', '', '  ', null, undefined, 630, new Date()]) assert.equal(util.normalizeTime(bad), null, String(bad));
});

test('qua nửa đêm: isOvernight ⇔ giờ kết thúc NHỎ HƠN giờ bắt đầu (cùng định nghĩa máy chủ); bằng nhau / sai định dạng ⇒ false', () => {
  assert.equal(util.isOvernight('22:00', '06:00'), true);
  assert.equal(util.isOvernight('06:00', '14:00'), false);
  assert.equal(util.isOvernight('23:59', '00:00'), true);
  assert.equal(util.isOvernight('06:00', '06:00'), false);
  assert.equal(util.isOvernight('xx', '06:00'), false);
  assert.equal(util.overnightKind('22:00', '06:00'), 'overnight');
  assert.equal(util.overnightKind('06:00', '14:00'), 'sameDay');
  assert.equal(util.overnightKind('06:00', '06:00'), '', 'hai giờ bằng nhau ⇒ không dòng chỉ đọc');
  assert.equal(util.overnightKind('06:00', null), '');
});

test('kiểm form: hợp lệ ⇒ không lỗi; Tên rỗng / toàn khoảng trắng / > 100 ⇒ nameLength; giờ sai ⇒ timeInvalid; bằng nhau ⇒ timeEqual Ở Ô GIỜ KẾT THÚC; Thứ tự ngoài 0..9999 / lẻ / trống ⇒ orderInvalid', () => {
  assert.deepEqual(util.validateShiftForm(ok), {});
  assert.deepEqual(util.validateShiftForm({ ...ok, order: 0 }), {}, 'Thứ tự 0 hợp lệ');
  assert.deepEqual(util.validateShiftForm({ ...ok, order: 9999 }), {});
  assert.deepEqual(util.validateShiftForm({ ...ok, name: '   ' }), { name: 'nameLength' });
  assert.deepEqual(util.validateShiftForm({ ...ok, name: 'a'.repeat(100) }), {});
  assert.deepEqual(util.validateShiftForm({ ...ok, name: 'a'.repeat(101) }), { name: 'nameLength' });
  assert.deepEqual(util.validateShiftForm({ ...ok, name: `  ${'a'.repeat(100)}  ` }), {}, 'đếm SAU khi cắt khoảng trắng');
  assert.deepEqual(util.validateShiftForm({ ...ok, startTime: '25:00' }), { startTime: 'timeInvalid' });
  assert.deepEqual(util.validateShiftForm({ ...ok, endTime: null }), { endTime: 'timeInvalid' });
  assert.deepEqual(util.validateShiftForm({ ...ok, endTime: '06:00' }), { endTime: 'timeEqual' });
  assert.deepEqual(util.validateShiftForm({ ...ok, endTime: '6:00' }), { endTime: 'timeEqual' }, 'H:mm và HH:mm là cùng một giờ');
  for (const bad of [-1, 10000, 1.5, '', null, 'abc']) assert.deepEqual(util.validateShiftForm({ ...ok, order: bad }), { order: 'orderInvalid' }, String(bad));
  assert.deepEqual(util.validateShiftForm({ ...ok, order: '12' }), {}, 'số dạng chuỗi từ ô nhập');
});

test('Sửa chưa đổi gì: isUnchanged so Tên đã cắt + giờ chuẩn hoá + Thứ tự số — khoá nút Lưu', () => {
  assert.equal(util.isUnchanged(dto, ok), true);
  assert.equal(util.isUnchanged(dto, { ...ok, name: '  Ca sáng ' }), true, 'khoảng trắng đầu / cuối không phải thay đổi');
  assert.equal(util.isUnchanged(dto, { ...ok, startTime: '6:00' }), true);
  assert.equal(util.isUnchanged(dto, { ...ok, order: '1' }), true);
  assert.equal(util.isUnchanged(dto, { ...ok, order: 2 }), false);
  assert.equal(util.isUnchanged(dto, { ...ok, name: 'ca sáng' }), false, 'đổi hoa / thường là đổi');
  assert.equal(util.isUnchanged(null, ok), false, 'Thêm: không có bản ghi gốc ⇒ không «chưa đổi»');
});

test('ConfirmUsed (R-10-09-13): CHỈ khi đổi Tên / Giờ bắt đầu / Giờ kết thúc VÀ usedCount > 0; chỉ đổi Thứ tự ⇒ KHÔNG hỏi; ca chưa dùng ⇒ KHÔNG hỏi', () => {
  assert.equal(util.needsConfirmUsed(dto, { ...ok, name: 'Ca sáng 2' }), true);
  assert.equal(util.needsConfirmUsed(dto, { ...ok, startTime: '07:00' }), true);
  assert.equal(util.needsConfirmUsed(dto, { ...ok, endTime: '15:00' }), true);
  assert.equal(util.needsConfirmUsed(dto, { ...ok, order: 9 }), false, 'chỉ đổi Thứ tự');
  assert.equal(util.needsConfirmUsed(dto, ok), false, 'không đổi gì');
  assert.equal(util.needsConfirmUsed({ ...dto, usedCount: 0 }, { ...ok, name: 'Ca sáng 2' }), false, 'chưa ca làm việc nào chọn');
  assert.equal(util.needsConfirmUsed({ ...dto, usedCount: undefined }, { ...ok, name: 'Ca sáng 2' }), false, 'usedCount vắng ⇒ coi là 0');
  assert.equal(util.needsConfirmUsed(null, ok), false);
  assert.equal(util.labelChanged(dto, { ...ok, order: 9 }), false);
});

test('payload Sửa ĐỦ trường (lessons #13): id · name · startTime · endTime · order · expectedUpdatedDate NGUYÊN CHUỖI · confirmUsed tường minh · requestId', () => {
  const p = util.buildEditPayload({ name: ' Ca sáng 2 ', startTime: '7:00', endTime: '15:00', order: '3' }, dto, 'REQ-1', false);
  assert.deepEqual(p, {
    id: 7, name: 'Ca sáng 2', startTime: '07:00', endTime: '15:00', order: 3,
    expectedUpdatedDate: '2026-11-23T08:05:03.1234567+07:00', confirmUsed: false, requestId: 'REQ-1',
  });
  assert.deepEqual(Object.keys(p).sort(), ['confirmUsed', 'endTime', 'expectedUpdatedDate', 'id', 'name', 'order', 'requestId', 'startTime']);
  assert.equal(util.buildEditPayload(ok, dto, 'R', true).confirmUsed, true);
  assert.equal(util.buildEditPayload(ok, dto, 'R', undefined).confirmUsed, false, 'KHÔNG bao giờ để undefined ⇒ bỏ trường');
});

test('mốc expectedUpdatedDate: giữ NGUYÊN chuỗi 7 chữ số lẻ (không qua Date — mất độ chính xác dưới mili-giây); Date / số / rỗng ⇒ null', () => {
  assert.equal(util.rawStamp('2026-11-23T08:05:03.1234567+07:00'), '2026-11-23T08:05:03.1234567+07:00');
  assert.equal(util.rawStamp(new Date()), null);
  assert.equal(util.rawStamp(''), null);
  assert.equal(util.rawStamp(12345), null);
  assert.equal(util.buildActivePayload({ id: 7, updatedDate: '2026-01-01T00:00:00.0000001' }, 'R').expectedUpdatedDate, '2026-01-01T00:00:00.0000001');
});

test('payload Thêm: tên cắt, giờ HH:mm, Thứ tự số (trống ⇒ null để máy chủ đặt max + 1), requestId; KHÔNG id / expectedUpdatedDate / confirmUsed', () => {
  const p = util.buildCreatePayload({ name: '  Đêm ', startTime: '22:00', endTime: '6:00', order: '' }, 'REQ-2');
  assert.deepEqual(p, { name: 'Đêm', startTime: '22:00', endTime: '06:00', order: null, requestId: 'REQ-2' });
});

test('payload Ngừng dùng / Dùng lại: CHỈ id + mốc của DÒNG + requestId — KHÔNG cờ bool (hướng do endpoint quyết định)', () => {
  const p = util.buildActivePayload(dto, 'REQ-3');
  assert.deepEqual(p, { id: 7, expectedUpdatedDate: '2026-11-23T08:05:03.1234567+07:00', requestId: 'REQ-3' });
  assert.equal(util.buildActivePayload(null, 'R').id, null);
});

test('RequestId: có giá trị, ≤ 64 ký tự, mỗi lần một mã; bộ sinh rỗng ⇒ dùng bộ mặc định; intentRequestId GIỮ mã theo khoá cho tới khi xoá', () => {
  const a = util.newRequestId();
  const b = util.newRequestId();
  assert.ok(a.length > 0 && a.length <= 64);
  assert.notEqual(a, b);
  assert.equal(util.newRequestId(() => 'x'.repeat(200)).length, 64);
  assert.ok(util.newRequestId(() => '   ').length > 0);
  const store = new Map();
  const first = util.intentRequestId(store, '7:off');
  assert.equal(util.intentRequestId(store, '7:off'), first, 'bấm lại cùng ý định ⇒ cùng RequestId');
  assert.notEqual(util.intentRequestId(store, '7:on'), first, 'hướng khác ⇒ ý định khác');
  store.delete('7:off');
  assert.notEqual(util.intentRequestId(store, '7:off'), first, 'sau khi xoá (Thành công / ERR-STATE) ⇒ ý định MỚI');
});

test('phong bì: thành công (kể cả ERR-DUP) ⇒ ok + sinh RequestId MỚI, KHÔNG báo lỗi; ERR-STATE ⇒ lỗi + RequestId MỚI; lỗi khác ⇒ GIỮ RequestId; USED_CONFIRM_REQUIRED ⇒ needsConfirm + usedCount mới, GIỮ RequestId', () => {
  const dup = util.readSaveOutcome({ status: true, message: 'ok', data: { resultCode: 'ERR-DUP', isDuplicate: true } });
  assert.deepEqual([dup.ok, dup.duplicate, dup.renewRequestId], [true, true, true]);
  const fresh = util.readSaveOutcome({ status: true, data: { resultCode: 'OK' } });
  assert.deepEqual([fresh.ok, fresh.duplicate, fresh.renewRequestId], [true, false, true]);
  const state = util.readSaveOutcome({ status: false, message: 'Ca đã được người khác đổi, vui lòng tải lại rồi làm lại.', data: { resultCode: 'ERR-STATE' } });
  assert.deepEqual([state.ok, state.errState, state.renewRequestId, state.message], [false, true, true, 'Ca đã được người khác đổi, vui lòng tải lại rồi làm lại.']);
  const name = util.readSaveOutcome({ status: false, message: 'Đã có ca tên X ở khách sạn này.', field: 'Name' });
  assert.deepEqual([name.ok, name.errState, name.renewRequestId, name.field], [false, false, false, 'Name'], 'lỗi theo ô: GIỮ RequestId (không lưu ở máy chủ)');
  const confirm = util.readSaveOutcome({ status: false, message: 'Ca đã được dùng, hãy xác nhận lại.', field: 'ConfirmUsed', data: { resultCode: 'USED_CONFIRM_REQUIRED', item: { usedCount: 4 } } });
  assert.deepEqual([confirm.needsConfirm, confirm.usedCount, confirm.renewRequestId, confirm.errState], [true, 4, false, false]);
  for (const odd of [undefined, null, 'x', 42, {}, { status: 'true' }]) {
    const r = util.readSaveOutcome(odd);
    assert.deepEqual([r.ok, r.errState, r.needsConfirm, r.renewRequestId], [false, false, false, false], 'phong bì lạ ⇒ lỗi, không đổi RequestId');
  }
});

test('nút dòng: «Ngừng dùng» chỉ dòng Đang dùng; «Dùng lại» chỉ dòng Ngừng dùng; dữ liệu lạ ⇒ không nút nào', () => {
  assert.deepEqual([util.canDeactivate({ isActive: true }), util.canReactivate({ isActive: true })], [true, false]);
  assert.deepEqual([util.canDeactivate({ isActive: false }), util.canReactivate({ isActive: false })], [false, true]);
  assert.deepEqual([util.canDeactivate(null), util.canReactivate(undefined)], [false, false]);
  assert.deepEqual([util.canDeactivate({}), util.canReactivate({})], [false, false]);
});
