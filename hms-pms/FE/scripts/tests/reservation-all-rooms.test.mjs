// =============================================================================
// reservation-all-rooms.test.mjs — «Check-in / Check-out TOÀN ĐƠN» (dev CHỐT 2026-12-11, ui-design v3.12):
//   (1) HÀNH VI hàm thuần `reservation.all-rooms.util.ts`: phòng được xét, phòng làm được / chưa được + VÌ SAO, tick sẵn, chỉ chạy phòng đang tick.
//   (2) NỐI DÂY (đọc mã nguồn): mã chặn của máy chủ đều có nhóm lý do; nút chạy khoá đúng lúc; nút đầu hộp theo trạng thái + quyền; đơn đông phòng chỉ bảng cuộn; hai thẻ trái / phải cao bằng nhau.
//   Chạy: `node --test scripts/tests/reservation-all-rooms.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';
import { box } from './_box-harness.mjs';

const ROOT = join(APP, '..', '..');
const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const i18n = (lang) => JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation;

let u;
let model;
let batch;
let batchUtil;
let dialog;
const cleanups = [];
before(async () => {
  for (const [file, set] of [['reservation.all-rooms.util.ts', (m) => (u = m)], ['reservation.model.ts', (m) => (model = m)], ['reservation.batch.model.ts', (m) => (batch = m)], ['reservation.batch.util.ts', (m) => (batchUtil = m)], ['reservation.dialog.util.ts', (m) => (dialog = m)]]) {
    const loaded = await loadTs(join(DIR, file));
    set(loaded.mod);
    cleanups.push(loaded.cleanup);
  }
});
after(() => cleanups.forEach((c) => c?.()));

const room = (id, status) => ({ id, status });
const row = (id, level, extra = {}) => ({ reservationRoomId: id, level, code: null, message: null, warnings: [], ...extra });

// ───────────── (1) HÀNH VI ─────────────

test('Phòng được xét: Check-in = Booked · Check-out = In-house + Booked; xem trước chỉ gửi phòng đúng trạng thái đầu vào (id tăng dần)', () => {
  const { Booked, Checkin, Checkout, Cancel } = model.RESERVATION_STATUS;
  const rooms = [room(9, Booked), room(3, Checkin), room(7, Checkout), room(5, Cancel), room(1, Booked), room(2, Checkin)];
  const { CheckIn, CheckOut } = batch.BATCH_OP;
  assert.deepEqual(u.allRoomsTargets(CheckIn, rooms).map((r) => r.id), [9, 1]);
  assert.deepEqual(u.allRoomsTargets(CheckOut, rooms).map((r) => r.id), [9, 3, 1, 2], 'phòng chưa Check-in cũng hiện — chính nó là lý do đơn chưa trả hết');
  assert.deepEqual(u.allRoomsPreviewIds(CheckIn, u.allRoomsTargets(CheckIn, rooms)), [1, 9]);
  assert.deepEqual(u.allRoomsPreviewIds(CheckOut, u.allRoomsTargets(CheckOut, rooms)), [2, 3]);
});

test('Dòng bảng: Hợp lệ / Cảnh báo ⇒ làm được; Chặn ⇒ nhóm lý do + câu máy chủ + cách gỡ; mã lạ / thiếu dòng ⇒ «lý do khác», không nút', () => {
  const { Booked } = model.RESERVATION_STATUS;
  const { Valid, Warning, Block } = batch.BATCH_LEVEL;
  const targets = [1, 2, 3, 4, 5].map((id) => room(id, Booked));
  const rows = u.allRoomsRows(batch.BATCH_OP.CheckIn, targets, { rows: [
    row(1, Valid), row(2, Warning, { warnings: ['Phòng bẩn', 'Quá sức chứa'] }), row(3, Block, { code: 'THIEU_KHACH', message: 'Chưa có khách' }), row(4, Block, { code: 'LA_LAM', message: 'Câu lạ' }),
  ] });
  assert.deepEqual(rows.map((r) => [r.id, r.ok, r.group, r.reason, r.fix]), [
    [1, true, 'ready', '', null],
    [2, true, 'ready', 'Phòng bẩn · Quá sức chứa', null],
    [3, false, 'noGuest', 'Chưa có khách', 'guest'],
    [4, false, 'other', 'Câu lạ', null],
    [5, false, 'other', '', null],
  ]);
  assert.deepEqual(rows.map((r) => r.warnings), [[], ['Phòng bẩn', 'Quá sức chứa'], [], [], []], 'mỗi cảnh báo một phần tử — vẽ mỗi câu một dòng');
});

