// =============================================================================
// reservation-business-day.test.mjs — ĐỢT SỬA GỘP dev «chốt» 2026-12-04 (Reservation decisions #102): «NHẬT KÝ theo giờ thật, XỬ LÝ GIAO DỊCH theo NGÀY HỆ THỐNG» (lessons #34).
//   (1) HÀM THUẦN `reservation.dialog.util.ts`: businessStamp (ngày hệ thống + giờ hiện tại) · businessNow («bây giờ» để so — ngày đồng hồ đã qua ngày hệ thống ⇒ 23:59 của ngày đó).
//   (2) HÀM THUẦN `reservation.create.util.ts`: nightlyStockTip — tooltip «Trống từng đêm: 01/02: 3 · ▼02/02: 1» của cột «Còn trống» (mục 1).
//   (3) NỐI DÂY: hộp Check-in / Check-out / lô / Tạo đơn / Sửa đơn / khách dùng ngày hệ thống; tooltip cột «Còn trống» ở cả ba nhánh.
//   (4) CỔNG: mọi `new Date()` / `Date.now()` của tính năng Reservation phải nằm trong danh sách cho phép (đầu vào của businessNow / businessStamp, ngày sinh, hạn hoàn tác, chống bấm đúp).
//   Giới hạn nói thẳng: KHÔNG dựng component Angular. Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR`.
//   Chạy: `node --test scripts/tests/reservation-business-day.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, statSync } from 'node:fs';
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

// ─────────── (1) giờ nghiệp vụ ───────────

test('businessStamp: NGÀY HỆ THỐNG + giờ hiện tại (dev: hệ thống 01/12, đồng hồ 04/12 15:30 ⇒ 01/12 15:30); chưa biết ngày hệ thống ⇒ giờ máy khách', () => {
  const clock = new Date(2026, 11, 4, 15, 30, 20);
  assert.equal(d.businessStamp('2026-12-01T00:00:00', clock), '2026-12-01T15:30');
  assert.equal(d.businessStamp('2026-12-04', clock), '2026-12-04T15:30', 'cùng ngày ⇒ = giờ thật');
  assert.equal(d.businessStamp(null, clock), '2026-12-04T15:30');
  assert.equal(d.businessStamp('rác', clock), '2026-12-04T15:30');
});

test('businessNow: ngày đồng hồ đã QUA ngày hệ thống ⇒ 23:59 của ngày hệ thống; cùng ngày ⇒ giờ hiện tại (cùng luật máy chủ BusinessNow)', () => {
  assert.equal(d.businessNow('2026-12-01', new Date(2026, 11, 4, 15, 30)), '2026-12-01T23:59');
  assert.equal(d.businessNow('2026-12-01', new Date(2026, 11, 1, 10, 5)), '2026-12-01T10:05');
  assert.equal(d.businessNow('2026-12-02', new Date(2026, 11, 1, 10, 5)), '2026-12-02T10:05', 'ngày hệ thống đi trước (bất thường) ⇒ ngày hệ thống + giờ');
  assert.equal(d.businessNow(undefined, new Date(2026, 11, 1, 10, 5)), '2026-12-01T10:05');
});

test('#102 mục 7 — Check-in muộn qua nửa đêm: khách đến 23:50, 00:10 (đồng hồ sang ngày) mới bấm ⇒ ngày = ngày hệ thống, sửa về 23:50 KHÔNG bị chặn «sau hiện tại»', () => {
  const clock = new Date(2026, 11, 2, 0, 10);
  const sys = '2026-12-01';
  assert.equal(d.businessStamp(sys, clock), '2026-12-01T00:10', 'mặc định: ngày hệ thống 01/12');
  const actual = d.composeActual(d.businessStamp(sys, clock), '23:50');
  assert.equal(actual, '2026-12-01T23:50');
  assert.equal(d.actualIssue(actual, d.businessNow(sys, clock), `${sys}T00:00`), null);
  assert.equal(d.actualIssue('2026-12-02T00:05', d.businessNow(sys, clock), `${sys}T00:00`), 'future', 'không sang ngày sau ngày hệ thống');
});

