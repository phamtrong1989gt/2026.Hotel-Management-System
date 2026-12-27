// =============================================================================
// reservation-detail-121.test.mjs — HỘP CHI TIẾT ĐƠN theo bản mẫu dev CHỐT 2026-12-09 («chi tiết đơn oke rồi, ghép thực tế đi»; Reservation decisions #121):
//   (1) HÀNH VI hàm thuần: ô «chọn tất cả» (trạng thái · trần CF-10 · giữ trang khác), thứ tự chip, chữ cột «Nhận / Trả» + hai dòng «Nhận» / «Trả», bề rộng lưới ở 1366 / 1920
//       (cột «Hôm nay» và «Tổng» thấy TRỌN, không cột tiền nào bị che dở), chia thẻ tab «Thông tin đơn» với MỌI tổ hợp điều kiện, số thẻ khung xương phần Khách;
//   (2) NỐI DÂY: phần mới của #121 + bảng «không được mất» (đọc chuỗi mã nguồn — không TestBed).
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module). Chạy: `node --test scripts/tests/reservation-detail-121.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(...p), 'utf8').split('\r\n').join('\n');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const html = (name = 'reservation-detail.component.html') => code(raw(DIR, 'detail', name));
const ts = (name = 'reservation-detail.component.ts') => code(raw(DIR, 'detail', name));
const i18n = (lang) => JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation;
const t = (key, params) => (params ? `${key}${JSON.stringify(params)}` : key);
const between = (text, from, to) => {
  const a = text.indexOf(from);
  assert.ok(a >= 0, `thiếu mốc ${from}`);
  const b = text.indexOf(to, a + from.length);
  assert.ok(b > a, `thiếu mốc ${to}`);
  return text.slice(a, b);
};

let u;
let b;
const cleanups = [];
before(async () => {
  const detail = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  const batch = await loadTs(join(DIR, 'reservation.batch.util.ts'));
  u = detail.mod;
  b = batch.mod;
  cleanups.push(detail.cleanup, batch.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

// ───────────── (1) HÀNH VI — ô «chọn tất cả» (B6) ─────────────

test('B6: trạng thái ô «chọn tất cả» chỉ tính phòng chọn được của TRANG — không phòng ⇒ ẩn; đủ ⇒ tích; một phần ⇒ «một phần»; phòng trang khác không tính', () => {
  assert.deepEqual(b.pageSelectionState([], new Set([1, 2])), { shown: false, all: false, some: false });
  assert.deepEqual(b.pageSelectionState([1, 2, 3], new Set()), { shown: true, all: false, some: false });
  assert.deepEqual(b.pageSelectionState([1, 2, 3], new Set([2])), { shown: true, all: false, some: true });
  assert.deepEqual(b.pageSelectionState([1, 2, 3], new Set([3, 2, 1])), { shown: true, all: true, some: false });
  assert.deepEqual(b.pageSelectionState([1, 2, 3], new Set([91, 92, 93])), { shown: true, all: false, some: false }, 'đã chọn ở trang khác');
  assert.deepEqual(b.pageSelectionState([1], new Set([1, 99])), { shown: true, all: true, some: false });
});

test('B6: bật cả trang giữ phòng trang khác, thêm theo thứ tự dòng tới trần CF-10 rồi báo «limit»; tắt chỉ bỏ phòng trang này; không sửa tập truyền vào', () => {
  const picked = new Set([91]);
  const on = b.togglePageSelection(picked, [1, 2, 3], true, 10);
  assert.deepEqual([[...on.selected], on.error], [[91, 1, 2, 3], null]);
  assert.deepEqual([...picked], [91], 'tập gốc không đổi');

  const capped = b.togglePageSelection(picked, [1, 2, 3], true, 3);
  assert.deepEqual([[...capped.selected], capped.error], [[91, 1, 2], 'limit'], 'tối đa 3: phòng thứ ba không vào');
  const full = b.togglePageSelection(new Set([91, 92]), [1, 2], true, 2);
  assert.deepEqual([[...full.selected], full.error], [[91, 92], 'limit'], 'trang khác đã chiếm hết trần');

  const half = b.togglePageSelection(new Set([2]), [1, 2, 3], true, 10);
  assert.deepEqual([...half.selected].sort(), [1, 2, 3], 'phòng đã chọn không bị đảo thành bỏ chọn');
  const again = b.togglePageSelection(new Set([1, 2]), [1, 2], true, 2);
  assert.deepEqual([[...again.selected], again.error], [[1, 2], null], 'đã đủ cả trang đúng trần ⇒ không báo lỗi');

  const off = b.togglePageSelection(new Set([91, 1, 2]), [1, 2, 3], false, 10);
  assert.deepEqual([[...off.selected], off.error], [[91], null], 'bỏ chọn chỉ bỏ phòng của trang; phòng chưa chọn không bị thêm');
});

// ───────────── (1) HÀNH VI — chip (B3) ─────────────

test('B3: chip lọc phòng — Tất cả · Chưa xếp · Chưa có khách · rồi trạng thái; ẩn chip số 0 giữ nguyên thứ tự', () => {
  assert.deepEqual(u.ROOM_CHIP_KEYS, ['all', 'unassigned', 'noGuest', 'booked', 'checkin', 'checkout', 'cancel', 'noShow']);
  const chips = u.ROOM_CHIP_KEYS.map((key) => ({ key, count: ['booked', 'unassigned', 'noShow'].includes(key) ? 2 : 0 }));
  assert.deepEqual(u.visibleChips(chips, (c) => c.key === 'checkin').map((c) => c.key), ['all', 'unassigned', 'booked', 'checkin', 'noShow']);
  for (const lang of ['vi', 'en']) for (const key of u.ROOM_CHIP_KEYS) assert.ok(i18n(lang).chip[key]?.trim(), `${lang}: chip.${key}`);
});

// ───────────── (1) HÀNH VI — «Nhận / Trả» (B8 · B9) ─────────────

const stamp = (value, pattern) => `${pattern}|${value}`;

test('B8: ô «Nhận / Trả» — có giờ THỰC thì hiện giờ thực (đậm) và chú thích kèm giờ dự kiến; chưa có thì giờ dự kiến; trong ô ngày / giờ ngắn, chú thích đủ năm; thiếu ⇒ «—»', () => {
  const planned = u.gridTimeCell('In', 'P', null, { t, stamp });
  assert.deepEqual(planned, { day: 'dd/MM|P', hour: 'HH:mm|P', actual: false, tip: t('reservation.grid.timeInPlanned', { at: 'dd/MM/yyyy HH:mm|P', plan: 'dd/MM/yyyy HH:mm|P' }) });
  const actual = u.gridTimeCell('Out', 'P', 'A', { t, stamp });
  assert.deepEqual(actual, { day: 'dd/MM|A', hour: 'HH:mm|A', actual: true, tip: t('reservation.grid.timeOutActual', { at: 'dd/MM/yyyy HH:mm|A', plan: 'dd/MM/yyyy HH:mm|P' }) });
  const none = u.gridTimeCell('In', null, undefined, { t, stamp });
  assert.deepEqual([none.day, none.hour, none.actual], ['—', '—', false]);
  assert.equal(u.gridTimeCell('In', 'P', null, { t, stamp: () => null }).day, '—', 'định dạng không ra chữ ⇒ «—»');
  for (const lang of ['vi', 'en']) {
    const g = i18n(lang).grid;
    assert.ok(g.colTimes?.trim() && g.legend.planned?.trim(), `${lang}: colTimes / legend.planned`);
    for (const k of ['timeInActual', 'timeOutActual']) assert.ok(g[k].includes('{{at}}') && g[k].includes('{{plan}}'), `${lang}: ${k}`);
    for (const k of ['timeInPlanned', 'timeOutPlanned']) assert.ok(g[k].includes('{{at}}'), `${lang}: ${k}`);
  }
});

test('B9: hai dòng «Nhận» / «Trả» đủ năm (vắt qua năm mới vẫn đọc được) — giá trị = giờ thực khi có, dòng phụ «Thực tế · dự kiến …» hoặc «Dự kiến»', () => {
  const full = (v) => `${v.slice(8, 10)}/${v.slice(5, 7)}/${v.slice(0, 4)} ${v.slice(11, 16)}`;
  const lines = u.stayTimeLines({ checkInTime: '2026-12-31T14:00:00', checkOutTime: '2027-01-02T12:00:00', actualCheckInTime: '2026-12-31T15:10:00', actualCheckOutTime: null }, { t, stamp: full });
  assert.deepEqual(lines, [
    { label: 'reservation.panel.in', value: '31/12/2026 15:10', actual: true, hint: t('reservation.panel.timeActual', { plan: '31/12/2026 14:00' }) },
    { label: 'reservation.panel.out · reservation.panel.timePlanned', value: '02/01/2027 12:00', actual: false, hint: '' },
  ]);
  assert.deepEqual(u.stayTimeLines({}, { t, stamp: full }).map((x) => x.value), ['—', '—']);
  assert.match(ts(), /stayTimeLines\(r, \{ t, stamp: \(value\) => formatDateTime\(value, 'dd\/MM\/yyyy HH:mm'\) \}\)/);
  assert.match(ts(), /return gridTimeCell\(kind, planned, actual, \{ t: \(key, params\) => this\.translate\.instant\(key, params\), stamp: \(value, pattern\) => formatDateTime\(value, pattern\) \}\);/);
  assert.match(ts(), /get staySpanText\(\): string \{/);
});

test('B8: giờ thực lấy từ dòng SearchRooms (ReservationRoomDTO), thiếu thì giờ của dòng lưới; ô đậm khi thực, mờ khi dự kiến, chú thích từng dòng; chú giải chân lưới', () => {
  const src = ts();
  assert.match(src, /timeIn: this\.timeCell\('In', room\?\.checkInTime \?\? row\.checkInTime, room\?\.actualCheckInTime\)/);
  assert.match(src, /timeOut: this\.timeCell\('Out', room\?\.checkOutTime \?\? row\.checkOutTime, room\?\.actualCheckOutTime\)/);
  const cell = between(html(), '<ng-template gSimpleCell="times"', '</ng-template>');
  assert.match(cell, /@let sameDay = row\.timeIn\.day === row\.timeOut\.day;/, '#144: cùng ngày (thuê giờ) ⇒ ghi giờ');
  for (const side of ['timeIn', 'timeOut']) {
    assert.ok(cell.includes(`<span [class.g-text--strong]="row.${side}.actual" [class.g-text--muted]="!row.${side}.actual" [matTooltip]="row.${side}.tip">{{ sameDay ? row.${side}.hour : row.${side}.day }}</span>`), side);
  }
  assert.match(html(), /'reservation\.grid\.legend\.planned' \| translate/);
});

// ───────────── (1) HÀNH VI — bề rộng lưới (B4 · B8) ─────────────

/** Vị trí (px từ mép trái khung, chưa cuộn) của các cột sau khối dính ở chế độ «hôm nay» khi chỉ «Số dư Folio» dính phải. */
function narrowLayout(viewport) {
  const type = u.typeColumnWidth(viewport, 1, u.GRID_TODAY_WIDTH, 1);
  let x = u.GRID_ROOM_WIDTH - u.GRID_LEFT_COLS[3].width + type;
  const cols = {};
  for (const [key, width] of [['times', u.GRID_TIMES_WIDTH], ['today', u.GRID_TODAY_WIDTH], ...u.GRID_END_COLS.map((c) => [c.key, c.width])]) {
    cols[key] = [x, x + width];
    x += width;
  }
  return { type, cols, edge: viewport - u.stickyEndWidth(1) };
}

test('B8: 1366 (khung 926 / 950) — chỉ «Số dư Folio» dính; cột «Hôm nay» thấy TRỌN trước mép «Số dư Folio»; phần lẻ dồn cho «Loại phòng»', () => {
  for (const [viewport, type] of [[926, 140], [950, 164]]) {
    assert.equal(u.gridStickyEnd(viewport), 1);
    const layout = narrowLayout(viewport);
    assert.equal(layout.type, type, `khung ${viewport}`);
    assert.ok(layout.cols.today[1] <= layout.edge, `khung ${viewport}: hôm nay [${layout.cols.today}] trước ${layout.edge}`);
  }
});

test('B8: mọi khung hẹp từ 920 tới ngưỡng dính cả ba — không cột tiền nào bị «Số dư Folio» che DỞ (hoặc thấy trọn, hoặc khuất hẳn); «Loại phòng» không dưới tối thiểu', () => {
  let checked = 0;
  for (let viewport = 920; u.gridStickyEnd(viewport) === 1; viewport++) {
    const { type, cols, edge } = narrowLayout(viewport);
    assert.ok(type >= u.GRID_LEFT_COLS[3].width, `khung ${viewport}: loại phòng ${type}`);
    assert.ok(cols.today[1] <= edge, `khung ${viewport}: hôm nay bị che`);
    for (const key of ['service', 'paid']) {
      const [from, to] = cols[key];
      assert.ok(to <= edge || from >= edge, `khung ${viewport}: «${key}» [${from}, ${to}] bị che dở ở ${edge}`);
    }
    checked++;
  }
  assert.equal(checked, 1180 - 920, 'đã quét hết dải hẹp');
});

test('B8: 1920 (khung 1480) — dính cả ba cột tiền, bảng chế độ «hôm nay» đúng bề ngang khung; khung hẹp chế độ «tất cả» giữ công thức chung', () => {
  assert.equal(u.gridStickyEnd(1480), 3);
  const type = u.typeColumnWidth(1480, 1, u.GRID_TODAY_WIDTH, 3);
  assert.equal(type, 462);
  assert.equal(u.gridWidth(1, u.GRID_TODAY_WIDTH) - u.GRID_LEFT_COLS[3].width + type, 1480);
  assert.equal(u.typeColumnWidth(926, 4, 110, 1), 116, 'nhiều đêm ⇒ tối thiểu, cuộn ngang');
  assert.equal(u.typeColumnWidth(2000, 4, 110, 3), 116 + (2000 - u.gridWidth(4)));
  assert.match(ts(), /const type = typeColumnWidth\(frame\.clientWidth, this\.shownCols\.length, this\.nightWidth, end, this\.timesWidth\);/);
});

test('B4: cột hôm nay nền TRUNG TÍNH ở chế độ xem (dòng đang chọn giữ tông của dòng), chế độ Sửa giá giữ tông của ô; số phòng = nhãn có icon cửa, đang chọn thêm viền; ô màu chú giải chỉ khi có đêm khác hôm nay', () => {
  const src = ts();
  assert.match(src, /cellTone: \(_v, row\) => \(row\.filler \? null : n\.today && !this\.editing \? \(row\.selected \? null : 'muted'\) : row\.cells\[n\.day\] \? row\.cells\[n\.day\]\.tone : row\.hourly \? null : 'muted'\),/);
  assert.match(src, /get tintedNights\(\): boolean \{ return this\.shownCols\.some\(\(n\) => !n\.today\); \}/);
  const room = between(html(), '<ng-template gSimpleCell="room"', '</ng-template>');
  assert.match(room, /\[class\.rv-code--on\]="row\.selected" \[class\.g-text--warn\]="!row\.grid\.roomCode && !row\.selected" \[attr\.aria-current\]="row\.selected \? 'true' : null"/);
  assert.match(room, /\[class\.rv-code--none\]="!row\.grid\.roomCode"/);
  assert.match(room, /\{\{ row\.grid\.roomCode \? 'meeting_room' : 'no_meeting_room' \}\}/);
  assert.ok(!/chevron_right/.test(room), 'dòng đang chọn: viền nhãn + nền dòng của lõi, không thêm «›»');
  assert.match(html(), /@if \(tintedNights\) \{/);
});

// ───────────── #121c — ô giá thường để TRẮNG · Sửa giá ẩn cột «Nhận / Trả» ─────────────

test('#121c: nền ô đêm — đêm có ở giá bảng để TRẮNG; chỉ cột hôm nay (khi xem) và ngày ngoài lưu trú mới xám; đã ghi / giá tay giữ tông của ô', () => {
  const expr = /cellTone: \(_v, row\) => (\(row\.filler.+\)),[ \t]*\r?$/m.exec(ts())[1];
  const tone = new Function('n', 'self', 'row', `return ${expr.replace(/this\./g, 'self.')};`);
  const night = { day: '2026-12-02', today: false };
  const today = { day: '2026-12-01', today: true };
  const row = (cells, extra = {}) => ({ cells, filler: false, selected: false, hourly: false, ...extra });
  assert.equal(tone(night, { editing: false }, row({ '2026-12-02': { tone: null } })), null, 'giá bảng ⇒ trắng');
  assert.equal(tone(night, { editing: false }, row({ '2026-12-02': { tone: 'primary' } })), 'primary', 'giá tay');
  assert.equal(tone(night, { editing: false }, row({})), 'muted', 'ngoài lưu trú');
  assert.equal(tone(night, { editing: false }, row({}, { hourly: true })), null, 'thuê giờ');
  assert.equal(tone(today, { editing: false }, row({ '2026-12-01': { tone: null } })), 'muted', 'cột hôm nay');
  assert.equal(tone(today, { editing: false }, row({ '2026-12-01': { tone: null } }, { selected: true })), null, 'dòng đang chọn');
  assert.equal(tone(today, { editing: true }, row({ '2026-12-01': { tone: null } })), null, 'Sửa giá: ô sửa được để trắng');
});

test('#121c: đang Sửa giá (cột «Nhận / Trả» ẩn, rộng 0) — các hàm bề rộng trả lại 116 px cho các đêm', () => {
  assert.equal(u.gridWidth(4, 110, 0), u.gridWidth(4) - u.GRID_TIMES_WIDTH);
  assert.deepEqual([u.gridStickyEnd(1064, 0), u.gridStickyEnd(1063, 0)], [3, 1], 'ngưỡng dính cả ba cột tiền về 1064 px');
  assert.equal(u.todayScrollLeft(15, 30, 1480, u.GRID_ROOM_WIDTH, u.GRID_END_WIDTH, 0), 14 * 110);
  assert.ok(u.todayVisible(14 * 110, 15, 1480, u.GRID_ROOM_WIDTH, u.GRID_END_WIDTH, 0));
  assert.equal(u.typeColumnWidth(1480, 3, 110, 3, 0), 116 + (1480 - u.gridWidth(3, 110, 0)));
});

test('#121c: màn nối đủ — cột chỉ dựng khi không Sửa giá; vào / ra Sửa giá dựng lại cột rồi đo; câu giải thích giờ ẩn theo cột', () => {
  const src = ts();
  assert.match(src, /\.\.\.\(this\.editing \? \[\] : \[\{ key: 'times', label: 'reservation\.grid\.colTimes', width: `\$\{GRID_TIMES_WIDTH\}px` \}\]\),/);
  assert.match(code(raw(DIR, 'detail', 'reservation-price-edit.ts')).includes('get timesWidth(): number {') ? code(raw(DIR, 'detail', 'reservation-price-edit.ts')) : src, /get timesWidth\(\): number \{ return this\.editing \? 0 : GRID_TIMES_WIDTH; \}/);
  for (const [name, from] of [['startEdit', 'startEdit(): void {'], ['exitEdit', 'private exitEdit(): void {']]) {
    assert.match(between(code(raw(DIR, 'detail', 'reservation-price-edit.ts')), from, '\n  }'), /this\.applyGridMode\(\);\s*$/, name);
  }
  const mode = between(src, '\n  applyGridMode(): void {', '\n  }');
  assert.match(mode, /const shift = this\.editing \? -GRID_TIMES_WIDTH : GRID_TIMES_WIDTH;\s*this\.buildGridColumns\(\);/);
  assert.match(mode, /this\.fitGrid\(\); frame\.scrollLeft = left > 0 \? Math\.max\(0, left \+ shift\) : 0;/, 'giữ nguyên các đêm đang xem, không nhảy về hôm nay');
  assert.match(html(), /@if \(!editing\) \{ <span class="g-badge">\{\{ 'reservation\.grid\.legend\.planned' \| translate \}\}<\/span> \}/);
});

// ───────────── (1) HÀNH VI — tab «Thông tin đơn» (B10) ─────────────

const base = () => ({
  bookingReference: 'BK-1', status: 1, partnerGroupName: 'G', partnerName: 'P', bookingStatusName: 'S', onlineCode: null, rentalType: 0, paymentName: 'C',
  arrival: '2026-12-05T14:00:00', departure: '2026-12-07T12:00:00', isBreakfast: true, isVisitors: false, bookingName: 'Đoàn', colorVisitors: '#abc', isHold: false,
  holdUntil: '2026-12-04T10:00:00', isHoldOverdue: false, autoMoveToMain: false, ordererFullName: 'A', ordererPhone: '1', ordererEmail: 'e', ordererAnonymized: false,
  createdDate: '2026-12-04T09:00:00', createdUser: 7, createdUserObject: { displayName: 'LT' }, updatedDate: null, updatedUser: null, updatedUserObject: null, note: '  ',
});

test('B10: với MỌI tổ hợp điều kiện, mỗi dòng không phải tiêu đề của infoLines nằm trong ĐÚNG một thẻ (3 cột, 2 thẻ mỗi cột), thứ tự trong thẻ theo infoLines', () => {
  const flags = [['isVisitors', true], ['ordererAnonymized', true], ['isHold', true], ['isHoldOverdue', true], ['autoMoveToMain', true], ['rentalType', 1],
    ['updatedDate', '2026-12-04T10:00:00'], ['note', 'dòng 1\ndòng 2']];
  let combos = 0;
  for (let mask = 0; mask < 1 << flags.length; mask++) {
    for (const counts of [null, { total: 2, adults: 2, childrens: 1, babies: 0 }]) {
      const dto = base();
      flags.forEach(([key, value], i) => { if (mask & (1 << i)) dto[key] = value; });
      const lines = u.infoLines(dto, counts, { t, stamp: (v) => (v ? `S(${v})` : null) });
      const columns = u.infoColumns(lines);
      assert.deepEqual(columns.map((c) => c.length), [2, 2, 2]);
      const placed = columns.flat().flatMap((card) => card.lines);
      const rows = lines.filter((l) => !l.header);
      assert.equal(placed.length, rows.length, `tổ hợp ${mask}: số dòng`);
      for (const row of rows) assert.equal(placed.filter((x) => x === row).length, 1, `tổ hợp ${mask}: ${row.label} phải nằm đúng một thẻ`);
      for (const card of columns.flat()) {
        assert.ok(card.lines.length > 0, `tổ hợp ${mask}: thẻ ${card.title} rỗng`);
        assert.deepEqual(card.lines, rows.filter((r) => card.lines.includes(r)), 'giữ thứ tự của infoLines');
      }
      combos++;
    }
  }
  assert.equal(combos, 512);
});

test('B10: tên thẻ theo cột; thẻ Ghi chú đánh dấu note; đã ẩn danh ⇒ thẻ Người đặt chỉ một dòng, không «Tên đặt phòng»; tiêu đề thẻ có i18n vi + en', () => {
  const columns = u.infoColumns(u.infoLines(base(), null, { t, stamp: () => null }));
  assert.deepEqual(columns.map((c) => c.map((x) => x.title)), [
    ['reservation.create.step.stay', 'reservation.note'],
    ['reservation.create.step.source', 'reservation.info.section.order'],
    ['reservation.info.section.orderer', 'reservation.info.section.audit'],
  ]);
  assert.deepEqual(columns.flat().filter((c) => c.note).map((c) => c.title), ['reservation.note']);
  const hidden = u.infoColumns(u.infoLines({ ...base(), ordererAnonymized: true, isVisitors: true }, null, { t, stamp: () => null })).flat();
  assert.deepEqual(hidden.find((c) => c.title === 'reservation.info.section.orderer').lines.map((l) => l.label), ['reservation.fullName']);
  assert.ok(!hidden.flatMap((c) => c.lines).some((l) => l.label === 'reservation.bookingName'));
  for (const lang of ['vi', 'en']) {
    const r = i18n(lang);
    for (const key of u.INFO_CARD_COLUMNS.flat().map((c) => c.title)) {
      const value = key.split('.').slice(1).reduce((o, k) => o?.[k], r);
      assert.ok(typeof value === 'string' && value.trim(), `${lang}: ${key}`);
    }
  }
});

// ───────────── (1) HÀNH VI — khung xương phần Khách (B5) ─────────────

test('B5: số thẻ khung xương = guestCount của phòng ĐANG chọn; 0 / thiếu / âm ⇒ không thẻ', () => {
  assert.deepEqual(u.guestGhosts(3), [0, 1, 2]);
  assert.deepEqual(u.guestGhosts(1), [0]);
  for (const v of [0, null, undefined, -2, Number.NaN]) assert.deepEqual(u.guestGhosts(v), [], String(v));
  assert.equal(u.guestGhosts(2.9).length, 2);
  assert.match(ts(), /ghostsOf\(room: ReservationRoomDTO\): number\[\] \{ return guestGhosts\(room\.guestCount\); \}/);
});

// ───────────── (2) NỐI DÂY — phần mới của #121 ─────────────

test('B5: đổi phòng đang chọn — xoá khách / lịch sử của phòng cũ NGAY, giữ LoadGate, bỏ phản hồi cũ; đang nạp: 0 khách ⇒ câu giữ chỗ, còn lại ⇒ thẻ khung xương theo guestsGate', () => {
  const select = between(ts(), 'select(room: ReservationRoomDTO | null): void {', 'loadMoves(room: ReservationRoomDTO | null): void {');
  assert.match(select, /this\.guests = null;\s*this\.moves = null;\s*this\.guestsGate\.start\(\);/);
  assert.match(select, /this\.selected\?\.id !== room\.id\) return;\s*this\.guestsGate\.stop\(\);/);
  const page = html();
  const loading = between(page, '@if (guests === null || guestsGate.pending) {', '@for (g of guests.guests; track g.id) {');
  // Loại «Không lưu trú» (hội trường — R-06-05-32) không nhắc «chưa có khách»
  assert.match(loading, /@if \(room\.guestCount === 0 && !room\.isNonLodging\) \{\s*<ul [^>]*><li class="g-meta-list__row g-meta-list__row--warn">/);
  assert.match(loading, /@for \(i of ghostsOf\(room\); track i\) \{\s*<div class="rv-guest" aria-hidden="true" \[class\.is-invisible\]="!guestsGate\.shown">/);
  assert.match(page, /'reservation\.panel\.guests' \| translate: \{ n: guests\?\.guests\?\.length \?\? room\.guestCount \}/);
});

test('B5 · B9: «Đã đổi phòng n lần» / «Thử lại» là nút chữ TRÊN hàng tiêu đề «Lưu trú» (chỗ cố định, không đẩy phần Khách); câu đủ ở tooltip + aria, có năm', () => {
  const head = between(html(), '<div class="rv-sec-head">', '<div class="rv-time">');
  assert.match(head, /'reservation\.panel\.stay' \| translate/);
  assert.match(head, /\{\{ staySpanText \}\}/);
  assert.match(head, /@if \(movesFailed\) \{\s*<g-button class="pms-title-action" [^>]*\(click\)="loadMoves\(room\)">/);
  assert.match(head, /\} @else if \(lastMove; as m\) \{\s*@let full = 'reservation\.panel\.moved' \| translate: \{ n: moves\?\.length, at: \(m\.movedDate \| date: 'dd\/MM\/yyyy HH:mm'\)/);
  assert.match(head, /\[matTooltip\]="full" \[ariaLabel\]="full \+ ' — ' \+ \('reservation\.panel\.viewHistory' \| translate\)" \(click\)="openRoomHistory\(\)"/);
  assert.match(html(), /\{\{ g\.checkOutTime \| date: 'dd\/MM\/yyyy HH:mm' \}\}/, 'giờ khách ra có năm');
  assert.match(html(), /'reservation\.panel\.guestIn' \| translate: \{ at: \(g\.checkInTime \| date: 'dd\/MM\/yyyy HH:mm'\) \}/, 'giờ khách vào có năm');
});

test('B6: ô «chọn tất cả» ở tiêu đề cột tick — ba trạng thái, ẩn khi không có phòng chọn được, aria + tooltip; cùng điều kiện với ô tick từng dòng; chạm trần dùng câu sẵn có', () => {
  const head = between(html(), '<ng-template gSimpleHead="sel">', '</ng-template>');
  assert.match(head, /@let page = pageSelection;\s*@if \(page\.shown\) \{/);
  assert.match(head, /<ct-checkbox \[ngModel\]="pageClick\?\.all \?\? page\.all" \[indeterminate\]="pageClick\?\.some \?\? page\.some" \(ngModelChange\)="togglePage\(\$event\)"/);
  assert.match(head, /\[attr\.aria-label\]="'reservation\.batch\.pickAll' \| translate"/);
  const src = ts();
  assert.match(src, /private get pageSelectableIds\(\): number\[\] \{ return this\.rowViews\.filter\(\(r\) => this\.batchSelectable\(r\.room\)\)\.map\(\(r\) => r\.id\); \}/);
  const toggle = between(src, 'togglePage(on: boolean): void {', '\n  }\n');
  assert.match(toggle, /togglePageSelection\(this\.batchSelected, this\.pageSelectableIds, on, this\.maxRooms\)/);
  assert.match(toggle, /this\.batchSelected = next\.selected;\s*this\.batchLimitHit = next\.error === 'limit';\s*this\.syncBatchModel\(\);/);
  for (const lang of ['vi', 'en']) assert.ok(i18n(lang).batch.pickAll?.trim(), `${lang}: batch.pickAll`);
});

test('B1 · B2 · B7 · B11: «Dự kiến còn thu» dòng riêng in đậm; tab liền khung; bảng phòng có vòng icon + thẻ khách, cảnh báo / gợi ý DƯỚI thẻ; bảng Giao dịch / Lịch sử mặc áo M3 trên chính bảng, ngày giờ 160px, không mono', () => {
  const page = html();
  assert.match(page, /<span class="rv-band__sub" \[class\.rv-band__sub--strong\]="subs\.expected" \[attr\.title\]="subs\.balance">/);
  assert.match(page, /<g-tabs variant="folder" styleClass="pms-tabs-joined"/);
  assert.match(page, /<div class="rv-panel__head">\s*<span class="rv-dot" aria-hidden="true"><mat-icon>\{\{ room\.roomCode \? 'meeting_room' : 'no_meeting_room' \}\}<\/mat-icon><\/span>/);
  const guests = page.slice(page.indexOf('@for (g of guests.guests; track g.id) {'));
  assert.match(guests, /<div class="rv-guest">\s*<span class="rv-dot rv-avatar" aria-hidden="true">\{\{ initials\(g\.fullName\) \}\}<\/span>/);
  assert.ok(guests.indexOf('capacityText; as cap') > guests.indexOf('guestDialog(\'remove\', g)'), 'sức chứa dưới thẻ khách');
  assert.ok(guests.indexOf('guests.hint }}') > guests.indexOf('capacityText; as cap'), 'gợi ý sau sức chứa');
  assert.match(html('reservation-transactions-tab.component.html'), /<g-simple-table class="pms-table-m3 pms-table-bordered" /, 'bảng nhóm Folio có vạch cột');
  for (const tab of ['history']) {
    const view = html(`reservation-${tab}-tab.component.html`);
    assert.match(view, /<g-simple-table class="pms-table-m3 pms-table-m3--rows" /, tab);
    assert.ok(!/mono: true/.test(ts(`reservation-${tab}-tab.component.ts`)), `${tab}: bỏ chữ mono`);
  }
  assert.match(ts('reservation-history-tab.component.ts'), /key: 'at', label: 'reservation\.history\.col\.at', width: '160px'/);
  const styles = (raw(DIR, 'detail', 'reservation-detail.component.ts').match(/styles: \[`([\s\S]*?)`\]/) ?? [])[1] ?? '';
  assert.ok(!/!important|#[0-9a-fA-F]{3,6}\b|rgba?\(/.test(styles.replace(/\/\*[\s\S]*?\*\//g, '')), 'không !important, không màu cứng');
});

// ───────────── (2) NỐI DÂY — «KHÔNG ĐƯỢC MẤT» ─────────────

const KEEP = {
  'đầu hộp + dải': [
    ['badge khách sạn đã đổi', /@if \(readOnlyBadge === 'hotel'\) \{\s*<span class="g-status g-status--error" role="alert">/],
    ['nút đầu hộp theo quyền', /@if \(a\.out && !a\.primary && a\.show !== false\)[\s\S]*@if \(a\.out === false && a\.show !== false\)[\s\S]*@if \(a\.primary && a\.show !== false\)/],
    ['khung xương theo loadGate', /<div class="g-card g-card--band" summary-band aria-hidden="true"><g-skeleton \[class\.is-invisible\]="!loadGate\.shown"/],
    ['mờ khi nạp lại tiền', /summary-band role="group" \[class\.rv-band--busy\]="moneyLoading"/],
    ['aria-busy ô tiền', /data-money \[attr\.aria-busy\]="moneyLoading \? 'true' : null"/],
    ['nút nạp lại tiền', /\(click\)="retryMoney\(\)"/],
    ['«Đã ẩn danh»', /\{\{ 'reservation\.band\.anonymized' \| translate \}\}/],
    ['«—» khi lỗi tiền', />—<g-button type="text" size="sm" color="neutral" icon="refresh" iconOnly/],
    ['tooltip đếm trạng thái', /data-band="status"[\s\S]{0,400}\[attr\.title\]="statusCountText \|\| null"/],
    ['tooltip số dư', /#rvBalTip="matTooltip" \[matTooltip\]="'reservation\.band\.balanceTip' \| translate"/],
  ],
  lưới: [
    ['dải hướng dẫn Sửa giá', /@if \(editing\) \{[\s\S]{0,200}class="rv-guide/],
    ['ô nhập giá trong lưới', /@if \(editing && c\.editable && inlineInputs && priceOptions\[c\.key\]\) \{\s*<ct-money /],
    ['bấm ô chọn khi Sửa giá', /\(click\)="onCellClick\(row, n\.day, \$event\)"/],
    ['roomsFailed + tải lại', /@if \(roomsFailed\) \{\s*<g-error-state title="reservation\.room\.loadError" \(retry\)="reload\(\)" \/>/],
    ['gridView.mark', /@if \(gridView\.mark\) \{ <mat-spinner class="spinner-xs"/],
    ['gridView.dim', /\[class\.is-loading\]="gridView\.dim"/],
    ['«Xoá bộ lọc»', /\(click\)="clearFilter\(\)">\{\{ 'reservation\.grid\.clearFilter' \| translate \}\}/],
    ['icon cần xếp lại', /@if \(row\.room\?\.needsReassign\) \{ <mat-icon [^>]*\[attr\.aria-label\]="'reservation\.room\.needsReassign' \| translate">sync_problem<\/mat-icon> \}/],
    ['tooltip ô giá', /<div class="rv-cell" \[matTooltip\]="c\.tip"/],
    ['chữ đọc màn hình ô giá', /@if \(c\.srText\) \{ <span class="g-sr-only">\{\{ c\.srText \}\}<\/span> \}/],
    ['câu vượt trần lô', /batchLimitHit \? 'reservation\.batch\.limit' : 'reservation\.batch\.selected'/],
    ['phân trang máy chủ', /<mat-paginator footer-paginator [\s\S]*?\(page\)="onRoomsPage\(\$event\)"/],
    ['lọc trong cột', /\[\(findValue\)\]="gridFind" \(findChange\)="onFind\(\$event\)"/],
    ['tìm tên khách', /\[search\]="guestSearch" \(searchChange\)="onGuestSearch\(\$event\)"/],
    ['thao tác lô', /\[bulkActions\]="batchBulkActions"/],
    ['tick từng phòng', /\(ngModelChange\)="toggleBatch\(row\.room!, \$event\)"/],
  ],
  'bảng phòng': [
    ['bảng «Sửa giá»', /@if \(editing\) \{\s*[\s\S]{0,400}@for \(n of nightCols; track n\.key\)|@for \(n of nightCols; track n\.key\)/],
    ['thông báo khách sạn đã đổi', /@if \(hotelChanged\) \{\s*<div class="g-note" role="status"><mat-icon>lock<\/mat-icon><span class="g-note__body">\{\{ 'reservation\.panel\.readOnlyHotel' \| translate \}\}/],
    ['plan.disabled', /@if \(plan\.disabled\[op\]; as why\) \{\s*<g-button [^>]*\[disabled\]="true" \[matTooltip\]="why"/],
    ['opBusy', /\[loading\]="opBusy\(op\)" \(click\)="runRoomOp\(op, room\)"/],
    ['guestWriteAllowed (thêm khách)', /@if \(guestWriteAllowed\(room\)\) \{\s*<span class="rv-guests-acts">/],
    ['tick «Không có giấy tờ»', /@if \(guestWriteAllowed\(room\) && !g\.checkOutTime && g\.documentState !== 'Enough'\) \{\s*<ct-checkbox \[ngModel\]="g\.noIdDocument" \[disabled\]="noIdBusy\.has\(g\.id\)" \(ngModelChange\)="toggleNoId\(g\)"/],
    ['menu khách', /@if \(guestWriteAllowed\(room\) && !g\.checkOutTime\) \{\s*<g-row-actions [\s\S]*?guestDialog\('time', g\)[\s\S]*?\[disabled\]="lastGuest\(g\)" \(click\)="guestDialog\('remove', g\)"/],
    ['người đại diện theo representativeGuestName', /@if \(room\.representativeGuestName && room\.representativeGuestName === g\.fullName\)/],
    ['cảnh báo sức chứa', /@if \(capacityText; as cap\)/],
    ['câu gợi ý của máy chủ', /@if \(guests\.guests\.length && guests\.hint\) \{[^\n]*\{\{ guests\.hint \}\}/],
    ['lý do thiếu giấy tờ', /@if \(g\.documentReason\) \{ \(\{\{ g\.documentReason \}\}\) \}/],
    ['giờ khách ra', /@if \(g\.checkOutTime\) \{ → \{\{ g\.checkOutTime \| date:/],
    ['ca chỉ xem', /\} @else if \(readOnly\) \{\s*<span class="g-text--xs g-text--muted g-cluster">/],
  ],
};

for (const [area, items] of Object.entries(KEEP)) {
  test(`«Không được mất» sau #121 — ${area} (${items.length} mục)`, () => {
    const page = html();
    const lost = items.filter(([, pattern]) => !pattern.test(page)).map(([name]) => name);
    assert.deepEqual(lost, []);
  });
}

