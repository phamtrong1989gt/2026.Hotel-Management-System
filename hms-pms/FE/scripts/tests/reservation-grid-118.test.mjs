// =============================================================================
// reservation-grid-118.test.mjs — đợt #118 Reservation (dev CHỐT 2026-12-06 «chốt theo mặc định» — decisions #118; ui-design-detail.md «v2.20 — #118»):
//   lưới «Phòng & giá» của hộp Chi tiết đơn MẶC ĐỊNH chỉ hiện ĐÊM CỦA NGÀY HỆ THỐNG; «Xem tất cả lược đồ giá» ⇄ «Chỉ xem hôm nay»; «Sửa giá» CHỈ ở chế độ xem tất cả;
//   ngày hệ thống ngoài kỳ lưu trú ⇒ đêm gần nhất + chú thích; mỗi lần mở hộp = «hôm nay» (không nhớ); nạp lại giữ chế độ. BE KHÔNG đổi.
//   Hành vi thật: hàm THUẦN `shownNights` / `nightsView` / `legendKeys(only)` / `roomToolbarPlan`. Nối dây: đọc mã nguồn component (KHÔNG dựng Angular — nói thẳng).
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module bản sao). Chạy: `node --test scripts/tests/reservation-grid-118.test.mjs` (ở FE/).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, statSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const i18n = (lang) => JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation;
const html = () => code(raw(DIR, 'detail', 'reservation-detail.component.html'));
const ts = () => code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
const body = (src, start, end) => src.slice(src.indexOf(start), src.indexOf(end, src.indexOf(start) + start.length));
/** Mọi tệp .ts / .html của feature (trừ i18n) — để đếm điểm vào `startEdit`. */
const featureFiles = (dir = DIR, acc = []) => {
  for (const name of readdirSync(dir)) {
    const p = join(dir, name);
    if (statSync(p).isDirectory()) featureFiles(p, acc);
    else if (/\.(ts|html)$/.test(name)) acc.push(p);
  }
  return acc;
};

let u;
const cleanups = [];
before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const STAY = ['2026-12-01', '2026-12-02', '2026-12-03'];   // BK-2026-00004: ở 01/12 – 04/12 (đêm 01, 02, 03)

// ───────────── hàm THUẦN shownNights ─────────────

test('1: chế độ «hôm nay» — ngày hệ thống trong kỳ ⇒ ĐÚNG MỘT đêm đó (đầu / giữa / cuối), không báo ngoài kỳ', () => {
  assert.deepEqual(u.shownNights(STAY, '2026-12-01', false), { days: ['2026-12-01'], focusDay: '2026-12-01', outside: null }, 'đêm đầu');
  assert.deepEqual(u.shownNights(STAY, '2026-12-02', false), { days: ['2026-12-02'], focusDay: '2026-12-02', outside: null }, 'đêm giữa');
  assert.deepEqual(u.shownNights(STAY, '2026-12-03', false), { days: ['2026-12-03'], focusDay: '2026-12-03', outside: null }, 'đêm cuối');
  assert.deepEqual(u.shownNights(['2026-12-05'], '2026-12-05', false), { days: ['2026-12-05'], focusDay: '2026-12-05', outside: null }, 'đơn một đêm');
});

test('2: ngày hệ thống NGOÀI kỳ ⇒ đêm GẦN NHẤT: trước kỳ ⇒ đêm ĐẦU + before; sau kỳ ⇒ đêm CUỐI + after (không rơi về đêm khác)', () => {
  assert.deepEqual(u.shownNights(STAY, '2026-11-20', false), { days: ['2026-12-01'], focusDay: '2026-12-01', outside: 'before' });
  assert.deepEqual(u.shownNights(STAY, '2026-11-30', false), { days: ['2026-12-01'], focusDay: '2026-12-01', outside: 'before' }, 'sát ngày đến');
  assert.deepEqual(u.shownNights(STAY, '2026-12-04', false), { days: ['2026-12-03'], focusDay: '2026-12-03', outside: 'after' }, 'đúng ngày trả (đêm cuối là 03)');
  assert.deepEqual(u.shownNights(STAY, '2027-01-15', false), { days: ['2026-12-03'], focusDay: '2026-12-03', outside: 'after' });
  assert.deepEqual(u.shownNights(['2026-12-05'], '2026-12-09', false), { days: ['2026-12-05'], focusDay: '2026-12-05', outside: 'after' }, 'đơn một đêm, quá ngày');
});

