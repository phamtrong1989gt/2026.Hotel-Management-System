// =============================================================================
// reservation-undo.test.mjs — canh ĐỢT 3 (A-127) hoàn tác MỘT phòng-đơn của module Đặt phòng (#28): F-06-10 / F-06-14 / F-06-15.
//   (1) HÀM THUẦN `reservation.undo.util.ts`: loại theo trạng thái; mục CHỈ hiện khi StatusDateSystem = ngày hệ thống (R-06-10-22, R-06-14-22, R-06-15-22), chưa biết ngày ⇒ ẩn;
//       thân lệnh LUÔN đủ trường (lessons #13), Expected* theo bản đọc, ExpectedDate = phần ngày; lý do bắt buộc ≤ 500 (R-06-10-6); ERR-DUP chỉ thành công khi đúng phòng-đơn + trạng thái đích (lessons #22).
//   (2) NỐI DÂY: thân lệnh ⇔ UndoReservationRoomCommand (BE); ba action có ở controller + quyền ở RESERVATION_ROLE_ACTIONS + script sso-111; nút ở hộp đơn theo quyền của loại;
//       hộp dùng RequestIntent (newIntent) + kiểm quyền trước khi gửi; khoá i18n vi / en đủ.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE. Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/reservation-undo.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { loadTs, APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
let u;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'reservation.undo.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const [NOSHOW, BOOKED, CANCEL, CHECKIN, CHECKOUT] = [0, 1, 2, 3, 4];
const pre = (over = {}) => ({
  reservationRoomId: 9, reservationId: 3, bookingReference: 'BK-2026-00001', kind: 'UndoCheckIn', status: CHECKIN, expectedRoomId: 101, roomCode: '101',
  checkInTime: '2026-11-21T14:00:00', checkOutTime: '2026-11-23T12:00:00', undoWithinMinutes: 15, systemDate: '2026-11-21T00:00:00', available: true, blockCode: null, warnings: [], ...over,
});

test('Loại hoàn tác theo trạng thái: Checkin / Checkout / Cancel + NoShow; Booked không có', () => {
  assert.equal(u.undoKindOf(CHECKIN), 'UndoCheckIn');
  assert.equal(u.undoKindOf(CHECKOUT), 'UndoCheckOut');
  assert.equal(u.undoKindOf(CANCEL), 'UndoCancel');
  assert.equal(u.undoKindOf(NOSHOW), 'UndoCancel');
  assert.equal(u.undoKindOf(BOOKED), null);
});

test('Mục hiện CHỈ khi StatusDateSystem = ngày hệ thống; chưa biết ngày hệ thống ⇒ ẩn (fail-closed); KHÔNG ẩn theo CF-48', () => {
  assert.equal(u.canUndo({ status: CHECKOUT, statusDateSystem: '2026-11-21' }, '2026-11-21T00:00:00'), 'UndoCheckOut');
  assert.equal(u.canUndo({ status: CHECKOUT, statusDateSystem: '2026-11-20' }, '2026-11-21T00:00:00'), null, 'khác ngày hệ thống');
  assert.equal(u.canUndo({ status: CANCEL, statusDateSystem: '2026-11-21' }, null), null, 'chưa đọc ngày hệ thống');
  assert.equal(u.canUndo({ status: NOSHOW, statusDateSystem: null }, '2026-11-21'), null);
  assert.equal(u.canUndo({ status: BOOKED, statusDateSystem: '2026-11-21' }, '2026-11-21'), null);
});

test('Thân lệnh LUÔN đủ sáu trường; Expected* theo bản đọc; ExpectedDate = phần ngày; lý do cắt khoảng trắng', () => {
  const body = u.buildUndo(pre(), '  khách đổi ý  ', 'rq');
  assert.deepEqual(Object.keys(body).sort(), ['expectedDate', 'expectedRoomId', 'expectedStatus', 'reason', 'requestId', 'reservationRoomId']);
  assert.deepEqual(body, { reservationRoomId: 9, expectedStatus: CHECKIN, expectedRoomId: 101, expectedDate: '2026-11-21', reason: 'khách đổi ý', requestId: 'rq' });
  const noRoom = u.buildUndo(pre({ status: CANCEL, expectedRoomId: undefined }), '   ', 'rq');
  assert.equal(noRoom.expectedRoomId, null, 'không phòng ⇒ null, vẫn có khoá');
  assert.equal(noRoom.reason, null);
});

