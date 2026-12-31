// =============================================================================
// customer-ops.test.mjs — ĐỢT 2 (A-121) của module Khách hàng: ẩn danh hoá F-03-05 (M7 một khách, M8 theo lô), gộp F-03-07 (M9 + M10), sao chép F-03-08 (M12).
// (1) HÀM THUẦN customer-ops.util.ts (chạy thật): lý do 1–500, GATE-11 fail-closed, kết cục lệnh ghi, dấu RequestIntent KHÔNG chứa dữ liệu cá nhân, quét lô dồn trang + chống lặp vô hạn,
//     trần 5000, gộp không tự chọn hồ sơ giữ + mốc NGUYÊN CHUỖI, sao chép chỉ dòng đang hiện / chỉ «Vẫn tạo» dòng Cảnh báo trùng; payload ĐỦ trường (lessons #13).
// (2) HỢP ĐỒNG với BE: route + động từ ↔ CustomerController.Erasure.cs; khoá payload ↔ lệnh C#; kiểu ↔ DTO C#; giá trị enum.
// (3) NỐI DÂY (chuỗi mã): quyền fail-closed Anonymize / Merge / Copy, điểm vào khoá theo chỉ đọc, RequestIntent (lessons #22), dừng khi đổi vai trò / đóng hộp (lessons #25), chặn ghi tới khi nạp
//     xong (lessons #27), ô tìm gộp gửi excludeReadOnly, sao chép lấy khách sạn của LƯỢT TẢI (lessons #14), i18n vi / en.
// Giới hạn nói thẳng: (3) kiểm CHUỖI mã, KHÔNG dựng component / gọi BE; trình duyệt: CHƯA kiểm. Dữ liệu thử là dữ liệu GIẢ.
// Đột biến trên BẢN SAO ngoài cây git: đặt `CUSTOMER_OPS_DIR` (thư mục module đã bị phá).
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, statSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import typescript from 'typescript';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.CUSTOMER_OPS_DIR || join(APP, 'features', 'main', 'customer');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const KIT = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit);
const contactRules = readFileSync(join(KIT, 'platform', 'core', 'utils', 'contact-rules.util.ts'), 'utf8');
const numberFormat = readFileSync(join(KIT, 'platform', 'core', 'utils', 'number-format.util.ts'), 'utf8');   // hàm thuần (không import) — dùng NGUYÊN VĂN bản thật cho sentenceNumber
const { mod: u, cleanup } = await loadTs(join(DIR, 'customer-ops.util.ts'), { stubs: { '@core/utils/contact-rules.util': contactRules, '@core/utils/number-format.util': numberFormat } });
after(cleanup);

