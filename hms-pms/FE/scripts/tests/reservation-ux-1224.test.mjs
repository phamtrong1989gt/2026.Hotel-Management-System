// =============================================================================
// reservation-ux-1224.test.mjs — DEV CHỐT 2026-12-24 «sửa theo review UX độc lập» (cụm A: Đặt phòng; nhóm S = vi phạm luật đã chốt, nhóm D = đề xuất duyệt mặc định).
//   HÀNH VI (hàm thuần + hộp Tạo đơn THẬT qua `_rsv-create-harness.mjs`):
//     S1  nhãn phòng chưa xếp «Chưa xếp · <loại> · <số thứ tự>» (không Id nội bộ) · tên người dùng thiếu ⇒ null (màn đặt «—»)
//     S9  panel phòng: tiêu đề đã có nút Folio ⇒ «Mở Folio phòng» không lọt vào menu · menu «⋮» chỉ còn MỘT mục ⇒ lên nút thẳng khi còn chỗ
//     S10 hộp Tạo đơn: chưa gõ gì ⇒ đóng thẳng; đã gõ (ô hoặc dòng phòng) ⇒ có hỏi «Bỏ thông tin đã nhập?»
//     D10 công tắc «Thuê theo giờ» ↔ `rentalType` (0 ngày / 1 giờ) đồng bộ hai chiều; chưa cấu hình dịch vụ giờ ⇒ công tắc tự tắt lại
//   NỐI DÂY (đọc chuỗi mã — component cần Angular): S4 `[trackBy]` đủ 8 bảng · S9 mẫu nút thẳng ở tiêu đề + panel · S10 `[canClose]` + «Huỷ» qua closeAsk ở bốn hộp ·
//     S11 dải ngữ cảnh không còn style nội tuyến, mọi bề rộng `flex` có lớp `pms-band-w-NN` ở styles.scss, hết khoá i18n trùng / sai chính tả / chữ «#id».
//   Đột biến chạy trên BẢN SAO ngoài git qua RESERVATION_FE_DIR (kết quả ghi ở báo cáo agent). Giới hạn: kiểm CHUỖI mã + hàm thuần, KHÔNG dựng giao diện thật.
//   Chạy: `node --test scripts/tests/reservation-ux-1224.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { readdirSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';
import { CONTEXT, ok, openReservationCreate } from './_rsv-create-harness.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const t = (key, p = {}) => `${key}|${Object.entries(p).map(([k, v]) => `${k}=${v}`).join(',')}`;
let u;
const cleanups = [];

before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

// ── S1 ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

test('S1: số thứ tự phòng-đơn = vị trí theo Id tăng dần trong các phòng đã biết (không lộ Id); Id lạ ⇒ null', () => {
  assert.equal(u.roomOrdinal([1024, 1021, 1022], 1024), 3);
  assert.equal(u.roomOrdinal([1024, 1021, 1022], 1021), 1);
  assert.equal(u.roomOrdinal(new Set([7, 7, 9]), '9'), 2, 'trùng Id đếm một lần; Id dạng chuỗi số vẫn khớp');
  assert.equal(u.roomOrdinal([1, 2], 99), null);
  assert.equal(u.roomOrdinal([], 1), null);
});

test('S1: nhãn «Chưa xếp · loại · số» qua khoá reservation.label.roomRef; thiếu loại / số ⇒ «—», không bao giờ «#id»', () => {
  assert.equal(u.unassignedRoomText(t, 'Deluxe', 2), 'reservation.label.roomRef|type=Deluxe,no=2');
  assert.equal(u.unassignedRoomText(t, null, 2), 'reservation.label.roomRef|type=—,no=2');
  assert.equal(u.unassignedRoomText(t, '  ', null), 'reservation.label.roomRef|type=—,no=—');
  assert.equal(u.unassignedRoomText(t, 'Suite', undefined), 'reservation.label.roomRef|type=Suite,no=—');
});

test('S1: tên người tạo / sửa lần cuối — chỉ tên hiển thị; thiếu tên ⇒ null (màn tự đặt «—»), KHÔNG «Người dùng #id»', () => {
  assert.equal(u.userText({ displayName: 'Lê Hà', id: 9 }), 'Lê Hà');
  assert.equal(u.userText({ displayName: '', id: 9 }), null);
  assert.equal(u.userText({ id: 9 }), null);
  assert.equal(u.userText(null), null);
  assert.equal(u.userText(undefined), null);
});

// ── S9 ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

