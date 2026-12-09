// =============================================================================
// reservation-cancel-117.test.mjs — đợt #117 Reservation (dev CHỐT 2026-12-06 «chốt theo đề xuất»; review lần 7 W1 / W2): hộp Huỷ phòng về THUẦN LÕI.
//   Trước: cờ `feeTried` (VALIDATE-OK) bật validator «bắt buộc» của ô Phí / Trang sau khi bấm «Ghi phí huỷ»; cờ không bao giờ reset ⇒ bấm «Huỷ» với lý do sai chạm cả ô Phí và con trỏ nhảy ô Phí
//   (đứng trước Lý do theo DOM). Sau: validator Phí / Trang CHỈ kiểm ĐỊNH DẠNG (trống = không lỗi); nút PHỤ «Ghi phí huỷ» KHOÁ tới khi Phí + Trang đủ và hợp lệ (cancelFeePostable); nút chính
//   «Huỷ» khi form sai ⇒ markAllAsTouched + focusFirstInvalid của lõi như mọi hộp.
//   HÀNH VI THẬT (không regex) qua hàm thuần của util + `findFirstInvalidControl` CỦA LÕI trên form giả cùng validator; phần nối dây của hộp (component / html) soát mã nguồn.
//   Đột biến trên BẢN SAO: `RESERVATION_FE_DIR` — (1) validator Phí trả lỗi khi trống (đưa lại «bắt buộc theo cờ») ⇒ đỏ; (2) chèn lại `private feeTried = false;` vào hộp ⇒ đỏ.
//   Rà lần 8 (2026-12-06): W1 — phí gợi ý của máy chủ (-số dư decimal) điền vào ô Phí kể cả khi khối Phí ẨN ⇒ cancelFeeValidator báo lỗi ⇒ form.invalid ⇒ nút «Huỷ» không làm gì, không ô đỏ nào thấy ⇒ phòng KHÔNG huỷ được;
//   sửa = `cancelPrefill` (chỉ điền khi khối Phí hiện VÀ gợi ý hợp lệ). W2 — câu lỗi Phí theo R-06-08-13 «từ 1 đến {{max}}», trần lấy từ RESERVATION_FEE_MAX. Test 6 / 7 / 8 phủ hai việc này (đột biến trên bản sao).
//   Chạy: `node --test scripts/tests/reservation-cancel-117.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const CORE_FOCUS = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'dialogs', 'dialog-save-flow', 'focus-first-invalid.ts');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const body = (src, start, end) => src.slice(src.indexOf(start), src.indexOf(end, src.indexOf(start) + start.length));

const FEE_MAX = 9_999_999_999_999;
const MAX_TEXT = '9,999,999,999,999';   // R-06-08-13 — dạng nhóm phẩy, cùng chữ với thông điệp máy chủ
const AMOUNT_ERR = { feeAmount: { messageKey: 'reservation.cancelRoom.feeErr.amount', params: { max: MAX_TEXT } } };
const PAGE_ERR = { page: { messageKey: 'reservation.cancelRoom.feeErr.page' } };

