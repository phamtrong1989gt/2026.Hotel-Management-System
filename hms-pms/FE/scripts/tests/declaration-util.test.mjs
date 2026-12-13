// =============================================================================
// declaration-util.test.mjs — canh HÀM THUẦN của module Khai báo lưu trú #37 (src/app/features/main/declaration/declaration.util.ts):
//   (0) màn gộp: khoảng Làm mới, «Xuất tất cả», đường cũ, tham số mở màn, chữ trong ô (đợt gộp 2026-12-13);
//   (1) khoảng ngày bắt buộc ≤ 31 ngày (RANGE_REQUIRED / INVERTED / TOO_LARGE — R-07-01-37, R-07-07-7) + lý do khoá nút Làm mới theo thứ tự; khoảng «Mở Làm mới dữ liệu» (UI-07-04-8);
//   (2) ô văn bản của hộp xử lý theo thứ tự BE (bắt buộc → 500 → chuỗi ≥ 9 chữ số chưa tick — R-07-03-20); Thử lại bỏ qua ô;
//   (3) thân lệnh ĐỦ trường (lessons #13): Xuất 10 trường, xử lý 4 trường, danh sách khách lưu trú; `logView` chỉ khi bấm Xem (decisions #16);
//   (4) dấu RequestId KHÔNG chứa chữ tự do / từ khoá thô (DEV CHỐT 4) nhưng đổi khi nội dung đổi; mô phỏng RequestIntent: mất phản hồi ⇒ bấm lại CÙNG mã, máy chủ đã lưu ⇒ mã MỚI (lessons #22);
//   (5) xuất: khoá nút (0 / > 500 / đang chạy), số lô (500 / lô), file lô còn tải / đã xoá / hết hạn (R-07-02-22); (6) kết quả từng dòng (dòng bị loại trước, tên từ lưới, câu bỏ mã);
//   (7) ô Thời gian quá hạn; (8) Xuất / In danh sách khách lưu trú khoá đúng lý do; (9) quyền FAIL-CLOSED; (10) thông điệp «MÃ: câu».
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `DECLARATION_FE_DIR` (thư mục bản sao của module, ngoài cây git).
//   Chạy: `node --test scripts/tests/declaration-util.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.DECLARATION_FE_DIR || join(APP, 'features', 'main', 'declaration');
let u;
let m;
let ri;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'declaration.util.ts'));
  const model = await loadTs(join(DIR, 'declaration.model.ts'));
  const intent = await loadTs(join(APP, 'features', 'shared', 'request-intent.util.ts'));
  u = util.mod;
  m = model.mod;
  ri = intent.mod;
  cleanups.push(util.cleanup, model.cleanup, intent.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

test('khoảng ngày: trống ⇒ required · ngược ⇒ inverted · 31 ngày đạt · 32 ngày ⇒ tooLarge', () => {
  assert.equal(u.rangeError(null, '2026-12-01'), 'required');
  assert.equal(u.rangeError('2026-12-02', '2026-12-01'), 'inverted');
  assert.equal(u.rangeError('2026-12-01', '2026-12-31'), null, '31 ngày tính cả hai đầu');
  assert.equal(u.rangeError('2026-12-01', '2027-01-01'), 'tooLarge');
  assert.equal(u.rangeError('2026-12-01T00:00:00', '2026-12-01 23:59:59'), null, 'đọc cả chuỗi ngày giờ');
  assert.equal(u.rangeDays('2026-02-27', '2026-03-01'), 3);
  assert.equal(u.filterRangeInverted('2026-12-02', null), false, 'một đầu trống không sai');
  assert.equal(u.filterRangeInverted('2026-12-02', '2026-12-01'), true);
});

test('nút Làm mới của màn gộp: khoảng đang lọc; không lọc ngày ⇒ 31 ngày gần nhất tới ngày hệ thống; thứ tự lý do khoá', () => {
  assert.deepEqual(u.mergedRefreshRange('2026-12-01', '2026-12-02', null, false), { block: 'noSystemDate', range: null });
  assert.deepEqual(u.mergedRefreshRange('2026-12-01', '2026-12-02', '2026-12-01T00:00:00', true), { block: 'running', range: null });
  assert.deepEqual(u.mergedRefreshRange(null, null, '2026-12-13', false), { block: null, range: { from: '2026-11-13', to: '2026-12-13' } });
  assert.deepEqual(u.mergedRefreshRange('2026-12-01', '2026-12-02', '2026-12-13', false), { block: null, range: { from: '2026-12-01', to: '2026-12-02' } });
  assert.deepEqual(u.mergedRefreshRange('2026-12-10', null, '2026-12-13', false).range, { from: '2026-12-10', to: '2026-12-13' });
  assert.deepEqual(u.mergedRefreshRange('2026-12-20', null, '2026-12-13', false).range, { from: '2026-12-20', to: '2026-12-20' }, '«Từ» sau ngày hệ thống ⇒ đúng một ngày');
  assert.deepEqual(u.mergedRefreshRange(null, '2026-12-05', '2026-12-13', false).range, { from: '2026-11-05', to: '2026-12-05' });
  assert.equal(u.mergedRefreshRange('2026-10-01', '2026-12-05', '2026-12-13', false).block, 'tooLarge');
  assert.equal(u.mergedRefreshRange('2026-10-01', null, '2026-12-13', false).block, 'tooLarge');
  assert.equal(u.mergedRefreshRange('2026-12-05', '2026-12-01', '2026-12-13', false).block, 'inverted');
});

test('«Mở Làm mới dữ liệu»: từ ngày Check-in sớm nhất nhưng không quá 31 ngày trước ngày hệ thống', () => {
  assert.deepEqual(u.refreshRangeFor('2026-11-28T14:00:00', '2026-12-01'), { from: '2026-11-28', to: '2026-12-01' });
  assert.deepEqual(u.refreshRangeFor('2026-01-01T00:00:00', '2026-12-01'), { from: '2026-11-01', to: '2026-12-01' });
  assert.equal(u.rangeError(u.refreshRangeFor('2025-01-01', '2026-12-01').from, '2026-12-01'), null, 'khoảng sinh ra luôn hợp lệ');
  assert.deepEqual(u.refreshRangeFor(null, '2026-12-01'), { from: '2026-11-01', to: '2026-12-01' });
  assert.equal(u.refreshRangeFor('2026-11-28', null), null);
});

test('ô văn bản hộp xử lý: bắt buộc → quá 500 → chuỗi ≥ 9 chữ số chưa tick; Xác nhận tuỳ chọn; Thử lại bỏ qua', () => {
  assert.equal(u.processTextError('reportError', '   ', false), 'required');
  assert.equal(u.processTextError('redeclare', '', false), 'required');
  assert.equal(u.processTextError('confirm', '', false), null);
  assert.equal(u.processTextError('confirm', 'x'.repeat(501), false), 'tooLong');
  assert.equal(u.processTextError('confirm', 'x'.repeat(500), false), null);
  assert.equal(u.processTextError('reportError', 'Cổng báo sai số 079123456', false), 'idNumber');
  assert.equal(u.processTextError('reportError', 'Cổng báo sai số 079123456', true), null, 'tick «Đây không phải số giấy tờ» thì qua');
  assert.equal(u.processTextError('reportError', 'mã 12345678', false), null, '8 chữ số chưa phải số giấy tờ');
  assert.equal(u.processTextError('retry', '079123456789', false), null);
  assert.equal(u.containsIdNumber('a 123456789 b'), true);
});

test('thân lệnh xử lý ĐỦ bốn trường; Thử lại không gửi chữ; Id duy nhất tăng dần', () => {
  const cmd = u.buildProcessCommand('confirm', [5, 3, 5], '  ghi chú  ', true, 'rq-1');
  assert.deepEqual(Object.keys(cmd).sort(), ['ids', 'notIdNumberConfirmed', 'requestId', 'text']);
  assert.deepEqual(cmd, { ids: [3, 5], text: 'ghi chú', notIdNumberConfirmed: true, requestId: 'rq-1' });
  assert.deepEqual(u.buildProcessCommand('retry', [9], 'bỏ', true, 'rq-2'), { ids: [9], text: null, notIdNumberConfirmed: false, requestId: 'rq-2' });
  assert.equal(u.buildProcessCommand('confirm', [1], '   ', false, 'r').text, null);
});

test('dấu RequestId (A-130): CHỈ mã thao tác + Id / bộ lọc ngày — KHÔNG chữ tự do, kể cả dạng băm; đổi Id thì đổi dấu', () => {
  const secret = 'Nguyễn Văn A 079123456789';
  const p = u.buildProcessCommand('reportError', [1, 2], secret, true, '');
  const fp = u.processFingerprint('reportError', p);
  assert.equal(fp, 'reportError|1,2');
  assert.equal(fp, u.processFingerprint('reportError', u.buildProcessCommand('reportError', [1, 2], secret + '!', true, '')), 'chữ tự do không vào dấu');
  assert.notEqual(fp, u.processFingerprint('reportError', u.buildProcessCommand('reportError', [1, 3], secret, true, '')));
  assert.notEqual(fp, u.processFingerprint('confirm', u.buildProcessCommand('confirm', [1, 2], secret, true, '')));
  const e = u.buildExportCommand([], true, { arrivalDateFrom: '2026-12-01', arrivalDateTo: '2026-12-02', guestKind: 1, keyword: 'Nguyễn Văn A' }, '');
  const { requestId, ...content } = e;
  const efp = u.exportFingerprint(content);
  assert.ok(!efp.includes('Nguyễn'), 'dấu không chứa chữ thô của từ khoá: ' + efp);
  assert.ok(efp.includes(u.textDigest('Nguyễn Văn A')), 'từ khoá vào dấu dưới dạng băm');
  assert.notEqual(efp, u.exportFingerprint({ ...content, keyword: 'Trần B' }), 'đổi từ khoá là ý định khác ⇒ không dùng lại mã yêu cầu của lô cũ');
  assert.equal(efp, u.exportFingerprint({ ...content }), 'cùng nội dung ⇒ cùng dấu');
  assert.notEqual(efp, u.exportFingerprint({ ...content, arrivalDateTo: '2026-12-03' }));
  assert.notEqual(efp, u.exportFingerprint({ ...content, overdueOnly: true }), 'đổi nút Quá hạn là ý định khác');
  assert.notEqual(efp, u.exportFingerprint({ ...content, exportId: 29 }));
  assert.equal(u.textDigest(''), '');
});

test('thân lệnh Xuất ĐỦ mười trường: chọn dòng bỏ bộ lọc · tất cả theo bộ lọc bỏ Id', () => {
  const filter = { arrivalDateFrom: '2026-12-01T00:00:00', arrivalDateTo: '2026-12-03', guestKind: 0, keyword: '  An ', onlyCheckinReverted: true, overdueOnly: true, exportId: 29 };
  const pick = u.buildExportCommand([7, 7, 2], false, filter, 'rq');
  assert.deepEqual(Object.keys(pick).sort(), ['arrivalDateFrom', 'arrivalDateTo', 'exportId', 'guestKind', 'ids', 'keyword', 'onlyCheckinReverted', 'overdueOnly', 'requestId', 'selectAllByFilter']);
  assert.deepEqual(pick, { ids: [2, 7], selectAllByFilter: false, arrivalDateFrom: null, arrivalDateTo: null, guestKind: null, keyword: null, onlyCheckinReverted: null, overdueOnly: null, exportId: null, requestId: 'rq' });
  const all = u.buildExportCommand([7], true, filter, 'rq');
  assert.deepEqual(all, { ids: [], selectAllByFilter: true, arrivalDateFrom: '2026-12-01', arrivalDateTo: '2026-12-03', guestKind: 0, keyword: 'An', onlyCheckinReverted: true, overdueOnly: true, exportId: 29, requestId: 'rq' });
  assert.equal(u.buildExportCommand([], true, { ...filter, guestKind: null }, 'r').guestKind, null);
});

test('RequestIntent cho Xuất: mất phản hồi ⇒ bấm lại CÙNG mã; máy chủ đã lưu ⇒ mã MỚI; từ chối rõ ⇒ bỏ lần chờ', () => {
  const store = new Map();
  const storage = { getItem: (k) => store.get(k) ?? null, setItem: (k, v) => store.set(k, v), removeItem: (k) => store.delete(k) };
  let n = 0;
  const intent = new ri.RequestIntent(storage, ri.pendingKey('declaration', 7, 3, 'export'), new Map(), () => `id-${++n}`);
  const fp = u.exportFingerprint(u.buildExportCommand([1, 2], false, { arrivalDateFrom: null, arrivalDateTo: null, guestKind: null, keyword: null }, ''));
  const first = intent.next(fp);
  const again = intent.next(fp);   // mất phản hồi rồi bấm lại
  assert.equal(again.requestId, first.requestId);
  const ok = ri.readCommandOutcome({ status: true, data: { resultCode: 'OK', isDuplicate: false } });
  assert.equal(ok.settled, true);
  intent.settle(again.requestId);
  assert.notEqual(intent.next(fp).requestId, first.requestId, 'sau khi máy chủ đã lưu, ý định mới có mã mới');
  const rejected = ri.readCommandOutcome({ status: false, message: 'EXPORT_LIMIT: Mỗi lần xuất tối đa 500 hồ sơ', field: 'Ids', data: null });
  assert.equal(rejected.rejected, true);
  assert.ok(![...store.values()].some((v) => v.includes('Nguyễn')), 'kho phiên chỉ giữ mã + dấu');
});

test('xuất: khoá nút theo số dòng chọn / đang chạy; số lô 500 mỗi lô', () => {
  assert.equal(u.exportBlockReason(0, false), 'none');
  assert.equal(u.exportBlockReason(500, false), null);
  assert.equal(u.exportBlockReason(501, false), 'tooMany');
  assert.equal(u.exportBlockReason(3, true), 'running');
  assert.equal(u.exportBatchCount(0), 0);
  assert.equal(u.exportBatchCount(500), 1);
  assert.equal(u.exportBatchCount(501), 2);
  assert.equal(m.DECLARATION_EXPORT_MAX, 500);
  assert.equal(m.DECLARATION_PROCESS_MAX, 100);
});

test('file của lô: còn tải chỉ khi máy chủ cho + Thành công (một phần) + chưa xoá + còn hạn', () => {
  const now = new Date('2026-12-01T10:00:00');
  const base = { id: 1, result: 1, fileName: 'KhaiBaoLuuTru_1.xml', fileExpiresAt: '2026-12-01T12:00:00', fileDeletedAt: null, canDownload: true };
  assert.equal(u.batchFileState(base, now), 'available');
  assert.equal(u.canDownloadBatch(base, now), true);
  assert.equal(u.canDownloadBatch({ ...base, result: 2 }, now), true);
  assert.equal(u.batchFileState({ ...base, fileExpiresAt: '2026-12-01T09:59:00' }, now), 'expired');
  assert.equal(u.canDownloadBatch({ ...base, fileExpiresAt: '2026-12-01T09:59:00' }, now), false);
  assert.equal(u.batchFileState({ ...base, fileDeletedAt: '2026-12-01T09:00:00' }, now), 'deleted');
  assert.equal(u.batchFileState({ ...base, result: 3 }, now), 'none');
  assert.equal(u.batchFileState({ ...base, result: 0 }, now), 'none');
  assert.equal(u.canDownloadBatch({ ...base, canDownload: false }, now), false);
});

test('kết quả từng dòng: mở hộp chỉ khi có dòng bị loại; dòng bị loại trước; tên từ lưới; câu bỏ mã gợi ý', () => {
  const result = { rows: [{ id: 2, ok: true, reasonCode: null, message: null }, { id: 1, ok: false, reasonCode: 'CONTENT_CHANGED', message: 'CONTENT_CHANGED: Dữ liệu đã đổi' }], processedCount: 1, isDuplicate: false, resultCode: 'OK' };
  assert.deepEqual(u.processSummary(result), { processed: 1, excluded: 1, showDialog: true });
  assert.deepEqual(u.processSummary({ ...result, rows: [result.rows[0]] }), { processed: 1, excluded: 0, showDialog: false });
  const rows = u.processResultRows(result.rows, { 1: 'An', 2: 'Bình' });
  assert.deepEqual(rows.map((r) => [r.id, r.name, r.message]), [[1, 'An', 'Dữ liệu đã đổi'], [2, 'Bình', '']]);
});

test('ô Thời gian: quá hạn / còn hạn kèm giờ phút; thiếu hạn ⇒ chưa xác định', () => {
  assert.deepEqual(u.overdueParts(135, '2026-12-01T10:00:00'), { kind: 'overdue', hours: 2, minutes: 15 });
  assert.deepEqual(u.overdueParts(-220, '2026-12-01T10:00:00'), { kind: 'remaining', hours: 3, minutes: 40 });
  assert.equal(u.overdueParts(null, '2026-12-01').kind, 'undetermined');
  assert.equal(u.overdueParts(30, null).kind, 'undetermined');
});

test('danh sách khách lưu trú: lỗi bộ lọc, thân lệnh, logView chỉ khi Xem, khoá Xuất / In', () => {
  assert.equal(u.guestListFilterError('day', null, null, null, ''), 'required');
  assert.equal(u.guestListFilterError('range', null, '2026-12-05', '2026-12-01', ''), 'inverted');
  assert.equal(u.guestListFilterError('range', null, '2026-11-01', '2026-12-15', ''), 'tooLarge');
  assert.equal(u.guestListFilterError('day', '2026-12-01', null, null, 'x'.repeat(51)), 'roomTooLong');
  assert.equal(u.guestListFilterError('day', '2026-12-01', null, null, 'x'.repeat(50)), null);
  assert.equal(u.guestListFilterError('day', '2026-12-01', null, null, '101'), null);
  assert.deepEqual(u.guestListRange('day', '2026-12-01', null, null), { from: '2026-12-01', to: '2026-12-01' });
  const cmd = u.buildGuestListCommand({ from: '2026-12-01', to: '2026-12-01' }, '2', '', ' 101 ', true, 1, 50);
  assert.deepEqual(cmd, { fromDate: '2026-12-01', toDate: '2026-12-01', nationalityKind: 2, declarationState: null, roomCode: '101', logView: true, pageIndex: 1, pageSize: 50 });
  assert.equal(u.buildGuestListCommand({ from: 'a', to: 'b' }, 0, 0, null, false, 2, 20).declarationState, 0, 'Chưa đủ (0) không bị coi là Tất cả');
  assert.equal(u.guestListOutputBlock(false, 10, false), 'notViewed');
  assert.equal(u.guestListOutputBlock(true, 0, false), 'empty');
  assert.equal(u.guestListOutputBlock(true, 5001, false), 'tooMany');
  assert.equal(u.guestListOutputBlock(true, 5000, false), null);
  assert.equal(u.guestListOutputBlock(true, 10, true), 'running');
});

test('quyền FAIL-CLOSED: controller đã đăng ký mà thiếu hành động ⇒ khoá giả; chưa đăng ký ⇒ giữ nguyên', () => {
  const keys = u.failClosedRoleKeys({ Index: 'h1' }, true, m.DECLARATION_ROLE_ACTIONS);
  assert.equal(keys.Index, 'h1');
  assert.equal(keys.Export, '__no-role-Export__');
  assert.equal(keys.Retry, '__no-role-Retry__');
  assert.deepEqual(u.failClosedRoleKeys({}, false, m.DECLARATION_ROLE_ACTIONS), {});
  assert.equal(u.mustStop(false, 3, 4, false), true);
  assert.equal(u.mustStop(false, 3, 3, false), false);
});

test('thông điệp «MÃ: câu» của BE', () => {
  assert.equal(u.messageCode('RANGE_TOO_LARGE: Khoảng ngày đến tối đa 31 ngày'), 'RANGE_TOO_LARGE');
  assert.equal(u.messageText('RANGE_TOO_LARGE: Khoảng ngày đến tối đa 31 ngày'), 'Khoảng ngày đến tối đa 31 ngày');
  assert.equal(u.messageText('Dữ liệu không tồn tại'), 'Dữ liệu không tồn tại');
  assert.equal(u.messageText(null), '');
});

test('«Xuất tất cả»: chỉ khi CHỈ chip Sẵn sàng; bộ lọc chụp từ lượt tải; tham số đếm kèm exportableOnly (decisions #23)', () => {
  assert.deepEqual(u.statusList('1,2'), [1, 2]);
  assert.deepEqual(u.statusList([1]), [1]);
  assert.equal(u.isReadyOnly('1'), true);
  assert.equal(u.isReadyOnly(1), true);
  assert.equal(u.isReadyOnly('1,2'), false);
  assert.equal(u.isReadyOnly(undefined), false, 'chip Tất cả ⇒ không có nút');
  assert.equal(u.isReadyOnly('0'), false);
  const filter = u.gridFilterOf({ pageIndex: 3, status: '1', keyword: ' An ', arrivalDateFrom: '2026-12-01T00:00:00', overdueOnly: 'true', onlyCheckinReverted: false, exportId: '29', guestKind: '0' });
  assert.deepEqual(filter, { arrivalDateFrom: '2026-12-01', arrivalDateTo: null, guestKind: 0, keyword: 'An', onlyCheckinReverted: null, overdueOnly: true, exportId: 29 });
  assert.deepEqual(u.exportCountParams(filter), { status: 1, exportableOnly: true, arrivalDateFrom: '2026-12-01', guestKind: 0, keyword: 'An', overdueOnly: true, exportId: 29 });
});

test('đường cũ về màn gộp: giữ đúng ý (Quá hạn, chip, hộp) và không còn đường lạc', () => {
  const r = (url) => u.declarationRedirectUrl(url);
  const base = '/manage/letan/main/declaration';
  assert.equal(r(`${base}/overdue?deadlineState=0&guestKind=1`), `${base}?guestKind=1&overdueOnly=true`);
  assert.equal(r(`${base}/overdue`), `${base}?overdueOnly=true`);
  assert.equal(r(`${base}/export?arrivalDateFrom=2026-12-01&keyword=An`), `${base}?arrivalDateFrom=2026-12-01&keyword=An&status=1`);
  assert.equal(r(`${base}/process`), `${base}?status=2`);
  assert.equal(r(`${base}/process?status=4&exportId=7`), `${base}?exportId=7&status=4`);
  assert.equal(r(`${base}/export/batches`), `${base}?box=batches`);
  assert.equal(r(`${base}/personal-data`), `${base}?box=personal`);
  assert.equal(r(`${base}/personal-data/pending`), `${base}?box=personal&view=1`);
  assert.equal(r(`${base}/personal-data/expired`), `${base}?box=personal&view=2`);
  assert.equal(r(`${base}/guest-list`), `${base}?box=police`);
});

test('ý muốn mở màn: tab=overdue ⇒ Quá hạn; box / view ⇒ mở hộp; tham số mở màn không gửi máy chủ', () => {
  const p = { tab: 'overdue', box: 'personal', view: '2', pageSize: 50 };
  assert.deepEqual(u.takeScreenIntent(p), { box: 'personal', view: 2 });
  assert.deepEqual(p, { pageSize: 50, overdueOnly: true });
  assert.deepEqual(u.takeScreenIntent({ box: 'khac' }), { box: null, view: 0 });
  assert.equal(u.isOn('true'), true);
  assert.equal(u.isOn('false'), false);
});

test('chữ trong ô: Còn thiếu / Lỗi, Thời gian (được miễn ⇒ trống), mã lỗi ⇒ tên đọc được', () => {
  assert.equal(u.issueText({ status: 0, errorMessage: null, missingLabels: ['Ngày sinh', 'Địa chỉ'] }), 'Ngày sinh, Địa chỉ');
  assert.equal(u.issueText({ status: 4, errorMessage: 'PORTAL: Sai số', missingLabels: ['x'] }), 'Sai số');
  const row = { status: 0, isObsolete: false, deadlineState: 0, deadline: '2026-12-01T10:00:00', minutesOverdue: 135 };
  assert.deepEqual(u.timeCell(row), { kind: 'overdue', hours: 2, minutes: 15 });
  assert.equal(u.timeCell({ ...row, minutesOverdue: -30 }).kind, 'remaining');
  assert.equal(u.timeCell({ ...row, minutesOverdue: null }).kind, 'none', 'được miễn quá hạn');
  assert.equal(u.timeCell({ ...row, status: 3 }).kind, 'none');
  assert.equal(u.timeCell({ ...row, isObsolete: true }).kind, 'none');
  assert.equal(u.timeCell({ ...row, deadlineState: 2 }).kind, 'undetermined');
  assert.equal(u.timeCell({ ...row, deadline: null }).kind, 'undetermined');
  assert.equal(u.errorCodeKey('CONG_TU_CHOI'), 'declaration.errorCodes.CONG_TU_CHOI');
  assert.equal(u.errorCodeKey('MA_LA'), 'declaration.errorCodes.other');
  assert.equal(u.errorCodeKey(null), '');
});
