// =============================================================================
// reservation-business-day.test.mjs — ĐỢT SỬA GỘP dev «chốt» 2026-12-04 (Reservation decisions #102): «NHẬT KÝ theo giờ thật, XỬ LÝ GIAO DỊCH theo NGÀY HỆ THỐNG» (lessons #34).
//   (1) A-233 (2026-12-26): giờ nghiệp vụ / giờ thực tế do MÁY CHỦ tính (test BE `ReservationTimeMarksTests`; util `time-marks` — `reservation-time-marks.test.mjs`); ở đây canh 6 hàm đọc đồng hồ máy trạm không quay lại.
//   (2) HÀM THUẦN `reservation.create.util.ts`: nightlyStockTip — tooltip «Trống từng đêm: 01/02: 3 · ▼02/02: 1» của cột «Còn trống» (mục 1).
//   (3) NỐI DÂY: hộp Check-in / Check-out / lô / Tạo đơn / Sửa đơn / khách dùng ngày hệ thống; tooltip cột «Còn trống» ở cả ba nhánh.
//   (4) CỔNG: mọi `new Date()` / `Date.now()` của tính năng Reservation phải nằm trong danh sách cho phép (ngày sinh, hạn hoàn tác, chống bấm đúp).
//   Giới hạn nói thẳng: KHÔNG dựng component Angular. Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR`.
//   Chạy: `node --test scripts/tests/reservation-business-day.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join, relative } from 'node:path';
import { loadTs, APP } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const t = (k, p) => (p ? `${k}:${JSON.stringify(p)}` : k);
let d;
let c;
const cleanups = [];

before(async () => {
  const dialog = await loadTs(join(DIR, 'reservation.dialog.util.ts'));
  d = dialog.mod;
  cleanups.push(dialog.cleanup);
  const create = await loadTs(join(DIR, 'reservation.create.util.ts'));
  c = create.mod;
  cleanups.push(create.cleanup);
});
after(() => cleanups.forEach((x) => x?.()));

// ─────────── (1) giờ nghiệp vụ: một nguồn là máy chủ ───────────

const REMOVED = ['businessStamp', 'businessNow', 'clockBehind', 'actualDefaultStamp', 'actualNow', 'actualMinStamp'];

test('A-233: 6 hàm tự đọc đồng hồ máy trạm đã xoá, không xuất hiện lại ở bất kỳ tệp .ts nào của FE phần mềm', () => {
  for (const name of REMOVED) assert.equal(d[name], undefined, `reservation.dialog.util còn xuất ${name}`);
  const declared = new RegExp(`(function\\s+|const\\s+|let\\s+)(${REMOVED.join('|')})\\b|(^|[^.\\w])(${REMOVED.join('|')})\\s*\\(`, 'm');
  const files = [...new Set([...tsFiles(join(APP, 'features')), ...tsFiles(DIR)])];
  assert.ok(files.length > 100, 'quét đúng thư mục features');
  assert.ok(declared.test('x = actualNow(a, b);') && declared.test('export function businessNow(') && !declared.test('this.marks.businessNow.slice(0, 16)'), 'bộ quét tự kiểm');
  const bad = files.filter((f) => declared.test(code(readFileSync(f, 'utf8')))).map((f) => relative(APP, f));
  assert.deepEqual(bad, [], `tệp khai / gọi lại hàm đọc đồng hồ máy trạm: ${bad.join(', ')}`);
});

test('Ghép ngày của mốc máy chủ + giờ người dùng; chặn trên / dưới theo mốc (không đọc đồng hồ)', () => {
  const actual = d.composeActual('2026-12-01T23:59', '23:50');
  assert.equal(actual, '2026-12-01T23:50');
  assert.equal(d.actualIssue(actual, '2026-12-01T23:59', '2026-12-01T00:00'), null);
  assert.equal(d.actualIssue('2026-12-02T00:05', '2026-12-01T23:59', '2026-12-01T00:00'), 'future', 'không sang ngày sau ngày hệ thống');
});

// ─────────── (2) tooltip số trống từng đêm ───────────