const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '').replace(/\r/g, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));
const be = (...p) => code(readFileSync(join(BE, ...p), 'utf8'));
const camel = (s) => s[0].toLowerCase() + s.slice(1);
const csProps = (text) => [...text.matchAll(/public\s+(?!class\b|abstract\b|static\b|const\b)[\w?<>]+\s+(\w+)\s*(?:\{|\n\s*\{)/g)].map((m) => camel(m[1])).sort();
const tsKeys = (text, name) => {
  const body = new RegExp(`export interface ${name} \\{([\\s\\S]*?)\\n\\}`).exec(text)?.[1] ?? '';
  return [...body.matchAll(/^\s{2}(\w+)\??:/gm)].map((m) => m[1]).sort();
};
const bodyOf = (text, signature, indent = '  ') => {
  const found = new RegExp(`\\n${indent}${signature}[^\\n]*?(?:\\{[^\\n]*\\}\\n|[\\s\\S]*?\\n${indent}\\};?\\n)`).exec(text)?.[0] ?? '';
  assert.ok(found, `không thấy thân: ${signature}`);
  return found;
};
const walk = (dir) => readdirSync(dir).flatMap((n) => { const p = join(dir, n); return statSync(p).isDirectory() ? walk(p) : [p]; });
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();

const util = read('customer-ops.util.ts');
const model = read('customer.model.ts');
const service = read('customer-ops.service.ts');
const intentTs = read('customer-ops.intent.ts');
const list = read('customer.component.ts');
const anon = read('anonymize', 'customer-anonymize.component.ts');
const anonHtml = read('anonymize', 'customer-anonymize.component.html');
const batch = read('anonymize-batch', 'customer-anonymize-batch.component.ts');
const batchHtml = read('anonymize-batch', 'customer-anonymize-batch.component.html');
const merge = read('merge', 'customer-merge.component.ts');
const mergeHtml = read('merge', 'customer-merge.component.html');
const mergeConfirm = read('merge', 'customer-merge-confirm.component.ts');
const copy = read('copy', 'customer-copy.component.ts');
const copyHtml = read('copy', 'customer-copy.component.html');

// ── (1) HÀM THUẦN ────────────────────────────────────────────────────────────

test('A-145 · hộp ẩn danh hoá / gộp / sao chép / lô: chỉ ĐÓNG khi `account` mà khách sạn THẬT SỰ đổi; làm mới tài khoản cùng khách sạn giữ hộp; hộp đã đóng không đóng lần nữa', () => {
  assert.equal(u.closesOnHotelChange('account', false, 11, 22), true);
  assert.equal(u.closesOnHotelChange('account', false, 11, 11), false, 'làm mới tài khoản / quyền cùng khách sạn');
  assert.equal(u.closesOnHotelChange('account', true, 11, 22), false, 'đã đóng');
  assert.equal(u.closesOnHotelChange('catalog', false, 11, 22), false, 'sự kiện khác account');
  assert.equal(u.closesOnHotelChange('account', false, null, undefined), false);
  assert.equal(u.closesOnHotelChange('account', false, undefined, 22), true);
});

test('Lý do 1–500 ký tự sau khi cắt (R-03-05-3, R-03-07-6); validator mang câu riêng của thao tác', () => {
  assert.equal(u.reasonErrorOf(''), 'required');
  assert.equal(u.reasonErrorOf('   \n '), 'required', 'toàn khoảng trắng = trống');
  assert.equal(u.reasonErrorOf(null), 'required');
  assert.equal(u.reasonErrorOf('a'), '');
  assert.equal(u.reasonErrorOf(` ${'x'.repeat(500)} `), '', 'cắt rồi mới đếm');
  assert.equal(u.reasonErrorOf('x'.repeat(501)), 'tooLong');
  const v = u.reasonValidator('customer.merge.reasonRequired');
  assert.deepEqual(v({ value: ' ' }), { reasonRequired: { messageKey: 'customer.merge.reasonRequired' } });
  assert.equal(v({ value: 'ok' }), null);
  assert.equal(v({ value: 'y'.repeat(501) }).reasonTooLong.messageKey, 'customer.reasonTooLong');
});

test('GATE-11 fail-closed: chặn khi cờ máy chủ HOẶC một dòng mức Chặn; phản hồi lạ = chưa kiểm', () => {
  const warn = { customerId: 1, source: 'MOD-13', code: 'KHIEU_NAI_CHUA_DONG', message: 'm', level: 2, levelName: 'Cảnh báo' };
  const block = { ...warn, code: 'DANG_O', level: 1, levelName: 'Chặn' };
  assert.equal(u.hasBlockingIssue({ hasBlocking: false, issues: [block] }), true, 'dòng Chặn thắng cờ false');
  assert.equal(u.hasBlockingIssue({ hasBlocking: true, issues: [] }), true);
  assert.equal(u.hasBlockingIssue({ hasBlocking: false, issues: [warn] }), false);
  assert.equal(u.gateResultOf(null), null);
  assert.equal(u.gateResultOf({ hasBlocking: false }), null, 'thiếu issues ⇒ chưa kiểm');
  const g = u.gateResultOf({ operation: 1, hasBlocking: false, issues: [warn, { code: 'X', level: 7 }, null], truncatedSources: ['MOD-13', 3] });
  assert.equal(g.issues.length, 1, 'dòng mức lạ / rỗng bị bỏ');
  assert.deepEqual(g.truncatedSources, ['MOD-13']);
  assert.equal(u.hasOpenComplaint(g.issues), true);
  assert.equal(u.hasOpenComplaint([block]), false);
});

test('Kết cục lệnh ghi: OK / kết quả cũ / ERR-STATE / GATE_BLOCKED / lỗi ô / từ chối / chưa rõ', () => {
  const o = (x) => u.opsOutcomeKind({ ok: false, duplicate: false, code: '', field: '', rejected: false, ...x });
  assert.equal(o({ ok: true }), 'ok');
  assert.equal(o({ ok: true, duplicate: true }), 'duplicate');
  assert.equal(o({ code: 'ERR-STATE' }), 'stale');
  assert.equal(o({ code: 'GATE_BLOCKED', rejected: true }), 'blocked');
  assert.equal(o({ field: 'Reason', rejected: true }), 'fieldError');
  assert.equal(o({ code: 'INVALID_PAIR', rejected: true }), 'refused');
  assert.equal(o({}), 'failed', 'lỗi chung / mất phản hồi ⇒ giữ mã');
});

test('Dấu RequestIntent CHỈ chứa Id / mã — không họ tên, số giấy tờ, lý do; tập Id lớn rút gọn', () => {
  assert.equal(u.anonymizeFingerprint(12), 'anonymize|12');
  assert.equal(u.mergeFingerprint(3, 9), 'merge|3|9');
  assert.notEqual(u.mergeFingerprint(3, 9), u.mergeFingerprint(9, 3), 'đổi chiều gộp = ý định khác');
  const ids = Array.from({ length: 5000 }, (_, i) => i + 1);
  const fp = u.batchFingerprint(ids);
  assert.ok(fp.length < 40, 'không ghi cả danh sách vào kho');
  assert.equal(u.batchFingerprint([3, 1, 2, 2]), u.batchFingerprint([1, 2, 3]), 'bỏ trùng + sắp xếp như máy chủ');
  assert.notEqual(u.batchFingerprint([1, 2, 3]), u.batchFingerprint([1, 2, 4]));
  assert.notEqual(u.copyFingerprint(5, [1, 2], []), u.copyFingerprint(5, [1, 2], [2]), '«Vẫn tạo» đổi ⇒ dấu đổi');
  for (const sig of ['anonymizeFingerprint', 'mergeFingerprint', 'batchFingerprint', 'copyFingerprint']) {
    assert.doesNotMatch(bodyOf(util, `export function ${sig}\\(`, ''), /fullName|identificationCard|reason|phone|email/, sig);
  }
  assert.equal(u.isBatchRootId('0b0c1f7e-3a1b-4c55-9a0e-2b4d1c3e5f60'), true);
  assert.equal(u.isBatchRootId('a#1'), false);
  assert.equal(u.isBatchRootId('x'.repeat(59)), false);
});

test('Payload ĐỦ trường (lessons #13): ẩn danh, gộp (mốc NGUYÊN CHUỖI), sao chép', () => {
  assert.deepEqual(u.buildAnonymizePayload(7, 2, '  khách yêu cầu  ', 'r1'), { customerId: 7, hotelId: 2, reason: 'khách yêu cầu', requestId: 'r1' });
  assert.deepEqual(u.buildAnonymizePayload(7, 2, null, null), { customerId: 7, hotelId: 2, reason: null, requestId: null }, 'Kiểm tra điều kiện');
  const stamp = '2026-12-01T10:11:12.1234567';
  const pair = { keep: { id: 3, updatedDate: stamp }, merged: { id: 9, updatedDate: null } };
  assert.deepEqual(u.buildMergePayload(pair, 2, ' trùng ', 'r2'), {
    keepCustomerId: 3, mergedCustomerId: 9, hotelId: 2, reason: 'trùng', requestId: 'r2', expectedKeepUpdatedDate: stamp, expectedMergedUpdatedDate: null,
  });
  assert.deepEqual(u.buildCopyPayload(1, 4, [5, 5, 2, 'x', -1], [2], 'r3'), { hotelId: 1, sourceHotelId: 4, customerIds: [2, 5], forceCreateIds: [2], requestId: 'r3' });
});

test('Ẩn danh hoá: «Xác nhận» chỉ khi đã kiểm, không chặn, lý do hợp lệ, đã tick «Tôi hiểu», không bận', () => {
  const gate = { operation: 1, issues: [], hasBlocking: false, truncatedSources: [] };
  const ok = { gate, reason: 'ok', acknowledged: true, busy: false };
  assert.equal(u.canConfirmAnonymize(ok), true);
  assert.equal(u.canConfirmAnonymize({ ...ok, gate: null }), false, 'chưa kiểm');
  assert.equal(u.canConfirmAnonymize({ ...ok, gate: { ...gate, hasBlocking: true } }), false);
  assert.equal(u.canConfirmAnonymize({ ...ok, acknowledged: false }), false);
  assert.equal(u.canConfirmAnonymize({ ...ok, reason: ' ' }), false);
  assert.equal(u.canConfirmAnonymize({ ...ok, busy: true }), false);
});

test('Lô: «Tạo trước ngày» không sau hôm nay; quét dồn trang, bỏ trùng, chốt mốc lần đầu, không lặp vô hạn', () => {
  assert.equal(u.createdBeforeOf('2026-12-01', '2026-12-01'), '2026-12-01');
  assert.equal(u.createdBeforeOf('2026-12-02', '2026-12-01'), null);
  assert.equal(u.createdBeforeOf(new Date(2024, 0, 1), '2026-12-01'), '2024-01-01');
  assert.equal(u.createdBeforeOf(null, '2026-12-01'), null);
  let s = u.startScan('2024-01-01');
  assert.deepEqual(u.nextScanPayload(s, 2), { hotelId: 2, createdBefore: '2024-01-01', afterId: null, snapshotMaxId: null });
  const row = (id, w = 0) => ({ id, fullName: `Khách ${id}`, createdDate: '2023-01-01', warningCount: w });
  s = u.applyScanPage(s, { snapshotMaxId: 900, lastId: 50, scannedCount: 50, totalCount: 120, isFinished: false, rows: [row(1), row(50, 2)] });
  assert.equal(s.snapshotMaxId, 900);
  assert.deepEqual(u.nextScanPayload(s, 2), { hotelId: 2, createdBefore: '2024-01-01', afterId: 50, snapshotMaxId: 900 });
  s = u.applyScanPage(s, { snapshotMaxId: 999, lastId: 100, scannedCount: 100, totalCount: 120, isFinished: false, rows: [row(50), row(77)] });
  assert.equal(s.snapshotMaxId, 900, 'mốc chốt ở lần đầu (khách tạo sau không tính — R-03-05-31)');
  assert.deepEqual(s.rows.map((x) => x.id), [1, 50, 77]);
  assert.equal(s.finished, false);
  assert.equal(u.applyScanPage(s, { snapshotMaxId: 900, lastId: 100, scannedCount: 100, totalCount: 120, isFinished: false, rows: [] }).finished, true, 'không tiến ⇒ dừng');
  assert.equal(u.applyScanPage(s, null).finished, true, 'phản hồi lạ ⇒ dừng');
  assert.equal(u.applyScanPage(s, { snapshotMaxId: 900, lastId: 120, scannedCount: 120, totalCount: 120, isFinished: true, rows: [] }).finished, true);
});

test('Lô: tập chọn 1–5000, chỉ trong khách ĐÃ QUÉT (lessons #19); đếm cảnh báo; kết quả và danh sách lỗi KHÔNG họ tên', () => {
  assert.equal(u.batchSelectionError(0), 'empty');
  assert.equal(u.batchSelectionError(5000), '');
  assert.equal(u.batchSelectionError(5001), 'tooMany');
  assert.equal(u.canContinueBatch({ selected: 1, busy: false, finished: true }), true);
  assert.equal(u.canContinueBatch({ selected: 1, busy: false, finished: false }), false, 'A-129 mục 4 (R-03-05-31): đang quét ⇒ KHÔNG xác nhận được, kể cả chọn tay');
  assert.equal(u.canContinueBatch({ selected: 5001, busy: false, finished: true }), false);
  assert.equal(u.canContinueBatch({ selected: 3, busy: true, finished: true }), false);
  assert.match(code(readFileSync(join(DIR, 'anonymize-batch', 'customer-anonymize-batch.component.ts'), 'utf8')), /canContinueBatch\(\{ selected: this\.selectedIds\.length, busy: this\.saving, finished: this\.scan\?\.finished === true \}\)/, 'nút nối đúng cờ quét xong');
  const rows = [{ id: 1, warningCount: 0 }, { id: 2, warningCount: 3 }, { id: 3, warningCount: 1 }];
  assert.deepEqual(u.selectedCandidateIds(new Set([3, 1, 99]), rows), [1, 3], 'Id lạ bị bỏ');
  assert.equal(u.warnedCount(new Set([1, 2, 3]), rows), 2);
  const items = [
    { customerId: 4, result: 1, resultCode: null }, { customerId: 5, result: 3, resultCode: 'BATCH_ROW_ERROR' },
    { customerId: 6, result: 2, resultCode: 'GATE_BLOCKED' }, { customerId: 7, result: 3, resultCode: null }, { customerId: 8, result: 0 },
  ];
  assert.deepEqual(u.batchCounts(items), { processed: 1, skipped: 1, error: 2, notProcessed: 1 });
  assert.deepEqual(u.filterBatchItems(items, 3).map((x) => x.customerId), [5, 7]);
  assert.equal(u.filterBatchItems(items, null).length, 5);
  assert.equal(u.batchErrorText(items), '#5\tBATCH_ROW_ERROR\n#7\t');
  assert.deepEqual(u.pageSlice([1, 2, 3, 4, 5], 1, 2), [3, 4]);
  assert.equal(u.pageCountOf(0, 50), 1);
  assert.equal(u.pageCountOf(101, 100), 2);
});

test('Gộp: KHÔNG tự chọn hồ sơ giữ (R-03-07-5); cặp khác nhau, không chỉ đọc; ứng viên bỏ A và hồ sơ chỉ đọc', () => {
  const a = { id: 1, isReadOnly: false, isAnonymized: false, mergedIntoId: null, updatedDate: 's1' };
  const b = { id: 2, isReadOnly: false, isAnonymized: false, mergedIntoId: null, updatedDate: 's2' };
  assert.equal(u.mergePair(a, b, null), null, 'chưa chọn hồ sơ giữ');
  assert.equal(u.mergePair(a, b, 5), null);
  assert.equal(u.mergePair(a, a, 1), null, 'hai hồ sơ phải khác nhau');
  assert.deepEqual(u.mergePair(a, b, 2), { keep: b, merged: a });
  const state = { a, b, keepId: 1, reason: 'trùng hồ sơ', busy: false };
  assert.equal(u.canContinueMerge(state), true);
  assert.equal(u.canContinueMerge({ ...state, keepId: null }), false);
  assert.equal(u.canContinueMerge({ ...state, reason: '' }), false);
  assert.equal(u.canContinueMerge({ ...state, b: { ...b, isAnonymized: true } }), false);
  assert.equal(u.canContinueMerge({ ...state, b: { ...b, mergedIntoId: 8 } }), false);
  assert.equal(u.canContinueMerge({ ...state, busy: true }), false);
  assert.deepEqual(u.mergeCandidatesOf([a, b, { ...b, id: 3, isReadOnly: true }, null, { x: 1 }], 1).map((x) => x.id), [2]);
  const rows = u.mergeCompareRows({ ...a, fullName: 'Nguyễn Văn A', identificationType: 0, identificationCard: '0791', consentEmail: true, createdDate: '2024-01-01' },
    { ...b, fullName: 'Nguyen Van A', identificationCard: null, consentEmail: false, createdDate: '2024-01-01' },
    { idType: () => 'CCCD', yesNo: (v) => (v ? 'Có' : 'Không'), date: (v) => String(v ?? '') });
  assert.deepEqual(rows.map((r) => r.key), ['fullName', 'identificationCard', 'nationalityId', 'phone', 'email', 'address', 'birthday', 'guestClassId', 'consentEmail', 'consentSms', 'createdDate']);
  assert.deepEqual(rows[1], { key: 'identificationCard', a: 'CCCD 0791', b: '', differs: true }, 'số giấy tờ nguyên văn (D90)');
  assert.equal(rows.find((r) => r.key === 'createdDate').differs, false);
});

test('Sao chép: bật chỉ khi dòng đang hiện là khách sạn KHÁC + có chọn; chỉ dòng của nguồn; «Vẫn tạo» chỉ dòng Cảnh báo trùng', () => {
  assert.equal(u.copyAllowed('otherHotel', 1, true), true);
  assert.equal(u.copyAllowed('otherHotel', 1, false), false, 'A-129 mục 3: khách sạn không có vai trò ⇒ khoá');
  assert.equal(u.copyAllowed('otherHotel', 0, true), false);
  for (const reason of ['', 'pendingFilter', 'unknownHotel', 'loading', 'loadFailed']) assert.equal(u.copyAllowed(reason, 3, true), false, reason);
  assert.equal(u.canCopyFromHotel([{ id: 2, canCopyFrom: true }, { id: 3, canCopyFrom: false }], 2), true);
  assert.equal(u.canCopyFromHotel([{ id: 2, canCopyFrom: true }, { id: 3, canCopyFrom: false }], 3), false);
  assert.equal(u.canCopyFromHotel([{ id: 2 }], 2), false, 'thiếu cờ ⇒ fail-closed');
  const options = [{ id: 1, canCopyFrom: true, isCurrent: true }, { id: 2, canCopyFrom: true }, { id: 3, canCopyFrom: false }, { id: 0, canCopyFrom: true }, null];
  assert.deepEqual(u.copySourcesOf(options).map((x) => x.id), [2], 'nguồn sao chép: được phép và không phải khách sạn của vai trò');
  assert.deepEqual(u.copySourcesOf('lạ'), []);
  assert.equal(u.canCopyFromHotel(null, 2), false);
  assert.equal(u.canCopyFromHotel([{ id: 2, canCopyFrom: true }], null), false);
  assert.deepEqual(u.copySelection([{ id: 3, hotelId: 2 }, { id: 1, hotelId: 2 }, { id: 9, hotelId: 1 }], 2), [1, 3], 'dòng của khách sạn khác lượt tải bị bỏ');
  assert.deepEqual(u.copySelection([{ id: 3, hotelId: 2 }], null), []);
  const rows = [
    { sourceCustomerId: 1, outcome: 5 }, { sourceCustomerId: 2, outcome: 4 }, { sourceCustomerId: 3, outcome: 3 },
    { sourceCustomerId: 4, outcome: 2 }, { sourceCustomerId: 5, outcome: 1 }, { sourceCustomerId: 6, outcome: 4 },
  ];
  assert.deepEqual(u.copyPreviewCounts(rows), { valid: 1, duplicate: 2, existing: 1, blocked: 2 });
  assert.deepEqual(u.forceCreateIdsOf(rows, new Set([2, 3, 1])), [2], 'Hợp lệ / Đã có không vào forceCreateIds');
  assert.equal(u.copyWriteCount(rows, new Set()), 1, 'mặc định Bỏ qua');
  assert.equal(u.copyWriteCount(rows, new Set([2, 6])), 3);
  assert.equal(u.copyWriteCount([{ sourceCustomerId: 3, outcome: 3 }], new Set([3])), 0, 'không có dòng sẽ ghi ⇒ Áp dụng khoá');
});

// ── (2) HỢP ĐỒNG ─────────────────────────────────────────────────────────────

test('HỢP ĐỒNG: 9 lời gọi của CustomerOpsService có đúng route + động từ ở CustomerController.Erasure.cs; ô tìm gộp = POST SearchPaged của CustomerController', () => {
  const routes = [...be('Controllers', 'CustomerController.Erasure.cs').matchAll(/\[Http(Get|Post|Put|Delete)\("(\w+)/g)].map((m) => `${m[1].toLowerCase()} ${m[2]}`);
  const all = [...service.matchAll(/this\.http\.(get|post|put|delete)<[^\n]*?>\(`\$\{this\.url\}\/(\w+)`/g)].map((m) => `${m[1]} ${m[2]}`);
  const calls = all.filter((c) => !c.endsWith(' SearchPaged'));
  assert.deepEqual(calls.sort(), routes.sort());
  assert.equal(calls.length, 9);
  assert.deepEqual(all.filter((c) => c.endsWith(' SearchPaged')), ['post SearchPaged']);
  assert.match(be('Controllers', 'CustomerController.cs'), /\[HttpPost\("SearchPaged"\)\]/, 'máy chủ chỉ nhận POST (A-243)');
  assert.doesNotMatch(service, /this\.(searchPaged|count)\(/, 'lớp nền gọi GET — máy chủ trả 405');
  for (const write of ['anonymize', 'anonymizeBatch', 'retryAnonymizeBatch', 'merge', 'copy']) {
    assert.match(bodyOf(service, `${write}\\(command`), /this\.applyMutationPipe\(/, `${write}: ghi KHÔNG tự thử lại`);
  }
  const search = csProps(be('Application', 'Command', 'CustomerSearchPagedCommand.cs'));
  for (const p of ['keyword', 'excludeReadOnly']) assert.ok(search.includes(p), p);
  assert.match(service, /'\/api\/main\/Customer'/);
});

test('CHẠY THẬT ô tìm của hộp gộp: gửi POST /SearchPaged, từ khoá nằm trong thân lệnh, bỏ hồ sơ chỉ đọc', () => {
  const calls = [];
  const http = { post: (url, body) => { calls.push(['post', url, body]); return 'OK'; }, get: (url) => { calls.push(['get', url]); return 'GET'; } };
  const js = typescript.transpileModule('class S {\n' + bodyOf(service, 'searchMergeCandidates\\(term: string\\)') + '\n}', { compilerOptions: { target: typescript.ScriptTarget.ES2022, module: typescript.ModuleKind.ESNext } }).outputText;
  const S = new Function('CUSTOMER_MERGE_SEARCH_SIZE', js + '; return S;')(10);
  const s = Object.assign(new S(), { http, url: 'U', applyDefaultPipe: (x) => x, searchPaged: () => http.get('U/searchpaged') });
  assert.equal(s.searchMergeCandidates('079123456789'), 'OK');
  assert.deepEqual(calls, [['post', 'U/SearchPaged', { keyword: '079123456789', excludeReadOnly: true, pageIndex: 1, pageSize: 10 }]]);
});

test('HỢP ĐỒNG: khoá payload ↔ lệnh C# (đủ trường); kiểu ↔ DTO C#; giá trị enum', () => {
  const cmd = (name) => csProps(be('Application', 'Command', `${name}.cs`));
  assert.deepEqual(tsKeys(util, 'AnonymizeCustomerPayload'), cmd('AnonymizeCustomerCommand'));
  assert.deepEqual(tsKeys(util, 'AnonymizeBatchPreviewPayload'), cmd('AnonymizeBatchPreviewCommand'));
  assert.deepEqual(tsKeys(util, 'AnonymizeBatchPayload'), cmd('AnonymizeBatchCommand'));
  assert.deepEqual(tsKeys(util, 'RetryAnonymizeBatchPayload'), cmd('RetryAnonymizeBatchCommand'));
  assert.deepEqual(tsKeys(util, 'MergeCustomerPayload'), cmd('MergeCustomerCommand'));
  assert.deepEqual(tsKeys(util, 'CopyCustomersPayload'), cmd('CopyCustomersCommand'));
  const dto = (name) => csProps(be('Application', 'DTO', `${name}.cs`));
  for (const [ts, cs] of [
    ['CustomerGateIssue', 'CustomerGateIssueDTO'], ['CustomerGateResult', 'CustomerGateResultDTO'], ['CustomerAnonymizeResult', 'CustomerAnonymizeResultDTO'],
    ['CustomerAnonymizeCandidate', 'CustomerAnonymizeCandidateDTO'], ['CustomerAnonymizeCandidatePage', 'CustomerAnonymizeCandidatePageDTO'],
    ['CustomerAnonymizeBatchItem', 'CustomerAnonymizeBatchItemDTO'], ['CustomerAnonymizeBatchResult', 'CustomerAnonymizeBatchResultDTO'],
    ['CustomerMergeResult', 'CustomerMergeResultDTO'], ['CustomerCopyPreviewRow', 'CustomerCopyPreviewRowDTO'], ['CustomerCopyPreview', 'CustomerCopyPreviewDTO'],
    ['CustomerCopyResultRow', 'CustomerCopyResultRowDTO'], ['CustomerCopyResult', 'CustomerCopyResultDTO'],
  ]) assert.deepEqual(tsKeys(model, ts), dto(cs), `${ts} ↔ ${cs}`);
  const values = (text, name) => Object.fromEntries([...new RegExp(`enum ${name}[^{]*\\{([\\s\\S]*?)\\n\\}`).exec(text)[1].matchAll(/(\w+) = (\d+),/g)].map((m) => [m[1], Number(m[2])]));
  assert.deepEqual(values(be('Application', 'DTO', 'ECustomerGateLevel.cs'), 'ECustomerGateLevel'), { Block: 1, Warn: 2 });
  assert.match(model, /CUSTOMER_GATE_LEVEL = \{ block: 1, warn: 2 \}/);
  assert.deepEqual(values(be('Application', 'DTO', 'ECustomerCopyOutcome.cs'), 'ECustomerCopyOutcome'), { SourceMerged: 1, SourceAnonymized: 2, AlreadyExists: 3, DuplicateWarning: 4, Valid: 5 });
  assert.match(model, /CUSTOMER_COPY_OUTCOME = \{ sourceMerged: 1, sourceAnonymized: 2, alreadyExists: 3, duplicateWarning: 4, valid: 5 \}/);
  assert.deepEqual(values(be('Application', 'DTO', 'ECustomerCopyResult.cs'), 'ECustomerCopyResult'), { Copied: 1, Skipped: 2, Error: 3 });
  assert.match(model, /CUSTOMER_COPY_RESULT = \{ copied: 1, skipped: 2, error: 3 \}/);
  assert.deepEqual(values(be('Domain', 'EBatchItemResult.cs'), 'EBatchItemResult'), { NotProcessed: 0, Processed: 1, Skipped: 2, Error: 3 });
  assert.match(model, /CUSTOMER_BATCH_RESULT = \{ notProcessed: 0, processed: 1, skipped: 2, error: 3 \}/);
  const rules = be('Application', 'CustomerErasureRules.cs');
  assert.match(rules, /ReasonMaxLength = 500;/);
  assert.match(model, /CUSTOMER_REASON_MAX = 500;/);
  assert.match(rules, /BatchMaxCustomers = 5000;/);
  assert.match(model, /CUSTOMER_BATCH_MAX = 5000;/);
  assert.match(rules, /BatchRequestIdMaxLength = 58;/);
  assert.match(bodyOf(util, 'export function isBatchRootId\\(', ''), /id\.length <= 58 && !id\.includes\('#'\)/);
});

// ── (3) NỐI DÂY ──────────────────────────────────────────────────────────────

test('Nút tiến bước của ba hộp không khoá câm: thiếu gì thì bấm được và báo (dev 2026-12-10)', () => {
  const html = (dir) => readFileSync(join(DIR, dir, `customer-${dir}.component.html`), 'utf8');
  const ts = (dir) => readFileSync(join(DIR, dir, `customer-${dir}.component.ts`), 'utf8').replace(/\r/g, '');
  assert.match(html('merge'), /\[disabled\]="!canPressContinue" \(click\)="next\(\)"/);
  // R9 (dev 2026-12-24): thiếu hồ sơ giữ / lý do ⇒ ô đỏ + nhảy tới ô qua lõi (validator của ô), KHÔNG toast; chỉ «chưa chọn hồ sơ còn lại» (ô tìm không thuộc form) còn toast.
  assert.match(ts('merge'), /if \(!this\.b\) \{ this\.gSnack\.warn\(\{ title: this\.translate\.instant\('customer\.merge\.needOther'\) \}\); return; \}\s*if \(this\.form\.invalid\) \{ await this\.revealErrors\(\); return; \}/);
  assert.match(html('anonymize'), /\[disabled\]="!writable \|\| checking \|\| saving" \(click\)="next\(\)"/);
  assert.match(html('anonymize-batch'), /\[disabled\]="scanning" \(click\)="build\(\)"/);
  assert.match(html('anonymize-batch'), /\[disabled\]="saving" \(click\)="next\(\)"/);
  assert.match(ts('anonymize-batch'), /createdBefore: \[null, \[Validators\.required\]\]/);
  assert.match(ts('anonymize-batch'), /'customer\.batch\.needList' : this\.selectedIds\.length === 0 \? 'customer\.batch\.needPick'/);
});

test('Điểm vào M1: quyền fail-closed Anonymize / Merge / Copy; ẩn / khoá theo chỉ đọc; sao chép theo khách sạn của LƯỢT TẢI', () => {
  assert.match(bodyOf(list, 'override initGetRoleKey\\(\\)'), /\['Index', 'Detail', 'Create', 'Edit', 'Delete', 'Export', 'Anonymize', 'Merge', 'Copy'\]\) this\.roleKey\[a\] \?\?= `__no-role-\$\{a\}__`/);
  const page = bodyOf(list, 'get pageActions\\(\\)');
  assert.match(page, /pageBtn\('group_remove'[^\n]*this\.openAnonymizeBatch\(\), \{ out: false, role: this\.roleKey\.Anonymize, color: 'danger', disabled, tooltip: why \}\)/);
  assert.match(page, /pageBtn\('content_copy'[^\n]*this\.openCopy\(\), \{ role: this\.roleKey\.Copy, show: this\.canCopy \}\)/);   // chỉ hiện khi dùng được
  const rows = bodyOf(list, 'get rowActions\\(\\)');
  assert.match(rows, /rowBtn\('call_merge'[\s\S]*?role: this\.roleKey\.Merge, show: \(el: CustomerDTO\) => !this\.rowLocked\(el\)/);
  assert.match(rows, /rowBtn\('person_off'[\s\S]*?role: this\.roleKey\.Anonymize, color: 'danger', show: \(el: CustomerDTO\) => !this\.rowLocked\(el\)/);
  assert.match(bodyOf(list, 'openAnonymize\\(row: CustomerDTO\\)'), /if \(this\.rowLocked\(row\) \|\| !this\.canOpenProfile \|\| !this\.hasRole\(this\.roleKey\.Anonymize\)\) return;/);
  assert.match(bodyOf(list, 'openMerge\\(row: CustomerDTO\\)'), /if \(this\.rowLocked\(row\) \|\| !this\.canOpenProfile \|\| !this\.hasRole\(this\.roleKey\.Merge\)\) return;/);
  assert.match(bodyOf(list, 'openAnonymizeBatch\\(\\)'), /if \(this\.readOnly \|\| !this\.hasRole\(this\.roleKey\.Anonymize\)\) return;/);
  assert.match(bodyOf(list, 'private get copyIds\\(\\)'), /copySelection\(this\.selection\.selected, this\.loadedHotelId \?\? null\)/);
  assert.match(bodyOf(list, 'get canCopy\\(\\)'), /copyAllowed\(this\.lockReason, this\.copyIds\.length, canCopyFromHotel\(this\.hotelOptions, this\.loadedHotelId \?\? null\)\)/);
  const open = bodyOf(list, 'openCopy\\(\\)');
  assert.match(open, /const source = this\.loadedHotelId \?\? null;\s*if \(!this\.canCopy \|\| source === null \|\| !this\.hasRole\(this\.roleKey\.Copy\)\) return;/);
  assert.match(open, /sourceHotelId: source,/);
  for (const [fn, dlg, size] of [['openAnonymize', 'CustomerAnonymizeComponent', 'dialog-lg'], ['openAnonymizeBatch', 'CustomerAnonymizeBatchComponent', 'dialog-lg'], ['openMerge', 'CustomerMergeComponent', 'dialog-xl'], ['openCopy', 'CustomerCopyComponent', 'dialog-xl']]) {
    assert.match(bodyOf(list, `${fn}\\(`), new RegExp(`super\\.openEditDialog\\(${dlg}, [^,]+, '${size}', \\(result\\) => this\\.afterOpsClosed\\(result\\), \\{[\\s\\S]*?currentHotelId: this\\.currentHotelId`), fn);
  }
  assert.match(bodyOf(list, 'private afterOpsClosed\\(result: unknown\\)'), /if \(this\.destroyed\) return;/);
});

test('RequestIntent (lessons #22): mỗi lệnh ghi qua sendCustomerIntent với dấu chỉ-Id; mã mới chỉ khi máy chủ đã lưu; kho theo người dùng + khách sạn', () => {
  assert.match(intentTs, /new RequestIntent\(NO_STORAGE, pendingKey\('customer', accountId, departmentId, scope\)\)/);
  assert.match(intentTs, /const NO_STORAGE: PendingStorage = \{ getItem: \(\) => null, setItem: \(\) => undefined, removeItem: \(\) => undefined \};/, 'dữ liệu cá nhân: không kho trình duyệt');
  assert.match(intentTs, /if \(outcome\.settled\) intent\.settle\(attempt\.requestId\);\s*else if \(outcome\.rejected\) intent\.reject\(attempt\.requestId\);/);
  assert.match(bodyOf(anon, 'async confirm\\(\\)'), /sendCustomerIntent\(this\.intent, anonymizeFingerprint\(id\), \(requestId\) =>/);
  assert.match(bodyOf(batch, 'async confirm\\(\\)'), /sendCustomerIntent\(this\.intent, batchFingerprint\(ids\), \(requestId\) =>/);
  assert.match(bodyOf(merge, 'async submit\\(\\)'), /sendCustomerIntent\(this\.intent, mergeFingerprint\(pair\.keep\.id, pair\.merged\.id\), \(requestId\) =>/);
  assert.match(bodyOf(copy, 'async apply\\(\\)'), /sendCustomerIntent\(this\.intent, copyFingerprint\(this\.data\.sourceHotelId, this\.ids, forceIds\), \(requestId\) =>/);
  const all = [anon, batch, merge, mergeConfirm, copy, intentTs, util, service].join('\n');
  assert.doesNotMatch(all, /localStorage|sessionStorage\.|console\.|newIntentId\(/, 'không tự sinh mã / không kho trần / không console');
});

test('Lessons #25 / #27: dừng khi đổi vai trò / đóng hộp; nút ghi khoá tới khi nạp lại hồ sơ xong; ERR-STATE về bước 1 / «Tải lại»', () => {
  for (const [name, text] of [['anon', anon], ['batch', batch], ['merge', merge], ['copy', copy]]) {
    const ctx = bodyOf(text, 'protected override onContextChanged\\(change: ContextChange\\)');
    assert.match(ctx, /if \(!closesOnHotelChange\(change\.kind, this\.closed, this\.openedDepartment, this\.roleContext\.currentDepartment\)\) return;[^\n]*\n\s*this\.closed = true;/, name + ': chỉ đóng khi khách sạn THẬT SỰ đổi (A-145)');
    assert.match(text, /private readonly openedDepartment = this\.roleContext\.currentDepartment;/, name);
    assert.match(ctx, /this\.close\(null\);/, name);
    assert.match(bodyOf(text, 'ngOnDestroy\\(\\)'), /this\.closed = true;/, name);
  }
  assert.match(merge, /this\.confirmRef\?\.close\(false\);/, 'đổi vai trò đóng cả M10');
  assert.match(bodyOf(anon, 'get writable\\(\\)'), /this\.loadState === 'ready' && !this\.locked && this\.data\?\.currentHotelId != null/);
  assert.match(bodyOf(anon, 'get canConfirm\\(\\)'), /this\.writable && canConfirmAnonymize\(/);
  assert.match(bodyOf(merge, 'get canContinue\\(\\)'), /this\.loadState === 'ready' && !this\.loadingB && !this\.stale/);
  assert.match(bodyOf(anon, 'async confirm\\(\\)'), /case 'stale':[\s\S]*?this\.step = 'reason';\s*this\.gate = null;\s*await this\.check\(\);/);
  assert.match(bodyOf(merge, 'async submit\\(\\)'), /case 'stale':\s*this\.stale = true;/);
  assert.match(mergeHtml, /@if \(stale\) \{[\s\S]*?\(click\)="reload\(\)"/);
  assert.match(bodyOf(anon, 'async next\\(\\)'), /if \(await this\.check\(\)\) this\.step = 'confirm';/, '«Tiếp tục» luôn chạy GATE-11');
  assert.match(bodyOf(merge, 'async next\\(\\)'), /await this\.check\(\)[\s\S]*?if \(this\.hasBlocking\)/);
  for (const text of [anon, merge]) assert.match(text, /this\.service\.getById\(/, 'nạp lại hồ sơ khi mở');
});

test('Lô: «Lập danh sách» lặp tới xong và dừng theo lượt; Thử lại NHẬP LẠI lý do, không RequestId; kết quả chỉ mã khách', () => {
  const loop = bodyOf(batch, 'private async scanFrom\\(token: number\\)');
  assert.match(loop, /while \(!this\.closed && token === this\.scanToken && this\.scan && !this\.scan\.finished\)/);
  assert.match(loop, /if \(this\.closed \|\| token !== this\.scanToken\) return;/);
  assert.match(bodyOf(batch, 'ngOnInit\\(\\)'), /get\('createdBefore'\)!\.valueChanges[^\n]*subscribe\(\(\) => this\.resetScan\(\)\)/, 'đổi ngày ⇒ quét lại');
  assert.match(bodyOf(batch, 'selectAll\\(\\)'), /if \(!this\.scan\?\.finished \|\| this\.scanning\) return;/, 'Chọn tất cả chỉ khi quét xong');
  const retry = bodyOf(batch, 'async retry\\(\\)');
  assert.match(retry, /batchRequestId: this\.rootRequestId, reason:/);
  assert.doesNotMatch(retry, /requestId:/);
  assert.match(bodyOf(batch, 'get canRetry\\(\\)'), /reasonErrorOf\(this\.form\.get\('retryReason'\)!\.value\) === ''/);
  assert.doesNotMatch(batchHtml.split("@case ('result')")[1] ?? '', /fullName/, 'bảng kết quả không hiện họ tên');
  assert.match(batchHtml, /\[disabled\]="!scan\.finished \|\| scanning \|\| rows\.length === 0" \(click\)="selectAll\(\)"/);
});

test('Hộp: không g-dialog-footer / không <table> tay; nút không hoàn tác màu nguy hiểm; ô tìm / lý do không cho trình duyệt nhớ; số giấy tờ nguyên văn', () => {
  for (const html of [anonHtml, batchHtml, mergeHtml, copyHtml]) {
    assert.doesNotMatch(html, /<table\b|g-dialog-footer/);
    assert.match(html, /<g-dialog-header /);
  }
  assert.match(anonHtml, /color="danger"[^>]*\[disabled\]="!canConfirm" \(click\)="confirm\(\)"/);
  assert.match(batchHtml, /color="danger"[^>]*\[disabled\]="!canConfirm \|\| saving" \(click\)="confirm\(\)"/);
  assert.match(read('merge', 'customer-merge-confirm.component.html'), /color="danger"[^>]*\(click\)="confirm\(\)"/);
  assert.match(mergeHtml, /<ct-textbox plain clearable autocomplete="off"/);
  assert.match(anonHtml, /customer\.anonymize\.consequence/);
  assert.match(anonHtml, /formControlName="acknowledged"/);
  assert.doesNotMatch(copyHtml, /controlOptions\.reason|reason/, 'sao chép không có ô lý do (R-03-08-25)');
});

test('i18n: mọi khoá đợt 2 mã dùng có ở vi.json; vi / en cùng bộ khoá', () => {
  const vi = JSON.parse(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8'));
  const en = JSON.parse(readFileSync(join(DIR, 'i18n', 'en.json'), 'utf8'));
  const keys = leaves(vi);
  assert.deepEqual(keys, leaves(en));
  const files = walk(DIR).filter((f) => /(anonymize|anonymize-batch|merge|copy)[\\/].+\.(ts|html)$|customer-ops\.\w+\.ts$|customer\.component\.ts$/.test(f));
  const all = files.map((f) => code(readFileSync(f, 'utf8'))).join('\n');
  const used = [...new Set([...all.matchAll(/'(customer\.[\w.-]*\w)'/g)].map((m) => m[1]))];
  assert.ok(used.length > 60, `quét được ${used.length} khoá`);
  for (const key of used) assert.ok(keys.includes(key) || keys.some((k) => k.startsWith(`${key}.`)), `thiếu khoá ${key}`);
  for (const f of ['anonymize.reason', 'batch.createdBefore', 'batch.reason', 'batch.retryReason', 'merge.keepCustomerId', 'merge.reason']) assert.ok(keys.includes(`customer.${f}`), `nhãn ô ${f}`);
});

// ── A-129 mục 8: HÀNH VI của sendCustomerIntent (chạy thật qua loadTs, rxjs giả tối thiểu) — mất phản hồi × bấm lại dùng CÙNG mã; máy chủ đã lưu (OK / ERR-DUP / ERR-STATE) ⇒ mã mới; bị từ chối rõ ⇒ không khép ──
const rxjsStub = 'export class Observable<T> { constructor(public readonly p?: Promise<T>) {} }\nexport function firstValueFrom(source: any): Promise<any> { return Promise.resolve(source && source.p ? source.p : source); }';
const { mod: intentMod, cleanup: intentCleanup } = await loadTs(join(DIR, 'customer-ops.intent.ts'), { stubs: { rxjs: rxjsStub } });
after(intentCleanup);

test('sendCustomerIntent: mất phản hồi rồi bấm lại ⇒ CÙNG RequestId; OK / ERR-DUP / ERR-STATE ⇒ mã MỚI; ERR-BUSY ⇒ giữ mã để gửi lại', async () => {
  const send = (intent, fingerprint, ids, reply) => intentMod.sendCustomerIntent(intent, fingerprint, (id) => { ids.push(id); return reply; });
  const ok = (code = 'OK') => Promise.resolve({ status: true, data: { resultCode: code, isDuplicate: code === 'ERR-DUP' } });
  const intent = intentMod.newCustomerIntent(7, 11, 'anonymize:test-1');
  const ids = [];
  await assert.rejects(send(intent, 'a:1', ids, Promise.reject(new Error('mất phản hồi'))));
  await assert.rejects(send(intent, 'a:1', ids, Promise.reject(new Error('mất phản hồi lần hai'))));
  const dup = await send(intent, 'a:1', ids, ok('ERR-DUP'));
  assert.equal(ids[0], ids[1], 'bấm lại sau khi mất phản hồi dùng CÙNG mã');
  assert.equal(ids[1], ids[2]);
  assert.equal(dup.outcome.settled, true, 'ERR-DUP = máy chủ đã lưu ⇒ khép');
  await send(intent, 'a:1', ids, ok());
  assert.notEqual(ids[3], ids[2], 'sau khi khép thì ý định mới lấy mã mới');

  const stale = intentMod.newCustomerIntent(7, 11, 'merge:test-2');
  const sIds = [];
  await send(stale, 'm:1:2', sIds, Promise.resolve({ status: false, data: { resultCode: 'ERR-STATE' } }));
  await send(stale, 'm:1:2', sIds, ok());
  assert.notEqual(sIds[1], sIds[0], 'ERR-STATE đã lưu theo mã ⇒ mã mới');

  const busy = intentMod.newCustomerIntent(7, 11, 'anonymize:test-3');
  const bIds = [];
  const first = await send(busy, 'a:3', bIds, Promise.resolve({ status: false, message: 'bận', data: { resultCode: 'ERR-BUSY' } }));
  assert.equal(first.outcome.settled, false, 'ERR-BUSY không lưu ở máy chủ ⇒ không khép');
  await send(busy, 'a:3', bIds, ok());
  assert.equal(bIds[1], bIds[0], 'gửi lại sau ERR-BUSY dùng CÙNG mã (máy chủ chưa lưu gì)');
});
