// =============================================================================
// room-plan-hk-api.util.test.mjs — đổi KẾT QUẢ của API Housekeeping (CHỈ GỌI) sang dòng kết quả của Sơ đồ phòng (decisions #24): Update / QuickUpdate (OK · NO_CHANGE · ERR-STATE · ERR-BUSY · NOT_FOUND ·
//   ROOM_INACTIVE · lỗi chung), HOÀN TÁC = QuickUpdate đảo chiều với giá trị mong đợi = giá trị vừa đặt (R-05-03-40), bảng kết quả lô (Processed · Skipped · Error · NotProcessed = ERR-DAY ⇒ «Tiếp tục»
//   gửi BatchResume đúng dòng), thân lệnh BatchUpdate / BatchRetry / BatchResume đủ trường.
//   Chạy: `node --test scripts/tests/room-plan-hk-api.util.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.ROOM_PLAN_DIR || join(APP, 'features', 'main', 'room-plan');
const { mod, cleanup } = await loadTs(join(DIR, 'room-plan-hk-api.util.ts'));
const { mod: hkUtil, cleanup: cleanup2 } = await loadTs(join(APP, 'features', 'main', 'housekeeping', 'housekeeping.util.ts'));
after(() => { cleanup(); cleanup2(); });

const room = { id: 7, code: '107', housekeepingStatus: 0 };
const out = (kind, status = null) => ({ kind, message: '', status, note: null });

test('Update / QuickUpdate: OK ⇒ done; NO_CHANGE / ROOM_INACTIVE ⇒ skipped; ERR-STATE mang giá trị người khác vừa đặt; ERR-BUSY / NOT_FOUND ⇒ error; lỗi chung ⇒ null', () => {
  const ok = mod.rowOfUpdate(room, 1, out('ok'));
  assert.deepEqual([ok.outcome, ok.from, ok.to, ok.errorCode, ok.skipReason], ['done', 0, 1, '', '']);
  const same = mod.rowOfUpdate(room, 0, out('noChange', 0));
  assert.deepEqual([same.outcome, same.skipReason, same.to], ['skipped', 'noChange', 0]);
  assert.equal(mod.rowOfUpdate(room, 1, out('inactive')).skipReason, 'outOfSet');
  const state = mod.rowOfUpdate(room, 1, out('errState', 3));
  assert.deepEqual([state.outcome, state.errorCode, state.from, state.to], ['error', 'ERR-STATE', 0, 3], 'ô lấy giá trị máy chủ (3), không phải giá trị mình muốn (1)');
  assert.equal(mod.rowOfUpdate(room, 1, out('busy')).errorCode, 'ERR-BUSY');
  assert.equal(mod.rowOfUpdate(room, 1, out('notFound')).errorCode, 'NOT_FOUND');
  assert.equal(mod.rowOfUpdate(room, 1, out('error')), null, 'lỗi chung ⇒ nơi gọi khôi phục + báo lỗi');
});

test('kết cục đọc từ phong bì thật (readUpdateOutcome) đi đúng dòng: OK / NO_CHANGE / ERR-STATE / ERR-BUSY', () => {
  const env = (status, code, hkStatus) => ({ status, message: '', data: { roomId: 7, resultCode: code, housekeepingStatus: hkStatus } });
  assert.equal(mod.rowOfUpdate(room, 2, hkUtil.readUpdateOutcome(env(true, 'OK', 2))).outcome, 'done');
  assert.equal(mod.rowOfUpdate(room, 0, hkUtil.readUpdateOutcome(env(true, 'NO_CHANGE', 0))).skipReason, 'noChange');
  const st = mod.rowOfUpdate(room, 2, hkUtil.readUpdateOutcome(env(false, 'ERR-STATE', 4)));
  assert.deepEqual([st.errorCode, st.to], ['ERR-STATE', 4]);
  assert.equal(mod.rowOfUpdate(room, 2, hkUtil.readUpdateOutcome(env(false, 'ERR-BUSY'))).errorCode, 'ERR-BUSY');
  assert.equal(mod.rowOfUpdate(room, 2, hkUtil.readUpdateOutcome({ status: false, message: 'x', data: null })), null);
});

