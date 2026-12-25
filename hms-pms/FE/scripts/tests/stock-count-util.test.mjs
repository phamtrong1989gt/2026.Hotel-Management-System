// =============================================================================
// stock-count-util.test.mjs — canh HÀM THUẦN của module Kiểm kê (src/app/features/main/stock-count/stock-count.util.ts):
//   (1) kiểm ô: số đếm R-12-04-15 · lý do R-12-04-5 · ghi chú dòng R-12-04-6 · ghi chú duyệt / lý do từ chối R-12-06-7/17 · ngưỡng CF-21 R-12-06-27;
//   (2) ĐẾM MÙ (DEV CHỐT 1): dòng `stockHidden` không hiện tồn sổ — kể cả khi máy chủ lỡ trả số; (3) sửa theo trang R-12-04-18: chỉ dòng THẬT đổi vào thân Lưu nháp, ô sai khoá;
//   (4) thân lệnh so sánh-rồi-ghi R-12-04-35 + Ghi phiếu KHÔNG mang tồn R-12-04-21 + Xác nhận tồn mới mang tồn lúc ghi R-12-04-34 + Duyệt mang tồn hiện tại ĐÃ HIỆN R-12-06-11;
//   (5) người thứ hai R-12-06-4 / quá ngày R-12-06-8, 9; (6) nút Ghi phiếu / Xoá phiếu nháp; (7) kết cục lệnh + ERR-DUP chỉ nhận khi đúng lần đang làm (lessons #22); (8) dừng sau await (lessons #25);
//   (9) tham số mở từ màn tồn kho #38 (R-12-04-8); (10) lần chờ RequestId: mất phản hồi giữ mã, OK / ERR-STATE đổi mã, từ chối rõ không lưu.
//   Đột biến thử trên BẢN SAO: đặt `STOCK_COUNT_FE_DIR` (thư mục bản sao phải nằm CẠNH `stock-transfer`).
//   Chạy: `node --test scripts/tests/stock-count-util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.STOCK_COUNT_FE_DIR || join(APP, 'features', 'main', 'stock-count');
let u;
let m;
let ri;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'stock-count.util.ts'));
  const model = await loadTs(join(DIR, 'stock-count.model.ts'));
  const intent = await loadTs(join(APP, 'features', 'shared', 'request-intent.util.ts'));
  u = util.mod;
  m = model.mod;
  ri = intent.mod;
  cleanups.push(util.cleanup, model.cleanup, intent.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const line = (over = {}) => ({ id: 1, countedQuantity: null, note: null, result: 0, stockHidden: true, expectedStock: null, stockAtPosting: null, currentStock: null, ...over });

test('số đếm: trống hợp lệ khi lưu nháp; 0…9,999,999.999; ≤ 3 số lẻ', () => {
  for (const v of [null, '', undefined, 0, 1.5, 9999999.999, 0.001]) assert.equal(u.countError(v), null, String(v));
  for (const v of [-0.001, 10000000, 9999999.9991, 1.0001, 'abc']) assert.equal(u.countError(v), 'countInvalid', String(v));
});

test('lý do / ghi chú dòng / ghi chú duyệt / ngưỡng: câu theo SRS', () => {
  assert.equal(u.reasonIssue('   '), 'required');
  assert.equal(u.reasonIssue('a'.repeat(400)), null);
  assert.equal(u.reasonIssue(' ' + 'a'.repeat(401)), 'tooLong');
  assert.equal(u.lineNoteTooLong('a'.repeat(400)), false);
  assert.equal(u.lineNoteTooLong('a'.repeat(401)), true);
  assert.equal(u.resolveNoteIssue(null), 'required');
  assert.equal(u.resolveNoteIssue('a'.repeat(501)), 'tooLong');
  assert.equal(u.thresholdIssue(0), null);
  assert.equal(u.thresholdIssue(9999999999999), null);
  assert.equal(u.thresholdIssue(10000000000000), 'tooLong');
  assert.equal(u.thresholdIssue(1.5), 'invalid');
  assert.equal(u.thresholdIssue(-1), 'invalid');
  assert.equal(u.thresholdIssue(null), 'invalid');
});

test('ĐẾM MÙ: dòng stockHidden KHÔNG hiện tồn sổ dù có số; dòng đã lộ thì hiện', () => {
  assert.equal(u.stockShown({ stockHidden: true, expectedStock: 24 }), false);
  assert.equal(u.stockShown({ stockHidden: false, expectedStock: null }), false);
  assert.equal(u.stockShown({ stockHidden: false, expectedStock: 0 }), true);
});

test('ô sửa được CHỈ ở phiếu Nháp và dòng Chưa ghi / Tồn đã đổi (R-12-04-17)', () => {
  assert.equal(u.lineEditable(0, 0), true);
  assert.equal(u.lineEditable(0, 3), true);
  for (const r of [1, 2, 4]) assert.equal(u.lineEditable(0, r), false, `kết quả ${r}`);
  for (const s of [1, 2, 3]) assert.equal(u.lineEditable(s, 0), false, `trạng thái ${s}`);
});

test('Lưu nháp: chỉ dòng THẬT đổi vào thân lệnh; ghi chú cắt; ô sai khoá', () => {
  const lines = [line({ id: 1, countedQuantity: 5, note: 'a' }), line({ id: 2, countedQuantity: 3 }), line({ id: 3 })];
  const edits = new Map([[1, { countedQuantity: 5, note: ' a ' }], [2, { countedQuantity: 4, note: null }], [3, { countedQuantity: null, note: '  ' }]]);
  assert.deepEqual(u.changedLines(lines, edits), [{ lineId: 2, countedQuantity: 4, note: null }]);
  assert.equal(u.hasInvalidEdit(edits, new Set()), false);
  assert.equal(u.hasInvalidEdit(new Map([[1, { countedQuantity: -1, note: null }]]), new Set()), true);
  assert.equal(u.hasInvalidEdit(new Map(), new Set([7])), true, 'ô tiền báo moneyInput (lessons #18) ⇒ khoá');
  assert.deepEqual(u.currentOf(line({ id: 9, countedQuantity: 2, note: 'x' }), new Map()), { countedQuantity: 2, note: 'x' });
});

test('thân lệnh: mốc theo phiếu đã nạp; Ghi phiếu không mang tồn; Xác nhận mang tồn lúc ghi; Duyệt mang tồn hiện tại đã hiện', () => {
  const count = { id: 12, status: 0, updatedDate: '2026-11-21T10:00:00.123' };
  assert.deepEqual(u.statePayload(count, 'r1'), { id: 12, expectedStatus: 0, expectedUpdatedDate: '2026-11-21T10:00:00.123', requestId: 'r1' });
  assert.deepEqual(u.postPayload(count, '2026-11-21', [], 'r2').lines, []);
  assert.equal(u.postPayload(count, '2026-11-21', [], 'r2').expectedDate, '2026-11-21');
  const changed = [line({ id: 1, result: 3, stockAtPosting: 23 }), line({ id: 2, result: 1, stockAtPosting: 5 }), line({ id: 3, result: 3, stockAtPosting: null })];
  assert.deepEqual(u.confirmItems(changed), [{ lineId: 1, expectedStock: 23 }]);
  const seen = new Map([[1, line({ id: 1, result: 0, currentStock: 8 })], [2, line({ id: 2, result: 2, currentStock: 4 })], [3, line({ id: 3, result: 3, currentStock: 0 })], [4, line({ id: 4, result: 0, currentStock: null })]]);
  assert.deepEqual(u.approveItems(seen), [{ lineId: 1, expectedStock: 8 }, { lineId: 3, expectedStock: 0 }]);
});

test('người thứ hai + quá ngày (R-12-06-4, 8, 9)', () => {
  assert.equal(u.isOwner({ createdUser: 7, submittedUser: 9 }, 7), true);
  assert.equal(u.isOwner({ createdUser: 7, submittedUser: 9 }, 9), true);
  assert.equal(u.isOwner({ createdUser: 7, submittedUser: 9 }, 8), false);
  const d = { status: 1, canResolve: true, isOverdue: false, systemDate: '2026-11-21' };
  assert.equal(u.approveAllowed(d), true);
  assert.equal(u.approveAllowed({ ...d, canResolve: false }), false);
  assert.equal(u.approveAllowed({ ...d, isOverdue: true }), false);
  assert.equal(u.approveAllowed({ ...d, systemDate: null }), false);
  assert.equal(u.rejectAllowed({ ...d, isOverdue: true }), true, 'phiếu quá ngày vẫn Từ chối được');
  assert.equal(u.rejectAllowed({ ...d, canResolve: false }), false);
  assert.equal(u.rejectAllowed({ ...d, status: 2 }), false);
});

test('Ghi phiếu / Xoá phiếu nháp bật đúng điều kiện', () => {
  const d = { status: 0, systemDate: '2026-11-21', lineCount: 2, missingCountLineCount: 0, doneLineCount: 0 };
  assert.equal(u.postAllowed(d), true);
  assert.equal(u.postAllowed({ ...d, systemDate: null }), false);
  assert.equal(u.postAllowed({ ...d, lineCount: 0 }), false);
  assert.equal(u.postAllowed({ ...d, missingCountLineCount: 1 }), true, 'thiếu số đếm KHÔNG khoá nút — bấm thì chỉ ra dòng thiếu (L6)');
  assert.equal(u.postAllowed({ ...d, status: 1 }), false);
  assert.equal(u.deleteAllowed(d), true);
  assert.equal(u.deleteAllowed({ ...d, doneLineCount: 1 }), false);
  assert.equal(u.deleteAllowed({ ...d, status: 1 }), false);
});

test('kết cục lệnh + ERR-DUP chỉ nhận khi đúng lần đang làm', () => {
  assert.equal(u.outcomeKind(true, 'OK', '', false), 'ok');
  assert.equal(u.outcomeKind(true, 'ERR-DUP', '', false), 'dup');
  assert.equal(u.outcomeKind(false, 'ERR-STATE', '', false), 'state');
  assert.equal(u.outcomeKind(false, 'ERR-DAY', '', false), 'day');
  assert.equal(u.outcomeKind(false, 'ERR-INPUT', '', false), 'day');
  assert.equal(u.outcomeKind(false, 'ERR-BUSY', '', false), 'busy');
  assert.equal(u.outcomeKind(false, 'COUNT_INVALID', 'Lines', true), 'lines');
  assert.equal(u.outcomeKind(false, 'INVALID', 'Reason', false), 'field');
  assert.equal(u.dupAccepted({ ownRepeat: true, sameContent: true }, true), true);
  assert.equal(u.dupAccepted({ ownRepeat: false, sameContent: true }, true), false);
  assert.equal(u.dupAccepted({ ownRepeat: true, sameContent: false }, true), false);
  assert.equal(u.dupAccepted({ ownRepeat: true, sameContent: true }, false), false);
});

test('dừng sau await (lessons #25)', () => {
  assert.equal(u.mustStop(false, 1, 1, false), false);
  assert.equal(u.mustStop(true, 1, 1, false), true);
  assert.equal(u.mustStop(false, 1, 2, false), true);
  assert.equal(u.mustStop(false, 1, 1, true), true);
});

test('mở từ màn tồn kho #38: productId bắt buộc, warehouseId tuỳ chọn; kho mặc định', () => {
  assert.deepEqual(u.prefillOf({ productId: '5', warehouseId: '2' }), { productId: 5, warehouseId: 2 });
  assert.deepEqual(u.prefillOf({ productId: 5 }), { productId: 5, warehouseId: null });
  assert.equal(u.prefillOf({ warehouseId: 2 }), null);
  assert.equal(u.prefillOf({ productId: 'x' }), null);
  const w = [{ id: 1, isActive: true, isMain: false }, { id: 2, isActive: true, isMain: true }, { id: 3, isActive: false, isMain: false }];
  assert.equal(u.defaultWarehouseId(w, null), 2);
  assert.equal(u.defaultWarehouseId(w, 1), 1);
  assert.equal(u.defaultWarehouseId(w, 3), 2, 'kho đã ngừng không điền sẵn');
  assert.equal(u.defaultWarehouseId([], null), null);
});

test('dấu nội dung bỏ requestId và ổn định theo thứ tự khoá', () => {
  assert.equal(u.fingerprintOf({ b: 1, a: [{ y: 2, x: 1 }], requestId: 'r1' }), u.fingerprintOf({ a: [{ x: 1, y: 2 }], requestId: 'r2', b: 1 }));
  assert.notEqual(u.fingerprintOf({ a: 1 }), u.fingerprintOf({ a: 2 }));
});

test('lần chờ RequestId: mất phản hồi giữ mã · OK / ERR-STATE đổi mã · từ chối rõ không lưu', () => {
  const store = new Map();
  const storage = { getItem: (k) => store.get(k) ?? null, setItem: (k, v) => store.set(k, v), removeItem: (k) => store.delete(k) };
  let n = 0;
  const intent = new ri.RequestIntent(storage, ri.pendingKey('stock-count', 7, 3, 'post:12'), new Map(), () => `id-${++n}`);
  const fp = u.fingerprintOf(u.postPayload({ id: 12, status: 0, updatedDate: null }, '2026-11-21', [], ''));
  const first = intent.next(fp);
  const again = intent.next(fp);                                         // mất phản hồi ⇒ bấm lại
  assert.equal(again.requestId, first.requestId);
  assert.equal(ri.readCommandOutcome({ status: true, data: { resultCode: 'OK' } }).settled, true);
  intent.settle(first.requestId);
  assert.notEqual(intent.next(fp).requestId, first.requestId, 'sau OK là ý định mới');
  const state = ri.readCommandOutcome({ status: false, message: 'x', data: { resultCode: 'ERR-STATE' } });
  assert.equal(state.settled, true);
  const rejected = ri.readCommandOutcome({ status: false, message: 'x', field: 'Lines', data: { resultCode: 'COUNT_INVALID' } });
  assert.equal(rejected.rejected, true);
  assert.equal(rejected.settled, false);
});

test('ô Số đếm (A-139 (4)): chuỗi xấu / lỗi moneyInput / ngoài khoảng ⇒ bad và KHÔNG thành «xoá số đếm»', () => {
  assert.deepEqual(u.countInputState(null, { moneyInput: { messageKey: 'validate.moneyFormat' } }), { bad: true, value: null }, '"abc" / "1,2345" ⇒ lõi trả null + moneyInput');
  assert.deepEqual(u.countInputState(-1, null), { bad: true, value: null }, '"-1"');
  assert.deepEqual(u.countInputState(1.2345, null), { bad: true, value: null }, '1,2345 quá 3 lẻ');
  assert.deepEqual(u.countInputState('abc', null), { bad: true, value: null });
  assert.deepEqual(u.countInputState(null, null), { bad: false, value: null }, 'ô để trống thật ⇒ xoá số đếm hợp lệ');
  assert.deepEqual(u.countInputState(12.5, {}), { bad: false, value: 12.5 });
});

test('luồng M3: gõ sai không xoá số đã lưu, khoá lưu; sửa đúng thì lưu được', () => {
  const rows = [line({ id: 1, countedQuantity: 7 })];
  const edits = new Map();
  const bad = new Set();
  // mô phỏng onCountInput: ô báo moneyInput ⇒ đánh dấu, GIỮ bản sửa
  const type = (value, errors) => { const st = u.countInputState(value, errors); if (st.bad) { bad.add(1); return; } bad.delete(1); edits.set(1, { ...u.currentOf(rows[0], edits), countedQuantity: st.value }); };
  type(null, { moneyInput: {} });
  assert.equal(u.hasInvalidEdit(edits, bad), true, 'khoá Lưu nháp / Ghi phiếu / đổi trang');
  assert.deepEqual(u.changedLines(rows, edits), [], 'số đã lưu 7 KHÔNG bị gửi thành null');
  type(9, null);
  assert.equal(u.hasInvalidEdit(edits, bad), false);
  assert.deepEqual(u.changedLines(rows, edits), [{ lineId: 1, countedQuantity: 9, note: null }]);
});

test('luồng lưu ngầm rồi lệnh kế tiếp (review major 4): lệnh sau mang MỐC MỚI, không ERR-STATE; dòng đã lưu hết sửa dở', () => {
  let detail = { id: 12, status: 0, updatedDate: '2026-11-21T10:00:00.100' };
  const rows = [line({ id: 1, countedQuantity: 5, note: null }), line({ id: 2, countedQuantity: 3 })];
  const edits = new Map([[1, { countedQuantity: 6, note: 'tủ 101' }]]);
  const sent = u.changedLines(rows, edits);
  const saved = { id: 12, status: 0, updatedDate: '2026-11-21T10:00:05.200' };
  detail = u.applySavedStamp(detail, saved);
  const merged = u.mergeSavedLines(rows, sent, edits);
  assert.equal(u.postPayload(detail, '2026-11-21', [], 'r').expectedUpdatedDate, '2026-11-21T10:00:05.200');
  assert.equal(edits.size, 0);
  assert.deepEqual(merged.map((x) => x.countedQuantity), [6, 3]);
  assert.equal(merged[0].note, 'tủ 101');
  assert.deepEqual(u.changedLines(merged, edits), []);
  assert.equal(u.applySavedStamp(detail, null), detail, 'không có kết quả ⇒ giữ');
  assert.equal(u.applySavedStamp(detail, { updatedDate: null, status: 1 }).status, 1);
});

test('model: trạng thái / kết quả khớp enum máy chủ; quyền đủ tám hành động', () => {
  assert.deepEqual(m.STOCK_COUNT_STATUS, { Draft: 0, PendingApproval: 1, Posted: 2, Rejected: 3 });
  assert.deepEqual(m.STOCK_COUNT_LINE_RESULT, { NotPosted: 0, Posted: 1, Matched: 2, StockChanged: 3, Skipped: 4 });
  assert.deepEqual([...m.STOCK_COUNT_ROLE_ACTIONS], ['Index', 'Detail', 'Create', 'Edit', 'Post', 'Delete', 'Approve', 'Reject']);
  assert.equal(m.STOCK_SETTING_CONTROLLER, 'StockSetting');
});

test('L6: số «chưa đếm» tính cả số vừa gõ chưa lưu; dòng không cần ghi không tính', () => {
  const rows = [line({ id: 1 }), line({ id: 2, countedQuantity: 3 }), line({ id: 3, result: 1 })];
  assert.equal(u.missingNow(4, rows, new Map()), 4);
  assert.equal(u.missingNow(4, rows, new Map([[1, { countedQuantity: 0, note: null }]])), 3, 'gõ 0 là đã đếm');
  assert.equal(u.missingNow(4, rows, new Map([[2, { countedQuantity: null, note: null }]])), 5, 'xoá số đã lưu');
  assert.equal(u.missingNow(4, rows, new Map([[1, { countedQuantity: null, note: 'x' }]])), 4, 'chỉ sửa ghi chú');
  assert.equal(u.missingNow(4, rows, new Map([[3, { countedQuantity: 9, note: null }]])), 4);
  assert.equal(u.missingNow(0, rows, new Map([[1, { countedQuantity: 1, note: null }]])), 0, 'không âm');
});

test('L6: ô trống bị đánh dấu countRequired vẫn là bản sửa hợp lệ, không khoá Lưu nháp', () => {
  assert.deepEqual(u.countInputState(null, { countRequired: { messageKey: 'x' } }), { bad: false, value: null });
  assert.deepEqual(u.countInputState(2, { countRequired: {} }), { bad: false, value: 2 });
  assert.equal(u.countInputState(null, { countRequired: {}, moneyInput: {} }).bad, true);
});

test('L4: tham số SearchLines của màn đếm và màn xem (lọc ở máy chủ)', () => {
  assert.deepEqual(u.countLineQuery(5, 'all', '  ', 1, 50), { stockCountId: 5, pageIndex: 1, pageSize: 50 });
  assert.deepEqual(u.countLineQuery(5, 'missing', ' bia ', 2, 100), { stockCountId: 5, pageIndex: 2, pageSize: 100, key: 'bia', notCounted: true });
  assert.deepEqual(u.countLineQuery(5, 'changed', '', 1, 50), { stockCountId: 5, pageIndex: 1, pageSize: 50, result: 3 });
  assert.deepEqual(u.viewLineQuery(5, 'all', '', 1, 50), { stockCountId: 5, pageIndex: 1, pageSize: 50 });
  assert.deepEqual(u.viewLineQuery(5, 'diff', 'x', 1, 50), { stockCountId: 5, pageIndex: 1, pageSize: 50, key: 'x', hasDifference: true });
  assert.deepEqual(u.viewLineQuery(5, 'over', '', 3, 50), { stockCountId: 5, pageIndex: 3, pageSize: 50, overThreshold: true });
});

test('L2: chữ nút dòng theo trạng thái và quyền', () => {
  const all = { count: true, resolve: true };
  assert.deepEqual([0, 1, 2, 3].map((s) => u.listActionKind(s, all)), ['count', 'review', 'view', 'view']);
  assert.equal(u.listActionKind(0, { count: false, resolve: true }), 'view');
  assert.equal(u.listActionKind(1, { count: true, resolve: false }), 'view', 'không có quyền Duyệt / Từ chối ⇒ «Xem»');
});

test('L1: đường dẫn cũ stock-count/approve chuyển về danh sách phiếu', () => {
  assert.equal(u.stockCountApproveUrl('/main/stock-count/approve'), '/main/stock-count?status=1');
  assert.equal(u.stockCountApproveUrl('/main/stock-count/approve?id=15'), '/main/stock-count?id=15', 'có id ⇒ KHÔNG thêm lọc trạng thái');
  assert.equal(u.stockCountApproveUrl('/main/stock-count/approve?id=abc'), '/main/stock-count?status=1');
});

// ───────────── Review UX độc lập 2026-12-24 (dev chốt): D5b bảng «Xác nhận tồn mới và ghi lại» ─────────────

test('D5b: confirmRows — lệch mới = số đếm − tồn lúc ghi; thiếu một số ⇒ null; giữ Id dòng để trackBy', () => {
  const rows = u.confirmRows([
    { id: 11, productName: 'Bia', expectedStock: 10, stockAtPosting: 8, countedQuantity: 7.5 },
    { id: 12, productName: 'Nước', expectedStock: 5, stockAtPosting: null, countedQuantity: 4 },
    { id: 13, productName: 'Rượu', expectedStock: 3, stockAtPosting: 3, countedQuantity: null },
  ]);
  assert.deepEqual(rows.map((r) => r.id), [11, 12, 13]);
  assert.deepEqual(rows[0], { id: 11, productName: 'Bia', expected: 10, atPosting: 8, counted: 7.5, diff: -0.5 });
  assert.equal(rows[1].diff, null);
  assert.equal(rows[2].diff, null);
  assert.deepEqual(u.confirmRows([]), []);
});
