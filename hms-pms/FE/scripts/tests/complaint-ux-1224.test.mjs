// =============================================================================
// complaint-ux-1224.test.mjs — canh các sửa của «dev chốt review UX 2026-12-24» cho Khiếu nại #43 (features/main/complaint) và Loại khiếu nại #42 (features/main/complaint-category):
//   S1b không đưa mã nội bộ lên màn: Folio của giao dịch hiện MÃ PHÒNG (không «phòng-đơn #12»), người tạo / người nhận xử lý thiếu tên hiện «—» (không «#id»), câu xác nhận gắn đền bù dùng TÊN DỊCH VỤ;
//   S4 bảng chọn giao dịch trong hộp «Gắn đền bù» có `trackBy`;  S10c nút «Xác nhận gắn…» xám có tooltip «Chọn một giao dịch trước»;  S10d hộp «Ngừng sử dụng?» nút «Huỷ» (không «Từ chối»);
//   D13 Loại khiếu nại: chữ trạng thái «Sử dụng / Ngừng sử dụng», ẩn «Ngày tạo / Ngày sửa» mặc định, «Lịch sử» là nút thẳng trên hàng;  S11 chính tả «Xoá / Huỷ».
// Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt — hàm thuần chạy thật, phần nối dây đọc chuỗi mã.
// Đột biến thử trên BẢN SAO ngoài cây git: `COMPLAINT_UX_DIR` (thư mục module khiếu nại; bản sao giữ `../../shared`), `COMPLAINT_CATEGORY_UX_DIR`.
// Chạy: `node --test scripts/tests/complaint-ux-1224.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.COMPLAINT_UX_DIR || join(APP, 'features', 'main', 'complaint');
const CAT = process.env.COMPLAINT_CATEGORY_UX_DIR || join(APP, 'features', 'main', 'complaint-category');
// Bỏ chú thích để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const src = (rel) => code(readFileSync(join(DIR, rel), 'utf8'));
const catSrc = (rel) => code(readFileSync(join(CAT, rel), 'utf8'));
const json = (dir, l, ns) => JSON.parse(readFileSync(join(dir, 'i18n', `${l}.json`), 'utf8'))[ns];

let u;
const cleanups = [];