test('«Không được mất» — vào ô giá bằng bàn phím (nút mã phòng + ô nhập trong lưới), xuất Excel theo quyền, mở lịch sử lọc sẵn phòng đang chọn', () => {
  const src = ts();
  assert.match(between(html(), '<ng-template gSimpleCell="room"', '</ng-template>'), /<button type="button" class="rv-code g-text--strong"[\s\S]*?\(click\)="onRoomCell\(row, \$event\)"/, 'nút thật ⇒ Enter / Space chọn được');
  assert.match(code(raw(DIR, 'detail', 'reservation-price-edit.ts')), /onRoomCell\(row: PriceRowView, event: MouseEvent \| KeyboardEvent\): void \{\s*event\.stopPropagation\(\);\s*if \(!this\.editing\) \{ this\.onRowClick\(row\); return; \}\s*this\.takePick\(pickRow\(/);
  assert.match(raw(DIR, 'detail', 'reservation-detail.component.ts'), /\.rv-code:focus-visible \{ outline: 2px solid var\(--g-color-primary\)/);
  assert.match(code(raw(DIR, 'detail', 'reservation-price-edit.ts')), /this\.inlineInputs = keys\.length > 0 && keys\.length <= PRICE_INLINE_MAX;/);
  assert.match(src, /label: t\('reservation\.export\.button'\), show: this\.hasRole\(this\.data\.roleKey\.Export\) && !this\.hotelChanged, disabled: this\.exportDisabled, readSafe: true, click: \(\) => this\.exportRooms\(\)/);
  assert.match(src, /openRoomHistory\(\): void \{\s*if \(!this\.selected\) return;\s*this\.historyRoomId = this\.selected\.id;\s*this\.tabIndex = 3;/);
});
