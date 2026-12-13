// =============================================================================
// reservation-actual-time.test.mjs — dev chốt 2026-12-04 (decisions #101): giờ nhận / trả THỰC TẾ ở hộp Check-in / Check-out (+ lô).
//   (1) HÀM THUẦN `reservation.dialog.util.ts`: ghép ngày + giờ, giới hạn (không sau hiện tại · Check-in không trước ngày hệ thống · Check-out không trước giờ nhận), so giờ chuẩn (sớm / muộn).
//   (2) HÀNH VI ở mã / mẫu: mặc định = giờ máy chủ lúc mở hộp, ô GIỜ sửa được (Check-out không còn khoá theo EditActualCheckOut — chỉ khoá khi đã có tiền giờ / phụ phí),
//       bấm nút chính ⇒ hộp XÁC NHẬN tóm tắt TRƯỚC khi gửi lệnh; lệnh mang giờ đã xác nhận; lỗi máy chủ theo ô ⇒ lỗi đỏ trên ô.
//   Giới hạn nói thẳng: KHÔNG dựng component Angular. Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR`.
//   Chạy: `node --test scripts/tests/reservation-actual-time.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { loadTs, APP } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const t = (k, p) => (p ? `${k}:${JSON.stringify(p)}` : k);
let u;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'reservation.dialog.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

test('Ghép ngày của mốc mặc định + giờ người dùng chọn; giờ sai ⇒ null', () => {
  assert.equal(u.composeActual('2026-12-04T10:50:31', '9:05'), '2026-12-04T09:05');
  assert.equal(u.composeActual('2026-12-04 10:50', '23:59'), '2026-12-04T23:59');
  assert.equal(u.composeActual('2026-12-04T10:50', '24:00'), null);
  assert.equal(u.composeActual(null, '09:00'), null);
  assert.equal(u.composeActual('2026-12-04', ''), null);
  assert.equal(u.timeOfStamp('2026-12-04T10:50:31'), '10:50');
});

test('Giới hạn: không sau hiện tại (theo phút); không trước mốc tối thiểu; thiếu ⇒ required', () => {
  assert.equal(u.actualIssue('2026-12-04T10:50', '2026-12-04T10:50', '2026-12-04T00:00'), null, 'mặc định = bây giờ hợp lệ');
  assert.equal(u.actualIssue('2026-12-04T10:51', '2026-12-04T10:50', null), 'future');
  assert.equal(u.actualIssue('2026-12-03T23:59', '2026-12-04T10:50', '2026-12-04T00:00'), 'before', 'Check-in trước ngày hệ thống');
  assert.equal(u.actualIssue('2026-12-04T08:00', '2026-12-04T10:50', '2026-12-04T09:30'), 'before', 'Check-out trước giờ nhận thực tế');
  assert.equal(u.actualIssue(null, '2026-12-04T10:50', null), 'required');
});

test('So giờ chuẩn: Check-in sớm ⇒ early (phụ thu nhận sớm), Check-out muộn ⇒ late (phụ thu về muộn), còn lại normal', () => {
  assert.deepEqual(u.vsStandard('2026-12-04T10:50', '14:00', 'in'), { tone: 'early', minutes: 190 });
  assert.deepEqual(u.vsStandard('2026-12-04T15:00', '14:00', 'in'), { tone: 'normal', minutes: 60 });
  assert.deepEqual(u.vsStandard('2026-12-04T14:00', '12:00', 'out'), { tone: 'late', minutes: 120 });
  assert.deepEqual(u.vsStandard('2026-12-04T11:00', '12:00', 'out'), { tone: 'normal', minutes: 60 });
  assert.equal(u.vsStandard('2026-12-04T11:00', null, 'out'), null);
  assert.equal(u.durationText(190, t), 'reservation.dlg.hm:{"h":3,"m":10}');
  assert.equal(u.durationText(120, t), 'reservation.dlg.h:{"h":2}');
  assert.equal(u.durationText(45, t), 'reservation.dlg.m:{"m":45}');
});

