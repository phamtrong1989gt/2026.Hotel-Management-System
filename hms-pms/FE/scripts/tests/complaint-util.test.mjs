// =============================================================================
// complaint-util.test.mjs — canh HÀM THUẦN của module Khiếu nại (src/app/features/main/complaint/complaint.util.ts, #41 lượt FE):
//   (1) tham số lọc gửi BE: chip chọn nhiều «0,2» ⇒ MẢNG (BE `List<EComplaintStatus>` không có binder dấu phẩy), chuỗi tìm ≤ 100, khoảng ngày ngược ⇒ không gọi (R-13-04-7, -11), tuổi cột «Đã mở»;
//   (2) nút theo trạng thái (F-13-03 M1) + khối Đền bù / Hoàn tiền (F-13-02 M1 — Gỡ gắn cả khi giao dịch đã huỷ); (3) thân lệnh LUÔN đủ trường (lessons #13) + mốc của bản đã nạp;
//   (4) ô tiền bị từ chối KHÔNG là trống (lessons #18) + trần đền bù / bill không nợ; (5) RequestIntent THẬT: cảnh báo trùng ⇒ «Vẫn ghi» gửi lại CÙNG mã, mất phản hồi giữ mã, OK / ERR-STATE ⇒ mã mới (lessons #22);
//   (6) dừng sau await + gộp bản đọc lại theo khách sạn (lessons #25, #20).
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE. Đột biến thử trên BẢN SAO: đặt `COMPLAINT_FE_DIR` (thư mục module; bản sao giữ `../../shared`).
//   Chạy: `node --test scripts/tests/complaint-util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.COMPLAINT_FE_DIR || join(APP, 'features', 'main', 'complaint');
let u;
let intentMod;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'complaint.util.ts'));
  const intent = await loadTs(join(DIR, '..', '..', 'shared', 'request-intent.util.ts'));
  u = util.mod;
  intentMod = intent.mod;
  cleanups.push(util.cleanup, intent.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const detail = (over = {}) => ({
  id: 12, hotelId: 3, status: 0, expectedUpdatedDate: '2026-12-01T10:00:00', assignedUserId: null, transactionId: null, refundTransactionId: null,
  hasActiveCompensation: false, hasActiveRefund: false, compensationConfigured: true, hasOpenRoom: true, reservationStateUnknown: false, ...over,
});

test('Lọc: chip «0,2» ⇒ MẢNG [0,2] (lặp khoá); chip rỗng / lạ bị bỏ; KHÔNG đổi params của màn', () => {
  const params = { pageIndex: 1, pageSize: 20, status: '2,0', keyword: '  BK-1 ', severity: '', complaintCategoryId: null };
  const { query } = u.toSearchQuery(params);
  assert.deepEqual(query.status, [0, 2]);
  assert.equal(query.keyword, 'BK-1');
  assert.ok(!('severity' in query) && !('complaintCategoryId' in query), 'giá trị rỗng bị bỏ');
  assert.equal(params.status, '2,0', 'params của màn giữ nguyên');
  assert.ok(!('status' in u.toSearchQuery({ status: '' }).query));
  assert.deepEqual(u.toSearchQuery({ status: '9,x,1' }).query.status, [1]);
  assert.deepEqual(u.parseStatusList([2, '0', 2, 7]), [0, 2]);
  assert.equal(u.defaultStatusParam(), '0,2');
});

test('Lọc: chuỗi tìm > 100 / khoảng ngày ngược (lọt qua URL) GỬI NGUYÊN — máy chủ từ chối, KHÔNG chặn lặng lẽ (2026-12-06)', () => {
  const long = u.toSearchQuery({ keyword: ` ${'x'.repeat(101)} ` });
  assert.equal(long.query.keyword, 'x'.repeat(101), 'chuỗi dài vẫn gửi (đã cắt khoảng trắng) để máy chủ trả câu từ chối');
  assert.ok(!('error' in long), 'không còn cờ lỗi phía FE');
  const inverted = u.toSearchQuery({ createdDateFrom: '2026-12-02', createdDateTo: '2026-12-01' }).query;
  assert.equal(inverted.createdDateFrom, '2026-12-02');
  assert.equal(inverted.createdDateTo, '2026-12-01');
  assert.ok(!('keyword' in u.toSearchQuery({ keyword: '   ' }).query), 'chuỗi toàn khoảng trắng bị bỏ');
  assert.equal(u.dateRangeInverted('2026-12-02', '2026-12-01'), true);
  assert.equal(u.dateRangeInverted('2026-12-01', '2026-12-01'), false);
});

test('Cột «Đã mở»: chỉ khiếu nại chưa xong có tuổi — dưới 60 phút đếm phút, dưới 24 giờ đếm giờ, còn lại đếm ngày; đã xong / ngày hỏng ⇒ null', () => {
  const now = Date.parse('2026-12-11T12:00:00');
  assert.deepEqual(u.complaintAge('2026-12-11T11:59:30', true, now), { unit: 'minutes', n: 0 });
  assert.deepEqual(u.complaintAge('2026-12-11T11:01:00', true, now), { unit: 'minutes', n: 59 });
  assert.deepEqual(u.complaintAge('2026-12-11T11:00:00', true, now), { unit: 'hours', n: 1 });
  assert.deepEqual(u.complaintAge('2026-12-10T12:01:00', true, now), { unit: 'hours', n: 23 });
  assert.deepEqual(u.complaintAge('2026-12-10T12:00:00', true, now), { unit: 'days', n: 1 });
  assert.deepEqual(u.complaintAge('2026-12-01T09:00:00', true, now), { unit: 'days', n: 10 });
  assert.deepEqual(u.complaintAge('2026-12-11T13:00:00', true, now), { unit: 'minutes', n: 0 }, 'đồng hồ máy trạm chậm ⇒ không số âm');
  assert.equal(u.complaintAge('2026-12-01T09:00:00', false, now), null);
  assert.equal(u.complaintAge('', true, now), null);
});

test('Nút đầu hộp theo trạng thái (UI-13-03-2): Bắt đầu chỉ khi Open (khoá khi chưa phân công); Mở lại chỉ khi Resolved', () => {
  assert.deepEqual(u.detailActions({ status: 0, assignedUserId: null }), { edit: true, assign: true, start: true, startBlocked: true, resolve: true, reopen: false });
  assert.equal(u.detailActions({ status: 0, assignedUserId: 5 }).startBlocked, false);
  assert.deepEqual(u.detailActions({ status: 2, assignedUserId: 5 }), { edit: true, assign: true, start: false, startBlocked: false, resolve: true, reopen: false });
  assert.deepEqual(u.detailActions({ status: 1, assignedUserId: 5 }), { edit: false, assign: false, start: false, startBlocked: false, resolve: false, reopen: true });
  assert.equal(u.detailActions({ status: 9, assignedUserId: 5 }).edit, false, 'trạng thái lạ ⇒ không đoán nhóm');
});

test('Khối Đền bù: Ghi / Gắn khi chưa có đền bù hiệu lực; Gỡ gắn khi có TransactionId KỂ CẢ đã huỷ; Resolved ⇒ không nút; lý do khoá Ghi', () => {
  assert.deepEqual(u.compensationButtons(detail()), { post: true, postBlock: null, link: true, unlink: false });
  assert.deepEqual(u.compensationButtons(detail({ hasActiveCompensation: true, transactionId: 9 })), { post: false, postBlock: null, link: false, unlink: true });
  assert.deepEqual(u.compensationButtons(detail({ hasActiveCompensation: false, transactionId: 9 })), { post: true, postBlock: null, link: true, unlink: true }, 'đã huỷ');
  assert.deepEqual(u.compensationButtons(detail({ status: 1, transactionId: 9 })), { post: false, postBlock: null, link: false, unlink: false });
  assert.equal(u.compensationButtons(detail({ compensationConfigured: false })).postBlock, 'notConfigured');
  assert.equal(u.compensationButtons(detail({ hasOpenRoom: false })).postBlock, 'ended');
  assert.equal(u.compensationButtons(detail({ hasOpenRoom: false, reservationStateUnknown: true })).postBlock, 'stateUnknown');
});

test('Khối Hoàn tiền + ô Đơn khoá khi đã gắn giao dịch (R-13-01-18)', () => {
  assert.deepEqual(u.refundButtons(detail()), { link: true, unlink: false });
  assert.deepEqual(u.refundButtons(detail({ hasActiveRefund: true, refundTransactionId: 4 })), { link: false, unlink: true });
  assert.deepEqual(u.refundButtons(detail({ status: 1, refundTransactionId: 4 })), { link: false, unlink: false });
  assert.equal(u.reservationLocked(detail()), false);
  assert.equal(u.reservationLocked(detail({ transactionId: 1 })), true);
  assert.equal(u.reservationLocked(detail({ refundTransactionId: 1 })), true);
});

test('Thân lệnh LUÔN đủ trường + mốc của bản đã nạp (lessons #13); chữ cắt khoảng trắng; Folio 0 ⇒ null (sổ quỹ chung)', () => {
  const c = u.buildCreatePayload({ reservationId: 5, reservationRoomId: 0, complaintCategoryId: '3', severity: 0, description: ' ồn ' }, false, 'r1');
  assert.deepEqual(Object.keys(c).sort(), ['complaintCategoryId', 'confirmDuplicate', 'description', 'requestId', 'reservationId', 'reservationRoomId', 'severity']);
  assert.deepEqual(c, { reservationId: 5, reservationRoomId: null, complaintCategoryId: 3, severity: 0, description: 'ồn', confirmDuplicate: false, requestId: 'r1' });
  assert.equal(u.buildCreatePayload({}, true, 'r').confirmDuplicate, true);
  const e = u.buildEditPayload(detail({ status: 2 }), { reservationId: 5, severity: 2, description: 'x', complaintCategoryId: 1 }, 'r2');
  assert.equal(e.expectedStatus, 2);
  assert.equal(e.expectedUpdatedDate, '2026-12-01T10:00:00');
  assert.deepEqual(Object.keys(e).sort(), ['complaintCategoryId', 'description', 'expectedStatus', 'expectedUpdatedDate', 'id', 'requestId', 'reservationId', 'reservationRoomId', 'severity']);
  assert.equal(u.buildAssignPayload(detail(), null, 'r').assignedUserId, null);
  assert.equal(u.buildResolvePayload(detail(), '  xong ', 'r').resolvedNote, 'xong');
  assert.equal(u.buildReopenPayload(detail(), '', 'r').reason, null);
  const ctx = { complaintId: 12, status: 2, expectedUpdatedDate: 'T', transactionId: 8, systemDate: '2026-12-01T00:00:00' };
  const p = u.buildCompensatePayload(ctx, { useReservationRoomId: 4, folioReservationRoomId: 0, page: 1, amount: 100000, reason: ' hỏng ' }, 'r');
  assert.deepEqual(p, { id: 12, expectedStatus: 2, expectedUpdatedDate: 'T', requestId: 'r', expectedTransactionId: 8, useReservationRoomId: 4, folioReservationRoomId: null, page: 1, amount: 100000, reason: 'hỏng', expectedDate: '2026-12-01T00:00:00' });
  assert.equal(u.buildCompensatePayload(ctx, { folioReservationRoomId: 6 }, 'r').folioReservationRoomId, 6);
});

test('Gắn / gỡ gắn: ExpectedTransactionId = cột ĐÍCH đang thấy (đền bù ⇒ TransactionId, hoàn tiền ⇒ RefundTransactionId)', () => {
  const d = detail({ transactionId: 3, refundTransactionId: 7 });
  assert.equal(u.buildLinkPayload(d, 'compensation', 11, ' lý do ', 'r').expectedTransactionId, 3);
  assert.equal(u.buildLinkPayload(d, 'refund', 11, null, 'r').expectedTransactionId, 7);
  assert.equal(u.buildLinkPayload(d, 'refund', '11', null, 'r').transactionId, 11);
  assert.equal(u.buildUnlinkPayload(d, 'refund', ' khách đổi ý ', 'r').reason, 'khách đổi ý');
  assert.equal(u.buildUnlinkPayload(d, 'compensation', '', 'r').expectedTransactionId, 3);
});

test('Ô tiền (lessons #18): chuỗi bị từ chối KHÔNG là trống; trần đền bù = số khách còn nợ; bill không nợ ⇒ chặn', () => {
  assert.deepEqual(u.readMoney(null, { moneyInput: true }), { kind: 'bad' });
  assert.deepEqual(u.readMoney(null, null), { kind: 'blank' });
  assert.deepEqual(u.readMoney(5000, null), { kind: 'ok', value: 5000 });
  assert.equal(u.compensationIssue({ kind: 'bad' }, 1000), 'bad');
  assert.equal(u.compensationIssue({ kind: 'blank' }, 1000), 'required');
  assert.equal(u.compensationIssue({ kind: 'ok', value: 0 }, 1000), 'notPositive');
  assert.equal(u.compensationIssue({ kind: 'ok', value: 10.5 }, 1000), 'notWhole');
  assert.equal(u.compensationIssue({ kind: 'ok', value: 1001 }, 1000), 'cap');
  assert.equal(u.compensationIssue({ kind: 'ok', value: 1000 }, 1000), null, 'đúng bằng số còn nợ ⇒ được');
  assert.equal(u.compensationIssue({ kind: 'ok', value: 10 }, 0), 'notOwing');
  assert.equal(u.balanceAfter({ kind: 'ok', value: 300 }, 1000), 700);
  assert.equal(u.balanceAfter({ kind: 'bad' }, 1000), null);
  assert.equal(u.defaultAmount(0), null);
  assert.equal(u.defaultAmount(231000), 231000);
});

test('Bill / Folio: Folio 0 = sổ quỹ chung; chỉ phòng-đơn Giữ chỗ / Đang ở chịu ghi; số dư theo Folio + trang', () => {
  const bills = [{ folioReservationRoomId: null, page: 2, balance: 50 }, { folioReservationRoomId: 4, page: 1, balance: 1200 }, { folioReservationRoomId: null, page: 1, balance: 0 }];
  assert.deepEqual(u.billsOf(bills, 0).map((b) => b.page), [1, 2]);
  assert.equal(u.billBalance(bills, 4, 1), 1200);
  assert.equal(u.billBalance(bills, 0, 2), 50);
  assert.equal(u.billBalance(bills, 4, 9), 0);
  assert.equal(u.billBalance(bills, 4, null), 0);
  const rooms = [{ reservationRoomId: 4, roomCode: '305', status: 1 }, { reservationRoomId: 5, roomCode: '306', status: 4 }, { reservationRoomId: 6, roomCode: null, status: 3 }];
  assert.deepEqual(u.folioChoices(rooms).map((f) => f.id), [4, 6, 0]);
});

test('Kết cục lệnh ghi + dấu nội dung (bỏ requestId, băm — không lưu mô tả nguyên văn)', () => {
  assert.equal(u.outcomeKind(true, 'OK', ''), 'ok');
  assert.equal(u.outcomeKind(true, 'ERR-DUP', ''), 'dup');
  assert.equal(u.outcomeKind(false, 'ERR-STATE', ''), 'state');
  assert.equal(u.outcomeKind(false, 'ERR-BUSY', ''), 'busy');
  assert.equal(u.outcomeKind(false, 'ERR-DAY', ''), 'day');
  assert.equal(u.outcomeKind(false, 'COMPLAINT_DUPLICATE', ''), 'duplicateWarning');
  assert.equal(u.outcomeKind(false, 'REQUIRED', 'Description'), 'field');
  assert.equal(u.outcomeKind(false, 'RESERVATION_ENDED', ''), 'blocked');
  assert.equal(u.outcomeKind(false, '', ''), 'other');
  const a = u.fingerprintOf({ description: 'Ông Nguyễn Văn A', requestId: 'x' });
  assert.equal(a, u.fingerprintOf({ requestId: 'y', description: 'Ông Nguyễn Văn A' }));
  assert.notEqual(a, u.fingerprintOf({ description: 'khác', requestId: 'x' }));
  assert.ok(!a.includes('Nguyễn'), 'dấu chỉ là băm');
  assert.equal(u.fieldKey('ReservationRoomId'), 'reservationRoomId');
});

test('RequestIntent THẬT: cảnh báo trùng (bị từ chối RÕ) ⇒ «Vẫn ghi» gửi lại CÙNG mã; mất phản hồi giữ mã; OK / ERR-STATE ⇒ mã mới (lessons #22)', () => {
  const store = new Map();
  const storage = { getItem: (k) => store.get(k) ?? null, setItem: (k, v) => store.set(k, v), removeItem: (k) => store.delete(k) };
  const make = (scope) => new intentMod.RequestIntent(storage, intentMod.pendingKey('complaint', 1, 3, scope), new Map());
  const apply = (intent, id, env) => {
    const o = intentMod.readCommandOutcome(env);
    if (o.settled) intent.settle(id); else if (o.rejected) intent.reject(id);
  };
  const create = make('create');
  const first = create.next(u.fingerprintOf(u.buildCreatePayload({ reservationId: 5, complaintCategoryId: 1, severity: 1, description: 'a' }, false, '')));
  apply(create, first.requestId, { status: false, message: 'Đơn này đã có…', data: { resultCode: 'COMPLAINT_DUPLICATE', duplicateComplaintId: 4 } });
  const again = create.next(u.fingerprintOf(u.buildCreatePayload({ reservationId: 5, complaintCategoryId: 1, severity: 1, description: 'a' }, true, '')));
  assert.equal(again.requestId, first.requestId, '«Vẫn ghi» CÙNG RequestId');
  const lost = again.requestId;
  const retry = create.next(u.fingerprintOf({ x: 1 }));
  assert.equal(retry.requestId, lost, 'mất phản hồi ⇒ giữ mã dù nội dung đổi');
  apply(create, retry.requestId, { status: true, data: { resultCode: 'OK', complaintId: 9 } });
  assert.notEqual(create.next(u.fingerprintOf({ x: 2 })).requestId, lost, 'sau OK ⇒ mã mới');
  const edit = make('edit:12');
  const e1 = edit.next('fp:a');
  apply(edit, e1.requestId, { status: false, message: 'Khiếu nại đã thay đổi…', data: { resultCode: 'ERR-STATE' } });
  assert.notEqual(edit.next('fp:a').requestId, e1.requestId, 'sau ERR-STATE ⇒ mã mới');
});

test('ERR-DUP chỉ là thành công khi đúng lần đang làm; dừng sau await; gộp bản đọc lại theo khách sạn + Id (lessons #22, #25, #20)', () => {
  assert.equal(u.dupAccepted({ requestId: 'a', ownRepeat: true, sameContent: true }, true), true);
  assert.equal(u.dupAccepted({ requestId: 'a', ownRepeat: false, sameContent: true }, true), false);
  assert.equal(u.dupAccepted({ requestId: 'a', ownRepeat: true, sameContent: true }, false), false);
  assert.equal(u.mustStop(false, 3, 3, false), false);
  assert.equal(u.mustStop(true, 3, 3, false), true);
  assert.equal(u.mustStop(false, 3, 4, false), true);
  assert.equal(u.mustStop(false, 3, 3, true), true);
  // Mã khách sạn KHÔNG phải mã đơn vị của vai trò (vd khách sạn 1, đơn vị 2038): lần nạp đầu phải nhận bản ghi.
  assert.equal(u.mergeReloaded(null, { id: 1, hotelId: 1 })?.id, 1);
  assert.equal(u.mergeReloaded.length, 2, 'không nhận mã đơn vị của vai trò');
  assert.equal(u.mergeReloaded({ id: 1, hotelId: 3 }, { id: 1, hotelId: 3 })?.id, 1);
  assert.equal(u.mergeReloaded({ id: 1, hotelId: 3 }, { id: 1, hotelId: 4 }), null, 'khách sạn khác ⇒ bỏ');
  assert.equal(u.mergeReloaded({ id: 1, hotelId: 3 }, { id: 2, hotelId: 3 }), null, 'khiếu nại khác ⇒ bỏ');
  assert.equal(u.mergeReloaded({ id: 1, hotelId: 3 }, null), null);
});

test('Nhãn: trạng thái / mức độ / trạng thái phòng-đơn; nhóm «Chưa xử lý xong» = Open + InProgress', () => {
  assert.equal(u.statusKey(0), 'open');
  assert.equal(u.statusKey(2), 'inProgress');
  assert.equal(u.statusKey(1), 'resolved');
  assert.equal(u.statusKey(5), 'unknown');
  assert.equal(u.severityKey(2), 'high');
  assert.equal(u.roomStatusKey(3), 'checkin');
  assert.deepEqual([0, 1, 2].map(u.isUnresolved), [true, false, true]);
  assert.deepEqual(u.COMPLAINT_LIMITS, { text: 2000, reason: 500, keyword: 100 });
});

test('cấu hình cột lưu trước khi có «Nội dung» bị thay bằng bố cục mặc định; chưa lưu gì hoặc đã có «Nội dung» thì giữ', () => {
  assert.equal(u.isOutdatedColumnLayout([]), false);
  assert.equal(u.isOutdatedColumnLayout([{ key: 'id' }, { key: 'status' }]), true);
  assert.equal(u.isOutdatedColumnLayout([{ key: 'id' }, { key: 'description' }]), false);
});
