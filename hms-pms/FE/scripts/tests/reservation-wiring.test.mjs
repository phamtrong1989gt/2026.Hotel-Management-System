// =============================================================================
// reservation-wiring.test.mjs — canh NỐI DÂY của module Đặt phòng (#28 đợt 1): service ⇔ ReservationController, tham số lọc ⇔ ReservationSearchPagedCommand (lessons #23), thân lệnh ⇔ Command BE (lessons #13),
//   lệnh ghi đi qua sendWithIntent (lessons #22), dừng sau await bằng mustStop (lessons #25), route `reservation`, quyền, i18n vi / en cùng khoá, KHÔNG nút / lối vào của đợt 2–4, không SCSS riêng.
//   Giới hạn nói thẳng: đọc chuỗi mã nguồn, KHÔNG dựng component / gọi BE. Đột biến thử trên BẢN SAO: `RESERVATION_WIRING_DIR`, `RESERVATION_WIRING_ROUTES`.
//   Chạy: `node --test scripts/tests/reservation-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, statSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_WIRING_DIR || join(APP, 'features', 'main', 'reservation');
const ROUTES_FILE = process.env.RESERVATION_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const walk = (dir) => readdirSync(dir).flatMap((n) => (statSync(join(dir, n)).isDirectory() ? walk(join(dir, n)) : [join(dir, n)]));
const lower = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const props = (cs) => [...cs.matchAll(/public [\w<>?\[\], ]+ (\w+) \{ get; set; \}/g)].map((m) => lower(m[1]));
const files = () => walk(DIR).filter((f) => /\.(ts|html)$/.test(f));
const service = () => raw(DIR, 'reservation.service.ts');
const controller = () => raw(BE, 'Controllers', 'ReservationController.cs');
/** Lệnh ghi ĐỢT 2 (A-113) — mỗi lệnh qua applyMutationPipe. */
const DOT2_POSTS = ['Edit', 'ConfirmHold', 'AddRoom', 'EditRoom', 'ChangePartner', 'ChangeRoomType', 'ChangeRoom', 'CheckOut', 'Cancel', 'NoShow', 'ChargeCancelFee'];
/** Hộp ghi đợt 2 (đều kế thừa ReservationWriteBase). */
const DOT2_DIALOGS = ['edit/reservation-edit-form.component.ts', 'room/reservation-room-form.component.ts', 'sensitive/reservation-sensitive-form.component.ts', 'move/reservation-move-form.component.ts', 'check-out/reservation-check-out-form.component.ts', 'cancel/reservation-cancel-form.component.ts'];
const ifaceFields = (text, iface) => [...text.match(new RegExp(`interface ${iface} \\{([^}]*)\\}`))[1].matchAll(/(\w+)\??:/g)].map((m) => m[1]).sort();
/** Thân phương thức `onContextChanged(change: ContextChange)` của một tệp (đếm ngoặc); null khi không có hoặc chữ ký cũ không tham số. */
const contextBody = (ts) => {
  const at = ts.search(/protected override onContextChanged\(change: ContextChange\): void \{/);
  if (at < 0) return null;
  const open = ts.indexOf('{', at);
  let depth = 0;
  for (let i = open; i < ts.length; i++) {
    if (ts[i] === '{') depth++;
    else if (ts[i] === '}' && --depth === 0) return ts.slice(open + 1, i);
  }
  return null;
};
/** Hộp có hành vi đổi ngữ cảnh RIÊNG (không kế thừa ReservationWriteBase). */
const OWN_CONTEXT_DIALOGS = ['create/reservation-create-form.component.ts', 'assign/reservation-assign-form.component.ts', 'check-in/reservation-check-in-form.component.ts', 'guest/reservation-guest-form.component.ts', 'detail/reservation-detail.component.ts', 'reservation.write-base.ts'];
/** Nút gửi lệnh GHI trong mẫu (khoá theo hotelChanged). */
const WRITE_CLICK = /<g-button\b[^>]*\(click\)="(save|confirm|confirmHold|postFee|run|apply|retry|resume|runPreview|useCandidate)\([^>]*>/g;

test('Service: mọi đường dẫn có thật ở ReservationController; lệnh ghi qua mutation pipe', () => {
  const svc = code(service());
  const paths = [...svc.matchAll(/this\.url \+ '\/(\w+)'|`\$\{this\.url\}\/(\w+)/g)].map((m) => m[1] || m[2]);
  assert.ok(paths.length >= 10, 'đủ lời gọi');
  const be = controller();
  for (const p of paths) assert.ok(be.includes(`"${p}"`) || be.includes(`"${p}/`), `BE có endpoint ${p}`);
  for (const post of ['AssignRoom', 'CheckIn', ...DOT2_POSTS]) {
    const at = svc.indexOf(`'/${post}'`);
    assert.ok(at > 0 && svc.lastIndexOf('applyMutationPipe', at) > svc.lastIndexOf('applyDefaultPipe', at), `${post} qua applyMutationPipe`);
  }
});

test('Lọc: khoá param của cột đối chiếu ReservationSearchPagedCommand (lessons #23)', () => {
  const be = props(raw(BE, 'Application', 'Command', 'ReservationSearchPagedCommand.cs'));
  const ts = code(raw(DIR, 'reservation.component.ts'));
  // decisions #94.1: ô lọc cột theo khoá cột (findText / findBool / select / daterange) + tiêu chí riêng của ngăn «Bộ lọc» — MỌI khoá FE là thuộc tính Command BE
  for (const key of ['keyword', 'roomCode', 'guestName', 'departureFrom', 'departureTo', 'partnerId', 'partnerGroupId', 'bookingStatusId', 'rentalType', 'status', 'shortcut']) {
    assert.ok(ts.includes(`'${key}'`), `FE dùng khoá ${key}`);
  }
  for (const key of ['keyword', 'roomCode', 'guestName', 'partnerId', 'partnerGroupId', 'bookingStatusId', 'rentalType', 'arrivalFrom', 'arrivalTo', 'departureFrom', 'departureTo', 'status', 'shortcut',
    'bookingReference', 'ordererFullName', 'ordererPhone', 'isVisitors']) assert.ok(be.includes(key), `Command BE có ${key}`);
});

test('Thân lệnh: tên trường FE trùng và PHỦ HẾT thuộc tính Command BE (client bỏ trường không đổi cờ — lessons #13)', () => {
  const model = raw(DIR, 'reservation.model.ts');
  for (const [iface, cs] of [['AssignRoomPayload', 'AssignRoomCommand'], ['CheckInPayload', 'CheckInCommand']]) {
    const fe = [...model.match(new RegExp(`interface ${iface} \\{([^}]*)\\}`))[1].matchAll(/(\w+):/g)].map((m) => m[1]).sort();
    assert.deepEqual(fe, props(raw(BE, 'Application', 'Command', `${cs}.cs`)).sort(), `${iface} ⇔ ${cs}`);
  }
});

test('Đợt 2: thân lệnh FE PHỦ ĐÚNG thuộc tính Command BE (lessons #13); DTO đọc mới khớp BE', () => {
  const model = raw(DIR, 'reservation.edit.model.ts');
  const pairs = [
    ['UpdateReservationPayload', 'UpdateReservationCommand'], ['ConfirmHoldPayload', 'ConfirmHoldCommand'], ['AddReservationRoomPayload', 'AddReservationRoomCommand'],
    ['EditReservationRoomPayload', 'EditReservationRoomCommand'], ['ChangePartnerPayload', 'ChangeReservationPartnerCommand'],
    ['ChangeRoomTypePayload', 'ChangeReservationRoomTypeCommand'], ['ChangeRoomPayload', 'ChangeRoomCommand'], ['CheckOutPayload', 'CheckOutCommand'],
    ['CancelRoomPayload', 'CancelReservationRoomCommand'], ['ChargeCancelFeePayload', 'ChargeCancelFeeCommand'],
  ];
  for (const [iface, cs] of pairs) assert.deepEqual(ifaceFields(model, iface), props(raw(BE, 'Application', 'Command', `${cs}.cs`)).sort(), `${iface} ⇔ ${cs}`);
  for (const [iface, cs] of [['ReservationCheckOutPrecheckDTO', 'ReservationCheckOutPrecheckDTO'], ['ReservationCancelPrecheckDTO', 'ReservationCancelPrecheckDTO'], ['ReservationRoomMoveDTO', 'ReservationRoomMoveDTO'], ['ReservationBillDTO', 'ReservationBillDTO']]) {
    assert.deepEqual(ifaceFields(model, iface), props(raw(BE, 'Application', 'DTO', `${cs}.cs`)).sort(), `${iface} ⇔ DTO ${cs}`);
  }
  const base = raw(DIR, 'reservation.model.ts');
  for (const f of ['actualCheckOutTime', 'updatedDate']) assert.ok(base.includes(`${f}?:`), `ReservationRoomDTO có ${f}`);
  assert.ok(/warnings\?: string\[\]/.test(base), 'ReservationRoomSaveResultDTO có warnings');
});

test('Đợt 2: hộp ghi kế thừa ReservationWriteBase (gửi qua this.write) và mỗi nút / lệnh kiểm ĐÚNG quyền riêng', () => {
  for (const f of DOT2_DIALOGS) {
    const ts = code(raw(DIR, f));
    assert.ok(/extends ReservationWriteBase/.test(ts), `${f} kế thừa ReservationWriteBase`);
    assert.ok(/await this\.write</.test(ts), `${f} gửi lệnh qua this.write`);
    assert.ok(!/crypto\.randomUUID|Math\.random|uuid/i.test(ts), `${f} không tự sinh mã`);
  }
  const need = {
    'edit/reservation-edit-form.component.ts': ['Edit'], 'room/reservation-room-form.component.ts': ['AddRoom', 'EditRoom', 'ShortenStay'],
    'sensitive/reservation-sensitive-form.component.ts': ['ChangePriceGroup', 'ChangePartner', 'ChangeRoomType'], 'move/reservation-move-form.component.ts': ['ChangeRoom'],
    'check-out/reservation-check-out-form.component.ts': ['CheckOut', 'ShortenStay'],   // dev chốt 2026-12-04 (#101): sửa giờ trả thực tế không còn cần EditActualCheckOut 'cancel/reservation-cancel-form.component.ts': ['Cancel', 'NoShow', 'ChargeCancelFee', 'CancelHoldAny'],
  };
  for (const [f, actions] of Object.entries(need)) {
    const ts = code(raw(DIR, f));
    for (const a of actions) assert.ok(ts.includes(`roleKey.${a}`) || ts.includes(`roleKey?.${a}`) || ts.includes(`'${a}'`), `${f} kiểm quyền ${a}`);
  }
  const detail = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  for (const a of ['Edit', 'AddRoom', 'ChangePartner', 'EditRoom', 'ChangeRoomType', 'ChangeRoom', 'CheckOut', 'Cancel', 'NoShow']) {
    assert.ok(detail.includes(`hasRole(this.data.roleKey.${a})`), `hộp đơn: nút ${a} theo quyền ${a}`);
  }
  // Thiết kế lại 2026-12-03: nút cấp đơn ở đầu hộp ([actions]), thao tác phòng qua MỘT bộ điều phối runRoomOp (nút chính / phụ / menu ⋮ của bảng điều khiển).
  // dev 2026-12-04 (decisions #100): «Đổi nhóm» GỘP vào «Đổi đối tác»; dev 2026-12-28 (A-243): bỏ hẳn đường API ChangePriceGroup, quyền cùng tên vẫn mở khoá ô Nhóm trong hộp «Đổi đối tác»
  assert.ok(!/\/ChangePriceGroup/.test(service()) && !/ActionResult> ChangePriceGroup\(/.test(controller()), 'không còn đường ChangePriceGroup riêng ở service lẫn controller');
  assert.match(controller(), /"ChangePriceGroup"/, 'ChangePartner vẫn kiểm quyền ChangePriceGroup khi đổi nhóm');
  for (const call of ["this.openEdit()", "this.openRoom('add')", "this.openSensitive('partner')", 'this.openFolio()', 'this.openAddRooms()', 'this.openAutoAssign()', 'this.openImport()', 'this.exportRooms()']) {
    assert.ok(detail.slice(detail.indexOf('get headerActions()'), detail.indexOf('get readOnlyBadge()')).includes(call), `đầu hộp có lối vào ${call}`);
  }
  const run = detail.slice(detail.indexOf('runRoomOp(op: RoomOp, room: ReservationRoomDTO): void {'), detail.indexOf('opIcon(op: RoomOp)'));
  for (const [op, call] of [['checkOut', 'this.openCheckOut(room)'], ['move', 'this.openMove(room)'], ['editRoom', "this.openRoom('edit', room)"], ['roomType', "this.openSensitive('roomType', room)"],
    ['cancel', "this.openCancel('cancel', room)"], ['noShow', "this.openCancel('noShow', room)"], ['undo', 'this.openUndo(room)'], ['checkIn', 'this.checkIn(room)'], ['folio', 'this.openFolio()']]) {
    assert.match(run, new RegExp(`case '${op}':[^\\n]*return ${call.replace(/[()'.]/g, (c) => '\\' + c)}`), `thao tác ${op} ⇒ ${call}`);
  }
  assert.match(run, /case 'assign': case 'reassign': return this\.assign\(room\);/);
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  // v2 V2-14 (decisions #108): «Sửa» / «Đổi đối tác» chỉ còn ở đầu hộp (headerActions — kiểm ở trên), không lặp trong tab Thông tin đơn
  for (const call of ['runRoomOp(op, room)', 'openFolio()']) assert.ok(html.includes(call), `mẫu hộp đơn gọi ${call}`);
  const cancel = code(raw(DIR, 'cancel', 'reservation-cancel-form.component.ts'));
  assert.ok(/newIntent\(`cancel-fee:/.test(cancel) && /newIntent\(`\$\{data\.mode === 'cancel' \? 'cancel' : 'noshow'\}:/.test(cancel), 'phí huỷ có RequestId RIÊNG, khác lệnh Huỷ (decisions #34)');
  assert.ok(/readMoney\(fee\.value, fee\.errors\)/.test(cancel), 'ô phí huỷ đọc qua readMoney kèm lỗi moneyInput của lõi (lessons #18; #115: biến fee)');
});

test('Đợt 2 (lessons #25): sau MỖI await hộp xác nhận, kiểm afterAwaitStopped (turn chụp trước) TRƯỚC khi gửi lệnh ghi; hộp Huỷ chặn theo blockingBills (không theo mọi bill)', () => {
  // Nhóm B dev 2026-12-03: hộp nhạy cảm KHÔNG còn lớp xác nhận thứ hai (Q3 — thân hộp chính là hộp xác nhận); Sửa phòng-đơn rút ngày trả hỏi lý do trong MỘT popup (Q4 — askShortenReason).
  assert.ok(!/await this\.askConfirm\(/.test(code(raw(DIR, 'sensitive', 'reservation-sensitive-form.component.ts'))), 'hộp nhạy cảm không hỏi hai lần (Q3)');
  for (const f of ['edit/reservation-edit-form.component.ts', 'room/reservation-room-form.component.ts', 'move/reservation-move-form.component.ts']) {
    const ts = code(raw(DIR, f));
    const sites = [...ts.matchAll(/await this\.(?:askConfirm|askShortenReason)\(/g)].map((m) => m.index);
    assert.ok(sites.length > 0, `${f} có hộp xác nhận`);
    for (const at of sites) {
      const before = ts.slice(Math.max(0, ts.lastIndexOf('async ', at)), at);
      assert.ok(/const turn = this\.turn;/.test(before), `${f}: chụp turn TRƯỚC hộp xác nhận`);
      const nextWrite = ts.indexOf('this.write<', at);
      const segment = ts.slice(at, nextWrite < 0 ? undefined : nextWrite);
      assert.ok(/this\.afterAwaitStopped\(turn\)/.test(segment), `${f}: kiểm afterAwaitStopped(turn) giữa hộp xác nhận và lệnh ghi`);
    }
  }
  const base = code(raw(DIR, 'reservation.write-base.ts'));
  assert.ok(/afterAwaitStopped\(turn: unknown\): boolean \{\s*return this\.hotelChanged \|\| super\.afterAwaitStopped\(turn\);/.test(base), 'afterAwaitStopped = khách sạn đã đổi HOẶC luật chung');
  assert.match(code(raw((process.env.WRITE_DIALOG_BASE || join(APP, 'features', 'shared', 'write-dialog.base.ts')))), /protected afterAwaitStopped\(turn: unknown\): boolean \{\s*return mustStop\(this\.destroyed, turn, this\.roleContext\.currentDepartment, !!this\.dialog\.getDialogById\(UNSAVED_CHANGES_DIALOG_ID\)\);/, 'luật chung = mustStop(destroyed, khách sạn, UNSAVED)');
  const cancel = code(raw(DIR, 'cancel', 'reservation-cancel-form.component.ts'));
  assert.ok(/blockingBills\(p\.bills, p\.reservationRoomId\)\.length > 0\) return 'bills'/.test(cancel), 'nút Huỷ khoá theo bill của CHÍNH phòng-đơn');
  assert.ok(!/this\.bills\.length > 0\) return 'bills'/.test(cancel), 'không khoá theo mọi bill (kể cả sổ quỹ chung)');
});

test('Mọi lệnh ghi đi qua sendWithIntent + dừng sau await bằng mustStop; không tự sinh RequestId', () => {
  for (const f of ['assign/reservation-assign-form.component.ts', 'check-in/reservation-check-in-form.component.ts', 'create/reservation-create-form.component.ts', 'guest/reservation-guest-form.component.ts', 'reservation.write-base.ts']) {
    const ts = code(raw(DIR, f));
    assert.ok(/sendWithIntent\(/.test(ts), `${f} dùng sendWithIntent`);
    assert.ok(/await sendWithIntent\([^\n]*\n[^\n]*mustStop\([^\n]*UNSAVED_CHANGES_DIALOG_ID/.test(ts), `${f} dừng NGAY sau await lệnh ghi`);
    assert.ok(!/crypto\.randomUUID|Math\.random|uuid/i.test(ts), `${f} không tự sinh mã`);
    assert.ok(/dupAccepted\(/.test(ts), `${f} chỉ coi ERR-DUP là thành công khi dupAccepted (isSameDuplicate)`);
    assert.ok(!/kind === 'ok' \|\| kind === 'dup'/.test(ts), `${f} không coi ERR-DUP là thành công vô điều kiện`);
    // (thay test mù cũ `/onContextChanged/` — review R4 A-146): hành vi đổi ngữ cảnh canh ở test «Chốt 1» bên dưới (quyết định thuần + không đóng hộp).
    assert.ok(f === 'reservation.write-base.ts' ? /onContextChanged\(change: ContextChange\): void \{\s*if \(dialogContextReaction\(change, this\.openedDepartment, this\.roleContext\.currentDepartment\) !== 'lock'\) return;/.test(ts) : contextBody(ts) !== null, `${f} xử lý đổi khách sạn qua dialogContextReaction`);
  }
});

test('Route `reservation` + quyền khớp script sso-095 (đợt 1) ∪ sso-101 (đợt 2) ∪ sso-111 (đợt 3) ∪ sso-117 (đợt 4) ∪ sso-121 (sửa giá theo đêm) ∪ sso-122 (nhập giá tay)', () => {
  const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
  assert.ok(/path:\s*'reservation'/.test(routes) && routes.includes('ReservationComponent'));
  const model = raw(DIR, 'reservation.model.ts');
  const roles = [...model.match(/RESERVATION_ROLE_ACTIONS = \[([^\]]*)\]/)[1].matchAll(/'(\w+)'/g)].map((m) => m[1]).sort();
  const actions = new Set();
  for (const f of ['2026-11-29_sso-095_reservation.sql', '2026-12-01_sso-101_reservation-dot-2.sql', '2026-12-01_sso-111_reservation-dot-3.sql', '2026-12-01_sso-117_reservation-dot-4.sql', '2026-12-03_sso-121_reservation-edit-room-price.sql', '2026-12-04_sso-122_reservation-set-manual-price.sql']) {
    for (const m of readFileSync(join(ROOT, '..', 'scripts', 'sql', f), 'utf8').matchAll(/\(N'Reservation', N'(\w+)'/g)) actions.add(m[1]);
  }
  assert.deepEqual(roles, [...actions].sort());
});

test('KHÔNG hoàn tác theo lô / UndoNoShow riêng, không bộ chạy lô của lõi (lô đợt 4 qua BatchRun của BE — A-137), không mục hoãn đợt 2; không thêm SCSS', () => {
  const all = files().map((f) => code(readFileSync(f, 'utf8'))).join('\n');
  for (const word of ['UndoNoShow', 'BatchActionExecutor', 'selectionEnabled', 'ChangeRentalType', 'EditActualCheckIn']) assert.ok(!all.includes(word), `không có ${word}`);
  // Dev 2026-12-20: không viết style trong .ts — chỉ ba tệp .scss chuyển ra từ hộp chi tiết đơn, không thêm chỗ khác.
  assert.deepEqual(walk(DIR).filter((f) => /\.s?css$/.test(f)).map((f) => f.slice(DIR.length + 1).replace(/\\/g, '/')).sort(), ['detail/reservation-detail.component.scss', 'detail/reservation-history-tab.component.scss', 'detail/reservation-transactions-tab.component.scss'], 'không thêm SCSS ngoài ba tệp đã chuyển');
});

test('i18n vi / en cùng khoá và đủ khoá dùng trong mẫu / mã', () => {
  const flat = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? flat(v, `${p}${k}.`) : [`${p}${k}`]));
  const vi = flat(JSON.parse(raw(DIR, 'i18n', 'vi.json'))).sort();
  const en = flat(JSON.parse(raw(DIR, 'i18n', 'en.json'))).sort();
  assert.deepEqual(vi, en);
  const set = new Set(vi);
  const used = files().flatMap((f) => [...readFileSync(f, 'utf8').matchAll(/['"`](reservation\.[A-Za-z0-9_.]+)['"`]/g)].map((m) => m[1]));
  for (const key of new Set(used)) assert.ok(set.has(key) || [...set].some((k) => k.startsWith(key.endsWith('.') ? key : key + '.')), `thiếu khoá ${key}`);
});

test('Chốt 1 (A-146): hộp đang mở KHÔNG đóng khi đổi ngữ cảnh — chỉ account + khách sạn khác ⇒ khoá (dialogContextReaction); ghi / nạp dừng theo hotelChanged; hộp Huỷ đã ghi phí luôn M3', () => {
  for (const f of OWN_CONTEXT_DIALOGS) {
    const ts = code(raw(DIR, f));
    const body = contextBody(ts);
    assert.ok(body, `${f}: onContextChanged(change: ContextChange)`);
    assert.match(body, /if \(dialogContextReaction\(change, this\.openedDepartment, this\.roleContext\.currentDepartment\) !== 'lock'\) return;\s*this\.hotelChanged = true;/, `${f}: chỉ khoá khi dialogContextReaction = lock`);
    assert.ok(!/close\(/.test(body), `${f}: KHÔNG đóng hộp khi đổi ngữ cảnh (mất dữ liệu đang nhập / bỏ M3)`);
    assert.match(ts, /private readonly openedDepartment = this\.roleContext\.currentDepartment;|protected readonly openedDepartment = this\.roleContext\.currentDepartment;|extends ReservationWriteBase /, `${f}: chụp đơn vị LÚC MỞ (hoặc kế thừa của lớp nền — hộp khách)`);
  }
  for (const f of files().filter((x) => x.endsWith('.ts'))) {
    const ts = code(readFileSync(f, 'utf8'));
    if (!/onContextChanged\(/.test(ts) || f.endsWith('reservation.component.ts')) continue;
    assert.ok(OWN_CONTEXT_DIALOGS.some((d) => f.replace(/\\/g, '/').endsWith(d)), `${f}: hộp mới tự xử lý ngữ cảnh phải vào danh sách canh`);
  }
  const base = code(raw(DIR, 'reservation.write-base.ts'));
  assert.match(base, /protected async write<T>\([\s\S]*?Promise<ReservationWriteResult<T>> \{\s*if \(this\.hotelChanged\) \{[^}]*\};\s*return \{ done: false, kind: 'stopped', saved: null \};/, 'write() không gửi khi khách sạn đã đổi');
  assert.match(base, /protected override readStopped\(turn: unknown\): boolean \{\s*return this\.hotelChanged \|\| super\.readStopped\(turn\);/, 'không nạp dữ liệu khách sạn mới vào hộp cũ');
  const shared = code(raw((process.env.WRITE_DIALOG_BASE || join(APP, 'features', 'shared', 'write-dialog.base.ts'))));
  assert.match(shared, /protected readStopped\(turn: unknown\): boolean \{\s*return mustStop\(this\.destroyed, turn, this\.roleContext\.currentDepartment, false\);/);
  const cancel = code(raw(DIR, 'cancel', 'reservation-cancel-form.component.ts'));
  assert.ok(!/onContextChanged/.test(cancel), 'hộp Huỷ kế thừa khung (không tự đóng)');
  assert.match(cancel, /async tryClose\(\): Promise<void> \{\s*if \(cancelCloseAction\(this\.feePosted\) === 'remind' && this\.feePosted\) \{\s*const leave = await this\.askConfirm\(/, 'đã ghi phí ⇒ M3 trước khi đóng');
  assert.match(code(raw(DIR, 'cancel', 'reservation-cancel-form.component.html')), /\[close\]="tryClose\.bind\(this\)"/, 'nút X của hộp Huỷ cũng qua M3');
  assert.ok(shared.includes('protected askConfirm(') && !/hotelChanged/.test(shared) && !/askConfirm|askOnce/.test(base.match(/protected (?:override )?\w*[Aa]sk\w*\(/)?.[0] ?? ''), 'askConfirm KHÔNG chặn theo hotelChanged (M3 vẫn hiện được): dùng nguyên bản chung, không ghi đè');
  const grid = code(raw(DIR, 'reservation.component.ts'));
  assert.match(grid, /const action = gridContextAction\(change, this\.loadedDepartment, this\.roleContext\.currentDepartment\);\s*if \(action === 'ignore'\) return;/, 'lưới theo khuôn booking-status');
  assert.match(grid, /this\.listData = \[\];\s*this\.selection\.clear\(\);\s*if \(this\.paginator\) this\.paginator\.length = 0;\s*this\.filterError = null;\s*this\.bookingStatusOptions = \[\];/,
    'đổi khách sạn ⇒ bỏ NGAY dòng / tổng / danh mục của khách sạn cũ (dải tạm giữ đã gộp vào lối tắt — decisions #94.2)');
});

test('Nút GHI ở mọi hộp khoá theo hotelChanged (chốt 1); Xếp phòng / Check-in mở disableClose + thân inert khi gửi', () => {
  for (const f of files().filter((x) => x.endsWith('.html'))) {
    const html = code(readFileSync(f, 'utf8'));
    for (const m of html.matchAll(WRITE_CLICK)) assert.match(m[0], /\[disabled\]="hotelChanged \|\| /, `${f}: nút ${m[1]}() khoá theo hotelChanged`);
  }
  const detail = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  for (const c of ['ReservationAssignFormComponent', 'ReservationCheckInFormComponent']) {
    const at = detail.indexOf(`this.dialog.open(${c}`);
    assert.ok(at > 0 && /disableClose: true/.test(detail.slice(at, detail.indexOf('});', at))), `${c} mở với disableClose`);
  }
  for (const f of ['assign/reservation-assign-form.component.html', 'check-in/reservation-check-in-form.component.html']) {
    assert.match(code(raw(DIR, f)), /class="body-modal g-w-100" \[attr\.inert\]="busy \? '' : null"/, `${f}: thân inert khi đang gửi`);
  }
});

test('Form tạo đơn: KHÔNG (ngModelChange) trên control không có [ngModel] (sự kiện không bao giờ phát) — đối tác / loại phòng nghe qua watchControls, xoá dòng thôi nghe', () => {
  for (const f of files().filter((x) => x.endsWith('.html'))) {
    const html = code(readFileSync(f, 'utf8'));
    for (const m of html.matchAll(/<[a-z-]+\b[^>]*\(ngModelChange\)=[^>]*>/g)) {
      assert.match(m[0], /\[ngModel\]=|\[\(ngModel\)\]=/, `${f}: (ngModelChange) phải đi cùng [ngModel] — ${m[0].slice(0, 80)}`);
    }
  }
  // Thiết kế lại 2026-12-03 (decisions #73): khung / số giờ / kiểu thuê / đối tác ⇒ MỘT luồng tải lại (debounce + switchMap — gộp, huỷ lượt cũ); bảng loại phòng nghe số phòng / người từng dòng.
  const ts = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  assert.match(ts, /watchControls\(this\.form, \{ stayFrom: \(\) => this\.onStayFromChanged\(\), stayTo: \(\) => \{ this\.form\.get\('stayTo'\)\?\.updateValueAndValidity\(\{ emitEvent: false \}\); stay\(\); \}, timeIn: stay, timeOut: stay, stayHours: stay, rentalHour: \(\) => this\.onRentalHourToggled\(\), rentalType: \(\) => this\.onRentalChanged\(\), partnerGroupId: \(\) => \{ this\.onGroupChanged\(\); stay\(\); \} \}\)/, 'đổi khung / số giờ / NHÓM ĐỐI TÁC ⇒ tải lại tồn + giá; kiểu thuê qua allowedRental; đổi Ngày nhận ⇒ đẩy Ngày trả; đổi nhóm ⇒ lọc lại ô Đối tác');
  // Dòng 26 (dev 2026-12-03, R-06-02-6): Ngày nhận ≥ ngày hệ thống (minDate + lỗi đỏ trên ô); thuê ngày: đổi Ngày nhận ≥ Ngày trả ⇒ Ngày trả tự = nhận + 1; Ngày trả ≤ nhận ⇒ lỗi đỏ trên ô Ngày trả.
  assert.match(ts, /stayFrom: \[null, \[Validators\.required, \(ctl: AbstractControl\) => this\.checkInPastError\(ctl\.value\)\]\], stayTo: \[null, \(ctl: AbstractControl\) => this\.checkOutOrderError\(ctl\.value\)\]/, 'kiểm ngày trên CHÍNH ô');
  assert.match(ts, /private onStayFromChanged\(\): void \{\s*const v = this\.form\.getRawValue\(\);\s*if \(this\.rentalType === RENTAL\.Day\) \{\s*const next = pushCheckOut\(v\.stayFrom, v\.stayTo\);\s*if \(next\) this\.form\.get\('stayTo'\)\?\.setValue\(stampToDate\(next \+ 'T00:00'\), \{ emitEvent: false \}\);/, 'đổi Ngày nhận ⇒ đẩy Ngày trả');
  assert.match(ts, /if \(allowed === RENTAL\.Day\) \{\s*const v = this\.form\.getRawValue\(\);\s*const next = pushCheckOut\(v\.stayFrom, v\.stayTo\);\s*if \(next\) this\.form\.get\('stayTo'\)/, 'về thuê ngày ⇒ đẩy Ngày trả (tối thiểu 1 đêm)');
  assert.match(ts, /this\.minCheckIn = stampToDate\(parts\.from \+ 'T00:00'\);/, 'minDate Ngày nhận = ngày hệ thống');
  assert.match(ts, /private checkInPastError\(value: unknown\): ValidationErrors \| null \{\s*return beforeSystemDate\(value, this\.context\?\.systemDate\)/, 'Lưu: ngày nhận trước ngày hệ thống = lỗi trên ô (form.invalid chặn gửi)');
  const dateHtml = code(raw(DIR, 'create', 'reservation-create-form.component.html'));
  assert.match(dateHtml, /<ct-field data-field="stayFrom" type="date" \[options\]="controlOptions\.stayFrom" \[minDate\]="minCheckIn \?\? undefined" \/>/, 'datepicker Ngày nhận không cho chọn trước ngày hệ thống');
  assert.match(dateHtml, /<ct-field data-field="stayTo" type="date" \[options\]="controlOptions\.stayTo" \[minDate\]="minCheckOut \?\? undefined" \/>/, 'datepicker Ngày trả từ Ngày nhận + 1');
  assert.match(ts, /return stockQuery\(this\.rentalType, s\.checkIn, s\.checkOut, this\.form\.get\('partnerGroupId'\)\?\.value\);/, 'giá tra theo nguồn khách (PartnerGroupId)');
  // Chống nháy 2026-12-03: lượt nạp ngữ cảnh là static source (danh sách nạp TRƯỚC khi mở — openWhenReady; hộp dùng MỘT lần qua takeReady); nhóm lỗi ⇒ null, không chặn hộp.
  assert.match(ts, /forkJoin\(\{ res: service\.formContext\(\) as Observable<unknown>, groups: service\.partnerGroups\('', true\)\.pipe\(catchError\(\(\) => of\(null\)\)\) as Observable<unknown> \}\)/, 'mở hộp nạp MỘT lần nhóm đối tác; ô Đối tác tự nạp theo nhóm (loadInitial)');
  assert.match(ts, /takeReady\(this\.data, \(\) => ReservationCreateFormComponent\.source\(this\.service\)\)\.subscribe\(/, 'lần đầu dùng kết quả nạp trước, Thử lại gọi lại');
  assert.match(ts, /this\.groupOptions = partnerGroupChoices\(groups === null \? null : this\.responseAdapter\.payload<ReservationPartnerGroupOption\[\]>\(groups as never\) \?\? null, 'name'\);\s*this\.groupInitial\$ = of\(this\.groupOptions\);\s*const outcome = this\.responseAdapter\.mutation\(res as never\);\s*this\.context = [^;]*;\s*this\.applyDefaultPartner\(\);/, 'nhóm đối tác = ô chọn thường đủ mục; mặc định Khách lẻ điền sẵn khi mở hộp');
  // 2026-12-05 (UL31 — Validate = CHỈ lõi): mở hộp KHÔNG tự đặt con trỏ (ô focus sẵn ⇒ bấm ra ngoài là «đã chạm» ⇒ đỏ khi chưa gõ); Lưu còn lỗi ⇒ lõi nhảy tới ô lỗi đầu theo DOM
  assert.ok(!/CREATE_FIRST_FIELD/.test(ts), 'mở hộp KHÔNG tự đặt con trỏ');
  assert.match(ts, /\{ await this\.revealFieldErrors\(\); return false; \}/, 'Lưu còn lỗi ⇒ con trỏ vào ô lỗi đầu (focusFirstInvalid của lõi)');
  assert.match(ts, /const field = target\?\.closest\?\.\('\[data-field\]'\)\?\.getAttribute\('data-field'\) \?\? null;\s*if \(!enterSaves\(target\?\.tagName, !this\.hotelChanged && !this\.busy && !this\.loading, field\)\) return;[^\n]*\s*event\.preventDefault\(\);\s*void this\.save\(false\);/, 'Enter ⇒ Đặt phòng & đóng khi hợp lệ, CHỈ ở ô chữ một dòng (D3, dev 2026-12-24)');
  assert.match(ts, /this\.customerSearch\$\.next\(customerKey\(v\.ordererFullName, v\.ordererPhone, v\.ordererCustomerId\)\)/, 'ô Họ tên / Điện thoại cũng tìm hồ sơ khách');
  assert.ok(!/this\.form\.get\('partnerGroupId'\)\?\.setValue\(/.test(ts), 'chọn đối tác KHÔNG còn tự đặt nhóm (dev chốt 2026-12-03, thay R-06-02-5)');
  assert.match(ts, /private onGroupChanged\(\): void \{\s*const groupId = this\.form\.get\('partnerGroupId'\)\?\.value;\s*this\.setPartnerSource\(groupId\);\s*const control = this\.form\.get\('partnerId'\);\s*if \(control\?\.value !== null && partnerAfterGroupChange\(control\?\.value, this\.partnerGroup\?\.id, groupId\) === null\) \{\s*control\?\.setValue\(null, \{ emitEvent: false \}\);/, 'đổi nhóm ⇒ đối tác không thuộc nhóm mới bị xoá (không markAsTouched)');
  assert.ok(!/onGroupChanged\(\): void \{(?:(?!this\.cdr\.markForCheck)[\s\S])*markAs(?:Touched|Dirty)/.test(ts), 'xoá đối tác không đánh dấu đã chạm (lỗi chỉ khi Lưu / đã chạm)');
  assert.match(ts, /const fill = defaultPartnerFill\(this\.context\?\.defaultPartner\);\s*if \(!fill\) return;[\s\S]*?this\.form\.patchValue\(\{ partnerGroupId: fill\.partnerGroupId, partnerId: fill\.partnerId \}, \{ emitEvent: false \}\);[\s\S]*?this\.setPartnerSource\(fill\.partnerGroupId\);/, 'mặc định Khách lẻ: điền nhóm + đối tác + danh sách của nhóm');
  assert.match(ts, /private setPartnerSource\(groupId: unknown\): void \{\s*const source = partnerSourceOf<[^>]*>>\(groupId,\s*\(id\) => this\.service\.partners\('', true, id\)[\s\S]*?this\.partnerQuery = source\.query;\s*this\.partnerInitial\$ = source\.initial;/, 'đổi nhóm ⇒ tham số tìm + danh sách ban đầu MỚI theo nhóm');
  assert.match(ts, /tap\(\(list\) => \{ this\.emptyPartnerGroupId = list\.length === 0 \? id : null;[^\n]*\n\s*catchError\(\(\) => of\(\[\]\)\)\)/, 'danh sách nhóm về rỗng THẬT ⇒ đánh dấu (lỗi tra cứu không đánh dấu — tap đứng TRƯỚC catchError)');
  assert.match(ts, /this\.emptyPartnerGroupId = null;\s*this\.partnerQuery = source\.query;/, 'đổi nhóm ⇒ bỏ dấu «rỗng» cũ tới khi danh sách nhóm mới về (lỗi tra cứu không để lại câu sai)');
  assert.match(ts, /if \(this\.partnerEmpty\) out\.push\(this\.translate\.instant\('reservation\.create\.partnerEmpty'\)\);/, 'nhóm không có đối tác ⇒ câu ở box cảnh báo khối 1');
  assert.match(ts, /this\.translate\.instant\(this\.partnerEmpty \? 'reservation\.create\.partnerEmpty' : 'reservation\.create\.err\.partner'\)/, 'Lưu khi nhóm rỗng ⇒ lỗi ô Đối tác nói rõ lý do');
  const core = readFileSync(join(APP, '..', '..', '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'forms', 'ct-select-for-api', 'ct-select-for-api.component.ts'), 'utf8');
  assert.match(core, /this\.ac\.getHeaders\(\{ \.\.\.\(this\.queryParams \?\? \{\}\), key: key \}\)/, 'lõi gửi queryParams (partnerGroupId) kèm key ở mỗi lời tìm');
  assert.match(ts, /const control = this\.form\.get\('partnerId'\);\s*return serverErrorText\(control\) \?\? \(control\?\.touched && control\.invalid \?/, 'lỗi máy chủ PARTNER_NOT_IN_GROUP hiện dưới ô Đối tác; ô trống đã chạm ⇒ lỗi trên ô (vòng 9)');
  // Chống nháy 2026-12-03: lần nạp đầu / «Làm mới» đi NGAY (`reload$.next(true)`), đổi ô gộp (`next(false)`) — hành vi toán tử ở stable-load.util.test.mjs.
  assert.match(ts, /this\.form\.get\('stayFrom'\)\?\.updateValueAndValidity\(\{ emitEvent: false \}\);\s*this\.reload\$\.next\(true\);/, 'lần đầu (sau ngữ cảnh) tải tồn + giá NGAY');
  assert.match(ts, /refreshStock\(\): void \{ this\.reload\$\.next\(true\); \}/, 'nút Làm mới tải ngay');
  assert.match(ts, /const stay = \(\): void => this\.reload\$\.next\(false\);/, 'đổi ô ⇒ gộp');
  assert.match(ts, /this\.reload\$\.pipe\(\s*debounceUnlessNow\(\d+\),\s*map\(\(\) => this\.currentQuery\(\)\),\s*switchMap\(\(query\) => \(query \? this\.fetchStock\(query\) : of\(null\)\)\),\s*\)\.subscribe\(\(load\) => this\.applyStock\(load\)\)/, 'gộp yêu cầu + huỷ lượt cũ đang bay');
  assert.match(ts, /const allowed = allowedRental\(control\?\.value, !!this\.context\?\.hasRoomHourBinding\);\s*if \(control && control\.value !== allowed\) \{\s*this\.hourTried = true;\s*control\.setValue\(allowed, \{ emitEvent: false \}\);/, '«Theo giờ» khoá khi chưa gán Tiền phòng theo giờ');
  assert.match(ts, /row\.watch = watchControls\(form, \{\s*count: \(\) => this\.onCountChanged\(row\),\s*guests: \(\) => \{ row\.guestsEdited = countOf\(form\.get\('count'\)\?\.value\) > 0; this\.refreshTable\(\); \},/, 'số phòng ⇒ người mặc định; sửa người ⇒ cờ sửa tay + hàng tổng');
  // Dev xem màn 2026-12-03: bảng = g-simple-table của lõi (không <table> tự viết), ô số .input-sm, KHÔNG nút −/+ (↑/↓ của ô số), trần ↑ = thuộc tính max; hàng tổng của bảng.
  // Dev chốt 2026-12-04: mã chỉ kẹp CF-10; vượt còn trống THẬT không kẹp im lặng mà báo lỗi trên ô Số phòng (rowCountOverIssue) — stepper [max] theo dòng.
  assert.match(ts, /const clamped = clampRowCount\(row\.form\.get\('count'\)\?\.value, this\.limitMax\(row\)\);\s*if \(clamped !== null\) row\.form\.get\('count'\)\?\.setValue\(clamped, \{ emitEvent: false \}\);/, 'trần CF-10 của dòng kẹp bằng mã');
  const tableHtml = code(raw(DIR, 'create', 'reservation-create-form.component.html'));
  assert.match(tableHtml, /<g-simple-table \[columns\]="roomColumns" \[rows\]="rows" \[trackBy\]="trackRoom"/, 'bảng chọn phòng = g-simple-table');
  // BẢN 2 — bố cục KHỐI theo canvas dev duyệt 2026-12-03 (ui-design.md «Bản 2», decisions #75): khối có viền .g-card.g-fg, hai cột .g-sidebar, đầu khối đánh số .g-badge.
  assert.ok(!/\[footer\]/.test(tableHtml), 'bảng không hàng tổng (tổng ở Tóm tắt đơn)');
  // #120 (2026-12-09, bản mẫu dev chốt): cột trái = Thời gian lưu trú · Đối tác và nguồn đặt · Chọn phòng · Ghi chú; cột phải = Người đặt · Đặt cọc · Tóm tắt. Lưới chỉ HAI con.
  assert.match(tableHtml, /<div class="g-sidebar pms-create-body">\s*<div class="g-stack g-stack--sm pms-cards-dense">\s*<section class="g-card g-fg pms-card-raised" data-section="stay">[\s\S]*?<section class="g-card g-fg pms-card-raised" data-section="source">[\s\S]*?<section class="g-card g-fg pms-card-raised" data-section="rooms">[\s\S]*?<section class="g-card g-fg pms-card-raised" data-section="note">[\s\S]*?<\/section>\s*<\/div>\s*(?:<!--[\s\S]*?-->\s*)?<aside class="g-stack pms-cards-dense pms-cards-dense--side">\s*<section class="g-card g-fg pms-card-raised" data-section="orderer">[\s\S]*?<\/aside>\s*<\/div>/, 'cột trái: Lưu trú + Đối tác + Chọn phòng + Ghi chú; cột phải: Người đặt + Đặt cọc + Tóm tắt; lưới chỉ có HAI con');
  // Dev chốt 2026-12-04 (review #9): BỎ số thứ tự khối — đầu khối = icon + tiêu đề (#120: icon trong vòng tròn nền nhạt); thẻ Ghi chú không tiêu đề (#120 bỏ «Tùy chọn thêm»)
  for (const sec of ['stay', 'source', 'rooms', 'orderer', 'deposit']) assert.match(tableHtml, new RegExp('data-section="' + sec + '">[\\s\\S]{0,240}?<h3 class="g-h6 g-m-0 g-cluster"><span class="pms-card-dot" aria-hidden="true"><mat-icon'), 'khối ' + sec + ': icon + tiêu đề');
  const noteStart = tableHtml.indexOf('data-section="note"');
  assert.ok(noteStart > 0 && !/<h3/.test(tableHtml.slice(noteStart, tableHtml.indexOf('</section>', noteStart))) && !/reservation\.create\.step\.more/.test(tableHtml), 'thẻ Ghi chú không tiêu đề; không còn «Tùy chọn thêm»');
  assert.ok(!/<span class="g-badge g-badge--primary">\d<\/span>/.test(tableHtml), 'không còn huy hiệu số khối');
  assert.match(tableHtml, /data-section="stay">\s*<div class="g-fg__head">\s*<div class="g-cluster g-cluster--between">\s*<span class="g-cluster">\s*<h3 [\s\S]*?<\/h3>\s*<span class="g-badge g-badge--primary" role="status">[\s\S]*?<\/span>\s*<\/span>\s*(?:<!--[\s\S]*?-->\s*)?<div class="ct-toggle-field"><ct-field data-field="rentalHour" type="toggle"/, 'đầu khối 1: tiêu đề + «n đêm» / «Trả lúc …» CẠNH tên; công tắc «Thuê theo giờ» bên phải (D10, dev 2026-12-24)');
  // Thời gian lưu trú MỘT hàng bốn ô (#120): Ngày nhận · Giờ nhận · Ngày trả · Giờ trả; thuê giờ: Ngày nhận · Giờ nhận · Số giờ (hai ô đầu không nhảy). Cùng khuôn cột với hàng đối tác.
  assert.match(tableHtml, /<div class="g-form-row g-form-row--4 pms-grid-quad">\s*<ct-field data-field="stayFrom" type="date" [^>]*\/>\s*<ct-field data-field="timeIn" type="time"[^>]*\/>\s*@if \(rentalType !== RENTAL\.Hour\) \{\s*<ct-field data-field="stayTo" type="date" [^>]*\/>\s*<ct-field data-field="timeOut" type="time"[^>]*\/>\s*\} @else \{\s*<ct-field data-field="stayHours"[^>]*\/>\s*\}\s*<\/div>/, 'MỘT hàng bốn ô ngày + giờ');
  assert.ok(!/g-pair|pms-pair-chip/.test(tableHtml), 'không còn lưới cặp «ô | chip | ô»');
  assert.ok(!/ct-date-range/.test(tableHtml), 'không dùng ct-date-range (dev chỉnh 2026-12-03)');
  assert.match(ts, /if \(first && target\?\.field && placeServerFieldError\(this\.form, target\.field, /, 'vòng 9: lưới an toàn — luật máy chủ còn báo lỗi thuộc ô ⇒ đặt lên ĐÚNG ô (không hộp)');
  assert.match(ts, /return composeStay\(this\.rentalType, \{ from: v\.stayFrom, to: v\.stayTo, timeIn: v\.timeIn, timeOut: v\.timeOut, hours: v\.stayHours \}\);/, 'ghép thành checkInTime / checkOutTime (lệnh không đổi)');
  // Đầu khối: ct-field CÙNG HÀNG tiêu đề nhờ luật lõi «.g-fg__head .g-cluster ct-field { width: auto }» (_form-groups.scss).
  assert.match(tableHtml, /data-section="stay">\s*<div class="g-fg__head">\s*<div class="g-cluster g-cluster--between">\s*<span class="g-cluster">\s*<h3 [\s\S]*?<ct-field data-field="rentalHour" type="toggle"/, 'công tắc «Thuê theo giờ» cùng hàng tiêu đề');
  assert.match(tableHtml, /data-section="rooms">\s*<div class="g-fg__head">\s*<div class="g-cluster g-cluster--between">/, 'đầu khối 2 cùng khuôn');
  // Dòng 18: tiêu đề cột giá ngắn. Dev chốt 2026-12-04 (review #13 / #14): đầu khối Chọn phòng CHỈ «Còn trống N phòng» + ⟳ — bỏ «Bảng giá …» lặp và khoảng ngày lặp.
  assert.match(ts, /\{ key: 'price', label: priceLabel, type: 'number',/, 'tiêu đề cột giá không kèm tên nhóm (không cắt)');
  assert.match(tableHtml, /<span class="g-text--sm g-text--muted">\{\{ 'reservation\.create\.stockHeadline' \| translate: \{ n: stockTotal \} \}\}<\/span>/, 'đầu khối Chọn phòng: chỉ số phòng còn trống');
  assert.ok(!/priceListOf|stockHeadline' \| translate: \{ n: head/.test(tableHtml), 'không «Bảng giá …» / khoảng ngày ở đầu khối Chọn phòng');
  // Dòng 25 (dev 2026-12-03): GHI CHÚ = labelTooltip cạnh nhãn; CẢNH BÁO = box g-note--warn ở vùng cố định cuối khối; KHÔNG icon tạm trong ô nhập (chỉ icon gốc của control).
  const dlgHtml = code(raw(DIR, 'create', 'reservation-manual-price-dialog.component.html'));
  for (const [name, html] of [['create', tableHtml], ['manual', dlgHtml]]) {
    assert.ok(!/matIconSuffix|matSuffix|suffixIcon=|suffixTooltip/.test(html), name + ': không icon tạm / tooltip trong ô nhập');
    assert.ok(!/noteMode="(normal|row)"/.test(html), name + ': không ghi chú dạng dòng (chỉ cảnh báo của control trên ô Điện thoại)');
    assert.ok(!/noteMode="warn"/.test(html), name + ': không ghi chú cảnh báo dưới ô (cảnh báo dài vào box cuối khối)');
  }
  for (const [f, key] of [['partnerGroupId', 'hint.partnerGroup'], ['bookingStatusId', 'hint.bookingStatus'], ['onlineCode', 'hint.onlineCodeTip'], ['bookingName', 'hint.bookingName']]) {
    assert.match(tableHtml, new RegExp('data-field="' + f + '"[^>]*\\[labelTooltip\\]="\'reservation\\.create\\.' + key.replace('.', '\\.') + '\''), f + ': ghi chú = icon cạnh nhãn (labelTooltip)');
  }
  assert.match(dlgHtml, /data-field="manualPrice"[^>]*\[labelTooltip\]="'reservation\.create\.hint\.manualPrice' \| translate"/, 'hộp giá tay: ghi chú = labelTooltip');
  const stayBox = tableHtml.indexOf('data-warn="stay"');
  // vòng 9: KHÔNG còn hộp cuối khối 3 — cảnh báo số chữ số ĐT = [warning] của ô; lỗi = validator trên ô
  assert.ok(stayBox > tableHtml.indexOf('data-field="onlineCode"') && stayBox < tableHtml.indexOf('data-section="rooms"'), 'vùng cảnh báo khối 1 ở CUỐI khối 1');
  assert.match(tableHtml, /@let sw = stayWarnings;\s*@if \(sw\.length\) \{\s*<div class="g-note g-note--warn" role="status" data-warn="stay">/, 'khối 1: MỘT box g-note--warn gom cảnh báo');
  assert.ok(!/data-warn="orderer"/.test(tableHtml), 'không hộp cảnh báo / lỗi cuối khối 3');
  assert.match(tableHtml, /<ct-field data-field="ordererPhone" [^>]*\[warning\]="phoneWarningText" \/>/, 'khối 3: cảnh báo số chữ số điện thoại = [warning] DƯỚI ô (không box)');
  assert.ok(!/beforeSystemDate\(this\.form\.get\('stayFrom'\)\?\.value, sd\)/.test(ts), 'ngày nhận trước ngày hệ thống KHÔNG vào box — lỗi đỏ trên ô');
  assert.match(ts, /get phoneWarningText\(\): string \| null \{\s*return this\.phoneWarning !== null \? this\.translate\.instant\('reservation\.create\.phoneWarn', \{ n: this\.phoneWarning \}\) : null;/);
  assert.match(tableHtml, /<ct-field data-field="ordererPhone" \[options\]="controlOptions\.ordererPhone" \[labelTooltip\]="'reservation\.create\.hint\.phone' \| translate" \[warning\]="phoneWarningText" \/>/, 'R-06-02-20 = labelTooltip; số đúng không cảnh báo (#120: ô nửa hàng, bỏ icon đầu ô như bản mẫu)');
  assert.doesNotMatch(ts, /phoneOnly/, 'không còn cảnh báo «chỉ có điện thoại» trong box');
  assert.match(tableHtml, /<ct-field data-field="holdUntil" type="datetime" \[options\]="controlOptions\.holdUntil" \[labelTooltip\]="'reservation\.create\.holdHint' \| translate"/, 'vòng 7: «chỉ để nhắc» = labelTooltip của ô Giữ phòng đến (dòng 25)');
  // #83 (dev nhắc lại 2026-12-04 — decisions #106 mục 3) THAY review #26 / #4: ô ẨN khi chưa Tạm giữ, không khoá qua options.disabled
  assert.doesNotMatch(ts, /withDisabled\(this\.controlOptions\.holdUntil/, 'ô Giữ phòng đến không còn khoá (ẩn thay khoá — #83)');
  assert.ok(!/groupOverride|gNote/.test(tableHtml), 'bỏ trạng thái float «Khác nhóm của đối tác» (không còn xảy ra)');
  assert.match(tableHtml, /<ct-select-for-api data-field="partnerGroupId" #groupPicker \[dataSource\]="groupApiUrl" \[filteredOptions\]="groupInitial\$" \[queryParams\]="groupQuery"[^>]*\/>/, 'review #10: Nhóm đối tác = ô TÌM của lõi (nhóm thứ 21+ tìm được), danh sách ban đầu CHỈ tên (#13)');
  assert.match(tableHtml, /<ct-select-for-api data-field="partnerGroupId"[^>]*\/>\s*<ct-select-for-api data-field="partnerId" [^>]*\[filteredOptions\]="partnerInitial\$" \[queryParams\]="partnerQuery" \[searchBlocked\]="!hasGroup" \[disabled\]="!hasGroup"/, 'hàng Đối tác: [Nhóm đối tác] rồi [Đối tác] — khoá + không tìm khi chưa có nhóm, danh sách ban đầu theo nhóm');
  assert.ok(!/\[loadInitial\]/.test(tableHtml), 'MỘT nguồn danh sách ban đầu (filteredOptions), không kèm loadInitial');
  assert.ok(!/class="g-field__note"/.test(tableHtml), 'không ghi chú tự viết ngoài ct-field');
  assert.match(tableHtml, /data-section="rooms">\s*<div class="g-fg__head">\s*<div class="g-cluster g-cluster--between">\s*<h3 [\s\S]*?'reservation\.create\.stockHeadline' \| translate[\s\S]*?class="pms-title-action"/, "đầu khối 2: «Còn trống N phòng · ngày · Bảng giá» + ⟳ cùng hàng");
  assert.match(ts, /const mb = this\.missingBanner;\s*if \(mb\) out\.push\(/, 'thiếu giá: MỘT dòng trong vùng cảnh báo khối 1 (thay chip lặp mỗi dòng)');
  assert.ok(!/priceMissingShort/.test(tableHtml), 'dòng bảng không lặp chip «Thiếu giá»');
  assert.match(tableHtml, /<ng-template gSimpleCell="name" let-row>[\s\S]*?'reservation\.create\.capacityLine' \| translate/, 'Loại phòng: tên đậm + «Sức chứa n người» (bỏ cột Sức chứa)');
  // DEV CHỐT 2026-12-04 (decisions #105, S3): Tên đặt phòng rời khối Người đặt (chỉ khi Khách đoàn; #120: dưới công tắc Khách đoàn ở khối Chọn phòng) — khối Người đặt = Họ tên · Điện thoại · Email · Thanh toán.
  const ordererStart = tableHtml.indexOf('data-section="orderer"');
  const ordererBox = tableHtml.slice(ordererStart, tableHtml.indexOf('</section>', ordererStart));
  assert.deepEqual([...ordererBox.matchAll(/data-field="(\w+)"/g)].map((m) => m[1]), ['ordererFullName', 'ordererPhone', 'ordererEmail', 'paymentId'], 'khối 3: Họ tên · Điện thoại · Email · Thanh toán (#105: không còn Tên đặt phòng)');
  assert.match(tableHtml, /'reservation\.create\.sum\.title' \| translate[\s\S]*?'reservation\.create\.sum\.total' \| translate[\s\S]*?'reservation\.create\.sum\.needRoom' \| translate/, 'thẻ Tóm tắt đơn: lưu trú / phòng / khách, tổng ước tính, gợi ý chọn phòng');
  assert.ok(!/<mat-dialog-actions[^>]*>[\s\S]*?reservation\.create\.summary/.test(tableHtml), 'chân hộp chỉ còn nút (tổng đã lên Tóm tắt đơn)');
  assert.ok(!/g-section-accordion/.test(tableHtml), 'công tắc của đơn và Ghi chú LUÔN HIỆN (không thu gọn)');
  assert.match(tableHtml, /<g-simple-table [^>]*\bdense fixed\b/, 'bảng table-layout fixed — bề rộng cột theo khai báo, không cuộn ngang');
  for (const k of ['available', 'price', 'count', 'guests']) assert.match(ts, new RegExp('width: CREATE_COLUMN_WIDTHS\\.' + k), 'cột ' + k + ' có bề rộng');
  assert.ok(!/key: 'capacity'/.test(ts), 'không còn cột Sức chứa riêng');
  assert.ok(!/placeholder="reservation\.create\.hint\.(bookingStatus|partnerGroup|partner)"/.test(tableHtml), 'ô chọn KHÔNG dùng câu dài làm chữ gợi ý');
  assert.match(ts, /this\.resetInteraction\(\);\s*if \(!this\.stockLoading\) this\.loading = false;/, 'mở hộp: bỏ cờ đã chạm / đã sửa trước khi vẽ form (#121 A1: còn tải tồn thì giữ khung xương, applyStock nhả)');
  assert.match(ts, /private resetInteraction\(\): void \{\s*this\.form\.markAsUntouched\(\);\s*this\.form\.markAsPristine\(\);[\s\S]*?this\.needRoomNote = false;/, 'không lỗi đỏ khi vừa mở hộp');
  assert.equal((ts.match(/markAllAsTouched\(\)/g) ?? []).length, 0, '#117: hộp không tự đánh dấu đã chạm — chỉ revealFieldErrors → revealInvalidFields (write-base) chạm toàn bộ (form + từng dòng) khi bấm Đặt phòng còn lỗi');
  assert.equal((ts.match(/revealInvalidFields\(/g) ?? []).length, 1, 'MỘT chỗ gọi hàm chung');
  assert.match(tableHtml, /<g-button type="outlined" shape="pill" icon="open_in_new"[^>]*\(click\)="save\(true\)"[^>]*>[\s\S]*?<\/g-button>\s*<g-button shape="pill" raised icon="check"[^>]*\(click\)="save\(false\)"/, '«Đặt phòng & cập nhật» viền, «Đặt phòng & đóng» tô đặc CUỐI cụm');
  assert.match(tableHtml, /<g-error-state compact [^>]*\(retry\)="loadContext\(\)"/, 'lỗi nạp ⇒ g-error-state + Thử lại (E10)');
  const noteTail = tableHtml.slice(noteStart, tableHtml.indexOf('</section>', noteStart));   // CHỈ thẻ Ghi chú (cuối cột trái)
  assert.ok(/data-field="note"/.test(noteTail) && !/bookingStatusId|onlineCode|paymentId|partnerGroupId|ordererFullName/.test(noteTail), 'thẻ Ghi chú chỉ ô KHÔNG bắt buộc');
  assert.match(ts, /if \(this\.applyServerTarget\(createServerTarget\(sent\.outcome\.code, sent\.outcome\.field, this\.rentalType, d\.lines\), sent\.outcome\.message\)\) return;/, 'lỗi máy chủ theo ô (mã trùng, trường form, Lines[i].* — review #5 / #6) ⇒ trên ô + con trỏ');
  assert.match(ts, /if \(!placeServerFieldError\(this\.form, target\.field, message\)\) return false;\s*this\.focusField\(target\.field, 0\);/);
  assert.match(ts, /lines: rowsToDraftLines\(this\.rowStates\(\), v\.rentalType\)/, 'thuê giờ không gửi giá tay');
  assert.match(ts, /bookingName: bookingNameOf\(raw\.bookingName, raw\.ordererFullName\)/, 'Tên đặt phòng trống ⇒ theo người đặt');
  assert.ok(!/<table\b/.test(tableHtml), 'không <table> viết tay');
  assert.ok(!/app-count-stepper|step\(row, /.test(tableHtml), 'không control −/+ tự viết (đề xuất lõi)');
  assert.match(tableHtml, /<ng-template gSimpleCell="count" let-row>\s*<span \[attr\.data-row\]="row\.roomTypeId">\s*<ct-stepper data-field="count" size="sm" \[options\]="row\.options\.count" \[min\]="0" \[max\]="maxCount\(row\)" \[digits\]="countDigits" \[ariaLabel\]=/, 'Số phòng = ct-stepper; trần RIÊNG dòng (còn trống thật ∧ CF-10), bề rộng theo trần CHUNG cột (digits)');
  assert.match(tableHtml, /<ct-stepper data-field="guests" size="sm" \[options\]="row\.options\.guests" \[min\]="0" \[max\]="guestsMaxOf\(row\)" \[digits\]="guestsDigits" \[ariaLabel\]=/, 'Số người = ct-stepper, trần của DÒNG = số phòng × 100 (review #2), bề rộng theo số chữ số chung');
  // Dòng 21: chỗ dành sẵn — icon vượt sức chứa / hết phòng / dấu giá tay luôn chiếm chỗ (visibility), ✎ luôn có ở thuê ngày (khoá khi số phòng 0); chip giữa .g-pair bề rộng tối thiểu.
  assert.match(tableHtml, /<mat-icon class="g-icon-baseline g-text--warn" \[class\.is-invisible\]="!oc"/, 'icon vượt sức chứa luôn chiếm chỗ (lớp lõi is-invisible — review #24)');
  assert.match(tableHtml, /@if \(rentalType === RENTAL\.Day && canManualPrice\) \{\s*<g-button data-field="manualPrice" type="text" color="neutral" size="sm" icon="edit" iconOnly [^>]*\[disabled\]="count\(row\) === 0"[^>]*\(click\)="openManual\(row\)"/, '✎ CHỈ khi có quyền SetManualPrice (review #1), khoá khi số phòng 0, mở hộp giá tay');
  assert.match(ts, /get canManualPrice\(\): boolean \{ return this\.hasRole\(this\.data\.roleKey\?\.SetManualPrice\); \}/);
  assert.ok(!/@if \(count\(row\) > 0 && rentalType === RENTAL\.Day\)/.test(tableHtml), 'không ẩn / hiện ✎ theo số phòng');
  assert.equal((tableHtml.match(/pms-grid-quad/g) ?? []).length, 1, 'khuôn 4 cột chỉ còn ở hàng ngày giờ — hàng đối tác 2 ô một hàng (dev 2026-12-10: tên đơn vị phải đọc được)');
  assert.ok(tableHtml.indexOf('data-warn="stay"') > tableHtml.indexOf('data-field="onlineCode"'), 'vùng cảnh báo ở CUỐI khối 1 (không đẩy ô của khối)');
  // Dòng 22: cột Còn trống = «n phòng» + thanh % (progress lõi).
  assert.match(tableHtml, /<ng-template gSimpleCell="available" let-row>[\s\S]*?<div class="g-progress-block">[\s\S]*?<mat-progress-bar class="bar-rounded" \[class\.progress-primary\]="bar\.tone === 'primary'" \[class\.progress-warn\]="bar\.tone === 'warn'" mode="determinate" \[value\]="bar\.percent"/, 'thanh % còn trống: rãnh hiện (lớp màu lõi tô track), độ dày mặc định — không giống gạch chân link');
  assert.match(tableHtml, /<span class="g-progress-block__value"[^>]*>\{\{ 'reservation\.create\.availableShort' \| translate: \{ n: av\.shown, total: av\.total \} \}\}<\/span>/, 'chữ thường «n / tổng phòng» (không đậm; vòng 9: không số âm — availableView)');
  // Review #8: Số phòng = stepper sát TRÁI + câu lỗi NGẮN cùng hàng (tiêu đề căn trái cùng trục); Số người = stepper căn giữa + chỗ icon luôn có. Mỗi ô mang data-row (con trỏ đúng dòng — #19).
  for (const [k, align, cls] of [['count', 'start', null], ['guests', 'center', 'g-cluster g-cluster--center']]) {
    assert.match(ts, new RegExp("\\{ key: '" + k + "', label: 'reservation\\.create\\.col\\." + k + "', type: 'number', align: '" + align + "',"), k + ': tiêu đề căn ' + align);
    assert.match(tableHtml, new RegExp('<ng-template gSimpleCell="' + k + '" let-row>\\s*<span ' + (cls ? 'class="' + cls + '" ' : '') + '\\[attr\\.data-row\\]="row\\.roomTypeId">\\s*<ct-stepper data-field="' + k + '"'), k + ': khuôn ô + data-row');
  }
  assert.match(ts, /const percent = availablePercent\(row\.stock\?\.available, row\.stock\?\.totalRooms\);/);
  // Dòng 23: giá tay trong hộp popup (không còn khối dưới bảng).
  assert.ok(!/manualRows/.test(tableHtml) && (tableHtml.match(/data-field="manualPrice"/g) ?? []).length === 1 && /<g-button data-field="manualPrice"/.test(tableHtml), 'không còn khối giá tay dưới bảng — data-field="manualPrice" CHỈ ở nút ✎ (con trỏ khi máy chủ báo lỗi giá tay)');
  assert.match(ts, /this\.dialog\.open<ReservationManualPriceDialogComponent, ReservationManualPriceData, ManualPriceResult>\(ReservationManualPriceDialogComponent, \{ data, autoFocus: false, panelClass: \['dialog-md'\] \}\)/, '✎ mở hộp dialog-md');
  assert.match(ts, /const next = applyManualResult\(/, 'kết quả hộp áp vào dòng qua hàm thuần');
  const dlg = code(raw(DIR, 'create', 'reservation-manual-price-dialog.component.html'));
  const dlgTs = code(raw(DIR, 'create', 'reservation-manual-price-dialog.component.ts'));
  assert.match(dlg, /<g-dialog-header [^>]*icon="price_change"/);
  assert.match(dlg, /@if \(data\.hasManual\) \{\s*<g-button type="outlined"[^>]*\(click\)="remove\(\)"/, '«Bỏ giá tay» chỉ khi dòng đang có giá tay');
  assert.match(dlg, /<g-button shape="pill" raised icon="check" \(click\)="applyPrice\(\)">/, 'Áp dụng là nút chính cuối cụm');
  assert.match(dlgTs, /applyPrice\(\): void \{\s*if \(this\.form\.invalid\) \{\s*this\.form\.markAllAsTouched\(\);\s*return;/, 'vòng 9: lỗi = validator trên ô, không đóng khi sai');
  assert.match(dlgTs, /manualPrice: \[data\.manualPrice \?\? null, \[Validators\.required, \(ctl: AbstractControl\) => \(manualPriceError\(ctl\.value, 'x'\) === 'manualPrice' \? createFieldError\('manualPrice'\) : null\)\]\]/);
  // Dòng 24: nhịp hàng ô theo khuôn form chuẩn lõi — MỘT form.body-modal + section.g-fg; mọi ct-* nằm trong .g-fg (không đứng trần ⇒ không cộng đôi margin 12 + gap).
  assert.match(dlg, /<form [^>]*class="body-modal g-w-100"[^>]*>\s*<section class="g-fg">[\s\S]*?<ct-field data-field="manualPrice"[\s\S]*?<ct-field data-field="manualPriceReason"[\s\S]*?<\/section>\s*<\/form>/, 'hộp giá tay: ô trong section.g-fg');
  assert.equal((dlg.match(/class="body-modal/g) ?? []).length, 1, 'MỘT body-modal');
  for (const [name, html] of [['create', tableHtml], ['manual', dlg]]) {
    const body = html.slice(html.indexOf('<form'), html.indexOf('</form>'));
    const outside = body.replace(/<section class="g-(?:card g-)?fg(?: [\w-]+)*"[\s\S]*?<\/section>/g, '');
    assert.ok(!/<ct-(field|select-for-api|select-for-storage|stepper|textbox|date|datetime)\b/.test(outside), name + ': không ct-* đứng trần ngoài .g-fg');
  }
  assert.ok(!/ct-numberbox/.test(tableHtml), 'không còn ô số ct-numberbox trong bảng');
  assert.ok(!/[①②③④]/.test(tableHtml), 'số khối bằng .g-badge của lõi (không ký tự khoanh)');
  assert.match(ts, /const next = planStockRows\(load\.stocks, this\.rowStates\(\)\)\.map\(\(p\) => \{\s*const row = byId\.get\(p\.roomTypeId\) \?\? this\.newRow\(p\.roomTypeId, p\.stock\);/, 'tải lại tồn GIỮ dòng cũ theo RoomTypeId');
  assert.match(ts, /for \(const gone of byId\.values\(\)\) gone\.watch\?\.unsubscribe\(\);/, 'dòng bị bỏ ⇒ huỷ nghe');
  assert.match(ts, /for \(const row of this\.rows\) row\.watch\?\.unsubscribe\(\);/, 'hộp huỷ ⇒ huỷ nghe mọi dòng');
  assert.match(ts, /lines: rowsToDraftLines\(this\.rowStates\(\), /, 'dòng lệnh = gộp bảng (rowsToDraftLines)');
  assert.match(ts, /if \(!\(await this\.validateAll\(\)\)\) return;/, 'Lưu khi còn lỗi ⇒ hiện MỌI lỗi trên ô, không gửi');
  const html = code(raw(DIR, 'create', 'reservation-create-form.component.html'));
  assert.match(html, /<ct-field data-field="rentalHour" type="toggle" \[options\]="controlOptions\.rentalHour"/, 'kiểu thuê = công tắc «Thuê theo giờ» (D10, dev 2026-12-24 — thay nhóm nút hai lựa chọn)');
  // Dòng 27: khối tùy chọn theo khuôn lõi form-toggle-field — công tắc bọc div.ct-toggle-field (thẳng hàng ô nhập); «Giữ phòng đến» CHỈ hiện khi bật Tạm giữ (#83 — decisions #106 mục 3).
  // #120 (2026-12-09): ba công tắc ba cột ở đầu khối Chọn phòng, ô phụ thuộc đứng NGAY DƯỚI công tắc của nó (công tắc không xê dịch; DOM = thứ tự Tab).
  assert.match(html, /<div class="g-grid-3" data-row="options" \[class\.g-mb-2\]="holdShown">\s*<div class="ct-toggle-field"><ct-field type="toggle" \[options\]="controlOptions\.isBreakfast" \/><\/div>\s*<div class="g-stack g-stack--sm g-min-w-0">\s*<div class="ct-toggle-field"><ct-field type="toggle" \[options\]="controlOptions\.isVisitors" \/><\/div>\s*@if \(bookingNameShown\) \{\s*<ct-field data-field="bookingName" \[options\]="controlOptions\.bookingName"[^>]*\/>\s*\}\s*<\/div>\s*<div class="g-stack g-stack--sm g-min-w-0">\s*<div class="ct-toggle-field"><ct-field type="toggle" \[options\]="controlOptions\.isHold" \/><\/div>\s*@if \(holdShown\) \{ <ct-field data-field="holdUntil" type="datetime"[^>]*\/> \}\s*<\/div>\s*<\/div>/, 'công tắc: Có bữa sáng · Khách đoàn (+ Tên đặt phòng) · Tạm giữ phòng (+ Giữ phòng đến, CHỈ khi bật — #83, decisions #106 mục 3)');
  // DEV CHỐT 2026-12-04 (decisions #105): S4 bỏ «Tự động chuyển qua FOLIO Main» khỏi form TẠO. #120: Ghi chú MỘT dòng, thẻ riêng.
  assert.match(html, /<section class="g-card g-fg pms-card-raised" data-section="note">\s*<div class="g-form-row g-form-row--1">\s*<ct-field data-field="note" \[options\]="controlOptions\.note" prefixIcon="notes" \/>\s*<\/div>\s*<\/section>/, 'Ghi chú MỘT dòng trong thẻ riêng');
  assert.ok(!/type="textarea" \[options\]="controlOptions\.note"|data-field="note"[^>]*type="textarea"/.test(html), 'Ghi chú không còn ô nhiều dòng (làm cột trái tràn đáy)');
  assert.ok(!/data-hint="hold"/.test(html), 'không còn ô chữ «chỉ để nhắc» riêng');
  // #121 (A3): #120 ĐỔI hành vi — bật Tạm giữ THÊM ô «Giữ phòng đến» ngay dưới công tắc (phần dưới xuống một hàng; thay vế «bật không thêm hàng» của #83). Còn canh: đúng MỘT khối điều kiện, trong đó chỉ có ô đó.
  assert.deepEqual([...html.matchAll(/@if \(holdShown\) \{([^{}]*)\}/g)].map((m) => /^\s*<ct-field data-field="holdUntil" [^<>]*\/>\s*$/.test(m[1])), [true], 'bật Tạm giữ chỉ thêm MỘT ô Giữ phòng đến (không hộp / hàng / chữ nào khác)');
  assert.ok(!/@if \(form\.get\('isHold'\)/.test(html), 'điều kiện ẩn / hiện đọc qua holdShown (một chỗ)');
  assert.match(ts, /holdUntil: \[null, \(ctl: AbstractControl\) => holdUntilIssue\(this\.form\?\.get\('isHold'\)\?\.value, toStamp\(ctl\.value\), liveBusinessNow\(this\.marks\) \?\? ''\)\]/, 'ô Giữ phòng đến chỉ kiểm khi Tạm giữ (#83); vòng 9: hạn đã qua = lỗi TRÊN ô (validator); ĐỔI 2026-12-04 #102 mục 5: «bây giờ» = giờ nghiệp vụ của máy chủ (A-233)');
  assert.match(ts, /private onHoldChanged\(\): void \{\s*const hold = this\.form\.get\('isHold'\)\?\.value === true;\s*if \(hold\) \{[^\n]*\}\s*const control = this\.form\.get\('holdUntil'\);\s*control\?\.setValue\(null, \{ emitEvent: false \}\);\s*control\?\.markAsUntouched\(\);/, 'tắt Tạm giữ ⇒ xoá giá trị + lỗi của ô Giữ phòng đến (ô ẩn theo holdShown — #83)');
  const toggles = [...html.matchAll(/<ct-field type="toggle"/g)].length;
  assert.equal([...html.matchAll(/<div class="ct-toggle-field[^"]*"><ct-field type="toggle"/g)].length, toggles, 'mọi công tắc bọc ct-toggle-field');
  assert.match(html, /<ct-select-for-api data-field="partnerGroupId" #groupPicker \[dataSource\]="groupApiUrl" \[filteredOptions\]="groupInitial\$"/, 'Nhóm đối tác = ô TÌM của lõi, danh sách ban đầu nạp sẵn (review #10)');
  const order = [...html.matchAll(/data-field="(\w+)"/g)].map((m) => m[1]);
  const wanted = ['rentalHour', 'stayFrom', 'timeIn', 'stayTo', 'timeOut', 'stayHours', 'partnerGroupId', 'partnerId', 'bookingStatusId', 'onlineCode', 'bookingName', 'holdUntil', 'count', 'note', 'ordererFullName', 'ordererPhone', 'ordererEmail', 'paymentId', 'depositAmount', 'depositServiceId', 'depositPaymentRef'];   // #120: Tên đặt phòng / Giữ phòng đến ở đầu khối Chọn phòng
  assert.deepEqual(order.filter((x) => wanted.includes(x)), wanted, 'thứ tự trên màn = thứ tự Tab = CREATE_FIELD_ORDER (bổ sung 2; vòng 7: Đặt cọc cuối cột phải)');
  assert.match(html, /<form [^>]*\(keydown\.enter\)="onEnter\(\$event\)"/);
  assert.match(html, /@for \(c of customerHits; track c\.id\) \{\s*<g-button [^>]*\(click\)="useCustomer\(c\); popover\.close\(\)"/, 'gợi ý hồ sơ khách — chọn ⇒ điền người đặt');
  assert.match(html, /\[class\.is-invisible\]="!customerHits\.length" \[disabled\]="!customerHits\.length"\s*\[gPopover\]="customerHitsPanel"/, 'review #8: gợi ý = bảng NỔI (g-popover lõi) mở từ nút ở đầu khối, chỗ LUÔN có ⇒ không đẩy khối');
  assert.ok(!/placeholder="base\.all"|type="select-api"/.test(html), 'form không dùng ô có chữ gợi ý «Tất cả» của ô lọc');
});

test('Tra cứu (HỢP ĐỒNG API A-146): form chọn đối tác activeOnly; nhóm nguồn khách qua SearchPartnerGroups; lưới vẫn thấy cả Ngừng; phòng-đơn đọc theo Id (GetRoom)', () => {
  for (const f of ['create/reservation-create-form.component', 'sensitive/reservation-sensitive-form.component']) {
    assert.match(code(raw(DIR, f + '.ts')), f.startsWith('create') ? /get partnerApiUrl\(\): string \{ return this\.service\.partnerSearchUrl; \}/ : /get partnerApiUrl\(\): string \{ return activeOnlyUrl\(this\.service\.partnerSearchUrl\); \}/, `${f}: ô chọn đối tác chỉ đang Sử dụng (Tạo đơn: activeOnly trong queryParams cùng partnerGroupId)`);
    assert.match(code(raw(DIR, f + '.html')), /<ct-select-for-api [^>]*\[dataSource\]="partnerApiUrl" (?:\[filteredOptions\]="partnerInitial\$"|\[queryParams\]="partnerQuery"[^>]*\[loadInitial\]="true")[^>]*placeholder="(?:base\.choose|reservation\.create\.hint\.partner)"/, `${f}: ô đối tác dùng partnerApiUrl + danh sách ban đầu (Sửa: lượt key rỗng; Tạo: nạp theo nhóm) + chữ gợi ý «Chọn»`);
    assert.ok(!/apiUrl="api\/main\/Reservation\/SearchPartners"/.test(code(raw(DIR, f + '.html'))), `${f}: không còn đường gốc (thấy cả Ngừng)`);
  }
  assert.match(code(raw(DIR, 'sensitive', 'reservation-sensitive-form.component.ts')), /this\.partnerInitial\$ = groupId \? this\.service\.partners\('', true, groupId\)\.pipe\(map\(\(res\) => partnerChoices\(/, 'hộp Đổi đối tác: danh sách ban đầu = lượt key rỗng đang Sử dụng, LỌC theo nhóm (như Tạo đơn #84 — nhóm B dev 2026-12-03)');
  assert.match(code(raw(DIR, 'reservation.component.ts')), /findSelectApi\('api\/main\/Reservation\/SearchPartners', /, 'ô lọc lưới giữ đường gốc (thấy cả đối tác Ngừng — chốt 2)');
  const svc = code(service());
  assert.match(svc, /partnerGroups\(key: string, activeOnly: boolean\)[^{]*\{\s*return this\.applyDefaultPipe\(this\.http\.get<[^>]*>>\(this\.url \+ '\/SearchPartnerGroups', this\.appCommon\.getHeaders\(\{ key, activeOnly \}\)\)\);/);
  assert.match(svc, /partners\(key: string, activeOnly: boolean, partnerGroupId\?: number \| null\)[^{]*\{[\s\S]*?this\.url \+ '\/SearchPartners', this\.appCommon\.getHeaders\(partnerSearchParams\(key, activeOnly, partnerGroupId\)\)\)\);/, 'SearchPartners gửi partnerGroupId (BE mới) khi có nhóm — qua partnerSearchParams');
  assert.match(svc, /room\(reservationRoomId: number\)[^{]*\{\s*return this\.applyDefaultPipe\(this\.http\.get<[^>]*>>\(`\$\{this\.url\}\/GetRoom\/\$\{reservationRoomId\}`\)\);/);
  const sensitive = code(raw(DIR, 'sensitive', 'reservation-sensitive-form.component.ts'));
  assert.match(sensitive, /\? service\.partnerGroups\('', true\)/, 'nhóm nguồn khách MỚI chỉ đang Sử dụng (nạp SONG SONG với đơn — static source)');
  assert.match(sensitive, /this\.groupOptions = partnerGroupChoices\(rows as ReservationPartnerGroupOption\[\]\);/);
  for (const f of ['sensitive/reservation-sensitive-form.component.ts', 'room/reservation-room-form.component.ts']) {
    const ts = code(raw(DIR, f));
    assert.match(ts, /service\.room\(data\.room\.id\)/, `${f}: đọc phòng-đơn theo Id (static source — nạp trước khi mở)`);
    assert.ok(!/this\.service\.rooms\(/.test(ts), `${f}: không quét trang 100 dòng`);
  }
  const be = controller();
  for (const ep of ['"SearchPartnerGroups"', '"GetRoom/{reservationRoomId}"']) assert.ok(be.includes(ep), `BE có ${ep} (chuỗi BE-A)`);
});

test('Hộp Sửa: thanh toán / nguồn đặt phòng đã Ngừng hiện «(Ngừng)» bị khoá; phòng-đơn: Tải lại giữ ô đã sửa; lưới phòng-đơn phân trang; số dư Folio ở bảng điều khiển (B6)', () => {
  const edit = code(raw(DIR, 'edit', 'reservation-edit-form.component.ts'));
  assert.match(edit, /this\.paymentChoices = withCurrentChoice\(this\.context\.payments, dto\.paymentId, dto\.paymentName, stopped\);/);
  assert.match(edit, /this\.bookingStatusChoices = withCurrentChoice\(this\.context\.bookingStatuses, dto\.bookingStatusId, dto\.bookingStatusName, stopped\);/);
  const editHtml = code(raw(DIR, 'edit', 'reservation-edit-form.component.html'));
  assert.match(editHtml, /<ct-select-for-storage[^>]*\[options\]="controlOptions\.paymentId" \[dataSource\]="paymentChoices"[^>]*disabledField="stopped"/);
  assert.match(editHtml, /<ct-select-for-storage[^>]*\[options\]="controlOptions\.bookingStatusId" \[dataSource\]="bookingStatusChoices"[^>]*disabledField="stopped"/);
  const room = code(raw(DIR, 'room', 'reservation-room-form.component.ts'));
  assert.match(room, /const dirty = new Set\(this\.filled \? ROOM_FIELDS\.filter\(\(n\) => this\.form\.get\(n\)!\.dirty\) : \[\]\);\s*this\.form\.patchValue\(mergeReloaded\(this\.form\.getRawValue\(\), fresh, dirty\)/, 'Tải lại không đè ngày người dùng đã sửa');
  const detail = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(detail, /return \{ reservationId: this\.data\.id, pageIndex: page, pageSize: this\.roomsPageSize, \.\.\.roomListFilter\(this\.roomFilter, this\.appliedFind\) \};/, 'phân trang thật (không cứng trang 1 / 100) + lọc chip + lọc trong cột (#114) ở máy chủ — #116: roomListFilter dùng chung với Xuất');
  assert.match(detail, /this\.service\.rooms\(params\)[\s\S]*this\.service\.priceGrid\(params\)/, 'lưới giá và dòng phòng-đơn dùng CÙNG tham số');
  assert.match(detail, /this\.knownRooms = rememberRooms\(this\.knownRooms, this\.rooms\);/);
  assert.match(detail, /exportBlocked\(this\.roomsTotal, this\.exportLimit\)/, 'Xuất xét TỔNG phòng-đơn, không chỉ trang đang hiện');
  const detailHtml = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  assert.ok(!/reservation\.room\.folio\b/.test(detailHtml), 'không còn cột Số dư Folio trong lưới — số dư phòng ở bảng điều khiển (B6)');
  assert.match(detailHtml, /<mat-paginator footer-paginator class="paginator-table" \[length\]="roomsTotal" \[pageIndex\]="roomsPage - 1" \[pageSize\]="roomsPageSize"[^>]*\(page\)="onRoomsPage\(\$event\)"/, 'phân trang lõi (vòng 5)');
  assert.match(detailHtml, /<ct-checkbox \[ngModel\]="g\.noIdDocument" \[disabled\]="noIdBusy\.has\(g\.id\)"/, '«Không có giấy tờ» khoá khi đang gửi');
});

test('Minor R4: không MatSnackBar thẳng (gSnack), không so chuỗi ẩn danh rải rác, không catch im lặng; lô: lý do không làm cũ xem trước; nhật ký lô qua RESPONSE_ADAPTER + OnPush; nhập khách cảnh báo cùng tệp', () => {
  for (const f of files().filter((x) => x.endsWith('.ts'))) {
    const ts = code(readFileSync(f, 'utf8'));
    assert.ok(!/this\.snackBar\.open\(/.test(ts), `${f}: dùng gSnack`);
    if (!f.endsWith('reservation.ui.util.ts')) assert.ok(!/ĐÃ ẨN DANH/.test(ts), `${f}: không so chuỗi ẩn danh (ordererPrefillAllowed)`);
    for (const m of ts.matchAll(/catch \{\s*\}/g)) {
      if (!/JSON\.parse/.test(ts.slice(Math.max(0, m.index - 80), m.index))) assert.fail(`${f}: catch rỗng ở ${m.index}`);   // trừ «JSON.parse lỗi ⇒ giữ câu mặc định»
    }
  }
  for (const f of ['assign/reservation-assign-form.component.ts', 'check-in/reservation-check-in-form.component.ts', 'create/reservation-create-form.component.ts', 'guest/reservation-guest-form.component.ts']) {
    const ts = code(raw(DIR, f));
    for (const m of ts.matchAll(/\} catch \{([\s\S]*?)\} finally/g)) assert.match(m[1], /reservation\.lost/, `${f}: mất phản hồi báo reservation.lost`);
  }
  assert.match(code(raw(DIR, 'detail', 'reservation-detail.component.ts')), /ordererPrefillAllowed\(this\.reservation\)/);
  // dev chốt 2026-12-03 #6 (decisions #92): ĐÃ XOÁ batch/reservation-batch-log.component (mồ côi — nhật ký lô ở tab Lịch sử của hộp đơn).
  assert.ok(!readdirSync(join(DIR, 'batch')).some((f) => f.startsWith('reservation-batch-log.')), 'thành phần nhật ký lô mồ côi đã xoá');
  const imp = code(raw(DIR, 'import-guests', 'reservation-import-guests-form.component.ts'));
  assert.match(imp, /this\.sameFileWarning = importAlreadyApplied\(APPLIED_IMPORTS, this\.data\.reservationId, this\.fileSignature\);/);
  assert.match(imp, /if \(sent\.done && sent\.saved\) \{\s*if \(this\.fileSignature\) rememberApplied\(APPLIED_IMPORTS, this\.data\.reservationId, this\.fileSignature\);/, 'chỉ ghi nhớ sau Áp dụng THÀNH CÔNG');
  const grid = code(raw(DIR, 'reservation.component.ts'));
  assert.match(grid, /override initCheckParrams\(\): boolean \{\s*(?:this\.syncKeywordBox\(\);\s*)?const checked = listQuery\(/, 'ô lọc kiểm trên bản sao, 1 ký tự không gọi API (2026-12-03: ô Tìm chung đồng bộ trước)');
  assert.ok(!/delete p\['keyword'\]|delete \(this\.params/.test(grid.replace(/clearOverdueHold[\s\S]*?\n  \}/, '')), 'không xoá chữ ở ô lọc');
});

test('Công tắc (ct-field type="toggle") hiện CHỮ, không khoá thô: ct-slide-toggle dịch khoá `<nhãn>-label` ⇒ mọi công tắc của module có khoá `<tiền tố>.<ô>-label` ở vi + en (sửa ảnh 2026-12-03)', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  const has = (obj, key) => key.split('.').reduce((o, k) => (o && typeof o === 'object' ? o[k] : undefined), obj);
  let checked = 0;
  for (const f of files().filter((x) => x.endsWith('.html'))) {
    const html = code(readFileSync(f, 'utf8'));
    const ts = code(readFileSync(f.replace(/\.html$/, '.ts'), 'utf8'));
    for (const m of html.matchAll(/<ct-field type="toggle" \[options\]="(controlOptions|[\w.]+\.options)\.(\w+)"(?![^>]*\[label\])/g)) {
      // tiền tố = vòng gán nhãn tay HOẶC tham số 2 của getAllControlOptions (hộp khách dựng lại controlOptions theo tiền tố riêng — UI-11, decisions #106 mục 6)
      const prefix = (ts.match(/options\.label = `([\w.]+)\.\$\{name\}`/) ?? ts.match(/getAllControlOptions\([^,]+,\s*'([\w.]+)'\)/) ?? [])[1] ?? 'reservation';
      const key = `${prefix}.${m[2]}-label`;
      for (const [lang, dict] of [['vi', vi], ['en', en]]) assert.equal(typeof has(dict, key), 'string', `${f}: thiếu khoá ${key} (${lang}) — công tắc sẽ hiện khoá thô`);
      checked++;
    }
  }
  assert.ok(checked >= 10, `đủ công tắc được canh (${checked})`);
});

test('Chưa chọn Nguồn khách ⇒ ẨN bảng loại phòng, hiện hộp g-empty-state yêu cầu chọn + nút đặt con trỏ vào ô Nguồn khách (dev 2026-12-03)', () => {
  const html = readFileSync(join(APP, 'features', 'main', 'reservation', 'create', 'reservation-create-form.component.html'), 'utf8');
  const box = html.indexOf('@if (!hasGroup) {');
  const table = html.indexOf('<g-simple-table');
  assert.ok(box > 0 && table > box, 'nhánh !hasGroup phải đứng TRƯỚC bảng');
  const branch = html.slice(box, table);
  assert.match(branch, /<g-empty-state[^>]*title="reservation\.create\.needGroup\.title"[^>]*\(action\)="focusGroup\(\)"/);
  assert.match(branch, /\} @else if \(rows\.length === 0\) \{/, 'bảng chỉ ở nhánh else (đã có nguồn khách)');
  const ts = readFileSync(join(APP, 'features', 'main', 'reservation', 'create', 'reservation-create-form.component.ts'), 'utf8');
  assert.match(ts, /focusGroup\(\): void \{ this\.focusField\('partnerGroupId', 0\); \}/);
  for (const lang of ['vi', 'en']) {
    const j = JSON.parse(readFileSync(join(APP, 'features', 'main', 'reservation', 'i18n', `${lang}.json`), 'utf8'));
    assert.ok(j.reservation.create.needGroup?.title && j.reservation.create.needGroup?.desc && j.reservation.create.needGroup?.action, `khoá needGroup đủ ở ${lang}`);
  }
});