test('Check-out: phòng còn Booked = «chưa Check-in» (không cần xem trước); Folio còn số dư ⇒ nhóm folio, gỡ bằng mở Folio', () => {
  const { Booked, Checkin } = model.RESERVATION_STATUS;
  const rows = u.allRoomsRows(batch.BATCH_OP.CheckOut, [room(1, Booked), room(2, Checkin)], { rows: [row(2, batch.BATCH_LEVEL.Block, { code: 'FOLIO_CHUA_TAT_TOAN', message: 'Còn 500.000' })] });
  assert.deepEqual(rows.map((r) => [r.ok, r.group, r.reason, r.fix]), [[false, 'notCheckedIn', '', null], [false, 'folio', 'Còn 500.000', 'folio']]);
});

const ready = (...ids) => ids.map((id) => ({ id, ok: true, group: 'ready', reason: '' }));

test('Tick sẵn mọi phòng làm được; xem trước lại giữ phòng đã bỏ tick, tick phòng MỚI làm được, rơi phòng không còn làm được', () => {
  assert.deepEqual([...u.allRoomsSelection([...ready(1, 2), { id: 3, ok: false }], null)], [1, 2]);
  const previous = { ready: new Set([1, 2, 4]), selected: new Set([1, 4]) };
  assert.deepEqual([...u.allRoomsSelection([...ready(1, 2, 3), { id: 4, ok: false }], previous)], [1, 3], '2 vẫn bỏ tick · 3 mới làm được · 4 hết làm được');
});

test('Chỉ chạy phòng làm được VÀ đang tick; cảnh báo chỉ tính trên phòng đang tick; chip «làm được» đứng đầu', () => {
  const rows = [{ id: 8, ok: true, group: 'ready', reason: 'cảnh báo' }, { id: 2, ok: true, group: 'ready', reason: '' }, { id: 5, ok: false, group: 'noGuest', reason: 'x' }, { id: 6, ok: false, group: 'noGuest', reason: 'y' }];
  assert.deepEqual(u.allRoomsRunIds(rows, new Set([8, 2, 5])), [2, 8], 'phòng bị chặn không bao giờ được gửi');
  assert.equal(u.allRoomsWarned(rows, new Set([2, 5])), 0);
  assert.equal(u.allRoomsWarned(rows, new Set([8, 5])), 1);
  assert.deepEqual(u.allRoomsGroups(rows), [{ group: 'ready', count: 2 }, { group: 'noGuest', count: 2 }]);
});

test('Folio chung còn số dư: phòng máy chủ chặn «chỉ khi trả hết» vẫn tick được, không tự tick; tick hết ⇒ câu vướng; không còn phòng nào khác ⇒ chặn hẳn', () => {
  const { Checkin } = model.RESERVATION_STATUS;
  const { Valid, Block } = batch.BATCH_LEVEL;
  const targets = [room(1, Checkin), room(2, Checkin)];
  const last = row(2, Block, { code: 'FOLIO_CHUNG_CHUA_TAT_TOAN', message: 'MAIN còn 300.000' });
  const rows = u.allRoomsRows(batch.BATCH_OP.CheckOut, targets, { rows: [row(1, Valid), last] });
  assert.deepEqual(rows.map((r) => [r.id, r.ok, r.group, r.fix, r.allOut]), [[1, true, 'ready', null, ''], [2, true, 'ready', 'folio', 'MAIN còn 300.000']]);

  assert.deepEqual([...u.allRoomsSelection(rows, null)], [1], 'lượt đầu: không tự tick phòng sẽ khoá nút chạy');
  assert.deepEqual([...u.allRoomsSelection(rows, { ready: new Set([1]), selected: new Set([1]) })], [1], 'mới làm được lại cũng không tự tick');
  assert.deepEqual([...u.allRoomsSelection(rows, { ready: new Set([1, 2]), selected: new Set([2]) })], [2], 'người dùng đã tick ⇒ giữ');

  assert.equal(u.allRoomsAllOut(rows, new Set([1])), '');
  assert.equal(u.allRoomsAllOut(rows, new Set([2])), '', 'đổi phòng ở lại cũng chạy được — không khoá cứng một phòng');
  assert.equal(u.allRoomsAllOut(rows, new Set([1, 2])), 'MAIN còn 300.000');

  const none = u.allRoomsRows(batch.BATCH_OP.CheckOut, [room(2, Checkin)], { rows: [last] });
  assert.deepEqual([none[0].ok, none[0].group, none[0].fix], [false, 'folio', 'folio']);
});