// ─────────── (1b) giờ THỰC TẾ khi đồng hồ CHƯA tới ngày hệ thống (lỗi 6, dev 2026-12-11) ───────────

test('Lỗi 6: đồng hồ 11/12 22:00, ngày hệ thống 12/12 ⇒ giờ thực tế = đồng hồ thật (không ghép ngày hệ thống thành giờ tương lai); chặn dưới 00:00 ngày thật; hạn tạm giữ giữ nguyên', () => {
  const clock = new Date(2026, 11, 11, 22, 0);
  const sys = '2026-12-12T00:00:00';
  assert.equal(d.clockBehind(sys, clock), true);
  assert.equal(d.actualDefaultStamp(sys, clock), '2026-12-11T22:00');
  assert.equal(d.actualNow(sys, clock), '2026-12-11T22:00');
  assert.equal(d.actualMinStamp(sys, clock), '2026-12-11T00:00');
  assert.equal(d.actualIssue(d.composeActual(d.actualDefaultStamp(sys, clock), '21:00'), d.actualNow(sys, clock), d.actualMinStamp(sys, clock)), null);
  assert.equal(d.actualIssue(d.composeActual(d.actualDefaultStamp(sys, clock), '23:00'), d.actualNow(sys, clock), d.actualMinStamp(sys, clock)), 'future');
  assert.equal(d.businessStamp(sys, clock), '2026-12-12T22:00', 'hạn tạm giữ vẫn theo ngày hệ thống');
});

