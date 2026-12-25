// =============================================================================
// lot3-dialog-ux.test.mjs — canh lượt UI/UX đợt 3, chỉ FE, không đổi nghiệp vụ. «Giá theo giờ» (2026-12-13) và «Phụ phí đến sớm và về muộn» (2026-12-14) đã thành MỘT TRANG
//   (bài thử riêng ticket-price-*-wiring), nên ở đây chỉ còn:
//   (1) hộp Tham số giá giờ: ô «số giờ» chiếm trọn hàng (nhãn dài không bị cắt) và dùng icon đồng hồ bấm giờ;
//   (2) hộp Sao chép giá: bấm «Xem trước» khi còn ô sai ⇒ con trỏ tới ô lỗi đầu (focusFirstInvalid của lõi).
//   Chạy: `node --test scripts/tests/lot3-dialog-ux.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
const raw = (...p) => readFileSync(join(MAIN, ...p), 'utf8');

test('Hộp Cách tính giờ: ô số giờ chiếm trọn hàng, icon bấm giờ', () => {
  const html = raw('ticket-price-for-hour', 'parts', 'tpfh-setting-fields.component.html');
  assert.match(html, /<div class="g-form-row g-form-row--1">\s*<ct-field type="text" \[options\]="toDayOptions" prefixIcon="timer"/);
});

test('Hộp Sao chép giá: Xem trước còn ô sai ⇒ nhảy tới ô lỗi đầu; không còn nhóm nút liền khối', () => {
  const ts = raw('ticket-price-for-day', 'copy', 'ticket-price-for-day-copy.component.ts');
  assert.match(ts, /import \{ focusFirstInvalid \} from '@ui\/dialogs\/dialog-save-flow\/focus-first-invalid';/);
  assert.match(ts, /this\.showError\(error\.field, this\.translate\.instant\(error\.key\)\);\s*this\.cdr\.detectChanges\(\);\s*void focusFirstInvalid\(this\.host\.nativeElement\);/);
  assert.doesNotMatch(raw('ticket-price-for-day', 'copy', 'ticket-price-for-day-copy.component.html'), /type="choice"/);
});