test('HOÀN TÁC = QuickUpdate đảo chiều: đích = giá trị trước, mong đợi = giá trị VỪA ĐẶT (R-05-03-40); bấm thường: mong đợi = giá trị đang hiện', () => {
  // Bẩn(0) → Đang dọn(1): lệnh thường
  assert.deepEqual(hkUtil.buildQuickPayload({ id: 7, housekeepingStatus: 0 }, 1), { roomId: 7, housekeepingStatus: 1, expectedHousekeepingStatus: 0 });
  // hoàn tác: đặt về Bẩn(0), mong đợi Đang dọn(1) vừa đặt — người khác đã đổi tiếp thì máy chủ trả ERR-STATE, không ghi đè
  assert.deepEqual(mod.undoCommand(7, 1, 0), { roomId: 7, housekeepingStatus: 0, expectedHousekeepingStatus: 1 });
});

const item = (over) => ({ batchNo: 1, batchId: 5, itemNo: 1, roomId: 1, roomCode: '101', result: 1, resultCode: 'OK', currentStatus: 2, ...over });
const batch = (items, over = {}) => ({ requestId: 'rq-1', resultCode: 'OK', isDuplicate: false, batches: [{ batchNo: 1, batchId: 5, status: 2, targetStatus: 2 }], items, processedCount: 0, skippedCount: 0, errorCount: 0, notProcessedCount: 0, ...over });
const before = new Map([[1, 0], [2, 2], [3, 1], [4, 0], [5, 0]]);

test('bảng kết quả lô: Processed ⇒ done · Skipped ⇒ skipped · Error ⇒ error (ERR-STATE mang giá trị hiện tại) · NotProcessed ⇒ pending ERR-DAY; giữ Lô + STT', () => {
  const rows = mod.rowsOfBatch(batch([
    item({ roomId: 1, itemNo: 1, result: 1 }),
    item({ roomId: 2, roomCode: '102', itemNo: 2, result: 2, resultCode: 'NO_CHANGE', currentStatus: 2 }),
    item({ roomId: 3, roomCode: '103', itemNo: 3, result: 3, resultCode: 'ERR-STATE', currentStatus: 4 }),
    item({ roomId: 4, roomCode: '104', itemNo: 4, result: 3, resultCode: 'ERR-BUSY', currentStatus: 0 }),
    item({ roomId: 5, roomCode: '105', itemNo: 5, result: 0, resultCode: 'ERR-DAY', currentStatus: 0 }),
  ]), 2, (id) => before.get(id));
  assert.deepEqual(rows.map((r) => r.outcome), ['done', 'skipped', 'error', 'error', 'pending']);
  assert.deepEqual([rows[0].from, rows[0].to], [0, 2], 'trước lô → đích');
  assert.equal(rows[1].skipReason, 'noChange');
  assert.deepEqual([rows[2].errorCode, rows[2].to], ['ERR-STATE', 4]);
  assert.equal(rows[3].errorCode, 'ERR-BUSY');
  assert.deepEqual([rows[4].errorCode, rows[4].batchId, rows[4].itemNo], ['ERR-DAY', 5, 5]);
  assert.ok(rows.every((r) => r.batchId === 5 && typeof r.itemNo === 'number'));
  assert.equal(mod.stoppedByDay(rows), true);
  assert.equal(mod.stoppedByDay(rows.slice(0, 4)), false);
  assert.equal(mod.rowsOfBatch(batch([item({ result: 2, resultCode: 'ROOM_INACTIVE' })]), 2, () => 0)[0].skipReason, 'outOfSet');
  // ERR-ROW = lỗi bất ngờ của dòng / dòng của lô kẹt; mã lạ khác và kết quả lạ cũng là lỗi chung — KHÔNG được nói «đang đóng ngày». Vẫn là dòng lỗi (thử lại được).
  for (const over of [{ result: 3, resultCode: 'ERR-ROW' }, { result: 3, resultCode: 'MA-LA' }, { result: 3, resultCode: null }, { result: 9 }]) {
    const [row] = mod.rowsOfBatch(batch([item(over)]), 2, () => 0);
    assert.deepEqual([row.outcome, row.errorCode], ['error', 'ERR-ROW'], JSON.stringify(over));
  }
  assert.deepEqual(mod.rowsOfBatch(null, 2, () => 0), []);
});

