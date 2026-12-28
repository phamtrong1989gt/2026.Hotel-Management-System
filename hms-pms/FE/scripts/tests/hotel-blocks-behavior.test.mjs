// =============================================================================
// hotel-blocks-behavior.test.mjs — chạy THẬT ba khối hiển thị của màn Khách sạn (rà độc lập 28/12/2026: trước đây các chỗ này chỉ bị dò chữ hoặc chưa có test):
//   · hồ sơ (`HotelProfileComponent.build`): đơn vị, ô trống, tham số khác mặc định in đậm kèm «Mặc định …»;
//   · thân hộp (`HotelFormTabsComponent`): dấu thiếu / dấu lỗi ở tab, số ô bắt buộc còn trống;
//   · tab dọc (`HotelSideTabsComponent`): phím mũi tên / Home / End, hướng báo cho trình đọc màn hình theo bề rộng.
//   Đột biến: HOTEL_EDIT_DIR trỏ tới bản sao thư mục `features/main/hotel`. Giới hạn: không dựng Angular, không vẽ màn (`input` / `computed` / `inject` là bản giả tối thiểu); form là form thật của Angular.
// =============================================================================
import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.HOTEL_EDIT_DIR || join(APP, 'features', 'main', 'hotel');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8').replace(/\r\n/g, '\n');
const rxPath = JSON.stringify(join(ROOT, 'package.json'));
const { BehaviorSubject } = createRequire(join(ROOT, 'package.json'))('rxjs');
const vi = JSON.parse(raw('i18n', 'vi.json'));

/** Dịch như ngx-translate: tra khoá, thay `{{biến}}`; khoá không có thì trả nguyên khoá. */
const world = globalThis.__hotelBlocks = {
  screen: new BehaviorSubject({ matches: false }), queries: [],
  t: (key, params = {}) => { const text = key.split('.').reduce((o, k) => o?.[k], vi); return typeof text === 'string' ? text.replace(/\{\{\s*(\w+)\s*\}\}/g, (_m, k) => params[k]) : key; },
};

const CORE = `
const cell = (v) => { const f = () => f.v; f.v = v; return f; };
export const input = Object.assign(cell, { required: () => cell(undefined) });
export const output = () => ({ sent: [], emit(x) { this.sent.push(x); } });
export const computed = (fn) => fn; export const viewChild = () => () => undefined; export const inject = (Type) => new Type();
export const Component = () => (value) => value; export const ChangeDetectionStrategy = {};`;
const RXJS = `import { createRequire } from 'node:module'; const rx = createRequire(${rxPath})('rxjs'); export const { Observable, of, map } = rx;`;

let FormControl; let FormGroup; let Validators; let Profile; let FormTabs; let SideTabs; let DEFAULTS;
const cleanups = [];
before(async () => {
  await import('@angular/compiler');
  ({ FormControl, FormGroup, Validators } = await import('@angular/forms'));
  const stubs = {
    '@angular/core': CORE, rxjs: RXJS,
    '@angular/core/rxjs-interop': 'export const toSignal = (source, options) => { const f = () => f.v; f.v = options?.initialValue; source?.subscribe?.((v) => { f.v = v; }); return f; };',
    '@angular/cdk/layout': 'export class BreakpointObserver { observe(q) { globalThis.__hotelBlocks.queries.push(q); return globalThis.__hotelBlocks.screen; } }',
    '@angular/forms': `export { Validators } from ${JSON.stringify(import.meta.resolve('@angular/forms'))};`,
    '@ngx-translate/core': 'export class TranslateService { instant(k, p) { return globalThis.__hotelBlocks.t(k, p); } }',
    '@ui/shared.module': 'export const SharedModule = {};', '@ui/states': 'export const GSkeletonComponent = {};',
    '@ui/forms/ct-select-for-api/ct-select-for-api.component': 'export const CtSelectForApiComponent = {};', '@ui/pickers/g-image-picker/g-image-picker.component': 'export const GImagePickerComponent = {};',
  };
  const load = async (...p) => { const r = await loadTs(join(DIR, ...p), { stubs }); cleanups.push(r.cleanup); return r.mod; };
  Profile = (await load('parts', 'hotel-profile.component.ts')).HotelProfileComponent;
  FormTabs = (await load('parts', 'hotel-form-tabs.component.ts')).HotelFormTabsComponent;
  SideTabs = (await load('parts', 'hotel-side-tabs.component.ts')).HotelSideTabsComponent;
  DEFAULTS = (await load('hotel.model.ts')).HOTEL_DEFAULTS;
});
after(() => cleanups.forEach((c) => c()));

// ── Hồ sơ ────────────────────────────────────────────────────────────────────

