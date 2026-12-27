// =============================================================================
// reservation-validate-115.test.mjs — đợt #115 Reservation (dev CHỐT 2026-12-06 — decisions #115; RoomPlan decisions #14): rà «Validate = CHỈ lõi»
// (_bmad/custom/fe/ux/kinds/form-dialog.md) cho 9 form trả nợ UL31 + hộp Check-in cùng module:
//   · không tự đặt con trỏ khi mở · không getter «lỗi đầu» · không cờ attempted / submitted · KHÔNG setErrors tay (lỗi máy chủ có field ⇒ placeServerFieldError của lõi)
//   · nút chính khi form sai ⇒ markAllAsTouched + focusFirstInvalid của lõi (revealFieldErrors) · luật «một trong hai ô» đỏ trên CẢ HAI ô (Sửa đơn)
//   · hộp Huỷ về THUẦN LÕI ở #117 (nút phụ «Ghi phí huỷ» khoá tới khi đủ — hành vi ở reservation-cancel-117.test.mjs) · hoàn tác: vướng nghiệp vụ còn nguyên (undoBlockKey khoá nút, dải chặn của máy chủ).
//   Giới hạn nói thẳng: soát MÃ NGUỒN + hàm thuần; hành vi thật đo bằng `ui-snap --probe-form` (ảnh .local/ui-snap/115-*). Đột biến trên BẢN SAO: `RESERVATION_FE_DIR` / `ROOM_PLAN_FE_DIR`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const RP = process.env.ROOM_PLAN_FE_DIR || join(APP, 'features', 'main', 'room-plan');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const body = (src, start, end) => src.slice(src.indexOf(start), src.indexOf(end, src.indexOf(start) + start.length));

const FORMS = {
  cancel: ['cancel', 'reservation-cancel-form.component'],
  checkOut: ['check-out', 'reservation-check-out-form.component'],
  checkIn: ['check-in', 'reservation-check-in-form.component'],
  create: ['create', 'reservation-create-form.component'],
  edit: ['edit', 'reservation-edit-form.component'],
  move: ['move', 'reservation-move-form.component'],
  room: ['room', 'reservation-room-form.component'],
  sensitive: ['sensitive', 'reservation-sensitive-form.component'],
  undo: ['undo', 'reservation-undo-form.component'],
};
const form = (key) => code(raw(DIR, FORMS[key][0], `${FORMS[key][1]}.ts`));
const formHtml = (key) => code(raw(DIR, FORMS[key][0], `${FORMS[key][1]}.html`));
const roomPlan = () => code(raw(RP, 'create', 'room-plan-create.component.ts'));

