// =============================================================================
// reservation-dot3.test.mjs — canh việc GHÉP bản mẫu đợt 3 (khách trong phòng và sửa đơn, dev chốt 2026-12-09 «chốt theo mặc định, ghép thực tế đi»; `_contracts/modules/Reservation/ui-design.md` «v3-Đ3»; decisions #124).
//   (1) HÀM THUẦN: mã kỹ thuật sau câu lý do (Đ3-B, `previewFallbackCode` / `resultFallbackCode`).
//   (2) DẢI CỦA TỪNG HỘP: chạy NGUYÊN VĂN `buildBand` / `ngOnInit` / `load` / `askShortenReason` / `codeOf` và vài getter của component thật với `this` giả — gồm lỗi cũ «Trả dự kiến» in chuỗi thô.
//   (3) MẪU: thứ tự khối chính; Đ3-1 (Nhóm đối tác / Đối tác khoá, không nằm trong lệnh sửa đơn); Đ3-2 («Tên đặt phòng» dưới «Khách đoàn»); Đ3-A (ô bắt buộc trên bảng); nút chính khoá khi đang nạp / nạp lỗi.
//   Giới hạn nói thẳng: KHÔNG dựng component Angular. Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/reservation-dot3.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import typescript from 'typescript';
import { loadTs, APP } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');

const BOXES = {
  guest: ['guest', 'reservation-guest-form'],
  edit: ['edit', 'reservation-edit-form'],
  room: ['room', 'reservation-room-form'],
  shorten: ['room', 'reservation-shorten-dialog'],
  sensitive: ['sensitive', 'reservation-sensitive-form'],
  import: ['import-guests', 'reservation-import-guests-form'],
  result: ['batch', 'reservation-batch-result'],
  detail: ['detail', 'reservation-detail'],
  checkout: ['check-out', 'reservation-check-out-form'],
};
const html = (key) => code(raw(BOXES[key][0], `${BOXES[key][1]}.component.html`));
const ts = (key) => code(raw(BOXES[key][0], `${BOXES[key][1]}.component.ts`));

const t = (k, p) => (p ? `${k}:${JSON.stringify(p)}` : k);
const f = { day: (v) => `D(${v})`, stamp: (v) => `S(${v})`, time: (v) => `T(${v})` };
const L = (key) => `reservation.${key}`;
const labels = (cells) => cells.map((c) => c.label);

let b;
let real;
const cleanups = [];

before(async () => {
  const band = await loadTs(join(DIR, 'reservation.band.util.ts'));
  b = band.mod;
  cleanups.push(band.cleanup);
  const files = ['reservation.dialog.util.ts', 'reservation.detail.util.ts', 'reservation.batch.model.ts', 'reservation.edit.util.ts', 'reservation.satellite.util.ts', 'reservation.create.util.ts'];
  const loaded = await Promise.all(files.map((name) => loadTs(join(DIR, name))));
  loaded.forEach((x) => cleanups.push(x.cleanup));
  real = Object.assign({}, ...loaded.map((x) => x.mod));
});
after(() => cleanups.forEach((c) => c?.()));

/** Nguyên văn một thành viên của lớp component: từ dòng khai báo (thụt 2) tới ngoặc nhọn đóng của THÂN (bỏ qua ngoặc trong chữ ký). */
function member(source, head) {
  const at = source.indexOf(`\n  ${head}`);
  assert.ok(at >= 0, `không thấy thành viên «${head}»`);
  let paren = 0;
  let depth = 0;
  let body = false;
  for (let i = at; i < source.length; i++) {
    const c = source[i];
    if (c === '(') paren++;
    else if (c === ')') paren--;
    else if (c === '{') { if (paren === 0) body = true; depth++; } else if (c === '}' && --depth === 0 && body && paren === 0) return source.slice(at, i + 1);
  }
  throw new Error(`không khớp ngoặc của «${head}»`);
}

/** Lớp CHỈ gồm các thành viên đã nêu của component THẬT, chạy với `this` giả (không Angular). */
function box(key, heads, deps, state) {
  const source = ts(key);
  const js = typescript.transpileModule(`class Box {\n${heads.map((h) => member(source, h)).join('\n')}\n}`, { compilerOptions: { target: typescript.ScriptTarget.ES2022 } }).outputText;
  const Box = new Function(...Object.keys(deps), `${js}\nreturn Box;`)(...Object.values(deps));
  return Object.assign(new Box(), { translate: { instant: t }, band: [], ...state });
}

const deps = (more = {}) => ({
  bandCell: b.bandCell, bandSub: b.bandSub, roomBandCell: b.roomBandCell, stayBandCell: b.stayBandCell,
  BAND_FORMAT: f, RENTAL: { Day: 0, Hour: 1 }, systemDayText: real.systemDayText, ...more,
});

/** Mỗi dấu mốc phải CÓ và đứng đúng thứ tự trong mẫu. */
function order(source, marks, where) {
  let last = -1;
  for (const mark of marks) {
    const at = source.indexOf(mark, last + 1);
    assert.ok(at > last, `${where}: «${mark}» không có hoặc sai thứ tự`);
    last = at;
  }
}

