// =============================================================================
// shift-daycut.test.mjs — canh phần FE của F-10-07 (#26 đợt 2, A-126) ở báo cáo bàn giao (src/app/features/main/shift):
//   (1) hàm thuần `dayCutRow`: mốc thiếu ngày kinh doanh / người thực hiện (phong bì thiếu — R-10-07-6) hiện «Không rõ», không ô trắng (R-10-05-21);
//   (2) nối dây: bảng mốc dùng `dayCutRow` + khoá i18n `shift.cut.unknown` có ở vi / en; cột người thực hiện đọc `byText` (không đọc thẳng `cutByName` còn trống).
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `SHIFT_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/shift-daycut.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.SHIFT_FE_DIR || join(APP, 'features', 'main', 'shift');
let u;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'shift.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const fmtDate = (v) => `D(${v})`;
const fmtDateTime = (v) => `T(${v})`;

test('dayCutRow: đủ dữ liệu ⇒ ngày / giờ đã định dạng, tên người giữ nguyên', () => {
  const row = u.dayCutRow({ id: 1, businessDate: '2026-01-02', cutAt: '2026-01-02T23:15:00', cutByName: 'Lan' }, 'Không rõ', fmtDate, fmtDateTime);
  assert.equal(row.dateText, 'D(2026-01-02)');
  assert.equal(row.cutText, 'T(2026-01-02T23:15:00)');
  assert.equal(row.byText, 'Lan');
  assert.equal(row.id, 1);
});

test('dayCutRow: thiếu ngày kinh doanh / người thực hiện (kể cả chuỗi toàn khoảng trắng) ⇒ «Không rõ»', () => {
  const row = u.dayCutRow({ id: 2, businessDate: null, cutAt: '2026-01-02T23:15:00', cutByName: null }, 'Không rõ', fmtDate, fmtDateTime);
  assert.equal(row.dateText, 'Không rõ');
  assert.equal(row.byText, 'Không rõ');
  assert.equal(u.dayCutRow({ id: 3, businessDate: '2026-01-02', cutAt: 'x', cutByName: '   ' }, '?', fmtDate, fmtDateTime).byText, '?');
  // ngày định dạng ra rỗng (chuỗi hỏng) cũng là «không rõ»
  assert.equal(u.dayCutRow({ id: 4, businessDate: 'hong', cutAt: 'x', cutByName: 'A' }, '?', () => '', fmtDateTime).dateText, '?');
});

test('nối dây: bảng mốc của báo cáo dùng dayCutRow + cột byText; khoá shift.cut.unknown có ở vi / en', () => {
  const ts = readFileSync(join(DIR, 'report', 'shift-report.component.ts'), 'utf8');
  assert.match(ts, /dayCutRow\(c, unknown,/);
  assert.match(ts, /translate\.instant\('shift\.cut\.unknown'\)/);
  assert.match(ts, /\{ key: 'byText', label: 'shift\.cut\.by'/);
  assert.doesNotMatch(ts, /key: 'cutByName'/);
  for (const lang of ['vi', 'en']) {
    const json = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
    assert.ok(json.shift?.cut?.unknown, `thiếu shift.cut.unknown ở ${lang}.json`);
  }
});
