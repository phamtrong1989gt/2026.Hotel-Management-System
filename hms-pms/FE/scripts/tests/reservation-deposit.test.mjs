// =============================================================================
// reservation-deposit.test.mjs — canh HÀNH VI + NỐI DÂY của hàng «Đặt cọc» ở hộp Tạo đơn (F-06-02 R-06-02-36…39, dev chốt 2026-12-03; ui-design 9.1 dòng 30):
//   (1) chọn sẵn phương thức (HSB DEPOSIT còn trong danh sách → một mục → trống); (2) lỗi đúng ô: tiền trống ⇒ không lỗi, tiền sai ⇒ ô tiền, thiếu cấu hình / phương thức ⇒ ô phương thức,
//   dịch vụ đòi mã mà trống ⇒ ô mã; (3) Tóm tắt «Đặt cọc» / «Còn lại»; (4) thân lệnh: không tiền ⇒ cả ba trường null (phương thức / mã bỏ qua);
//   (5) nối dây: hàng cọc ở khối 4 TRƯỚC Ghi chú, cùng lưới .g-form-row--4, ô Mã tham chiếu trong @if cùng hàng (không đổi chiều cao), ghi chú = labelTooltip, không box; i18n vi / en đủ cặp;
//   DTO ngữ cảnh FE ⇔ BE (lessons #13 / #23).
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE. Đột biến thử trên BẢN SAO: `RESERVATION_FE_DIR`.
//   Chạy: `node --test scripts/tests/reservation-deposit.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const ok = (value) => ({ kind: 'ok', value });
const BLANK = { kind: 'blank' };
const BAD = { kind: 'bad' };
let u;
let f;
const cleanups = [];

before(async () => {
  const create = await loadTs(join(DIR, 'reservation.create.util.ts'));
  const form = await loadTs(join(DIR, 'reservation.form.util.ts'));
  u = create.mod;
  f = form.mod;
  cleanups.push(create.cleanup, form.cleanup);
});

after(() => cleanups.forEach((fn) => fn?.()));

const SERVICES = [{ id: 3, requirePaymentRef: false }, { id: 7, requirePaymentRef: true }];

test('Chọn sẵn phương thức cọc (R-06-02-37): HSB DEPOSIT còn trong danh sách ⇒ nó; không ⇒ một mục thì mục đó; còn lại trống', () => {
  assert.equal(u.depositChoice(SERVICES, 7), 7, 'dịch vụ gán DEPOSIT được chọn dù không đứng đầu');
  assert.equal(u.depositChoice(SERVICES, 99), null, 'Id gợi ý không còn trong danh sách ⇒ không chọn sẵn (nhiều mục)');
  assert.equal(u.depositChoice(SERVICES, null), null);
  assert.equal(u.depositChoice([{ id: 5 }], null), 5, 'một mục ⇒ chọn mục đó');
  assert.equal(u.depositChoice([{ id: 5 }], 99), 5);
  assert.equal(u.depositChoice([], 7), null);
  assert.equal(u.depositChoice(null, 7), null);
});

