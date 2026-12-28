// =============================================================================
// reservation-time-marks.test.mjs — A-233: mốc giờ do MÁY CHỦ trả (`reservation/time-marks.util.ts`) và HÀNH VI của các hộp dùng mốc (validator / getter THẬT của component, qua `_box-harness`).
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR`. Chạy: `node --test scripts/tests/reservation-time-marks.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import typescript from 'typescript';
import { extractExportedFunctions, loadTs } from './_ts-loader.mjs';
import { DIR, box, code, html, member, raw, ts } from './_box-harness.mjs';
import { angularForms, guestMods } from './_grid-box.mjs';

let m;
let d;
let toStamp;
let holdUntilIssue;
const cleanups = [];

before(async () => {
  for (const [file, apply] of [['time-marks.util.ts', (x) => { m = x; }], ['reservation.dialog.util.ts', (x) => { d = x; }], ['reservation.form.util.ts', (x) => { toStamp = x.toStamp; }], ['reservation.create.util.ts', (x) => { holdUntilIssue = x.holdUntilIssue; }]]) {
    const loaded = await loadTs(join(DIR, file));
    apply(loaded.mod);
    cleanups.push(loaded.cleanup);
  }
});
after(() => cleanups.forEach((x) => x?.()));

const dto = (over = {}) => ({
  systemDate: '2026-11-21T00:00:00', serverNow: '2026-11-21T10:00:00', actualDefault: '2026-11-21T10:00:00', checkInDefault: '2026-11-21T10:00:00', actualMin: '2026-11-21T00:00:00', actualMax: '2026-11-21T10:00:00',
  businessNow: '2026-11-21T10:00:00', limit: '2026-11-21T23:59:00', clockBehind: false, clockPast: false, ...over,
});
const MIN = 60_000;

/** Chạy `fn` với bộ đếm đơn điệu giả và đồng hồ máy trạm giả (đặt ở `station`). */
function withClocks(tick, station, fn) {
  const realNow = performance.now.bind(performance);
  const RealDate = globalThis.Date;
  performance.now = () => tick;
  globalThis.Date = class extends RealDate {
    constructor(...a) { super(...(a.length ? a : [station])); }
    static now() { return new RealDate(station).getTime(); }
    static UTC(...a) { return RealDate.UTC(...a); }
  };
  try { return fn(); } finally { performance.now = realNow; globalThis.Date = RealDate; }
}

test('receiveMarks: ghi số bộ đếm lúc nhận; thiếu / sai dạng ⇒ null; chưa có mốc ⇒ mọi mốc sống = null (không chặn ở giao diện)', () => {
  assert.equal(withClocks(5000, '2030-01-01T00:00:00', () => m.receiveMarks(dto())).receivedAt, 5000);
  assert.equal(m.receiveMarks(null), null);
  assert.equal(m.receiveMarks(undefined), null);
  assert.equal(m.receiveMarks(dto({ limit: 'rác' })), null);
  for (const fn of [m.liveActualMax, m.liveBusinessNow, m.liveActualDefault]) assert.equal(fn(null), null);
});

test('Mốc sống = mốc máy chủ + thời gian đã trôi (phút lẻ làm tròn XUỐNG), qua giờ / ngày đúng; KHÔNG vượt limit', () => {
  const marks = m.receiveMarks(dto({ actualMax: '2026-11-21T10:59:00', businessNow: '2026-11-21T11:30:00', actualDefault: '2026-11-21T10:00:00' }), 1000);
  assert.equal(m.liveActualMax(marks, 1000), '2026-11-21T10:59');
  assert.equal(m.liveActualMax(marks, 1000 + 2 * MIN), '2026-11-21T11:01');
  assert.equal(m.liveActualMax(marks, 1000 + MIN - 1), '2026-11-21T10:59', 'chưa trọn một phút ⇒ chưa cộng');
  assert.equal(m.liveActualDefault(marks, 4000), '2026-11-21T10:00', 'mặc định không vượt mốc máy chủ khi vừa trôi vài giây');
  assert.equal(m.liveServerNow(marks, 1000 + 40 * 60 * MIN), '2026-11-23T02:00', 'giờ máy chủ KHÔNG chặn ở limit');
  assert.equal(m.liveServerNow(null), null);
  assert.equal(m.liveBusinessNow(marks, 1000 + 45 * MIN), '2026-11-21T12:15');
  assert.equal(m.liveActualDefault(marks, 1000 + 5 * MIN), '2026-11-21T10:05');
  for (const fn of [m.liveActualMax, m.liveBusinessNow, m.liveActualDefault]) assert.equal(fn(marks, 1000 + 40 * 60 * MIN), '2026-11-21T23:59', 'chặn ở cuối ngày hệ thống');
  const behind = m.receiveMarks(dto({ actualMax: '2026-11-20T23:50:00', clockBehind: true }), 0);
  assert.equal(m.liveActualMax(behind, 20 * MIN), '2026-11-21T00:10', 'đồng hồ chưa tới ngày hệ thống: trôi qua nửa đêm vẫn cộng đúng');
});

