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
  assert.deepEqual(p, { id: 7, expectedUpdatedDate: '2026-11-23T08:05:03.1234567+07:00', requestId: 'REQ-3', confirmUsed: false }, 'chưa hỏi thì cờ là false');
  assert.equal(util.buildActivePayload(dto, 'REQ-3', true).confirmUsed, true);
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
  const open = util.readSaveOutcome({ status: false, field: 'ConfirmUsed', data: { resultCode: 'USED_CONFIRM_REQUIRED', openShiftCount: 3 } });
  assert.deepEqual([open.needsConfirm, open.openShiftCount, open.renewRequestId], [true, 3, false], 'Ngừng dùng còn ca chưa đóng: đọc số ca, GIỮ RequestId');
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

// ─── A-140: «Lưu» giữ hộp · ERR-DUP lệch nội dung · khoá ý định gắn mốc · Thứ tự nguyên ─────────────────────────

/**
 * Máy chủ GIẢ đủ cho khoá lạc quan + RequestId (cùng luật ShiftDefinitionService): mốc lệch ⇒ ERR-STATE; cùng RequestId đã Thành công ⇒ kết quả CŨ (ERR-DUP); Thành công ⇒ mốc MỚI.
 * Phản hồi Edit THẬT có dạng `{ status, data: { item, resultCode, isDuplicate } }` — KHÔNG có `id` ở gốc `data` (lõi footer vì thế không tự thay `data.dto`).
 */
function fakeServer(initial) {
  let row = { ...initial };
  let tick = 0;
  const done = new Map();
  return {
    get row() { return row; },
    edit(p) {
      if (done.has(p.requestId)) return { status: true, data: { item: done.get(p.requestId), resultCode: 'ERR-DUP', isDuplicate: true } };
      if (p.expectedUpdatedDate !== row.updatedDate) return { status: false, message: 'Ca đã được người khác đổi', data: { resultCode: 'ERR-STATE' } };
      row = { ...row, name: p.name, startTime: p.startTime, endTime: p.endTime, order: p.order, updatedDate: `2026-12-01T10:00:0${++tick}.0000001+07:00` };
      done.set(p.requestId, row);
      return { status: true, data: { item: row, resultCode: 'OK', isDuplicate: false } };
    },
  };
}

test('BLOCKER «Lưu» giữ hộp — Lưu HAI LẦN liên tiếp: lần hai gửi mốc MỚI của phản hồi lần một ⇒ máy chủ nhận cả hai, không ERR-STATE, không mất thay đổi', () => {
  const server = fakeServer(dto);
  let current = { ...dto };   // data.dto của hộp
  let requestId = 'r-1';

  const first = { ...ok, name: 'Ca sáng sớm' };
  const res1 = server.edit(util.buildEditPayload(first, current, requestId, false));
  const step1 = util.applySaveResult(current, first, res1);
  assert.equal(step1.outcome.ok, true);
  assert.equal(step1.duplicateMismatch, false);
  assert.notEqual(step1.dto.updatedDate, dto.updatedDate, 'gốc mới mang mốc MỚI');
  current = step1.dto;
  if (step1.outcome.renewRequestId) requestId = 'r-2';
  assert.equal(util.isUnchanged(current, first), true, 'sau «Lưu» form khớp gốc mới ⇒ nút Lưu khoá lại («chưa đổi gì»)');

  const second = { ...first, order: 2 };
  const res2 = server.edit(util.buildEditPayload(second, current, requestId, false));
  const step2 = util.applySaveResult(current, second, res2);
  assert.equal(step2.outcome.ok, true, 'lần hai KHÔNG bị ERR-STATE');
  assert.deepEqual([server.row.name, server.row.order], ['Ca sáng sớm', 2], 'cả hai thay đổi đều đã lưu');

  // Đột biến của lỗi cũ: giữ gốc CŨ (bỏ qua step.dto) ⇒ lần hai gửi mốc cũ ⇒ ERR-STATE.
  const stale = fakeServer(dto);
  stale.edit(util.buildEditPayload(first, dto, 'x-1', false));
  assert.equal(util.readSaveOutcome(stale.edit(util.buildEditPayload(second, dto, 'x-2', false))).errState, true, 'giữ dto cũ ⇒ ERR-STATE (chính lỗi đã sửa)');
});

test('applySaveResult: lỗi / phong bì lạ ⇒ giữ gốc hiện tại; item không có id ⇒ giữ gốc', () => {
  assert.equal(util.applySaveResult(dto, ok, { status: false, data: { resultCode: 'ERR-STATE' } }).dto, dto);
  assert.equal(util.applySaveResult(dto, ok, { status: true, data: { item: { name: 'x' }, resultCode: 'OK' } }).dto, dto);
  assert.equal(util.applySaveResult(null, ok, undefined).dto, null);
});