test('Vướng NGHIỆP VỤ khoá nút (undoBlockKey): đang nạp · vướng · thiếu ngày · khác ngày; lý do = validator của ô, không thuộc blockKey', () => {
  // 2026-12-05 (UL31): vướng KHÔNG thuộc ô = undoBlockKey (khoá nút); lý do bắt buộc ≤ 500 (R-06-10-6) = validator của ô (hộp undo: required + notBlank + maxLength)
  assert.equal(u.undoBlockKey(null, false), 'loading');
  assert.equal(u.undoBlockKey(pre(), true), 'loading');
  assert.equal(u.undoBlockKey(pre({ blockCode: 'QUA_THOI_HAN_HOAN_TAC' }), false), 'blocked');
  assert.equal(u.undoBlockKey(pre({ systemDate: null }), false), 'noSystemDate');
  assert.equal(u.undoBlockKey(pre({ available: false }), false), 'notToday');
  assert.equal(u.undoBlockKey(pre(), false), null, 'lý do không thuộc blockKey');
});

test('ERR-DUP chỉ là thành công khi đúng phòng-đơn + trạng thái đích của loại (lessons #22)', () => {
  assert.equal(u.undoMatches('UndoCheckIn', 9, { reservationRoomId: 9, status: BOOKED }), true);
  assert.equal(u.undoMatches('UndoCheckOut', 9, { reservationRoomId: 9, status: CHECKIN }), true);
  assert.equal(u.undoMatches('UndoCheckOut', 9, { reservationRoomId: 9, status: BOOKED }), false);
  assert.equal(u.undoMatches('UndoCancel', 9, { reservationRoomId: 8, status: BOOKED }), false);
  assert.equal(u.undoMatches('UndoCancel', 9, null), false);
});