test('Không đọc đồng hồ máy trạm: đổi Date của máy trạm không đổi kết quả; thời gian trôi đọc từ performance.now', () => {
  const marks = m.receiveMarks(dto(), 0);
  for (const station of ['2000-01-01T00:00:00', '2030-06-15T23:00:00']) {
    withClocks(3 * MIN, station, () => {
      assert.equal(m.liveActualMax(marks), '2026-11-21T10:03');
      assert.equal(m.liveBusinessNow(marks), '2026-11-21T10:03');
      assert.equal(m.liveActualDefault(marks), '2026-11-21T10:03');
    });
  }
});

/** Thân constructor thật của component (bỏ lời gọi `super` — lớp giả không kế thừa). */
function constructorBody(source) {
  const whole = member(source, 'constructor(');
  return whole.slice(whole.indexOf(') {', whole.indexOf('injector: Injector')) + 3, -1).replace(/super\(injector, dialogRef\);/, '');
}

// ─────────── hành vi các hộp ───────────

const control = (value, disabled = false) => ({ value, disabled });
const room = { actualCheckInTime: null };

test('Hộp Check-in (validator THẬT): sau mốc máy chủ ⇒ future; trước actualMin ⇒ before / beforeToday; đồng hồ máy trạm không tham gia; chưa có mốc ⇒ không chặn', () => {
  const run = (marks, time, station) => withClocks(0, station, () => box('checkIn', ['private actualValidator('], { ...d, ...m }, {
    precheck: { defaultActualCheckInTime: '2026-11-21T10:00:00', systemDate: '2026-11-21T00:00:00' }, marks,
  }).actualValidator(control(time))?.actualCheckIn.messageKey ?? null);
  const marks = m.receiveMarks(dto(), 0);
  for (const station of ['2000-01-01T00:00:00', '2030-06-15T23:00:00']) {
    assert.equal(run(marks, '10:00', station), null);
    assert.equal(run(marks, '10:01', station), 'reservation.checkIn.err.actual.future');
  }
  const late = m.receiveMarks(dto({ actualMin: '2026-11-21T06:00:00' }), 0);
  assert.equal(run(late, '05:00', '2030-01-01'), 'reservation.checkIn.err.actual.before');
  assert.equal(run({ ...late, clockBehind: true }, '05:00', '2030-01-01'), 'reservation.checkIn.err.actual.beforeToday');
  assert.equal(run(null, '23:00', '2030-01-01'), null);
});

test('Hộp Check-out (validator THẬT): chặn trên = max(giờ trả mặc định của máy chủ, mốc sống); chưa có mốc ⇒ không chặn tương lai', () => {
  const run = (marks, time, defaultActual = '2026-11-21T10:00', tick = 0) => withClocks(tick, '2030-01-01T00:00:00', () => box('checkout', ['private get nowStamp(', 'private actualIssue('], { ...d, ...m, toStamp }, {
    precheck: {}, marks, defaultActual, data: { room },
  }).actualIssue(control(time))?.actualCheckOut.messageKey ?? null);
  const marks = m.receiveMarks(dto(), 0);
  assert.equal(run(marks, '10:00'), null);
  assert.equal(run(marks, '10:01'), 'reservation.checkOut.err.actual.future');
  assert.equal(run(marks, '10:30', '2026-11-21T10:00', 30 * MIN), null, 'thời gian đã trôi nới chặn trên');
  assert.equal(run(marks, '12:00', '2026-11-21T12:00'), null, 'giờ đã tính tiền (máy chủ) không bị từ chối oan');
  assert.equal(run(null, '23:00'), null);
});