test('S9: tiêu đề đã có nút Folio ⇒ panel phòng KHÔNG đẩy «Mở Folio phòng» vào menu; không có nút ở tiêu đề ⇒ vẫn ở menu', () => {
  const room = { status: 3, roomId: 11 };   // Đang ở
  const all = () => true;
  assert.ok(u.roomActionPlan(room, all).menu.includes('folio'), 'mặc định: Folio có trong menu');
  const hidden = u.roomActionPlan(room, all, () => null, { folioInHeader: true });
  assert.ok(!hidden.menu.includes('folio'), 'folioInHeader ⇒ không lặp Folio ở panel');
  assert.ok(!hidden.secondary.includes('folio') && hidden.primary !== 'folio');
  assert.deepEqual(hidden.menu.filter((op) => op !== 'folio'), u.roomActionPlan(room, all).menu.filter((op) => op !== 'folio'), 'các mục khác giữ nguyên');
});

test('S9: menu «⋮» chỉ còn MỘT mục ⇒ lên nút thẳng khi còn chỗ trong hàng; hết chỗ ⇒ ở lại menu (màn vẽ nút chỉ icon); ≥ 2 mục ⇒ không đổi', () => {
  const plan = (menu, secondary = []) => ({ primary: 'checkIn', secondary, menu, disabled: {} });
  const label = () => 'Đổi';
  const lone = u.fitPanelActions(plan(['roomType']), label);
  assert.deepEqual(lone.menu, []);
  assert.deepEqual(lone.secondary, ['roomType']);
  const full = u.fitPanelActions(plan(['roomType']), () => 'Một nhãn quá dài so với hàng nút của panel', 100);
  assert.deepEqual(full.menu, ['roomType'], 'không vừa hàng ⇒ giữ ở menu');
  const two = u.fitPanelActions(plan(['roomType', 'noShow']), label);
  assert.deepEqual(two.menu, ['roomType', 'noShow'], 'hai mục ⇒ vẫn menu');
});

