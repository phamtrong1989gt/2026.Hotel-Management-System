// =============================================================================
// lot2-dialog-ux.test.mjs — canh lượt UI/UX đợt 2 (Shift · ShiftCashMovement · PartnerReceipt · Customer · Complaint), phần sửa LỖI + chuẩn hộp, không đổi nghiệp vụ:
//   (1) hộp Tham số ca: công tắc GIỮ nhãn phẳng (lõi tự nối «-label»); khoá `shift.<ô>-label` có ở vi + en (trước đây nhãn hiện khoá thô `shift.setting.<ô>-label`);
//   (2) nhãn ô bắt buộc KHÔNG tự gõ « *» (lõi đã thêm dấu sao đỏ ⇒ hiện «**»); chỉ hai ô bắt buộc CÓ ĐIỀU KIỆN (lý do khác số bàn giao, lý do chênh lệch) còn dấu tự gõ;
//   (3) nút chính của hộp ghi có ô bắt buộc KHÔNG khoá theo lỗi: `[jumpToInvalid]` (hộp Đóng cưỡng bức và Tham số ca là ngoại lệ có chủ đích — xem chú thích ở mẫu);
//   (4) hộp Sửa / Đóng khiếu nại: `canSave` chỉ theo nghiệp vụ, form lỗi ⇒ `revealErrors` (markAllAsTouched + focusFirstInvalid của lõi);
//   (5) không dùng nhóm nút liền khối (`type="choice"`) ở hộp Khách hàng.
//   Chạy: `node --test scripts/tests/lot2-dialog-ux.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
const raw = (...p) => readFileSync(join(MAIN, ...p), 'utf8');
const json = (...p) => JSON.parse(raw(...p));

test('Tham số ca: công tắc không bị ghi đè nhãn sang shift.setting.<ô>; khoá -label có ở vi + en', () => {
  const ts = raw('shift', 'setting', 'shift-setting-form.component.ts');
  assert.match(ts, /const TOGGLES = new Set\(\['useThreshold', 'useLimit', 'useRecount', 'sharedCashDrawer'\]\)/);
  assert.match(ts, /if \(options && !TOGGLES\.has\(name\)\) options\.label = `shift\.setting\.\$\{name\}`/);
  for (const lang of ['vi', 'en']) {
    const shift = json('shift', 'i18n', `${lang}.json`).shift;
    for (const toggle of ['useThreshold', 'useLimit', 'useRecount', 'sharedCashDrawer']) {
      assert.ok(shift[`${toggle}-label`], `thiếu shift.${toggle}-label (${lang})`);
      assert.equal(shift.setting[toggle], undefined, `khoá lồng nhau shift.setting.${toggle} đã thừa (${lang})`);
    }
  }
});

test('Nhãn ô bắt buộc không tự gõ « *» (lõi đã vẽ sao); trừ hai ô bắt buộc có điều kiện của Ca', () => {
  for (const lang of ['vi', 'en']) {
    const shift = json('shift', 'i18n', `${lang}.json`).shift;
    const stars = [];
    const walk = (node, path) => {
      for (const [key, value] of Object.entries(node)) {
        if (typeof value === 'string') { if (/ \*$/.test(value)) stars.push(`${path}.${key}`); } else walk(value, `${path}.${key}`);
      }
    };
    walk(shift.form, 'shift.form');
    walk(shift.note, 'shift.note');
    assert.deepEqual(stars.sort(), ['shift.form.differenceReason', 'shift.form.openingReason'], `nhãn còn dấu sao tự gõ (${lang})`);
    const scm = json('shift-cash-movement', 'i18n', `${lang}.json`)['shift-cash-movement'];
    for (const value of [scm.form.amount, scm.form.reason, scm.note.label]) assert.ok(!/ \*$/.test(value), `shift-cash-movement còn « *» (${lang}): ${value}`);
  }
});