/** Đoạn mẫu của một khối `<section|aside ... data-section="x">` tới thẻ đóng của nó. */
function section(source, name, tag = 'section') {
  const at = source.indexOf(`data-section="${name}"`);
  assert.ok(at >= 0, `không thấy khối ${name}`);
  return source.slice(at, source.indexOf(`</${tag}>`, at));
}

const ROOM = { roomCode: '103', roomTypeName: 'Deluxe', status: 3, rentalType: 0, checkInTime: '2026-12-01T14:00:00', checkOutTime: '2026-12-05T12:00:00', actualCheckInTime: '2026-12-01T15:10:00', nights: 4 };

/** FormGroup giả vừa đủ cho `load` / `ngOnInit` / getter. */
function fakeForm(values = {}) {
  const controls = {};
  const get = (name) => (controls[name] ??= { value: values[name] ?? null, dirty: false, enable() {}, disable() {}, updateValueAndValidity() {}, markAsTouched() {} });
  return { get, getRawValue: () => ({ ...values }), patchValue: (v) => Object.assign(values, v), disable() {}, markAsUntouched() {} };
}

/** Mảng hằng khai ngoài lớp (`const X = [...]`) của component thật. */
const listConst = (key, name) => {
  const found = new RegExp(`const ${name} = (\\[[^\\]]*\\])`).exec(ts(key));
  assert.ok(found, `không thấy mảng ${name}`);
  return new Function(`return ${found[1]};`)();
};

/** Phụ thuộc và `this` giả của một lượt NẠP: `takeReady` trả ngay bộ phản hồi `data.payload`. */
const takeReady = (data) => ({ subscribe: ({ next }) => next(data.payload) });
const loaded = (data) => ({
  hotelChanged: false, roleContext: { currentDepartment: 1 }, readStopped: () => false, cdr: { markForCheck() {} }, service: {}, data,
  responseAdapter: { payload: (res) => res?.data ?? null, mutation: (res) => ({ ok: !!res?.data, message: '' }) },
});
const quiet = { pipe: () => ({ subscribe: () => null }), next() {} };
const rx = { watchControls: () => null, debounceTime: () => null, switchMap: () => null };

// ───────────────────────── Đ3-B: mã kỹ thuật sau câu lý do ─────────────────────────

test('Đ3-B: mã máy chủ CHỈ còn hiện khi dòng không có chữ nào (xem trước + kết quả nhập khách)', () => {
  const { Processed, Error: Failed } = real.BATCH_RESULT;
  assert.equal(b.resultFallbackCode({ result: Processed, resultCode: 'ERR-X' }), null, 'đã xử lý ⇒ không mã');
  assert.equal(b.resultFallbackCode({ result: Failed, resultCode: 'ERR-X', message: 'Câu' }), null);
  assert.equal(b.resultFallbackCode({ result: Failed, resultCode: 'ERR-X', holdContent: 'Chờ' }), null);
  assert.equal(b.resultFallbackCode({ result: Failed, resultCode: ' ERR-X ', message: '  ' }), 'ERR-X');
  assert.equal(b.resultFallbackCode({ result: Failed }), null);
  assert.equal(b.previewFallbackCode({ level: real.BATCH_LEVEL.Block, code: 'ERR-Y', message: 'Câu' }), null);
  assert.equal(b.previewFallbackCode({ level: real.BATCH_LEVEL.Block, code: 'ERR-Y' }), 'ERR-Y');
});

test('Đ3-B: bảng kết quả DÙNG CHUNG — MỌI loại lô không in mã sau câu; không có câu thì còn mã; chuỗi sao chép lỗi vẫn kèm mã', () => {
  const { Error: Failed, Processed } = real.BATCH_RESULT;
  const item = { result: Failed, resultCode: 'ERR-X', message: 'Câu' };
  for (const showGuest of [true, false]) {
    const x = box('result', ['codeOf('], { resultFallbackCode: b.resultFallbackCode }, { showGuest });
    assert.equal(x.codeOf(item), null, 'có câu ⇒ ẩn mã (nhập khách, thao tác lô, tự xếp phòng)');
    assert.equal(x.codeOf({ ...item, message: null }), 'ERR-X', 'không câu ⇒ còn mã');
    assert.equal(x.codeOf({ ...item, result: Processed, message: null }), null);
  }
  const lines = box('result', ['get errorLines('], { BATCH_RESULT: real.BATCH_RESULT }, { current: { items: [{ ...item, roomCode: '101' }, { result: Processed }] } }).errorLines;
  assert.deepEqual(lines, ['reservation.dlg.roomWord 101 · ERR-X · Câu']);
  assert.match(html('result'), /@if \(codeOf\(item\); as code\) \{ <span [^>]*>\{\{ code \}\}<\/span> \}/);
  assert.doesNotMatch(html('result'), /item\.resultCode/, 'mẫu không in thẳng mã');
  for (const folder of [['batch', 'reservation-batch-form'], ['auto-assign', 'reservation-auto-assign-form'], ['import-guests', 'reservation-import-guests-form']]) {
    assert.match(code(raw(folder[0], `${folder[1]}.component.html`)), /<app-reservation-batch-result/, `${folder[1]} vẫn dùng bảng chung`);
  }
});