test('S9 (nối dây): tiêu đề «⋮» một mục ⇒ nút thẳng (headerMenuCount === 1); panel: menu một mục ⇒ nút icon, nhiều mục ⇒ ⋮; panel truyền folioInHeader theo quyền Folio của tiêu đề', () => {
  const html = raw(DIR, 'detail', 'reservation-detail.component.html');
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(html, /@if \(headerMenuCount === 1\) \{[\s\S]*?\} @else if \(headerMenuCount > 1\) \{[\s\S]*?matMenuTriggerFor="rvHeaderMenu"|@if \(headerMenuCount === 1\) \{[\s\S]*?\} @else if \(headerMenuCount > 1\) \{[\s\S]*?\[matMenuTriggerFor\]="rvHeaderMenu"/);
  assert.match(ts, /get headerMenuCount\(\): number \{ return this\.headerActions\.filter\(\(a\) => a\.out === false && a\.show !== false\)\.length; \}/);
  assert.match(html, /@if \(plan\.menu\.length === 1\) \{[\s\S]*?\} @else if \(plan\.menu\.length\) \{/);
  assert.match(ts, /roomActionPlan\(room, can, [^\n]*\{ folioInHeader: this\.folioAllowed \}\)/);
});

// ── S10 ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

test('S10: hộp Tạo đơn — chưa gõ gì ⇒ không hỏi (đóng thẳng); đã gõ vào ô hoặc dòng phòng ⇒ coi là có thông tin chưa lưu', async () => {
  const { comp } = openReservationCreate();
  assert.equal(comp.hasUnsavedInput(), false, 'mới mở: các giá trị nạp sẵn KHÔNG làm form «bẩn»');
  assert.equal(await comp.confirmClose(), true, 'chưa sửa ⇒ cho đóng ngay, không hộp hỏi');
  comp.form.get('ordererFullName').markAsDirty();
  assert.equal(comp.hasUnsavedInput(), true, 'đã gõ họ tên ⇒ có thông tin chưa lưu');
  await assert.rejects(() => comp.confirmClose(), 'đã sửa ⇒ đi qua hộp hỏi «Bỏ thông tin đã nhập?» (harness không có hộp thật ⇒ ném lỗi — chứng cứ nhánh hỏi được gọi)');
});

test('S10: dòng phòng (số phòng) đã sửa cũng tính là thông tin chưa lưu', () => {
  const { comp } = openReservationCreate();
  assert.ok(comp.rows.length > 0, 'harness có tồn phòng ⇒ có dòng');
  assert.equal(comp.hasUnsavedInput(), false);
  comp.rows[0].form.markAsDirty();
  assert.equal(comp.hasUnsavedInput(), true);
});

test('S10 (nối dây): bốn hộp Tạo đơn · Sửa đơn · Thêm phòng · Khách mới đều có [canClose]="confirmClose" ở tiêu đề và nút «Huỷ / Đóng» ở chân qua closeAsk(); lớp nền hỏi chung một chỗ', () => {
  for (const [folder, file] of [['create', 'reservation-create-form'], ['edit', 'reservation-edit-form'], ['room', 'reservation-room-form'], ['guest', 'reservation-guest-form']]) {
    const html = raw(DIR, folder, `${file}.component.html`);
    assert.match(html, /<g-dialog-header\b[^>]*\[canClose\]="confirmClose"/, `${file}: tiêu đề thiếu [canClose]`);
    assert.match(html, /\(click\)="closeAsk\(\)"/, `${file}: nút Huỷ / Đóng ở chân không qua closeAsk()`);
  }
  const base = code(raw(DIR, 'reservation.write-base.ts'));
  assert.match(base, /readonly confirmClose = async \(\): Promise<boolean> => !this\.hasUnsavedInput\(\) \|\| await askDiscardInput\(this\.dialog, this\.translate\);/);
  assert.match(base, /protected hasUnsavedInput\(\): boolean \{ return !!this\.form\?\.dirty; \}/);
  const discard = code(raw(DIR, 'reservation.discard.ts'));
  assert.match(discard, /confirmDiscard\(dialog, translate, \{[^}]*discardTitle[^}]*discardMessage[^}]*discardOk/s);
});

// ── D10 ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

test('D10: công tắc «Thuê theo giờ» bật ⇒ rentalType = 1 (giờ); tắt ⇒ 0 (ngày); mặc định tắt (thuê ngày)', () => {
  const { comp } = openReservationCreate();
  assert.equal(comp.form.get('rentalHour').value, false, 'mặc định tắt');
  assert.equal(comp.form.get('rentalType').value, 0, 'mặc định thuê ngày');
  comp.form.get('rentalHour').setValue(true);
  assert.equal(comp.form.get('rentalType').value, 1, 'bật ⇒ thuê giờ');
  comp.form.get('rentalHour').setValue(false);
  assert.equal(comp.form.get('rentalType').value, 0, 'tắt ⇒ thuê ngày');
});

test('D10: chưa gán dịch vụ giờ ⇒ bật công tắc bị trả lại thuê ngày + công tắc tự TẮT (giá trị gửi máy chủ không đổi)', () => {
  const { comp } = openReservationCreate((w) => { w.contextAnswer = ok({ ...CONTEXT, hasRoomHourBinding: false }); });
  comp.form.get('rentalHour').setValue(true);
  assert.equal(comp.form.get('rentalType').value, 0, 'bị khoá ⇒ về thuê ngày');
  assert.equal(comp.form.get('rentalHour').value, false, 'công tắc tắt lại');
});

// ── S4 ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

test('S4: bảng có ô nhập / công tắc / ô tick đều có [trackBy] theo khoá ổn định (đổi trang / xoá dòng không ghi nhầm dòng)', () => {
  const need = [
    ['batch', 'reservation-batch-form.component', ['trackSelected', 'trackLine', 'trackPreview']],
    ['batch', 'reservation-batch-result.component', ['trackItem']],
    ['cancel', 'reservation-cancel-form.component', ['trackBill']],
    ['check-in', 'reservation-check-in-form.component', ['trackGuest']],
    ['check-out', 'reservation-check-out-form.component', ['trackBill']],
    ['detail', 'reservation-price-save.component', ['trackChange']],
  ];
  for (const [folder, file, names] of need) {
    const html = raw(DIR, folder, `${file}.html`);
    const ts = code(raw(DIR, folder, `${file}.ts`));
    for (const name of names) {
      assert.match(html, new RegExp(`\\[trackBy\\]="${name}"`), `${file}.html thiếu [trackBy]="${name}"`);
      assert.match(ts, new RegExp(`${name}\\b`), `${file}.ts thiếu hàm ${name}`);
    }
  }
  const tables = (html) => [...html.matchAll(/<g-simple-table\b[^>]*>/g)].map((m) => m[0]);
  for (const [folder, file, n] of [['batch', 'reservation-batch-form.component', 3], ['batch', 'reservation-batch-result.component', 1], ['cancel', 'reservation-cancel-form.component', 1], ['check-in', 'reservation-check-in-form.component', 1], ['check-out', 'reservation-check-out-form.component', 1], ['detail', 'reservation-price-save.component', 1]]) {
    const all = tables(raw(DIR, folder, `${file}.html`));
    assert.ok(all.length >= n, `${file}: kỳ vọng ≥ ${n} bảng, thấy ${all.length}`);
    assert.ok(all.every((tag) => /\[trackBy\]=/.test(tag)), `${file}: có g-simple-table thiếu [trackBy]`);
  }
});

test('S4: dòng thêm / bớt của «Thêm nhiều phòng» có khoá riêng (uid) — xoá dòng giữa không làm lệch khoá các dòng sau', () => {
  const ts = code(raw(DIR, 'batch', 'reservation-batch-form.component.ts'));
  assert.match(ts, /lineUids/);
  assert.match(ts, /key: this\.lineUids\[i\]/, 'khoá dòng lấy từ uid, không từ chỉ số mảng');
  assert.match(ts, /removeLineOf[\s\S]{0,200}?findIndex|indexOf/, 'xoá theo uid → tìm lại chỉ số');
});

test('S4: bảng dòng phòng (Tạo đơn) và bảng xem trước (Thêm nhiều phòng) có viền nhẹ pms-table-bordered', () => {
  assert.match(raw(DIR, 'create', 'reservation-create-form.component.html'), /<g-simple-table\b[^>]*class="[^"]*pms-table-bordered/);
  assert.match(raw(DIR, 'batch', 'reservation-batch-form.component.html'), /class="[^"]*pms-table-bordered/);
});