let u;
let focus;
const cleanups = [];
before(async () => {
  const util = await loadTs(join(DIR, 'reservation.edit.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
  const core = await loadTs(CORE_FOCUS);
  focus = core.mod;
  cleanups.push(core.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

/** Form giả cùng hình dạng FormGroup (controls theo thứ tự khai báo / DOM, `invalid` = có lỗi) — đủ cho `findFirstInvalidControl` của lõi. */
function fakeForm(defs) {
  const controls = {};
  for (const [name, [value, validators]] of Object.entries(defs)) {
    controls[name] = {
      value,
      get errors() {
        const merged = {};
        for (const v of validators) Object.assign(merged, v(this) ?? {});
        return Object.keys(merged).length ? merged : null;
      },
      get invalid() { return this.errors !== null; },
    };
  }
  return { controls, get invalid() { return Object.values(controls).some((c) => c.invalid); } };
}
const required = (c) => (c.value === null || c.value === undefined || String(c.value).trim() === '' ? { required: true } : null);
const invalidNames = (form) => Object.entries(form.controls).filter(([, c]) => c.invalid).map(([n]) => n);

test('1: validator ô Phí CHỈ kiểm ĐỊNH DẠNG — trống KHÔNG lỗi (nút chính «Huỷ» không cần phí); số nguyên đồng dương ≤ trần mới hợp lệ; âm / 0 / lẻ / quá trần / chuỗi ⇒ lỗi định dạng', () => {
  for (const blank of [null, undefined, '']) assert.equal(u.cancelFeeValidator({ value: blank }), null, `trống ${JSON.stringify(blank)} không lỗi`);
  for (const ok of [1, 2_000_000, FEE_MAX]) assert.equal(u.cancelFeeValidator({ value: ok }), null, `${ok} hợp lệ`);
  for (const bad of [-5, 0, 1.5, FEE_MAX + 1, 'abc']) assert.deepEqual(u.cancelFeeValidator({ value: bad }), AMOUNT_ERR, `${bad} sai định dạng`);
});

test('2: validator ô Trang CHỈ kiểm định dạng — trống không lỗi; số nguyên ≥ 1 hợp lệ; 0 / âm / lẻ / chuỗi ⇒ lỗi', () => {
  for (const blank of [null, undefined, '']) assert.equal(u.cancelPageValidator({ value: blank }), null);
  for (const ok of [1, 2, 12]) assert.equal(u.cancelPageValidator({ value: ok }), null);
  for (const bad of [0, -1, 1.5, 'x']) assert.deepEqual(u.cancelPageValidator({ value: bad }), PAGE_ERR, `${bad}`);
});

test('3: nút PHỤ «Ghi phí huỷ» — phí trống ⇒ KHOÁ; phí + trang hợp lệ ⇒ MỞ; phí âm / 0 / quá trần / lẻ ⇒ khoá; trang trống / sai ⇒ khoá; chuỗi bị ô tiền từ chối ⇒ khoá', () => {
  assert.equal(u.cancelFeePostable(null, null, 1), false, 'phí trống');
  assert.equal(u.cancelFeePostable('', null, 1), false, 'phí chuỗi rỗng');
  assert.equal(u.cancelFeePostable(2_000_000, null, 1), true, 'hộp đã có phí điền sẵn (BK-2026-00004 phòng 103: 2.000.000) ⇒ mở');
  assert.equal(u.cancelFeePostable(1, null, 3), true);
  assert.equal(u.cancelFeePostable(FEE_MAX, null, 1), true, 'đúng trần');
  assert.equal(u.cancelFeePostable(FEE_MAX + 1, null, 1), false, 'quá trần');
  for (const bad of [-5, 0, 1.5]) assert.equal(u.cancelFeePostable(bad, null, 1), false, `phí ${bad}`);
  assert.equal(u.cancelFeePostable(2_000_000, null, null), false, 'trang trống');
  assert.equal(u.cancelFeePostable(2_000_000, null, ''), false, 'trang chuỗi rỗng');
  for (const bad of [0, -1, 1.5]) assert.equal(u.cancelFeePostable(2_000_000, null, bad), false, `trang ${bad}`);
  assert.equal(u.cancelFeePostable(null, { moneyInput: true }, 1), false, 'chuỗi bị ô tiền từ chối (mô hình null + moneyInput) không phải ô trống nhưng cũng không hợp lệ (lessons #18)');
  assert.equal(u.cancelFeePostable(5000, { moneyInput: true }, 1), false, 'còn lỗi moneyInput ⇒ khoá');
});

test('4: bấm nút CHÍNH khi Lý do sai (phí trống / hợp lệ) ⇒ chỉ ô Lý do lỗi và là ô lỗi ĐẦU của lõi — KHÔNG chạm ô Phí / Trang (không còn cờ nhớ «đã bấm Ghi phí»)', () => {
  const build = (fee, page = 1) => fakeForm({
    feeAmount: [fee, [u.cancelFeeValidator]],
    folioReservationRoomId: [0, []],
    page: [page, [u.cancelPageValidator]],
    reason: ['', [required]],
  });
  for (const fee of [null, '', 2_000_000]) {
    const form = build(fee);
    assert.deepEqual(invalidNames(form), ['reason'], `phí ${JSON.stringify(fee)}: chỉ Lý do lỗi`);
    assert.equal(focus.findFirstInvalidControl(form)?.path, 'reason', `phí ${JSON.stringify(fee)}: con trỏ ở Lý do`);
  }
  // phí GÕ SAI định dạng mà chưa bấm nút phụ: nút chính như mọi hộp — lõi hiện mọi ô sai, con trỏ ô sai ĐẦU theo thứ tự ô (Phí đứng trước Lý do)
  const wrong = build(-5);
  assert.deepEqual(invalidNames(wrong), ['feeAmount', 'reason']);
  assert.equal(focus.findFirstInvalidControl(wrong)?.path, 'feeAmount');
  // sửa lại phí ⇒ chỉ còn Lý do
  assert.deepEqual(invalidNames(build(2_000_000)), ['reason']);
});

test('5: nối dây hộp Huỷ — không còn cờ feeTried / feeFieldIssue / VALIDATE-OK; validator ô = hàm thuần util; nút phụ khoá theo feePostable; nút chính form.invalid ⇒ revealFieldErrors() không tham số', () => {
  const rawTs = raw(DIR, 'cancel', 'reservation-cancel-form.component.ts');
  const ts = code(rawTs);
  const html = code(raw(DIR, 'cancel', 'reservation-cancel-form.component.html'));
  assert.doesNotMatch(ts, /\bfeeTried\b|\bfeeFieldIssue\b/, 'bỏ cờ + validator có điều kiện (W1)');
  assert.doesNotMatch(rawTs, /VALIDATE-OK/, 'bỏ dòng ngoại lệ tương ứng');
  assert.match(ts, /feeAmount: \[null, cancelFeeValidator\]/);
  assert.match(ts, /page: \[1, cancelPageValidator\]/);
  assert.match(ts, /get feePostable\(\): boolean \{[\s\S]*?return cancelFeePostable\(fee\.value, fee\.errors, this\.form\.get\('page'\)!\.value\);/);
  assert.match(html, /<g-button type="outlined" icon="add_card" \[disabled\]="hotelChanged \|\| busy \|\| !!feePosted \|\| !feePostable" \(click\)="postFee\(\)">/, 'nút PHỤ khoá tới khi đủ');
  const post = body(ts, 'async postFee(): Promise<void> {', 'async confirm(): Promise<void> {');
  assert.doesNotMatch(post, /revealFieldErrors|markAsTouched|markAllAsTouched|focusFirstInvalid/, 'nút phụ khoá nên không có đường «lỗi khi bấm»');
  assert.match(post, /!this\.feePostable\) return;/, 'lưới an toàn: không gửi khi chưa đủ');
  const confirm = body(ts, 'async confirm(): Promise<void> {', 'async tryClose(): Promise<void> {');
  assert.match(confirm, /if \(this\.form\.invalid\) \{ await this\.revealFieldErrors\(\); return; \}/, 'nút chính: lõi hiện mọi ô sai + nhảy ô sai đầu');
  assert.doesNotMatch(confirm, /revealFieldErrors\(\[/, 'không còn chạm riêng một nhóm ô');
});

test('6 (W2): câu lỗi ô Phí theo R-06-08-13 — «từ 1 đến {{max}}», trần lấy từ hằng RESERVATION_FEE_MAX (không gõ cứng); vi + en đều nhận {{max}}; nội suy vi = đúng câu của máy chủ', () => {
  assert.equal(u.CANCEL_FEE_MAX_TEXT, MAX_TEXT, 'trần dạng nhóm phẩy = đúng 9,999,999,999,999 (từ hằng của mã)');
  const interpolate = (text, params) => text.replace(/\{\{(\w+)\}\}/g, (_, k) => String(params[k]));
  const error = u.cancelFeeValidator({ value: -1 }).feeAmount;
  assert.equal(error.messageKey, 'reservation.cancelRoom.feeErr.amount');
  for (const lang of ['vi', 'en']) {
    const text = JSON.parse(raw(DIR, 'i18n', lang + '.json')).reservation.cancelRoom.feeErr.amount;
    assert.match(text, /\{\{max\}\}/, lang + ': câu phải nhận {{max}} (trần không gõ cứng trong json)');
    assert.doesNotMatch(text, /9[.,]999/, lang + ': không gõ cứng số trần');
  }
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json')).reservation.cancelRoom.feeErr.amount;
  assert.equal(interpolate(vi, error.params), 'Phí huỷ phải là số nguyên đồng từ 1 đến 9,999,999,999,999', 'cùng chữ R-06-08-13 / FolioService.CancelFee MsgFeeAmountInvalid');
});

test('7 (W1): điền sẵn Phí — CHỈ khi khối Phí HIỆN và gợi ý là số nguyên đồng dương ≤ trần; khối ẩn / gợi ý lẻ / quá trần / không hợp lệ ⇒ ô trống; trang = số nguyên ≥ 1 của máy chủ, ngược lại 1', () => {
  const NONE = null;
  // [khối Phí hiện, gợi ý của máy chủ, kỳ vọng]
  const cases = [
    [true, 2_000_000, 2_000_000],
    [true, 1, 1],
    [true, FEE_MAX, FEE_MAX],
    [true, 150000.5, NONE],       // lẻ (BE trả -số dư decimal)
    [true, 0.01, NONE],
    [true, FEE_MAX + 1, NONE],    // vượt trần
    [true, 0, NONE],
    [true, -5, NONE],
    [true, Number.NaN, NONE],
    [true, '2000000', NONE],      // không phải số
    [true, null, NONE],
    [true, undefined, NONE],
    [false, 2_000_000, NONE],     // khối ẩn ⇒ KHÔNG điền dù gợi ý hợp lệ
    [false, 150000.5, NONE],
    [false, FEE_MAX + 1, NONE],
  ];
  for (const [visible, suggested, expected] of cases) {
    assert.equal(u.cancelPrefill(visible, suggested, 1).feeAmount, expected, `hiện=${visible} gợi ý=${String(suggested)}`);
  }
  for (const [raw, expected] of [[1, 1], [3, 3], [12, 12], [0, 1], [-2, 1], [1.5, 1], [null, 1], [undefined, 1], ['2', 1], [Number.NaN, 1]]) {
    assert.equal(u.cancelPrefill(true, null, raw).page, expected, `trang máy chủ ${String(raw)}`);
  }
});

test('8 (W1): HÀNH VI — nút chính «Huỷ» vẫn huỷ được khi gợi ý phí lẻ / khối Phí ẩn / gợi ý quá trần: form chỉ còn sai ở Lý do (nếu có), không ô Phí / Trang nào đỏ', () => {
  const build = (visible, suggested, defaultPage, reason) => {
    const fill = u.cancelPrefill(visible, suggested, defaultPage);   // đúng giá trị mà hộp patchValue ở lần đọc đầu
    return fakeForm({
      feeAmount: [fill.feeAmount, [u.cancelFeeValidator]],
      folioReservationRoomId: [0, []],
      page: [fill.page, [u.cancelPageValidator]],
      reason: [reason, [required]],
    });
  };
  const scenarios = [
    ['khối Phí ẨN + gợi ý lẻ (BE -số dư decimal)', false, 150000.5, 1],
    ['khối Phí ẨN + gợi ý hợp lệ', false, 2_000_000, 1],
    ['khối Phí HIỆN + gợi ý lẻ', true, 99.99, 1],
    ['khối Phí HIỆN + gợi ý quá trần', true, FEE_MAX * 10, 1],
    ['khối Phí ẨN + trang máy chủ lạ', false, 150000.5, 0],
    ['khối Phí HIỆN + gợi ý hợp lệ', true, 2_000_000, 3],
  ];
  for (const [name, visible, suggested, page] of scenarios) {
    assert.deepEqual(invalidNames(build(visible, suggested, page, 'Khách đổi kế hoạch')), [], `${name}: lý do đủ ⇒ form hợp lệ ⇒ nút «Huỷ» huỷ được`);
    const noReason = build(visible, suggested, page, '');
    assert.deepEqual(invalidNames(noReason), ['reason'], `${name}: thiếu lý do ⇒ chỉ Lý do đỏ`);
    assert.equal(focus.findFirstInvalidControl(noReason)?.path, 'reason', `${name}: con trỏ ở Lý do, không ở ô Phí ẩn`);
  }
  // đối chứng: CHÍNH giá trị lẻ nếu bị patch thẳng (cách cũ) làm form sai ở ô Phí ẩn — đây là lỗi đã sửa
  const old = fakeForm({ feeAmount: [150000.5, [u.cancelFeeValidator]], page: [1, [u.cancelPageValidator]], reason: ['x', [required]] });
  assert.deepEqual(invalidNames(old), ['feeAmount'], 'cách cũ: gợi ý lẻ patch thẳng ⇒ form.invalid vì ô Phí');
});

test('9 (W1): nối dây — hộp điền sẵn qua cancelPrefill(this.feeVisible, …); không còn patch thẳng p.suggestedFee / p.defaultPage', () => {
  const ts = code(raw(DIR, 'cancel', 'reservation-cancel-form.component.ts'));
  assert.match(ts, /cancelPrefill\(this\.feeVisible, p\.suggestedFee, p\.defaultPage\)/, 'phí + trang điền qua hàm thuần, theo khối Phí hiện');
  assert.doesNotMatch(ts, /feeAmount:\s*p\.suggestedFee|page:\s*p\.defaultPage/, 'không patch thẳng giá trị máy chủ vào ô');
  assert.match(ts, /if \(first\) this\.form\.patchValue\(/, 'chỉ điền ở lần đọc đầu');
});
