// =============================================================================
// housekeeping-util.test.mjs — canh các HÀM THUẦN của module Housekeeping (Buồng phòng; src/app/features/main/housekeeping/housekeeping.util.ts):
//   (1) ghi chú cắt đầu cuối, rỗng ⇒ null, đếm / trần 500 SAU khi cắt (R-05-03-7);
//   (2) thân lệnh Update LUÔN đủ trường, trống = null tường minh — KHÔNG lặng lẽ thành Dirty (lessons #13); đổi nhanh mang giá trị ĐANG HIỆN làm mong đợi (R-05-03-14);
//   (3) đọc kết quả Update theo mã máy chủ (OK · NO_CHANGE · ERR-STATE · ERR-BUSY · ROOM_INACTIVE · NOT_FOUND);
//   (4) lô: danh sách phòng bỏ trùng giữ lần đầu + mong đợi đang hiện (R-05-03-16), dấu nội dung, kết cục (ERR-DUP = thành công, ERR-DAY dừng / đổi ngày), chỉ OK / ERR-DUP khép ý định (lessons #22),
//       Thử lại chỉ dòng Lỗi + chặn khi còn lô dừng, Tiếp tục chỉ dòng «Chưa xử lý (ERR-DAY)», mong đợi = «Trạng thái hiện tại» (R-05-03-19, -21), trang 100 dòng, chữ «Sao chép danh sách lỗi» (dev 2026-12-24, Q7: STT liền 1..n · Phòng · Lý do đọc được · Mã gốc ở cột riêng, cách nhau bằng tab).
//   Nguồn kiểm: housekeeping.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG Angular / DOM). Giới hạn: KHÔNG dựng component / gọi BE.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `HOUSEKEEPING_FE_DIR` trỏ tới bản sao thư mục module đã bị phá.
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/housekeeping-util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.HOUSEKEEPING_FE_DIR || join(APP, 'features', 'main', 'housekeeping');
let util;
let cleanups = [];

before(async () => {
  const u = await loadTs(join(DIR, 'housekeeping.util.ts'));
  util = u.mod;
  cleanups = [u.cleanup];
});

after(() => cleanups.forEach((fn) => fn?.()));

const ok = (data, message = '') => ({ status: true, message, data });
const fail = (data, message = 'lỗi') => ({ status: false, message, data });
const item = (batchNo, itemNo, result, resultCode = null, currentStatus = 0, batchId = 10 + batchNo) => ({ batchNo, batchId, itemNo, roomId: 100 + itemNo, roomCode: `P${itemNo}`, result, resultCode, currentStatus });

test('ghi chú: cắt khoảng trắng / xuống dòng đầu cuối, rỗng ⇒ null, đếm và trần 500 tính SAU khi cắt', () => {
  assert.equal(util.normalizeNote('  Thay ga \n'), 'Thay ga');
  assert.equal(util.normalizeNote(' \n\t '), null);
  assert.equal(util.normalizeNote(null), null);
  assert.equal(util.noteLength('  ' + 'a'.repeat(500) + '\n'), 500);
  assert.equal(util.noteTooLong('  ' + 'a'.repeat(500) + '\n'), false, '500 ký tự sau khi cắt là hợp lệ');
  assert.equal(util.noteTooLong('a'.repeat(501)), true);
});

test('thân Update LUÔN đủ bốn trường, trống = null tường minh (không lặng lẽ thành Dirty = 0)', () => {
  const full = util.buildUpdatePayload(7, { housekeepingStatus: 2, housekeepingNote: '  x ' }, 0);
  assert.deepEqual(full, { roomId: 7, housekeepingStatus: 2, housekeepingNote: 'x', expectedHousekeepingStatus: 0 });
  const empty = util.buildUpdatePayload(7, {}, null);
  assert.deepEqual(Object.keys(empty).sort(), ['expectedHousekeepingStatus', 'housekeepingNote', 'housekeepingStatus', 'roomId']);
  assert.equal(empty.housekeepingStatus, null, 'thiếu trạng thái ⇒ null, KHÔNG 0');
  assert.equal(util.buildUpdatePayload(7, { housekeepingStatus: 9 }, 0).housekeepingStatus, null, 'ngoài 0..4 ⇒ null');
  assert.equal(util.buildUpdatePayload(7, { housekeepingStatus: 0 }, 4).housekeepingStatus, 0, 'Dirty = 0 vẫn là giá trị hợp lệ');
});