test('3: biên — danh sách rỗng · ngày hệ thống null / sai dạng · khoảng trống giữa hai đêm · chuỗi ISO có giờ · thứ tự bất kỳ', () => {
  assert.deepEqual(u.shownNights([], '2026-12-01', false), { days: [], focusDay: null, outside: null }, 'rỗng ⇒ không cột');
  assert.deepEqual(u.shownNights([], null, true), { days: [], focusDay: null, outside: null });
  assert.deepEqual(u.shownNights(STAY, null, false), { days: ['2026-12-01'], focusDay: null, outside: null }, 'không biết hôm nay ⇒ đêm đầu, không báo ngoài kỳ');
  assert.deepEqual(u.shownNights(STAY, undefined, false), { days: ['2026-12-01'], focusDay: null, outside: null });
  assert.deepEqual(u.shownNights(STAY, 'không phải ngày', false), { days: ['2026-12-01'], focusDay: null, outside: null });
  assert.deepEqual(u.shownNights(['2026-12-01', '2026-12-05'], '2026-12-03', false), { days: ['2026-12-05'], focusDay: '2026-12-05', outside: 'before' }, 'rơi vào khoảng trống ⇒ đêm kế tiếp, coi như chưa tới');
  assert.deepEqual(u.shownNights(STAY, '2026-12-02T09:30:00', false), { days: ['2026-12-02'], focusDay: '2026-12-02', outside: null }, 'ISO có giờ ⇒ lấy phần ngày');
  assert.deepEqual(u.shownNights(['2026-12-03', '2026-12-01', '2026-12-02'], '2026-11-01', false).days, ['2026-12-01'], 'thứ tự bất kỳ vẫn chọn đúng đêm đầu');
});

test('4: chế độ «tất cả» — mọi đêm (đã sắp), outside LUÔN null, focusDay vẫn là đêm gần hôm nay (để cuộn); không sửa mảng truyền vào', () => {
  assert.deepEqual(u.shownNights(STAY, '2026-12-02', true), { days: STAY, focusDay: '2026-12-02', outside: null });
  assert.deepEqual(u.shownNights(STAY, '2026-11-01', true), { days: STAY, focusDay: '2026-12-01', outside: null }, 'ngoài kỳ vẫn không chú thích (không cột nào bị ẩn)');
  assert.deepEqual(u.shownNights(STAY, null, true), { days: STAY, focusDay: null, outside: null });
  const input = ['2026-12-03', '2026-12-01'];
  const out = u.shownNights(input, '2026-12-01', true);
  assert.deepEqual(input, ['2026-12-03', '2026-12-01'], 'không đổi mảng gốc');
  assert.notEqual(out.days, input, 'trả bản sao');
  assert.deepEqual(out.days, ['2026-12-01', '2026-12-03']);
});

test('5: nightsView — lưới 0–1 đêm thì «hôm nay» = «tất cả» (không nút chuyển, Sửa giá không bị khoá oan); ≥ 2 đêm theo lựa chọn', () => {
  assert.deepEqual(u.nightsView(0, false), { all: true, canToggle: false });
  assert.deepEqual(u.nightsView(1, false), { all: true, canToggle: false }, 'một đêm ⇒ không ngõ cụt Sửa giá');
  assert.deepEqual(u.nightsView(1, true), { all: true, canToggle: false });
  assert.deepEqual(u.nightsView(3, false), { all: false, canToggle: true }, 'mặc định hôm nay ⇒ KHÔNG cho Sửa giá');
  assert.deepEqual(u.nightsView(3, true), { all: true, canToggle: true });
  assert.deepEqual(u.nightsView(366, false), { all: false, canToggle: true });
});