test('ERR-DUP (lessons #22): kết quả CŨ cùng nội dung form ⇒ coi là đã lưu; nội dung đã sửa thêm sau lần gửi mất phản hồi ⇒ duplicateMismatch (KHÔNG «đã lưu», hộp báo kiểm lại + nạp lại)', () => {
  const server = fakeServer(dto);
  const sent = { ...ok, name: 'Ca sáng sớm' };
  server.edit(util.buildEditPayload(sent, dto, 'r-lost', false));   // phản hồi lần một bị mất

  const same = util.applySaveResult(dto, sent, server.edit(util.buildEditPayload(sent, dto, 'r-lost', false)));
  assert.deepEqual([same.outcome.duplicate, same.duplicateMismatch, same.dto.name], [true, false, 'Ca sáng sớm']);

  const edited = { ...sent, order: 5 };   // người dùng sửa thêm rồi bấm lại cùng RequestId
  const mismatch = util.applySaveResult(dto, edited, server.edit(util.buildEditPayload(edited, dto, 'r-lost', false)));
  assert.deepEqual([mismatch.outcome.ok, mismatch.outcome.duplicate, mismatch.duplicateMismatch], [true, true, true]);
  assert.equal(mismatch.dto, dto, 'không nhận ca cũ làm gốc');
  assert.equal(util.applySaveResult(dto, edited, { status: true, data: { resultCode: 'ERR-DUP', isDuplicate: true } }).duplicateMismatch, true, 'ERR-DUP không kèm ca ⇒ không chứng minh được ⇒ kiểm lại');
});

test('khoá ý định Ngừng dùng / Dùng lại gắn mốc của dòng: cùng dòng cùng mốc ⇒ GIỮ RequestId (bấm lại sau lỗi mạng); dòng đổi mốc ⇒ ý định MỚI; dọn ý định không còn khớp dòng nào', () => {
  const store = new Map();
  const row = { id: 7, updatedDate: 'A' };
  const k1 = util.toggleIntentKey(row, false);
  const id1 = util.intentRequestId(store, k1, () => 'r-1');
  assert.equal(util.intentRequestId(store, util.toggleIntentKey({ ...row }, false), () => 'r-x'), id1, 'bấm lại cùng dòng cùng mốc');
  const changed = { id: 7, updatedDate: 'B' };
  assert.notEqual(util.toggleIntentKey(changed, false), k1);
  assert.equal(util.intentRequestId(store, util.toggleIntentKey(changed, false), () => 'r-2'), 'r-2', 'mốc đổi ⇒ mã MỚI, không gửi lại mã cũ');
  assert.notEqual(util.toggleIntentKey(row, true), k1, 'hướng khác ⇒ ý định khác');

  util.pruneToggleIntents(store, [changed]);
  assert.deepEqual([...store.keys()], [util.toggleIntentKey(changed, false)], 'ý định của mốc cũ bị dọn sau lượt tải');
  util.pruneToggleIntents(store, null);
  assert.equal(store.size, 0);
});

test('ô Thứ tự: isIntegerOrBlank — trống để required báo; số / chuỗi số NGUYÊN hợp lệ; số lẻ / chữ ⇒ lỗi', () => {
  for (const v of [null, undefined, '', '  ', 0, 12, '9999', -3]) assert.equal(util.isIntegerOrBlank(v), true, String(v));
  for (const v of [1.5, '1.5', 'abc', NaN, '1e', {}]) assert.equal(util.isIntegerOrBlank(v), false, String(v));
});

test('canImport (review A-140): nút Nhập Excel chỉ hiện khi có CẢ Edit lẫn Create — thiếu một trong hai ⇒ ẩn (máy chủ trả 403)', () => {
  const keys = { Create: 'c', Edit: 'e' };
  const holding = (...held) => (k) => held.includes(k);
  assert.equal(util.canImport(holding('c', 'e'), keys), true);
  assert.equal(util.canImport(holding('c'), keys), false, 'chỉ Create (thiếu Edit của thuộc tính) ⇒ ẩn');
  assert.equal(util.canImport(holding('e'), keys), false, 'chỉ Edit (thiếu Create của thân action) ⇒ ẩn');
  assert.equal(util.canImport(holding('c', 'e'), null), false);
  assert.equal(util.canImport(() => 1, keys), false, 'hàm quyền trả giá trị lạ ⇒ ẩn (fail-closed)');
});

test('duplicateNotice (review A-140): hộp THÊM gặp ERR-DUP lệch nội dung ⇒ nêu RÕ ca đã tạo (tên + giờ chuẩn); hộp SỬA hoặc không có ca ⇒ câu chung «kiểm lại»', () => {
  const created = { name: '  Ca đêm ', startTime: '22:00', endTime: '6:00' };
  assert.deepEqual(util.duplicateNotice(created, false), { key: 'shift-definition.duplicateCreated', params: { name: 'Ca đêm', start: '22:00', end: '06:00' } });
  assert.deepEqual(util.duplicateNotice(created, true), { key: 'shift-definition.duplicateCheck', params: {} });
  assert.deepEqual(util.duplicateNotice(null, false), { key: 'shift-definition.duplicateCheck', params: {} });
  assert.deepEqual(util.duplicateNotice({ name: '', startTime: '', endTime: '' }, false).key, 'shift-definition.duplicateCheck');
});

test('guardImportCall (A-145): cùng lượt khách sạn ⇒ gọi thật (cả kiểm thử lẫn nhập thật); lượt đổi ⇒ KHÔNG gọi, trả phản hồi từ chối; lượt đọc ĐÚNG LÚC gọi', () => {
  let turn = 3;
  const calls = [];
  const guarded = util.guardImportCall(3, () => turn, (f, dry) => { calls.push(dry); return 'called'; }, () => 'refused');
  assert.equal(guarded({}, true), 'called');
  assert.equal(guarded({}, false), 'called');
  turn = 4;
  assert.equal(guarded({}, true), 'refused');
  assert.equal(guarded({}, false), 'refused');
  assert.deepEqual(calls, [true, false]);
});
