// =============================================================================
// reservation-list-130.test.mjs — đợt #130 (dev chốt 2026-12-10) của trang DANH SÁCH đơn: 3 chỉnh nhỏ phía giao diện (mục 3 «sắp xếp theo Lưu trú» DỪNG ở máy chủ — xem decisions #130).
//   (1) Dòng phụ «Phòng · Khách» ở cột Lưu trú: `roomsLine` (hàm thuần THẬT) — 1 mã / 2 mã / «+N» / có phòng chưa xếp / toàn chưa xếp / bản API cũ / đơn Huỷ – Không đến / thiếu số phòng; tooltip đủ mã, cắt thì «…»;
//       mẫu ô: MỘT dòng cắt «…» có title, «N chưa xếp» tông cảnh báo đứng ĐẦU, KHÔNG SCSS riêng / lớp tự chế.
//   (2) Chip lối tắt «Chưa xếp hôm nay» (id 6, cuối hàng): `RESERVATION_SHORTCUTS`, nhãn vi / en, khớp enum BE.
//   (3) Số dư Folio ÂM ở DANH SÁCH viết «Dư 950.000» (`listTotalView` — chạy qua MÃ THẬT của component bằng _box-harness `lineBox`), số dương / 0 giữ; `totalView` / `balanceView` DÙNG CHUNG không đổi.
//   Giới hạn nói thẳng: không dựng component Angular / DOM — chỗ tô màu / cắt «…» thật chỉ canh bằng tên lớp + ảnh ui-snap. Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/reservation-list-130.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { loadTs, APP, ROOT } from './_ts-loader.mjs';
import { BOXES, DIR as BOX_DIR } from './_box-harness.mjs';
import { lineBox } from './_grid-box.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const CORE_UI = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
const lookup = (dict, key) => key.split('.').reduce((o, k) => (o && typeof o === 'object' ? o[k] : undefined), dict);
/** `translate.instant` THẬT-hoá: bản dịch vi / en có nội suy `{{x}}` (ca test so CHỮ hiện ra). */
const makeT = (dict) => (key, params) => String(lookup(dict, key) ?? key).replace(/\{\{(\w+)\}\}/g, (_, k) => String(params?.[k] ?? ''));
const tVi = makeT(vi);
const tEn = makeT(en);
const html = () => code(raw(DIR, 'reservation.component.html'));

const cleanups = [];
let u;
before(async () => {
  const util = await loadTs(join(DIR, 'reservation.list.util.ts'), { stubs: { '@core/utils/money.util': raw(CORE_UI, 'core', 'utils', 'money.util.ts') } });
  u = util.mod;
  cleanups.push(util.cleanup);
  BOXES.list = ['.', 'reservation'];   // component của trang danh sách nằm ở gốc thư mục module
  assert.equal(BOX_DIR, DIR, 'hộp test đọc cùng thư mục với test (RESERVATION_FE_DIR)');
});
after(() => cleanups.forEach((c) => c?.()));

const [NOSHOW, BOOKED, CANCEL, CHECKIN] = [0, 1, 2, 3];
/** Một dòng danh sách tối thiểu cho `roomsLine`. */
const row = (over = {}) => ({ status: BOOKED, roomCount: 1, guestCount: 2, roomCodes: ['P101'], unassignedRoomCount: 0, ...over });

// ───────────────────────────── (1) Dòng phụ «Phòng · Khách» ─────────────────────────────

test('Dòng phụ phòng: MỘT mã · hai mã · «+N» phòng đã xếp còn lại · số khách', () => {
  assert.deepEqual(u.roomsLine(row({ roomCount: 1, guestCount: 2 }), tVi), { lead: null, rest: 'P101 · 2 khách', title: 'P101 · 2 khách' });
  assert.equal(u.roomsLine(row({ roomCount: 2, guestCount: 5, roomCodes: ['P101', 'P102'] }), tVi).rest, 'P101, P102 · 5 khách');
  // ví dụ của dev: 3 phòng · 12 khách ⇒ «P101, P102 +1 · 12 khách»
  const three = u.roomsLine(row({ roomCount: 3, guestCount: 12, roomCodes: ['P101', 'P102', 'P103'] }), tVi);
  assert.equal(three.rest, 'P101, P102 +1 · 12 khách');
  assert.equal(three.lead, null);
  assert.equal(three.title, 'P101, P102, P103 · 12 khách', 'tooltip liệt kê mọi mã máy chủ trả, không cắt khi máy chủ không cắt');
  // «+N» = roomCount − unassignedRoomCount − số mã hiện (máy chủ cắt ở 10 mã: «+8» với 10 phòng đã xếp)
  const ten = u.roomsLine(row({ roomCount: 100, guestCount: 200, roomCodes: Array.from({ length: 10 }, (_, i) => `P${i + 1}`) }), tVi);
  assert.equal(ten.rest, 'P1, P2 +98 · 200 khách');
  assert.equal(ten.title, 'P1, P2, P3, P4, P5, P6, P7, P8, P9, P10 … · 200 khách', 'máy chủ đã cắt (10 < 100 phòng đã xếp) ⇒ «…» ở cuối danh sách mã');
  assert.equal(u.roomsLine(row({ roomCount: 100, roomCodes: ['A', 'B'], unassignedRoomCount: 98 }), tVi).rest.startsWith('A, B · '), true, '98 chưa xếp + 2 đã xếp hiện ⇒ không «+N»');
});