test('Hộp ghi có ô bắt buộc: nút chính [jumpToInvalid] (từ 2026-12-24 gồm cả Đóng cưỡng bức và Tham số ca)', () => {
  const withJump = [
    ['shift', 'edit-opening', 'shift-edit-opening-form.component.html'], ['shift', 'note', 'shift-note-dialog.component.html'], ['shift', 'close', 'shift-close-form.component.html'],
    ['shift-cash-movement', 'add', 'shift-cash-movement-add-form.component.html'], ['shift-cash-movement', 'note', 'shift-cash-movement-note-dialog.component.html'],
    ['partner-receipt', 'reverse', 'partner-receipt-reverse-dialog.component.html'], ['partner-receipt', 'create', 'partner-receipt-create-form.component.html'],
    ['customer', 'partner', 'customer-partner.component.html'], ['customer', 'edit', 'customer-edit.component.html'],
  ];
  for (const file of withJump) assert.match(raw(...file), /<g-dialog-footer[^>]*\[jumpToInvalid\]="true"/, file.join('/'));
  // Mở ca làm TẠI CHỖ ở trang «Ca của tôi» (không hộp): ô sai ⇒ đánh dấu rồi nhảy tới ô lỗi đầu tiên bằng tiện ích của lõi. Đóng ca là HỘP (shift-close-form) có nút chính [jumpToInvalid] ở trên.
  const mine = raw('shift', 'mine', 'shift-mine.component.ts');
  assert.match(mine, /this\.openForm\.markAllAsTouched\(\);\s*if \(this\.openForm\.invalid\) \{\s*await this\.jumpToInvalid\(\);/, 'mở ca: thiếu nhảy tới ô lỗi');
  assert.match(mine, /await focusFirstInvalid\(this\.host\.nativeElement\);/);
  // 2026-12-24 (review UX S5c, dev chốt): Đóng cưỡng bức và Tham số ca KHÔNG còn là ngoại lệ — nút chính [jumpToInvalid]. Đóng cưỡng bức vẫn chặn «Xác nhận»
  // khi chưa «Xem chênh lệch» (viewFirst) và ô Lý do chỉ bắt buộc SAU khi Xem; Tham số ca bỏ luật khoá «y nguyên» (R-10-06-22 đã sửa).
  for (const file of [['shift', 'force', 'shift-force-form.component.html'], ['shift', 'setting', 'shift-setting-form.component.html']]) assert.match(raw(...file), /<g-dialog-footer[^>]*\[jumpToInvalid\]="true"/, file.join('/'));
  assert.match(raw('shift', 'force', 'shift-force-form.component.ts'), /if \(!this\.viewed \|\| !this\.form\.valid\) return this\.errorResult\(this\.translate\.instant\('shift\.force\.viewFirst'\)\)/, 'Đóng cưỡng bức: chưa Xem chênh lệch thì không ghi');
  assert.match(raw('shift', 'force', 'shift-force-form.component.ts'), /forceReason: \[null, \[\(c: AbstractControl\) => \(this\.viewed && /, 'Lý do chỉ bắt buộc sau khi Xem');
});

test('Khiếu nại: Sửa / Đóng — canSave theo nghiệp vụ, form lỗi ⇒ revealErrors của lõi; hộp Đền bù dùng bản chung', () => {
  assert.match(raw('complaint', 'complaint.write-base.ts'), /class ComplaintWriteBase extends WriteDialogBase</);
  const base = raw('..', 'shared', 'write-dialog.base.ts');
  assert.match(base, /protected async revealErrors\(\): Promise<void> \{\s*this\.form\.markAllAsTouched\(\);\s*this\.cdr\.detectChanges\(\);\s*await focusFirstInvalid\(this\.hostElement\.nativeElement\);/);
  const edit = raw('complaint', 'edit', 'complaint-edit.component.ts');
  const close = raw('complaint', 'close', 'complaint-close-form.component.ts');
  for (const [name, text] of [['edit', edit], ['close', close]]) {
    const canSave = /get canSave\(\): boolean \{([\s\S]*?)\n  \}|get canSave\(\): boolean \{([^\n]*)\}/.exec(text);
    assert.ok(canSave, `${name}: không thấy canSave`);
    assert.doesNotMatch(canSave[1] ?? canSave[2], /form\.valid/, `${name}: canSave còn khoá theo form.valid`);
  }
  // Hộp Ghi / Sửa dùng chân hộp chung (decisions Complaint #37): chân hộp nhảy tới ô lỗi. Hộp Đóng giữ luồng riêng của lớp nền.
  assert.match(raw('complaint', 'edit', 'complaint-edit.component.html'), /<g-dialog-footer[^>]*\[jumpToInvalid\]="true"/);
  assert.match(close, /if \(this\.form\.invalid\) \{ await this\.revealErrors\(\); return; \}/, 'close: thiếu revealErrors khi form lỗi');
  const compensate = raw('complaint', 'compensate', 'complaint-compensate-form.component.ts');
  assert.doesNotMatch(compensate, /private async revealErrors/, 'Đền bù phải dùng revealErrors của lớp nền');
});

test('Buồng phòng: khối «Nhãn ghi chú nâng cao» chỉ hiện khi phòng có nhãn; ghi chú 2 dòng', () => {
  const html = raw('housekeeping', 'edit', 'housekeeping-edit.component.html');
  assert.match(html, /@if \(roomView\?\.advancedNoteNames\?\.length\) \{\s*<div class="g-field">\s*<p class="g-field__note"><strong>\{\{ 'housekeeping\.advancedNotes' \| translate \}\}<\/strong><\/p>/);
  assert.doesNotMatch(html, /noAdvancedNotes/, 'không còn dòng «Chưa gắn nhãn»');
  assert.match(html, /controlOptions\.housekeepingNote" \[rows\]="2"/);
  for (const lang of ['vi', 'en']) assert.equal(json('housekeeping', 'i18n', `${lang}.json`).housekeeping.noAdvancedNotes, undefined, `khoá thừa housekeeping.noAdvancedNotes (${lang})`);
});

test('Khách hàng: không dùng nhóm nút liền khối (type="choice") ở hộp Sửa và hộp Gộp', () => {
  for (const file of [['customer', 'edit', 'customer-edit.component.html'], ['customer', 'merge', 'customer-merge.component.html']]) assert.doesNotMatch(raw(...file), /type="choice"/, file.join('/'));
});