test('Lỗi hàng Đặt cọc ở ĐÚNG ô: tiền trống ⇒ không lỗi (hai ô kia không bắt buộc); tiền sai ⇒ ô tiền; thiếu cấu hình / phương thức ⇒ ô phương thức; thiếu mã ⇒ ô mã', () => {
  assert.equal(u.depositIssue(BLANK, SERVICES, null, ''), null, 'không nhập tiền ⇒ phương thức không bắt buộc');
  assert.equal(u.depositIssue(BLANK, [], 3, ''), null, 'không nhập tiền ⇒ danh sách rỗng không chặn');
  assert.equal(u.depositIssue(BAD, SERVICES, 3, ''), 'depositAmount', 'ô giữ chuỗi bị từ chối KHÔNG phải ô trống (lessons #18)');
  assert.equal(u.depositIssue(ok(0), SERVICES, 3, ''), 'depositAmount', 'phải > 0');
  assert.equal(u.depositIssue(ok(-5), SERVICES, 3, ''), 'depositAmount');
  assert.equal(u.depositIssue(ok(100.5), SERVICES, 3, ''), 'depositAmount', 'nguyên đồng');
  assert.equal(u.depositIssue(ok(u.DEPOSIT_MAX + 1), SERVICES, 3, ''), 'depositAmount');
  assert.equal(u.depositIssue(ok(u.DEPOSIT_MAX), SERVICES, 3, ''), null, 'đúng trần vẫn được');
  assert.equal(u.depositIssue(ok(500000), [], null, ''), 'depositNoService', 'có tiền mà khách sạn chưa có dịch vụ đặt cọc');
  assert.equal(u.depositIssue(ok(500000), SERVICES, null, ''), 'depositService');
  assert.equal(u.depositIssue(ok(500000), SERVICES, 7, '   '), 'depositRef', 'dịch vụ đòi mã ⇒ mã bắt buộc');
  assert.equal(u.depositIssue(ok(500000), SERVICES, 7, 'FT1'), null);
  assert.equal(u.depositIssue(ok(500000), SERVICES, 3, ''), null, 'dịch vụ không đòi mã ⇒ mã không bắt buộc');
  assert.equal(u.depositRefShown(SERVICES, 7), true);
  assert.equal(u.depositRefShown(SERVICES, 3), false);
  assert.equal(u.depositRefShown(SERVICES, null), false);
  // Vòng 7 (dev): Đặt cọc = khối 5 ở cột phải (giữa khối 3 và Tóm tắt) (thấy không cuộn ở 1920) ⇒ lỗi cọc cuộn tới thẻ Đặt cọc; Tab: khối 4 → 3 → 5.
  for (const key of ['depositAmount', 'depositService', 'depositNoService', 'depositRef']) assert.equal(u.errorSection(key), 'deposit', key + ' thuộc khối 5 Đặt cọc');
  assert.equal(u.errorSection('holdPast'), 'rooms', '#120: Giữ phòng đến ở khối Chọn phòng (dưới công tắc Tạm giữ)');
  assert.deepEqual(u.errorFocus('depositAmount', 0), { section: 'deposit', field: 'depositAmount' });
  assert.deepEqual(u.errorFocus('depositService', 0), { section: 'deposit', field: 'depositServiceId' });
  assert.deepEqual(u.errorFocus('depositNoService', 0), { section: 'deposit', field: 'depositServiceId' });
  assert.deepEqual(u.errorFocus('depositRef', 0), { section: 'deposit', field: 'depositPaymentRef' });
  const order = [...u.CREATE_FIELD_ORDER];
  assert.ok(order.indexOf('holdUntil') < order.indexOf('ordererFullName') && order.indexOf('paymentId') < order.indexOf('depositAmount') && order.indexOf('depositAmount') < order.indexOf('depositServiceId')
    && order.indexOf('depositServiceId') < order.indexOf('depositPaymentRef'), 'Tab: Chọn phòng (Tạm giữ) → Người đặt → Đặt cọc');
});

test('Tóm tắt: «Đặt cọc» + «Còn lại» = tổng ước tính − cọc; không cọc / tiền sai ⇒ không hiện; tổng chưa tính được ⇒ Còn lại null', () => {
  assert.deepEqual(u.depositSummary(2_000_000, ok(500_000)), { deposit: 500_000, remaining: 1_500_000 });
  assert.deepEqual(u.depositSummary(300_000, ok(500_000)), { deposit: 500_000, remaining: -200_000 }, 'cọc vượt tổng ⇒ còn lại âm (khách thừa), vẫn hiện');
  assert.deepEqual(u.depositSummary(null, ok(500_000)), { deposit: 500_000, remaining: null });
  assert.equal(u.depositSummary(2_000_000, BLANK), null);
  assert.equal(u.depositSummary(2_000_000, BAD), null);
  assert.equal(u.depositSummary(2_000_000, ok(0)), null);
});