// ───────────── (2) CHẠY MÃ THẬT của cửa sổ (nạp · xem trước · chạy) ─────────────

/** Ô giờ chung giả: nhớ giá trị + cờ lỗi. */
const control = (value, invalid = false) => ({ value, invalid, setValue(v) { this.value = v; } });
const cdr = { markForCheck() {} };

test('Nút chạy khoá: đang tick trả hết khi Folio chung còn vướng · giờ chung trống / sai · bản xem trước cũ · chưa đánh dấu đã đọc', () => {
  const locked = (over = {}, time = control('11:00')) => box('allRooms', ['get runLocked('], {}, {
    hotelChanged: false, busy: false, previewing: false, stale: false, count: 2, warned: 0, acknowledged: false, allOutText: '', timeKey: 'actualCheckOutTime', form: { get: () => time }, ...over,
  }).runLocked;
  assert.equal(locked(), false);
  assert.equal(locked({ allOutText: 'MAIN còn 300.000' }), true);
  assert.equal(locked({}, control(null, true)), true);
  assert.equal(locked({ stale: true }), true);
  assert.equal(locked({ count: 0 }), true);
  assert.equal(locked({ warned: 1 }), true);
  assert.equal(locked({ warned: 1, acknowledged: true }), false);
});

test('Đánh dấu «đã đọc»: giữ khi cảnh báo không đổi / bớt phòng; có cảnh báo MỚI (phòng khác hoặc câu khác) ⇒ phải đọc lại', () => {
  const x = box('allRooms', ['private setSelection('], {}, {
    allRows: [{ id: 1, ok: true, reason: 'Phòng bẩn' }, { id: 2, ok: true, reason: 'Trả sớm' }], selection: new Set(), seenWarnings: new Set(), acknowledged: false, syncReason() {}, cdr,
  });
  x.setSelection(new Set([1]));
  x.acknowledged = true;
  x.setSelection(new Set([1]));
  assert.equal(x.acknowledged, true);
  x.setSelection(new Set([1, 2]));
  assert.equal(x.acknowledged, false, 'thêm phòng có cảnh báo');
  x.acknowledged = true;
  x.setSelection(new Set([2]));
  assert.equal(x.acknowledged, true, 'bớt phòng');
  x.allRows = [{ id: 2, ok: true, reason: 'Trả sớm · Quá giờ' }];
  x.setSelection(new Set([2]));
  assert.equal(x.acknowledged, false, 'cùng phòng nhưng câu đổi');
});

/** Cửa sổ giả cho `runPreview`: `during` chạy trong lúc chờ máy chủ. */
function previewBox({ during = () => {}, ok = true } = {}) {
  const time = control('11:00');
  const applied = [];
  const x = box('allRooms', ['get isIn(', 'get timeKey(', 'async runPreview('], {
    allRoomsPreviewIds: u.allRoomsPreviewIds, buildPreview: batchUtil.buildPreview, composeActual: dialog.composeActual,
    BATCH_OP: batch.BATCH_OP, firstValueFrom: (v) => Promise.resolve(v), placeServerFieldError: () => false,
  }, {
    hotelChanged: false, turn: 0, previewSeq: 0, previewing: false, stale: true, topNote: null, context: { systemDate: '2026-12-01T00:00:00' }, marks: { actualDefault: '2026-12-01T09:00' }, cdr,
    data: { op: batch.BATCH_OP.CheckOut, reservationId: 5 }, targets: [room(2, model.RESERVATION_STATUS.Checkin)], form: { get: () => time },
    service: { batchPreview: () => { during(time); return { rows: [] }; } },
    responseAdapter: { mutation: () => ({ ok, message: 'Giờ trả lớn hơn giờ hiện tại' }), payload: (v) => v },
    readStopped: () => false, applyPreview: (dto) => applied.push(dto),
  });
  return { x, applied };
}

