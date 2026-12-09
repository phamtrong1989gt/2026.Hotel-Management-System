// service-type-wiring.test.mjs — khoá các quyết định trình bày của hộp «Loại dịch vụ» (đọc mã nguồn, không dựng Angular).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const read = (name) => readFileSync(fileURLToPath(new URL(`../../src/app/features/main/service-type/edit/${name}`, import.meta.url)), 'utf8');
const html = read('service-type-edit.component.html').replace(/<!--[\s\S]*?-->/g, '');
const ts = read('service-type-edit.component.ts');

test('Dễ nhập (dev 2026-12-09): Bản chất / Gắn phòng là nút chọn tròn một lần bấm; Loại thanh toán là ô chọn chỉ khi Thanh toán; không dùng nhóm nút liền khối', () => {
  assert.match(html, /<ct-field type="radio" \[options\]="controlOptions\.nature"/);
  assert.match(html, /<ct-field type="radio" \[options\]="controlOptions\.requireRoom" \[dataSource\]="requireRoomOptions"/);
  assert.match(html, /@if \(isPayment\) \{\s*<ct-field type="select" class="g-col-full" \[options\]="controlOptions\.paymentKind"/);
  assert.ok(!html.includes('type="choice"'));
});

test('Chú giải nhóm «Bản chất» là MỘT dòng luôn hiện (lý do khoá hoặc giải thích Gắn phòng) ⇒ hộp không đổi chiều cao khi đếm tham chiếu xong', () => {
  assert.equal((html.match(/<p class="g-field__note">\{\{ natureNote \}\}&nbsp;<\/p>/g) ?? []).length, 1, '`&nbsp;` giữ chiều cao dòng khi chú giải đang rỗng');
  assert.ok(!html.includes('lockNote'), 'không còn khối hiện / ẩn theo trạng thái khoá');
  assert.match(ts, /if \(this\.lockState === 'loading'\) return '';/, 'đang đếm thì chưa hiện câu nào, tránh đổi chữ chớp nhoáng');
});

test('Mã chỉ nhập khi Thêm: hộp Sửa khoá ô Mã (dev 2026-12-09)', () => {
  assert.match(ts, /if \(this\.isEdit\) \{[\s\S]{0,300}this\.form\.get\('code'\)\?\.disable/);
});
