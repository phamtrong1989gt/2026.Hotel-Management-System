// =============================================================================
// reservation-dot2.test.mjs — canh việc GHÉP bản mẫu đợt 2 (9 màn vận hành phòng, dev chốt 2026-12-09 «chốt theo mặc định, ghép thực tế đi»; `_contracts/modules/Reservation/ui-design.md` «v3-Đ2»).
//   (1) HÀM THUẦN `reservation.band.util.ts`: ô của dải ngữ cảnh khi thiếu dữ liệu, lưu trú một dòng, màu nút chạy lô, mã lỗi của dòng xem trước, pill trạng thái lô.
//   (2) MẪU / MÃ: màu nút theo việc (hoàn tác · huỷ · không đến, đơn và lô); mã lỗi kỹ thuật không còn in thẳng; dải ngữ cảnh ở slot đầu hộp; những thứ «không được mất khi áp» (Đ2.3).
//   (3) DẢI CỦA TỪNG HỘP: chạy NGUYÊN VĂN `buildBand` / `buildLines` / `loadPrecheck` / `blockKey` của component thật với `this` giả (cắt một ô, giữ số cũ khi đọc hỏng, mở khoá nút ⇒ đỏ).
//   Giới hạn nói thẳng: KHÔNG dựng component Angular. Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/reservation-dot2.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import typescript from 'typescript';
import { loadTs, APP } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const html = (folder, name) => code(raw(folder, `${name}.component.html`));
const ts = (folder, name) => code(raw(folder, `${name}.component.ts`));
const t = (k, p) => (p ? `${k}:${JSON.stringify(p)}` : k);
const f = { day: (v) => `D(${v})`, stamp: (v) => `S(${v})`, time: (v) => `T(${v})` };

/** Chín nơi ghép: thư mục · tên component. */
const BOXES = {
  assign: 'reservation-assign-form', 'check-in': 'reservation-check-in-form', 'check-out': 'reservation-check-out-form', move: 'reservation-move-form',
  cancel: 'reservation-cancel-form', undo: 'reservation-undo-form', 'auto-assign': 'reservation-auto-assign-form', batch: 'reservation-batch-form',
};

let b;
let m;
const cleanups = [];