test('Xem trước: giờ đổi trong lúc chờ ⇒ bỏ bản cũ, nút vẫn khoá; giờ giữ nguyên ⇒ áp; máy chủ từ chối ⇒ câu lỗi ở đầu thân, không áp', async () => {
  const changed = previewBox({ during: (time) => time.setValue('12:00') });
  await changed.x.runPreview();
  assert.deepEqual([changed.applied.length, changed.x.stale, changed.x.previewing], [0, true, false]);

  const same = previewBox();
  await same.x.runPreview();
  assert.deepEqual([same.applied.length, same.x.stale, same.x.previewing], [1, false, false]);

  const refused = previewBox({ ok: false });
  await refused.x.runPreview();
  assert.deepEqual([refused.applied.length, refused.x.stale, refused.x.topNote.tone], [0, true, 'error']);
});

/** Cửa sổ giả cho `load`: `previewResult` = bản xem trước nhận được (null = không có), `timeInvalid` = máy chủ gắn lỗi lên ô giờ. */
function loadBox({ previewResult = null, timeInvalid = false } = {}) {
  const time = control('09:30');
  const gate = [];
  const x = box('allRooms', ['get isIn(', 'get timeKey(', 'async load('], {
    allRoomsTargets: u.allRoomsTargets, allRoomsPreviewIds: u.allRoomsPreviewIds, timeOfStamp: dialog.timeOfStamp, receiveMarks: () => null, checkInDefaultOf: () => null, BATCH_OP: batch.BATCH_OP, firstValueFrom: (v) => Promise.resolve(v),
  }, {
    hotelChanged: false, turn: 0, loadFailed: false, stale: false, preview: null, cdr, data: { op: batch.BATCH_OP.CheckIn }, form: { get: () => time },
    loadGate: { start: () => gate.push('start'), stop: () => gate.push('stop') },
    service: { formContext: () => ({ systemDate: '2026-12-01T00:00:00' }) }, responseAdapter: { payload: (v) => v }, readStopped: () => false,
    fetchRooms: async () => [room(1, model.RESERVATION_STATUS.Booked)],
    async runPreview() { this.preview = previewResult; time.invalid = timeInvalid; },
  });
  return { x, time, gate };
}

test('Nạp: máy chủ từ chối GIỜ ⇒ không đứng ở màn lỗi (còn ô giờ để sửa); không nhận được bản xem trước ⇒ lỗi nạp', async () => {
  const rejected = loadBox({ timeInvalid: true });
  await rejected.x.load();
  assert.equal(rejected.x.loadFailed, false);

  const lost = loadBox();
  await lost.x.load();
  assert.equal(lost.x.loadFailed, true);
  assert.deepEqual(lost.gate, ['start', 'stop']);
});

test('Nạp lại sau lượt bị từ chối: giữ giờ đã nhập, giữ bảng (không khung xương), khoá nút tới khi có bản mới', async () => {
  const again = loadBox({ previewResult: { rows: [] } });
  await again.x.load(true);
  assert.deepEqual([again.time.value, again.x.stale, again.gate], ['09:30', true, []]);
});

