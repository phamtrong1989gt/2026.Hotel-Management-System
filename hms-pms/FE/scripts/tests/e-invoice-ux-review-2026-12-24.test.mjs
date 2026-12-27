// =============================================================================
// e-invoice-ux-review-2026-12-24.test.mjs — canh các sửa theo danh sách review UX độc lập (dev chốt 2026-12-24) cho HAI module: Hoá đơn điện tử (e-invoice) và Tra cứu hoá đơn (e-invoice-log).
//   HÀM THUẦN: đối soát theo kết cục (D8a) · hết lượt thử (D8b) · kết quả «Ký (N)» hàng loạt (S10a) · cặp ô mốc ký (S5b) · nhãn «Đang xem nhật ký của hoá đơn …» không hiện Id (S1d).
//   NỐI DÂY (đọc mã, bỏ chú thích): hộp Lý do và bộ lọc «Hoá đơn cần xem lại» KHÔNG khoá nút theo form + lõi hiện lỗi / nhảy ô (S5) · hộp Ký: chỉ câu vướng, nút Ánh xạ mức thuế, g-error-state (S1b, S6) ·
//   hộp Điều chỉnh không hiện mã vướng (S1c) · «Ký (N)» dùng hộp kết quả lô của lõi và giữ chọn dòng lỗi (S10a) · biểu tượng lỗi mở nhật ký (D8c) · nút Ký ở màn nháp (D8d) · chi tiết Tra cứu 4 nhóm dọc,
//   không tab (S10b) · ngày / tiền có kiểu (S2) · tiêu đề hộp không hiện Id (S1d) · mọi g-simple-table `dense` + `[trackBy]` (S4) · chỗ cố định cho dải cảnh báo (S6) · chữ i18n: nhật ký chỉ tiếng Việt,
//   «Ngày lập» / «Ngày phát hành», «Ngày kiểm tra», Huỷ / Xoá (S1, S3, S11) · trợ giúp theo luồng hiện tại (S10d).
// ĐỢT SỬA SAU REVIEW ĐỘC LẬP (dev «sửa theo mặc định» 2026-12-24): R1 lỗi cặp ô mốc ký có dạng `{ signedRange: { messageKey } }` — test nạp `firstFieldMessageError` CỦA LÕI để đọc đúng như lõi · R6 «Đối soát» hết lượt thử ⇒ câu «Huỷ hoá đơn đã ký» ·
//   R7 dải cảnh báo chỉ giữ chỗ tới khi dữ liệu về (EInvoice · Declaration · hàng chip Tra cứu) · R12-E nạp lưới lỗi ⇒ bỏ `reselectIds`. Đột biến đã thử: 13 (xem báo cáo của lượt sửa).
// Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `EINVOICE_FE_DIR` và `EINVOICE_LOG_FE_DIR` (thư mục bản sao của hai module).
// Chạy: `node --test scripts/tests/e-invoice-ux-review-2026-12-24.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const EI = process.env.EINVOICE_FE_DIR || join(APP, 'features', 'main', 'e-invoice');
const LOG = process.env.EINVOICE_LOG_FE_DIR || join(APP, 'features', 'main', 'e-invoice-log');
const DECL = process.env.DECLARATION_FE_DIR || join(APP, 'features', 'main', 'declaration');
const STUBS = { '@core/utils/money.util': readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts'), 'utf8') };

const raw = (...p) => readFileSync(join(...p), 'utf8');
/** Mã không kể chú thích (chú thích có thể nhắc đúng chuỗi cần cấm). */
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(raw(...p));
const walk = (dir, out = []) => {
  for (const f of readdirSync(dir)) {
    const p = join(dir, f);
    if (statSync(p).isDirectory()) walk(p, out); else out.push(p);
  }
  return out;
};
const json = (dir, lang) => JSON.parse(raw(dir, 'i18n', `${lang}.json`));

let eu;   // e-invoice.util
let lu;   // e-invoice-log.util
let core; // field-validators.util của LÕI — cách lõi ĐỌC lỗi validator (firstFieldMessageError)
const cleanups = [];
const CORE_VALIDATORS = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'field-validators.util.ts');
before(async () => {
  const a = await loadTs(join(EI, 'e-invoice.util.ts'), { stubs: STUBS });
  eu = a.mod;
  cleanups.push(a.cleanup);
  const b = await loadTs(join(LOG, 'e-invoice-log.util.ts'));
  lu = b.mod;
  cleanups.push(b.cleanup);
  const c = await loadTs(CORE_VALIDATORS);
  core = c.mod;
  cleanups.push(c.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

// ───────────────────────────── Hàm thuần ─────────────────────────────

test('D8a — «Đối soát» báo theo KẾT CỤC: Đã phát hành / vẫn Đã ký / không rõ', () => {
  assert.equal(eu.reconcileDoneKey(2), 'e-invoice.reconciledIssued', 'đã thành Đã phát hành');
  assert.equal(eu.reconcileDoneKey(1), 'e-invoice.reconciledNotFound', 'vẫn Đã ký ⇒ nhà cung cấp chưa có hoá đơn');
  assert.equal(eu.reconcileDoneKey(null), 'e-invoice.reconciled');
  assert.equal(eu.reconcileDoneKey(undefined), 'e-invoice.reconciled');
  assert.equal(eu.reconcileDoneKey(3), 'e-invoice.reconciled', 'trạng thái khác ⇒ câu chung');
});

test('R6 — «Đối soát» xong vẫn Đã ký mà ĐÃ HẾT LƯỢT thử ⇒ câu dẫn tới «Huỷ hoá đơn», không mời bấm «Thử lại phát hành» (nút đã ẩn)', () => {
  assert.equal(eu.reconcileDoneKey(1, true), 'e-invoice.reconciledNotFoundExhausted', 'Đã ký + hết lượt');
  assert.equal(eu.reconcileDoneKey(1, false), 'e-invoice.reconciledNotFound', 'Đã ký + còn lượt: vẫn mời Thử lại');
  assert.equal(eu.reconcileDoneKey(2, true), 'e-invoice.reconciledIssued', 'đã phát hành thì cờ hết lượt không đổi gì');
  assert.equal(eu.reconcileDoneKey(null, true), 'e-invoice.reconciled', 'không rõ ⇒ câu chung');
  // Ghép đúng cách nơi gọi: cờ = retryExhaustedNote(...) khác null (cùng luật với nút Thử lại bị ẩn: signActions.retryLocked).
  const ctx = { maxIssueAttempts: 3, supportsQuery: true, hasAdapter: true, isOneStep: false };
  const keyFor = (row) => eu.reconcileDoneKey(row.status, eu.retryExhaustedNote(row, ctx) !== null);
  assert.equal(keyFor({ status: 1, issueAttemptCount: 3 }), 'e-invoice.reconciledNotFoundExhausted', 'đủ 3/3 lần');
  assert.equal(keyFor({ status: 1, issueAttemptCount: 2 }), 'e-invoice.reconciledNotFound', 'còn lượt');
  for (const row of [{ status: 1, issueAttemptCount: 3 }, { status: 1, issueAttemptCount: 2 }]) {
    const exhausted = eu.signActions(row, ctx).retryLocked;
    assert.equal(eu.reconcileDoneKey(row.status, eu.retryExhaustedNote(row, ctx) !== null) === 'e-invoice.reconciledNotFound', !exhausted, 'câu mời «Thử lại» chỉ khi nút Thử lại còn');
  }
  for (const lang of ['vi', 'en']) {
    const t = json(EI, lang)['e-invoice'];
    assert.ok(t.reconciledNotFoundExhausted, `${lang}: có câu hết lượt`);
  }
  const vi = json(EI, 'vi')['e-invoice'];
  assert.match(vi.reconciledNotFoundExhausted, /hết lượt thử lại — hãy Huỷ hoá đơn đã ký/);
  assert.doesNotMatch(vi.reconciledNotFoundExhausted, /Thử lại phát hành/, 'không mời bấm nút đã ẩn');
});

test('D8b — hết lượt thử: câu «Đã thử n/N lần…» chỉ khi Đã ký và đủ lượt; có tra cứu thì mời Đối soát', () => {
  const ctx = (over = {}) => ({ maxIssueAttempts: 3, supportsQuery: true, hasAdapter: true, isOneStep: false, ...over });
  assert.deepEqual(eu.retryExhaustedNote({ status: 1, issueAttemptCount: 3 }, ctx()), { key: 'e-invoice.retryExhausted', params: { n: 3, max: 3 } });
  assert.deepEqual(eu.retryExhaustedNote({ status: 1, issueAttemptCount: 4 }, ctx({ supportsQuery: false })), { key: 'e-invoice.retryExhaustedNoQuery', params: { n: 4, max: 3 } }, 'không tra cứu ⇒ không mời Đối soát');
  assert.equal(eu.retryExhaustedNote({ status: 1, issueAttemptCount: 2 }, ctx()), null, 'còn lượt');
  assert.equal(eu.retryExhaustedNote({ status: 0, issueAttemptCount: 3 }, ctx()), null, 'nháp');
  assert.equal(eu.retryExhaustedNote({ status: 2, issueAttemptCount: 3 }, ctx()), null, 'đã phát hành');
  assert.equal(eu.retryExhaustedNote({ status: 1, issueAttemptCount: 3 }, null), null, 'chưa biết ngữ cảnh ⇒ không đoán');
});

test('S10a — kết quả «Ký (N)»: chỉ liệt kê dòng lỗi, tên = SỐ HOÁ ĐƠN, giữ Id dòng lỗi để chọn lại', () => {
  const r = eu.buildSignBatchResult([
    { id: 11, displayNumber: 'Nháp số 11', ok: true },
    { id: 12, displayNumber: 'Nháp số 12', ok: false, message: '  Bill đã bị khoá  ' },
    { id: 13, displayNumber: 'Nháp số 13', ok: false, message: null },
  ]);
  assert.equal(r.total, 3);
  assert.equal(r.succeeded, 1);
  assert.equal(r.failed, 2);
  assert.deepEqual(r.failedIds, [12, 13]);
  assert.deepEqual(r.results.map((x) => x.name), ['Nháp số 12', 'Nháp số 13'], 'tên là số hoá đơn, không phải Id');
  assert.equal(r.results[0].error.message, 'Bill đã bị khoá', 'lý do cắt khoảng trắng');
  assert.ok(r.results.every((x) => x.success === false));
  const allOk = eu.buildSignBatchResult([{ id: 1, displayNumber: 'a', ok: true }]);
  assert.equal(allOk.failed, 0);
  assert.deepEqual(allOk.failedIds, []);
});

test('S5b — cặp ô «Ký từ lúc / Ký đến lúc»: lỗi chỉ khi Loại kiểm = Lệch nguồn và mốc đầu sau mốc cuối; hình lỗi là `{ signedRange: { messageKey } }` (R1)', () => {
  const key = { signedRange: { messageKey: 'e-invoice-log.err.signedRange' } };
  assert.deepEqual(lu.signedRangeError(1, '2026-12-24T10:00:00', '2026-12-24T09:00:00'), key);
  assert.equal(lu.signedRangeError(1, '2026-12-24T09:00:00', '2026-12-24T10:00:00'), null);
  assert.equal(lu.signedRangeError(1, '2026-12-24T09:00:00', '2026-12-24T09:00:00'), null, 'bằng nhau là hợp lệ');
  assert.equal(lu.signedRangeError(1, null, '2026-12-24T09:00:00'), null, 'thiếu một mốc ⇒ không so');
  assert.equal(lu.signedRangeError(0, '2026-12-24T10:00:00', '2026-12-24T09:00:00'), null, 'Không lọc: hai ô ẩn, không báo');
  assert.equal(lu.signedRangeError(3, '2026-12-24T10:00:00', '2026-12-24T09:00:00'), null, 'Nháp của đơn hoàn tất: hai ô ẩn');
});

test('R1 — lỗi cặp ô mốc ký ĐI QUA CÁCH LÕI ĐỌC (`firstFieldMessageError`): ô hiện đúng câu; dạng `{ messageKey }` trần thì lõi không thấy câu', () => {
  const bad = lu.signedRangeError(1, '2026-12-24T10:00:00', '2026-12-24T09:00:00');
  assert.deepEqual(core.firstFieldMessageError(bad), { messageKey: 'e-invoice-log.err.signedRange' }, 'lõi đọc ra khoá câu của cặp ô');
  assert.equal(core.isFieldMessageError(Object.values(bad)[0]), true, 'giá trị của khoá là «lỗi mang câu» hợp lệ');
  assert.equal(core.firstFieldMessageError(lu.signedRangeError(1, '2026-12-24T09:00:00', '2026-12-24T10:00:00')), null, 'hợp lệ ⇒ không câu');
  assert.equal(core.firstFieldMessageError(lu.signedRangeError(0, '2026-12-24T10:00:00', '2026-12-24T09:00:00')), null, 'Không lọc ⇒ hai ô ẩn, không câu');
  // Đối chứng: đúng hình SAI cũ (trả `{ messageKey }` trần) ⇒ lõi không đọc ra câu nào — ô đỏ mà trống chữ.
  assert.equal(core.firstFieldMessageError({ messageKey: 'e-invoice-log.err.signedRange' }), null, 'đối chứng: hình trần không được lõi đọc');
  // Câu có thật ở i18n của module (không phải khoá mồ côi) cho cả hai ngôn ngữ.
  for (const lang of ['vi', 'en']) assert.ok(json(LOG, lang)['e-invoice-log'].err?.signedRange, `${lang}: có câu e-invoice-log.err.signedRange`);
});

test('R1 — mọi validator tự viết của ba module trả lỗi LỒNG DƯỚI KHOÁ (không trả `{ messageKey }` trần ở nơi trả ValidationErrors)', () => {
  const night = read(LOG, 'night-check', 'e-invoice-log-night-check.component.ts');
  assert.match(night, /const signedRangeValidator[\s\S]*?return signedRangeError\(parent\.get\('nightCheckFilter'\)\?\.value, parent\.get\('signedFrom'\)\?\.value, parent\.get\('signedTo'\)\?\.value\);/, 'ô mốc ký trả thẳng kết quả hàm thuần (đã có khoá)');
  assert.match(read(EI, 'e-invoice.draft-form.base.ts'), /asErrors\(name: string, error: BuyerFieldError \| null\): ValidationErrors \| null \{ return error \? \{ \[name\]: error \} : null; \}/, 'lỗi người mua bọc dưới tên khoá');
  const tax = read(EI, 'tax-lookup', 'tax-lookup-source.dialog.component.ts');
  assert.match(tax, /return error \? \{ slot: error \} : null;/);
  assert.match(tax, /return error \? \{ https: error \} : null;/);
  // Quét: tệp có import ValidationErrors mà `return { messageKey` / `=> { messageKey` / `? { messageKey` (hình trần) ⇒ sai dạng lõi.
  const bare = [];
  for (const dir of [EI, LOG, DECL]) {
    for (const f of walk(dir).filter((x) => x.endsWith('.ts'))) {
      const text = read(f);
      if (!/\bValidationErrors\b/.test(text)) continue;
      if (/(?:return|=>|\?)\s*\{\s*messageKey\b/.test(text)) bare.push(f);
    }
  }
  assert.deepEqual(bare, [], 'validator trả `{ messageKey }` trần — lõi duyệt khoá lỗi nên không đọc được câu');
});

test('S1d — dòng «Đang xem nhật ký của hoá đơn …» lấy SỐ hoá đơn (đường dẫn → dòng đầu), chưa biết ⇒ «…», không bao giờ Id', () => {
  assert.equal(lu.invoiceFilterLabel('0000123', [{ invoiceDisplayNumber: 'Nháp số 9' }]), '0000123', 'số do hộp chi tiết truyền thắng');
  assert.equal(lu.invoiceFilterLabel('', [{ invoiceDisplayNumber: '  ' }, { invoiceDisplayNumber: 'Nháp số 9' }]), 'Nháp số 9', 'không có thì lấy dòng đầu có số');
  assert.equal(lu.invoiceFilterLabel(null, []), '…', 'đang nạp');
  assert.equal(lu.invoiceFilterLabel(undefined, [{ invoiceDisplayNumber: null }]), '…');
});

// ───────────────────────────── Nối dây: hộp nhập ─────────────────────────────

test('S5b — bộ lọc «Hoá đơn cần xem lại»: validator trên CẢ HAI ô, không hộp lỗi khối, «Áp dụng» không khoá, bấm khi sai ⇒ lõi hiện lỗi + nhảy ô', () => {
  const ts = read(LOG, 'night-check', 'e-invoice-log-night-check.component.ts');
  const html = read(LOG, 'night-check', 'e-invoice-log-night-check.component.html');
  assert.match(ts, /signedFrom:\s*\[v\.signedFrom,\s*\[signedRangeValidator\]\]/, 'validator trên ô «Ký từ lúc»');
  assert.match(ts, /signedTo:\s*\[v\.signedTo,\s*\[signedRangeValidator\]\]/, 'validator trên ô «Ký đến lúc»');
  assert.match(ts, /signedRangeError\(/, 'validator dùng hàm thuần chung');
  assert.match(ts, /get\('signedFrom'\)\?\.valueChanges[\s\S]*get\('signedTo'\)\?\.updateValueAndValidity/, 'ô này đổi ⇒ kiểm lại ô kia');
  assert.match(ts, /get\('signedTo'\)\?\.valueChanges[\s\S]*get\('signedFrom'\)\?\.updateValueAndValidity/, 'và ngược lại');
  assert.match(ts, /async apply\(\)[\s\S]*?this\.form\.invalid[\s\S]*?markAllAsTouched\(\)[\s\S]*?focusFirstInvalid\(/, 'Áp dụng khi sai ⇒ markAllAsTouched + focusFirstInvalid của lõi');
  assert.doesNotMatch(ts, /get rangeInvalid/, 'không còn getter «lỗi đầu»');
  assert.doesNotMatch(html, /g-note--error/, 'không hộp lỗi khối cho lỗi thuộc ô');
  assert.doesNotMatch(html, /rangeInvalid/, 'nút không khoá theo lỗi ô');
  assert.doesNotMatch(html, /\[disabled\]="[^"]*"[^>]*\(click\)="apply\(\)"/, '«Áp dụng» không có [disabled]');
});

test('S5a — hộp Lý do: nút chính khoá theo TRẠNG THÁI (gửi · quyền · chưa tick xác nhận tay), KHÔNG theo form.valid; sai ⇒ lõi đỏ ô + nhảy', () => {
  const ts = read(EI, 'reason', 'e-invoice-reason.component.ts');
  const html = read(EI, 'reason', 'e-invoice-reason.component.html');
  const blocked = /get blocked\(\)[^{]*\{([\s\S]*?)\n  \}/.exec(ts);
  assert.ok(blocked, 'có getter blocked');
  assert.doesNotMatch(blocked[1], /form\.valid|form\.invalid/, '`blocked` không đọc form.valid');
  assert.match(blocked[1], /this\.running/);
  assert.match(blocked[1], /manualConfirmed/);
  assert.match(blocked[1], /hasRole/);
  assert.match(ts, /if \(this\.blocked\) return;\s*if \(this\.form\.invalid\) \{ await this\.revealErrors\(\); return; \}/, 'submit(): khoá theo trạng thái rồi mới hiện lỗi');
  assert.match(ts, /markAllAsTouched\(\)[\s\S]*?focusFirstInvalid\(/, 'revealErrors dùng bộ của lõi');
  assert.match(html, /\[disabled\]="blocked"/, 'nút chính theo `blocked`');
  assert.doesNotMatch(html, /\[disabled\]="!canSubmit"/, 'nút chính không theo canSubmit (= form.valid)');
});

test('S1b / S6 — hộp Ký / Phát hành: chỉ CÂU vướng (không mã), nút «Mở Ánh xạ mức thuế», nạp lỗi ⇒ g-error-state có Thử lại', () => {
  const ts = read(EI, 'sign-confirm', 'e-invoice-sign-confirm.component.ts');
  const html = read(EI, 'sign-confirm', 'e-invoice-sign-confirm.component.html');
  assert.doesNotMatch(html, /\{\{\s*i\.code\s*\}\}/, 'không in mã vướng');
  assert.match(html, /i\.code === taxMapCode/, 'nút Ánh xạ mức thuế khi vướng mức thuế chưa ánh xạ');
  assert.match(html, /openTaxMap\(\)/);
  assert.match(html, /e-invoice\.openTaxMap/);
  assert.match(html, /<g-error-state[^>]*\(retry\)="load\(\)"/, 'nạp lỗi ⇒ error-state + Thử lại');
  assert.doesNotMatch(ts, /errorText = this\.translate\.instant\('e-invoice\.failed'\);\s*\n\s*this\.issues/, 'không còn câu «Thao tác không thành công» khi nạp lỗi');
  assert.match(ts, /async load\(\)/);
  assert.match(ts, /loadState = this\.detail \? 'ready' : 'failed'/);
  assert.match(ts, /einvoice-tax-rate-map/, 'mở màn Ánh xạ mức thuế');
});

test('S1c — hộp Điều chỉnh: cột «Điều kiện» và tooltip dùng CÂU (eligibilityText / thông điệp), không mã vướng', () => {
  const html = read(EI, 'adjustment', 'e-invoice-adjustment.component.html');
  const ts = read(EI, 'adjustment', 'e-invoice-adjustment.component.ts');
  assert.doesNotMatch(html, /issues\[0\]\?\.code/);
  assert.match(html, /eligibilityOf\(row\)/);
  assert.match(ts, /eligibilityOf\(b: EInvoiceBillDTO\): string \{[^}]*eligibilityText[^}]*message/, 'câu của máy chủ, thiếu thì thông điệp của vướng đầu');
  assert.doesNotMatch(ts, /\$\{i\.code\}: \$\{i\.message\}/, 'tooltip không ghép mã');
});

// ───────────────────────────── Nối dây: danh sách hoá đơn ─────────────────────────────

test('S10a — «Ký (N)»: có dòng lỗi ⇒ hộp kết quả lô của lõi (số hoá đơn + lý do) và GIỮ chọn dòng lỗi', () => {
  const ts = read(EI, 'e-invoice.component.ts');
  assert.match(ts, /buildSignBatchResult\(entries\)/);
  assert.match(ts, /result\.failed > 0[\s\S]*?this\.reselectIds = new Set\(result\.failedIds\)[\s\S]*?this\.reportBulk\(/, 'có lỗi ⇒ nhớ dòng lỗi + hộp kết quả lô');
  assert.match(ts, /bulkItemName\(item[^)]*\)[^{]*\{ return item\?\.displayNumber/, 'tên dòng trong hộp = số hoá đơn');
  assert.match(ts, /override afterLoadData\(\)[\s\S]*?this\.reselectIds\.has\(r\.id\)[\s\S]*?this\.selection\.select\(r\)/, 'nạp lại xong thì chọn lại dòng lỗi');
  assert.doesNotMatch(ts, /e-invoice\.signResult/, 'không còn toast gộp một lý do đầu tiên');
});

test('D8a — «Đối soát» (danh sách + màn chi tiết) báo theo kết cục sau khi đọc lại trạng thái', () => {
  const ts = read(EI, 'e-invoice.component.ts');
  const base = read(EI, 'e-invoice.list-base.ts');
  const form = read(EI, 'form', 'e-invoice-form.component.ts');
  assert.match(ts, /\(data\) => this\.reconcileOutcomeKey\(row, data\)/, 'danh sách: doneKey là hàm (nhận cả dòng để biết hết lượt)');
  assert.match(ts, /return reconcileDoneKey\(status, retryExhaustedNote\(row, this\.ctx\) !== null\);/, 'R6: danh sách truyền cờ hết lượt thử');
  assert.match(ts, /this\.service\.detail\(row\.id\)/, 'thiếu trạng thái ở kết quả lệnh ⇒ đọc lại chi tiết');
  assert.match(base, /typeof doneKey === 'string' \? doneKey : await doneKey\(sent\.data\)/, 'runCommand chấp nhận hàm');
  assert.match(form, /await this\.load\(\);[\s\S]*?reconcileDoneKey\(sent\.data\?\.status \?\? this\.detail\?\.status, this\.retryExhaustedText !== null\)/, 'màn chi tiết: nạp lại rồi mới báo theo trạng thái + hết lượt thử (R6)');
  const vi = json(EI, 'vi')['e-invoice'];
  assert.equal(vi.reconciledIssued, 'Đã đối soát: hoá đơn đã phát hành');
  assert.equal(vi.reconciledNotFound, 'Nhà cung cấp chưa có hoá đơn này — bấm Thử lại phát hành');
});

test('D8b — hết lượt thử: dòng danh sách có biểu tượng + tooltip, màn chi tiết có g-note đầu màn (ctx.maxIssueAttempts)', () => {
  const html = read(EI, 'e-invoice.component.html');
  const form = read(EI, 'form', 'e-invoice-form.component.ts');
  const formHtml = read(EI, 'form', 'e-invoice-form.component.html');
  assert.match(html, /retryExhaustedText\(element\); as locked[\s\S]*?\[matTooltip\]="locked"/);
  assert.match(formHtml, /retryExhaustedText; as exhausted[\s\S]*?g-note--warn[\s\S]*?\{\{ exhausted \}\}/);
  assert.match(form, /retryExhaustedNote\(this\.row\(d\), this\.data\.dto\.context \?\? null\)/);
  const vi = json(EI, 'vi')['e-invoice'];
  assert.match(vi.retryExhausted, /Đã thử \{\{n\}\}\/\{\{max\}\} lần, không thử lại nữa — hãy Đối soát hoặc Huỷ/);
});

test('D8c — biểu tượng lỗi đỏ là NÚT mở nhật ký nhà cung cấp của hoá đơn khi có quyền LogIndex của EInvoiceLog', () => {
  const html = read(EI, 'e-invoice.component.html');
  const ts = read(EI, 'e-invoice.component.ts');
  assert.match(html, /@if \(canOpenLogs\)[\s\S]*?<button type="button" class="eils__flagbtn"[^>]*\(click\)="openLogs\(element, \$event\)"/);
  assert.match(html, /@else \{\s*<mat-icon class="eils__flag g-text--error"/, 'không có quyền ⇒ chỉ biểu tượng như cũ');
  assert.match(ts, /roleKeyOf\(this\.roleContext, 'EInvoiceLog', 'LogIndex'\)/);
  assert.match(ts, /navigate\(\['\/manage', this\.roleContext\.currentRoleCodePath, 'e-invoice-log', 'logs'\], \{ queryParams: \{ eInvoiceId: row\.id, invoiceNo: row\.displayNumber \} \}\)/);
  assert.match(ts, /event\?\.stopPropagation\(\)/, 'bấm biểu tượng không mở hộp chi tiết của dòng');
});

test('D8d — màn nháp ĐÃ LƯU có nút «Ký» (hoặc «Ký và phát hành» khi bộ chuyển đổi một bước) ở đầu màn, quyền như danh sách', () => {
  const ts = read(EI, 'form', 'e-invoice-form.component.ts');
  assert.match(ts, /const draftSign = signActions\(this\.row\(d\), this\.data\.dto\.context \?\? null\)/);
  assert.match(ts, /draftSign\.sign && this\.hasRole\(roles\['Sign'\]\)[\s\S]*?draftSign\.signIssue && this\.hasRole\(roles\['Sign'\]\) && this\.hasRole\(roles\['Issue'\]\)/);
  assert.match(ts, /draftSign\.signIssue \? 'signIssue' : 'sign'/);
  assert.match(ts, /signSaved\(mode: 'sign' \| 'signIssue'\)[\s\S]*?this\.form\.dirty[\s\S]*?e-invoice\.signSavedOnly[\s\S]*?this\.openSign\(mode\)/, 'có thay đổi chưa lưu ⇒ báo lưu trước; không thì mở hộp openSign có sẵn');
});

// ───────────────────────────── Nối dây: Tra cứu + chi tiết ─────────────────────────────

test('S10b — chi tiết hoá đơn ở Tra cứu: bốn nhóm xếp dọc (tiêu đề + bảng), KHÔNG tab', () => {
  const html = read(LOG, 'detail', 'e-invoice-log-detail.component.html');
  const ts = read(LOG, 'detail', 'e-invoice-log-detail.component.ts');
  assert.doesNotMatch(html, /g-tabs|gTab/, 'không tab');
  assert.doesNotMatch(ts, /GTabsComponent|GTabDirective|tabIndex/, 'không còn mã tab');
  for (const k of ['general', 'lines', 'bills', 'timeline']) assert.match(html, new RegExp(`e-invoice-log\\.detailGroups\\.${k}`), `nhóm ${k}`);
  assert.equal((html.match(/<h3 class="g-h6/g) ?? []).length, 4, 'mỗi nhóm một tiêu đề');
  assert.ok(json(LOG, 'vi')['e-invoice-log'].detailGroups?.timeline, 'khoá i18n nhóm');
  assert.equal(json(LOG, 'vi')['e-invoice-log'].detailTabs, undefined, 'khoá tab đã bỏ');
});

test('S2 / S1d — ngày có type date, tiền ô `price` (không tô đỏ — A-237), tiêu đề hộp không hiện Id (cả hai hộp chi tiết)', () => {
  const logTs = read(LOG, 'detail', 'e-invoice-log-detail.component.ts');
  const eiTs = read(EI, 'detail', 'e-invoice-detail.component.ts');
  for (const [name, ts] of [['tra cứu', logTs], ['hoá đơn', eiTs]]) {
    assert.match(ts, /\{ type: 'date' \}/, `${name}: ngày kiểu date`);
    assert.match(ts, /\{ cell: \{ type: 'price' \} \}/, `${name}: tiền ô price`);
    assert.match(ts, /dated\('e-invoice\.legalInvoiceDate'/);
    assert.match(ts, /money\('e-invoice\.totalAmount'/);
    assert.doesNotMatch(ts, /\?\?\s*this\.data\.dto\.id/, `${name}: tiêu đề không rơi về Id`);
    const titleBody = /get titleText\(\): string \{[\s\S]*?\n  \}/.exec(ts)?.[0] ?? '';
    assert.ok(titleBody, `${name}: có getter titleText`);
    assert.doesNotMatch(titleBody, /\.id\b/, `${name}: titleText không đụng tới Id (nạp ⇒ «Hoá đơn …», lỗi ⇒ «Hoá đơn»)`);
  }
  assert.match(logTs, /dated\('e-invoice\.invoiceDate'/);
  assert.match(eiTs, /dated\('e-invoice\.invoiceDate'/);
  assert.match(logTs, /detailDialog\.loading/);
  assert.match(eiTs, /detailDialog\.loading/);
});

test('S1d — «Đang xem nhật ký…» hiện số hoá đơn: hộp chi tiết truyền `invoiceNo`, tab Nhật ký đọc rồi bỏ khỏi bộ lọc', () => {
  const base = read(LOG, 'e-invoice-log.list-base.ts');
  const logs = read(LOG, 'logs', 'e-invoice-log-logs.component.ts');
  const html = read(LOG, 'logs', 'e-invoice-log-logs.component.html');
  const detail = read(LOG, 'detail', 'e-invoice-log-detail.component.ts');
  assert.match(detail, /close\(\{ logsOf: this\.data\.dto\.id, invoiceNo: /);
  assert.match(base, /eInvoiceId: result\.logsOf, \.\.\.\(result\.invoiceNo \? \{ invoiceNo: result\.invoiceNo \} : \{\}\)/);
  assert.match(logs, /delete p\['invoiceNo'\]/, 'không gửi invoiceNo lên LogSearchPaged');
  assert.match(logs, /invoiceFilterLabel\(this\.invoiceNoHint, this\.listData\)/);
  assert.match(html, /translate: \{ no: invoiceFilterNo \}/);
  assert.doesNotMatch(html, /\{ id: invoiceFilter \}/, 'không còn truyền Id');
  assert.match(json(LOG, 'vi')['e-invoice-log'].logs.ofInvoice, /hoá đơn \{\{no\}\}$/);
});

// ───────────────────────────── Bảng · chỗ cố định · chữ ─────────────────────────────

test('S4 — mọi g-simple-table của ba module trong hộp / màn: `dense` và `[trackBy]` (đọc cả thẻ nhiều dòng)', () => {
  const bad = [];
  for (const dir of [EI, LOG, DECL]) {
    for (const f of walk(dir).filter((x) => x.endsWith('.html'))) {
      const text = code(readFileSync(f, 'utf8'));
      for (const m of text.matchAll(/<g-simple-table\b[\s\S]*?>/g)) {
        const tag = m[0];
        if (!/\bdense\b/.test(tag)) bad.push(`${f}: thiếu dense`);
        if (!/\[trackBy\]/.test(tag)) bad.push(`${f}: thiếu [trackBy]`);
      }
    }
  }
  assert.deepEqual(bad, []);
});

test('S6 / R7 — dải chèn muộn sau API: GIỮ CHỖ chỉ tới khi dữ liệu về, về rồi không có cảnh báo thì thu lại (danh sách hoá đơn · khai báo · hàng chip Tra cứu)', () => {
  const ei = raw(EI, 'e-invoice.component.html');
  const eiScss = raw(EI, 'e-invoice.component.scss');
  const lg = raw(LOG, 'e-invoice-log.component.html');
  // Danh sách hoá đơn: chưa nạp ⇒ chỗ giữ (`--hold`); nạp xong ⇒ dải chỉ vẽ khi CÓ cảnh báo, không còn khung rỗng thường trực.
  assert.match(ei, /@if \(!ctxLoaded\) \{\s*<div class="eils__warn eils__warn--hold" aria-hidden="true"><\/div>\s*\} @else if \(ctx\?\.warnings\?\.length\) \{\s*<div class="eils__warn">\s*@for \(w of ctx\?\.warnings/, 'giữ chỗ khi chưa nạp; dải chỉ có khi có cảnh báo');
  assert.match(eiScss, /\.eils__warn--hold \{ min-block-size:/, 'chỉ chỗ giữ mới có chiều cao tối thiểu');
  assert.doesNotMatch(eiScss, /\.eils__warn \{[^}]*min-block-size/, 'dải thật KHÔNG giữ chỗ thường trực');
  const base = read(EI, 'e-invoice.list-base.ts');
  assert.match(base, /ctxLoaded = false;/);
  assert.match(base, /catch \{\s*this\.ctx = null;\s*\}\s*this\.ctxLoaded = true;/, 'có kết quả (kể cả lỗi) ⇒ hết giữ chỗ');
  // Khai báo: thẻ đếm chưa về ⇒ chỗ giữ; về (kể cả lỗi) hoặc không có quyền xem lưới ⇒ thu lại.
  const dc = raw(DECL, 'declaration.component.html');
  const dcScss = raw(DECL, 'declaration.component.scss');
  assert.match(dc, /@if \(roomsWithoutRecord > 0\) \{\s*<div class="dcs__warn">\s*<app-dcs-notice[\s\S]*?\} @else if \(holdWarnSlot\) \{\s*<div class="dcs__warn dcs__warn--hold" aria-hidden="true"><\/div>/);
  assert.match(dcScss, /\.dcs__warn--hold \{ min-block-size:/);
  assert.doesNotMatch(dcScss, /\.dcs__warn \{[^}]*min-block-size/, 'dòng thật KHÔNG giữ chỗ thường trực');
  const dts = read(DECL, 'declaration.component.ts');
  assert.match(dts, /get holdWarnSlot\(\): boolean \{ return !this\.countsSettled && this\.hasRole\(this\.roleKey\['Index'\]\); \}/);
  assert.match(dts, /this\.countsError = !ok;\s*this\.countsSettled = true;/, 'thẻ đếm về (kể cả báo lỗi) ⇒ hết giữ chỗ');
  assert.match(dts, /error: \(\) => \{ this\.countsError = true; this\.countsSettled = true;/, 'lỗi mạng ⇒ hết giữ chỗ');
  assert.match(dts, /this\.counts = null;\s*this\.countsSettled = false;/, 'đổi khách sạn ⇒ thẻ đếm cũ bỏ, giữ chỗ lại tới khi thẻ mới về');
  // Hàng chip Tra cứu: thẻ «Quá thời hạn lưu» đã giữ chỗ vô hình tới khi ngữ cảnh về.
  assert.match(lg, /@else if \(!ctxLoaded\)[\s\S]*?class="is-invisible"/, 'thẻ «Quá thời hạn lưu» giữ chỗ vô hình tới khi ngữ cảnh về');
  assert.match(read(LOG, 'e-invoice-log.component.ts'), /this\.ctxLoaded = true/);
});

test('R12-E — «Ký (N)»: nạp lưới LỖI ⇒ bỏ danh sách chọn-lại dòng lỗi (lõi chỉ gọi afterLoadData khi nạp thành công)', () => {
  const ts = read(EI, 'e-invoice.component.ts');
  assert.match(ts, /override searchPageApi\(\): Observable<any> \{\s*return this\.service\.searchPaged\([^;]*\)\.pipe\(tap\(\{ error: \(\) => this\.reselectIds\.clear\(\) \}\)\);/, 'nạp lỗi ⇒ reselectIds.clear()');
  assert.match(ts, /import \{ firstValueFrom, Observable, tap \} from 'rxjs';/);
  assert.match(ts, /override afterLoadData\(\)[\s\S]*?this\.reselectIds\.clear\(\);/, 'nạp thành công vẫn xoá sau khi chọn lại');
});

test('S1 / S3 / S11 — chữ: nhật ký chỉ tiếng Việt, hai nhãn ngày thống nhất, bộ lọc dễ hiểu, Huỷ / Xoá', () => {
  const log = json(LOG, 'vi')['e-invoice-log'];
  const ei = json(EI, 'vi')['e-invoice'];
  for (const [k, v] of Object.entries(log.providerActions)) assert.doesNotMatch(v, /[A-Za-z]{4,}\s·/, `hành động ${k} không còn tên tiếng Anh`);
  assert.equal(log.providerActions['0'], 'Tạo nháp');
  assert.equal(log.providerActions['8'], 'Xem hoá đơn');
  assert.equal(log.nightCheckDate, 'Ngày kiểm tra');
  assert.doesNotMatch(`${log.signedFrom}${log.signedTo}`, /Mốc/);
  assert.equal(log.invoiceDate, 'Ngày lập');
  assert.equal(log.legalInvoiceDate, 'Ngày phát hành');
  assert.equal(ei.invoiceDate, 'Ngày lập');
  assert.equal(ei.legalInvoiceDate, 'Ngày phát hành');
  assert.equal(ei.unified.invoiceDate, 'Ngày lập');
  assert.equal(ei.unified.legalDate, 'Ngày phát hành');
  for (const dir of [EI, LOG, DECL]) assert.doesNotMatch(raw(dir, 'i18n', 'vi.json'), /[Hh]ủy|[Xx]óa/, `${dir}: còn chính tả cũ`);
  assert.equal(log.clearFilter, 'Xoá bộ lọc');
});

test('S10d — trợ giúp «?» của Hoá đơn điện tử theo luồng hiện tại (Thêm hoá đơn → chọn bill → Ký / Phát hành → Đối soát / Điều chỉnh / Huỷ), không còn tên tab cũ', () => {
  const help = json(EI, 'vi')['e-invoice'].helpBody;
  for (const w of ['Thêm hoá đơn', 'chọn bill', 'Ký', 'Phát hành', 'Đối soát', 'Điều chỉnh', 'Huỷ']) assert.ok(help.includes(w), `thiếu «${w}»`);
  assert.doesNotMatch(help, /tab Lập hoá đơn|Bill chưa lập hoá đơn/);
});

test('i18n — vi và en cùng bộ khoá ở hai module (không khoá mồ côi một phía)', () => {
  const flat = (o, p = '', out = []) => { for (const [k, v] of Object.entries(o)) (v && typeof v === 'object') ? flat(v, `${p}${k}.`, out) : out.push(`${p}${k}`); return out; };
  for (const dir of [EI, LOG, DECL]) {
    const vi = new Set(flat(json(dir, 'vi')));
    const en = new Set(flat(json(dir, 'en')));
    assert.deepEqual([...vi].filter((k) => !en.has(k)), [], `${dir}: thiếu ở en`);
    assert.deepEqual([...en].filter((k) => !vi.has(k)), [], `${dir}: thiếu ở vi`);
  }
});

test('Cấu trúc — các tệp được test canh vẫn tồn tại', () => {
  for (const p of [join(EI, 'e-invoice.util.ts'), join(LOG, 'e-invoice-log.util.ts'), join(LOG, 'night-check', 'e-invoice-log-night-check.component.ts')]) assert.ok(existsSync(p), p);
});