test('Thân lệnh: có tiền ⇒ gửi đủ ba trường (mã cắt khoảng trắng); không tiền ⇒ CẢ BA null dù đã chọn phương thức / gõ mã (R-06-02-36)', () => {
  const base = { partnerId: 1, paymentId: 2, rentalType: 0, ordererFullName: 'A', isHold: false };
  const withDeposit = f.buildCreatePayload({ ...base, depositAmount: 500000, depositServiceId: 7, depositPaymentRef: ' FT1 ' }, [], 'r');
  assert.deepEqual([withDeposit.depositAmount, withDeposit.depositServiceId, withDeposit.depositPaymentRef], [500000, 7, 'FT1']);
  for (const amount of [null, '', 0, undefined]) {
    const none = f.buildCreatePayload({ ...base, depositAmount: amount, depositServiceId: 7, depositPaymentRef: 'FT1' }, [], 'r');
    assert.deepEqual([none.depositAmount, none.depositServiceId, none.depositPaymentRef], [null, null, null], `tiền ${String(amount)}`);
    assert.ok('depositAmount' in none && 'depositServiceId' in none && 'depositPaymentRef' in none, 'gửi null TƯỜNG MINH, không bỏ trường (lessons #13)');
  }
});

test('Nối dây giao diện (vòng 7): thẻ Đặt cọc = khối 5 ở CỘT PHẢI giữa khối 3 và Tóm tắt, ô xếp dọc; Mã tham chiếu trong @if; ghi chú = labelTooltip; không box; Tóm tắt (cuối cột) có Đặt cọc / Còn lại khi có cọc', () => {
  const html = raw(DIR, 'create', 'reservation-create-form.component.html');
  const left = html.slice(html.indexOf('data-section="stay"'), html.indexOf('data-section="orderer"'));   // #120: cả CỘT TRÁI (Lưu trú → Ghi chú)
  const card = html.slice(html.indexOf('data-section="deposit"'), html.indexOf('</section>', html.indexOf('data-section="deposit"')));
  const row = card.slice(card.indexOf('data-row="deposit"'));
  assert.ok(left.includes('data-section="note"') && !left.includes('data-row="deposit"'), 'hàng cọc KHÔNG ở cột trái (khuất dưới đáy ở 1920)');
  assert.ok(html.indexOf('data-section="orderer"') < html.indexOf('data-section="deposit"') && html.indexOf('data-section="deposit"') < html.indexOf('data-sum="deposit"') && html.indexOf('data-sum="deposit"') < html.indexOf('</aside>'),
    'cột phải: khối 3 → thẻ Đặt cọc → Tóm tắt (Tóm tắt cao lên khi gõ cọc KHÔNG đẩy ô đang gõ)');
  assert.match(card, /<h3 class="g-h6 g-m-0 g-cluster"><span class="pms-card-dot" aria-hidden="true"><mat-icon[^>]*>savings<\/mat-icon><\/span><span>\{\{ 'reservation\.create\.step\.deposit' \| translate \}\}<\/span><\/h3>/, 'đầu thẻ = icon (vòng tròn nền nhạt — #120) + tiêu đề');
  assert.ok(!/<span class="g-badge g-badge--primary">\d<\/span>/.test(html), 'dev chốt 2026-12-04 (review #9): BỎ số thứ tự khối 1·2·3·4·5');
  // Vòng 8 (dev «không cuộn ở 1920×1080»): hai ô MỘT hàng, nhãn NGẮN trong thẻ «Đặt cọc» ([label] lõi) — nhãn đầy đủ bị cắt ở ô ~144 px
  assert.match(card, /<div class="g-form-row g-form-row--2" data-row="deposit">/);
  assert.match(card, /data-field="depositAmount"[^>]*\[label\]="'reservation\.create\.depositAmountShort' \| translate"/);
  assert.match(card, /data-field="depositServiceId"[^>]*\[label\]="'reservation\.create\.depositMethodShort' \| translate"/);
  assert.match(card, /<ct-field data-field="depositPaymentRef" class="g-col-2"/, 'Mã tham chiếu: hàng dưới, cả bề ngang thẻ');
  for (const lang of ['vi', 'en']) {
    const c = JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation.create;
    assert.ok(c.depositAmountShort?.trim() && c.depositMethodShort?.trim(), `${lang}: nhãn ngắn thẻ Đặt cọc`);
  }
  assert.match(html, /@let dv = depositView;\s*@if \(dv\) \{\s*<div class="g-cluster g-cluster--between g-text--sm" data-sum="deposit">/);   // #120: Đặt cọc / Còn lại MỘT hàng
  assert.match(row, /data-field="depositAmount" type="money"[^>]*\[maxDecimals\]="0"[^>]*\[labelTooltip\]="'reservation\.create\.hint\.deposit' \| translate"/);
  assert.match(row, /data-field="depositServiceId" type="select"[^>]*\[dataSource\]="context\?\.depositServices \?\? \[\]"/);
  assert.match(row, /@if \(depositRefShown\) \{\s*<ct-field data-field="depositPaymentRef"/, 'Mã tham chiếu chỉ hiện khi dịch vụ đòi mã');
  assert.ok(!/g-note/.test(row) && !/mat-icon/.test(row), 'không box / icon tạm trong hàng cọc (dòng 25)');
  assert.ok(!/errorAt|errorKey/.test(html), 'vòng 9: không còn hộp lỗi theo khối — lỗi cọc đỏ trên ô');
  assert.match(html, /data-sum="deposit"[\s\S]*reservation\.create\.sum\.deposit[\s\S]*reservation\.create\.sum\.remaining/);
  const ts = raw(DIR, 'create', 'reservation-create-form.component.ts');
  assert.match(ts, /depositChoice\(this\.context\?\.depositServices, this\.context\?\.defaultDepositServiceId\)/, 'mở hộp ⇒ chọn sẵn theo ngữ cảnh máy chủ');
  assert.match(ts, /depositAmount: \[null, \(ctl: AbstractControl\) => this\.depositError\(ctl, 'depositAmount'\)\]/, 'lỗi cọc = validator của ô ⇒ form.invalid chặn gửi (validateAll)');
  assert.match(ts, /return key === 'depositService' \? createFieldError\('depositService', 'required'\) : null;/, 'ô chọn của lõi chỉ hiện khoá required ⇒ câu riêng đặt ở required');
});

test('i18n vi / en đủ cặp cho hàng Đặt cọc; DTO ngữ cảnh / kết quả FE ⇔ BE', () => {
  for (const lang of ['vi', 'en']) {
    const r = JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation;
    for (const k of ['depositAmount', 'depositServiceId', 'depositPaymentRef']) assert.ok(r.form[k]?.trim(), `${lang}: form.${k}`);
    assert.ok(r.create.hint.deposit?.trim(), `${lang}: hint.deposit`);
    for (const k of ['deposit', 'remaining']) assert.ok(r.create.sum[k]?.trim(), `${lang}: sum.${k}`);
    for (const k of ['depositAmount', 'depositService', 'depositNoService', 'depositRef']) assert.ok(r.create.err[k]?.trim(), `${lang}: err.${k}`);
  }
  const model = raw(DIR, 'reservation.command.model.ts');
  const ctx = raw(BE, 'Application', 'DTO', 'ReservationFormContextDTO.cs');
  assert.match(ctx, /List<ReservationDepositServiceDTO> DepositServices/);
  assert.match(ctx, /int\? DefaultDepositServiceId/);
  assert.match(model, /depositServices\?: ReservationDepositServiceDTO\[\] \| null/);
  assert.match(model, /defaultDepositServiceId\?: number \| null/);
  const option = raw(BE, 'Application', 'DTO', 'ReservationDepositServiceDTO.cs');
  for (const p of ['Id', 'Name', 'IsCash', 'RequirePaymentRef']) assert.match(option, new RegExp(`public \\w+ ${p} \\{`), `BE ${p}`);
  assert.match(model, /interface ReservationDepositServiceDTO \{ id: number; name: string; isCash: boolean; requirePaymentRef: boolean \}/);
  assert.match(raw(BE, 'Application', 'DTO', 'ReservationSaveResultDTO.cs'), /int\? DepositTransactionId/);
  assert.match(model, /depositTransactionId\?: number \| null/);
});