test('Hộp Check-in: ô GIỜ sửa được, mặc định giờ máy chủ; xác nhận tóm tắt TRƯỚC khi gửi; lệnh mang giờ đã xác nhận', () => {
  const ts = code(raw(DIR, 'check-in', 'reservation-check-in-form.component.ts'));
  const html = code(raw(DIR, 'check-in', 'reservation-check-in-form.component.html'));
  assert.match(html, /<ct-field type="time" \[options\]="controlOptions\.actualCheckInTime"/);
  // đợt 2 UI (bản mẫu dev chốt 2026-12-09): câu so giờ chuẩn / phụ thu đọc ĐỦ ngay dưới ô trong cùng khối trường (ghi chú thường, xuống dòng được — bản nổi một dòng cắt mất phần phụ thu)
  assert.match(html, /<div class="g-field">\s*<div class="g-form-row g-form-row--2">\s*<ct-field type="time" \[options\]="controlOptions\.actualCheckInTime"[^>]*\/>\s*<\/div>\s*<p class="g-field__note" \[class\.g-field__note--warn\]="early" aria-live="polite">\{\{ vsText \}\}<\/p>/, 'so giờ chuẩn hiện ngay dưới ô, đủ câu');
  assert.match(ts, /if \(this\.precheck && time\.pristine\) time\.setValue\(timeOfStamp\(this\.precheck\.defaultActualCheckInTime \?\? null\)/, 'mặc định = giờ máy chủ, không đè giờ đã sửa');
  const body = ts.slice(ts.indexOf('async confirm(): Promise<void>'));
  const ask = body.indexOf('await this.confirmSummary(actual)');
  const send = body.indexOf('await sendWithIntent(');
  assert.ok(ask > 0 && send > ask, 'hộp xác nhận tóm tắt đứng TRƯỚC lệnh ghi');
  assert.match(body, /if \(time\.invalid \|\| !actual\) \{ await revealInvalidFields\(\[this\.form\], this\.host, this\.cdr, this\.destroyed\); return; \}/, 'giờ sai ⇒ báo đỏ trên ô, không mở xác nhận');
  assert.match(body, /buildCheckInPayload\(this\.data\.room, p\.systemDate\.slice\(0, 10\), this\.hasWarnings, \[\.\.\.this\.consent\], '', actual\)/);
  assert.match(body, /if \(placeServerFieldError\(this\.form, sent\.outcome\.field, sent\.outcome\.message\)\) return;/, 'lỗi máy chủ của ô ⇒ đỏ trên ô (lõi placeServerFieldError — #115)');
  assert.doesNotMatch(body, /\.setErrors\(/, '#115: không setErrors tay');
  assert.doesNotMatch(body, /focusFirstInvalid\(|markAllAsTouched\(/, '#117: không còn bản sao reveal — gom về revealInvalidFields (write-base: markAllAsTouched + detectChanges + focusFirstInvalid của lõi)');
});

test('Hộp Check-out: ô GIỜ sửa TUỲ Ý (không còn khoá theo EditActualCheckOut), chỉ khoá khi đã có tiền giờ / phụ phí; xác nhận tóm tắt TRƯỚC khi ghi; gửi giờ đã xác nhận', () => {
  const ts = code(raw(DIR, 'check-out', 'reservation-check-out-form.component.ts'));
  const html = code(raw(DIR, 'check-out', 'reservation-check-out-form.component.html'));
  assert.match(html, /<ct-field type="time" \[options\]="controlOptions\.actualCheckOutTime"/);
  assert.ok(!/controlOptions\.actualReason/.test(html), 'không bắt nhập lý do sửa giờ (decisions #101)');
  assert.ok(!/roleKey\.EditActualCheckOut/.test(ts), 'không khoá ô theo mã EditActualCheckOut');
  assert.match(ts, /if \(p\.actualTimeLocked\) actual\.disable\(\{ emitEvent: false \}\); else actual\.enable\(\{ emitEvent: false \}\);/, 'R-06-07-6 giữ: khoá khi đã có tiền giờ / phụ phí');
  const body = ts.slice(ts.indexOf('async confirm(): Promise<void>'));
  const ask = body.indexOf('await this.askConfirm(');
  const send = body.indexOf('await this.write<');
  assert.ok(ask > 0 && send > ask, 'xác nhận tóm tắt TRƯỚC lệnh ghi');
  assert.match(body, /if \(!ok \|\| this\.afterAwaitStopped\(turn\)\) return;/, 'dừng sau hộp xác nhận (lessons #25)');
  assert.match(body, /const actual = p\.actualTimeLocked \? null : this\.actualStamp;/);
  assert.match(body, /buildCheckOut\(p, \{ actual, defaultActual: actual \? null : this\.defaultActual,/, 'gửi ĐÚNG giờ đã xác nhận kể cả khi không sửa');
});

test('Lô Check-in / Check-out: ô giờ thực tế chung mặc định giờ hiện tại; thân xem trước mang giờ (bước Xem trước = bước xác nhận)', () => {
  const ts = code(raw(DIR, 'batch', 'reservation-batch-form.component.ts'));
  const html = code(raw(DIR, 'batch', 'reservation-batch-form.component.html'));
  assert.match(html, /@if \(op === OP\.CheckIn\) \{\s*<div class="g-form-row g-form-row--4">\s*<ct-field type="time" \[options\]="controlOptions\.actualCheckInTime"/);
  assert.match(html, /<ct-field type="time" \[options\]="controlOptions\.actualCheckOutTime"/);
  assert.match(ts, /actualCheckInTime: composeActual\(this\.actualDay, v\['actualCheckInTime'\]\)/);
  assert.match(ts, /this\.form\.patchValue\(\{ \[this\.op === BATCH_OP\.CheckIn \? 'actualCheckInTime' : 'actualCheckOutTime'\]: this\.nowTime \}/);
});

test('i18n vi / en đủ khoá giờ thực tế', () => {
  const get = (o, k) => k.split('.').reduce((a, p) => (a && typeof a === 'object' ? a[p] : undefined), o);
  for (const lang of ['vi', 'en']) {
    const j = JSON.parse(raw(DIR, 'i18n', `${lang}.json`));
    for (const k of ['actualCheckInTime', 'checkIn.form.actualCheckInTime', 'surcharge.vsEarly', 'checkIn.err.actual.future', 'checkIn.err.actual.before', 'checkIn.summaryTitle', 'checkIn.summary',
      'checkOut.form.actualCheckOutTime', 'surcharge.vsLate', 'checkOut.err.actual.before', 'checkOut.summaryTitle', 'checkOut.summaryAt', 'batch.form.actualCheckInTime', 'batch.actualInNote', 'dlg.hm']) {
      assert.equal(typeof get(j.reservation, k), 'string', `${lang} thiếu reservation.${k}`);
    }
  }
});
