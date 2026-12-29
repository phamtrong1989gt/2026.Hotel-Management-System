// =============================================================================
// reservation-batch.test.mjs — canh ĐỢT 4 (A-137) khung lô của module Đặt phòng (#28): F-06-11 thao tác hàng loạt · F-06-12 xếp phòng tự động · F-06-13 nhập danh sách khách.
//   (1) HÀM THUẦN `reservation.batch.util.ts`: chọn ≤ CF-10 (ERR-LIMIT), lọc theo trạng thái đầu vào, nút theo quyền fail-closed (Xem trước + Chạy + lệnh đơn lẻ gốc), thân lệnh LUÔN đủ trường
//       (lessons #13), khoá nút Xác nhận (cảnh báo chưa đọc · lý do · mọi dòng chặn · tham số đổi sau xem trước), phí huỷ, Thử lại / Tiếp tục, HOLD tách khỏi Bỏ qua, trùng phòng gợi ý, chính sách trùng bắt buộc.
//   (2) NỐI DÂY: route dịch vụ ⇔ action của ReservationController; quyền ở RESERVATION_ROLE_ACTIONS + sso-117; khoá thân lệnh ⇔ thuộc tính Command của BE; hộp đơn có ô chọn / nút lô / khối nhật ký;
//       hộp dùng RequestIntent (intentOf + write); khoá i18n dùng ở template mới có đủ vi / en.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE. Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/reservation-batch.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readdirSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { loadTs, APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
let u;
let m;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'reservation.batch.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
  const model = await loadTs(join(DIR, 'reservation.batch.model.ts'));
  m = model.mod;
  cleanups.push(model.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const [NOSHOW, BOOKED, CANCEL, CHECKIN, CHECKOUT] = [0, 1, 2, 3, 4];
const rooms = [{ id: 5, status: BOOKED }, { id: 3, status: CHECKIN }, { id: 9, status: BOOKED }, { id: 7, status: CHECKOUT }, { id: 8, status: CANCEL }, { id: 6, status: NOSHOW }];
const allow = (...names) => (a) => names.includes(a);
const preview = (over = {}) => ({ reservationId: 1, bookingReference: 'BK', operationType: 2, hasCancelFeeBinding: true, reasonRequired: false, warnings: [], runnableCount: 2,
  rows: [{ itemNo: 1, reservationRoomId: 5, level: 0, warnings: [] }, { itemNo: 2, reservationRoomId: 9, level: 1, warnings: ['bẩn'] }, { itemNo: 3, reservationRoomId: 11, level: 2, warnings: [] }], ...over });

test('Chọn phòng-đơn: chỉ Booked / Checkin của đơn không chỉ đọc; vượt CF-10 ⇒ không thêm + limit (R-06-11-4)', () => {
  assert.equal(u.selectableRoom({ status: BOOKED }, false), true);
  assert.equal(u.selectableRoom({ status: CHECKIN }, false), true);
  assert.equal(u.selectableRoom({ status: CHECKOUT }, false), false);
  assert.equal(u.selectableRoom({ status: BOOKED }, true), false, 'đơn chỉ xem ⇒ không chọn');
  let r = u.toggleSelection(new Set([1]), 2, 2);
  assert.deepEqual([...r.selected].sort(), [1, 2]);
  r = u.toggleSelection(r.selected, 3, 2);
  assert.equal(r.error, 'limit');
  assert.equal(r.selected.size, 2, 'vượt trần KHÔNG thêm');
  assert.equal(u.toggleSelection(r.selected, 2, 2).selected.has(2), false, 'bấm lại bỏ chọn');
});

test('Lọc theo trạng thái đầu vào của loại, mã tăng dần (R-06-11-1, -21)', () => {
  const sel = new Set([5, 3, 9, 7, 8, 6]);
  assert.deepEqual(u.eligibleIds(m.BATCH_OP.CheckIn, rooms, sel), [5, 9]);
  assert.deepEqual(u.eligibleIds(m.BATCH_OP.CheckOut, rooms, sel), [3]);
  assert.deepEqual(u.eligibleIds(m.BATCH_OP.Cancel, rooms, sel), [5, 9]);
  assert.deepEqual(u.eligibleIds(m.BATCH_OP.ChangeCheckOutDate, rooms, sel), [3, 5, 9]);
  assert.deepEqual(u.eligibleIds(m.BATCH_OP.NoShow, rooms, new Set([3, 7])), []);
});

test('Nút lô fail-closed: cần Xem trước + Chạy lô + quyền lệnh đơn lẻ gốc; đơn chỉ xem ⇒ ẩn (R-06-11-6)', () => {
  assert.equal(u.batchOpAllowed(m.BATCH_OP.CheckIn, false, allow('BatchPreview', 'BatchRun', 'CheckIn')), true);
  assert.equal(u.batchOpAllowed(m.BATCH_OP.CheckIn, false, allow('BatchPreview', 'BatchRun')), false, 'thiếu quyền CheckIn');
  assert.equal(u.batchOpAllowed(m.BATCH_OP.Cancel, false, allow('BatchRun', 'Cancel')), false, 'thiếu BatchPreview');
  assert.equal(u.batchOpAllowed(m.BATCH_OP.ChangeCheckOutDate, false, allow('BatchPreview', 'BatchRun', 'EditRoom')), true);
  assert.equal(u.batchOpAllowed(m.BATCH_OP.AddRooms, false, allow('BatchPreview', 'BatchRun', 'AddRoom')), true);
  assert.equal(u.batchOpAllowed(m.BATCH_OP.CheckIn, true, allow('BatchPreview', 'BatchRun', 'CheckIn')), false);
  assert.equal(u.batchOpAllowed(m.BATCH_OP.AutoAssign, false, allow('SuggestRooms', 'BatchRun')), false, 'thiếu AssignRoom');
  assert.equal(u.batchOpAllowed(m.BATCH_OP.AutoAssign, false, allow('SuggestRooms', 'BatchRun', 'AssignRoom')), true);
  assert.equal(u.batchOpAllowed(m.BATCH_OP.ImportGuests, false, allow('ImportGuestsPreview', 'ImportGuestsApply')), false, 'thiếu ManageGuest');
  assert.equal(u.batchOpAllowed(m.BATCH_OP.ImportGuests, false, allow('ImportGuestsPreview', 'ImportGuestsApply', 'ManageGuest')), true);
});

test('Thân lệnh xem trước LUÔN đủ trường; trường không dùng của loại gửi rỗng / null; phí chỉ > 0 (lessons #13, R-06-11-15)', () => {
  const p = u.buildPreview(4, m.BATCH_OP.Cancel, { reservationRoomIds: [9, 5], reason: '  Khách huỷ  ', fees: { 5: 100000, 9: 0 }, newCheckOutDate: '2026-11-30' });
  assert.deepEqual(Object.keys(p).sort(), ['actualCheckInTime', 'actualCheckOutChangeReason', 'actualCheckOutTime', 'addRoomLines', 'assignments', 'fees', 'newCheckOutDate', 'operationType', 'reason', 'reservationId', 'reservationRoomIds']);
  assert.deepEqual(p.reservationRoomIds, [5, 9]);
  assert.equal(p.actualCheckInTime, null, 'giờ nhận thực tế chỉ gửi ở lô Check-in (decisions #101)');
  assert.equal(u.buildPreview(4, m.BATCH_OP.CheckIn, { actualCheckInTime: '2026-11-21T09:15' }).actualCheckInTime, '2026-11-21T09:15');
  assert.equal(p.reason, 'Khách huỷ');
  assert.deepEqual(p.fees, [{ reservationRoomId: 5, amount: 100000 }]);
  assert.equal(p.newCheckOutDate, null, 'ngày trả mới chỉ cho lô Đổi ngày trả');
  const d = u.buildPreview(4, m.BATCH_OP.ChangeCheckOutDate, { reservationRoomIds: [5], newCheckOutDate: '2026-11-30T00:00', fees: { 5: 10 } });
  assert.equal(d.newCheckOutDate, '2026-11-30');
  assert.deepEqual(d.fees, [], 'phí chỉ cho Huỷ / NoShow');
  const run = u.buildRun(p, true, 'rq');
  assert.equal(run.acknowledgedWarnings, true);
  assert.equal(run.requestId, 'rq');
});

test('Khoá nút Xác nhận và chạy: chưa xem trước · tham số đổi · mọi dòng chặn · cảnh báo chưa đọc · lý do bắt buộc / quá dài (R-06-11-23, -13)', () => {
  assert.equal(u.runBlockKey(null, false, false, '', false), 'noPreview');
  assert.equal(u.runBlockKey(preview(), true, true, '', false), 'stale');
  assert.equal(u.runBlockKey(preview({ runnableCount: 0 }), false, true, '', false), 'allBlocked');
  assert.equal(u.runBlockKey(preview({ warnings: ['bẩn'] }), false, false, '', false), 'ack');
  assert.equal(u.runBlockKey(preview({ warnings: ['bẩn'] }), false, true, '', false), null);
  assert.equal(u.runBlockKey(preview({ reasonRequired: true }), false, true, '   ', false), 'reason');
  assert.equal(u.runBlockKey(preview(), false, true, 'x'.repeat(501), false), 'reasonLong');
  assert.equal(u.runBlockKey(preview(), false, true, '', true), 'busy');
});

test('Phí huỷ: số nguyên 0..9.999.999.999.999; «Áp một số cho mọi dòng» chỉ dòng chạy được (R-06-11-15)', () => {
  assert.equal(u.feeValid(100.5), false);
  assert.equal(u.feeValid(-1), false);
  assert.equal(u.feeValid(9_999_999_999_999), true);
  assert.equal(u.feeValid(10_000_000_000_000), false);
  assert.deepEqual(u.applyFeeToAll(preview(), 50000, { 11: 1 }), { 5: 50000, 9: 50000, 11: 1 }, 'dòng Chặn (11) giữ nguyên');
  assert.deepEqual(u.applyFeeToAll(preview(), 1.5, { 5: 2 }), { 5: 2 }, 'số sai ⇒ không đổi');
  assert.deepEqual(u.feeInputState(null, { moneyInput: true }), { kind: 'bad', value: null }, 'chuỗi xấu: ô tiền trả null + lỗi moneyInput ⇒ SAI, không phải ô trống (lessons #18)');
  assert.deepEqual(u.feeInputState(null, null), { kind: 'blank', value: null });
  assert.deepEqual(u.feeInputState(1.5, null), { kind: 'bad', value: null });
  assert.deepEqual(u.feeInputState(50000, null), { kind: 'ok', value: 50000 });
});

test('Thử lại / Tiếp tục; HOLD tách «Chờ quyết định»; Chưa xử lý ERR-DAY (R-06-11-28, -29, -32)', () => {
  assert.equal(u.retryAllowed({ status: 3, errors: 1, runningElsewhere: false }), true);
  assert.equal(u.retryAllowed({ status: 3, errors: 1, runningElsewhere: true }), false);
  assert.equal(u.retryAllowed({ status: 2, errors: 0, runningElsewhere: false }), false);
  assert.equal(u.resumeAllowed({ status: 4, currentSystemDate: '2026-11-22T00:00:00' }), true);
  assert.equal(u.resumeAllowed({ status: 4, currentSystemDate: null }), false, 'chưa biết ngày mới ⇒ không cho Tiếp tục');
  assert.equal(u.resumeAllowed({ status: 1, currentSystemDate: '2026-11-21T00:00:00' }), true, 'lô kẹt Đang chạy ⇒ Tiếp tục (review major 4)');
  assert.equal(u.resumeAllowed({ status: 3, currentSystemDate: '2026-11-21T00:00:00' }), false);
  assert.equal(u.itemKey({ result: 2, resultCode: 'HOLD' }), 'held');
  assert.equal(u.itemKey({ result: 2, resultCode: 'ALREADY_IN_ROOM' }), 'skipped');
  assert.equal(u.itemKey({ result: 0, resultCode: 'ERR-DAY' }), 'dayStopped');
  assert.equal(u.itemKey({ result: 3, resultCode: 'ERR-BUSY' }), 'error');
  assert.equal(u.resultMatches({ operationType: 2, reservationId: 4 }, 2, 4), true);
  assert.equal(u.resultMatches({ operationType: 3, reservationId: 4 }, 2, 4), false, 'ERR-DUP của lô khác ⇒ không coi là thành công');
});

test('Gợi ý xếp phòng: trùng phòng khoá Áp dụng; nhãn thông nhau tính lại; chỉ dòng chọn có phòng (F-06-12)', () => {
  assert.deepEqual([...u.duplicateRooms([{ roomId: 1 }, { roomId: 2 }, { roomId: 1 }, { roomId: null }])], [1]);
  assert.equal(u.connectedAfterEdit(2, [{ roomId: 1, isConnected: true }, { roomId: 2, isConnected: false }]), false);
  assert.equal(u.connectedAfterEdit(1, [{ roomId: 1, isConnected: true }]), true);
  assert.deepEqual(u.assignmentsOf([{ reservationRoomId: 5, roomId: 1, checked: true }, { reservationRoomId: 6, roomId: 2, checked: false }, { reservationRoomId: 7, roomId: null, checked: true }]),
    [{ reservationRoomId: 5, roomId: 1 }]);
});

test('Nhập khách: chính sách trùng BẮT BUỘC (không mặc định); tệp .csv / .xlsx ≤ 2 MB (R-06-13-4, -14)', () => {
  const p = { fileKey: 'k', validCount: 1, warningCount: 0 };
  assert.equal(u.importApplyBlock(p, null, false), 'policy');
  assert.equal(u.importApplyBlock(p, 0, false), null, 'UseExisting = 0 hợp lệ');
  assert.equal(u.importApplyBlock({ ...p, validCount: 0 }, 1, false), 'noRows');
  assert.equal(u.importApplyBlock(null, 1, false), 'noFile');
  assert.equal(u.importFileIssue('a.CSV', 10, 100), null);
  assert.equal(u.importFileIssue('a.txt', 10, 100), 'type');
  assert.equal(u.importFileIssue('a.xlsx', 101, 100), 'size');
});

test('Dòng Thêm nhiều phòng: loại · số lượng ≤ còn lại · ngày · không trước ngày hệ thống · trả sau nhận · khách 0..100 (R-06-11-19, -20)', () => {
  const ok = { roomTypeId: 1, quantity: 2, checkInTime: '2026-11-21T14:00', checkOutTime: '2026-11-23T12:00', adults: null, childrens: 0, babies: 0, isBreakfast: false };
  assert.equal(u.addRoomLineIssue(ok, 2, '2026-11-21', false), null);
  assert.equal(u.addRoomLineIssue({ ...ok, quantity: 3 }, 2, '2026-11-21', false), 'quantity');
  assert.equal(u.addRoomLineIssue({ ...ok, roomTypeId: null }, 2, '2026-11-21', false), 'type');
  assert.equal(u.addRoomLineIssue({ ...ok, checkInTime: '2026-11-20T14:00' }, 2, '2026-11-21', false), 'past');
  assert.equal(u.addRoomLineIssue({ ...ok, checkOutTime: '2026-11-21T20:00' }, 2, '2026-11-21', false), 'order');
  assert.equal(u.addRoomLineIssue({ ...ok, checkOutTime: '2026-11-21T20:00' }, 2, '2026-11-21', true), null, 'thuê giờ: cùng ngày, giờ trả sau giờ nhận');
  assert.equal(u.addRoomLineIssue({ ...ok, adults: 101 }, 2, '2026-11-21', false), 'guests');
});

// ───────────────────────────── NỐI DÂY ─────────────────────────────
const controller = () => raw(BE, 'Controllers', 'ReservationController.cs');
const service = () => code(raw(DIR, 'reservation.service.ts'));
const props = (file) => [...raw(BE, 'Application', 'Command', file).matchAll(/public\s+[\w<>?,\s]+?\s+(\w+)\s*\{\s*get;/g)].map((x) => x[1][0].toLowerCase() + x[1].slice(1));

test('Route dịch vụ ⇔ action của ReservationController (11 route đợt 4)', () => {
  const s = service();
  for (const route of ['BatchPreview', 'BatchRun', 'BatchRetry', 'BatchResume', 'BatchLog', 'GetBatch/', 'SuggestRooms/', 'ImportGuestsTemplate', 'ImportGuestsUpload/', 'ImportGuestsPreview', 'ImportGuestsApply']) {
    assert.ok(s.includes(`/${route}`), `dịch vụ gọi ${route}`);
    assert.ok(controller().includes(`[Http${route === 'BatchLog' || route.startsWith('GetBatch') || route.startsWith('SuggestRooms') || route === 'ImportGuestsTemplate' ? 'Get' : 'Post'}("${route.replace('/', '')}`), `controller có ${route}`);
  }
  assert.match(s, /status'\] = status\.join\(','\)/, 'tab nhật ký gửi trạng thái dạng «2,3» (binder dấu phẩy — A-131)');
});

test('Quyền: 7 action đợt 4 ở RESERVATION_ROLE_ACTIONS + sso-117; BatchResume dùng quyền BatchRun', () => {
  const model = raw(DIR, 'reservation.model.ts');
  const sso = raw(ROOT, '..', 'scripts', 'sql', '2026-12-01_sso-117_reservation-dot-4.sql');
  for (const a of ['BatchPreview', 'BatchRun', 'BatchRetry', 'BatchLog', 'SuggestRooms', 'ImportGuestsPreview', 'ImportGuestsApply']) {
    assert.ok(model.includes(`'${a}'`), `RESERVATION_ROLE_ACTIONS có ${a}`);
    assert.ok(sso.includes(`N'${a}'`), `sso-117 có ${a}`);
  }
  assert.match(controller(), /\[AuthorizePermission\("BatchRun"\)\]\s*\[HttpPost\("BatchResume"\)\]/);
});

test('Khoá thân lệnh FE ⇔ thuộc tính Command của BE (lessons #23)', async () => {
  const preview = u.buildPreview(1, 0, {});
  assert.deepEqual(Object.keys(preview).sort(), props('ReservationBatchPreviewCommand.cs').sort());
  assert.deepEqual(Object.keys(u.buildRun(preview, false, 'r')).sort(), [...props('ReservationBatchPreviewCommand.cs'), ...props('ReservationBatchRunCommand.cs')].sort());
  const fe = code(raw(DIR, 'reservation.batch.model.ts'));
  const keysOf = (name) => (fe.match(new RegExp(`interface ${name} \\{([^}]*)\\}`))?.[1] ?? '').match(/(\w+)\??:/g).map((k) => k.replace(/\??:/, ''));
  assert.deepEqual(keysOf('BatchRetryPayload').sort(), props('ReservationBatchRetryCommand.cs').sort());
  assert.deepEqual(keysOf('BatchResumePayload').sort(), props('ReservationBatchResumeCommand.cs').sort());
  assert.deepEqual(keysOf('ImportApplyPayload').sort(), props('ReservationGuestImportApplyCommand.cs').sort());
  assert.deepEqual(keysOf('ImportPreviewPayload').sort(), props('ReservationGuestImportPreviewCommand.cs').sort());
  assert.deepEqual(keysOf('BatchAddRoomLine').sort(), props('ReservationBatchAddRoomLine.cs').sort());
});

test('Hộp đơn: ô chọn theo batchSelectable + toggleBatch; nút lô theo batchOpVisible; khối nhật ký theo quyền BatchLog; ba hộp mới mở theo quyền', () => {
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(html, /@else if \(batchSelectable\(row\.room\)\) \{\s*<div class="rv-all" \(click\)="\$event\.stopPropagation\(\)"><ct-checkbox [^>]*\(ngModelChange\)="toggleBatch\(row\.room!, \$event\)"/, 'vòng 6: ô chọn lô là cột riêng (sel) trong khối dính trái');
  // Vòng 5: thanh lô = g-table-footer của lõi (SelectionModel + menu «Thao tác lô (n)»): mỗi loại một mục theo batchOpVisible, khoá khi batchOpCount = 0, bấm ⇒ openBatch
  assert.match(html, /<g-table-footer class="rv-footer" \[selection\]="batchSelection"[^>]*\[bulkActions\]="batchBulkActions"/);
  assert.match(ts, /show: this\.batchOpVisible\(op\), disabled: this\.batchOpCount\(op\) === 0, click: \(\) => this\.openBatch\(op\),/);
  assert.match(ts, /this\.batchSelection\.setSelection\(\.\.\.this\.batchSelected\);/, 'footer đếm đúng tập chọn lô');
  assert.match(ts, /if \(!this\.batchSyncing && this\.batchSelection\.isEmpty\(\) && this\.batchSelected\.size > 0\) \{ this\.batchSelected = new Set<number>\(\);/, '✕ của footer bỏ chọn lô thật');
  // Thiết kế lại 2026-12-03: nhật ký lô nằm trong tab Lịch sử (mục BATCH ⇒ «Xem kết quả lô», quyền BatchLog); ba hộp mới ở menu ⋮ đầu hộp theo quyền.
  assert.match(html, /<app-reservation-history-tab [^>]*\[batchAllowed\]="batchLogAllowed"[^>]*\(openBatch\)="openBatchResult\(\$event\)"/);
  assert.match(ts, /\{ icon: 'library_add', [^}]*show: this\.addRoomsAllowed,[^}]*click: \(\) => this\.openAddRooms\(\) \}/);
  assert.match(ts, /\{ icon: 'auto_awesome', [^}]*show: this\.autoAssignAllowed,[^}]*click: \(\) => this\.openAutoAssign\(\) \}/);
  assert.match(ts, /\{ icon: 'group_add', [^}]*show: this\.importAllowed,[^}]*click: \(\) => this\.openImport\(\) \}/);
  assert.match(ts, /toggleSelection\(this\.batchSelected, room\.id, this\.maxRooms\)/, 'trần CF-10 đọc từ GetFormContext');
  assert.match(ts, /get batchLogAllowed\(\): boolean \{ return !this\.hotelChanged && this\.can\('BatchLog'\); \}/);
  assert.match(ts, /openBatchResult\(entry: \{ batchId: number; op: number \}\): void \{\s*if \(!this\.batchLogAllowed\) return;/, 'mở kết quả lô kiểm quyền BatchLog');
  assert.match(ts, /openBatch\(op: BatchOp\): void \{ this\.openBatchFor\(op, \[\.\.\.this\.batchSelected\]\); \}\s*openBatchFor\(op: BatchOp, ids: readonly number\[\]\): void \{\s*const known = \[\.\.\.this\.knownRooms\.values\(\)\];\s*const roomIds = eligibleIds\(op, known, new Set\(ids\)\);\s*if \(!this\.batchOpVisible\(op\) \|\| roomIds\.length === 0\) return;/);
});

test('Hộp lô: gửi qua RequestIntent (intentOf + write) — mã giữ khi mất phản hồi; nút Chạy khoá theo runBlock; gửi ĐÚNG thân đã xem trước', () => {
  const ts = code(raw(DIR, 'batch', 'reservation-batch-form.component.ts'));
  const html = code(raw(DIR, 'batch', 'reservation-batch-form.component.html'));
  assert.match(ts, /this\.write<BatchResultDTO>\(this\.intentOf\(scope\), draft, \(requestId\) => this\.service\.batchRun\(\{ \.\.\.draft, requestId \}\)/);
  assert.match(ts, /const draft = runPayloadOf\(payload, this\.form\.get\('reason'\)\?\.value, this\.feeColumn \? feeLines\(this\.fees\) : \[\], this\.acknowledged, ''\);/, 'thân Chạy = thân đã xem trước + LÝ DO đang nhập + phí đang nhập; thiếu quyền phí ⇒ không phí (review R4 A-146)');
  assert.match(ts, /for \(const name of BATCH_STALE_FIELDS\) this\.form\.get\(name\)!\.valueChanges\.subscribe\(\(\) => this\.markStale\(\)\);/, 'chỉ ô tham số làm cũ xem trước (lý do không)');
  assert.match(ts, /&& this\.hasRole\(this\.data\.roleKey\?\.ChargeCancelFee\);/, 'cột phí + «Áp một số» chỉ khi có quyền ChargeCancelFee (review blocker 1)');
  assert.match(ts, /const state = feeInputState\(control\.value, control\.errors\);\s*if \(state\.kind === 'bad'\) \{\s*this\.badFees\.add\(reservationRoomId\);\s*\} else/, 'ô phí đọc lỗi của FormControl, sai thì GIỮ phí cũ');
  assert.match(ts, /new ControlOptions\(\{ form: this\.feeForm, key, min: 0 \}\)/, 'ô phí là FormControl trong feeForm (validator moneyInput có hiệu lực — review blocker 2)');
  assert.match(ts, /return key \?\? \(this\.badFees\.size > 0 \? 'fee' : null\);/, 'ô phí sai ⇒ khoá Chạy');
  assert.match(html, /<ct-money class="input-sm" \[options\]="options"/);
  assert.ok(!/<ct-money[^>]*ngModel/.test(html), 'không ct-money gắn [ngModel] (lỗi moneyInput mất)');
  assert.match(ts, /if \(!payload \|\| this\.runBlock !== null\) return;/);
  // dev chốt 2026-12-03 (#92, review A8-2): MỘT nút chính theo bước; «Chạy n dòng» khoá theo vướng KHÔNG thuộc ô (runLocked — lỗi Lý do ⇒ bấm để báo đỏ trên ô); tham số đổi ⇒ nút chính thành «Xem trước lại».
  assert.match(html, /<g-button shape="pill" raised icon="play_arrow" \[disabled\]="hotelChanged \|\| runLocked" \(click\)="run\(\)" \[color\]="runColor">/);
  assert.match(ts, /get runLocked\(\): boolean \{\s*const key = this\.runBlock;\s*return key !== null && key !== 'reason' && key !== 'reasonLong';/);
  assert.match(html, /@if \(step === 'params' \|\| stale\) \{\s*<g-button shape="pill" raised icon="preview"/, 'bước 1 / bản xem trước cũ ⇒ nút chính là Xem trước (không hai nút ngang hàng)');
  assert.ok(!/runBlock; as key/.test(html), 'không dòng xám đáy (C3)');
  const base = code(raw(DIR, 'batch', 'reservation-batch-base.ts'));
  assert.match(base, /this\.intentOf\(`batch-retry:\$\{batchId\}`\)/);
  assert.match(base, /get canRetry\(\): boolean \{ return retryAllowed\(this\.result\) && this\.hasRole\(this\.data\.roleKey\?\.BatchRetry\); \}/);
  assert.match(base, /get canResume\(\): boolean \{ return resumeAllowed\(this\.result\) && this\.hasRole\(this\.data\.roleKey\?\.BatchRun\); \}/);
  const imp = code(raw(DIR, 'import-guests', 'reservation-import-guests-form.component.ts'));
  assert.match(imp, /if \(!this\.hasRole\(this\.data\.roleKey\?\.ImportGuestsApply\) \|\| !this\.hasRole\(this\.data\.roleKey\?\.ManageGuest\)\) return 'right';/);
  assert.match(imp, /policy: \[null, Validators\.required\]/, 'chính sách trùng KHÔNG mặc định — ô radio bắt buộc, không chọn sẵn (R-06-13-14; nhóm B dev 2026-12-03 I5)');
  const auto = code(raw(DIR, 'auto-assign', 'reservation-auto-assign-form.component.ts'));
  assert.match(auto, /\|\| this\.duplicates\.size > 0/, 'trùng phòng ⇒ khoá Áp dụng');
  assert.match(auto, /if \(this\.data\.batchId\) \{\s*this\.step = 'result';\s*this\.loading = false;\s*this\.loadBatch\(this\.data\.batchId\);/, 'mở lô cũ ⇒ bước Kết quả (review major 5)');
  assert.match(auto, /buildRun\(buildPreview\(this\.data\.reservationId, BATCH_OP\.AutoAssign, \{ assignments \}\), false, ''\)/, 'không tự xác nhận cảnh báo (review minor 13)');
});

test('Khoá i18n dùng ở template / mã đợt 4 có đủ vi + en', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  const get = (o, k) => k.split('.').reduce((a, p) => (a && typeof a === 'object' ? a[p] : undefined), o);
  const files = ['batch', 'auto-assign', 'import-guests'].flatMap((d) => readdirSync(join(DIR, d)).map((f) => join(DIR, d, f)));
  files.push(join(DIR, 'detail', 'reservation-detail.component.html'));
  const keys = new Set();
  for (const f of files) for (const x of readFileSync(f, 'utf8').matchAll(/'(reservation\.(?:batch|autoAssign|importGuests|section)\.[\w.]+)'/g)) if (!x[1].endsWith('.')) keys.add(x[1]);
  assert.ok(keys.size > 40, `đủ khoá để kiểm (${keys.size})`);
  for (const k of keys) {
    assert.equal(typeof get(vi, k), 'string', `vi thiếu ${k}`);
    assert.equal(typeof get(en, k), 'string', `en thiếu ${k}`);
  }
  for (const op of [0, 1, 2, 3, 4, 5]) assert.equal(typeof get(vi, `reservation.batch.intro.${op}`), 'string');
  for (const level of [0, 1, 2, 3]) assert.equal(typeof get(en, `reservation.batch.level.${level}`), 'string');
  assert.ok(existsSync(join(DIR, 'batch', 'reservation-batch-result.component.html')));
});

test('Lô (review R4 A-146): lý do KHÔNG làm cũ xem trước; thân Chạy lấy lý do ĐANG nhập (không phải lúc xem trước), phí đang nhập, giữ mọi trường đã xem trước', () => {
  assert.deepEqual([...u.BATCH_STALE_FIELDS].sort(), ['actualCheckInTime', 'actualCheckOutChangeReason', 'actualCheckOutTime', 'newCheckOutDate']);
  assert.ok(!u.BATCH_STALE_FIELDS.includes('reason'));
  const preview = u.buildPreview(4, m.BATCH_OP.Cancel, { reservationRoomIds: [9, 5], reason: 'cũ', fees: { 5: 100000 } });
  const run = u.runPayloadOf(preview, '  Khách đổi ý  ', [{ reservationRoomId: 9, amount: 50000 }], true, 'rq');
  assert.equal(run.reason, 'Khách đổi ý', 'lý do hiện tại, đã cắt');
  assert.deepEqual(run.fees, [{ reservationRoomId: 9, amount: 50000 }], 'phí đang nhập');
  assert.deepEqual(run.reservationRoomIds, [5, 9], 'giữ tập đã xem trước');
  assert.equal(run.acknowledgedWarnings, true);
  assert.equal(run.requestId, 'rq');
  assert.equal(preview.reason, 'cũ', 'không sửa thân xem trước');
  assert.equal(u.runPayloadOf(preview, '   ', [], false, 'r').reason, null, 'lý do trống ⇒ null (máy chủ kiểm bắt buộc)');
});