/** Cửa sổ giả cho `run`: `sent` = kết quả của lần ghi. */
function runBox(sent) {
  const reloads = [];
  const x = box('allRooms', ['async run('], {
    cleanReason: batchUtil.cleanReason, runPayloadOf: batchUtil.runPayloadOf, resultMatches: batchUtil.resultMatches, allRoomsRunIds: u.allRoomsRunIds,
  }, {
    previewPayload: { reservationId: 5, operationType: batch.BATCH_OP.CheckOut, reservationRoomIds: [1, 2] }, runLocked: false, needsReason: false, acknowledged: true, topNote: null, step: 'select', cdr,
    data: { op: batch.BATCH_OP.CheckOut, reservationId: 5 }, allRows: ready(1, 2), selection: new Set([2]), form: { get: () => control(null) }, intentOf: (k) => k, service: {},
    async write(_intent, draft) { this.sentDraft = draft; this.topNote = { tone: 'error', text: 'Máy chủ từ chối' }; return sent; },
    async load(keepTime) { reloads.push(keepTime); this.topNote = null; },
  });
  return { x, reloads };
}

test('Chạy: chỉ gửi phòng đang tick; bị từ chối ⇒ nạp lại giữ giờ và giữ câu lỗi; đòi xác nhận ⇒ đọc lại; mất phản hồi ⇒ không nạp lại', async () => {
  const refused = runBox({ done: false, kind: 'rejected' });
  await refused.x.run();
  assert.deepEqual(refused.x.sentDraft.reservationRoomIds, [2]);
  assert.deepEqual([refused.reloads, refused.x.topNote?.text, refused.x.acknowledged], [[true], 'Máy chủ từ chối', true]);

  const confirm = runBox({ done: false, kind: 'rejected', saved: { resultCode: 'CONFIRM_REQUIRED' } });
  await confirm.x.run();
  assert.equal(confirm.x.acknowledged, false);

  const lost = runBox({ done: false, kind: 'lost' });
  await lost.x.run();
  assert.deepEqual(lost.reloads, []);
});

// ───────────── (3) NỐI DÂY ─────────────

test('Mọi mã chặn Check-in / Check-out của máy chủ đều có nhóm lý do (đổi mã ở BE ⇒ ca này đỏ); mỗi nhóm / nút gỡ có chữ vi + en', () => {
  const source = readdirSync(BE).filter((f) => /^Reservation\w*Rules\.cs$/.test(f)).map((f) => raw(BE, f)).join('\n');
  const names = ['CodeNoGuest', 'CodeMissingDocument', 'CodeRoomRequired', 'CodeRoomUnusable', 'CodeDateMismatch', 'CodeNoRoomBinding', 'CodeHoldBlocked', 'CodeNoSystemDate',
    'CodeFolioBlocked', 'CodeFolioLastRoom', 'CodeReturnDatePast', 'CodeShortenForbidden'];
  const codes = [...names.map((n) => new RegExp(`const string ${n} = "([^"]+)"`).exec(source)?.[1] ?? `thiếu hằng ${n}`), 'ACTUAL_BEFORE_CHECKIN'];
  const groups = new Set(['ready', 'notCheckedIn', 'other']);
  const fixes = new Set();
  for (const c of codes) {
    const [r] = u.allRoomsRows(batch.BATCH_OP.CheckIn, [room(1, model.RESERVATION_STATUS.Booked)], { rows: [row(1, batch.BATCH_LEVEL.Block, { code: c })] });
    assert.notEqual(r.group, 'other', c);
    groups.add(r.group);
    if (r.fix) fixes.add(r.fix);
  }
  for (const lang of ['vi', 'en']) {
    const all = i18n(lang).allRooms;
    for (const g of groups) if (g !== 'ready') assert.ok(all.group[g]?.trim(), `${lang}: allRooms.group.${g}`);
    for (const f of fixes) assert.ok(all.fix[f]?.trim(), `${lang}: allRooms.fix.${f}`);
    for (const op of Object.values(batch.BATCH_OP).filter((v) => v === batch.BATCH_OP.CheckIn || v === batch.BATCH_OP.CheckOut)) {
      for (const k of ['title', 'ready', 'excluded']) assert.ok(all[k][op]?.trim(), `${lang}: allRooms.${k}.${op}`);
    }
  }
});

const formTs = () => code(raw(DIR, 'batch', 'reservation-all-rooms-form.component.ts'));
const formHtml = () => code(raw(DIR, 'batch', 'reservation-all-rooms-form.component.html'));