let undo;
const cleanups = [];
before(async () => {
  const u = await loadTs(join(DIR, 'reservation.undo.util.ts'));
  undo = u.mod;
  cleanups.push(u.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

test('1: 10 form — không getter «lỗi đầu», không cờ attempted / submitted, không setErrors tay, không .focus() khi mở (constructor / ngOnInit / ngAfterViewInit)', () => {
  const all = { ...Object.fromEntries(Object.keys(FORMS).map((k) => [k, form(k)])), roomPlanCreate: roomPlan() };
  for (const [name, src] of Object.entries(all)) {
    assert.doesNotMatch(src, /\bget (errorKey|feeError|first\w*Error|formErrorKey)\(\)/, `${name}: getter «lỗi đầu» (UL31 getter-loi-dau)`);
    assert.doesNotMatch(src, /\b(attempted|submitted)\b/, `${name}: cờ attempted / submitted (UL31 co-attempted)`);
    assert.doesNotMatch(src, /\.setErrors\(/, `${name}: setErrors tay — lỗi máy chủ có field ⇒ placeServerFieldError của lõi`);
    for (const hook of ['constructor(', 'ngOnInit(): void {', 'ngAfterViewInit(): void {']) {
      if (!src.includes(hook)) continue;
      const part = body(src, hook, '\n  }\n');
      assert.doesNotMatch(part, /\.focus\(|focusField\(|focusAt\(|focusFirstInvalid\(/, `${name}: tự đặt con trỏ khi MỞ (${hook}) — UL31 tu-focus-khi-mo`);
    }
  }
});

test('2: nút chính khi form sai ⇒ bộ của LÕI qua MỘT hàm chung revealInvalidFields (markAllAsTouched + detectChanges + focusFirstInvalid), không nút khoá vì lỗi ô', () => {
  const base = code(raw(DIR, 'reservation.write-base.ts'));
  const reveal = body(base, 'export async function revealInvalidFields(', '\n}\n');
  assert.match(reveal, /if \(destroyed\) return;\s*for \(const form of forms\) form\.markAllAsTouched\(\);\s*cdr\.detectChanges\(\);\s*await focusFirstInvalid\(host\);/);
  assert.match(base, /protected revealFieldErrors\(\): Promise<void> \{\s*return revealInvalidFields\(\[this\.form\], this\.hostElement\.nativeElement, this\.cdr, this\.destroyed\);/, 'hộp nền gọi hàm chung');
  assert.match(form('checkOut'), /if \(this\.fieldsInvalid\(\)\) \{ await this\.revealFieldErrors\(\); return; \}/);
  for (const k of ['cancel', 'edit', 'move', 'room', 'sensitive', 'undo']) assert.match(form(k), /if \(this\.form\.invalid\) \{ await this\.revealFieldErrors\(\); return; \}/, `${k}: Lưu khi sai ⇒ lõi hiện + nhảy ô`);
  assert.match(form('create'), /private revealFieldErrors\(\): Promise<void> \{\s*return revealInvalidFields\(\[this\.form, \.\.\.this\.rows\.map\(\(row\) => row\.form\)\], this\.host, this\.cdr, this\.destroyed\);/, 'Tạo đơn: form + từng dòng bảng');
  assert.match(form('checkIn'), /if \(time\.invalid \|\| !actual\) \{ await revealInvalidFields\(\[this\.form\], this\.host, this\.cdr, this\.destroyed\); return; \}/);
  assert.match(roomPlan(), /const forms = \[this\.form, \.\.\.this\.rows\.map\(\(r\) => r\.form\)\];\s*if \(forms\.some\(\(f\) => f\.invalid\)\) \{ await revealInvalidFields\(forms, this\.host, this\.cdr, this\.destroyed\); return; \}/);
  for (const [name, src] of [['create', form('create')], ['checkIn', form('checkIn')], ['roomPlan', roomPlan()]]) assert.doesNotMatch(src, /focusFirstInvalid\(/, `${name}: không còn bản sao tự gọi focusFirstInvalid (gom về write-base)`);
});

test('3: hộp Huỷ — nút PHỤ «Ghi phí huỷ» KHOÁ tới khi đủ (#117), không còn cờ feeTried / VALIDATE-OK / revealFieldErrors([...]); hành vi thật ở reservation-cancel-117.test.mjs', () => {
  const src = raw(DIR, 'cancel', 'reservation-cancel-form.component.ts');
  assert.doesNotMatch(code(src), /\bfeeTried\b|revealFieldErrors\(\[/);
  assert.doesNotMatch(src, /VALIDATE-OK/);
  assert.match(formHtml('cancel'), /\[disabled\]="hotelChanged \|\| busy \|\| !!feePosted \|\| !feePostable" \(click\)="postFee\(\)"/);
});

test('4: lỗi máy chủ có field ⇒ ĐÚNG ô bằng placeServerFieldError của lõi (khung chung write · Check-in · Tạo đơn dòng bảng · RoomPlan Tạo đơn)', () => {
  const base = code(raw(DIR, 'reservation.write-base.ts'));
  assert.match(base, /if \(sent\.outcome\.field && placeServerFieldError\(this\.form, this\.serverFieldName\(sent\.outcome\.field\), sent\.outcome\.message\)\) return \{ done: false, kind, saved \};/);
  assert.doesNotMatch(form('checkOut'), /actualcheckouttime|serverActual/, 'Check-out: khung chung đã đặt lỗi ActualCheckOutTime lên ô — không lặp tay');
  assert.match(form('checkIn'), /if \(placeServerFieldError\(this\.form, sent\.outcome\.field, sent\.outcome\.message\)\) return;/);
  assert.match(form('create'), /placeServerFieldError\(row\.form, control, message\);/);
  const rp = roomPlan();
  assert.match(rp, /placeServerFieldError\(row\.form, 'guests', outcome\.message\)\) return;/, 'lỗi theo phòng lên đúng dòng');
  assert.match(rp, /this\.hasInput\(target\.field\) && placeServerFieldError\(this\.form, target\.field, outcome\.message\)\) return;/);
  assert.doesNotMatch(rp, /outcome\.field\.charAt\(0\)\.toLowerCase\(\)/, 'RoomPlan: không chỉ chạm ô rồi in câu ở dải đầu hộp');
});

test('5: Sửa đơn — «Điện thoại hoặc email» đỏ trên CẢ HAI ô; đổi một ô thì ô kia kiểm lại', () => {
  const src = form('edit');
  const email = body(src, 'private emailIssue(', '\n  }\n');
  assert.match(email, /contactCleared\(this\.form\.get\('ordererPhone'\)\?\.value, control\.value, dto\.ordererPhone, dto\.ordererEmail\) \? \{ contactRequired: \{ messageKey: 'reservation\.edit\.err\.contact' \} \}/);
  const phone = body(src, 'private phoneIssue(', '\n  }\n');
  assert.match(phone, /contactCleared\(control\.value, this\.form\.get\('ordererEmail'\)\?\.value, dto\.ordererPhone, dto\.ordererEmail\) \? \{ contactRequired:/);
  assert.match(src, /ordererPhone: \(\) => \{ this\.form\.get\('ordererEmail'\)!\.updateValueAndValidity\(\{ emitEvent: false \}\);/);
  assert.match(src, /ordererEmail: \(\) => this\.form\.get\('ordererPhone'\)!\.updateValueAndValidity\(\{ emitEvent: false \}\)/);
});

test('6: Hoàn tác — vướng NGHIỆP VỤ còn nguyên sau khi tách khỏi lỗi ô: undoBlockKey khoá nút (chưa nạp · chặn · chưa ngày HT · khác ngày); lý do = validator ô', () => {
  const pre = (over = {}) => ({ kind: 'UndoCheckIn', blockCode: null, systemDate: '2026-12-01T00:00:00', available: true, ...over });
  assert.equal(undo.undoBlockKey(null, false), 'loading');
  assert.equal(undo.undoBlockKey(pre(), true), 'loading');
  assert.equal(undo.undoBlockKey(pre({ blockCode: 'QUA_THOI_HAN_HOAN_TAC' }), false), 'blocked');
  assert.equal(undo.undoBlockKey(pre({ systemDate: null }), false), 'noSystemDate');
  assert.equal(undo.undoBlockKey(pre({ available: false }), false), 'notToday');
  assert.equal(undo.undoBlockKey(pre(), false), null, 'lý do trống KHÔNG khoá nút (bấm ⇒ lõi báo đỏ trên ô)');
  const src = form('undo');
  assert.match(src, /get blockKey\(\): string \| null \{ return undoBlockKey\(this\.failed \? null : this\.precheck, this\.loading\); \}/);
  assert.match(src, /get locked\(\): boolean \{ return this\.blockKey !== null; \}/);
  assert.match(src, /reason: \['', \[Validators\.required, notBlank, Validators\.maxLength\(RESERVATION_UNDO_REASON_MAX\)\]\]/);
  const html = formHtml('undo');
  assert.match(html, /\[disabled\]="hotelChanged \|\| busy \|\| loading \|\| locked" \(click\)="confirm\(\)"/, 'nút chính khoá theo vướng nghiệp vụ');
  assert.match(html, /@if \(precheck\.blockCode\) \{[\s\S]*?\{\{ precheck\.blockMessage \}\}/, 'dải chặn = câu máy chủ (khác ngày / quá hạn / còn giao dịch)');
});