/** Dòng của hồ sơ theo tên đọc được, vd `rows({ minutesBlock: 5 })['Ân hạn']`. Khách sạn mặc định đang dùng đúng mặc định hệ thống. */
function rows(more = {}) {
  const profile = new Profile();
  profile.hotel.v = { ...DEFAULTS, id: 1, code: 'KS01', name: 'Khách sạn 1', settingCheckInTime: '14:00', settingCheckOutTime: '12:00', ...more };
  return Object.fromEntries(profile.cards().flatMap((card) => card.rows).map((r) => [world.t(r.label), r]));
}
const seen = (r) => [r.value, r.valueClass ?? '', r.hint ?? ''];

test('hồ sơ: tham số đang bằng mặc định ⇒ chữ thường, có đơn vị, không kèm «Mặc định …»', () => {
  const r = rows();
  assert.deepEqual(seen(r['Ân hạn']), ['10 phút', '', '']);
  assert.deepEqual(seen(r['Phòng tối đa mỗi đơn']), ['100 phòng', '', '']);
  assert.deepEqual(seen(r['Đệm dọn phòng']), ['0 phút', '', ''], 'mặc định 0 vẫn hiện số 0');
  assert.deepEqual(seen(r['Đặt lại khi đóng ngày']), ['Bật', '', '']);
  assert.deepEqual(seen(r['Đền bù cần khiếu nại']), ['Tắt', '', '']);
  assert.deepEqual(seen(r['Mở lại ngày trong']), ['Không cho mở', '', '']);
});

test('hồ sơ: khác mặc định ⇒ in đậm kèm «Mặc định …», kể cả khi giá trị là 0', () => {
  const r = rows({ minutesBlock: 0, batchChunkSize: 51, resetHousekeepingOnDayClose: false, compensationRequiresComplaint: true });
  assert.deepEqual(seen(r['Ân hạn']), ['0 phút', 'g-text--strong', 'Mặc định 10 phút']);
  assert.deepEqual(seen(r['Cỡ lô xử lý hàng loạt']), ['51 mục', 'g-text--strong', 'Mặc định 50 mục']);
  assert.deepEqual(seen(r['Đặt lại khi đóng ngày']), ['Tắt', 'g-text--strong', 'Mặc định bật']);
  assert.deepEqual(seen(r['Đền bù cần khiếu nại']), ['Bật', 'g-text--strong', 'Mặc định tắt']);
});

test('hồ sơ: «Mở lại ngày» — trống là không giới hạn, 0 là không cho mở, có số thì kèm giờ', () => {
  const at = (v) => seen(rows({ reopenDayWithinHours: v })['Mở lại ngày trong']);
  assert.deepEqual(at(null), ['Không giới hạn', 'g-text--strong', 'Mặc định không cho mở']);
  assert.deepEqual(at(0), ['Không cho mở', '', '']);
  assert.deepEqual(at(24), ['24 giờ', 'g-text--strong', 'Mặc định không cho mở']);
});

test('hồ sơ: tham số trống ⇒ hiện mặc định; ô chữ trống ⇒ «Chưa nhập» mờ; phần trăm 0 và số lẻ hiện đúng', () => {
  const r = rows({ maxRoomsPerReservation: null, phone: '', companyName: 'Công ty A', bookingTerms: 'x', defaultServiceCharge: 0, defaultTaxRate: 7.5 });
  assert.deepEqual(seen(r['Phòng tối đa mỗi đơn']), ['100 phòng', '', '']);
  assert.deepEqual(seen(r[vi.hotel.phone]), ['Chưa nhập', 'g-text--muted', '']);
  assert.deepEqual(seen(r[vi.hotel.companyName]), ['Công ty A', '', '']);
  assert.deepEqual(seen(r['Điều khoản đặt phòng']), ['Đã nhập', '', ''], 'không đổ cả đoạn điều khoản ra thẻ');
  assert.deepEqual([r[vi.hotel.defaultServiceCharge].value, r[vi.hotel.defaultTaxRate].value], ['0%', '7,5%']);
  assert.equal(rows({ defaultTaxRate: null })[vi.hotel.defaultTaxRate].value, 'Chưa nhập');
});

test('hồ sơ: chưa có dữ liệu ⇒ không có thẻ nào; có dữ liệu ⇒ đủ bảy thẻ, nhãn nào cũng dịch được', () => {
  const profile = new Profile();
  profile.hotel.v = null;
  assert.deepEqual(profile.cards(), []);
  profile.hotel.v = { ...DEFAULTS, id: 1 };
  assert.equal(profile.cards().length, 7);
  for (const card of profile.cards()) for (const key of [card.title, ...card.rows.map((r) => r.label)]) assert.notEqual(world.t(key), key, key);
});

// ── Thân hộp: dấu ở tab ──────────────────────────────────────────────────────

/** Thân hộp với form thật: mã, tên, giờ nhận bắt buộc; điện thoại tối đa 3 ký tự. Trả về hàm đọc dấu của tab. */
function formTabs(values = {}) {
  const block = new FormTabs();
  const need = [Validators.required];
  const form = new FormGroup({ code: new FormControl(values.code ?? null, need), name: new FormControl(values.name ?? null, need), phone: new FormControl('', [Validators.maxLength(3)]), settingCheckInTime: new FormControl(values.time ?? '', need) });
  block.form.v = form;
  return { block, form, mark: (id) => { const m = block.tabs.find((t) => t.id === id).mark; return m ? [m.tone, m.text] : null; } };
}

