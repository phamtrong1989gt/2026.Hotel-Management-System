// =============================================================================
// reservation-actual-time.test.mjs — dev chốt 2026-12-04 (decisions #101): giờ nhận / trả THỰC TẾ ở hộp Check-in / Check-out (+ lô).
//   (1) HÀM THUẦN `reservation.dialog.util.ts`: ghép ngày + giờ, giới hạn (không sau hiện tại · Check-in không trước ngày hệ thống · Check-out không trước giờ nhận), so giờ chuẩn (sớm / muộn).
//   (2) HÀNH VI ở mã / mẫu: mặc định = giờ máy chủ lúc mở hộp, ô GIỜ sửa được (Check-out không còn khoá theo EditActualCheckOut — chỉ khoá khi đã có tiền giờ / phụ phí),
//       Check-out: bấm nút chính ⇒ hộp XÁC NHẬN tóm tắt TRƯỚC khi gửi lệnh; Check-in: chỉ hỏi lại khi hộp đang có điều cần lưu ý (dev 2026-12-31, decisions #197 — chạy hàm THẬT ở cuối tệp);
//       lệnh mang giờ đã xác nhận; lỗi máy chủ theo ô ⇒ lỗi đỏ trên ô.
//   Giới hạn nói thẳng: KHÔNG dựng component Angular. Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR`.
//   Chạy: `node --test scripts/tests/reservation-actual-time.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { loadTs, APP } from './_ts-loader.mjs';
import { box } from './_box-harness.mjs';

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

