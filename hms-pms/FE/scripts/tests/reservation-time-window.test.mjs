// =============================================================================
// reservation-time-window.test.mjs — ĐỢT dev «chốt» 2026-12-04 (Reservation decisions #103, #104 + DT-D1…D3 hộp chi tiết + hộp Tạo đơn 3xl).
//   R1 (#103, thay #98): thuê NGÀY — giờ nhận / trả MẶC ĐỊNH theo cấu hình, CHO CHỌN TAY (ô mở; điền giờ chuẩn khi mở / khi về Theo ngày; đổi ngày không ghi đè).
//   R2 (#104): Tồn theo KHOẢNG THỜI GIAN — tải lại Tồn gửi đủ ngày + giờ nhận / trả.
//   D1–D3: lưới giá hộp chi tiết — v2 (decisions #108, UI-06-01-18): «Loại phòng» nhận phần dư, «Tổng» 130 px sát đêm cuối + dính phải; thanh cuộn mảnh; MỘT vạch dưới hàng chip.
//   Hộp Tạo đơn `dialog-3xl` (1440 px).
//   Giới hạn nói thẳng: KHÔNG dựng component Angular / không đo bố cục thật (ảnh 1920 do điều phối chụp). Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR`.
//   Chạy: `node --test scripts/tests/reservation-time-window.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { loadTs, APP } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
let u;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'reservation.create.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

// ─────────── R1 ───────────

test('R1 #103: thuê ngày ô giờ MỞ (chỉ khoá Ngày / Giờ nhận khi đã Check-in); lô Thêm phòng giữ giờ chọn tay, chỉ ngày ⇒ giờ chuẩn', () => {
  assert.deepEqual(u.stayTimeLocks(0), { stayFrom: false, timeIn: false, timeOut: false });
  assert.deepEqual(u.stayTimeLocks(0, true), { stayFrom: true, timeIn: true, timeOut: false });
  assert.equal(u.stayStampOf(0, '2026-12-05T10:15', '14:00'), '2026-12-05T10:15');
  assert.equal(u.stayStampOf(0, '2026-12-05', '14:00'), '2026-12-05T14:00');
  assert.equal(u.stayStampOf(1, '2026-12-05', '14:00'), '2026-12-05', 'thuê giờ giữ nguyên');
  assert.equal(u.stayStampOf(0, null, '14:00'), null);
});

test('R1 #103: đổi ngày KHÔNG ghi đè giờ đã chọn (hộp Sửa phòng-đơn); ô trống mới điền', () => {
  assert.equal(u.editDayTime(0, '2026-12-09', '16:45', '2026-12-05T14:00', '14:00'), null);
  assert.equal(u.editDayTime(0, '2026-12-09', null, '2026-12-05T14:00', '14:00'), '14:00');
  const room = code(raw(DIR, 'room', 'reservation-room-form.component.ts'));
  assert.match(room, /editDayTime\(RENTAL\.Day, v\.stayFrom, v\.timeIn, toStamp\(this\.room\.checkInTime\), std\.timeIn\)/, 'truyền giờ đang ở ô');
  assert.match(room, /editDayTime\(RENTAL\.Day, v\.stayTo, v\.timeOut, toStamp\(this\.room\.checkOutTime\), std\.timeOut\)/);
});