// ───────────────────────── Khách trong phòng ─────────────────────────

const GUEST_STATE = (mode, room = ROOM, extra = {}) => ({
  mode,
  data: { mode, room, systemDate: '2026-12-02T00:00:00', allGuests: [{ checkOutTime: null }, { checkOutTime: 'x' }], guest: { fullName: 'Khách B', identificationCard: '0123' }, ...extra },
});

test('Khách cũ / khách mới: hai ô (Phòng kèm trạng thái + số khách · Giờ vào); phòng đang ở ⇒ «vào khi thêm»', () => {
  const run = (state) => { const x = box('guest', ['private buildBand('], deps(), state); return x.buildBand(); };
  const booked = run(GUEST_STATE('new', { ...ROOM, status: 1, actualCheckInTime: null }));
  assert.deepEqual(labels(booked), [L('dlg.fact.room'), L('ctx.plannedIn')]);
  assert.equal(booked[0].sub, `${L('statusName.booked')} · ${t(L('ctx.guests'), { n: 1 })}`, 'chỉ đếm khách chưa rời');
  assert.equal(booked[1].value, `S(${ROOM.checkInTime})`);
  const staying = run(GUEST_STATE('pick'));
  assert.equal(staying[1].value, L('ctx.inOnAdd'));
  assert.match(staying[0].sub, /ctx\.staying/);
});

