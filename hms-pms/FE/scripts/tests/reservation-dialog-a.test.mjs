// =============================================================================
// reservation-dialog-a.test.mjs — canh các hộp vệ tinh NHÓM A sau thiết kế lại (dev chốt 2026-12-03, decisions #92; `_contracts/modules/Reservation/ui-review-ve-tinh-A.md`).
//   (1) HÀM THUẦN `reservation.dialog.util.ts` + `reservation.band.util.ts`: dải ngữ cảnh C2 (thứ tự cố định, KHÔNG mã nội bộ phòng-đơn), mặc định / khoá của hộp Xếp phòng khi đổi phòng đã xếp (A1-2), «Cách tính giá» chỉ khi khác loại (A3-1),
//       kiểu Check-out một bước (rời sớm biết từ đầu — chốt 1), kết luận khối tiền + cọc (A5-1, A6-4), các bước Huỷ (A6-3), chặn NoShow trước ngày nhận (A6-2), hạn hoàn tác (A7-3), lỗi ô ≠ vướng (C4).
//   (2) HÀNH VI ở mẫu / mã: NoShow trước ngày nhận KHÔNG có nút chính; Check-out không còn bước hai; nút đóng hộp Huỷ = «Đóng»; cỡ hộp (chốt 3); không dòng xám đáy; một chính tả «Huỷ»; khoá i18n đủ vi + en.
//   Giới hạn nói thẳng: KHÔNG dựng component Angular. Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/reservation-dialog-a.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, existsSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { loadTs, APP } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const GROUP_A = ['assign', 'auto-assign', 'move', 'check-in', 'check-out', 'cancel', 'undo', 'batch'];
const t = (k, p) => (p ? `${k}:${JSON.stringify(p)}` : k);
const fmt = (v) => `F(${v})`;
let u;
let b;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'reservation.dialog.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
  const band = await loadTs(join(DIR, 'reservation.band.util.ts'));
  b = band.mod;
  cleanups.push(band.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

test('C2: dải ngữ cảnh Phòng · Lưu trú — mã đơn / khách ở dòng phụ; không có dữ liệu thì không vẽ mẩu «—» thừa; không mã nội bộ phòng-đơn', () => {
  const room = { id: 4512, roomCode: '201', roomTypeName: 'Deluxe', checkInTime: '2026-11-21T14:00', checkOutTime: '2026-11-23T12:00', nights: 2 };
  const f = { day: (v) => `D(${v})`, stamp: fmt, time: (v) => `T(${v})` };
  const head = b.roomBandCell(room, ['BK-1', 'A'], t);
  const stay = b.stayBandCell(room, f, t);
  assert.deepEqual([head.label, stay.label], ['reservation.dlg.fact.room', 'reservation.dlg.fact.stay']);
  assert.equal(head.value, 'reservation.label.room:{"code":"201"} · Deluxe');
  assert.equal(head.sub, 'BK-1 · A');
  assert.equal(stay.value, 'D(2026-11-21T14:00) → D(2026-11-23T12:00)');
  assert.equal(stay.sub, 'T(2026-11-21T14:00) → T(2026-11-23T12:00) · reservation.dlg.nights:{"n":2}');
  assert.ok(!JSON.stringify([head, stay]).includes('4512'), 'không hiện Id phòng-đơn (chốt 2)');
  assert.equal(b.roomBandCell(room, [null, undefined, '  '], t).sub, undefined, 'không đơn / khách ⇒ không dòng phụ');
  assert.equal(b.roomBandCell({ roomCode: null, roomTypeName: 'Suite' }, [], t).value, 'reservation.dlg.unassigned · Suite', 'chưa xếp phòng ⇒ «Chưa xếp · loại»');
});

test('A1: lựa chọn phòng MÃ ĐẦU + hậu tố thông nhau; đổi phòng đã xếp ⇒ mặc định phòng hiện tại và nút Gán KHOÁ khi chọn lại đúng phòng cũ', () => {
  const hk = (s) => `hk${s}`;
  assert.equal(u.roomOptionName({ roomId: 1, code: '203', floorName: 'Tầng 2', zoneName: 'Khu A', housekeepingStatus: 2, isConnected: true }, hk, 'thông nhau'), '203 · Tầng 2 · Khu A · hk2 · thông nhau');
  const rooms = [{ roomId: 7 }, { roomId: 9 }];
  assert.equal(u.assignDefault(rooms, 9), 9, 'đổi phòng đã xếp: mặc định = phòng hiện tại');
  assert.equal(u.assignDefault(rooms, 5), null, 'phòng hiện tại không còn trong danh sách ⇒ trống');
  assert.equal(u.assignDefault(rooms, null), null, 'xếp lần đầu ⇒ trống');
  assert.equal(u.assignPickBlocked(9, 9), true, 'chọn lại đúng phòng cũ ⇒ khoá');
  assert.equal(u.assignPickBlocked(7, 9), false);
  assert.equal(u.assignPickBlocked(null, null), true, 'chưa chọn ⇒ khoá');
  const html = code(raw(DIR, 'assign', 'reservation-assign-form.component.html'));
  assert.match(html, /\[disabled\]="hotelChanged \|\| pickBlocked \|\| busy \|\| loading"/);
  assert.ok(!/ngModel/.test(html), 'ô chọn là FormControl (dấu *, lỗi đỏ) — không ngModel trần (A1-7)');
  const ts = code(raw(DIR, 'assign', 'reservation-assign-form.component.ts'));
  assert.match(ts, /control\.setValue\(assignDefault\(rooms, this\.currentRoomId\)/);
  assert.ok(!/room\.id/.test(ts.match(/get titleText\(\): string \{[\s\S]*?\n {2}\}/)[0]), 'tiêu đề không dùng Id phòng-đơn');
});

test('A3: «Cách tính giá» CHỈ khi thuê ngày VÀ phòng mới khác loại; máy chủ chưa trả loại ⇒ vẫn hỏi (an toàn); ẩn ⇒ gửi Giữ giá', () => {
  assert.equal(u.movePriceApplies(true, 3, null), false, 'chưa chọn phòng ⇒ ẩn');
  assert.equal(u.movePriceApplies(true, 3, { roomTypeId: 3 }), false, 'cùng loại ⇒ ẩn');
  assert.equal(u.movePriceApplies(true, 3, { roomTypeId: 4 }), true);
  assert.equal(u.movePriceApplies(false, 3, { roomTypeId: 4 }), false, 'thuê giờ ⇒ ẩn');
  assert.equal(u.movePriceApplies(true, 3, { roomTypeId: 0 }), true, 'loại chưa biết ⇒ hiện');
  const ts = code(raw(DIR, 'move', 'reservation-move-form.component.ts'));
  assert.match(ts, /this\.priceApplies \? v\.priceMode : RESERVATION_PRICE_MODE\.Keep/);
  assert.ok(!/errorKey; as key/.test(raw(DIR, 'move', 'reservation-move-form.component.html')), 'không dòng xám đáy (A3-2)');
});

test('A5 (dev chốt 1): Check-out MỘT bước — rời sớm biết lúc mở; 0 đêm thắng rời sớm; kết luận khối tiền', () => {
  assert.deepEqual(u.checkOutKind({ isEarlyDeparture: true, earlyCutNights: 2 }, false), { kind: 'early', nights: 2 });
  assert.deepEqual(u.checkOutKind({ isEarlyDeparture: true, earlyCutNights: 2 }, true), { kind: 'sameDay', nights: 0 });
  assert.deepEqual(u.checkOutKind({ isEarlyDeparture: false, earlyCutNights: 0 }, false), { kind: 'normal', nights: 0 });
  assert.equal(u.checkOutEligible([{ balance: 0 }], [], true), true);
  assert.equal(u.checkOutEligible([{ balance: 350000 }], [], true), false, 'còn bill ≠ 0');
  assert.equal(u.checkOutEligible([], ['vướng'], true), false, 'còn vướng GATE-03');
  assert.equal(u.checkOutEligible([], [], false), false, 'thiếu tiền phòng');
  assert.equal(u.checkOutEligible([], [], null), true, 'Folio chưa trả cờ ⇒ không tự kết luận thiếu');
  assert.equal(u.billTotal([{ balance: 100 }, { balance: -30 }]), 70);
  const ts = code(raw(DIR, 'check-out', 'reservation-check-out-form.component.ts'));
  const html = code(raw(DIR, 'check-out', 'reservation-check-out-form.component.html'));
  assert.ok(!/earlyStep|backFromEarly/.test(ts + html), 'không còn bước hai «Quay lại» (chốt 1)');
  assert.match(html, /@if \(action\.kind === 'early'\) \{\s*<div class="g-note g-note--warn"/, 'hậu quả rời sớm ĐẦU thân ngay khi mở');
  assert.match(html, /@if \(action\.kind === 'early'\) \{\s*<div class="g-form-row g-form-row--1">\s*<ct-field type="textarea" \[options\]="controlOptions\.earlyReason"/, 'ô Lý do rút ngày trả có sẵn khi rời sớm');
  // 2026-12-05 (UL31 — Validate = CHỈ lõi): lý do rút ngày trả = validator của ô (required + notBlank), xét khi needsEarly; bấm ⇒ lõi hiện lỗi + nhảy tới ô (revealFieldErrors)
  assert.match(ts, /earlyReason: \['', \[Validators\.required, notBlank, Validators\.maxLength\(RESERVATION_REASON_MAX\)\]\]/, 'rời sớm thiếu lý do ⇒ lỗi ô (không cần bước hai)');
  assert.match(ts, /return this\.needsEarly && this\.form\.get\('earlyReason'\)!\.invalid;/);
  assert.match(ts, /if \(this\.fieldsInvalid\(\)\) \{ await this\.revealFieldErrors\(\); return; \}/);
  assert.ok(!/get errorKey\(/.test(ts), 'không getter «lỗi đầu» (UL31)');
  assert.ok(!/errorKey; as key/.test(html), 'không dòng xám đáy (A5-3)');
});

test('A6: NoShow trước ngày nhận ⇒ TRẠNG THÁI CHẶN (không nút chính); cọc + các bước; nút đóng «Đóng»; một chính tả «Huỷ»', () => {
  assert.equal(u.noShowBlocked('noShow', { noShowAllowed: false }), true);
  assert.equal(u.noShowBlocked('noShow', { noShowAllowed: true }), false);
  assert.equal(u.noShowBlocked('cancel', { noShowAllowed: false }), false, 'Huỷ không xét ngày nhận');
  assert.equal(u.depositTotal([{ balance: -3000000, hasDeposit: true }, { balance: 500, hasDeposit: false }, { balance: 200, hasDeposit: true }]), 3000000);
  assert.deepEqual(u.cancelSteps(false, false, false), [], 'không phí, không bill ⇒ không vẽ bước');
  assert.deepEqual(u.cancelSteps(true, false, true).map((s) => s.state), ['current', 'todo', 'todo'], 'cọc âm chặn, chưa ghi phí ⇒ bước 1 đang chờ');
  assert.deepEqual(u.cancelSteps(true, true, true).map((s) => s.state), ['done', 'current', 'todo'], 'đã ghi phí, bill chưa 0 ⇒ thu / hoàn ở Folio');
  assert.deepEqual(u.cancelSteps(true, true, false).map((s) => s.state), ['done', 'done', 'current'], 'bill về 0 ⇒ Huỷ');
  assert.deepEqual(u.cancelSteps(false, false, true).map((s) => s.state), ['skip', 'current', 'todo'], 'không quyền / chưa cấu hình phí ⇒ bỏ bước 1');
  const html = code(raw(DIR, 'cancel', 'reservation-cancel-form.component.html'));
  const ts = code(raw(DIR, 'cancel', 'reservation-cancel-form.component.ts'));
  assert.match(html, /@if \(precheck && !blockedState\) \{\s*<g-button shape="pill" raised \[color\]="mode === 'cancel' \? 'danger' : 'accent'"/, 'chặn ⇒ không vẽ nút chính');
  assert.match(ts, /get blockedState\(\): boolean \{ return !!this\.precheck && \(!!this\.precheck\.blockCode \|\| noShowBlocked\(this\.mode, this\.precheck\)\); \}/);
  assert.match(ts, /if \(noShowBlocked\(this\.mode, p\)\) return 'notYetArrival';/, 'errorKey cũng khoá (phòng hờ)');
  assert.ok(!/errorKey; as key|guideKey/.test(html), 'không dòng xám đáy / câu hướng dẫn dài (thay bằng các bước)');
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json')).reservation.cancelRoom;
  assert.equal(vi.dismiss, 'Đóng', 'không «Huỷ bỏ» cạnh «Huỷ phòng» (chốt 4)');
  assert.ok(!/Hủy|hủy/.test(JSON.stringify(vi)), 'một chính tả «Huỷ» (chốt 2)');
});

test('A7: hạn hoàn tác Check-in tính theo thành phần giờ (không lệch múi); nút chính không danger', () => {
  const due = u.undoDeadline('2026-11-14T09:05:00', 15, 570);
  assert.deepEqual([due.until.getHours(), due.until.getMinutes(), due.left, due.expired], [9, 20, 9, false], 'còn 9 phút 30 giây ⇒ 9 (làm tròn XUỐNG)');
  assert.deepEqual([u.undoDeadline('2026-11-14T09:05', 15, 45).left, u.undoDeadline('2026-11-14T09:05', 15, 45).expired], [0, false], 'dưới 1 phút');
  assert.deepEqual([u.undoDeadline('2026-11-14T09:05', 15, -1).left, u.undoDeadline('2026-11-14T09:05', 15, -1).expired], [0, true], 'quá hạn ⇒ 0, không âm');
  assert.equal(u.undoDeadline(null, 15, 100), null);
  assert.equal(u.undoDeadline('2026-11-14T09:05', 0, 100), null);
  assert.equal(u.undoDeadline('2026-11-14T09:05', 15, null), null, 'máy chủ không trả số giây ⇒ không hiện hạn');
  const ts = code(raw(DIR, 'undo', 'reservation-undo-form.component.ts'));
  assert.ok(!/replace\('T', ' '\)|slice\(0, 10\)\} →/.test(ts), 'không ngày ISO tự cắt (A7-2)');
});

test('Tông pill: itemTone theo kết quả dòng lô, levelTone theo mức dòng xem trước', () => {
  assert.equal(u.itemTone('processed'), 'success');
  assert.equal(u.itemTone('error'), 'error');
  assert.equal(u.levelTone(2), 'error');
});

test('Mẫu nhóm A: không ghi chú dưới ô ([note]), không dòng xám đáy, nút chính bo pill; đóng hộp «Đóng» ở trạng thái chặn; setter loading có chú thích', () => {
  for (const d of GROUP_A) {
    for (const f of readdirSync(join(DIR, d))) {
      const text = code(raw(DIR, d, f));
      if (f.endsWith('.html')) {
        assert.ok(!/\[note\]=/.test(text), `${d}/${f}: ghi chú ngắn = labelTooltip (Y1)`);
        assert.ok(!/<p class="g-text--muted"><mat-icon class="g-icon-baseline">info<\/mat-icon>/.test(text), `${d}/${f}: không dòng lỗi xám ở đáy (C3)`);
        for (const m of text.matchAll(/<g-button(?![^>]*type="text")(?![^>]*type="outlined")(?![^>]*iconOnly)[^>]*>/g)) assert.match(m[0], /shape="pill"/, `${d}/${f}: nút chính bo pill (C4) — ${m[0].slice(0, 80)}`);
      }
      if (f.endsWith('.ts')) {
        const src = raw(DIR, d, f);
        for (const m of src.matchAll(/\n( *)set loading\(value: boolean\)/g)) {
          const before = src.slice(0, m.index).split('\n').at(-1);
          assert.match(before, /\/\*\*.*\*\/\s*$/, `${d}/${f}: setter loading có chú thích (check:method-docs)`);
        }
      }
    }
  }
  assert.ok(!existsSync(join(DIR, 'batch', 'reservation-batch-log.component.ts')), 'nhật ký lô mồ côi đã xoá (chốt 6)');
});

test('Cỡ hộp (chốt 3) + G1 / G6 / G8 ở chỗ mở hộp của hộp đơn', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(ts, /this\.dialog\.open\(ReservationCheckInFormComponent, \{ data: \{ \.\.\.data, ready \}, autoFocus: false, panelClass: \['dialog-md'\]/, 'Check-in md');
  assert.match(ts, /if \(result === CHECK_IN_OPEN_GUESTS\) this\.select\(room\);/, 'G8: «Mở khách trong phòng» chọn phòng-đơn');
  assert.match(ts, /openWrite\(ReservationCheckOutFormComponent, \{ room \}, 'dialog-lg'/, 'Check-out lg');
  assert.match(ts, /openWrite\(ReservationAutoAssignFormComponent, \{ \.\.\.this\.batchData\(\), rooms: \[\.\.\.this\.knownRooms\.values\(\)\], rentalType: this\.reservation\?\.rentalType \?\? 0 \}, 'dialog-xl'\)/, 'Gợi ý xl + rooms (G6)');
  assert.match(ts, /const data = \{ room, bookingReference: this\.reservation\?\.bookingReference \?\? '', ordererFullName:/, 'G1: mã đặt phòng + người đặt cho Xếp phòng / Check-in');
  assert.match(code(raw(DIR, 'batch', 'reservation-batch-form.component.html')), /<g-simple-table \[columns\]="selectedColumns" \[rows\]="selectedRows"/, 'chốt 5: bảng Phòng đã chọn ở bước 1');
});

test('i18n nhóm A: mọi khoá dùng ở 8 thư mục có ở vi + en; tiêu đề Xếp phòng / Check-in không còn {{id}}', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  const get = (o, k) => k.split('.').reduce((a, p) => (a && typeof a === 'object' ? a[p] : undefined), o);
  const keys = new Set();
  const files = GROUP_A.flatMap((d) => readdirSync(join(DIR, d)).map((f) => join(DIR, d, f))).concat([join(DIR, 'reservation.dialog.util.ts')]);
  for (const f of files) for (const x of readFileSync(f, 'utf8').matchAll(/'(reservation\.(?:dlg|assign|move|checkIn|checkOut|cancelRoom|undo|autoAssign|batch)\.[\w.-]+)'/g)) if (!x[1].endsWith('.')) keys.add(x[1]);
  assert.ok(keys.size > 80, `đủ khoá để kiểm (${keys.size})`);
  for (const k of keys) {
    assert.equal(typeof get(vi, k), 'string', `vi thiếu ${k}`);
    assert.equal(typeof get(en, k), 'string', `en thiếu ${k}`);
  }
  for (const k of ['assign.title', 'checkIn.title']) assert.ok(!/\{\{id\}\}/.test(get(vi.reservation, k)), `${k} không lộ Id phòng-đơn`);
});
