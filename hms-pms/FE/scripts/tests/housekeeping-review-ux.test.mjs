// =============================================================================
// housekeeping-review-ux.test.mjs — canh các thay đổi của «review UX độc lập» do dev chốt 2026-12-24 ở module Housekeeping (Buồng phòng):
//   (S1a) hộp «Đặt trạng thái cho N phòng», bước Kết quả: không cột «Lô», không tiền tố mã (ERR-*), mã lạ ⇒ một câu chung, câu «Tiếp tục» / lô kẹt / «từ chối» không lộ mã kỹ thuật;
//   (S4)  bảng kết quả `dense` + `[trackBy]` (khoá lô:dòng), STT liền qua trang (`sttOffset`);
//   (S6a) hộp «Cập nhật buồng phòng»: dòng Phòng · Loại · Khu · Tầng và dải «Cập nhật lần cuối» vẽ NGAY từ dòng lưới (`data.dto`), `patchDtoOnce`, nhãn ghi chú nâng cao là g-status (không g-badge tự dựng).
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn + khoá i18n, KHÔNG dựng component / xem trình duyệt.
//   Đột biến đã thử 2026-12-24 trên BẢN SAO ngoài git (đặt `HOUSEKEEPING_REVIEW_UX_DIR`; bản đối chứng xanh 7/7): thêm lại cột Lô · mã lạ trả mã thô · bỏ `dense` · bỏ `trackBy` · bỏ `patchDtoOnce` · `roomView` chỉ đọc `room` · g-badge · «ERR-DAY» vào chữ · bỏ nhánh «—» ⇒ mỗi đột biến làm ĐÚNG một ca ĐỎ. Chạy: `node --test scripts/tests/housekeeping-review-ux.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.HOUSEKEEPING_REVIEW_UX_DIR || join(APP, 'features', 'main', 'housekeeping');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));
const json = (name) => JSON.parse(readFileSync(join(DIR, 'i18n', name), 'utf8'));

const batch = read('batch', 'housekeeping-batch.component.ts');
const batchHtml = read('batch', 'housekeeping-batch.component.html');
const edit = read('edit', 'housekeeping-edit.component.ts');
const editHtml = read('edit', 'housekeeping-edit.component.html');
const vi = json('vi.json');
const en = json('en.json');

const leaves = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [[`${prefix}${k}`, v]]));
const batchText = (lang) => leaves(lang.housekeeping.batch).concat(leaves(lang.housekeeping.resultCode), leaves(lang.housekeeping.resume));

test('S1a: bảng kết quả không còn cột «Lô»; cột đầu là STT liền qua trang', () => {
  assert.doesNotMatch(batch, /batchNo'/);
  assert.doesNotMatch(batch, /colBatch/);
  assert.match(batch, /\{ key: 'stt', label: 'housekeeping\.batch\.colItemNo', type: 'stt', width: '5rem' \}/);
  assert.match(batch, /get sttOffset\(\): number \{ return this\.page \* HOUSEKEEPING_RESULT_PAGE; \}/);
  assert.equal('colBatch' in vi.housekeeping.batch, false);
  assert.equal('colBatch' in en.housekeeping.batch, false);
});

test('S1a: mã lạ ⇒ một câu chung, KHÔNG hiện mã thô', () => {
  assert.match(batch, /return text && text !== key \? text : this\.translate\.instant\('housekeeping\.resultCode\.unknown'\);/);
  assert.doesNotMatch(batch, /text !== key \? text : code;/);
  assert.equal(vi.housekeeping.resultCode.unknown, 'Chưa rõ lý do, thử lại sau');
  assert.ok(en.housekeeping.resultCode.unknown);
});

test('S1a: chữ trên hộp (vi + en) không lộ mã kỹ thuật ERR-* / «mã {{status}}»; câu lô kẹt gọn một câu', () => {
  for (const [lang, name] of [[vi, 'vi'], [en, 'en']]) {
    for (const [key, value] of batchText(lang)) {
      assert.doesNotMatch(String(value), /ERR-|\{\{\s*status\s*\}\}/, `${name}:${key}: «${value}»`);
    }
  }
  assert.equal(vi.housekeeping.batch.unstick, 'Thử lại phòng chưa xong');
  assert.equal(vi.housekeeping.batch.unstickHint, 'Kết quả chưa về sau vài phút. Bấm «Thử lại phòng chưa xong» để chạy tiếp.');
  assert.equal(vi.housekeeping.batch.refused, 'Máy chủ từ chối yêu cầu');
  assert.equal(vi.housekeeping.resultCode['ERR-STATE'], 'Trạng thái phòng đã bị người khác đổi');
  assert.equal(vi.housekeeping.resultCode['ERR-ROW'], 'Lỗi khi xử lý, thử lại được');
  assert.doesNotMatch(vi.housekeeping.resume.message, /\(ERR/);
});

test('S4: bảng kết quả dense + trackBy theo lô:dòng + sttOffset', () => {
  assert.match(batchHtml, /<g-simple-table \[columns\]="columns" \[rows\]="pageRows" dense \[trackBy\]="trackRow" \[sttOffset\]="sttOffset"/);
  assert.match(batch, /readonly trackRow = \(_index: number, row: HousekeepingBatchItemDTO\): string => `\$\{row\.batchNo\}:\$\{row\.itemNo\}`;/);
});

test('S6a: hộp Cập nhật buồng phòng đổ dto một lần và vẽ dòng Phòng · Loại · Khu · Tầng ngay từ dòng lưới', () => {
  assert.match(edit, /protected override readonly patchDtoOnce = true;/);
  assert.match(edit, /get roomView\(\): HousekeepingRoomDTO \| null \{ return this\.room \?\? this\.data\?\.dto \?\? null; \}/);
  assert.match(editHtml, /@if \(roomView; as view\) \{\s*<p class="g-field__note"><strong>\{\{ 'housekeeping\.roomTitle' \| translate: \{ code: view\.code \} \}\}<\/strong> · \{\{ view\.roomTypeName \}\} · \{\{ view\.zoneName \}\} · \{\{ view\.floorName \}\}/);
  assert.doesNotMatch(editHtml, /@if \(room\)/);
});

test('S6a: dải «Cập nhật lần cuối» luôn vẽ (chưa có ⇒ «—»); nhãn ghi chú nâng cao là g-status, không g-badge', () => {
  assert.match(editHtml, /@if \(roomView\?\.housekeepingUpdatedAt\) \{[\s\S]*?housekeeping\.lastUpdated' \| translate[\s\S]*?\} @else \{\s*\{\{ 'housekeeping\.lastUpdatedNone' \| translate \}\}/);
  assert.doesNotMatch(editHtml, /@if \(room\?\.housekeepingUpdatedAt\)/);
  assert.doesNotMatch(editHtml, /g-badge/);
  assert.match(editHtml, /<span class="g-status g-status--sm"><mat-icon aria-hidden="true">sell<\/mat-icon>\{\{ name \}\}<\/span>/);   // UL25: g-status có icon
  assert.equal(vi.housekeeping.lastUpdatedNone, 'Cập nhật lần cuối: —');
  assert.equal(en.housekeeping.lastUpdatedNone, 'Last updated: —');
});

test('i18n: vi và en cùng bộ khoá ở nhánh batch / resultCode / resume / lastUpdated*', () => {
  const keys = (lang) => batchText(lang).map(([k]) => k).sort();
  assert.deepEqual(keys(en), keys(vi));
});