test('Hộp Sửa đơn (THẬT): hạn tạm giữ so liveBusinessNow của mốc máy chủ; chưa có mốc ⇒ máy chủ quyết', () => {
  const run = (marks, value) => withClocks(0, '2030-01-01T00:00:00', () => box('edit', ['private holdIssue('], { ...m, toStamp }, {
    dto: { isHold: true, holdUntil: null }, marks,
  }).holdIssue(control(value))?.holdPast.messageKey ?? null);
  const marks = m.receiveMarks(dto(), 0);
  assert.equal(run(marks, '2026-11-21T09:59'), 'reservation.edit.err.holdPast');
  assert.equal(run(marks, '2026-11-21T10:00'), null);
  assert.equal(run(null, '2000-01-01T00:00'), null);
  assert.equal(holdUntilIssue(true, '2000-01-01T00:00', m.liveBusinessNow(null) ?? ''), null, 'tạo đơn chưa có mốc ⇒ không chặn');
});

// ─────────── lượt sửa 1: hộp khách dựng THẬT · câu nhắc qua nửa đêm · Folio · hoàn tác · mốc cũ ───────────

test('Hộp khách (THÂN constructor thật): giờ vào / rời mặc định KHÔNG vượt giờ máy chủ khi vừa trôi vài giây; gỡ khách điền đúng mốc; chưa có mốc ⇒ để trống', async () => {
  const gm = await guestMods(cleanups);
  const { FormBuilder, Validators } = await angularForms();
  const source = ts('guest');
  const body = constructorBody(source);
  const construct = (mode, marks, tick) => withClocks(tick, '2030-05-05T03:00:00', () => {
    const deps = { ...gm, ...m, Validators, newReservationIntent: () => ({}) };
    const js = typescript.transpileModule('class Box { init(data) {\n' + body + '\n} }', { compilerOptions: { target: typescript.ScriptTarget.ES2022 } }).outputText;
    const Box = new Function(...Object.keys(deps), js + '\nreturn Box;')(...Object.values(deps));
    const box = Object.assign(new Box(), { fb: new FormBuilder(), roleContext: { accountInfo: { id: 1 }, currentDepartment: 1 } });
    box.init({ mode, marks, room: { id: 5, status: 3, checkInTime: '2026-11-20T14:00:00', checkOutTime: '2026-11-23T12:00:00' },
      guest: mode === 'new' ? undefined : { id: 9, checkInTime: '2026-11-20T15:00:00' }, allGuests: [] });
    return box.form.getRawValue();
  });
  const marks = m.receiveMarks(dto({ actualDefault: '2026-11-21T10:00:00' }), 0);
  assert.equal(construct('remove', marks, 3000).outTime, '10:00', 'vừa trôi 3 giây ⇒ KHÔNG điền 10:01');
  assert.equal(construct('remove', marks, 2 * MIN + 5).outTime, '10:02');
  assert.equal(construct('remove', null, 0).outTime, null);
});