test('Cửa sổ toàn đơn: ô tick khoá với phòng chưa làm được; nút chạy khoá khi đổi khách sạn / bản xem trước cũ / không phòng / chưa đọc cảnh báo; chỉ gửi phòng đang tick', () => {
  const ts = formTs();
  const html = formHtml();
  assert.match(html, /<ct-checkbox \[ngModel\]="selection\.has\(row\.id\)" \[disabled\]="!row\.ok"/);
  assert.match(html, /\[disabled\]="hotelChanged \|\| runLocked" \(click\)="run\(\)"/);
  assert.match(html, /@if \(listShown\) \{/, 'giờ bị từ chối ở lượt đầu ⇒ chỉ vẽ ô giờ');
  assert.match(html, /@if \(allOutText\) \{/, 'trả hết mà Folio chung vướng ⇒ nói vì sao ngay trên nút');
  assert.match(html, /@for \(line of row\.warnings; track \$index\) \{/, 'không dồn các cảnh báo thành một khối');
  assert.match(ts, /time\.valueChanges\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(\) => \{ this\.stale = true;/, 'đổi giờ ⇒ khoá NGAY, không đợi ngừng gõ');
  assert.match(ts, /reservationRoomIds: allRoomsRunIds\(this\.allRows, this\.selection\)/);
  assert.match(html, /@if \(row\.fix && canFix\(row\)\) \{ <g-button/, 'nút gỡ chỉ khi được phép');
});

test('Nút đầu hộp: chỉ khi còn phòng đúng trạng thái + đủ quyền lô; mở và gỡ vướng đều kiểm lại', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  assert.match(html, /@if \(checkInAllShown\) \{ <g-button[^>]*\[disabled\]="editing" \(click\)="openAll\(BATCH_OP\.CheckIn\)">/);
  assert.match(html, /@if \(checkOutAllShown\) \{ <g-button[^>]*\[disabled\]="editing" \(click\)="openAll\(BATCH_OP\.CheckOut\)">/);
  assert.match(ts, /get checkInAllShown\(\): boolean \{ return batchOpAllowed\(BATCH_OP\.CheckIn, this\.readOnly, \(a\) => this\.can\(a\)\) && \(this\.counts\?\.booked \?\? 0\) > 0; \}/);
  assert.match(ts, /get checkOutAllShown\(\): boolean \{ return batchOpAllowed\(BATCH_OP\.CheckOut, this\.readOnly, \(a\) => this\.can\(a\)\) && \(this\.counts\?\.checkin \?\? 0\) > 0; \}/);
  assert.match(ts, /openAll\(op: BatchOp\): void \{\s*if \(op === BATCH_OP\.CheckIn \? !this\.checkInAllShown : !this\.checkOutAllShown\) return;/);
  assert.match(ts, /fixRoom\(fix: AllRoomsFix, room: ReservationRoomDTO\): void \{\s*if \(!this\.canFixRoom\(fix, room\)\) return;/);
});

test('Đơn đông phòng: thân cửa sổ không cuộn, CHỈ bảng cuộn; giờ chung / nút luôn thấy', () => {
  const styles = raw(ROOT, 'src', 'styles.scss');
  assert.match(formHtml(), /<mat-dialog-content class="pms-lock-content"/);
  assert.match(styles, /mat-dialog-content\.pms-lock-content \{[^}]*overflow: hidden;/);
  assert.match(styles, /\.pms-lock-content > g-simple-table \{[^}]*min-height: 140px;/);
});

test('Hộp chi tiết: thẻ danh sách phòng (trái) và thẻ thông tin phòng (phải) cùng mép trên / dưới (dev CHỐT 2026-12-11)', () => {
  const ts = raw(DIR, 'detail', 'reservation-detail.component.ts');
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  assert.match(ts, /\.g-sidebar\.rv-split \{[^}]*align-items: stretch; height: 100%; \}/);
  assert.match(html, /<div class="g-card rv-main pms-card-raised pms-footer-plain">/);
  assert.match(html, /<aside class="g-card rv-panel pms-card-raised"/);
});
