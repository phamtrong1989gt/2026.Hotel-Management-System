// =============================================================================
// hotel-logo-image-wiring.test.mjs — canh NỐI DÂY ô «Logo» của hộp khách sạn (F-02-01 R-02-01-9, Hotel decisions #29): ô chọn ảnh của lõi (`g-image-picker`) ghi vào control `logoImage`
// (ảnh nhúng PNG / JPEG), đường dẫn CŨ `logo` còn là control ẩn (PUT toàn phần: không làm mất giá trị đang lưu), ảnh loại khác bị trả về ngay kèm câu báo ở chính ô chọn ảnh, i18n vi + en đủ khoá.
//   Hàm THUẦN (payload, loại ảnh nhận) đã có test hành vi ở hotel-payload.util.test.mjs; tệp này soi PHẦN NỐI DÂY của component (không dựng Angular) — mỗi ca có đột biến chứng minh bắt được (lessons #3).
//   Giới hạn nói thẳng: KHÔNG dựng hộp / không chọn tệp thật (việc của ui-snap). Đột biến: đặt HOTEL_EDIT_DIR trỏ tới BẢN SAO thư mục `features/main/hotel` ngoài cây git.
//   Chạy: `node --test scripts/tests/hotel-logo-image-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.HOTEL_EDIT_DIR || join(APP, 'features', 'main', 'hotel');
const raw = (...p) => readFileSync(join(...p), 'utf8').replace(/\r\n/g, '\n');
// Bỏ chú thích để chỉ soi MÃ.
const code = (text) => text.replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const html = raw(DIR, 'edit', 'hotel-edit.component.html').replace(/<!--[\s\S]*?-->/g, '');
const edit = code(raw(DIR, 'edit', 'hotel-edit.component.ts'));
const i18n = (lang) => JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).hotel;

test('ô Logo là g-image-picker nối control logoImage, nằm trong thẻ «Công ty và báo cáo»; KHÔNG còn ô chữ đường dẫn', () => {
  const company = /<ng-template \[gSection\]="sec\.company">[\s\S]*?<\/ng-template>/.exec(html)?.[0] ?? '';
  assert.ok(company, 'không tìm thấy thẻ Công ty và báo cáo');
  assert.match(company, /<g-image-picker\b[^>]*\[control\]="logoImageControl"/, 'ô chọn ảnh phải nối control logoImage');
  assert.match(company, /<g-image-picker\b[^>]*\[label\]="'hotel\.logoImage' \| translate"/);
  assert.match(company, /<g-image-picker\b[^>]*\[hint\]="'hotel\.note\.logoImage' \| translate"/);
  assert.doesNotMatch(html, /controlOptions\.logo\b/, 'không còn ô chữ nhập đường dẫn logo');
  assert.equal((html.match(/<g-image-picker\b/g) ?? []).length, 1, 'đúng MỘT ô chọn ảnh');
});

test('component: nhập GImagePickerComponent; form có control `logo` (cũ, ẩn) VÀ `logoImage`; thẻ công ty tính theo logoImage', () => {
  assert.match(edit, /import \{ GImagePickerComponent \} from '@ui\/pickers\/g-image-picker\/g-image-picker\.component';/);
  assert.match(edit, /imports: \[[^\]]*GImagePickerComponent[^\]]*\]/);
  assert.match(edit, /\blogo: \[null, \[Validators\.maxLength\(200\)\]\],/, 'control đường dẫn cũ phải còn để nạp rồi gửi lại');
  assert.match(edit, /\blogoImage: \[null\],/);
  assert.match(edit, /\['companyName', 'companyReportTitle1', 'companyReportTitle2', 'logoImage'\]/);
  assert.match(edit, /get logoImageControl\(\): FormControl \{\s*return this\.form\.get\('logoImage'\) as FormControl;\s*\}/);
});

test('ảnh loại khác PNG / JPEG bị trả về ảnh trước ngay khi ghi, kèm câu báo của chính ô chọn ảnh; hàm được gọi ở constructor', () => {
  const method = /private rejectUnsupportedLogo\(\): void \{[\s\S]*?\n  \}/.exec(edit)?.[0] ?? '';
  assert.ok(method, 'không tìm thấy rejectUnsupportedLogo');
  assert.match(method, /isSupportedLogoImage\(value\)/);
  assert.match(method, /control\.setValue\(accepted, \{ emitEvent: false \}\)/, 'phải trả ô về ảnh hợp lệ trước đó, không phát sự kiện (tránh vòng lặp)');
  assert.match(method, /picker\.error = 'hotel\.logoImageType'/);
  assert.match(edit, /this\.channelForm = this\.fb\.group\(\{ channelSyncEnabled: \[false\] \}\);\s*this\.rejectUnsupportedLogo\(\);/, 'phải gọi trong constructor sau khi form dựng xong');
  assert.match(edit, /import \{[^}]*\bisSupportedLogoImage\b[^}]*\} from '\.\.\/hotel-payload\.util';/);
});

test('i18n vi + en đủ khoá: nhãn, ghi chú (PNG / JPG, ≈ 75 KB), câu loại ảnh; không lộ mã kỹ thuật; khoá ghi chú cũ đã bỏ', () => {
  for (const lang of ['vi', 'en']) {
    const t = i18n(lang);
    assert.ok(t.logoImage, `${lang}: thiếu hotel.logoImage`);
    assert.ok(t.logoImageType, `${lang}: thiếu hotel.logoImageType`);
    const note = t.note?.logoImage ?? '';
    assert.match(note, /PNG/, `${lang}: ghi chú phải nêu PNG`);
    assert.match(note, /JPG/, `${lang}: ghi chú phải nêu JPG`);
    assert.match(note, /75 KB/, `${lang}: ghi chú phải nêu cỡ ≈ 75 KB`);
    assert.equal(t.note?.logo, undefined, `${lang}: ghi chú «đường dẫn ảnh» cũ phải bỏ`);
    for (const text of [t.logoImage, t.logoImageType, note]) assert.doesNotMatch(text, /base64|data:image|MIME|[A-Z]{2,}_[A-Z_]{2,}/, `${lang}: không hiện mã kỹ thuật: ${text}`);
  }
});

test('model: logoImage có ở DTO / lệnh form / giá trị form / payload gốc', () => {
  const model = code(raw(DIR, 'hotel.model.ts'));
  assert.equal((model.match(/\blogoImage\??: string \| null;/g) ?? []).length, 4, 'DTO + HotelCommand + HotelFormValue + HotelPayloadBase');
});