test('R1 #103: Tạo đơn — về Theo ngày điền giờ chuẩn; chú thích ô giờ «Mặc định giờ chuẩn khách sạn; chỉnh nếu khách báo nhận sớm / trả muộn» (vi + en)', () => {
  const ts = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  assert.match(ts, /if \(allowed === RENTAL\.Day\) \{[\s\S]{0,400}this\.form\.patchValue\(\{ timeIn: this\.stdTimes\.timeIn, timeOut: this\.stdTimes\.timeOut \}, \{ emitEvent: false \}\);/);
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json')).reservation;
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json')).reservation;
  assert.equal(vi.create.hint.stdTime, 'Mặc định giờ chuẩn khách sạn; chỉnh nếu khách báo nhận sớm / trả muộn');
  assert.match(en.create.hint.stdTime, /^Defaults to the hotel standard time; adjust if/);
  assert.match(vi.batch.dayTimeHint, /^Mặc định giờ chuẩn khách sạn; chỉnh nếu khách báo nhận sớm \/ trả muộn/);
});

// ─────────── R2 ───────────

test('R2 #104: tải lại Tồn gửi NGÀY + GIỜ nhận / trả (nhận sớm / trả muộn đổi Tồn); báo giá vẫn theo ngày', () => {
  const q = u.stockQuery(0, '2026-12-03T10:00', '2026-12-05T15:00', 7);
  assert.deepEqual(q.availability, { from: '2026-12-03T10:00', to: '2026-12-05T15:00' });
  assert.deepEqual(q.quote, { partnerGroupId: 7, rentalType: 0, from: '2026-12-03', to: '2026-12-05' });
});

// ─────────── D1–D3 ───────────

test('DT-D1 → V2-7 (UI-06-01-18 dev chốt CÓ): ít đêm ⇒ «Loại phòng» nhận phần dư (bảng = đúng bề ngang khung, không mảng trắng), «Tổng» 130 px SÁT đêm cuối và vẫn dính mép phải; nhiều đêm ⇒ Loại phòng giữ tối thiểu, cuộn ngang', async () => {
  const { mod: d, cleanup } = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  cleanups.push(cleanup);
  assert.equal(d.GRID_TOTAL_WIDTH, 130);
  // #113 → #121: khung 1480 px, 3 đêm: 5 cột trái (500) + «Nhận / Trả» 116 + 3 × 110 + nhóm dính phải (434) = 1380 ⇒ Loại phòng = 116 + (1480 − 1380) = 216 (4 đêm nay đã quá khung)
  assert.equal(d.typeColumnWidth(1480, 3), 216, 'Loại phòng nhận phần dư');
  assert.equal(d.gridWidth(3) - 116 + d.typeColumnWidth(1480, 3), 1480, 'bảng = đúng bề ngang khung (nhóm phải sát mép phải, sát đêm cuối)');
  assert.equal(d.typeColumnWidth(900, 30), 116, 'nhiều đêm ⇒ tối thiểu 116 px (cuộn ngang)');
  assert.equal(d.typeColumnWidth(1490.7, 4), 116, 'vừa khít ⇒ tối thiểu (làm tròn xuống, không tràn 1 px)');
  assert.equal(d.typeColumnWidth(1491.2, 4), 117, 'dư 1 px ⇒ nhận đúng 1 px');
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(ts, /\{ key: 'total', label: 'reservation\.grid\.total', type: 'number', decimals: 0, width: `\$\{GRID_TOTAL_WIDTH\}px`, headerTooltip: 'reservation\.grid\.totalTip', value: \(row\) => row\.total \}/, 'Tổng 130 px cố định');
  assert.match(ts, /\{ key: 'type', label: 'reservation\.grid\.colType', width: `var\(--rv-type-w, \$\{GRID_LEFT_COLS\[3\]\.width\}px\)`/, 'Loại phòng theo biến màn đo');
  assert.match(ts, /const type = typeColumnWidth\(frame\.clientWidth, this\.shownCols\.length, this\.nightWidth, end, this\.timesWidth\);(?:[ \t]*\/\/[^\n]*)?\s*if \(type !== this\.typePx\) \{ this\.typePx = type; host\.style\.setProperty\('--rv-type-w', `\$\{type\}px`\); \}/);
  assert.match(code(raw(DIR, 'detail', 'reservation-detail.component.html')), /\[stickyEnd\]="gridStickyEnd"/, '#113 / #114: nhóm dính mép phải (lõi) — 4 cột khi khung rộng, chỉ «Tổng» khi hẹp');
});

test('DT-D2 / D3 (v2 V2-5): thanh cuộn ngang mảnh, rãnh cùng nền hàng tổng; MỘT đường dưới hàng chip = khuôn .g-table-wrap + g-list-toolbar + bảng [framed]=false của lõi (không CSS tự vẽ vạch)', () => {
  const ts = raw(DIR, 'detail', 'reservation-detail.component.ts');
  const css = (ts.match(/styles: \[`([\s\S]*?)`\]/) ?? [])[1] ?? '';
  const grid = css.match(/\.rv-grid \{[^}]*\}/)?.[0] ?? '';
  assert.match(grid, /scrollbar-color: var\(--g-color-outline-variant\) var\(--g-color-surface-container-low\);/, 'scrollbar-color di truyền xuống khung cuộn của lõi');
  assert.match(code(ts), /this\.gridFrame\.style\.scrollbarWidth = 'thin';/, 'scrollbar-width không di truyền ⇒ đặt lên khung');
  assert.ok(!/border-top: 0|border-bottom-width: 0|\.rv-top/.test(css), 'không tự sửa vạch');
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  assert.match(html, /<div class="g-table-wrap rv-grid"[^>]*>[\s\S]*?<g-list-toolbar [\s\S]*?<g-simple-table #rvGrid [^>]*\[framed\]="false"/);
});

// ─────────── Hộp Tạo đơn 2xl ───────────

test('Hộp Tạo đơn mở `dialog-2xl` (1200 px — ĐỔI 2026-12-04 theo dev «rộng quá, dùng 2xl thôi»); bảng chọn phòng vẫn đủ chỗ (cột cố định + Loại phòng ≥ 200 px trong cột trái của 2xl)', () => {
  const list = code(raw(DIR, 'reservation.component.ts'));
  assert.match(list, /this\.dialog\.open\(ReservationCreateFormComponent, \{[\s\S]{0,400}panelClass: \['dialog-2xl'\]/);
  assert.ok(!/dialog-3xl/.test(list.match(/openCreate\(\): void \{[\s\S]*?\n {2}\}/)?.[0] ?? ''), 'không còn 3xl ở openCreate');
  assert.ok(780 - u.fixedColumnsPx(u.CREATE_COLUMN_WIDTHS) >= 200);
  // decisions #108 (dev chốt 2xl 2026-12-04): Sơ đồ phòng mở CÙNG hộp Tạo đơn ⇒ CÙNG cỡ 2xl (trước: dialog-xl ⇒ bảng chọn phòng chật).
  const plan = code(raw(DIR, '..', 'room-plan', 'room-plan.links.ts'));
  const create = plan.match(/export function openReservationCreate\([\s\S]*?\n\}/)?.[0] ?? '';
  assert.match(create, /host\.dialog\.open\(ReservationCreateFormComponent, \{[\s\S]{0,400}panelClass: \['dialog-2xl'\]/, 'Sơ đồ phòng: hộp Tạo đơn 2xl');
  assert.ok(!/dialog-xl'/.test(create), 'không còn dialog-xl ở hộp Tạo đơn của Sơ đồ phòng');
});