test('chỉ lấy lại các phòng đã gửi khi Thử lại / Tiếp tục (bảng gộp trả đủ mọi dòng của ý định)', () => {
  const result = batch([item({ roomId: 1 }), item({ roomId: 3, itemNo: 3, result: 1 }), item({ roomId: 5, itemNo: 5 })]);
  assert.deepEqual(mod.rowsOfBatch(result, 2, () => 0, [3, 5]).map((r) => r.roomId), [3, 5]);
});

test('ERR-DAY ⇒ «Tiếp tục (n)» = BatchResume: dòng gửi kèm = Lô + STT + giá trị mong đợi là buồng phòng ĐANG LƯU; chỉ các phòng được chọn', () => {
  const rows = mod.rowsOfBatch(batch([
    item({ roomId: 1, itemNo: 1, result: 1 }),
    item({ roomId: 4, itemNo: 2, result: 0, resultCode: 'ERR-DAY', currentStatus: 3 }),
    item({ roomId: 5, itemNo: 3, result: 0, resultCode: 'ERR-DAY', currentStatus: 0 }),
  ], { batches: [{ batchNo: 1, batchId: 5, status: 4, targetStatus: 2 }] }), 2, (id) => before.get(id));
  const pending = rows.filter((r) => r.outcome === 'pending').map((r) => r.roomId);
  assert.deepEqual(pending, [4, 5]);
  assert.deepEqual(mod.rowCommandsOf(rows, pending), [
    { batchId: 5, itemNo: 2, expectedHousekeepingStatus: 3 },
    { batchId: 5, itemNo: 3, expectedHousekeepingStatus: 0 },
  ]);
  assert.deepEqual(mod.rowCommandsOf(rows, [5]).map((x) => x.itemNo), [3]);
  // lô đã dừng vì ngày ⇒ máy chủ nhận «Tiếp tục»; thân lệnh Resume mang ngày hệ thống MỚI + lô gốc
  const attempt = { requestId: 'rq-2' };
  const body = { requestId: attempt.requestId, batchRequestId: 'rq-1', expectedDate: '2026-12-07', items: mod.rowCommandsOf(rows, pending) };
  assert.deepEqual(Object.keys(body), ['requestId', 'batchRequestId', 'expectedDate', 'items']);
  assert.equal(hkUtil.canResume(batch([item({ result: 0, resultCode: 'ERR-DAY' })], { batches: [{ batchNo: 1, batchId: 5, status: 4, targetStatus: 2 }] })), true);
});

test('Thử lại dòng lỗi (BatchRetry): chỉ dòng Error có Lô + STT; mong đợi = giá trị đang lưu của dòng', () => {
  const rows = mod.rowsOfBatch(batch([
    item({ roomId: 3, itemNo: 3, result: 3, resultCode: 'ERR-STATE', currentStatus: 4 }),
    item({ roomId: 4, itemNo: 4, result: 3, resultCode: 'ERR-BUSY', currentStatus: 0 }),
  ]), 2, (id) => before.get(id));
  assert.deepEqual(mod.rowCommandsOf(rows, [3, 4]), [{ batchId: 5, itemNo: 3, expectedHousekeepingStatus: 4 }, { batchId: 5, itemNo: 4, expectedHousekeepingStatus: 0 }]);
  const noKey = [{ roomId: 9, code: '109', outcome: 'error', skipReason: '', errorCode: 'ERR-BUSY', from: 0, to: 0 }];
  assert.deepEqual(mod.rowCommandsOf(noKey, [9]), [], 'dòng thiếu Lô / STT không gửi');
});

