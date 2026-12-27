// =============================================================================
// catalog-config-ux-2026-12-24.test.mjs — canh các sửa của đợt «review UX 2026-12-24» cho cụm DANH MỤC + CẤU HÌNH PMS (Hotel, RoomType, Room, Floor, Zone, Service, ServiceType,
//   PaymentMethod, TaxAndServiceCharge, TicketPrice*, ShiftDefinition, GuestClass, Partner, PartnerGroup, HotelServiceBinding, Notification*, DeclarationSetting, EInvoice*).
//   Chỉ FE (không đổi nghiệp vụ / BE). Nhóm theo mã mục review:
//   S5a  Tham số thông báo: kiểm chéo thử lại nằm ở validator của BỐN ô (cùng đỏ + câu), không dải dưới thẻ, nút Lưu không xám theo lỗi (CHẠY THẬT trên FormGroup của Angular).
//   S5b  Hộp «Xác nhận và chạy» (Phòng hàng loạt) / «Tiếp tục» (Dịch vụ đổi thuế, phí): nút không xám theo lỗi nhập; bấm ⇒ hiện lỗi + nhảy tới ô; chỉ khoá CÓ CHỦ Ý kèm tooltip; ô tích → công tắc.
//   S9/D13  «Lịch sử» là nút thẳng; trạng thái «Sử dụng / Ngừng sử dụng»; Ngày tạo / Ngày sửa ẩn; Tên không width / wrap; Mã ghim.   S4  trackBy + NOFIELD-OK + g-simple-table.
//   S7  ô lọc nạp sẵn (Floor / Room / Service) + hàm thuần của Phòng.   S10/S1/S11  câu chữ i18n.
//   Cách làm: đọc mã nguồn bằng regex (bỏ chú thích) + CHẠY THẬT thân các hàm trích từ component trên FormGroup thật; hàm thuần nạp bằng `_ts-loader`.
//   Đột biến thử trên BẢN SAO: đặt `CATALOG_UX_MAIN` trỏ tới bản sao thư mục `features/main` đã bị phá ⇒ test PHẢI đỏ (kết quả ghi ở _session/decisions.md các module).
//   Chạy: `node --test scripts/tests/catalog-config-ux-2026-12-24.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import ts from 'typescript';
import { APP, loadTs } from './_ts-loader.mjs';

const MAIN = process.env.CATALOG_UX_MAIN || join(APP, 'features', 'main');
const readRaw = (...p) => readFileSync(join(MAIN, ...p), 'utf8').replace(/\r\n/g, '\n');
/** Chỉ MÃ: bỏ chú thích khối, dòng và HTML. */
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readRaw(...p));

const LISTS = [
  'einvoice-tax-rate-map', 'floor', 'guest-class', 'notification-rule', 'notification-template', 'partner-group', 'partner', 'payment-method',
  'room-type', 'room', 'service-type', 'service', 'shift-definition', 'tax-and-service-charge', 'zone',
];
const MODULES = [
  'hotel', 'room-type', 'room', 'floor', 'zone', 'service', 'service-type', 'payment-method', 'tax-and-service-charge', 'ticket-price-for-day', 'ticket-price-for-hour',
  'ticket-price-early-late', 'shift-definition', 'guest-class', 'partner', 'partner-group', 'hotel-service-binding', 'notification-rule', 'notification-setting',
  'notification-template', 'declaration-setting', 'einvoice-provider', 'einvoice-tax-rate-map',
];

const cleanups = [];
let FormGroup; let FormControl; let Validators;
let roomUtil; let notiUtil; let notiModel; let servicePayload;