test('Sửa giờ / gỡ khách: Khách (số giấy tờ) · Phòng · Vào thực · Trả dự kiến — NGÀY ĐÃ ĐỊNH DẠNG (lỗi cũ in «2026-12-05 12:00»)', () => {
  for (const mode of ['time', 'remove']) {
    const cells = box('guest', ['private buildBand('], deps(), GUEST_STATE(mode)).buildBand();
    assert.deepEqual(labels(cells), [L('dlg.fact.guest'), L('dlg.fact.room'), L('ctx.actualIn'), L('ctx.plannedOut')], mode);
    assert.equal(cells[0].value, 'Khách B');
    assert.equal(cells[0].sub, '0123');
    assert.equal(cells[2].value, `S(${ROOM.actualCheckInTime})`, mode);
    assert.equal(cells[3].value, `S(${ROOM.checkOutTime})`, mode);
    const none = box('guest', ['private buildBand('], deps(), GUEST_STATE(mode, { ...ROOM, actualCheckInTime: null })).buildBand();
    assert.equal(none[2].value, '—', 'chưa nhận phòng ⇒ ô vẫn đứng với «—»');
  }
  assert.doesNotMatch(ts('guest'), /\.replace\('T'/, 'không cắt chuỗi ngày bằng tay');
  const band = code(raw('context-band', 'reservation-context-band.component.ts'));
  assert.match(band, /stamp: \(value\) => formatDateTime\(value, DIALOG_STAMP\)/);
  assert.equal(real.DIALOG_STAMP, 'dd/MM/yyyy HH:mm');
});

test('Hộp khách: badge + dải ở đầu hộp; tiêu đề ngắn; khối theo thứ tự; câu lỗi máy chủ ở CUỐI thân; gỡ khách vẫn là nút đỏ', () => {
  const view = html('guest');
  order(view, ['title-suffix', 'summary-band', '<mat-dialog-content>', 'reservation.guest.removeNote', 'data-section="duplicate"', 'data-field="customerId"', 'data-section="guest"', 'data-section="more"',
    'data-field="inDate"', 'data-field="outDate"', 'data-slot="server-note"', '<mat-dialog-actions'], 'khách');
  assert.match(ts('guest'), /get titleText\(\): string \{ return this\.translate\.instant\(`reservation\.guest\.titleShort\.\$\{this\.data\.mode\}`\); \}/);
  assert.match(view, /\[color\]="mode === 'remove' \? 'danger' : 'primary'"/);
});

// ───────────────────────── Sửa đơn ─────────────────────────

test('Sửa đơn: «Đối tác và nguồn đặt» → «Tùy chọn thêm» → Ghi chú → «Người đặt»; đơn tạm giữ đứng hàng riêng dưới công tắc', () => {
  const view = html('edit');
  order(view, ['title-suffix', 'summary-band', 'data-section="source"', 'data-section="more"', 'data-section="hold"', 'data-field="colorVisitors"', 'data-section="note"', '<aside', 'data-section="orderer"'], 'sửa đơn');
  order(section(view, 'orderer'), ['data-field="ordererFullName"', 'data-field="ordererPhone"', 'data-field="ordererEmail"', 'data-field="paymentId"'], 'người đặt');
});

test('Đ3-1: Nhóm đối tác + Đối tác hiện ở thẻ đầu nhưng KHOÁ, form riêng, không đi trong lệnh sửa đơn', () => {
  const source = section(html('edit'), 'source');
  order(source, ['data-field="partnerGroupId"', 'data-field="partnerId"', 'data-field="bookingStatusId"', 'data-field="onlineCode"'], 'thẻ nguồn');
  assert.match(source, /\[options\]="partnerOptions\.partnerGroupId"/);
  assert.match(source, /\[options\]="partnerOptions\.partnerId"/);
  const text = ts('edit');
  assert.match(text, /this\.partnerForm = this\.fb\.group\(\{ partnerGroupId: \[\{ value: null, disabled: true \}\], partnerId: \[\{ value: null, disabled: true \}\] \}\);/);
  assert.doesNotMatch(text, /partner(Form|Options)[^\n]*\.enable\(/);
  assert.doesNotMatch(text.match(/const EDIT_FIELDS = \[[\s\S]*?\]/)[0], /partner/);
  assert.doesNotMatch(member(text, 'async save('), /partnerForm/);
});

test('Đ3-2: «Tên đặt phòng» nằm DƯỚI công tắc «Khách đoàn», không còn ở thẻ Người đặt', () => {
  const view = html('edit');
  order(section(view, 'more'), ['controlOptions.isBreakfast', 'controlOptions.autoMoveToMain', 'controlOptions.isVisitors', 'data-field="bookingName"'], 'tùy chọn thêm');
  assert.doesNotMatch(section(view, 'orderer'), /bookingName/);
});

test('Dải Sửa đơn: Trạng thái (chỉ xem) · Hình thức thuê · Lưu trú có năm; quá hạn giữ ⇒ thêm ô cảnh báo', () => {
  const run = (dto) => box('edit', ['private buildBand('], deps(), { dto }).buildBand();
  const dto = { status: 1, rentalType: 0, arrival: 'A', departure: 'Z' };
  const plain = run(dto);
  assert.deepEqual(labels(plain), [L('status'), L('rentalType'), L('ctx.stay')]);
  assert.equal(plain[0].sub, undefined);
  assert.equal(plain[2].value, 'D(A) → D(Z)');
  assert.equal(run({ ...dto, readOnly: true })[0].sub, L('ctx.readOnly'));
  const overdue = run({ ...dto, isHoldOverdue: true });
  assert.equal(overdue.length, 4);
  assert.deepEqual([overdue[3].label, overdue[3].value, overdue[3].tone], [L('edit.form.holdUntil'), L('ctx.holdOverdue'), 'warn']);
  assert.match(member(ts('edit'), 'load('), /this\.band = this\.buildBand\(\);/, 'dựng lại dải sau khi nạp');
});

// ───────────────────────── Thêm / sửa phòng, rút ngày trả ─────────────────────────

test('Thêm / sửa phòng: Thời gian lưu trú (số đêm ở đầu thẻ) → Chọn phòng (thêm) → Khách có nhãn bộ đếm → «Thay đổi khi lưu» (sửa)', () => {
  const view = html('room');
  order(view, ['title-suffix', 'summary-band', 'data-section="stay"', 'data-field="length"', 'data-field="stayFrom"', 'data-section="room"', 'data-field="roomTypeId"', 'data-field="price"',
    'data-section="guests"', 'data-field="adults"', 'data-field="childrens"', 'data-field="babies"', 'data-field="note"', 'data-section="impact"'], 'phòng');
  const guests = section(view, 'guests');
  for (const name of ['adults', 'childrens', 'babies']) assert.match(guests, new RegExp(`aria-hidden="true">\\{\\{ 'reservation\\.roomForm\\.form\\.${name}' \\| translate \\}\\}`), `nhãn thấy được của ${name}`);
});

test('Dải Thêm phòng: Hình thức thuê · Nhóm đối tác · Ăn sáng; Sửa phòng: Phòng · Hình thức thuê · (Vào thực) · Nhóm đối tác', () => {
  const run = (state) => box('room', ['private buildBand('], deps(), state).buildBand();
  const reservation = { rentalType: 0, partnerGroupName: 'Khách lẻ', isBreakfast: true };
  const add = run({ mode: 'add', reservation, room: null, data: {} });
  assert.deepEqual(labels(add), [L('rentalType'), L('sensitive.groupFilter'), L('ctx.breakfastLabel')]);
  assert.deepEqual(add.map((c) => c.value), [L('rental.day'), 'Khách lẻ', L('ctx.yes')]);
  const edit = run({ mode: 'edit', reservation, room: ROOM, data: {} });
  assert.deepEqual(labels(edit), [L('dlg.fact.room'), L('rentalType'), L('ctx.actualIn'), L('sensitive.groupFilter')]);
  assert.equal(edit[2].value, `S(${ROOM.actualCheckInTime})`);
  assert.equal(run({ mode: 'edit', reservation, room: { ...ROOM, actualCheckInTime: null }, data: {} }).length, 3);
});

test('Rút ngày trả: hộp Sửa phòng gửi đủ ngày (có năm) · giờ · phòng · đêm bị bỏ; dải hai ô; lý do là ô duy nhất', async () => {
  let opened;
  const x = box('room', ['private async askShortenReason('], {
    ...deps(), roomBandCell: () => ({ value: 'P.103 · Deluxe' }), formatDateTime: (v) => `F(${v})`, shortDays: (days, max) => `${days.length}/${max}`,
    stayNightDiff: () => ({ removed: ['a', 'b'] }), ReservationShortenDialogComponent: class {},
  }, {
    modulePrefix: 'reservation', context: { systemDate: 'SYS' }, reservation: { bookingReference: 'BK-1' }, roomLabel: 'P.103',
    dialog: { open: (_c, config) => { opened = config; return { afterClosed: () => ({ subscribe: (fn) => fn('lý do') }) }; } },
  });
  assert.equal(await x.askShortenReason(ROOM, 'NEW'), 'lý do');
  assert.deepEqual(
    [opened.data.datesText, opened.data.timesText, opened.data.roomText, opened.data.removedText, opened.data.systemDate],
    [`D(${ROOM.checkOutTime}) → D(NEW)`, `T(${ROOM.checkOutTime}) → T(NEW)`, 'P.103 · Deluxe', '2/3', 'SYS'],
  );

  const dialog = box('shorten', ['ngOnInit('], deps(), { data: opened.data, initFormWithDto: () => {} });
  dialog.ngOnInit();
  assert.deepEqual(labels(dialog.band), [L('shorten.checkOut'), L('shorten.removed')]);
  assert.equal(dialog.band[0].value, opened.data.datesText);
  assert.equal(dialog.band[0].sub, `${opened.data.timesText} · P.103 · Deluxe`);
  assert.equal(dialog.band[1].value, '2/3');
  order(html('shorten'), ['summary-band', 'data.consequence', 'data-field="reason"', "'reservation.cancel'", "'reservation.shorten.ok'"], 'rút ngày');
});

// ───────────────────────── Đổi đối tác / đổi nhóm / đổi loại ─────────────────────────

test('Đổi nhạy cảm: hậu quả → một thẻ: ô đích → cách tính giá → «Ảnh hưởng khi lưu» → Lý do (cuối); «ước tính» thành ⓘ', () => {
  const view = html('sensitive');
  order(view, ['title-suffix', 'summary-band', 'data-note="blocked"', '<section', 'data-field="partnerGroupId"', 'data-field="target"', 'data-field="priceMode"', 'data-section="impact"', 'data-slot="estimate"', 'data-field="reason"', '</section>'], 'nhạy cảm');
  const impact = member(ts('sensitive'), 'get impact(');
  assert.match(impact, /return lines;\s*\}$/, 'trích đủ thân get impact()');
  assert.doesNotMatch(impact, /impact\.estimate/, 'câu ước tính không còn là một dòng ảnh hưởng');
});

test('Dải đổi nhạy cảm: đổi loại phòng ⇒ Phòng (mã đơn) · Lưu trú; đối tác / nhóm ⇒ Đối tác hiện tại (nhóm) · Lưu trú (mã đơn)', () => {
  const reservation = { bookingReference: 'BK-1', partnerName: 'Công ty A', partnerGroupName: 'Công ty', arrival: 'A', departure: 'Z' };
  const run = (mode) => box('sensitive', ['private buildBand('], deps(), { mode, reservation, room: ROOM, data: { room: ROOM } }).buildBand();
  const type = run('roomType');
  assert.deepEqual(labels(type), [L('dlg.fact.room'), L('dlg.fact.stay')]);
  assert.equal(type[0].sub, 'BK-1');
  assert.match(type[0].value, /103.*Deluxe/);
  for (const mode of ['partner', 'priceGroup']) {
    const cells = run(mode);
    assert.deepEqual(labels(cells), [L('sensitive.currentPartner'), L('ctx.stay')], mode);
    assert.deepEqual([cells[0].value, cells[0].sub, cells[1].value, cells[1].sub], ['Công ty A', 'Công ty', 'D(A) → D(Z)', 'BK-1'], mode);
  }
});

// ───────────────────────── Nhập khách ─────────────────────────

test('Đ3-A: «Khi trùng hồ sơ» đứng TRÊN bảng xem trước; cột lý do không in mã', () => {
  const view = html('import');
  order(view, ['title-suffix', 'summary-band', 'data-strip="steps"', 'data-section="result"', 'data-section="upload"', 'data-section="preview"', 'levelChips', 'data-field="policy"', '<g-simple-table', '<mat-paginator'], 'nhập khách');
  assert.match(view, /fallbackCode\(row\); as code/);
  assert.doesNotMatch(view, /row\.code/);
  assert.match(ts('import'), /fallbackCode\([^)]*\)[^{\n]*\{\s*return previewFallbackCode\(row\); \}/);
  assert.match(member(ts('import'), 'async apply('), /this\.applyBlock === 'policy'\) \{ await this\.revealFieldErrors\(\); return; \}/, 'chưa chọn cách xử lý ⇒ lõi chỉ đúng ô');
});

