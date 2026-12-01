// =============================================================================
// reservation-wiring.test.mjs — canh NỐI DÂY của module Đặt phòng (#28 đợt 1): service ⇔ ReservationController, tham số lọc ⇔ ReservationSearchPagedCommand (lessons #23), thân lệnh ⇔ Command BE (lessons #13),
//   lệnh ghi đi qua sendWithIntent (lessons #22), dừng sau await bằng mustStop (lessons #25), route `reservation`, quyền, i18n vi / en cùng khoá, KHÔNG nút / lối vào của đợt 2–4, không SCSS riêng.
//   Giới hạn nói thẳng: đọc chuỗi mã nguồn, KHÔNG dựng component / gọi BE. Đột biến thử trên BẢN SAO: `RESERVATION_WIRING_DIR`, `RESERVATION_WIRING_ROUTES`.
//   Chạy: `node --test scripts/tests/reservation-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync } from 'node:fs';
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

test('Service: mọi đường dẫn có thật ở ReservationController; lệnh ghi qua mutation pipe', () => {
  const svc = code(service());
  const paths = [...svc.matchAll(/this\.url \+ '\/(\w+)'|`\$\{this\.url\}\/(\w+)/g)].map((m) => m[1] || m[2]);
  assert.ok(paths.length >= 10, 'đủ lời gọi');
  const be = controller();
  for (const p of paths) assert.ok(be.includes(`"${p}"`) || be.includes(`"${p}/`), `BE có endpoint ${p}`);
  for (const post of ['AssignRoom', 'CheckIn']) {
    const at = svc.indexOf(`'/${post}'`);
    assert.ok(at > 0 && svc.lastIndexOf('applyMutationPipe', at) > svc.lastIndexOf('applyDefaultPipe', at), `${post} qua applyMutationPipe`);
  }
});

test('Lọc: khoá param của cột đối chiếu ReservationSearchPagedCommand (lessons #23)', () => {
  const be = props(raw(BE, 'Application', 'Command', 'ReservationSearchPagedCommand.cs'));
  const ts = code(raw(DIR, 'reservation.component.ts'));
  for (const key of ['keyword', 'partnerId', 'arrival', 'departure']) {
    assert.ok(ts.includes(`'${key}'`) || ts.includes(`param: '${key}'`), `FE dùng khoá ${key}`);
  }
  for (const key of ['keyword', 'partnerId', 'arrivalFrom', 'arrivalTo', 'departureFrom', 'departureTo', 'onlyOverdueHold', 'status']) assert.ok(be.includes(key), `Command BE có ${key}`);
});

test('Thân lệnh: tên trường FE trùng và PHỦ HẾT thuộc tính Command BE (client bỏ trường không đổi cờ — lessons #13)', () => {
  const model = raw(DIR, 'reservation.model.ts');
  for (const [iface, cs] of [['AssignRoomPayload', 'AssignRoomCommand'], ['CheckInPayload', 'CheckInCommand']]) {
    const fe = [...model.match(new RegExp(`interface ${iface} \\{([^}]*)\\}`))[1].matchAll(/(\w+):/g)].map((m) => m[1]).sort();
    assert.deepEqual(fe, props(raw(BE, 'Application', 'Command', `${cs}.cs`)).sort(), `${iface} ⇔ ${cs}`);
  }
});

test('Mọi lệnh ghi đi qua sendWithIntent + dừng sau await bằng mustStop; không tự sinh RequestId', () => {
  for (const f of ['assign/reservation-assign-form.component.ts', 'check-in/reservation-check-in-form.component.ts', 'create/reservation-create-form.component.ts', 'guest/reservation-guest-form.component.ts']) {
    const ts = code(raw(DIR, f));
    assert.ok(/sendWithIntent\(/.test(ts), `${f} dùng sendWithIntent`);
    assert.ok(/await sendWithIntent\([^\n]*\n[^\n]*mustStop\([^\n]*UNSAVED_CHANGES_DIALOG_ID/.test(ts), `${f} dừng NGAY sau await lệnh ghi`);
    assert.ok(!/crypto\.randomUUID|Math\.random|uuid/i.test(ts), `${f} không tự sinh mã`);
    assert.ok(/dupAccepted\(/.test(ts), `${f} chỉ coi ERR-DUP là thành công khi dupAccepted (isSameDuplicate)`);
    assert.ok(!/kind === 'ok' \|\| kind === 'dup'/.test(ts), `${f} không coi ERR-DUP là thành công vô điều kiện`);
    assert.ok(/onContextChanged/.test(ts), `${f} xử lý đổi khách sạn`);
  }
});

test('Route `reservation` + quyền khớp script sso-095', () => {
  const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
  assert.ok(/path:\s*'reservation'/.test(routes) && routes.includes('ReservationComponent'));
  const model = raw(DIR, 'reservation.model.ts');
  const roles = [...model.match(/RESERVATION_ROLE_ACTIONS = \[([^\]]*)\]/)[1].matchAll(/'(\w+)'/g)].map((m) => m[1]).sort();
  const sql = readFileSync(join(ROOT, '..', 'scripts', 'sql', '2026-11-29_sso-095_reservation.sql'), 'utf8');
  const actions = [...sql.matchAll(/\(N'Reservation', N'(\w+)'/g)].map((m) => m[1]).sort();
  assert.deepEqual(roles, actions);
});

test('Đợt 2–4: KHÔNG nút / lối vào sửa đơn, đổi phòng, check-out, huỷ, hoàn tác, hàng loạt, nhập file; không SCSS riêng', () => {
  const all = files().map((f) => code(readFileSync(f, 'utf8'))).join('\n');
  for (const word of ['ChangeRoom', 'CheckOut(', 'NoShow(', 'UndoCheck', 'UndoCancel', 'BatchAction', 'selectionEnabled', 'importFile']) assert.ok(!all.includes(word), `không có ${word}`);
  assert.equal(walk(DIR).filter((f) => /\.s?css$/.test(f)).length, 0, 'không SCSS riêng');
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