test('R-06-05-19 (b): giờ nhận mặc định theo loại thuê + câu nhắc chỉ cho Check-in thuê ngày khi clockPast', () => {
  const past = m.receiveMarks(dto({ actualDefault: '2026-11-21T00:10:00', checkInDefault: '2026-11-21T23:59:00', clockPast: true }), 0);
  assert.equal(m.checkInDefaultOf(past, false), '2026-11-21T23:59:00');
  assert.equal(m.checkInDefaultOf(past, true), '2026-11-21T00:10:00', 'thuê giờ giữ giờ hiện tại');
  const checkIn = (marks, rentalType) => box('checkIn', ['get clockPastNote('], m, { marks, data: { room: { rentalType } } }).clockPastNote;
  assert.deepEqual([checkIn(past, 0), checkIn(past, 1), checkIn(m.receiveMarks(dto(), 0), 0), checkIn(null, 0)], [true, false, false, false]);
  const batch = (op, rentalType, rows = []) => box('batch', ['private get hourly(', 'get clockPastNote(', 'private get nowTime('], { ...m, ...d, BATCH_OP: { CheckIn: 3, CheckOut: 4 } },
    { op, marks: past, data: { rentalType, rooms: rows, roomIds: rows.map((r) => r.id) } });
  assert.deepEqual([batch(3, 0).clockPastNote, batch(3, 0).nowTime, batch(3, 1).clockPastNote, batch(3, 1).nowTime], [true, '23:59', false, '00:10']);
  assert.equal(batch(3, 0, [{ id: 1, rentalType: 1 }]).nowTime, '00:10', 'lô có phòng thuê giờ');
  assert.deepEqual([batch(4, 0).clockPastNote, batch(4, 0).nowTime], [false, '00:10'], 'Check-out lô giữ mốc cũ, không câu nhắc');
  const all = (isIn, rentalType) => box('allRooms', ['private get hourly(', 'get clockPastNote('], m, { isIn, marks: past, targets: [{ rentalType }] }).clockPastNote;
  assert.deepEqual([all(true, 0), all(true, 1), all(false, 0)], [true, false, false]);
  for (const key of ['checkIn', 'batch', 'allRooms']) assert.match(html(key), /@if \(clockPastNote\) \{ <p [^>]*data-slot="clock-past"[^>]*>\{\{ 'reservation\.dlg\.clockPastNote' \| translate \}\}<\/p> \}/, key);
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(raw('i18n', `${lang}.json`)).reservation.dlg.clockPastNote.includes('23:59'), lang);
});

test('Folio «Giờ ra» (validator THẬT): cận tương lai theo mốc máy chủ, đổi đồng hồ máy trạm không đổi kết quả; chưa có mốc ⇒ máy chủ quyết', async () => {
  const folioDir = join(DIR, '..', 'folio');
  const issueJs = typescript.transpileModule(extractExportedFunctions(join(folioDir, 'folio.dot3.util.ts'), ['roomChargeTimeIssue']).replace(/^export /, ''), { compilerOptions: { target: typescript.ScriptTarget.ES2022 } }).outputText;
  const roomChargeTimeIssue = new Function(issueJs + '\nreturn roomChargeTimeIssue;')();
  const source = code(readFileSync(join(folioDir, 'room-charge', 'folio-room-due-dialog.component.ts'), 'utf8'));
  assert.ok(!/new Date\(\)/.test(source), 'không đọc đồng hồ máy trạm');
  assert.match(source, /this\.marks = receiveMarks\(dto\.timeMarks\);/);
  const js = typescript.transpileModule('class Box {\n' + member(source, 'private checkoutIssue(') + '\n}', { compilerOptions: { target: typescript.ScriptTarget.ES2022 } }).outputText;
  const Box = new Function('roomChargeTimeIssue', 'liveServerNow', 'toStamp', js + '\nreturn Box;')(roomChargeTimeIssue, m.liveServerNow, (v) => v);
  const run = (marks, value, station, tick = 0) => withClocks(tick, station, () => Object.assign(new Box(), { form: {}, timeKey: 'ROOM_HOUR|7', marks, rows: [{ key: 'ROOM_HOUR|7', row: { reservationRoomId: 7, inTime: '2026-11-21T00:10:00' } }] })
    .checkoutIssue({ value })?.checkoutTime.messageKey ?? null);
  const marks = m.receiveMarks(dto(), 0);
  for (const station of ['2000-01-01T00:00:00', '2030-06-15T23:00:00']) {
    assert.equal(run(marks, '2026-11-21T10:00', station), null);
    assert.equal(run(marks, '2026-11-21T10:01', station), 'folio.err.checkoutTime.future');
  }
  assert.equal(run(marks, '2026-11-21T10:05', '2030-01-01', 5 * MIN), null);
  assert.equal(run(null, '2099-01-01T00:00', '2030-01-01'), null);
  // R-08-06-10: đã qua nửa đêm, chưa Đóng ngày (limit = actualMax = 23:59 ngày HT) — giờ ra thật sau nửa đêm nhập được, chỉ chặn sau giờ MÁY CHỦ
  const past = m.receiveMarks(dto({ systemDate: '2026-11-21T00:00:00', serverNow: '2026-11-22T03:00:00', actualMax: '2026-11-21T23:59:00', limit: '2026-11-21T23:59:00', clockPast: true }), 0);
  assert.equal(run(past, '2026-11-22T02:50', '2030-01-01'), null);
  assert.equal(run(past, '2026-11-22T03:10', '2030-01-01'), 'folio.err.checkoutTime.future');
});