test('đổi nhanh: mong đợi = giá trị ĐANG HIỆN ở hàng (R-05-03-14)', () => {
  assert.deepEqual(util.buildQuickPayload({ id: 5, housekeepingStatus: 1 }, 3), { roomId: 5, housekeepingStatus: 3, expectedHousekeepingStatus: 1 });
});

test('kết quả Update đọc theo mã máy chủ', () => {
  assert.equal(util.readUpdateOutcome(ok({ resultCode: 'OK', housekeepingStatus: 2 })).kind, 'ok');
  assert.equal(util.readUpdateOutcome(ok({ resultCode: 'NO_CHANGE', housekeepingStatus: 2 }, 'Không có thay đổi')).kind, 'noChange');
  const state = util.readUpdateOutcome(fail({ resultCode: 'ERR-STATE', housekeepingStatus: 1 }));
  assert.equal(state.kind, 'errState');
  assert.equal(state.status, 1, 'trả giá trị mới để nạp lại hàng');
  assert.equal(util.readUpdateOutcome(fail({ resultCode: 'ERR-BUSY' })).kind, 'busy');
  assert.equal(util.readUpdateOutcome(fail({ resultCode: 'ROOM_INACTIVE' })).kind, 'inactive');
  assert.equal(util.readUpdateOutcome(fail({ resultCode: 'NOT_FOUND' })).kind, 'notFound');
  assert.equal(util.readUpdateOutcome(fail(null)).kind, 'error');
  assert.equal(util.readUpdateOutcome(undefined).kind, 'error');
});

test('lô: phòng bỏ trùng (giữ lần đầu), bỏ dòng hỏng, mong đợi = trạng thái đang hiện; dấu nội dung đổi khi đổi đích / ngày / mong đợi', () => {
  const items = util.buildBatchItems([
    { roomId: 3, code: '103', housekeepingStatus: 1 },
    { roomId: 1, code: '101', housekeepingStatus: 0 },
    { roomId: 3, code: '103', housekeepingStatus: 4 },
    { roomId: 0, code: 'x', housekeepingStatus: 0 },
    { roomId: 9, code: 'y', housekeepingStatus: 7 },
  ]);
  assert.deepEqual(items, [{ roomId: 3, expectedHousekeepingStatus: 1 }, { roomId: 1, expectedHousekeepingStatus: 0 }]);
  const a = util.batchFingerprint(2, '2026-12-01', items);
  assert.notEqual(a, util.batchFingerprint(3, '2026-12-01', items));
  assert.notEqual(a, util.batchFingerprint(2, '2026-12-02', items));
  assert.notEqual(a, util.batchFingerprint(2, '2026-12-01', [{ roomId: 3, expectedHousekeepingStatus: 2 }, items[1]]));
});

test('kết cục lô: ERR-DUP = thành công; ERR-DAY khi chạy = dừng (Status true), khi Tiếp tục = ngày lại đổi; đã nhận bảng (OK / ERR-DUP / dừng vì đổi ngày) mới khép ý định', () => {
  assert.equal(util.readBatchOutcome(ok({ resultCode: 'OK' })), 'ok');
  assert.equal(util.readBatchOutcome(ok({ resultCode: 'ERR-DUP', isDuplicate: true })), 'duplicate');
  assert.equal(util.readBatchOutcome(ok({ resultCode: 'ERR-DAY' })), 'stoppedByDay');
  assert.equal(util.readBatchOutcome(fail({ resultCode: 'ERR-DAY' })), 'dayChanged');
  assert.equal(util.readBatchOutcome(fail({ resultCode: 'BATCH_STATE_INVALID' })), 'stateInvalid');
  assert.equal(util.readBatchOutcome(fail({ resultCode: 'ERR-BUSY' })), 'busy');
  assert.equal(util.readBatchOutcome(fail({ resultCode: 'BATCH_RUNNING' })), 'running');
  assert.equal(util.readBatchOutcome(fail({ resultCode: 'ITEMS_INCOMPLETE' })), 'incomplete');
  assert.equal(util.readBatchOutcome(fail({ resultCode: 'REQUEST_ID_CONFLICT' })), 'conflict');
  assert.equal(util.readBatchOutcome(fail(null)), 'error');
  assert.equal(util.settlesIntent('ok'), true);
  assert.equal(util.settlesIntent('duplicate'), true);
  assert.equal(util.settlesIntent('stoppedByDay'), true, 'đã nhận bảng: phần còn lại đi bằng «Tiếp tục»');
  for (const k of ['dayChanged', 'stateInvalid', 'running', 'incomplete', 'conflict', 'busy', 'error']) assert.equal(util.settlesIntent(k), false, k);
});