test('6: legendKeys(only) — «hôm nay» chỉ nói về cột đang vẽ: ô giá tay / đã ghi Folio ở đêm ẨN không sinh chú giải; bỏ only ⇒ như trước', () => {
  const cell = (date, isManual = false, isPosted = false) => ({ date, isManual, isPosted });
  const rows = [{ rentalType: 0, cells: [cell('2026-12-01'), cell('2026-12-02', true), cell('2026-12-03', false, true)] }];
  assert.deepEqual(u.legendKeys(rows, STAY), ['manual', 'posted'], 'đủ đêm: như trước');
  assert.deepEqual(u.legendKeys(rows, ['2026-12-01'], ['2026-12-01']), [], 'chỉ đêm 01 (giá bảng) ⇒ không chú giải');
  assert.deepEqual(u.legendKeys(rows, ['2026-12-02'], ['2026-12-02']), ['manual']);
  assert.deepEqual(u.legendKeys(rows, ['2026-12-03'], ['2026-12-03']), ['posted']);
  const shorter = [{ rentalType: 0, cells: [cell('2026-12-02'), cell('2026-12-03')] }];
  assert.deepEqual(u.legendKeys(shorter, ['2026-12-01'], ['2026-12-01']), ['out'], 'phòng-đơn không ở đêm đang hiện ⇒ «Ngoài lưu trú»');
});

test('7: roomToolbarPlan — nút chuyển chế độ một mình cũng giữ hàng công cụ (đơn 1 phòng-đơn nhiều đêm không mất lối «Xem tất cả»)', () => {
  assert.deepEqual(u.roomToolbarPlan(1, false, true), { chips: false, search: false, row: true });
  assert.deepEqual(u.roomToolbarPlan(1, false, false), { chips: false, search: false, row: false });
});

// ───────────── nối dây component ─────────────

test('8: MẶC ĐỊNH «hôm nay» và KHÔNG nhớ — allNights khởi tạo false; chỉ toggleNights gán; không localStorage / sessionStorage; nạp lại không đặt lại chế độ', () => {
  const t = ts();
  assert.match(t, /\ballNights = false;/, 'mở hộp luôn về «hôm nay»');
  assert.equal([...t.matchAll(/this\.allNights\s*=[^=]/g)].length, 1, 'chỉ MỘT chỗ gán (toggleNights)');
  assert.match(body(t, 'toggleNights(): void {', '\n  }'), /this\.allNights = !this\.allNights;/);
  assert.ok(!/localStorage|sessionStorage|StorageService|storage/i.test(t.replace(/\bstorage-free\b/g, '')), 'không lưu lựa chọn');
  const apply = body(t, 'private applyRoomsPage(', '\n  }');
  assert.ok(!/allNights/.test(apply), 'nạp lại (đổi trang / lọc / sau lưu) giữ chế độ: applyRoomsPage không đụng allNights');
  assert.match(apply, /this\.buildGridColumns\(\);/, 'cột dựng lại theo CHẾ ĐỘ HIỆN CÓ');
});