test('thay đổi cần phản ánh lên màn: done ⇒ giá trị đích; ERR-STATE ⇒ giá trị người khác vừa đặt; còn lại không đổi', () => {
  const rows = mod.rowsOfBatch(batch([
    item({ roomId: 1, result: 1 }),
    item({ roomId: 3, itemNo: 3, result: 3, resultCode: 'ERR-STATE', currentStatus: 4 }),
    item({ roomId: 4, itemNo: 4, result: 3, resultCode: 'ERR-BUSY', currentStatus: 0 }),
    item({ roomId: 2, itemNo: 2, result: 2, resultCode: 'NO_CHANGE' }),
  ]), 2, (id) => before.get(id));
  assert.deepEqual(mod.changesOf(rows), [{ roomId: 1, value: 2 }, { roomId: 3, value: 4 }]);
});

test('lô BatchUpdate: MỘT RequestId cho mỗi ý định (giữ khi bấm lại — lessons #22), thân đủ trường, mong đợi = buồng phòng lúc chọn', () => {
  const items = [{ roomId: 1, expectedHousekeepingStatus: 0 }, { roomId: 2, expectedHousekeepingStatus: 2 }];
  const f1 = hkUtil.batchFingerprint(2, '2026-12-06', items);
  assert.equal(f1, hkUtil.batchFingerprint(2, '2026-12-06', items), 'cùng ý định ⇒ cùng dấu (RequestIntent dùng lại mã)');
  assert.notEqual(f1, hkUtil.batchFingerprint(3, '2026-12-06', items), 'đổi đích ⇒ ý định mới');
  assert.notEqual(f1, hkUtil.batchFingerprint(2, '2026-12-06', items.slice(0, 1)));
});

test('hkDetailOf: hộp «kèm ghi chú» lấy trạng thái / nhãn nâng cao MỚI NHẤT của GetRoomDetail, ghi chú + giờ cập nhật cuối', () => {
  const cur = { id: 7, code: '107', status: 0, displayStatus: 4, housekeepingStatus: 0, advancedNoteNames: ['Cũ'], roomTypeId: 1 };
  const d = mod.hkDetailOf(cur, { id: 7, code: '107', status: 0, displayStatus: 5, housekeepingStatus: 1, housekeepingNote: 'Thay ga', housekeepingUpdatedAt: '2026-12-06T10:00:00', advancedNoteNames: ['VIP'], reservations: [] });
  assert.deepEqual([d.room.housekeepingStatus, d.room.displayStatus, d.room.advancedNoteNames, d.note, d.updatedAt], [1, 5, ['VIP'], 'Thay ga', '2026-12-06T10:00:00']);
  assert.equal(d.room.roomTypeId, 1, 'giữ phần còn lại của phòng');
  const empty = mod.hkDetailOf(cur, { id: 7, code: '107', status: 0, displayStatus: 4, housekeepingStatus: 0, advancedNoteNames: undefined, reservations: [] });
  assert.deepEqual([empty.note, empty.updatedAt, empty.room.advancedNoteNames], ['', null, []]);
});

test('bảng của lần gửi trước: «đã xử lý» / «đã đúng sẵn» mà phòng nay lệch đích ⇒ changed (đang là giá trị máy chủ), không phải done / bỏ qua', () => {
  const rows = mod.rowsOfBatch(batch([
    item({ roomId: 1, result: 1, currentStatus: 0 }),
    item({ roomId: 2, itemNo: 2, result: 2, resultCode: 'NO_CHANGE', currentStatus: 4 }),
    item({ roomId: 3, itemNo: 3, result: 2, resultCode: 'ROOM_INACTIVE', currentStatus: 0 }),
    item({ roomId: 4, itemNo: 4, result: 1, currentStatus: null }),
  ]), 2, (id) => before.get(id));
  assert.deepEqual(rows.map((r) => [r.outcome, r.to]), [['changed', 0], ['changed', 4], ['skipped', 0], ['done', 2]]);
  assert.deepEqual(mod.changesOf(rows), [{ roomId: 1, value: 0 }, { roomId: 2, value: 4 }, { roomId: 4, value: 2 }]);
});