test('phòng đã đổi sau lô: chỉ dòng Đã xử lý / «Không có thay đổi» mà trạng thái đang lưu khác đích của CHÍNH lô đó', () => {
  const batches = [{ batchNo: 1, batchId: 11, status: 2, targetStatus: 2 }, { batchNo: 2, batchId: 12, status: 2, targetStatus: 3 }];
  const items = [
    item(1, 1, 1, null, 2), item(1, 2, 1, null, 0), item(1, 3, 2, 'NO_CHANGE', 0), item(1, 4, 2, 'ROOM_INACTIVE', 0), item(1, 5, 2, 'NOT_FOUND', null),
    item(1, 6, 3, 'ERR-STATE', 0), item(1, 7, 0, 'ERR-DAY', 0), item(2, 8, 1, null, 3), item(2, 9, 1, null, 2), item(1, 10, 1, null, null),
  ];
  assert.deepEqual(util.changedSince({ batches, items }).map((x) => x.itemNo), [2, 3, 9]);
  assert.deepEqual(util.changedSince({ batches: [], items }), [], 'không biết đích ⇒ không kết luận');
  assert.deepEqual(util.changedSince(null), []);
});

test('Thử lại chỉ dòng Lỗi và không khi còn lô dừng; Tiếp tục chỉ dòng «Chưa xử lý (ERR-DAY)»; mong đợi = cột «Trạng thái hiện tại»', () => {
  const result = {
    batches: [{ batchNo: 1, batchId: 11, status: 3 }],
    items: [item(1, 1, 1), item(1, 2, 3, 'ERR-STATE', 2), item(1, 3, 2, 'NO_CHANGE'), item(1, 4, 3, 'ERR-BUSY', 0)],
  };
  assert.equal(util.canRetry(result), true);
  assert.deepEqual(util.rowCommands(util.errorRows(result)), [
    { batchId: 11, itemNo: 2, expectedHousekeepingStatus: 2 },
    { batchId: 11, itemNo: 4, expectedHousekeepingStatus: 0 },
  ]);
  assert.equal(util.canResume(result), false);

  const stopped = { batches: [{ batchNo: 1, batchId: 11, status: 4 }], items: [item(1, 1, 1), item(1, 2, 3, 'ERR-STATE', 2), item(1, 3, 0, 'ERR-DAY', 0), item(1, 4, 0, null, 0)] };
  assert.equal(util.canRetry(stopped), false, 'còn lô Dừng do ERR-DAY ⇒ máy chủ từ chối Thử lại');
  assert.equal(util.canResume(stopped), true);
  assert.deepEqual(util.dayStoppedRows(stopped).map((x) => x.itemNo), [3], 'chỉ dòng mang ERR-DAY, không dòng chưa tới lượt');
  assert.equal(util.canResume({ batches: [{ status: 2 }], items: [] }), false);
});