test('Hộp Check-in: ô GIỜ sửa được, mặc định giờ máy chủ; hộp hỏi lại (khi có) đứng TRƯỚC lệnh gửi; lệnh mang giờ đã xác nhận', () => {
  const ts = code(raw(DIR, 'check-in', 'reservation-check-in-form.component.ts'));
  const html = code(raw(DIR, 'check-in', 'reservation-check-in-form.component.html'));
  assert.match(html, /<ct-field type="time" \[options\]="controlOptions\.actualCheckInTime"/);
  // đợt 2 UI (bản mẫu dev chốt 2026-12-09): câu so giờ chuẩn / phụ thu đọc ĐỦ ngay dưới ô trong cùng khối trường (ghi chú thường, xuống dòng được — bản nổi một dòng cắt mất phần phụ thu)
  assert.match(html, /<div class="g-field">\s*<div class="g-form-row g-form-row--2">\s*<ct-field type="time" \[options\]="controlOptions\.actualCheckInTime"[^>]*\/>\s*<\/div>\s*<p class="g-field__note" \[class\.g-field__note--warn\]="early" aria-live="polite">\{\{ vsText \}\}<\/p>/, 'so giờ chuẩn hiện ngay dưới ô, đủ câu');
  assert.match(ts, /if \(this\.precheck && time\.pristine\) time\.setValue\(timeOfStamp\(this\.precheck\.defaultActualCheckInTime \?\? null\)/, 'mặc định = giờ máy chủ, không đè giờ đã sửa');
  const body = ts.slice(ts.indexOf('async confirm(): Promise<void>'));
  const ask = body.indexOf('await this.confirmSummary(actual)');
  const send = body.indexOf('await sendWithIntent(');
  assert.ok(ask > 0 && send > ask, 'hộp hỏi lại đứng TRƯỚC lệnh ghi');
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

// ───────────── Check-in: chỉ hỏi lại khi có điều cần lưu ý (dev 2026-12-31, decisions #197) ─────────────

/**
 * Hộp Check-in giả chạy `confirm` / `askAgain` / `hasWarnings` / `earlyFeeOffer` / `tellDone` THẬT; `log` ghi thứ tự: hỏi lại, gửi lệnh, câu báo, đóng hộp.
 * `quote` = kết quả xem trước phụ phí đến sớm (null = Folio đọc hỏng); `onQuote` chạy giữa lúc hỏi Folio, `onAsk` giữa lúc hỏi lại (đóng hộp, đổi khách sạn).
 */
function checkInBox({ warnings = [], early = false, clockPastNote = false, answer = true, invalid = false, feeCandidate = true, quote = { kind: 'none' }, messages = [], rentalType = 0, onQuote, onAsk } = {}) {
  const log = [];
  const say = (tone) => (x) => log.push([tone, x.title, ...(x.description ? [x.description] : [])]);
  const deps = {
    mustStop: (destroyed, from, to) => destroyed || from !== to, UNSAVED_CHANGES_DIALOG_ID: 'x', revealInvalidFields: async () => { log.push('báo lỗi ở ô'); },
    buildCheckInPayload: (room, day, acknowledged, consent, _, actual) => ({ room: room.id, day, acknowledged, consent, actual }),
    fingerprintOf: JSON.stringify, sendWithIntent: async (_, __, send) => { const res = await send('ma-lenh'); return { res, outcome: { ok: true }, attempt: {} }; },
    outcomeKind: () => 'ok', dupAccepted: () => false, placeServerFieldError: () => false, ReservationEarlyFeeDialogComponent: class {},
    firstValueFrom: async (x) => x, surchargeParams: (...x) => x, readSurcharge: () => quote,
  };
  const it = box('checkIn', ['get hasWarnings(', 'get askAgain(', 'private async earlyFeeOffer(', 'private tellDone(', 'async confirm('], deps, {
    precheck: { canCheckIn: true, systemDate: '2026-12-31T00:00:00+07:00', warnings }, early, clockPastNote, actualStamp: '2026-12-31T15:39',
    hotelChanged: false, locked: false, busy: false, destroyed: false, consent: new Set([7]), data: { room: { id: 1039, reservationId: 1022, rentalType }, roleKey: { CheckIn: 'k' } },
    form: { get: () => ({ updateValueAndValidity() {}, invalid }) }, hasRole: () => true, roleContext: { currentDepartment: 1 }, dialog: { getDialogById: () => undefined, open: (_, o) => log.push(`mở hộp phụ phí ${o.data.line.total}`) }, roomLabel: '101', feeCandidate, vsText: '',
    gSnack: { success: say('xong'), info: say('tin'), warn: say('cảnh báo') }, folio: { roomChargePreview: () => { onQuote?.(it); return {}; } },
    confirmSummary: async (at) => { log.push(`hỏi lại ${at}`); onAsk?.(it); return answer; }, service: { checkIn: (body) => { log.push(body); return { ok: true }; } },
    responseAdapter: { mutation: () => ({ ok: quote !== null }), payload: () => ({ consentMessages: messages }) }, close: (v) => log.push(`đóng ${v}`), cdr: { markForCheck() {} },
  });
  return { it, log };
}
const DONE_TEXT = 'reservation.checkIn.done:{"room":"101"}';
const DONE = ['xong', DONE_TEXT];
const FEE = { kind: 'amount', line: { total: 880000 } };
const SENT = (acknowledged) => ({ room: 1039, day: '2026-12-31', acknowledged, consent: [7], actual: '2026-12-31T15:39', requestId: 'ma-lenh' });

test('Check-in không có gì cần lưu ý: bấm nút là ghi luôn, không hỏi lại, xong thì báo «Đã Check-in phòng 101»', async () => {
  const { it, log } = checkInBox();
  await it.confirm();
  assert.deepEqual(log, [SENT(false), DONE, 'đóng true']);
});

test('Check-in xong đã có câu «Đã Check-in» ở hộp phụ phí đến sớm hoặc ở câu đồng ý nhận thông báo: không báo thêm lần nữa', async () => {
  const fee = checkInBox({ quote: FEE });
  await fee.it.confirm();
  assert.deepEqual(fee.log, [SENT(false), 'đóng true', 'mở hộp phụ phí 880000']);
  const consent = checkInBox({ messages: ['Khách đã đồng ý'] });
  await consent.it.confirm();
  assert.deepEqual(consent.log, [SENT(false), ['tin', 'reservation.checkIn.consentDone', 'Khách đã đồng ý'], 'đóng true']);
});

test('Check-in xong mà chưa thu được phụ phí đến sớm (thiếu giá · Folio đọc hỏng): MỘT câu cảnh báo kèm lý do, câu «đã xong» không được đè mất', async () => {
  const FAILED = 'reservation.surcharge.previewFailed';
  const NO_PRICE = 'reservation.surcharge.titleIn: reservation.surcharge.noPrice:{"message":"Thiếu mốc 3 giờ"}';
  for (const [name, state, text] of [['Folio đọc hỏng', { quote: null }, FAILED], ['mất kết nối', { onQuote: () => { throw new Error('mạng'); } }, FAILED], ['thiếu giá', { quote: { kind: 'noPrice', message: 'Thiếu mốc 3 giờ' } }, NO_PRICE],
    ['kèm câu đồng ý nhận thông báo', { quote: null, messages: ['Khách đã đồng ý'] }, `${FAILED} Khách đã đồng ý`]]) {
    const { it, log } = checkInBox(state);
    await it.confirm();
    assert.deepEqual(log, [SENT(false), ['cảnh báo', DONE_TEXT, text], 'đóng true'], name);
  }
  const none = checkInBox({ feeCandidate: false, quote: FEE });
  await none.it.confirm();
  assert.deepEqual(none.log, [SENT(false), DONE, 'đóng true'], 'phòng thuê giờ hoặc không có quyền ghi tiền phòng: không hỏi Folio');
});

test('đóng hộp hoặc đổi khách sạn trong lúc hỏi Folio: vẫn báo đã Check-in, không mở hộp thu của phòng khách sạn cũ', async () => {
  const moved = checkInBox({ quote: FEE, onQuote: (it) => { it.roleContext.currentDepartment = 2; } });
  await moved.it.confirm();
  assert.deepEqual(moved.log, [SENT(false), DONE, 'đóng true']);
  const closed = checkInBox({ quote: FEE, onQuote: (it) => { it.destroyed = true; } });
  await closed.it.confirm();
  assert.deepEqual(closed.log, [SENT(false), DONE]);
});

test('đóng hộp hoặc đổi khách sạn trong lúc hỏi lại: không ghi', async () => {
  for (const [name, onAsk] of [['đóng hộp', (it) => { it.destroyed = true; }], ['đổi khách sạn', (it) => { it.roleContext.currentDepartment = 2; }], ['đổi khách sạn rồi quay về', (it) => { it.hotelChanged = true; }]]) {
    const { it, log } = checkInBox({ early: true, onAsk });
    await it.confirm();
    assert.deepEqual(log, ['hỏi lại 2026-12-31T15:39'], name);
  }
});

test('phòng thuê GIỜ sớm hơn giờ chuẩn: không có phụ phí đến sớm nên không hỏi lại; đã qua nửa đêm chưa Đóng ngày thì vẫn hỏi', async () => {
  const early = checkInBox({ early: true, rentalType: 1, feeCandidate: false });
  await early.it.confirm();
  assert.deepEqual(early.log, [SENT(false), DONE, 'đóng true']);
  const late = checkInBox({ clockPastNote: true, rentalType: 1, feeCandidate: false });
  await late.it.confirm();
  assert.equal(late.log[0], 'hỏi lại 2026-12-31T15:39');
});

test('Check-in có điều cần lưu ý (cảnh báo mềm · đến sớm · đã qua nửa đêm chưa Đóng ngày): hỏi lại rồi mới ghi; bấm Huỷ thì không ghi', async () => {
  for (const [name, state, acknowledged] of [['cảnh báo mềm', { warnings: ['Phòng 101 chưa sạch'] }, true], ['đến sớm', { early: true }, false], ['qua nửa đêm', { clockPastNote: true }, false]]) {
    const yes = checkInBox(state);
    await yes.it.confirm();
    assert.deepEqual(yes.log, ['hỏi lại 2026-12-31T15:39', SENT(acknowledged), DONE, 'đóng true'], name);
    const no = checkInBox({ ...state, answer: false });
    await no.it.confirm();
    assert.deepEqual([no.log, no.it.busy], [['hỏi lại 2026-12-31T15:39'], false], `${name}: Huỷ`);
  }
});

test('Check-in bấm hai lần liền tay, hoặc bấm thêm lúc hộp đang tắt dần: hộp hỏi lại không còn chắn nên cờ bận phải chặn, chỉ gửi MỘT lệnh', async () => {
  const { it, log } = checkInBox();
  await Promise.all([it.confirm(), it.confirm()]);
  await it.confirm();
  assert.deepEqual(log, [SENT(false), DONE, 'đóng true']);
});

test('Check-in giờ sai: báo ngay ở ô, không hỏi lại, không gửi', async () => {
  const { it, log } = checkInBox({ warnings: ['x'], invalid: true });
  await it.confirm();
  assert.deepEqual(log, ['báo lỗi ở ô']);
});