// ── S11 ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

test('S11: dải ngữ cảnh KHÔNG còn style nội tuyến; mọi bề rộng flex thập phân đang dùng (bandCell({ flex })) đều có lớp pms-band-w-NN trong styles.scss; hàng perRow dùng pms-band-cols-N', () => {
  const band = raw(DIR, 'context-band', 'reservation-context-band.component.ts');
  assert.ok(!/\[style\./.test(band) && !/style="/.test(band), 'dải ngữ cảnh còn style nội tuyến');
  assert.match(band, /\[ngClass\]="rowClass\(row\)"/);
  assert.match(band, /\[ngClass\]="weightClass\(cell\)"/);
  assert.match(code(band), /pms-band-cols-\$\{this\.perRow\}/);
  const styles = readFileSync(join(ROOT, 'src', 'styles.scss'), 'utf8');
  const flexes = new Set();
  for (const file of ['reservation.band.util.ts']) for (const m of raw(DIR, file).matchAll(/flex: *(\d+\.\d+)/g)) flexes.add(m[1]);
  for (const folder of ['auto-assign', 'cancel', 'check-out', 'edit', 'guest', 'import-guests', 'move', 'room']) {
    for (const f of readdir(join(DIR, folder))) for (const m of raw(DIR, folder, f).matchAll(/flex: *(\d+\.\d+)/g)) flexes.add(m[1]);
  }
  assert.ok(flexes.size > 0, 'không thấy flex nào — mẫu dò hỏng?');
  for (const v of flexes) {
    const nn = Math.round(Number(v) * 100);
    assert.match(styles, new RegExp(`\\.pms-band-w-${nn}\\b`), `bề rộng flex ${v} chưa có lớp .pms-band-w-${nn} trong styles.scss`);
  }
  for (let n = 1; n <= 6; n++) assert.match(styles, new RegExp(`\\.pms-band-cols-${n}\\b`));
  for (const folder of ['auto-assign', 'cancel', 'check-out', 'edit', 'guest', 'import-guests', 'move', 'room']) {
    for (const f of readdir(join(DIR, folder))) for (const m of raw(DIR, folder, f).matchAll(/perRow *[:=] *(\d+)/g)) assert.ok(Number(m[1]) >= 1 && Number(m[1]) <= 6, `perRow ${m[1]} ngoài 1–6 (không có lớp pms-band-cols-${m[1]})`);
  }
});

test('S11: i18n — không còn khoá trùng (checkIn.vs.late · checkOut.vs.early), không chữ «#id» / «số {{id}}» / «Người dùng #», đúng chính tả «Huỷ / Xoá», vi / en cùng bộ khoá', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json')).reservation;
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json')).reservation;
  assert.equal(vi.checkIn.vs.late, undefined);
  assert.equal(vi.checkOut.vs.early, undefined);
  const text = JSON.stringify(vi);
  assert.ok(!/[Hh]ủy|[Xx]óa/.test(text), 'còn «hủy» / «xóa» trong vi.json (chuẩn «huỷ» / «xoá»)');
  assert.ok(!/#\{\{/.test(text), 'còn «#{{id}}» trong vi.json');
  assert.ok(!/giao dịch \{\{tx\}\}/.test(text), 'còn «(giao dịch {{tx}})»');
  assert.ok(!/Loại phòng #|Người dùng #|Hồ sơ khách số/.test(text), 'còn nhãn lộ Id');
  const leaves = (obj, p = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${p}${k}.`) : [`${p}${k}`])).sort();
  assert.deepEqual(leaves(en), leaves(vi), 'vi / en lệch khoá');
  assert.ok(!/\u20ab/.test(text), 'còn ký hiệu «₫» (chuẩn «đ»)');
});

function readdir(dir) {
  return readdirSync(dir).filter((f) => /\.(ts|html)$/.test(f) && !/\.test\./.test(f));
}