test('lô kẹt «Đang chạy»: dòng chưa chạy (chưa có mã) của CHÍNH lô Đang chạy đi kèm dòng Lỗi; dòng đã có mã, dòng của lô khác, lô không Đang chạy thì không', () => {
  const result = {
    batches: [{ batchNo: 1, batchId: 11, status: 3 }, { batchNo: 2, batchId: 12, status: 1 }, { batchNo: 3, batchId: 13, status: 4 }],
    items: [
      item(1, 1, 3, 'ERR-STATE', 2),      // lô 1: dòng Lỗi
      item(1, 2, 1),                      // lô 1 xong: không phải dòng kẹt
      item(2, 3, 0, null, 0),             // lô 2 Đang chạy, chưa chạy ⇒ kẹt
      item(2, 4, 0, null, 3),             // lô 2 Đang chạy, chưa chạy ⇒ kẹt
      item(2, 5, 1),                      // lô 2: đã có kết quả ⇒ KHÔNG chạy lại (lessons #26)
      item(2, 6, 0, 'ERR-DAY', 0),        // lô 2: đã có mã ⇒ không
      item(3, 7, 0, null, 0),             // lô 3 dừng do đổi ngày (không Đang chạy) ⇒ việc của «Tiếp tục»
    ],
  };
  assert.deepEqual(util.stuckRows(result).map((x) => x.itemNo), [3, 4]);
  assert.deepEqual(util.retryRows(result).map((x) => x.itemNo), [1, 3, 4], 'Lỗi trước, rồi dòng kẹt');
  assert.deepEqual(util.rowCommands(util.stuckRows(result)).map((x) => x.expectedHousekeepingStatus), [0, 3], 'mong đợi = giá trị đang hiện');
  assert.deepEqual(util.stuckRows({ batches: [{ batchNo: 1, batchId: 11, status: 2 }], items: [item(1, 1, 0)] }), [], 'không lô Đang chạy ⇒ không có dòng kẹt');
  assert.deepEqual(util.stuckRows(null), []);
  assert.deepEqual(util.retryRows(undefined), []);
});

test('trang 100 dòng, ngày chỉ-NGÀY không lệch múi giờ', () => {
  const rows = Array.from({ length: 250 }, (_, i) => i);
  assert.equal(util.pageOf(rows, 0).length, 100);
  assert.equal(util.pageOf(rows, 2).length, 50);
  assert.equal(util.pageOf(rows, 2)[0], 200);
  assert.equal(util.toDateOnly('2026-12-01T00:00:00'), '2026-12-01');
  assert.equal(util.toDateOnly(new Date(2026, 11, 1, 0, 0, 0)), '2026-12-01');
  assert.equal(util.toDateOnly('01/12/2026'), null);
  assert.equal(util.showDate('2026-12-01T00:00:00'), '01/12/2026');
});

test('Sao chép danh sách lỗi (dev 2026-12-24, Q7): STT LIỀN 1..n (không phải số lô / số dòng trong lô), cột Phòng · Lý do đọc được · Mã gốc cách nhau bằng TAB, mã KHÔNG trộn vào câu lý do', () => {
  const items = [item(1, 1, 1), item(2, 5, 3, 'ERR-BUSY'), item(2, 6, 0, 'ERR-DAY'), item(1, 2, 2, 'NO_CHANGE')];
  const label = (c) => (c === 'ERR-BUSY' ? 'Phòng đang được xử lý' : c === 'ERR-DAY' ? 'Đã đổi ngày' : '');
  const text = util.errorListText({ items }, label);
  assert.equal(text, '1\tP5\tPhòng đang được xử lý\tERR-BUSY\n2\tP6\tĐã đổi ngày\tERR-DAY');
  const rows = text.split('\n').map((line) => line.split('\t'));
  assert.deepEqual(rows.map((r) => r.length), [4, 4], 'đúng bốn cột mỗi dòng');
  assert.deepEqual(rows.map((r) => r[0]), ['1', '2'], 'STT liền từ 1, KHÔNG phải itemNo (5, 6) hay batchNo (2)');
  for (const r of rows) assert.doesNotMatch(r[2], /ERR-/, 'cột Lý do không chứa mã');
  // Dòng «Chưa xử lý» không có mã: Lý do + Mã để trống nhưng vẫn đủ cột; STT vẫn liền qua các lô.
  assert.equal(util.errorListText({ items: [item(1, 7, 3, 'ERR-BUSY'), item(3, 9, 0, null)] }, label), '1\tP7\tPhòng đang được xử lý\tERR-BUSY\n2\tP9\t\t');
  // Câu lý do / mã có tab hoặc xuống dòng không làm vỡ cột khi dán vào bảng tính.
  assert.equal(util.errorListText({ items: [item(1, 1, 3, 'X')] }, () => 'a\tb\nc'), '1\tP1\ta b c\tX');
  assert.equal(util.errorListText({ items: [item(1, 1, 1)] }, label), '', 'không dòng lỗi ⇒ rỗng');
  assert.equal(util.errorListText(null, label), '');
});