test('nightlyStockTip: «01/02: 3 · ▼02/02: 1», đêm ít trống nhất đánh dấu ▼; số âm hiện 0', () => {
  const tip = c.nightlyStockTip([{ night: '2026-02-01T00:00:00', available: 3 }, { night: '2026-02-02T00:00:00', available: 1 }, { night: '2026-02-03T00:00:00', available: -2 }], t);
  assert.equal(tip, 'reservation.create.nightlyTip:{"list":"01/02: 3 · 02/02: 1 · ▼03/02: 0"} (reservation.create.nightlyMark)');
  const two = c.nightlyStockTip([{ night: '2026-02-01', available: 3 }, { night: '2026-02-02', available: 1 }], t);
  assert.match(two, /01\/02: 3 · ▼02\/02: 1/);
});

test('nightlyStockTip: một đêm / mọi đêm bằng nhau ⇒ không đánh dấu; rỗng ⇒ chuỗi rỗng', () => {
  assert.equal(c.nightlyStockTip([{ night: '2026-02-01', available: 2 }], t), 'reservation.create.nightlyTip:{"list":"01/02: 2"}');
  assert.equal(c.nightlyStockTip([{ night: '2026-02-01', available: 2 }, { night: '2026-02-02', available: 2 }], t), 'reservation.create.nightlyTip:{"list":"01/02: 2 · 02/02: 2"}');
  assert.equal(c.nightlyStockTip([], t), '');
  assert.equal(c.nightlyStockTip(null, t), '');
});

test('nightlyStockTip: quá nhiều đêm ⇒ chỉ đêm thắt cổ chai + «… và n đêm khác»', () => {
  const nights = Array.from({ length: 20 }, (_, i) => ({ night: `2026-03-${String(i + 1).padStart(2, '0')}`, available: i === 7 || i === 12 ? 0 : 4 }));
  const tip = c.nightlyStockTip(nights, t, 14);
  assert.equal(tip, 'reservation.create.nightlyTip:{"list":"▼08/03: 0 · ▼13/03: 0 reservation.create.nightlyMore:{\\"n\\":18}"} (reservation.create.nightlyMark)');
});

// ─────────── (3) nối dây ───────────

test('Hộp Check-in / Check-out: chặn trên theo mốc MÁY CHỦ; tiêu đề khối hiện ngày hệ thống', () => {
  for (const [ts, html] of [['check-in/reservation-check-in-form.component.ts', 'check-in/reservation-check-in-form.component.html'], ['check-out/reservation-check-out-form.component.ts', 'check-out/reservation-check-out-form.component.html']]) {
    const src = code(raw(DIR, ts));
    assert.match(src, /this\.marks = receiveMarks\(this\.precheck\?\.timeMarks\);/, `${ts}: ghi mốc lúc nhận`);
    assert.match(src, /liveActualMax\(this\.marks\)/, `${ts}: chặn trên = mốc + thời gian trôi`);
    assert.ok(!/new Date\(\)/.test(src), `${ts}: không đọc đồng hồ máy trạm`);
    assert.match(code(raw(DIR, html)), /data-slot="business-day">\{\{ 'reservation\.dlg\.businessDay' \| translate: \{ day: actualDay \} \}\}/, `${html}: hiện ngày hệ thống cạnh ô giờ`);
  }
});

test('Lô Check-in / Check-out: ngày + giờ mặc định của giờ thực tế chung = mốc mặc định máy chủ; chú thích ô nêu ngày hệ thống (nhóm A: chú thích = labelTooltip, không [note])', () => {
  const src = code(raw(DIR, 'batch/reservation-batch-form.component.ts'));
  assert.match(src, /get actualDay\(\): string \{ return this\.marks\?\.actualDefault\.slice\(0, 10\) \?\? ''; \}/);
  assert.match(src, /get nowTime\(\): string \| null \{ return timeOfStamp\(this\.op === BATCH_OP\.CheckIn \? checkInDefaultOf\(this\.marks, this\.hourly\) : this\.marks\?\.actualDefault\); \}/);
  assert.match(src, /this\.marks = receiveMarks\(this\.context\?\.timeMarks\);/);
  const html = code(raw(DIR, 'batch/reservation-batch-form.component.html'));
  assert.equal((html.match(/\[labelTooltip\]="'reservation\.batch\.actual(In)?Note' \| translate: \{ day: actualDayText \}"/g) ?? []).length, 2, 'cả hai ô giờ (Check-out, Check-in) nêu ngày hệ thống');
});

