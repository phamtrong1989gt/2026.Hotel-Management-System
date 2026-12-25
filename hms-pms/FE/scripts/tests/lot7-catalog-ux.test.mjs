// =============================================================================
// lot7-catalog-ux.test.mjs — canh lượt UI/UX đợt 7 (các màn danh mục còn lại), chỉ FE, không đổi nghiệp vụ:
//   (1) 10 hộp danh mục KHÔNG khoá nút Lưu bằng lỗi: chân hộp có [jumpToInvalid]; Partner có móc vẽ lại cho ô chọn gọi API;
//   (2) GuestClass: tiêu đề nhóm trong hộp theo khuôn h3.g-cluster (icon cùng dòng với chữ);
//   (3) cột Tên của các danh sách có độ rộng riêng và xuống dòng (cột Tên từng bị ép về ~0px); Partner / PartnerGroup không có cột «Khách sạn»;
//       HotelServiceBinding thu cột cho vừa khung 1366px (ẩn «Mã dịch vụ» mặc định).
//   Chạy: `node --test scripts/tests/lot7-catalog-ux.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
const read = (...p) => readFileSync(join(MAIN, ...p), 'utf8');

const TEN = ['advanced-note', 'booking-status', 'complaint-category', 'guest-class', 'measure-unit', 'partner', 'partner-group', 'payment-method', 'tax-and-service-charge', 'warehouse'];

test('10 hộp danh mục: chân hộp có [jumpToInvalid] (bấm Lưu khi còn ô lỗi ⇒ báo lỗi + nhảy tới ô lỗi đầu, nút không khoá mờ)', () => {
  for (const m of TEN) {
    const html = read(m, 'edit', `${m}-edit.component.html`);
    const footer = html.match(/<g-dialog-footer [^>]*\/>/)?.[0] ?? '';
    assert.ok(footer, `${m}: chân hộp`);
    assert.match(footer, /\[jumpToInvalid\]="true"/, `${m}: [jumpToInvalid]`);
    assert.match(footer, /\[closeAction\]="close\.bind\(this\)"/, `${m}: vẫn có closeAction`);
  }
});

test('Partner: ô «Nhóm nguồn khách» (ct-select-for-api) có móc beforeFocusInvalid ép vẽ lại để lõi thấy ng-invalid', () => {
  const ts = read('partner', 'edit', 'partner-edit.component.ts');
  assert.match(ts, /beforeFocusInvalid\(\): void \{\s*this\.cdr\.detectChanges\(\);\s*\}/);
});

test('GuestClass: tiêu đề nhóm trong hộp là h3.g-cluster có icon cùng dòng (không còn khuôn g-fg__head làm icon rớt dòng)', () => {
  const html = read('guest-class', 'edit', 'guest-class-edit.component.html');
  assert.doesNotMatch(html, /g-fg__head/);
  assert.equal([...html.matchAll(/<h3 class="g-h6 g-m-0 g-cluster"><mat-icon class="g-icon-baseline">\w+<\/mat-icon><span>\{\{ 'guest-class\.\w+' \| translate \}\}<\/span><\/h3>/g)].length, 2);
});

test('Cột Tên ở 5 danh sách: MỘT dòng, không độ rộng cố định (là cột nhận phần dư); Ngày tạo / Ngày sửa ẩn mặc định để cột Tên không bị ép', () => {
  // 2026-12-24 (review UX S9 + D13, dev chốt): bỏ width + wrap ở cột Tên (mỗi bản ghi một dòng, như Khu vực / Loại dịch vụ / Hình thức thanh toán);
  // rủi ro cũ «cột Tên bị ép về ~0px» giảm vì hai cột ngày nay ẩn mặc định — cần nhìn màn thật khi người dùng bật lại hai cột ngày.
  for (const m of ['guest-class', 'floor', 'room-type', 'partner', 'partner-group']) {
    const src = read(m, `${m}.component.ts`);
    const nameCol = /col\('name', \{[^\n]*/.exec(src)?.[0] ?? '';
    assert.ok(nameCol, `${m}: có cột Tên`);
    assert.doesNotMatch(nameCol, /width:|wrap: true/, `${m}: cột Tên không width / wrap`);
    assert.match(src, /col\('createdDate', \{[^}]*hidden: true/, `${m}: Ngày tạo ẩn mặc định`);
    assert.match(src, /col\('updatedDate', \{[^}]*hidden: true/, `${m}: Ngày sửa ẩn mặc định`);
  }
  // Ghi chú nâng cao: cột Tên CỐ Ý không đặt độ rộng — là cột nhận phần dư, mọi cột cố định thì cột nút bị giãn (dev 2026-12-10).
  assert.match(read('advanced-note', 'advanced-note.component.ts'), /col\('name', \{ cell: cellText\('strong', \{ wrap: true \}\)/);
  // GuestClass: câu Ghi chú dài (tới ~460px) xuống dòng trong cột 190px
  assert.match(read('guest-class', 'guest-class.component.ts'), /col\('note', \{ width: '190px', cell: cellText\(undefined, \{ wrap: true \}\), sortable: false \}\)/);
});

test('Partner / PartnerGroup: không có cột «Khách sạn» (một vai trò = một khách sạn — dev 2026-12-11)', () => {
  for (const m of ['partner', 'partner-group']) assert.doesNotMatch(read(m, `${m}.component.ts`), /col\('hotelName'/, m);
});

test('HotelServiceBinding: mã kỹ thuật ẩn mặc định, cột vừa khung (không cuộn ngang ở 1366px), một cột chữ không khai width để cột thao tác không giãn', () => {
  const ts = read('hotel-service-binding', 'hotel-service-binding.component.ts');
  assert.match(ts, /col\('bindingCode', \{ codeLength: 12, hidden: true,/);
  assert.match(ts, /col\('serviceCode', \{ width: '190px', hidden: true,/);
  assert.match(ts, /col\('consequence', \{ sortable: false,/, 'cột «Khi chưa gán» nhận phần dư');
  const widths = {};
  for (const m of ts.matchAll(/col\('(\w+)', \{[^}]*?width: '(\d+)px'(?![^}]*hidden: true)/g)) widths[m[1]] = +m[2];
  delete widths.serviceCode;
  const sum = Object.values(widths).reduce((a, b) => a + b, 0);
  // + STT (~55) + cột thao tác (~85) + phần còn lại cho «Khi chưa gán» (tối thiểu 180)
  assert.ok(sum + 55 + 85 + 180 <= 1090, `tổng cột ${sum + 320}px`);
});