before(async () => {
  const a = await loadTs(join(DIR, 'complaint.util.ts'));
  u = a.mod;
  cleanups.push(a.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const rooms = [{ reservationRoomId: 12, roomId: 5, roomCode: '101', status: 4 }, { reservationRoomId: 13, roomId: 6, roomCode: null, status: 4 }];

// ── S1b ────────────────────────────────────────────────────────────────────
test('S1b: Folio của giao dịch hiện MÃ PHÒNG; không tra được mã ⇒ câu chung (không lộ Id phòng-đơn); Sổ quỹ chung giữ nguyên', () => {
  assert.equal(u.folioRoomCode(rooms, 12), '101');
  assert.equal(u.folioRoomCode(rooms, 13), null, 'phòng chưa có mã');
  assert.equal(u.folioRoomCode(rooms, 99), null, 'không có trong danh sách phòng của đơn');
  assert.equal(u.folioRoomCode(rooms, 0), null);
  assert.equal(u.folioRoomCode(null, 12), null);
  assert.deepEqual(u.folioLabel({ folioReservationRoomId: 12, page: 2 }, rooms), { key: 'complaint.tx.folioRoom', params: { room: '101', page: 2 } });
  assert.deepEqual(u.folioLabel({ folioReservationRoomId: 99, page: 1 }, rooms), { key: 'complaint.tx.folioRoomOther', params: { page: 1 } });
  assert.deepEqual(u.folioLabel({ folioReservationRoomId: null, page: 3 }, rooms), { key: 'complaint.tx.folioMain', params: { page: 3 } });
  assert.deepEqual(u.folioLabel({ folioReservationRoomId: 0, page: 3 }, rooms), { key: 'complaint.tx.folioMain', params: { page: 3 } });
});

test('S1b nối dây: nhãn Folio dùng folioLabel (chi tiết + hộp gắn); người tạo / người xử lý trống ⇒ «—», KHÔNG «#id»; câu xác nhận có tên dịch vụ', () => {
  assert.match(src('detail/complaint-detail.component.ts'), /folioLabel\(x, rooms\)/);
  const link = src('link/complaint-link-form.component.ts');
  assert.match(link, /folioLabel\(x, this\.data\.complaint\.rooms\)/);
  assert.match(link, /service: chosen\?\.serviceName \|\| '—'/);
  assert.doesNotMatch(link, /'#'\s*\+|`#\$\{/, 'hộp gắn không còn «#id»');
  const cell = src('parts/complaint-list-cell.component.ts');
  assert.doesNotMatch(cell, /'#'\s*\+|`#\$\{/, 'ô danh sách không còn «#id»');
  assert.match(cell, /\?\? '—'|\|\| '—'/);
  for (const l of ['vi', 'en']) {
    const tx = json(DIR, l, 'complaint').tx;
    assert.doesNotMatch(tx.folioRoom, /\{\{id\}\}/, `folioRoom ${l}`);
    assert.match(tx.folioRoom, /\{\{room\}\}/, `folioRoom ${l}`);
    assert.ok(tx.folioRoomOther, `folioRoomOther ${l}`);
  }
});

// ── S4 · S10c ──────────────────────────────────────────────────────────────
test('S4 / S10c: bảng chọn giao dịch dense + `[trackBy]`; nút «Xác nhận gắn…» xám có tooltip lý do «Chọn một giao dịch trước»', () => {
  const html = src('link/complaint-link-form.component.html');
  assert.match(html, /<g-simple-table [^>]*\bdense\b[^>]*\[trackBy\]="trackRow"/);
  assert.match(html, /\[attr\.title\]="saveHintKey \? \(saveHintKey \| translate\) : null"/);
  const ts = src('link/complaint-link-form.component.ts');
  assert.match(ts, /get saveHintKey\(\): string \| null \{/);
  assert.match(ts, /'complaint\.link\.chooseFirst'/);
  assert.equal(json(DIR, 'vi', 'complaint').link.chooseFirst, 'Chọn một giao dịch trước');
  assert.ok(json(DIR, 'en', 'complaint').link.chooseFirst);
});

// ── S10d · D13 ─────────────────────────────────────────────────────────────
test('S10d: hộp «Ngừng sử dụng?» nút huỷ là «Huỷ» (không «Từ chối»)', () => {
  const vi = json(CAT, 'vi', 'complaint-category');
  const en = json(CAT, 'en', 'complaint-category');
  assert.equal(vi.confirm.deactivate.cancel, 'Huỷ');
  assert.equal(vi.confirm.deactivateBulk.cancel, 'Huỷ');
  assert.equal(en.confirm.deactivate.cancel, 'Cancel');
  assert.equal(en.confirm.deactivateBulk.cancel, 'Cancel');
});

test('D13: Loại khiếu nại — pill «Sử dụng / Ngừng sử dụng» của lõi, chip cùng chữ, ẩn Ngày tạo / Ngày sửa, «Lịch sử» nút thẳng trên hàng', () => {
  const ts = catSrc('complaint-category.component.ts');
  assert.match(ts, /col\('status', \{ cell: cellBoolPillPreset\('inUse', 'success', 'muted'\)/);
  assert.match(ts, /col\('createdDate', \{ width: '150px', hidden: true, cell: cellCreatedDate\(\) \}\)/);
  assert.match(ts, /col\('updatedDate', \{ width: '150px', hidden: true, cell: cellUpdatedDate\(\) \}\)/);
  assert.match(ts, /\{ \.\.\.this\.historyRowAction, out: true \}/);
  assert.match(ts, /complaint-category\.chipOn/);
  assert.match(ts, /complaint-category\.chipOff/);
  assert.equal(json(CAT, 'vi', 'complaint-category').chipOn, 'Sử dụng');
  assert.equal(json(CAT, 'vi', 'complaint-category').chipOff, 'Ngừng sử dụng');
});

// ── S11 ────────────────────────────────────────────────────────────────────
test('S11: chính tả «Xoá / Huỷ» ở bản dịch tiếng Việt của Khiếu nại và Loại khiếu nại', () => {
  for (const dir of [DIR, CAT]) assert.doesNotMatch(readFileSync(join(dir, 'i18n', 'vi.json'), 'utf8'), /[Xx]óa|[Hh]ủy/, dir);
});