before(async () => {
  const band = await loadTs(join(DIR, 'reservation.band.util.ts'));
  b = band.mod;
  const model = await loadTs(join(DIR, 'reservation.batch.model.ts'));
  m = model.mod;
  cleanups.push(band.cleanup, model.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

test('Dải ngữ cảnh khi THIẾU dữ liệu: ô vẫn đứng đúng chỗ với «—», dòng phụ không có gì thì không vẽ', () => {
  assert.deepEqual(b.bandCell('nhãn', null), { label: 'nhãn', value: '—' });
  assert.equal(b.bandCell('nhãn', '   ').value, '—');
  assert.equal(b.bandSub([null, '', '  ', undefined]), undefined);
  assert.equal(b.bandSub(['BK-1', null, 'A']), 'BK-1 · A');

  const room = b.roomBandCell({}, [null], t);
  assert.equal(room.value, 'reservation.dlg.unassigned', 'chưa xếp, không rõ loại ⇒ chỉ «Chưa xếp»');
  assert.equal(room.sub, undefined);

  const none = b.stayBandCell({ checkInTime: null, checkOutTime: undefined, nights: 3 }, f, t);
  assert.equal(none.value, '—');
  assert.equal(none.sub, undefined, 'không ngày nào ⇒ không ghi «— → —» hay số đêm');

  const half = b.stayBandCell({ checkInTime: 'A', checkOutTime: null, nights: 0 }, f, t);
  assert.equal(half.value, 'D(A) → —');
  assert.equal(half.sub, 'T(A) → —', 'số đêm 0 ⇒ không ghi');
  assert.ok(!JSON.stringify([room, none, half]).includes('undefined → '), 'không lọt chữ «undefined»');
});

test('Lưu trú: thuê ngày ghi ngày (+ đêm), thuê giờ ghi đủ mốc; bảng một dòng chỉ ghi giờ khi khác giờ chuẩn', () => {
  const day = { checkInTime: '2026-12-09T14:00', checkOutTime: '2026-12-11T12:00', nights: 2, rentalType: 0 };
  const hour = { ...day, nights: 0, rentalType: 1 };
  const std = { timeIn: '14:00', timeOut: '12:00' };

  const h = b.stayBandCell(hour, f, t);
  assert.equal(h.value, 'S(2026-12-09T14:00)');
  assert.equal(h.sub, '→ S(2026-12-11T12:00)');

  assert.equal(b.stayShortText(day, f, t), 'D(2026-12-09T14:00) → D(2026-12-11T12:00) · reservation.dlg.nights:{"n":2}');
  assert.equal(b.stayShortText(day, f, t, std).includes('14:00 →'), false, 'đúng giờ chuẩn ⇒ chỉ ngày');
  assert.equal(b.stayShortText({ ...day, checkInTime: '2026-12-09T09:30' }, f, t, std), 'D(2026-12-09T09:30) 09:30 → D(2026-12-11T12:00) · reservation.dlg.nights:{"n":2}', 'giờ vừa chọn khác chuẩn phải thấy');
  assert.equal(b.stayShortText(hour, f, t, std), 'S(2026-12-09T14:00) → S(2026-12-11T12:00)');
  assert.equal(b.stayShortText({}, f, t), '— → —');
});

test('Màu nút theo VIỆC: hoàn tác đỏ (Đ2-1) · Huỷ đỏ · Không đến accent — một phòng và lô', () => {
  assert.equal(b.batchRunColor(m.BATCH_OP.Cancel), 'danger');
  assert.equal(b.batchRunColor(m.BATCH_OP.NoShow), 'accent');
  for (const op of ['CheckIn', 'CheckOut', 'AddRooms', 'ChangeCheckOutDate']) assert.equal(b.batchRunColor(m.BATCH_OP[op]), 'primary', op);

  assert.match(ts('batch', BOXES.batch), /get runColor\(\): [^{]*\{ return batchRunColor\(this\.op\); \}/);
  assert.match(html('batch', BOXES.batch), /\(click\)="run\(\)" \[color\]="runColor">/);
  assert.match(html('cancel', BOXES.cancel), /<g-button shape="pill" raised \[color\]="mode === 'cancel' \? 'danger' : 'accent'" [^>]*\(click\)="confirm\(\)">/);
  assert.match(html('undo', BOXES.undo), /icon="undo" [^>]*\(click\)="confirm\(\)" color="danger">/);
  for (const name of ['assign', 'check-in', 'check-out', 'move']) assert.ok(!/color="danger"/.test(html(name, BOXES[name])), `${name}: việc thường không tô đỏ`);
});

test('Dòng xem trước lô: không in mã kỹ thuật, nhưng dòng chỉ có mã thì không để trống', () => {
  const { Valid, Warning, Block, Skip } = m.BATCH_LEVEL;
  assert.equal(b.previewFallbackCode({ level: Block, code: 'SO_DU_BILL', message: 'Còn số dư', warnings: [] }), null, 'có câu ⇒ ẩn mã');
  assert.equal(b.previewFallbackCode({ level: Warning, code: 'X', message: null, warnings: ['Phòng chưa sạch'] }), null, 'có cảnh báo ⇒ ẩn mã');
  assert.equal(b.previewFallbackCode({ level: Block, code: 'SO_DU_BILL', message: '', warnings: [] }), 'SO_DU_BILL', 'chỉ có mã ⇒ hiện mã');
  assert.equal(b.previewFallbackCode({ level: Skip, code: 'HOLD', message: '   ', warnings: null }), 'HOLD');
  assert.equal(b.previewFallbackCode({ level: Valid, code: 'OK', message: null, warnings: [] }), null, 'dòng hợp lệ không cần giải thích');
  assert.equal(b.previewFallbackCode({ level: Block, code: null, message: null, warnings: [] }), null);

  const page = html('batch', BOXES.batch);
  assert.ok(!/row\.code/.test(page), 'mẫu không in thẳng row.code');
  assert.match(page, /@if \(fallbackCode\(row\); as code\)/);
  assert.match(page, /<span>\{\{ row\.message \?\? '' \}\}<\/span>/, 'giữ câu thông báo');
  assert.match(page, /@for \(w of row\.warnings; track w\)/, 'giữ cảnh báo của dòng');
});

test('Pill trạng thái lô ở tab Lịch sử (Đ2-2): hoàn tất xanh, có lỗi / dừng do đổi ngày vàng, không có trạng thái thì không vẽ', () => {
  assert.deepEqual(b.batchStatusPill(m.BATCH_STATUS.Completed), { key: 'completed', tone: 'success', icon: 'check_circle' });
  assert.equal(b.batchStatusPill(m.BATCH_STATUS.CompletedWithErrors).tone, 'warn');
  assert.equal(b.batchStatusPill(m.BATCH_STATUS.StoppedByDayError).tone, 'warn');
  assert.equal(b.batchStatusPill(m.BATCH_STATUS.Running).tone, 'neutral');
  assert.equal(b.batchStatusPill(null), null);
  assert.equal(b.batchStatusPill(undefined), null);
  assert.equal(b.batchStatusPill(99), null);
  assert.match(ts('detail', 'reservation-history-tab'), /return item\.kind === 'BATCH' \? batchStatusPill\(item\.batchStatus\) : null;/);
  assert.match(html('detail', 'reservation-history-tab'), /@if \(batchBadge\(item\); as pill\)/);
});

test('Đầu hộp: dải ngữ cảnh ở slot summary-band, «Ngày HT» thành badge (Hoàn tác: một ô trong dải); không còn bảng ngữ cảnh trong thân', () => {
  for (const [folder, name] of Object.entries(BOXES)) {
    const page = html(folder, name);
    assert.ok(!/<ct-info\b/.test(page), `${folder}: không còn ct-info`);
    assert.match(page, folder === 'batch' ? /<div class="g-card g-card--band" summary-band>/ : /<app-reservation-context-band summary-band \[cells\]="band"/, `${folder}: dải ở đầu hộp`);
    if (folder === 'undo') {
      assert.match(page, /\[perRow\]="2"/, 'hộp md: bốn ô hai hàng');
      assert.match(ts(folder, name), /bandCell\(t\('reservation\.dlg\.fact\.systemDate'\), systemDayText\(/);
    } else {
      assert.match(page, /@if \(systemDay; as d\) \{ <span class="g-badge"/, `${folder}: badge Ngày HT`);
    }
  }
  // đợt 3 (#124): hộp Sửa / Khách cũng chuyển sang ô ⇒ dải chỉ còn MỘT dạng
  const band = raw('context-band', 'reservation-context-band.component.ts');
  assert.match(band, /@for \(row of rows; track \$index; let first = \$first\) \{/);
  assert.ok(!/@Input\(\) items\b|ContextBandItem/.test(band), 'dạng mục chữ cũ đã bỏ');
});

test('Tiêu đề hộp lô không ghi «0 phòng»: mở lại lô cũ lấy số từ bảng kết quả, chưa biết số thì bỏ số', () => {
  const src = ts('batch', BOXES.batch);
  assert.match(src, /const count = this\.data\.batchId \? this\.result\?\.items\.length \?\? 0 : typed;/);
  assert.match(src, /if \(!count\) return `\$\{this\.opName\} — \$\{this\.translate\.instant\('reservation\.dlg\.ofBooking', \{ ref \}\)\}`;/);
});

test('Không mất khi áp (Đ2.3): chặn / cảnh báo / lối ra / khoá của các hộp còn nguyên', () => {
  const checkIn = html('check-in', BOXES['check-in']);
  assert.match(checkIn, /\{\{ precheck\.blockMessage \}\}/);
  assert.match(checkIn, /\(click\)="openGuests\(\)"/);
  assert.match(checkIn, /@for \(w of precheck\.warnings; track w\)/);
  assert.match(checkIn, /\(ngModelChange\)="toggleConsent\(row\.customerId, \$event\)"/);
  assert.match(checkIn, /@if \(vipText\)/);

  const checkOut = html('check-out', BOXES['check-out']);
  assert.match(checkOut, /@for \(b of precheck\.blocks; track b\)/);
  // R-06-07-48: dòng «về muộn chưa có phụ phí» nhường cho khối phụ phí; mọi cảnh báo khác vẫn liệt kê
  assert.match(checkOut, /@for \(w of attention; track w\)/);
  assert.match(readFileSync(join(DIR, 'check-out', 'reservation-check-out-form.component.ts'), 'utf8'), /this\.attention = \(this\.precheck\?\.warnings \?\? \[\]\)\.filter\(\(w\) => w !== covered\)/);
  assert.match(checkOut, /\(click\)="openFolio\(\)"/);
  assert.match(checkOut, /row\.hasDeposit/);
  assert.match(checkOut, /err\.shortenNotAllowed/);

  const cancel = html('cancel', BOXES.cancel);
  assert.match(cancel, /@for \(b of precheck\.blocks; track b\)/, 'GATE-04 còn hiện');
  for (const key of ['noFeeBinding', 'holdNoFee', 'noBills']) assert.ok(cancel.includes(`reservation.cancelRoom.${key}`), key);
  assert.match(cancel, /\[close\]="tryClose\.bind\(this\)"/, 'đóng sau khi ghi phí vẫn nhắc');

  const batch = html('batch', BOXES.batch);
  assert.match(batch, /<app-reservation-batch-result \[result\]="result"/);
  assert.match(batch, /reservation\.batch\.ackNew/);
  assert.match(batch, /\(click\)="resume\(\)"/);
  assert.match(batch, /\(click\)="retry\(\)"/);

  const auto = html('auto-assign', BOXES['auto-assign']);
  assert.match(auto, /\[disabled\]="hotelChanged \|\| applyBlocked"/);
  assert.match(auto, /\(click\)="assignManually\(row\)"/);
});

test('i18n vi / en: khoá mới có đủ, khoá hết người dùng đã bỏ', () => {
  const get = (o, k) => k.split('.').reduce((a, p) => (a && typeof a === 'object' ? a[p] : undefined), o);
  for (const lang of ['vi', 'en']) {
    const j = JSON.parse(raw('i18n', `${lang}.json`)).reservation;
    for (const k of ['checkIn.consequenceShort', 'cancelRoom.noBills', 'assign.titleShort', 'assign.titleReassignShort']) assert.ok(get(j, k), `${lang}: ${k}`);
    for (const k of ['assign.title', 'assign.titleReassign', 'assign.titleRoom', 'checkIn.consequence', 'cancelRoom.mustZero', 'undo.actualIn', 'batch.stripSelected', 'dlg.fact.booking', 'dlg.fact.state']) {
      assert.equal(get(j, k), undefined, `${lang}: ${k} mồ côi`);
    }
  }
});

// ───────────────────────── Dải của TỪNG hộp: chạy nguyên văn thành viên của component thật ─────────────────────────

/** Nguyên văn một thành viên của lớp component (phương thức / getter): từ dòng khai báo (thụt 2) tới ngoặc nhọn đóng tương ứng. */
function member(source, head) {
  const at = source.indexOf(`\n  ${head}`);
  assert.ok(at >= 0, `không thấy thành viên «${head}»`);
  let depth = 0;
  for (let i = source.indexOf('{', at); i < source.length; i++) {
    if (source[i] === '{') depth++;
    else if (source[i] === '}' && --depth === 0) return source.slice(at, i + 1);
  }
  throw new Error(`không khớp ngoặc của «${head}»`);
}

/** Lớp CHỈ gồm các thành viên đã nêu của component THẬT, chạy với `this` giả và hàm thật của module (không Angular). */
function box(folder, heads, deps, state) {
  const source = ts(folder, BOXES[folder]);
  const js = typescript.transpileModule(`class Box {\n${heads.map((h) => member(source, h)).join('\n')}\n}`, { compilerOptions: { target: typescript.ScriptTarget.ES2022 } }).outputText;
  const Box = new Function(...Object.keys(deps), `${js}\nreturn Box;`)(...Object.values(deps));
  return Object.assign(new Box(), { translate: { instant: t }, band: [], ...state });
}

const labels = (cells) => cells.map((c) => c.label);
const L = (key) => `reservation.${key}`;
let real;

let billsToneFn;
/** `billsTone` THẬT của tệp dùng chung (A-237). */
async function loadBillsTone() {
  if (!billsToneFn) {
    const loaded = await loadTs(join(DIR, '..', '..', 'shared', 'balance-tone.util.ts'));
    cleanups.push(loaded.cleanup);
    billsToneFn = loaded.mod.billsTone;
  }
  return billsToneFn;
}

/** Hàm thật của module + formatter giả (nhìn ra được giá trị nào đã truyền vào ô nào). */
async function deps() {
  if (!real) {
    const files = ['reservation.dialog.util.ts', 'reservation.edit.util.ts', 'reservation.undo.util.ts', 'reservation.detail.util.ts', 'reservation.model.ts'];
    const loaded = await Promise.all(files.map((name) => loadTs(join(DIR, name))));
    loaded.forEach((x) => cleanups.push(x.cleanup));
    const [dialog, edit, undo, detail, model] = loaded.map((x) => x.mod);
    real = { ...dialog, ...edit, ...undo, ...detail, RESERVATION_STATUS: model.RESERVATION_STATUS };
  }
  const pick = (...names) => Object.fromEntries(names.map((n) => { assert.ok(real[n] !== undefined, `thiếu hàm ${n}`); return [n, real[n]]; }));
  return {
    ...pick('billTotal', 'depositTotal', 'undoDeadline', 'noShowBlocked', 'blockingBills', 'dayOf', 'cancelHoldBlocked', 'undoKindOf', 'undoBlockKey', 'systemDayText', 'RESERVATION_STATUS'),
    bandCell: b.bandCell, roomBandCell: b.roomBandCell, stayBandCell: b.stayBandCell, stayShortText: b.stayShortText,
    BAND_FORMAT: f, billsTone: (await loadBillsTone()), owedText: (v) => `M(${v})`, formatMoneyVi: (v) => `T(${v})`, formatDateTime: () => 'HM',
  };
}

const ROOM = { roomCode: '103', roomTypeName: 'Deluxe', checkInTime: 'IN', checkOutTime: 'OUT', nights: 3, rentalType: 0, representativeGuestName: 'Khách A' };

test('Dải Check-in / Xếp phòng: hai ô; ô Phòng kèm mã đơn + khách (không có khách đại diện thì người đặt)', async () => {
  const d = await deps();
  for (const folder of ['check-in', 'assign']) {
    const make = (room) => box(folder, ['private buildBand('], d, { data: { room, bookingReference: 'BK-1', ordererFullName: 'Người đặt' }, typeName: 'Suite' });
    const one = make(ROOM);
    one.buildBand();
    assert.deepEqual(labels(one.band), [L('dlg.fact.room'), L('dlg.fact.stay')], folder);
    assert.equal(one.band[0].sub, 'BK-1 · Khách A', folder);
    const two = make({ ...ROOM, representativeGuestName: null });
    two.buildBand();
    assert.equal(two.band[0].sub, 'BK-1 · Người đặt', folder);
  }
});

test('Dải Đổi phòng: Phòng (mã đơn) · Lưu trú · Khách; nhận ngày hệ thống từ hộp đơn cho badge', async () => {
  const d = await deps();
  const make = (room) => box('move', ['private buildBand(', 'get systemDay('], d, { data: { room, bookingReference: 'BK-1', systemDate: '2026-12-01T00:00:00' } });
  const one = make(ROOM);
  one.buildBand();
  assert.deepEqual(labels(one.band), [L('dlg.fact.room'), L('dlg.fact.stay'), L('dlg.fact.guest')]);
  assert.equal(one.band[0].sub, 'BK-1');
  assert.equal(one.band[2].value, 'Khách A');
  assert.match(one.systemDay, /01\/12\/2026/);
  const two = make({ ...ROOM, representativeGuestName: null });
  two.buildBand();
  assert.equal(two.band.length, 2, 'không có khách đại diện ⇒ không vẽ ô trống');
  assert.match(ts('move', BOXES.move), /ngOnInit\(\): void \{[\s\S]*?this\.buildBand\(\);/);
  assert.match(ts('detail', 'reservation-detail'), /openWrite\(ReservationMoveFormComponent, \{[^}]*systemDate: this\.systemDate/);
});

test('Dải Check-out: bốn ô, «Còn nợ» là tổng bill kèm số bill', async () => {
  const d = await deps();
  const p = { bookingReference: 'BK-1', checkOutTime: 'OUT2', checkOutTimeStandard: '12:00', rentalType: 0 };
  const one = box('check-out', ['private buildBand(', 'private owed(', 'get total('], d, { data: { room: { ...ROOM, actualCheckInTime: 'AIN' } }, bills: [{ balance: 300 }, { balance: -100 }] });
  one.buildBand(p);
  assert.deepEqual(labels(one.band), [L('dlg.fact.room'), L('checkOut.checkedInAt'), L('checkOut.departure'), L('checkOut.remaining')]);
  assert.match(one.band[0].sub, /^BK-1 · /);
  assert.equal(one.band[1].value, 'S(AIN)');
  assert.equal(one.band[2].value, 'S(OUT2)');
  assert.equal(one.band[3].value, 'M(200)');
  assert.equal(one.band[3].tone, 'error');
  assert.equal(one.band[3].sub, t(L('checkOut.billCount'), { n: 2 }));
  one.buildBand(null);
  assert.equal(one.band[3].value, '—');
  assert.equal(one.band[3].sub, undefined);
});

test('Dải Huỷ / Không đến: «Đã cọc» + «Còn nợ» của RIÊNG Folio phòng (không cộng quỹ chung) + nhãn Tạm giữ', async () => {
  const d = await deps();
  const own = { folioReservationRoomId: 7, balance: 150, hasDeposit: false };
  const shared = { folioReservationRoomId: null, balance: -2000, hasDeposit: true };
  const p = { reservationRoomId: 7, roomCode: '103', bookingReference: 'BK-1', blockCode: null, bills: [own, shared] };
  const one = box('cancel', ['private buildBand(', 'private owed(', 'get billsBlocking(', 'get deposit(', 'money('], d, { data: { room: ROOM, ordererFullName: 'Người đặt' }, precheck: p, bills: p.bills });
  one.buildBand(p);
  assert.deepEqual(labels(one.band), [L('dlg.fact.room'), L('dlg.fact.stay'), L('cancelRoom.deposit'), L('room.folio')]);
  assert.equal(one.band[0].sub, 'BK-1 · Người đặt');
  assert.equal(one.band[2].value, 'T(2000)');
  assert.equal(one.band[3].value, 'M(150)');
  assert.equal(one.band[3].tone, 'error');

  const free = { ...p, bills: [shared] };
  Object.assign(one, { precheck: free, bills: free.bills });
  one.buildBand(free);
  assert.equal(one.band[3].value, 'M(0)', 'cọc ở quỹ chung không tính vào Folio phòng');
  assert.equal(one.band[3].tone, 'success');
  assert.equal(one.band[2].value, 'T(2000)', '«Đã cọc» giữ nguyên');
  assert.match(html('cancel', BOXES.cancel), /@if \(precheck\?\.isHold\) \{ <span class="g-badge g-badge--warn">\{\{ 'reservation\.hold' \| translate \}\}<\/span> \}/);
});

test('Dải Hoàn tác: bốn ô, ô mốc theo loại (giờ vào · giờ rời · lưu trú) và Ngày HT', async () => {
  const d = await deps();
  const status = d.RESERVATION_STATUS;
  const cases = [
    ['UndoCheckIn', status.Checkin, L('checkOut.checkedInAt'), 'S(AIN)'],
    ['UndoCheckOut', status.Checkout, L('undo.actualOut'), 'S(AOUT)'],
    ['UndoCancel', status.Cancel, L('dlg.fact.stay'), 'D(IN) → D(OUT)'],
  ];
  for (const [kind, state, label, value] of cases) {
    const p = { kind, status: state, actualCheckInTime: 'AIN', actualCheckOutTime: 'AOUT', systemDate: '2026-12-01T00:00:00', bookingReference: 'BK-1' };
    const one = box('undo', ['private buildBand(', 'get kind(', 'private get wasNoShow('], d, { data: { room: { ...ROOM, status: state } }, precheck: p });
    one.buildBand(p);
    assert.deepEqual(labels(one.band), [L('dlg.fact.room'), L('undo.stateLabel'), label, L('dlg.fact.systemDate')], kind);
    assert.equal(one.band[2].value, value, kind);
    assert.match(one.band[3].value, /01\/12\/2026/, kind);
    one.buildBand(null);
    assert.equal(one.band[3].value, '—', kind);
  }
});

test('Dải Gợi ý xếp phòng: ba số tổng; phòng-đơn chưa nạp ở lưới vẫn theo hình thức thuê của ĐƠN (thuê giờ hiện giờ)', async () => {
  const d = await deps();
  const row = { reservationRoomId: 5, roomTypeId: 2, checkInTime: 'A', checkOutTime: 'B', roomId: 9, roomCode: '201', isConnected: false };
  const make = (rentalType) => box('auto-assign', ['private buildLines('], d, { data: { rooms: [], rentalType }, suggestion: { rows: [row], missingReservationRoomIds: [] } });
  const hourly = make(1);
  hourly.buildLines();
  assert.equal(hourly.lines[0].stay, 'S(A) → S(B)');
  assert.deepEqual(labels(hourly.band), [L('autoAssign.sumUnassigned'), L('autoAssign.sumSuggested'), L('autoAssign.sumMissing')]);
  const daily = make(0);
  daily.buildLines();
  assert.equal(daily.lines[0].stay, 'D(A) → D(B)');
  assert.match(ts('detail', 'reservation-detail'), /openWrite\(ReservationAutoAssignFormComponent, \{[^\n]*rentalType: this\.reservation\?\.rentalType \?\? 0/);
});

test('Đọc HỎNG (Check-out / Huỷ / Hoàn tác): dải về «—», nút chính KHOÁ dù còn bản đọc cũ', async () => {
  const d = await deps();
  const day = '2026-12-01T00:00:00';
  const view = { hotelChanged: false, loading: false, failed: false, roleContext: { currentDepartment: 1 }, cdr: { markForCheck: () => undefined }, readStopped: () => false, hasRole: () => true };
  const boxes = [
    {
      folder: 'check-out', component: 'ReservationCheckOutFormComponent', heads: ['loadPrecheck(', 'private buildBand(', 'private owed(', 'get total(', 'get blockKey(', 'get locked('],
      state: { data: { room: ROOM, roleKey: {} }, bills: [{ balance: 300 }], needsEarly: false }, precheck: { systemDate: day, blocks: [], bookingReference: 'BK-1' }, cell: 3,
    },
    {
      folder: 'cancel', component: 'ReservationCancelFormComponent', heads: ['loadPrecheck(', 'private buildBand(', 'private owed(', 'get billsBlocking(', 'get deposit(', 'money(', 'get blockKey(', 'get locked('],
      state: { data: { room: ROOM, roleKey: {} }, bills: [], mode: 'cancel' }, precheck: { systemDate: day, blocks: [], bills: [], reservationRoomId: 7, isHold: false }, cell: 3,
    },
    {
      folder: 'undo', component: 'ReservationUndoFormComponent', heads: ['loadPrecheck(', 'private buildBand(', 'get kind(', 'private get wasNoShow(', 'get blockKey(', 'get locked('],
      state: { data: { room: { ...ROOM, status: d.RESERVATION_STATUS.Cancel } } }, precheck: { systemDate: day, available: true, kind: 'UndoCancel' }, cell: 3,
    },
  ];
  for (const c of boxes) {
    // hai đường hỏng: lỗi mạng (còn bản đọc cũ) và máy chủ trả lời không thành công
    for (const [way, answer] of [['lỗi mạng', (h) => h.error()], ['máy chủ từ chối', (h) => h.next({})]]) {
      const name = `${c.folder} · ${way}`;
      const one = box(c.folder, c.heads, { ...d, receiveMarks: () => null, takeReady: () => ({ subscribe: answer }), [c.component]: { source: () => null } },
        { ...view, ...c.state, precheck: c.precheck, responseAdapter: { mutation: () => ({ ok: false, message: 'x' }), payload: () => null } });
      one.buildBand(c.precheck);
      assert.notEqual(one.band[c.cell].value, '—', `${name}: trước khi hỏng ô có số`);
      assert.equal(one.locked, false, `${name}: trước khi hỏng bấm được`);
      one.loadPrecheck();
      assert.equal(one.band[c.cell].value, '—', `${name}: không giữ số cũ`);
      assert.equal(one.locked, true, `${name}: nút chính khoá`);
    }
    assert.match(html(c.folder, BOXES[c.folder]), /\[disabled\]="hotelChanged \|\| busy \|\| loading \|\| locked"[^>]*\(click\)="confirm\(\)"/, `${c.folder}: nút chính theo locked`);
  }
});

test('Đọc HỎNG (Check-in): nút chính KHOÁ dù còn kiểm trước cũ; Thử lại không đè giờ đã nhập', async () => {
  const d = await deps();
  let answer;
  const time = { pristine: false, value: '09:15', setValue(v) { this.value = v; } };
  const one = box('check-in', ['loadPrecheck(', 'get locked('], { ...d, takeReady: () => ({ subscribe: (h) => answer(h) }), ReservationCheckInFormComponent: { source: () => null }, mustStop: () => false, timeOfStamp: () => '14:00', receiveMarks: () => null },
    { hotelChanged: false, loading: false, failed: false, precheck: { canCheckIn: true }, roleContext: { currentDepartment: 1 }, cdr: { markForCheck: () => undefined }, form: { get: () => time },
      responseAdapter: { mutation: () => ({ ok: true }), payload: () => ({ canCheckIn: true, defaultActualCheckInTime: 'X' }) } });
  assert.equal(one.locked, false);
  answer = (h) => h.error();
  one.loadPrecheck();
  assert.equal(one.locked, true, 'đọc hỏng ⇒ khoá');
  answer = (h) => h.next({});
  one.loadPrecheck();
  assert.equal(one.locked, false, 'Thử lại được ⇒ mở');
  assert.equal(time.value, '09:15', 'giờ người dùng đã sửa còn nguyên');
  assert.match(html('check-in', BOXES['check-in']), /\[disabled\]="hotelChanged \|\| busy \|\| locked" \(click\)="confirm\(\)"/);
  assert.match(ts('check-in', BOXES['check-in']), /if \(this\.hotelChanged \|\| this\.locked \|\| !p\?\.canCheckIn/);
});

test('Đọc HỎNG (Đổi phòng): nút chính KHOÁ dù còn danh sách cũ; đọc hỏng không đè phòng đã chọn', async () => {
  const d = await deps();
  const room = { roomId: 9, code: '201', roomTypeName: 'Deluxe' };
  let answer;
  let ok = true;
  let list = [room];
  const value = { roomId: 9 };
  const one = box('move', ['loadRooms(', 'get selected(', 'get blockKey(', 'get locked('],
    { ...d, takeReady: () => ({ subscribe: (h) => answer(h) }), ReservationMoveFormComponent: { source: () => null }, roomOptionName: (r) => r.code, intOrNull: (v) => (typeof v === 'number' ? v : null) },
    { hotelChanged: false, loading: false, failed: false, rooms: [room], currentRoomId: 3, roleContext: { currentDepartment: 1 }, cdr: { markForCheck: () => undefined }, readStopped: () => false,
      form: { get: () => ({ value: value.roomId }), patchValue: (v) => Object.assign(value, v) }, data: {},
      responseAdapter: { mutation: () => ({ ok, message: 'x' }), payload: () => ({ rooms: list, currentRoomId: 3 }) } });
  assert.equal(one.locked, false);

  answer = (h) => h.error();
  one.loadRooms();
  assert.equal(one.locked, true, 'lỗi mạng ⇒ khoá');
  assert.equal(value.roomId, 9);

  answer = (h) => h.next({});
  ok = false;
  one.loadRooms();
  assert.equal(one.locked, true, 'máy chủ không trả thành công ⇒ khoá');
  assert.equal(value.roomId, 9, 'không đè phòng đã chọn');

  ok = true;
  one.loadRooms();
  assert.equal(one.locked, false);
  assert.equal(value.roomId, 9, 'Thử lại: phòng còn trong danh sách thì giữ');

  list = [];
  one.loadRooms();
  assert.equal(value.roomId, null, 'đọc được mà phòng đã chọn không còn thì bỏ chọn');
});

test('Chú giải nhãn «Ngày HT»: hộp vận hành dùng câu riêng của hộp, hộp Chi tiết giữ câu về lưới', () => {
  for (const [folder, name] of Object.entries(BOXES)) {
    if (folder === 'undo') continue;
    const page = html(folder, name);
    assert.match(page, /\[matTooltip\]="'reservation\.dlg\.sysDateTip' \| translate"/, folder);
  }
  assert.match(html('detail', 'reservation-detail'), /'reservation\.sysDateTip' \| translate/);
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(raw('i18n', `${lang}.json`)).reservation.dlg.sysDateTip, lang);
});