test('Dòng phụ phòng: có phòng chưa xếp ⇒ «N chưa xếp» đứng ĐẦU (ưu tiên khi hẹp); toàn chưa xếp ⇒ chỉ chưa xếp + khách', () => {
  const mixed = u.roomsLine(row({ roomCount: 4, guestCount: 8, roomCodes: ['P101', 'P102'], unassignedRoomCount: 2 }), tVi);
  assert.equal(mixed.lead, '2 chưa xếp');
  assert.equal(mixed.rest, 'P101, P102 · 8 khách', 'đã xếp 2 = số mã hiện ⇒ không «+N»');
  assert.equal(mixed.title, '2 chưa xếp · P101, P102 · 8 khách');
  const more = u.roomsLine(row({ roomCount: 5, guestCount: 8, roomCodes: ['P101', 'P102', 'P103'], unassignedRoomCount: 1 }), tVi);
  assert.equal(more.rest, 'P101, P102 +2 · 8 khách', '5 − 1 chưa xếp − 2 hiện = +2');
  const none = u.roomsLine(row({ roomCount: 3, guestCount: 6, roomCodes: [], unassignedRoomCount: 3 }), tVi);
  assert.deepEqual(none, { lead: '3 chưa xếp', rest: '6 khách', title: '3 chưa xếp · 6 khách' });
  assert.equal(u.roomsLine(row({ roomCount: 2, guestCount: 4, roomCodes: ['P1'], unassignedRoomCount: 1 }), tEn).lead, '1 unassigned', 'bản en');
  assert.equal(u.roomsLine(row({ roomCount: 2, guestCount: 4, roomCodes: ['P1'], unassignedRoomCount: 1 }), tEn).rest, 'P1 · 4 guests');
});

test('Dòng phụ phòng: giữ «N phòng · M khách» khi API cũ chưa trả mã, đơn Huỷ / Không đến, hoặc không mã lẫn chưa xếp; thiếu số phòng ⇒ không dòng', () => {
  const legacy = (r) => u.roomsLine(r, tVi);
  assert.equal(legacy({ status: BOOKED, roomCount: 3, guestCount: 12 }).rest, '3 phòng · 12 khách', 'API cũ: không có roomCodes');
  assert.equal(legacy({ status: BOOKED, roomCount: 3, guestCount: 12, roomCodes: null }).lead, null);
  assert.equal(legacy(row({ status: CANCEL, roomCount: 2, guestCount: 4, roomCodes: ['P101'], unassignedRoomCount: 0 })).rest, '2 phòng · 4 khách', 'đơn Huỷ giữ cách hiện cũ');
  assert.equal(legacy(row({ status: NOSHOW, roomCount: 2, guestCount: 4, roomCodes: ['P101', 'P102'], unassignedRoomCount: 1 })).rest, '2 phòng · 4 khách', 'đơn Không đến giữ cách hiện cũ, không «chưa xếp»');
  assert.equal(legacy(row({ status: CANCEL, roomCount: 2, roomCodes: ['P101'], unassignedRoomCount: 1 })).lead, null);
  assert.equal(legacy(row({ roomCount: 2, guestCount: 4, roomCodes: [], unassignedRoomCount: 0 })).rest, '2 phòng · 4 khách', 'không mã, không chưa xếp (dữ liệu lạ) ⇒ dòng cũ, không vỡ');
  assert.equal(legacy(row({ status: CHECKIN, roomCount: 1, guestCount: 0 })).rest, 'P101 · 0 khách');
  assert.equal(legacy({ status: BOOKED }), null, 'thiếu roomCount ⇒ không dòng phụ');
  assert.equal(legacy({ status: BOOKED, roomCount: 2, roomCodes: ['P1', 'P2'], unassignedRoomCount: undefined }).rest, 'P1, P2 · 0 khách', 'thiếu guestCount ⇒ 0; thiếu số chưa xếp ⇒ 0');
});

