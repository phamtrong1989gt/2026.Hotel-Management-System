// lot8-dialog-ux.test.mjs — form còn lại sau 7 đợt UI/UX: nút chính KHÔNG khoá mờ theo form lỗi (lõi tự hiện lỗi + nhảy tới ô đầu), bỏ nhóm nút liền khối ở hộp sao chép khách.
//   Chạy: `node --test scripts/tests/lot8-dialog-ux.test.mjs`.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const MAIN = new URL('../../src/app/features/main/', import.meta.url);
const raw = (file) => readFileSync(fileURLToPath(new URL(file, MAIN)), 'utf8');
const footerOf = (file) => {
  const found = /<g-dialog-footer(?=[^>]*\[saveApi\])[^>]*>/.exec(raw(file));
  assert.ok(found, `${file}: không thấy chân hộp`);
  return found[0];
};

test('Chân hộp: [jumpToInvalid]="true" ở năm hộp còn lại', () => {
  for (const file of [
    'einvoice-tax-rate-map/edit/einvoice-tax-rate-map-edit.component.html',
    'housekeeping/edit/housekeeping-edit.component.html',
    'room/blocks/room-connection-pick.component.html',
    'room/blocks/room-note-pick.component.html',
    'ticket-price-for-hour/setting/ticket-price-for-hour-setting.component.html',
  ]) assert.match(footerOf(file), /\[jumpToInvalid\]="true"/, file);
});

test('Hộp đổi giá: «chưa đổi gì» vẫn khoá nút (lỗi mức nhóm — không có ô để nhảy), đã đổi mà ô sai thì bấm được', () => {
  for (const file of ['product/pricing/product-pricing.component.html', 'service/pricing/service-pricing.component.html']) {
    assert.match(footerOf(file), /\[jumpToInvalid\]="!form\.errors"/, file);
  }
});

test('Hộp chọn phòng / ghi chú: vẽ lại trước khi lõi tìm ô lỗi (ct-select-for-api mang ng-invalid sau khi câu lỗi hiện)', () => {
  for (const file of ['room/blocks/room-connection-pick.component.ts', 'room/blocks/room-note-pick.component.ts']) {
    assert.match(raw(file), /beforeFocusInvalid\(\): void \{\s*this\.cdr\.detectChanges\(\);\s*\}/, file);
  }
});

test('Hộp sao chép khách: «Vẫn sao chép» là công tắc, không còn nhóm nút liền khối', () => {
  const html = raw('customer/copy/customer-copy.component.html');
  assert.doesNotMatch(html, /ct-choice-group/);
  assert.match(html, /<ct-slide-toggle \[ngModel\]="choiceOf\(row\) === 1"[\s\S]*?\(ngModelChange\)="setChoice\(row, \$event \? 1 : 0\)"/);
});
