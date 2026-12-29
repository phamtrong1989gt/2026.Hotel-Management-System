// =============================================================================
// reservation-stable-load.test.mjs — NỐI DÂY chống nháy của module Đặt phòng (dev 2026-12-03 «form mở lên NHÁY»). Hành vi của tiện ích (trễ khung xương,
//   nạp trước rồi mở, gọi song song, lần đầu không gộp / không gọi lặp) ở `stable-load.util.test.mjs`; tệp này canh mọi hộp DÙNG đúng tiện ích:
//   (1) mọi g-skeleton của module vô hình khi cổng chưa hiện (không chớp khi API nhanh);
//   (2) hộp vệ tinh: lượt nạp đầu là `static source`, hộp lấy qua `takeReady`, hộp đơn / danh sách mở qua `openWhenReady` với CHÍNH nguồn đó;
//   (3) hộp đơn: một lượt `loadAll` (đơn + lưới + giá + đếm + VIP + tiền) — không waterfall đơn → lưới; khung xương cùng bố cục.
//   Giới hạn nói thẳng: không dựng component Angular (không có màn thật — ui-snap). Đột biến thử trên BẢN SAO: `RESERVATION_FE_DIR`.
//   Chạy: `node --test scripts/tests/reservation-stable-load.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, statSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(...p), 'utf8');
/** Bỏ chú thích (để chữ trong chú thích không làm test xanh giả). */
const code = (s) => s.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '');
const walk = (d) => readdirSync(d).flatMap((n) => (statSync(join(d, n)).isDirectory() ? walk(join(d, n)) : [join(d, n)]));

/** Hộp vệ tinh nạp trước khi mở: [thư mục, lớp, chuỗi gọi trong static source]. */
const SATELLITES = [
  ['edit', 'ReservationEditFormComponent', /forkJoin\(\[service\.detail\(data\.id\), service\.formContext\(\)\]\)/],
  ['room', 'ReservationRoomFormComponent', /forkJoin\(\[service\.detail\(data\.reservationId\), service\.formContext\(\), room\$\]\)/],
  ['sensitive', 'ReservationSensitiveFormComponent', /forkJoin\(\[service\.detail\(data\.reservationId\), service\.formContext\(\), room\$, groups\$\]\)/],
  ['assign', 'ReservationAssignFormComponent', /return service\.emptyRooms\(data\.room\.id\);/],
  ['move', 'ReservationMoveFormComponent', /return service\.moveRooms\(data\.room\.id\);/],
  ['check-in', 'ReservationCheckInFormComponent', /return service\.checkInPrecheck\(data\.room\.id\);/],
  ['check-out', 'ReservationCheckOutFormComponent', /return service\.checkOutPrecheck\(data\.room\.id\);/],
  ['cancel', 'ReservationCancelFormComponent', /return service\.cancelPrecheck\(data\.room\.id\);/],
  ['undo', 'ReservationUndoFormComponent', /return service\.undoPrecheck\(data\.room\.id\);/],
];