test('Mẫu ô Lưu trú: MỘT dòng phụ cắt «…» có title, «N chưa xếp» tông cảnh báo `g-text--warn` đứng ĐẦU; chỉ lớp lõi — KHÔNG SCSS riêng, KHÔNG style tay', () => {
  const h = html();
  const start = h.indexOf("@case ('arrival') {");
  assert.ok(start >= 0, 'có ô arrival');
  const cell = h.slice(start, h.indexOf('@case (', start + 8));
  assert.match(cell, /@if \(roomsLineOf\(element\); as line\) \{\s*<span class="g-text--xs g-text--muted g-text--truncate" \[attr\.title\]="line\.title">/, 'phần tử cắt «…» mang title');
  assert.match(cell, /@if \(line\.lead\) \{ <span class="g-text--warn">\{\{ line\.lead \}\}<\/span><span aria-hidden="true"> · <\/span> \}\{\{ line\.rest \}\}/, 'chưa xếp (cảnh báo) → dấu chấm giữa → mã phòng · khách');
  assert.ok(cell.indexOf('line.lead') < cell.indexOf('line.rest'), 'chưa xếp đứng trước mã phòng / số khách');
  assert.doesNotMatch(cell, /roomsGuestsParams|style=|!important|::ng-deep|<mat-select|<mat-chip/, 'không lớp / style tự chế, không control Material thô');
  const classes = [...cell.matchAll(/class="([^"]*)"/g)].flatMap((m) => m[1].split(/\s+/)).filter((c) => c);
  assert.ok(classes.length > 0 && classes.every((c) => /^(g-|pms-)/.test(c)), 'chỉ lớp lõi g-* (hoặc pms-*): ' + classes.join(' '));
  const scss = readdirSync(DIR, { recursive: true }).filter((f) => String(f).endsWith('.scss'));
  assert.deepEqual(scss, [], 'module Reservation CẤM SCSS riêng');
  assert.equal(readFileSync(join(DIR, 'reservation.component.ts'), 'utf8').includes("width: '168px', cell: cellText(), find: findDateRange({ compact: true })"), true, 'cột Lưu trú giữ 168 px, chưa nới (ảnh thật chưa chứng minh cần)');
});

test('Cột «Lưu trú» sắp được (decisions #131): khoá arrival không còn sortable:false, các cột tính khác vẫn tắt', () => {
  const ts = readFileSync(join(DIR, 'reservation.component.ts'), 'utf8');
  const colOf = (key) => ts.split(/\r?\n/).find((l) => l.includes(`col('${key}',`)) ?? '';
  assert.ok(colOf('arrival') && !colOf('arrival').includes('sortable: false'), 'bấm tiêu đề «Lưu trú» gửi sortBy=arrival');
  for (const key of ['status', 'ordererFullName', 'partnerName', 'totalAmount']) assert.ok(colOf(key).includes('sortable: false'), key + ' vẫn tắt sắp');
});

// ───────────────────────────── (2) Chip «Chưa xếp hôm nay» ─────────────────────────────

test('Chip lối tắt «Chưa xếp hôm nay»: id 6 ở CUỐI hàng, khoá `unassigned`, nhãn vi / en, khớp enum BE; 1–5 giữ nguyên', () => {
  assert.deepEqual(u.RESERVATION_SHORTCUTS.at(-1), { id: 6, key: 'unassigned' });
  assert.deepEqual(u.RESERVATION_SHORTCUTS.slice(0, 5).map((s) => `${s.id}:${s.key}`), ['1:arrivalToday', '2:departureToday', '3:inHouse', '4:overdueHold', '5:owing']);
  assert.equal(lookup(vi, 'reservation.list.shortcut.unassigned'), 'Chưa xếp hôm nay');
  assert.equal(lookup(en, 'reservation.list.shortcut.unassigned'), 'Unassigned today');
  assert.equal(u.shortcutOptions((k) => lookup(vi, k)).at(-1).name, 'Chưa xếp hôm nay');
  assert.match(raw(BE, 'Application', 'DTO', 'EReservationShortcut.cs'), /Unassigned = 6,/);
  assert.match(code(raw(DIR, 'reservation.component.ts')), /order: RESERVATION_SHORTCUTS\.map\(\(s\) => s\.id\)/, 'thứ tự chip của lõi = thứ tự danh mục (6 đứng cuối)');
});

// ───────────────────────────── (3) Số dư Folio âm ⇒ «Dư x» ─────────────────────────────

test('Số dư Folio của DANH SÁCH: âm ⇒ «Dư 950.000» (xanh + tooltip «Khách đang dư»); dương và 0 giữ nguyên; không số ⇒ «—»', () => {
  assert.deepEqual(u.listTotalView(-950_000, tVi), { text: 'Dư 950.000', cls: 'g-text--success', tipKey: 'reservation.list.balanceCredit' });
  assert.equal(u.listTotalView(-950_000, tEn).text, 'Credit 950.000');
  assert.equal(u.listTotalView(-1, tVi).text, 'Dư 1');
  assert.deepEqual(u.listTotalView(350_000, tVi), { text: '350.000', cls: 'g-text--warn', tipKey: 'reservation.list.remainingOwe' });
  assert.deepEqual(u.listTotalView(0, tVi), { text: '0', cls: 'g-text--muted', tipKey: null });
  assert.deepEqual(u.listTotalView(null, tVi), { text: '—', cls: '', tipKey: null });
  assert.deepEqual(u.listTotalView(Number.NaN, tVi), { text: '—', cls: '', tipKey: null });
  assert.equal(lookup(vi, 'reservation.list.creditText'), 'Dư {{v}}');
  assert.equal(lookup(en, 'reservation.list.creditText'), 'Credit {{v}}');
});

test('Hàm DÙNG CHUNG không đổi: totalView / balanceView vẫn «−950.000» (dải đầu hộp chi tiết, màn khác); chỉ cột danh sách dùng biến thể riêng', () => {
  assert.equal(u.totalView(-950_000).text, '−950.000');
  assert.equal(u.balanceView(-950_000).text, '−950.000');
  assert.equal(u.balanceView(-950_000, 'x').tipKey, 'reservation.list.balanceCredit');
  const h = html();
  assert.match(h, /@let total = listTotalView\(element\.totalAmount\);/);
  assert.doesNotMatch(h, /\btotalView\(/, 'mẫu danh sách không còn gọi hàm dùng chung');
  assert.match(code(raw(DIR, 'detail', 'reservation-detail.component.ts')), /get balanceShown\(\) \{ return totalView\(/, 'dải đầu hộp chi tiết vẫn totalView (dấu «−»)');
});

test('Component nối hàm thuần với bản dịch THẬT: `listTotalView` và `roomsLineOf` chạy mã của reservation.component.ts', () => {
  const deps = { listTotalView: u.listTotalView, roomsLine: u.roomsLine };
  const box = lineBox('readonly listTotalView', deps, { translate: { instant: tVi } }, 'list');
  assert.equal(box.listTotalView(-950_000).text, 'Dư 950.000');
  assert.equal(box.listTotalView(950_000).text, '950.000');
  const enBox = lineBox('readonly listTotalView', deps, { translate: { instant: tEn } }, 'list');
  assert.equal(enBox.listTotalView(-5).text, 'Credit 5');
  const rooms = lineBox('readonly roomsLineOf', deps, { translate: { instant: tVi } }, 'list');
  assert.equal(rooms.roomsLineOf(row({ roomCount: 3, guestCount: 12, roomCodes: ['P101', 'P102', 'P103'], unassignedRoomCount: 0 })).rest, 'P101, P102 +1 · 12 khách');
  assert.equal(rooms.roomsLineOf({ status: BOOKED, roomCount: 3, guestCount: 12 }).rest, '3 phòng · 12 khách', 'API cũ');
});

test('DTO BE ↔ model FE: roomCodes / unassignedRoomCount (chỉ THÊM, tuỳ chọn) và cắt 10 mã', () => {
  const dto = raw(BE, 'Application', 'DTO', 'ReservationDTO.cs');
  assert.match(dto, /public List<string>\? RoomCodes \{ get; set; \}/);
  assert.match(dto, /public int UnassignedRoomCount \{ get; set; \}/);
  const model = raw(DIR, 'reservation.model.ts');
  assert.match(model, /roomCodes\?: string\[\] \| null; unassignedRoomCount\?: number \| null;/);
  assert.match(raw(BE, 'Application', 'ReservationListRooms.cs'), /public const int MaxCodes = 10;/);
  assert.match(raw(BE, 'Application', 'ReservationListRooms.cs'), /\.Take\(MaxCodes\)/);
});