test('Hộp hoàn tác (buildBand THẬT): số còn lại = giây máy chủ trả trừ thời gian trôi, làm tròn XUỐNG; dưới 1 phút / quá hạn nói rõ; đồng hồ máy trạm không tham gia', () => {
  const band = (seconds, station, tick) => withClocks(tick, station, () => {
    const p = { kind: 'UndoCheckIn', statusChangedAt: '2026-11-21T09:50:30', undoWithinMinutes: 30, undoRemainingSeconds: seconds };
    const x = box('undo', ['private buildBand('], { ...d, bandCell: (label, value, o) => ({ label, value, ...o }), roomBandCell: () => ({}), stayBandCell: () => ({}), BAND_FORMAT: { stamp: (v) => v, day: (v) => v },
      formatDateTime: () => 'HM', systemDayText: () => null, DIALOG_DAY: 'x' }, { receivedAt: 0, kind: 'UndoCheckIn', wasNoShow: false, data: { room: {} }, translate: { instant: (k, q) => (q ? `${k}:${JSON.stringify(q)}` : k) } });
    x.buildBand(p);
    return x.band[2].sub;
  });
  for (const station of ['2000-01-01T00:00:00', '2030-06-15T23:00:00']) {
    assert.equal(band(900, station, 0), 'reservation.undo.until:{"at":"HM","n":15}');
    assert.equal(band(900, station, 5 * MIN + 1000), 'reservation.undo.until:{"at":"HM","n":9}', 'còn 9 phút 59 giây ⇒ 9');
    assert.equal(band(59, station, 0), 'reservation.undo.untilSoon:{"at":"HM","n":0}');
    assert.equal(band(15, station, 16_000), 'reservation.undo.expiredAt:{"at":"HM","n":0}');
  }
  assert.equal(band(null, '2026-11-21T10:00:00', 0), undefined);
  assert.match(ts('undo'), /this\.receivedAt = performance\.now\(\);/);
  assert.ok(!/new Date\(\)/.test(ts('undo')));
  for (const lang of ['vi', 'en']) for (const key of ['until', 'untilSoon', 'expiredAt']) assert.ok(JSON.parse(raw('i18n', `${lang}.json`)).reservation.undo[key], `${lang} ${key}`);
});

test('Hộp đơn (THẬT): ngày HT của lưới khác ngày của mốc ⇒ đọc lại đơn rồi mới mở hộp khách; cùng ngày ⇒ mở ngay', () => {
  const run = (gridDay, answer) => {
    const opened = [];
    let reads = 0;
    const x = box('detail', ['guestDialog(', 'private get marksOutdated(', 'private refreshMarks('], { ...m, dayKey: (v) => (v ? String(v).slice(0, 10) : null), mustStop: () => false }, {
      selected: { id: 5 }, editing: false, marksRefreshing: false, destroyed: false, grid: { systemDate: gridDay }, systemDate: null, data: { id: 1 }, roleContext: { currentDepartment: 1 }, subscriptions: [],
      marks: m.receiveMarks(dto(), 0), guestWriteAllowed: () => true, responseAdapter: { mutation: (r) => ({ ok: r.ok }), payload: (r) => r.data },
      service: { detail: () => ({ subscribe: (h) => { reads++; answer(h); } }) },
      openGuestDialog() { opened.push(this.marks?.systemDate?.slice(0, 10) ?? null); },
    });
    x.guestDialog('new');
    return [reads, opened];
  };
  assert.deepEqual(run('2026-11-21', () => {}), [0, ['2026-11-21']]);
  assert.deepEqual(run('2026-11-22', (h) => h.next({ ok: true, data: { timeMarks: dto({ systemDate: '2026-11-22T00:00:00' }) } })), [1, ['2026-11-22']]);
  assert.deepEqual(run('2026-11-22', (h) => h.error()), [1, [null]], 'đọc hỏng ⇒ bỏ mốc cũ, máy chủ quyết');
});