test('Giờ THỰC TẾ khi đồng hồ bằng / đã qua ngày hệ thống: y như decisions #102 (businessStamp / businessNow, chặn dưới 00:00 ngày hệ thống)', () => {
  const sys = '2026-12-01';
  for (const clock of [new Date(2026, 11, 1, 10, 5), new Date(2026, 11, 4, 15, 30)]) {
    assert.equal(d.clockBehind(sys, clock), false);
    assert.equal(d.actualDefaultStamp(sys, clock), d.businessStamp(sys, clock));
    assert.equal(d.actualNow(sys, clock), d.businessNow(sys, clock));
    assert.equal(d.actualMinStamp(sys, clock), '2026-12-01T00:00');
  }
  assert.equal(d.actualMinStamp(null, new Date(2026, 11, 1)), null);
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

test('Hộp Check-in / Check-out: «bây giờ» theo NGÀY HỆ THỐNG (businessNow của precheck.systemDate); tiêu đề khối hiện ngày hệ thống', () => {
  for (const [ts, html] of [['check-in/reservation-check-in-form.component.ts', 'check-in/reservation-check-in-form.component.html'], ['check-out/reservation-check-out-form.component.ts', 'check-out/reservation-check-out-form.component.html']]) {
    const src = code(raw(DIR, ts));
    assert.match(src, /private get nowStamp\(\)[\s\S]{0,200}actualNow\(this\.precheck\?\.systemDate, new Date\(\)\)/, `${ts}: nowStamp theo ngày hệ thống / đồng hồ thật khi chưa tới ngày hệ thống`);
    assert.ok(!/toStamp\(new Date\(\)\)/.test(src), `${ts}: không còn ngày đồng hồ`);
    assert.match(code(raw(DIR, html)), /data-slot="business-day">\{\{ 'reservation\.dlg\.businessDay' \| translate: \{ day: actualDay \} \}\}/, `${html}: hiện ngày hệ thống cạnh ô giờ`);
  }
});

test('Lô Check-in / Check-out: ngày + giờ mặc định của giờ thực tế chung theo NGÀY HỆ THỐNG; chú thích ô nêu ngày hệ thống (nhóm A: chú thích = labelTooltip, không [note])', () => {
  const src = code(raw(DIR, 'batch/reservation-batch-form.component.ts'));
  assert.match(src, /get actualDay\(\): string \{ return actualDefaultStamp\(this\.context\?\.systemDate \?\? null, new Date\(\)\)\.slice\(0, 10\); \}/);
  assert.match(src, /get nowTime\(\): string \{ return actualDefaultStamp\(this\.context\?\.systemDate \?\? null, new Date\(\)\)\.slice\(11, 16\); \}/);
  const html = code(raw(DIR, 'batch/reservation-batch-form.component.html'));
  assert.equal((html.match(/\[labelTooltip\]="'reservation\.batch\.actual(In)?Note' \| translate: \{ day: actualDayText \}"/g) ?? []).length, 2, 'cả hai ô giờ (Check-out, Check-in) nêu ngày hệ thống');
});

test('Tạo đơn / Sửa đơn / khách: hạn tạm giữ + giờ vào / rời so theo NGÀY HỆ THỐNG; hộp đơn truyền ngày hệ thống cho hộp khách', () => {
  const create = code(raw(DIR, 'create/reservation-create-form.component.ts'));
  assert.match(create, /holdUntilIssue\(this\.form\?\.get\('isHold'\)\?\.value, toStamp\(ctl\.value\), businessNow\(this\.context\?\.systemDate, new Date\(\)\)\)/);
  assert.match(create, /firstCreateError\([^;]*businessNow\(this\.context\?\.systemDate, new Date\(\)\)\)/);
  assert.match(code(raw(DIR, 'edit/reservation-edit-form.component.ts')), /until < businessNow\(this\.context\?\.systemDate, new Date\(\)\)/);
  const guest = code(raw(DIR, 'guest/reservation-guest-form.component.ts'));
  assert.match(guest, /const now = actualDefaultStamp\(data\.systemDate, new Date\(\)\);/);
  assert.match(guest, /guestTimeError\(this\.data\.room, checkIn, checkOut, actualNow\(this\.data\.systemDate, new Date\(\)\)\)/);
  assert.match(code(raw(DIR, 'detail/reservation-detail.component.ts')), /systemDate: this\.grid\?\.systemDate \?\? this\.systemDate,/);
});

test('Cột «Còn trống»: cả ba nhánh (vượt / hết / còn) nối tooltip số trống từng đêm; một đêm ⇒ không nối', () => {
  const html = code(raw(DIR, 'create/reservation-create-form.component.html'));
  assert.equal((html.match(/\+ nightlyTipOf\(row\)"/g) ?? []).length, 3);
  const ts = code(raw(DIR, 'create/reservation-create-form.component.ts'));
  assert.match(ts, /nightlyTipOf\(row: CreateRoomRowVm\): string \{\s*const nights = row\.stock\?\.nights \?\? \[\];\s*if \(nights\.length < 2\) return '';/);
});

// ─────────── (4) cổng chống tái phát ───────────

function tsFiles(dir) {
  return readdirSync(dir).flatMap((name) => {
    const full = join(dir, name);
    return statSync(full).isDirectory() ? tsFiles(full) : name.endsWith('.ts') ? [full] : [];
  });
}

test('CỔNG lessons #34: `new Date()` / `Date.now()` ở Reservation chỉ làm ĐẦU VÀO của businessNow / businessStamp, hoặc thuộc danh sách giờ-thật có lý do', () => {
  const allowed = [
    /(actualNow|actualDefaultStamp|actualMinStamp|clockBehind)\([^;]*new Date\(\)\)/,   // giờ THỰC TẾ (dev 2026-12-11): đồng hồ thật khi chưa tới ngày hệ thống
    /business(Now|Stamp)\([^;]*new Date\(\)\)/,                              // ngày hệ thống + giờ hiện tại của máy khách
    /readonly today = new Date\(\);/,                                         // ngày sinh không sau hôm nay (dữ liệu cá nhân, không phải lưu trú)
    /const clock = toStamp\(new Date\(\)\)!;/,                                // như trên (ngày sinh)
    /undoDeadline\([^;]*new Date\(\)\)/,                                      // hạn hoàn tác so StatusChangedAt (giờ thật cả hai phía — CF-48)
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
  assert.deepEqual(problems, [], 'ngày nghiệp vụ lấy từ ngày hệ thống (businessNow / businessStamp), không lấy ngày đồng hồ');
});