before(async () => {
  await import('@angular/compiler');   // @angular/forms (bản biên dịch một phần) cần trình biên dịch JIT khi nạp trong node
  ({ FormGroup, FormControl, Validators } = await import('@angular/forms'));
  const r = await loadTs(join(MAIN, 'room', 'room.util.ts'));
  const nu = await loadTs(join(MAIN, 'notification-setting', 'notification-setting.util.ts'));
  const nm = await loadTs(join(MAIN, 'notification-setting', 'notification-setting.model.ts'));
  const sp = await loadTs(join(MAIN, 'service', 'service-payload.util.ts'));
  roomUtil = r.mod; notiUtil = nu.mod; notiModel = nm.mod; servicePayload = sp.mod;
  cleanups.push(r.cleanup, nu.cleanup, nm.cleanup, sp.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

/** Trích nguyên văn một thành viên của lớp (từ dòng khai báo đến dấu đóng cùng cấp), biên dịch thành lớp chạy được với `deps`. */
function harnessOf(file, patterns, deps) {
  const source = readRaw(...file);
  const parts = patterns.map((p) => {
    const found = p.exec(source)?.[0];
    assert.ok(found, `không trích được ${p} từ ${file.join('/')}`);
    return found;
  });
  const js = ts.transpileModule(`class Harness {\n${parts.join('\n\n')}\n}`, { compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.ESNext } }).outputText;
  return new Function(...Object.keys(deps), `${js}\nreturn Harness;`)(...Object.values(deps));
}

// ── S9 · D13 · S11 · S4 · S1 · S10: đọc mã ─────────────────────────────────────────────────────────────────────────────────────

test('S9: «Lịch sử» ở dòng là NÚT THẲNG (`{ ...this.historyRowAction, out: true }`), không còn menu «⋮» một mục — 15 danh sách (Khách sạn là trang hồ sơ từ 2026-12-27, không có lưới)', () => {
  for (const m of LISTS) {
    const list = read(m, `${m}.component.ts`);
    assert.match(list, /\{ \.\.\.this\.historyRowAction, out: true \}/, m);
    assert.ok(!/[^.]this\.historyRowAction,/.test(list), `${m}: còn historyRowAction trần (menu «⋮» một mục)`);
  }
});

test('D13: trạng thái danh mục dùng «Sử dụng / Ngừng sử dụng» (không «Hoạt động» / «Đang dùng»); Ngày tạo / Ngày sửa ẩn mặc định', () => {
  const statusLists = ['floor', 'guest-class', 'partner', 'partner-group', 'payment-method', 'room-type', 'room', 'service-type', 'service', 'tax-and-service-charge', 'zone'];
  for (const m of statusLists) {
    const list = read(m, `${m}.component.ts`);
    assert.ok(!list.includes("cellStatus('active')"), `${m}: còn cellStatus('active') («Hoạt động / Ngừng»)`);
    assert.match(list, /col\('status', \{ cell: cellBoolPillPreset\('inUse', 'success', 'muted'\), find: findBool\(\) \}\)/, m);
  }
  for (const m of ['notification-rule', 'notification-template', 'shift-definition']) assert.match(read(m, `${m}.component.ts`), /cellBoolPillPreset\('inUse', 'success', 'muted'\)/, m);
  for (const m of [...statusLists, 'notification-rule', 'notification-template', 'shift-definition', 'einvoice-tax-rate-map']) {
    const list = read(m, `${m}.component.ts`);
    for (const key of ['createdDate', 'updatedDate']) {
      const col = new RegExp(`col\\('${key}', \\{[^\\n]*`).exec(list)?.[0];
      assert.ok(col === undefined || /hidden: true/.test(col), `${m}.${key} phải ẩn mặc định`);
    }
  }
});

test('S9: cột Tên không width / wrap (chỉ Ghi chú được xuống dòng); Mã ghim (sticky) đứng trước Thứ tự', () => {
  for (const m of ['floor', 'guest-class', 'partner', 'partner-group', 'payment-method', 'room-type', 'service-type', 'zone', 'notification-template']) {
    const list = read(m, `${m}.component.ts`);
    assert.ok(!/col\('name', \{[^\n]*(width|wrap):/.test(list), `${m}: cột Tên còn width / wrap`);
    assert.match(list, /col\('code', \{[^\n]*sticky: true/, `${m}: Mã phải ghim`);
    const at = (needle) => list.indexOf(needle);
    if (at("col('order'") >= 0) assert.ok(at("col('code'") < at("col('order'"), `${m}: Mã phải đứng trước Thứ tự`);
  }
  const floor = read('floor', 'floor.component.ts');
  assert.ok(floor.indexOf("col('name'") < floor.indexOf("col('zoneName'") && floor.indexOf("col('zoneName'") < floor.indexOf("col('order'"), 'Floor: Tên → Khu vực → Thứ tự');
});

test('D13: Phòng hiện tối đa 8 cột dữ liệu mặc định', () => {
  const list = read('room', 'room.component.ts');
  const visible = [...list.matchAll(/^ {4}col\('(\w+)', \{([^\n]*)\}\),?/gm)].filter((m) => !/hidden: true/.test(m[2])).map((m) => m[1]);
  assert.ok(visible.length <= 8, `${visible.length} cột: ${visible.join(', ')}`);
});

test('S9: Phân bổ dịch vụ theo khách sạn mở hộp Gán khi bấm đúp một dòng', () => {
  assert.match(readRaw('hotel-service-binding', 'hotel-service-binding.component.html'), /\(rowDblClick\)="openEditDialogLocal\(\$event\)"/);
});

test('S4: bảng nhập / danh sách trong hộp truyền [trackBy] (g-simple-table mặc định theo số thứ tự ⇒ phân trang ghi nhầm dòng); partner-duplicate không còn <table> tay', () => {
  const files = [
    ['room', 'blocks', 'room-connection-block.component.html'], ['room', 'blocks', 'room-note-block.component.html'], ['room', 'bulk', 'room-bulk.component.html'],
    ['room', 'range', 'room-range.component.html'], ['ticket-price-for-day', 'copy', 'ticket-price-for-day-copy.component.html'],
    ['einvoice-tax-rate-map', 'einvoice-tax-rate-map.component.html'], ['partner', 'duplicate', 'partner-duplicate.component.html'],
  ];
  for (const f of files) {
    const html = read(...f);
    const tables = html.match(/<g-simple-table\b[^>]*>/g) ?? [];
    assert.ok(tables.length > 0, f.join('/'));
    for (const tag of tables) assert.match(tag, /\[trackBy\]="\w+"/, `${f.join('/')}: ${tag.slice(0, 80)}`);
  }
  const dup = read('partner', 'duplicate', 'partner-duplicate.component.html');
  assert.ok(!/<table\b/.test(dup), 'partner-duplicate không còn <table>');
  assert.match(dup, /<g-simple-table [^>]*\bdense\b/);
});

test('S4: mọi g-note--error trong hộp Sửa có NOFIELD-OK (≤ 3 dòng trước hộp hoặc trước @if bao nó)', () => {
  for (const f of [['shift-definition', 'edit', 'shift-definition-edit.component.html'], ['notification-rule', 'edit', 'notification-rule-edit.component.html'],
    ['notification-template', 'edit', 'notification-template-edit.component.html'], ['einvoice-tax-rate-map', 'edit', 'einvoice-tax-rate-map-edit.component.html']]) {
    const lines = readRaw(...f).split('\n');
    lines.forEach((line, i) => {
      if (!/g-note--error/.test(line)) return;
      assert.match(lines.slice(Math.max(0, i - 4), i).join('\n'), /NOFIELD-OK:[ \t]*[^\s-]/, `${f.join('/')}:${i + 1}`);
    });
  }
});

test('S11: chính tả «xoá / Xoá / Huỷ» trong i18n vi của cụm (không «xóa / Xóa / hủy / Hủy»)', () => {
  for (const m of MODULES) {
    const file = join('i18n', 'vi.json');
    if (!existsSync(join(MAIN, m, file))) continue;
    const text = readRaw(m, file);
    assert.ok(!/[Xx]óa|[Hh]ủy/.test(text), `${m}/i18n/vi.json còn «xóa / hủy»`);
  }
});

test('S10: câu chặn xoá nói rõ «Hãy ngừng sử dụng thay vì xoá» (10 danh mục) và nêu LOẠI bản ghi đang dùng (5 hộp có nhãn bảng tham chiếu)', () => {
  for (const m of ['room-type', 'floor', 'zone', 'payment-method', 'guest-class', 'partner-group', 'notification-template', 'room', 'service', 'service-type']) {
    const vi = JSON.parse(readRaw(m, 'i18n', 'vi.json'))[m];
    const en = JSON.parse(readRaw(m, 'i18n', 'en.json'))[m];
    assert.match(vi.deleteBlocked, /Hãy ngừng sử dụng thay vì xoá/, m);
    assert.match(en.deleteBlocked, /Stop using it instead of deleting/, m);
  }
  for (const m of ['room-type', 'floor', 'zone', 'payment-method', 'guest-class']) {
    const vi = JSON.parse(readRaw(m, 'i18n', 'vi.json'))[m];
    assert.match(vi.deleteBlockedBy, /\{\{tables\}\}[\s\S]*Hãy ngừng sử dụng thay vì xoá/, m);
    const edit = read(m, 'edit', `${m}-edit.component.ts`);
    assert.match(edit, /this\.refConfirm\.deleteGate\(\{ countApi: \(\) => this\.service\.countReferences\(id\)\.pipe\(tap\(/, m);
    assert.match(edit, new RegExp(`return gate\\.ok \\|\\| !blockedBy \\? gate : \\{ \\.\\.\\.gate, message: this\\.translate\\.instant\\('${m}\\.deleteBlockedBy', \\{ tables: blockedBy \\}\\) \\};`), m);
    assert.match(edit, /private blockingTablesOf\(res: unknown\): string \{[\s\S]*?readCountResponse\(res, this\.responseAdapter, ''\)/, m);
  }
  const tax = JSON.parse(readRaw('tax-and-service-charge', 'i18n', 'vi.json'))['tax-and-service-charge'];
  assert.match(JSON.stringify(tax), /ở phần «Thuế và phí dịch vụ mặc định» của hộp Khách sạn/);
  assert.ok(!/tab «Thông tin chung»/.test(readRaw('tax-and-service-charge', 'i18n', 'vi.json')));
});

test('S1: chữ trên màn theo nhãn đã chốt (Quá thời gian · No-show · Thường · không mã kỹ thuật · không cột «Hỗ trợ thử kết nối»)', () => {
  assert.match(readRaw('hotel', 'i18n', 'vi.json'), /«Quá thời gian»/);
  assert.ok(!/QUA_THOI_GIAN/.test(readRaw('hotel', 'i18n', 'vi.json')));
  const binding = readRaw('hotel-service-binding', 'i18n', 'vi.json');
  assert.ok(!/NoShow|chế độ Normal|Giao dịch Discount|loại dịch vụ Payment/.test(binding), 'còn tên kỹ thuật trong câu hướng dẫn của Phân bổ dịch vụ');
  assert.match(binding, /No-show/);
  assert.match(readRaw('declaration-setting', 'i18n', 'vi.json'), /Giá trị mặc định chỉ để tham khảo, hãy đối chiếu quy định hiện hành/);
  const tpl = readRaw('notification-template', 'edit', 'notification-template-edit.component.html');
  assert.match(tpl, /\[matTooltip\]="tokenOf\(variable\.name\)"/);
  assert.match(tpl, /\{\{ variable\.meaning \}\}/);
  const prov = readRaw('einvoice-provider', 'einvoice-provider.component.html') + readRaw('einvoice-provider', 'einvoice-provider.component.ts');
  assert.ok(!/supportsConnectionTest/.test(prov), 'bỏ cột «Hỗ trợ thử kết nối»');
});

test('i18n: vi và en của cả cụm cùng bộ khoá lá (kể cả các khoá thêm 2026-12-24)', () => {
  const leaves = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? leaves(v, `${p}${k}.`) : [`${p}${k}`])).sort();
  for (const m of MODULES) {
    if (!existsSync(join(MAIN, m, 'i18n', 'vi.json'))) continue;
    assert.deepEqual(leaves(JSON.parse(readRaw(m, 'i18n', 'vi.json'))), leaves(JSON.parse(readRaw(m, 'i18n', 'en.json'))), m);
  }
  const room = JSON.parse(readRaw('room', 'i18n', 'vi.json')).room.bulk;
  for (const k of ['ackRequired', 'lockLoading', 'lockFailed', 'lockAllBlocked']) assert.ok(room[k], `room.bulk.${k}`);
});

// ── S7: ô lọc nạp sẵn ──────────────────────────────────────────────────────────────────────────────────────────────────────────

test('S7 (hàm thuần): danh sách đầy cỡ trần ⇒ có thể bị cắt; nhãn tầng trùng tên ⇒ «Khu · Tầng»', () => {
  assert.equal(roomUtil.lookupMayBeTruncated(19, roomUtil.ROOM_FILTER_LOOKUP_CAP), false);
  assert.equal(roomUtil.lookupMayBeTruncated(20, roomUtil.ROOM_FILTER_LOOKUP_CAP), true);
  assert.equal(servicePayload.lookupMayBeTruncated(49, servicePayload.SERVICE_TYPE_LOOKUP_CAP), false);
  assert.equal(servicePayload.lookupMayBeTruncated(50, servicePayload.SERVICE_TYPE_LOOKUP_CAP), true);
  const zones = [{ id: 1, name: 'Khu A' }, { id: 2, name: 'Khu B' }];
  const floors = [[{ id: 10, name: 'Tầng 1' }, { id: 11, name: 'Tầng 2' }], [{ id: 20, name: 'tầng 1' }, { id: 21, name: 'Tầng 3' }]];
  assert.deepEqual(roomUtil.floorFilterOptionsOf(zones, floors), [
    { id: 10, name: 'Khu A · Tầng 1' }, { id: 11, name: 'Tầng 2' }, { id: 20, name: 'Khu B · tầng 1' }, { id: 21, name: 'Tầng 3' },
  ]);
  assert.deepEqual(roomUtil.floorFilterOptionsOf(zones, [[], []]), []);
});

test('S7 (nối dây): Floor / Room / Service nạp sẵn ô lọc khi mở màn, đầy cỡ trần ⇒ về select-api; Tầng của Phòng KHÔNG cần chọn Khu vực trước', () => {
  const floor = read('floor', 'floor.component.ts');
  assert.match(floor, /find: \{ type: 'select', items: \(\) => this\.zoneFilterOptions, param: 'zoneId' \}/);
  assert.match(floor, /override searchPageApi\(\): Observable<any> \{\s*this\.loadZoneFilter\(\);/);
  const room = read('room', 'room.component.ts');
  for (const k of ['zone', 'floor', 'roomTypeFind'.replace('Find', '')]) assert.match(room, new RegExp(`private ${k}FindSelect\\(\\): FindDef`), k);
  assert.match(room, /override searchPageApi\(\): Observable<any> \{\s*this\.loadFilterLookups\(\);/);
  assert.match(room, /syncFloorFilter\(\): void \{\s*if \(!this\.floorFilterIsApi\) return;/);
  const service = read('service', 'service.component.ts');
  assert.match(service, /find: \{ type: 'select', items: \(\) => this\.serviceTypeFilterOptions, param: 'serviceTypeId' \}/);
  assert.match(service, /override searchPageApi\(\): Observable<any> \{[\s\S]*?this\.loadServiceTypes\(\);/);
});

// ── S5b: hộp hàng loạt ────────────────────────────────────────────────────────────────────────────────────────────────────────

const bulkHarness = () => harnessOf(['room', 'bulk', 'room-bulk.component.ts'], [
  /^ {2}private readonly ackRequired: ValidatorFn =[\s\S]*?: null;\n/m,
  /^ {2}get lockReasonKey\(\)[\s\S]*?\n {2}\}/m,
  /^ {2}get lockReason\(\)[\s\S]*?\n {2}\}/m,
  /^ {2}get canConfirm\(\)[\s\S]*?\n {2}\}/m,
  /^ {2}confirm\(\): void \{[\s\S]*?\n {2}\}/m,
], { positiveIntOrNull: roomUtil.positiveIntOrNull });

/** Dựng hộp ở một chế độ / trạng thái cổng với FormGroup THẬT của Angular. */
function makeBulk({ kind = 'changeType', gateState = 'ready', summary = { valid: 2, warning: 0, blocked: 0 }, roomTypeId = null, advancedNoteId = null, ack = false, hotelChanged = false } = {}) {
  const Harness = bulkHarness();
  const h = new Harness();
  const events = [];
  Object.assign(h, {
    isChangeType: kind === 'changeType', gateState, summary, hotelChanged,
    translate: { instant: (k) => k },
    gSnack: { warn: (x) => events.push(['warn', x.title]) },
    close: (v) => events.push(['close', v]),
    revealErrors: () => { events.push(['reveal']); return Promise.resolve(); },
  });
  h.form = new FormGroup({
    roomTypeId: new FormControl(roomTypeId, kind === 'changeType' ? [Validators.required] : []),
    advancedNoteId: new FormControl(advancedNoteId, kind === 'changeType' ? [] : [Validators.required]),
    ack: new FormControl(ack, [h.ackRequired]),
  });
  return { h, events };
}

test('S5b Phòng hàng loạt: thiếu giá trị ⇒ nút KHÔNG khoá, bấm hiện lỗi + nhảy tới ô (không đóng hộp); đủ giá trị ⇒ đóng kèm giá trị', () => {
  let { h, events } = makeBulk({ roomTypeId: null });
  assert.equal(h.lockReasonKey, null, 'nút không khoá chỉ vì chưa chọn Loại phòng');
  assert.equal(h.canConfirm, false);
  h.confirm();
  assert.deepEqual(events, [['reveal']]);
  ({ h, events } = makeBulk({ roomTypeId: 5 }));
  assert.equal(h.canConfirm, true);
  h.confirm();
  assert.deepEqual(events, [['close', { roomTypeId: 5 }]]);
  ({ h, events } = makeBulk({ kind: 'assignNote', gateState: 'idle', advancedNoteId: null }));
  assert.equal(h.lockReasonKey, null);
  h.confirm();
  assert.deepEqual(events, [['reveal']]);
  ({ h, events } = makeBulk({ kind: 'assignNote', gateState: 'idle', advancedNoteId: 9 }));
  h.confirm();
  assert.deepEqual(events, [['close', { advancedNoteId: 9 }]]);
});

test('S5b Phòng hàng loạt: có cảnh báo mà chưa bật công tắc «đã đọc» ⇒ lỗi RIÊNG dưới công tắc (không khoá nút), bật xong thì chạy được', () => {
  const { h, events } = makeBulk({ roomTypeId: 5, summary: { valid: 1, warning: 2, blocked: 0 } });
  h.form.get('ack').updateValueAndValidity();
  assert.equal(h.lockReasonKey, null);
  assert.equal(h.canConfirm, false);
  assert.equal(h.form.get('ack').errors.required.messageKey, 'room.bulk.ackRequired');
  h.confirm();
  assert.deepEqual(events, [['reveal']]);
  h.form.get('ack').setValue(true);
  assert.equal(h.canConfirm, true);
  h.confirm();
  assert.deepEqual(events.at(-1), ['close', { roomTypeId: 5 }]);
  // không cảnh báo ⇒ công tắc không bắt buộc
  const none = makeBulk({ roomTypeId: 5, summary: { valid: 3, warning: 0, blocked: 0 } });
  none.h.form.get('ack').updateValueAndValidity();
  assert.equal(none.h.canConfirm, true);
});

test('S5b Phòng hàng loạt: khoá CÓ CHỦ Ý (kèm lý do): cổng đang kiểm / chưa đọc được / mọi phòng bị Chặn / khách sạn đã đổi — bấm không làm gì', () => {
  const cases = [
    [{ gateState: 'loading' }, 'room.bulk.lockLoading'],
    [{ gateState: 'failed' }, 'room.bulk.lockFailed'],
    [{ summary: { valid: 0, warning: 0, blocked: 3 } }, 'room.bulk.lockAllBlocked'],
    [{ hotelChanged: true }, 'room.hotelChanged'],
  ];
  for (const [state, reason] of cases) {
    const { h, events } = makeBulk({ roomTypeId: 5, ...state });
    assert.equal(h.lockReasonKey, reason, JSON.stringify(state));
    assert.equal(h.lockReason, reason);
    assert.equal(h.canConfirm, false);
    h.confirm();
    assert.ok(events.every((e) => e[0] !== 'close' && e[0] !== 'reveal'), `${JSON.stringify(state)} không được đóng / hiện lỗi: ${JSON.stringify(events)}`);
  }
});

test('S5b Phòng hàng loạt (nối dây): nút chỉ khoá theo lockReasonKey + tooltip lý do; ô tích «đã đọc» đổi thành công tắc; focusFirstInvalid của lõi', () => {
  const html = readRaw('room', 'bulk', 'room-bulk.component.html');
  assert.match(html, /<span \[matTooltip\]="lockReason"><g-button [^>]*\[disabled\]="!!lockReasonKey" \(click\)="confirm\(\)">/);
  assert.ok(!/\[disabled\]="!canConfirm"/.test(html));
  assert.match(html, /<ct-field type="toggle" \[options\]="controlOptions\.ack" \[label\]="ackLabel" \/>/);
  assert.ok(!/type="checkbox"/.test(html), 'công tắc thay ô tích');
  const ts = read('room', 'bulk', 'room-bulk.component.ts');
  assert.match(ts, /await focusFirstInvalid\(this\.host\.nativeElement, \{ form: this\.form, beforeFocus: \(\) => this\.cdr\.detectChanges\(\) \}\);/);
  assert.match(ts, /this\.form\.get\('ack'\)\?\.updateValueAndValidity\(\);/, 'số cảnh báo mới ⇒ kiểm lại công tắc');
});

test('S5b Dịch vụ đổi thuế / phí hàng loạt: «Tiếp tục» không xám; giá trị sai ⇒ hiện lỗi + nhảy tới ô; hợp lệ ⇒ đóng trả { value }', () => {
  const Harness = harnessOf(['service', 'rate-bulk', 'service-rate-bulk.component.ts'], [/^ {2}confirm\(\): void \{[\s\S]*?\n {2}\}/m], { parseRateValue: servicePayload.parseRateValue });
  const run = (value) => {
    const h = new Harness();
    const events = [];
    h.form = new FormGroup({ rateValue: new FormControl(value, [Validators.required, (c) => (c.value !== null && (c.value < 0 || c.value > 100) ? { range: true } : null)]) });
    h.close = (v) => events.push(['close', v]);
    h.revealErrors = () => { events.push(['reveal']); return Promise.resolve(); };
    h.confirm();
    return events;
  };
  assert.deepEqual(run(null), [['reveal']]);
  assert.deepEqual(run(150), [['reveal']]);
  assert.deepEqual(run(10), [['close', { value: 10 }]]);
  const html = readRaw('service', 'rate-bulk', 'service-rate-bulk.component.html');
  assert.ok(!/\[disabled\]/.test(html), 'nút «Tiếp tục» không khoá theo giá trị');
  assert.match(html, /<g-button [^>]*\(click\)="confirm\(\)"/);
});

// ── S5a: kiểm chéo thử lại ───────────────────────────────────────────────────────────────────────────────────────────────────

function makeSettingForm() {
  const Harness = harnessOf(['notification-setting', 'notification-setting.component.ts'], [
    /^ {2}private valueValidator\([\s\S]*?\n {2}\}/m,
    /^ {2}private watchRetryWindow\(\)[\s\S]*?\n {2}\}/m,
  ], {
    ...notiUtil, ...notiModel, takeUntilDestroyed: () => (source) => source,
  });
  const h = new Harness();
  h.modulePrefix = 'notification-setting';
  h.t = (key) => key;
  h.destroyRef = {};
  const values = { groupThreshold: 5, retryCount: 3, retryIntervalMinutes: 15, retryWindowHours: 24, batchWaitRetryCount: 5, batchWaitMinutes: 2, scanIntervalMinutes: 15, addressRetentionDays: 3650 };
  h.form = new FormGroup(Object.fromEntries(Object.entries(values).map(([k, v]) => [k, new FormControl(v, [h.valueValidator(k)])])));
  h.watchRetryWindow();
  h.form.updateValueAndValidity();
  return h;
}
const GROUP = ['retryCount', 'retryIntervalMinutes', 'scanIntervalMinutes', 'retryWindowHours'];
const crossOf = (h, key) => h.form.get(key).errors?.settingValue?.messageKey;

test('S5a: vượt tuổi tối đa của chuỗi thử lại ⇒ CẢ BỐN ô cùng đỏ với MỘT câu; sửa một ô ⇒ cả nhóm hết đỏ (ba ô kia kiểm lại)', () => {
  const h = makeSettingForm();
  for (const k of GROUP) assert.equal(crossOf(h, k), undefined, `${k} hợp lệ lúc đầu`);
  h.form.get('retryCount').setValue(10);
  h.form.get('retryIntervalMinutes').setValue(300);   // 10 × (300 + 15) = 3150 phút > 24 giờ (1440)
  for (const k of GROUP) assert.equal(crossOf(h, k), 'notification-setting.retryWindowExceeded', `${k} phải đỏ`);
  assert.equal(h.form.valid, false);
  for (const k of ['groupThreshold', 'batchWaitRetryCount', 'batchWaitMinutes', 'addressRetentionDays']) assert.equal(crossOf(h, k), undefined, `${k} không thuộc nhóm`);
  h.form.get('retryWindowHours').setValue(72);   // 3150 ≤ 4320 ⇒ hết vượt
  for (const k of GROUP) assert.equal(crossOf(h, k), undefined, `${k} phải hết đỏ khi sửa Tuổi tối đa`);
  assert.equal(h.form.valid, true);
});

test('S5a: lỗi RIÊNG của ô (trống / không phải số nguyên / ngoài khoảng) thắng câu kiểm chéo; cả nhóm vẫn kiểm lại khi ô kia hợp lệ trở lại', () => {
  const h = makeSettingForm();
  h.form.get('retryCount').setValue(null);
  assert.equal(crossOf(h, 'retryCount'), 'notification-setting.error.empty');
  h.form.get('retryCount').setValue(10);
  h.form.get('retryIntervalMinutes').setValue(5000);   // ngoài khoảng của chính nó (1–1440)
  assert.match(crossOf(h, 'retryIntervalMinutes'), /error\.range$/);
  assert.equal(crossOf(h, 'retryCount'), 'notification-setting.retryWindowExceeded', 'ô retryCount tự hợp lệ; số ô kia vẫn là số nguyên ⇒ tính vượt như cũ');
  h.form.get('retryIntervalMinutes').setValue(1440);
  h.form.get('scanIntervalMinutes').setValue(null);
  assert.equal(crossOf(h, 'scanIntervalMinutes'), 'notification-setting.error.empty');
  assert.equal(crossOf(h, 'retryCount'), undefined, 'một ô của nhóm chưa có số hợp lệ ⇒ chưa kết luận vượt (lỗi từng ô báo)');
});

test('S5a (nối dây): không còn dải đỏ dưới thẻ; nút Lưu không xám theo kiểm chéo; máy chủ từ chối kiểm chéo ⇒ đặt lên cả bốn ô', () => {
  const html = readRaw('notification-setting', 'notification-setting.component.html');
  assert.ok(!/crossMessage|g-note--error/.test(code(html)));
  const ts = read('notification-setting', 'notification-setting.component.ts');
  assert.ok(!/crossInvalid|crossMessage|serverCrossError/.test(ts));
  assert.match(ts, /canSave\(\{[\s\S]*?valid: true, saving: this\.saving/);
  assert.match(ts, /private placeRetryWindowServerError\(message: string\): void \{\s*for \(const key of NOTIFICATION_SETTING_RETRY_WINDOW_KEYS\) placeServerFieldError\(this\.form, key, message\);/);
  assert.match(ts, /this\.watchRetryWindow\(\);/);
  assert.deepEqual([...notiUtil.NOTIFICATION_SETTING_RETRY_WINDOW_KEYS].sort(), [...GROUP].sort());
});