test('dấu ở tab: thiếu ô bắt buộc ⇒ dấu thiếu ở ĐÚNG nhóm; điền đủ ⇒ hết dấu; số ô còn thiếu đếm trên cả form', () => {
  const { block, form, mark } = formTabs();
  assert.deepEqual([mark('general'), mark('hours'), mark('company')], [['warn', vi.hotel.markMissing], ['warn', vi.hotel.markMissing], null]);
  assert.equal(block.missing, 3);
  form.patchValue({ code: 'KS01', name: '   ' });
  assert.equal(block.missing, 2, 'toàn khoảng trắng vẫn là chưa nhập');
  form.patchValue({ name: 'A', settingCheckInTime: '14:00' });
  assert.deepEqual([mark('general'), mark('hours'), block.missing], [null, null, 0]);
});

test('dấu ở tab: ô sai chỉ tô lỗi khi đã chạm hoặc máy chủ báo; dấu lỗi thắng dấu thiếu; ô khoá không tính', () => {
  const { form, mark, block } = formTabs({ name: 'A', time: '14:00' });
  form.get('phone').setValue('0123456');
  assert.deepEqual(mark('general'), ['warn', vi.hotel.markMissing], 'chưa chạm: còn thiếu Mã, chưa tô lỗi');
  form.get('phone').markAsTouched();
  assert.deepEqual(mark('general'), ['error', vi.hotel.markInvalid]);
  form.get('phone').setValue('');
  form.get('name').setErrors({ server: 'Đã tồn tại' });
  assert.deepEqual(mark('general'), ['error', vi.hotel.markInvalid], 'lỗi máy chủ hiện ngay dù chưa chạm');
  form.get('name').setErrors(null);
  form.get('code').disable();
  assert.deepEqual([mark('general'), block.missing], [null, 0]);
});

test('danh sách tab chỉ đổi khi nội dung đổi (không dựng lại nút mỗi lượt vẽ); hộp Thêm dùng tên nhóm giờ dài hơn', () => {
  const { block, form } = formTabs();
  const first = block.tabs;
  assert.equal(block.tabs, first);
  form.patchValue({ settingCheckInTime: '14:00' });
  assert.notEqual(block.tabs, first);
  const hours = () => block.tabs.find((t) => t.id === 'hours').label;
  assert.equal(hours(), vi.hotel.group.hours);
  block.isCreate.v = true;
  assert.equal(hours(), vi.hotel.sectionHours);
});

// ── Tab dọc ──────────────────────────────────────────────────────────────────

test('phím ở tab dọc: mũi tên đi vòng hai đầu, Home / End về hai đầu; phím khác để nguyên cho trình duyệt', () => {
  const side = new SideTabs();
  const at = { focused: null };
  const tabs = ['a', 'b', 'c'].map((id) => ({ id, focus() { at.focused = id; } }));
  const press = (key, from = 0, target = tabs[from]) => { at.focused = null; let stopped = false; side.onKeys({ key, target, currentTarget: { querySelectorAll: () => tabs }, preventDefault() { stopped = true; } }); return [at.focused, stopped]; };
  assert.deepEqual([press('ArrowDown'), press('ArrowRight', 1), press('ArrowDown', 2)], [['b', true], ['c', true], ['a', true]]);
  assert.deepEqual([press('ArrowUp', 1), press('ArrowLeft', 0)], [['a', true], ['c', true]]);
  assert.deepEqual([press('Home', 2), press('End', 0)], [['a', true], ['c', true]]);
  assert.deepEqual([press('Enter'), press('Tab', 1)], [[null, false], [null, false]]);
  assert.deepEqual(press('ArrowDown', 0, {}), [null, false], 'phím bấm ngoài các tab');
  assert.deepEqual(side.pick.sent, [], 'di chuyển con trỏ chưa mở tab');
});

test('tab báo hướng theo cách đang xếp: rộng thì dọc, hẹp thì ngang; mốc bề rộng khớp với tệp kiểu', () => {
  world.queries.length = 0;
  world.screen.next({ matches: false });
  const side = new SideTabs();
  const attr = /\[attr\.aria-orientation\]="([^"]+)"/.exec(raw('parts', 'hotel-side-tabs.component.html'))?.[1];
  assert.ok(attr, 'hướng phải gắn theo trạng thái, không ghi cứng');
  const orientation = () => new Function('narrow', `return ${attr};`)(side.narrow);
  assert.equal(orientation(), 'vertical');
  world.screen.next({ matches: true });
  assert.equal(orientation(), 'horizontal');
  const media = /@media (\([^)]*\)) \{\s*\.hst \{ flex-direction: row;/.exec(raw('parts', 'hotel-side-tabs.component.scss'))?.[1];
  assert.deepEqual(world.queries, [media]);
});