test('Mọi khung xương của module VÔ HÌNH khi cổng chưa hiện (API nhanh ⇒ không chớp, vẫn giữ chỗ)', () => {
  const htmls = walk(DIR).filter((f) => f.endsWith('.html'));
  let count = 0;
  for (const f of htmls) {
    for (const m of code(readFileSync(f, 'utf8')).matchAll(/<g-skeleton\b[^>]*>/g)) {
      count++;
      const host = m[0];
      if (/\[class\.is-invisible\]="[^"]*\.shown"/.test(host)) continue;
      // khung xương SAU thao tác người dùng (kết quả nhập khách — nút đã quay) không thuộc lượt mở hộp
      if (/@if \(resultLoading\) \{\s*$/.test(code(readFileSync(f, 'utf8')).slice(0, m.index))) continue;
      // khung xương nằm trong khối bọc đã vô hình theo cổng (hộp đơn — khung xương cùng bố cục; #121 thẻ khách chờ theo cổng riêng guestsGate)
      const before = code(readFileSync(f, 'utf8')).slice(0, m.index);
      const wrap = Math.max(before.lastIndexOf('[class.is-invisible]="!loadGate.shown"'), before.lastIndexOf('[class.is-invisible]="!guestsGate.shown"'));
      assert.ok(wrap >= 0 && before.slice(wrap).split('</div>').length <= 2, `${f}: g-skeleton không theo cổng chống nháy — ${host}`);
    }
  }
  assert.ok(count >= 15, `đếm được ${count} khung xương`);
  assert.match(code(raw(DIR, 'detail', 'reservation-detail.component.ts')), /readonly guestsGate = new LoadGate\(\(\) => this\.cdr\.markForCheck\(\)\);/, 'guestsGate là cổng chống nháy thật (LoadGate)');
});

test('Hộp vệ tinh: lượt nạp đầu là static source, hộp lấy qua takeReady (lần sau gọi lại), loading / loadState lái LoadGate', () => {
  for (const [dir, cls, call] of SATELLITES) {
    const file = readdirSync(join(DIR, dir)).find((n) => n.endsWith('-form.component.ts'));
    const ts = code(raw(DIR, dir, file));
    assert.match(ts, /static source\(service: ReservationService, data: \w+/, `${dir}: có static source`);
    assert.match(ts, call, `${dir}: static source gọi đúng API`);
    assert.match(ts, new RegExp(`takeReady\\(this\\.data, \\(\\) => ${cls}\\.source\\(this\\.service, this\\.data`), `${dir}: nạp qua takeReady`);
    assert.match(ts, /this\.loadGate\.set\(value(?: === 'loading')?\)/, `${dir}: gán trạng thái nạp lái LoadGate`);
  }
});

test('Hộp đơn mở hộp vệ tinh qua openWhenReady với CHÍNH static source của hộp đó; nút quay [loading] trong lúc chờ, bấm lặp bị bỏ', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  for (const [dir, cls] of SATELLITES) {
    assert.match(ts, new RegExp(`${cls}\\.source\\(this\\.service, (?:d|data)\\b`), `hộp đơn nạp trước ${dir}`);
  }
  assert.match(ts, /this\.cancelOpening = openWhenReady\(source, \(ready\) => \{ this\.cancelOpening = null; open\(ready\); \}/);
  assert.match(ts, /if \(this\.opening !== null\) return;/, 'đang chờ một hộp ⇒ bỏ bấm lặp');
  assert.match(ts, /data: \{ \.\.\.full, ready \}/, 'hộp nhận kết quả nạp trước');
  assert.match(ts, /this\.cancelOpening\?\.\(\);/, 'đóng hộp đơn khi đang chờ ⇒ huỷ, không mở');
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  assert.equal((html.match(/\[loading\]="opBusy\(op\)"/g) ?? []).length, 3, 'nút thao tác phòng (chính + phụ + nút thẳng của mục ⋮ đơn lẻ — S9, dev 2026-12-24) quay khi chờ');
  assert.equal((html.match(/\[loading\]="a\.loading \?\? false"/g) ?? []).length, 3, 'nút đầu hộp quay khi chờ (phụ + chính + nút thẳng của mục ⋮ đơn lẻ — S9, dev 2026-12-24)');

  const list = code(raw(DIR, 'reservation.component.ts'));
  assert.match(list, /openWhenReady\(ReservationCreateFormComponent\.source\(this\.service\), \(ready\) =>/, 'Tạo đơn: nạp ngữ cảnh trước khi mở');
  assert.match(list, /loading: this\.openingCreate/, 'nút Thêm mới quay khi chờ');
});

test('Hộp đơn: MỘT lượt loadAll (đơn + lưới + giá + đếm + VIP + tiền song song), vẽ một lần; nguồn phụ mềm; khung xương theo cổng', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  const reload = ts.slice(ts.indexOf("  reload(cause: GridLoadCause = 'reload'): void {"), ts.indexOf('  private loadSystemDate('));   // #109: reload nhận lý do nạp (mục 6)
  assert.ok(reload.length > 0, 'tìm thấy reload(cause)');
  assert.match(reload, /loadAll\(\{\s*detail: this\.service\.detail\(this\.data\.id\),\s*rooms: this\.service\.rooms\(params\),\s*grid: this\.service\.priceGrid\(params\),\s*counts: this\.service\.roomCounts\(\{ reservationId: this\.data\.id \}\),\s*vip: this\.service\.highlightedGuests\(this\.data\.id\),\s*money: this\.service\.moneySummary\(this\.data\.id\),\s*today: this\.service\.todayWork\(this\.data\.id\),\s*\}, \['rooms', 'grid', 'counts', 'vip', 'money', 'today'\]\)/);
  assert.ok(!/this\.loadRooms\(|this\.loadMoney\(/.test(reload), 'không còn nạp lưới / tiền SAU khi đơn về (waterfall)');
  assert.match(reload, /this\.loadGate\.start\(\)/);
  assert.match(reload, /this\.loadGate\.stop\(\)/);
  assert.match(reload, /this\.applyRoomsPage\(page, r\.rooms, r\.grid, scrollToday\)/);
  assert.match(reload, /this\.applyMoney\(r\.money\)/);
  assert.match(reload, /this\.reservation = dto;[\s\S]*this\.today\.apply\(r\.today\)/, 'quyền từng việc phụ thuộc đơn chỉ xem ⇒ đổ việc hôm nay SAU khi có đơn');
  assert.match(ts, /loadAll\(\{ rooms: this\.service\.rooms\(params\), grid: this\.service\.priceGrid\(params\) \}, \['rooms', 'grid'\]\)/, 'đổi trang: lưới + giá song song');
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  assert.match(html, /@switch \(loadGate\.pending \? 'loading' : loadState\)/, 'khung xương giữ đủ thời gian tối thiểu');
  assert.match(html, /<div class="g-sidebar rv-split">/, 'khung xương cùng bố cục lưới | bảng điều khiển');
});

test('Tạo đơn: khung xương bảng loại phòng theo cổng; lần đầu tải tồn NGAY (không gộp); hộp Thêm phòng nạp Tồn CÙNG lượt đầu', () => {
  const ts = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  assert.match(ts, /set stockLoading\(value: boolean\) \{ this\.stockGate\.set\(value\); \}/);
  assert.match(ts, /debounceUnlessNow\(250\)/);
  const room = code(raw(DIR, 'room', 'reservation-room-form.component.ts'));
  assert.match(room, /return service\.availability\(range\)\.pipe\(/, 'Tồn mặc định nối vào lượt đầu');
  assert.match(room, /if \(stock && stock\.from === s\.checkIn\?\.slice\(0, 10\) && stock\.to === \(s\.checkOut \?\? s\.checkIn\)\?\.slice\(0, 10\)\) \{ \+\+this\.stockSeq; this\.applyStock\(stock\.res\); \} else this\.refreshStock\(\);/, 'đúng khung ⇒ không gọi lại');
});