test('Nối dây: thân lệnh ⇔ UndoReservationRoomCommand; ba action + GetUndoPrecheck ở controller; quyền ở FE + script sso-111', () => {
  const model = raw(DIR, 'reservation.undo.model.ts');
  const fe = [...model.match(/interface UndoRoomPayload \{([^}]*)\}/)[1].matchAll(/(\w+)\??:/g)].map((m) => m[1]).sort();
  const cs = raw(BE, 'Application', 'Command', 'UndoReservationRoomCommand.cs');
  const be = [...cs.matchAll(/public [\w<>?\[\], ]+ (\w+) \{ get; set; \}/g)].map((m) => m[1].charAt(0).toLowerCase() + m[1].slice(1)).sort();
  assert.deepEqual(fe, be, 'FE gửi đúng và đủ trường của lệnh BE');
  const ctl = raw(BE, 'Controllers', 'ReservationController.cs');
  for (const a of ['UndoCheckIn', 'UndoCheckOut', 'UndoCancel']) {
    assert.match(ctl, new RegExp(`\\[AuthorizePermission\\("${a}"\\)\\]\\s*\\[HttpPost\\("${a}"\\)\\]`), `${a}: MỘT quyền cùng tên (R67)`);
    assert.match(code(raw(DIR, 'reservation.model.ts')), new RegExp(`'${a}'`), `${a} ở RESERVATION_ROLE_ACTIONS`);
    assert.match(raw(ROOT, '..', 'scripts', 'sql', '2026-12-01_sso-111_reservation-dot-3.sql'), new RegExp(`\\(N'Reservation', N'${a}'`), `${a} đăng ký ở sso-111`);
  }
  assert.match(ctl, /\[AuthorizePermission\("Detail"\)\]\s*\[HttpGet\("GetUndoPrecheck\/\{reservationRoomId\}"\)\]/);
  const svc = code(raw(DIR, 'reservation.service.ts'));
  assert.match(svc, /undo\(kind:[^)]*\)[^{]*\{\s*return this\.applyMutationPipe\(/, 'lệnh hoàn tác qua applyMutationPipe');
  assert.match(svc, /GetUndoPrecheck\/\$\{reservationRoomId\}/);
});

test('Nối dây: nút ở hộp đơn theo canUndo + quyền CỦA LOẠI; hộp dùng RequestIntent + kiểm quyền trước khi gửi; không ép «chỉ đọc»', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  // Thiết kế lại 2026-12-03: Hoàn tác là thao tác của bảng điều khiển (nút chính ở trạng thái cuối, menu ⋮ khi Đang ở) qua runRoomOp.
  assert.match(ts, /case 'undo': return this\.undoAllowed\(room\);/);
  assert.match(ts, /case 'undo': return this\.openUndo\(room\);/);
  assert.match(html, /\(click\)="runRoomOp\(op, room\)"/);
  const allowed = ts.match(/undoAllowed\(room: ReservationRoomDTO\): boolean \{([\s\S]*?)\n {2}\}/)[1];
  assert.match(allowed, /canUndo\(room, this\.systemDate\)/);
  assert.match(allowed, /this\.hasRole\(this\.data\.roleKey\[kind\]\)/, 'quyền của đúng loại hoàn tác');
  assert.doesNotMatch(allowed, /readOnly/, 'hoàn tác Check-out / Huỷ mở được ở hộp chỉ đọc (BR-M06-016)');
  const dlg = code(raw(DIR, 'undo', 'reservation-undo-form.component.ts'));
  assert.match(dlg, /extends ReservationWriteBase/);
  assert.match(dlg, /this\.intent = this\.newIntent\(`undo:\$\{data\.room\.id\}`\)/, 'MỘT ý định mỗi phòng-đơn');
  assert.match(dlg, /if \(!p \|\| !kind \|\| this\.locked \|\| this\.busy \|\| !this\.permitted\) return;/, 'chặn gửi khi vướng / đang gửi / thiếu quyền');
  assert.match(dlg, /undoMatches\(kind, p\.reservationRoomId, saved\)/);
  const dlgHtml = code(raw(DIR, 'undo', 'reservation-undo-form.component.html'));
  // dev chốt 2026-12-03 (#92, review A7): nút chính khoá theo vướng KHÔNG thuộc ô (`locked` = blockKey !== null — 2026-12-05 UL31); lỗi Lý do ⇒ bấm để báo đỏ trên ô; MỘT nút Tải lại ở chân.
  // dev chốt 2026-12-09 (đợt 2 UI, Đ2-1 — thay phần màu của #92): nút «Hoàn tác …» ĐỎ; chỉ nút đó (nút Tải lại không tô nguy hiểm).
  assert.match(dlgHtml, /<g-button shape="pill" raised icon="undo" \[disabled\]="hotelChanged \|\| busy \|\| loading \|\| locked" \(click\)="confirm\(\)" color="danger">/);
  assert.equal((dlgHtml.match(/color="danger"/g) ?? []).length, 1, 'chỉ nút Hoàn tác tô đỏ');
  assert.match(dlg, /get locked\(\): boolean \{ return this\.blockKey !== null; \}/);
  assert.match(dlg, /get blockKey\(\): string \| null \{ return undoBlockKey\(this\.failed \? null : this\.precheck, this\.loading\); \}/);
  assert.match(dlg, /if \(this\.form\.invalid\) \{ await this\.revealFieldErrors\(\); return; \}/, 'lỗi ô ⇒ lõi chạm ô + nhảy tới ô lỗi, không gửi');
  assert.ok(!/get errorKey\(/.test(dlg), 'không getter «lỗi đầu» (UL31)');
  assert.match(dlgHtml, /\} @else if \(reloadable \|\| precheck\?\.blockCode\) \{[\s\S]*?\(click\)="loadPrecheck\(\)"/, 'chân hộp: vướng ⇒ Tải lại thay nút Xác nhận (review đợt 3)');
  assert.equal((dlgHtml.match(/\(click\)="loadPrecheck\(\)"/g) ?? []).length, 1, 'MỘT nút Tải lại (A7-5; Thử lại khi lỗi nạp là g-error-state)');
  assert.ok(!/reasonNote|errorKey; as key/.test(dlgHtml), 'không ghi chú dưới ô / dòng xám đáy (Y1, C3)');
});

test('i18n vi / en: đủ khoá hoàn tác (ba loại cho title / consequence / done)', () => {
  for (const lang of ['vi', 'en']) {
    const j = JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation;
    assert.ok(j.act.undo, `${lang}: act.undo`);
    for (const k of ['UndoCheckIn', 'UndoCheckOut', 'UndoCancel']) {
      assert.ok(j.undo.title[k] && j.undo.consequence[k] && j.undo.done[k], `${lang}: ${k}`);
    }
    assert.equal(j.undo.err, undefined, `${lang}: #117 bỏ nhóm undo.err.* mồ côi (lỗi ô = validator của lõi; vướng nghiệp vụ = câu máy chủ)`);
    for (const k of ['reason', 'dismiss', 'failed', 'loadError', 'actualOut', 'stateLabel', 'until']) assert.ok(j.undo[k], `${lang}: undo.${k}`);
    assert.ok(j.checkOut.checkedInAt, `${lang}: ô giờ vào thực của dải hoàn tác dùng chữ «Check-in lúc» (đợt 2 UI)`);
    for (const k of ['reasonNote', 'confirm', 'roomLine', 'actualIn']) assert.equal(j.undo[k], undefined, `${lang}: undo.${k} — bỏ khoá mồ côi (0 tham chiếu, tĩnh lẫn động)`);
  }
});