test('Tạo đơn / Sửa đơn / khách: hạn tạm giữ + giờ vào / rời so theo mốc MÁY CHỦ; hộp đơn truyền mốc cho hộp khách', () => {
  const create = code(raw(DIR, 'create/reservation-create-form.component.ts'));
  assert.match(create, /holdUntilIssue\(this\.form\?\.get\('isHold'\)\?\.value, toStamp\(ctl\.value\), liveBusinessNow\(this\.marks\) \?\? ''\)/);
  assert.match(create, /firstCreateError\([^;]*liveBusinessNow\(this\.marks\) \?\? ''\)/);
  assert.match(create, /this\.marks = receiveMarks\(this\.context\?\.timeMarks\);/);
  const edit = code(raw(DIR, 'edit/reservation-edit-form.component.ts'));
  assert.match(edit, /this\.marks = receiveMarks\(context\.timeMarks\);/);
  assert.match(edit, /until < \(liveBusinessNow\(this\.marks\) \?\? ''\)/);
  const guest = code(raw(DIR, 'guest/reservation-guest-form.component.ts'));
  assert.match(guest, /const now = liveActualDefault\(data\.marks\);/);
  assert.match(guest, /guestTimeError\(this\.data\.room, checkIn, checkOut, liveActualMax\(this\.data\.marks\) \?\? '9999-12-31T23:59'\)/);
  const detail = code(raw(DIR, 'detail/reservation-detail.component.ts'));
  assert.match(detail, /this\.marks = receiveMarks\(dto\.timeMarks\);/);
  assert.match(detail, /marks: this\.marks,/);
});

test('Cột «Còn trống»: cả ba nhánh (vượt / hết / còn) nối tooltip số trống từng đêm; một đêm ⇒ không nối', () => {
  const html = code(raw(DIR, 'create/reservation-create-form.component.html'));
  assert.equal((html.match(/\+ nightlyTipOf\(row\)"/g) ?? []).length, 3);
  const ts = code(raw(DIR, 'create/reservation-create-form.component.ts'));
  assert.match(ts, /nightlyTipOf\(row: CreateRoomRowVm\): string \{\s*const nights = row\.stock\?\.nights \?\? \[\];\s*if \(nights\.length < 2\) return '';/);
});

// ─────────── (4) cổng chống tái phát ───────────

// `withFileTypes`: không `statSync` từng mục — tệp tạm của ca khác biến mất giữa chừng không làm đỏ oan.
function tsFiles(dir) {
  return readdirSync(dir, { withFileTypes: true }).flatMap((e) => {
    const full = join(dir, e.name);
    return e.isDirectory() ? tsFiles(full) : e.name.endsWith('.ts') ? [full] : [];
  });
}

test('CỔNG lessons #34: `new Date()` / `Date.now()` ở Reservation chỉ ở danh sách giờ-thật có lý do (mốc lưu trú lấy từ TimeMarks của máy chủ — A-233)', () => {
  const allowed = [
    /readonly today = new Date\(\);/,                                         // ngày sinh không sau hôm nay (dữ liệu cá nhân, không phải lưu trú)
    /const clock = toStamp\(new Date\(\)\)!;/,                                // như trên (ngày sinh)
    /Date\.now\(\)/,                                                          // chống bấm đúp (ms), không phải dữ liệu
  ];
  const problems = [];
  for (const file of tsFiles(DIR)) {
    const lines = code(readFileSync(file, 'utf8')).split('\n');
    lines.forEach((line, i) => {
      if (!/new Date\(\)|Date\.now\(\)/.test(line)) return;
      if (/Date\.now\(\)/.test(line) && !relative(DIR, file).replace(/\\/g, '/').startsWith('reservation.component.ts')) problems.push(`${relative(DIR, file)}:${i + 1} Date.now() ngoài danh sách`);
      else if (!allowed.some((r) => r.test(line))) problems.push(`${relative(DIR, file)}:${i + 1} ${line.trim().slice(0, 140)}`);
    });
  }
  assert.deepEqual(problems, [], 'mốc giờ nghiệp vụ lấy từ TimeMarks của máy chủ, không đọc đồng hồ máy trạm');
});