test('9: «Sửa giá» CHỈ khi xem mọi đêm — priceEditVisible đòi nightsToggle.all; startEdit tự chặn; đúng MỘT điểm vào startEdit trong cả feature', () => {
  const t = ts();
  assert.match(code(raw(DIR, 'detail', 'reservation-price-edit.ts')), /get priceEditVisible\(\): boolean \{ return !this\.editing && this\.nightsToggle\.all && priceEditAllowed\(/);
  assert.match(body(code(raw(DIR, 'detail', 'reservation-price-edit.ts')), 'startEdit(): void {', '\n  }'), /if \(!this\.priceEditVisible\) return;/, 'điểm vào gọi trực tiếp (phím tắt, menu…) cũng bị chặn, không ném lỗi');
  assert.match(t, /get nightsToggle\(\): \{ all: boolean; canToggle: boolean \} \{ return nightsView\(this\.nightCols\.length, this\.allNights\); \}/);
  const callers = featureFiles().map((f) => [f, code(readFileSync(f, 'utf8'))]).filter(([, c]) => /\bstartEdit\s*\(/.test(c.replace(/\bstartEdit\(\): void \{/g, '').replace(/return this\.priceEdit\.startEdit\(\);/g, '')));
  assert.deepEqual(callers.map(([f]) => f.replace(/\\/g, '/').split('/').slice(-1)[0]), ['reservation-detail.component.html'], 'chỉ nút «Sửa giá» của hàng công cụ gọi startEdit');
  const h = html();
  assert.match(h, /@if \(priceEditVisible\) \{ <g-button [^>]*\(click\)="startEdit\(\)">/, 'nút Sửa giá vẫn chỉ hiện theo priceEditVisible');
  assert.equal([...h.matchAll(/startEdit\(\)/g)].length, 1);
});

test('10: nút «Xem tất cả lược đồ giá» / «Chỉ xem hôm nay» — g-button lõi sm pill outlined trong toolbar-actions TRƯỚC «Sửa giá»; chỉ khi lưới ≥ 2 đêm; không hiện khi Sửa giá (dải hướng dẫn thay hàng); toggleNights chặn editing', () => {
  const h = html();
  const toolbar = body(h, '} @else if (roomToolbar.row) {', '</g-list-toolbar>');
  assert.ok(toolbar.length > 100 && toolbar.includes('toolbar-actions'), 'nút nằm trong hàng công cụ (khe toolbar-actions)');
  assert.match(toolbar, /@if \(nightsToggle\.canToggle\) \{ <g-button size="sm" shape="pill" color="neutral" type="outlined" \[icon\]="allNights \? 'today' : 'calendar_view_month'" \(click\)="toggleNights\(\)">\{\{ \(allNights \? 'reservation\.grid\.viewToday' : 'reservation\.grid\.viewAll'\) \| translate \}\}<\/g-button> \}/);
  assert.ok(toolbar.indexOf('toggleNights()') < toolbar.indexOf('startEdit()'), 'đứng cạnh, trước «Sửa giá»');
  assert.match(h, /@if \(editing\) \{\s*<div class="rv-guide[^"]*"[\s\S]*?\} @else if \(roomToolbar\.row\) \{/, 'đang Sửa giá: dải hướng dẫn THAY hàng công cụ ⇒ nút vắng mặt, không đổi chế độ giữa chừng');
  const toggle = body(ts(), 'toggleNights(): void {', '\n  }');
  assert.match(toggle, /if \(this\.editing \|\| !this\.nightsToggle\.canToggle\) return;/, 'khoá khi đang sửa giá + không đổi nếu ≤ 1 đêm');
  assert.ok(!/this\.(service|http|api)\b|\.priceGrid\(|\.rooms\(/.test(toggle), 'chỉ đổi cách NHÌN — không gọi API');
  assert.match(toggle, /this\.buildGridColumns\(\);\s*this\.scrollPending = true;\s*if \(this\.gridFrame\) setTimeout\(\(\) => \{ this\.fitGrid\(\); this\.scrollToToday\(\); \}, 0\);/, 'dựng lại cột rồi đo + cuộn (tất cả ⇒ tới hôm nay, hôm nay ⇒ đầu lưới)');
  assert.match(ts(), /this\.roomsTotal, this\.filtered, this\.priceEditVisible \|\| this\.nightsToggle\.canToggle\)/, 'hàng công cụ vẽ khi chỉ còn nút chuyển');
});

test('11: cột / hàng «Tổng theo đêm» / chú giải / đo / cuộn / ô thuê giờ đều theo CỘT ĐANG VẼ (shownCols); dữ liệu + chọn đêm khi Sửa giá vẫn theo MỌI đêm (nightCols)', () => {
  const t = ts();
  const h = html();
  assert.match(t, /const pick = shownNights\(days, sys, this\.allNights\);/);
  assert.match(t, /this\.shownCols = this\.nightCols\.filter\(\(n\) => pick\.days\.includes\(n\.day\)\);/);
  assert.match(t, /this\.nightNote = pick\.outside;/);
  assert.match(t, /\.\.\.this\.shownCols\.map\(\(n\): SimpleTableColumn<PriceRowView> => \(\{/, 'cột đêm của bảng');
  assert.match(t, /for \(const n of this\.shownCols\) footer\[n\.key\] = foot\.byDay\[n\.day\] \?\? 0;/, 'hàng tổng theo đêm: chỉ ô đêm đang vẽ');
  assert.match(t, /const footer: Record<string, number \| null> = \{\};/, '#145: hàng tổng không còn ô «Tổng» cả kỳ');
  assert.match(t, /this\.legend = legendKeys\(grid\.rows, shownDays, this\.allNights \? undefined : shownDays\);/);
  assert.match(t, /typeColumnWidth\(frame\.clientWidth, this\.shownCols\.length, this\.nightWidth, end, this\.timesWidth\)/, '#121: + số cột dính phải đang áp');
  assert.match(t, /width: `\$\{this\.nightWidth\}px`,/, 'cột đêm theo bề rộng của chế độ');
  assert.match(t, /get nightWidth\(\): number \{ return this\.allNights \? GRID_NIGHT_WIDTH : GRID_TODAY_WIDTH; \}/);
  assert.match(t, /todayScrollLeft\(this\.shownCols\.findIndex\(\(n\) => n\.day === sys\), this\.shownCols\.length,/);
  assert.match(t, /hourlySpan\(row\.hourly && !row\.filler, column\.key, this\.shownCols\[0\]\?\.key \?\? null, this\.shownCols\.length\)/);
  assert.match(h, /@for \(n of shownCols; track n\.key\) \{\s*<ng-template \[gSimpleCell\]="n\.key"/);
  assert.match(h, /@for \(n of nightCols; track n\.key\) \{ <g-button type="outlined" size="sm" \(click\)="pickNight\(n\.day, \$event\)">/, 'bảng «Sửa giá» chọn cả cột đêm theo mọi đêm');
  assert.match(t, /const foot = footerWith\(grid, this\.drafts\);/, 'tổng + nháp tính trên MỌI đêm của lưới (không theo cột ẩn)');
});

test('11b: cột đêm DUY NHẤT của chế độ «hôm nay» rộng hơn 110 (nhãn «Hôm nay · T3 01/12» không bị cắt «…»); phần dư của «Loại phòng» tính theo bề rộng đó; bỏ tham số ⇒ như trước', () => {
  assert.ok(u.GRID_TODAY_WIDTH > u.GRID_NIGHT_WIDTH && u.GRID_NIGHT_WIDTH === 110, 'chế độ tất cả giữ 110');
  assert.equal(u.gridWidth(4), 500 + 116 + 4 * 110 + 344, 'không truyền bề rộng đêm ⇒ 110 (#121: + cột «Nhận / Trả»)');
  assert.equal(u.gridWidth(1, u.GRID_TODAY_WIDTH), 500 + 116 + u.GRID_TODAY_WIDTH + 344);
  assert.equal(u.typeColumnWidth(1920, 1, u.GRID_TODAY_WIDTH), 116 + (1920 - u.gridWidth(1, u.GRID_TODAY_WIDTH)), 'khung rộng ⇒ Loại phòng nhận phần dư (bảng đúng bề ngang khung, không mảng trắng)');
  assert.equal(u.typeColumnWidth(1920, 4), 116 + (1920 - u.gridWidth(4)), 'chế độ tất cả không đổi');
  assert.equal(u.typeColumnWidth(926, 1, u.GRID_TODAY_WIDTH), 116, '1366: khung hẹp hơn bảng ⇒ giữ tối thiểu (cuộn ngang phần nhóm tiền)');
  assert.equal(u.typeColumnWidth(926, 1, u.GRID_TODAY_WIDTH, 1), 140, '#121: 1366 chỉ «Số dư Folio» dính ⇒ phần lẻ (24 px) cho Loại phòng — không cột tiền nào bị che dở');
});

test('11c: thuê giờ khi chỉ còn MỘT cột đêm — hourlySpan không trải (một ô đã đủ), ô đêm duy nhất vẫn hiện «Theo giờ · n giờ»; nhiều cột (chế độ tất cả) vẫn trải hết dải', () => {
  assert.equal(u.hourlySpan(true, 'n:2026-12-01', 'n:2026-12-01', 1), null, 'một cột ⇒ không trải');
  assert.equal(u.hourlySpan(true, 'n:2026-12-01', 'n:2026-12-01', 3), 3, 'chế độ tất cả ⇒ ô đầu trải 3 cột');
  assert.match(html(), /\} @else if \(!c\) \{\s*<span class="rv-cell g-text--muted" \[class\.rv-cell--span\]="row\.hourly"[^>]*>\{\{ row\.hourly \? row\.hourlyText : '—' \}\}<\/span>/, 'dòng thuê giờ không có ô đêm ⇒ ô duy nhất ghi chữ thuê giờ');
});

test('12: nhãn cột — «Hôm nay · T… dd/mm» khi hôm nay trong kỳ ở chế độ hôm nay; «T… dd/mm •» ở chế độ tất cả; đêm ngoài kỳ ghi NGÀY THẬT (không «Hôm nay»); chỉ cột hôm nay được tô + tooltip', () => {
  const t = ts();
  assert.match(t, /const head = day === sys \? \(this\.allNights \? 'reservation\.grid\.nightToday' : 'reservation\.grid\.todayHead'\) : 'reservation\.grid\.night';/);
  assert.match(t, /today: day === sys, label: \{ key: head,/, 'ngoài kỳ ⇒ không có cột nào day === sys ⇒ nhãn thường + không tô');
  assert.match(t, /\.\.\.\(n\.today \? \{ headerClass: 'g-simple-table__tone--muted', headerTooltip: 'reservation\.grid\.todayTip' \} : \{\}\)/, '#121: đầu cột hôm nay nền trung tính');
});

test('13: chú thích «Hôm nay chưa thuộc kỳ lưu trú» — cùng hàng footer «Phòng: n ⓘ» (khe footer-idle), câu RIÊNG trước / sau, không thêm hàng', () => {
  const h = html();
  const idle = body(h, '<span footer-idle class="rv-legend" role="note">', '<span footer-extra');
  assert.match(idle, /@if \(nightNote\) \{ <span class="g-text--warn" role="status"><mat-icon class="pms-icon-inline" aria-hidden="true">event_busy<\/mat-icon>\{\{ \(nightNote === 'before' \? 'reservation\.grid\.outsideBefore' : 'reservation\.grid\.outsideAfter'\) \| translate \}\}<\/span> \}/);
  assert.ok(idle.indexOf('@for (k of legend') < idle.indexOf('@if (nightNote)'), 'đặt sau chú giải cùng hàng');
  assert.match(ts(), /nightNote: 'before' \| 'after' \| null = null;/);
});

test('14: i18n vi + en — 5 khoá mới đủ, có tham số đúng, hai câu ngoài kỳ khác nhau, đều được dùng (không khoá mồ côi)', () => {
  const keys = ['viewAll', 'viewToday', 'todayHead', 'outsideBefore', 'outsideAfter'];
  const used = html() + ts();
  for (const lang of ['vi', 'en']) {
    const g = i18n(lang).grid;
    for (const k of keys) {
      assert.ok(typeof g[k] === 'string' && g[k].trim(), `${lang}: thiếu reservation.grid.${k}`);
      assert.ok(used.includes(`reservation.grid.${k}`), `${lang}: reservation.grid.${k} không được dùng`);
    }
    assert.ok(g.todayHead.includes('{{dow}}') && g.todayHead.includes('{{day}}'), `${lang}: todayHead đủ thứ + ngày`);
    assert.notEqual(g.outsideBefore, g.outsideAfter, `${lang}: hai câu trước / sau khác nhau`);
    assert.ok(!/\n/.test(g.todayHead + g.viewAll + g.viewToday), `${lang}: một dòng`);
  }
  assert.equal(i18n('vi').grid.viewAll, 'Xem tất cả lược đồ giá');
  assert.equal(i18n('vi').grid.viewToday, 'Chỉ xem hôm nay');
  assert.match(i18n('vi').grid.todayHead, /^Hôm nay · /);
  assert.match(i18n('vi').grid.outsideBefore, /^Hôm nay chưa thuộc kỳ lưu trú/);
});

test('15: kịch bản BK-2026-00004 (ở 01/12–04/12, ngày hệ thống 01/12): mở hộp ⇒ MỘT cột «hôm nay» không «Sửa giá»; bấm «Xem tất cả» ⇒ 3 đêm + «Sửa giá»; bấm «Chỉ xem hôm nay» ⇒ lại một cột', () => {
  let allNights = false;   // mở hộp
  const state = () => ({ shown: u.shownNights(STAY, '2026-12-01', allNights), view: u.nightsView(STAY.length, allNights) });
  let s = state();
  assert.deepEqual(s.shown.days, ['2026-12-01']);
  assert.equal(s.view.all, false, 'Sửa giá ẩn');
  assert.equal(s.view.canToggle, true, 'có nút «Xem tất cả lược đồ giá»');
  allNights = !allNights;   // bấm nút
  s = state();
  assert.deepEqual(s.shown.days, STAY);
  assert.equal(s.view.all, true, 'Sửa giá hiện (nếu có quyền)');
  allNights = !allNights;   // «Chỉ xem hôm nay»
  assert.deepEqual(state().shown.days, ['2026-12-01']);
  // đơn đặt trước ngày đến (ngày hệ thống 28/11): một cột đêm đầu + chú thích «chưa thuộc kỳ», nhãn thật
  const early = u.shownNights(STAY, '2026-11-28', false);
  assert.deepEqual([early.days, early.outside], [['2026-12-01'], 'before']);
});