test('Dải Nhập khách: Mã đơn (người đặt / đã ẩn danh) · Phòng nhận khách chỉ khi biết số phòng', () => {
  const run = (data) => box('import', ['private buildBand('], deps(), { data }).buildBand();
  const full = run({ bookingReference: 'BK-1', ordererFullName: 'Người đặt', roomCount: 2 });
  assert.deepEqual(labels(full), [L('bookingReference'), L('importGuests.roomsLabel')]);
  assert.equal(full[0].sub, 'Người đặt');
  assert.equal(full[1].value, t(L('importGuests.roomsValue'), { n: 2 }));
  const reopened = run({ bookingReference: 'BK-1', ordererFullName: 'Người đặt', ordererAnonymized: true });
  assert.equal(reopened.length, 1);
  assert.equal(reopened[0].sub, L('band.anonymized'));
});

// ───────────────────────── Khoá nút khi đang nạp / nạp lỗi ─────────────────────────

test('Đang nạp / nạp lỗi ⇒ khối lỗi có «Thử lại» và nút chính khoá (sửa đơn · thêm / sửa phòng · đổi nhạy cảm)', () => {
  const buttons = (view) => [...view.matchAll(/<g-button\b[^>]*\(click\)="save\([^>]*>/g)].map((m) => m[0]);
  for (const [key, count] of [['edit', 2], ['room', 2], ['sensitive', 1]]) {
    const view = html(key);
    assert.match(view, /@else if \(loadState === 'failed'\) \{\s*<g-error-state [^>]*\(retry\)="load\(\)"/, key);
    const found = buttons(view);
    assert.equal(found.length, count, `${key}: số nút ghi`);
    for (const button of found) assert.match(button, /\[disabled\]="[^"]*loadState !== 'ready'[^"]*"/, `${key}: nút ghi phải khoá theo loadState`);
  }
  for (const button of buttons(html('room'))) assert.match(button, /quoteGate\.pending/);
  assert.match(buttons(html('sensitive'))[0], /previewLoading \|\| !!blockMessage/);
});

// ───────────────────────── Đường NẠP thật: dải, ô khoá, danh sách ─────────────────────────

test('Sửa đơn — load(): đổ Nhóm đối tác / Đối tác vào form khoá + hai danh sách đúng ô, dựng dải', () => {
  const dto = { status: 1, rentalType: 0, arrival: 'A', departure: 'Z', partnerGroupId: 7, partnerGroupName: 'Nhóm A', partnerId: 9, partnerName: 'Công ty A', ordererCustomerId: 3, ordererFullName: 'Người đặt' };
  const x = box('edit', ['load(', 'private buildBand('], {
    ...deps(), takeReady, ReservationEditFormComponent: { source: () => null }, withCurrentChoice: (list) => list ?? [], mergeReloaded: (_c, fresh) => fresh, EDIT_FIELDS: listConst('edit', 'EDIT_FIELDS'),
  }, { ...loaded({ payload: [{ data: dto }, { data: {} }] }), dto: null, valuesOf: () => ({}), form: fakeForm(), partnerForm: { value: null, setValue(v) { this.value = v; } } });
  x.load();
  assert.equal(x.loadState, 'ready');
  assert.deepEqual(x.partnerForm.value, { partnerGroupId: 7, partnerId: 9 });
  assert.deepEqual(x.partnerGroupChoices, [{ id: 7, name: 'Nhóm A' }]);
  assert.deepEqual(x.partnerChoices, [{ id: 9, name: 'Công ty A' }]);
  assert.deepEqual(labels(x.band), [L('status'), L('rentalType'), L('ctx.stay')]);
  assert.equal(x.band[2].value, 'D(A) → D(Z)');
  assert.equal(x.linkedCustomerName, 'Người đặt');
  const source = section(html('edit'), 'source');
  assert.match(source, /<ct-field data-field="partnerGroupId" [^>]*\[dataSource\]="partnerGroupChoices"/);
  assert.match(source, /<ct-field data-field="partnerId" [^>]*\[dataSource\]="partnerChoices"/);
});

test('Sửa đơn chỉ xem: khoá ghi vào options của MỌI ô (lõi mở lại control theo options lúc dựng ô); sửa được thì mở, trừ «Giữ phòng đến» khi không tạm giữ', () => {
  const fields = listConst('edit', 'EDIT_FIELDS');
  const all = (value) => Object.fromEntries(fields.map((n) => [n, value(n)]));
  const run = (flags) => {
    const dto = { status: 4, rentalType: 0, arrival: 'A', departure: 'Z', ...flags };
    const x = box('edit', ['load(', 'private buildBand('], {
      ...deps(), takeReady, ReservationEditFormComponent: { source: () => null }, withCurrentChoice: (list) => list ?? [], mergeReloaded: (_c, fresh) => fresh, EDIT_FIELDS: fields, withDisabled: real.withDisabled,
    }, { ...loaded({ payload: [{ data: dto }, { data: {} }] }), dto: null, valuesOf: () => ({}), form: fakeForm(), partnerForm: { setValue() {} }, controlOptions: all((n) => ({ key: n, disabled: false })) });
    x.load();
    return all((n) => x.controlOptions[n].disabled);
  };
  assert.deepEqual(run({ readOnly: true, isHold: true }), all(() => true));
  assert.deepEqual(run({ readOnly: false, isHold: true }), all(() => false));
  assert.deepEqual(run({ readOnly: false, isHold: false }), all((n) => n === 'holdUntil'));
});

test('Check-out: khoá giờ trả thực tế / «ra trong ngày» / lý do rời sớm ghi cả vào options (lõi mở lại control theo options lúc dựng ô)', () => {
  const names = ['actualCheckOutTime', 'sameDayCheckout', 'earlyReason'];
  const run = (precheck, canShorten) => {
    const controls = {};
    const control = (name) => (controls[name] ??= { value: null, disabled: false, setValue(v) { this.value = v; }, enable() { this.disabled = false; }, disable() { this.disabled = true; } });
    const x = box('checkout', ['private fill('], {
      nonZeroBills: (list) => list ?? [], toStamp: () => '2026-12-05T12:00', timeOfStamp: () => '12:00', withDisabled: real.withDisabled,
    }, {
      bills: [], defaultActual: null, actualEdited: false, canShorten, form: { get: control },
      controlOptions: Object.fromEntries(names.map((n) => [n, { key: n, disabled: false }])),
    });
    x.fill({ bills: [], defaultCheckOutTime: '2026-12-05T12:00', canSameDayCheckout: true, actualTimeLocked: false, ...precheck });
    return { options: Object.fromEntries(names.map((n) => [n, x.controlOptions[n].disabled])), controls: Object.fromEntries(names.map((n) => [n, control(n).disabled])) };
  };
  const open = run({}, true);
  assert.deepEqual(open.options, { actualCheckOutTime: false, sameDayCheckout: false, earlyReason: false });
  assert.deepEqual(run({ actualTimeLocked: true }, true).options, { actualCheckOutTime: true, sameDayCheckout: false, earlyReason: false }, 'đã có tiền giờ / phụ phí ⇒ chỉ khoá giờ trả');
  assert.deepEqual(run({}, false).options, { actualCheckOutTime: false, sameDayCheckout: true, earlyReason: true }, 'thiếu quyền rút ngày trả ⇒ khoá công tắc và lý do');
  assert.deepEqual(run({ canSameDayCheckout: false }, true).options, { actualCheckOutTime: false, sameDayCheckout: true, earlyReason: false }, 'không có «ra trong ngày» ⇒ công tắc khoá');
  const locked = run({ actualTimeLocked: true }, false);
  assert.deepEqual(locked.controls, { actualCheckOutTime: true, sameDayCheckout: true, earlyReason: true }, 'control vẫn khoá như trước');
});

test('Hộp khách và Nhập khách — ngOnInit() dựng dải', () => {
  const guest = box('guest', ['ngOnInit(', 'private buildBand('], { ...deps(), ...rx, guestHitKey: () => null, defaultNationalityId: () => null },
    { ...GUEST_STATE('time'), initFormWithDto() {}, appCommon: { getAllControlOptions: () => ({}) }, form: fakeForm(), subscriptions: [] });
  guest.ngOnInit();
  assert.deepEqual(labels(guest.band), [L('dlg.fact.guest'), L('dlg.fact.room'), L('ctx.actualIn'), L('ctx.plannedOut')]);
  const imp = box('import', ['ngOnInit(', 'private buildBand('], { ...deps(), DUPLICATE_POLICY_KEYS: real.DUPLICATE_POLICY_KEYS },
    { initFormWithDto() {}, policyOptions: [], controlOptions: {}, data: { bookingReference: 'BK-1', roomCount: 2 } });
  imp.ngOnInit();
  assert.deepEqual(labels(imp.band), [L('bookingReference'), L('importGuests.roomsLabel')]);
});

test('Thêm / sửa phòng — ngOnInit() giữ chỗ dải bằng «—», load() dựng lại theo bản đọc', () => {
  const first = box('room', ['ngOnInit(', 'private buildBand('], { ...deps(), ...rx, ROOM_FIELDS: listConst('room', 'ROOM_FIELDS') },
    { initFormWithDto() {}, controlOptions: {}, quote$: quiet, subscriptions: [], form: fakeForm(), load() {}, mode: 'add', reservation: null, room: null, data: {} });
  first.ngOnInit();
  assert.deepEqual(first.band.map((c) => c.value), ['—', '—', '—']);
  const x = box('room', ['load(', 'private buildBand('], { ...deps(), takeReady, ReservationRoomFormComponent: { source: () => null } }, {
    ...loaded({ room: { id: 5 }, payload: [{ data: { partnerGroupName: 'Khách lẻ' } }, { data: {} }, { data: { ...ROOM, id: 5 } }, null] }),
    mode: 'edit', form: fakeForm(), fill() {}, loadPosted() {}, quote$: quiet,
  });
  x.load();
  assert.equal(x.loadState, 'ready');
  assert.deepEqual(labels(x.band), [L('dlg.fact.room'), L('rentalType'), L('ctx.actualIn'), L('sensitive.groupFilter')]);
  assert.equal(x.band[3].value, 'Khách lẻ');
});

test('Đổi nhạy cảm — ngOnInit() giữ chỗ dải, load() dựng lại theo bản đọc', () => {
  const first = box('sensitive', ['ngOnInit(', 'private buildBand('], { ...deps(), ...rx },
    { initFormWithDto() {}, controlOptions: {}, mode: 'partner', priceModes: [{}, {}], form: fakeForm(), preview$: quiet, subscriptions: [], load() {}, reservation: null, data: {} });
  first.ngOnInit();
  assert.deepEqual(first.band.map((c) => c.value), ['—', '—']);
  const x = box('sensitive', ['load(', 'private buildBand('], { ...deps(), takeReady, ReservationSensitiveFormComponent: { source: () => null } }, {
    ...loaded({ payload: [{ data: { partnerName: 'Công ty A', bookingReference: 'BK-1' } }, { data: {} }, null, null] }), mode: 'partner', applyOptions() {}, preview$: quiet,
  });
  x.load();
  assert.deepEqual([x.band[0].value, x.band[1].sub], ['Công ty A', 'BK-1']);
});

// ───────────────────────── Hồ sơ người đặt, màu cũ, ⓘ ước tính, badge Ngày HT, dữ liệu mở Nhập khách ─────────────────────────

test('Sửa đơn: hồ sơ đang gắn hiện tên; bỏ gắn chỉ khi sửa được; bấm hồ sơ gợi ý gọi useCustomer', () => {
  const orderer = section(html('edit'), 'orderer');
  assert.match(orderer, /@if \(form\.get\('ordererCustomerId'\)\?\.value\) \{\s*<span [^>]*data-slot="linked">\s*<span [^>]*\[attr\.title\]="'reservation\.create\.linkedCustomer' [^>]*>[\s\S]{0,200}?\{\{ linkedCustomerName \}\}/);
  assert.match(orderer, /@if \(!dto\?\.readOnly\) \{\s*<g-button [^>]*icon="link_off"[^>]*\(click\)="unlinkCustomer\(\)" \/>\s*\}/);
  assert.equal((html('edit').match(/unlinkCustomer\(\)/g) ?? []).length, 1);
  assert.match(orderer, /\[gPopover\]="hitsPanel"/);
  assert.match(orderer, /@for \(c of customerHits; track c\.id\) \{\s*<g-button [^>]*\(click\)="useCustomer\(c\); popover\.close\(\)">/);
  assert.match(html('guest'), /@for \(c of hits; track c\.id\) \{\s*<g-button [^>]*\(click\)="pickHit\(c\); popover\.close\(\)">/);
});

test('Sửa đơn: màu đoàn kiểu cũ vẫn được nói ra dưới dải màu', () => {
  assert.match(section(html('edit'), 'more'), /<g-color-swatches [^>]*\[hint\]="legacyColor \? \('reservation\.edit\.colorLegacy' \| translate: \{ value: legacyColor \}\) : ''"/);
  const make = (colorVisitors) => box('edit', ['get legacyColor('], { legacyColorText: real.legacyColorText }, { form: fakeForm({ colorVisitors }) });
  assert.equal(make('Đỏ').legacyColor, 'Đỏ');
  assert.equal(make('#ff0000').legacyColor, null);
});

test('Đổi nhạy cảm: ⓘ «ước tính» hiện đúng khi đã có số xem trước cho đích khác hiện tại', () => {
  const estimated = (mode, preview, target) => box('sensitive', ['get currentId(', 'get estimated('], { intOrNull: real.intOrNull },
    { mode, preview, form: fakeForm({ target }), reservation: { partnerId: 1, partnerGroupId: 1 }, room: { roomTypeId: 1 } }).estimated;
  assert.equal(estimated('roomType', {}, 3), true);
  assert.equal(estimated('roomType', {}, 1), false, 'đích trùng hiện tại');
  assert.equal(estimated('roomType', null, 3), false);
  assert.equal(estimated('roomType', { blockCode: 'X' }, 3), false);
  assert.equal(estimated('partner', { partnerOutsideGroup: true }, 3), false);
  assert.equal(estimated('priceGroup', { partnerOutsideGroup: true }, 3), true);
  assert.match(html('sensitive'), /@if \(estimated\) \{ <mat-icon [^>]*data-slot="estimate"/);
});

test('Badge «Ngày HT»: mỗi hộp lấy đúng ngày hệ thống và vẽ ra ở đầu hộp', () => {
  const day = '2026-12-01T00:00:00';
  const states = { edit: { context: { systemDate: day } }, room: { context: { systemDate: day } }, sensitive: { context: { systemDate: day } }, guest: { data: { systemDate: day } }, shorten: { data: { systemDate: day } }, import: { data: { systemDate: day }, result: null } };
  for (const [key, state] of Object.entries(states)) {
    assert.match(box(key, ['get systemDay('], { systemDayText: real.systemDayText }, state).systemDay ?? '', /01\/12\/2026/, key);
    assert.match(html(key), /@if \(systemDay; as d\) \{ <span class="g-badge" title-suffix [^>]*>\{\{ 'reservation\.sysDate' \| translate: \{ day: d \} \}\}<\/span> \}/, key);
  }
});

test('Mở Nhập khách từ hộp đơn: gửi người đặt (và cờ ẩn danh) cho dải đầu hộp', () => {
  const open = (reservation) => {
    let sent;
    const x = box('detail', ['private batchData(', 'openImport('], { ReservationImportGuestsFormComponent: class {} },
      { writeData: () => ({}), data: { id: 4 }, reservation, systemDate: 'SYS', importAllowed: true, counts: { booked: 2, checkin: 1 }, openWrite: (_c, data) => { sent = data; } });
    x.openImport();
    return sent;
  };
  const sent = open({ bookingReference: 'BK-1', ordererFullName: 'Người đặt', ordererAnonymized: false });
  assert.deepEqual([sent.bookingReference, sent.ordererFullName, sent.ordererAnonymized, sent.roomCount, sent.systemDate], ['BK-1', 'Người đặt', false, 3, 'SYS']);
  assert.equal(open({ ordererAnonymized: true }).ordererAnonymized, true);
});
