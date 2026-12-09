// =============================================================================
// room-add-next.test.mjs — HÀNH VI THẬT của hộp Thêm / Sửa Phòng (extends BaseDialogModuleComponent) sau đợt «dễ nhập» (dev 2026-12-09) + review độc lập (dev «sửa luôn đi»):
//   (1) «Lưu và thêm mới» chọn lại Khu vực · Tầng · Loại phòng vừa dùng THEO ID — KỂ CẢ khi các Id đó KHÔNG nằm trong danh sách ban đầu (máy chủ chỉ trả tối đa 20 mục mỗi danh sách — RoomService MaxOptions = 20 —
//       mục chọn bằng tìm kiếm nằm ngoài), rồi hỏi GetNextOrder cho tầng được giữ; Tầng chỉ giữ khi Khu vực được giữ; nhãn mục chọn (displayName lúc chọn) vào CHÍNH `[selectedLabel]` (zoneLabel / floorLabel / roomTypeLabel);
//       giá trị do máy điền (setQuietly) KHÔNG làm ô dirty / touched; hộp SỬA không bị đụng; Loại phòng không có gì để giữ ⇒ điền theo bộ lọc của lưới (chỉ khi nằm trong danh sách).
//   (2) Ô Mã: Sửa KHOÁ ngay khi mở và vẫn khoá SAU khi nạp xong (kể cả 0 tham chiếu); lệnh Sửa vẫn mang Mã (getRawValue).
// Cách chạy: mã THẬT của lớp hộp + form THẬT của @angular/forms + hàm thuần thật; chỉ giả lớp nền hộp / service / DI (scripts/tests/_catalog-dialog-harness.mjs). Giới hạn nói thẳng: KHÔNG dựng giao diện — ô chọn thật
//   (`ct-select-for-api`) và nút «Lưu và thêm mới» thật của lõi không chạy ở đây: bước «form về giá trị lúc mở rồi gọi afterResetForNext» được mô phỏng đúng như dialog-save-flow.ts:443-462 (`resetForNext` của harness).
// Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `ROOM_WIRING_DIR` trỏ tới `<bản sao>/features/main/room` (kèm `<bản sao>/features/shared`).
// Chạy: `node --test scripts/tests/room-add-next.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';
import { loadDialogs, ok, resetForNext, rx } from './_catalog-dialog-harness.mjs';

const DIR = process.env.ROOM_WIRING_DIR || join(APP, 'features', 'main', 'room');

let Dialog;
let world;
let cleanup;
before(async () => {
  const r = await loadDialogs({
    moduleDir: DIR,
    entries: [{ entry: ['edit', 'room-edit.component.ts'], className: 'RoomEditComponent' }],
    stubs: {
      '../room.service': 'export class RoomService {}',
      '../blocks/room-connection-block.component': 'export class RoomConnectionBlockComponent {}',
      '../blocks/room-note-block.component': 'export class RoomNoteBlockComponent {}',
    },
  });
  Dialog = r.classes.RoomEditComponent;
  world = r.world;
  cleanup = r.cleanup;
});
after(() => cleanup?.());

/** Mục rút gọn như SearchZones / SearchFloors / SearchRoomTypes: `n` mục đầu (trần 20 của máy chủ) Id 1..n. */
const firstTwenty = (prefix) => Array.from({ length: 20 }, (_, i) => ({ id: i + 1, code: `${prefix}${i + 1}`, name: `${prefix} ${i + 1}`, displayName: `${prefix}${i + 1} - ${prefix} ${i + 1}` }));

/** Service giả của hộp: ba danh sách ban đầu (20 mục đầu), GetNextOrder trả số tăng dần mỗi lần gọi (để biết số điền là của lần HỎI nào), Create / Edit ghi lại thân gửi. */
function makeService({ zones = firstTwenty('KV'), floors = firstTwenty('T'), types = firstTwenty('LP') } = {}) {
  const log = [];
  let asked = 0;
  return {
    log,
    zoneSearchUrl: 'api/main/Room/SearchZones',
    roomTypeSearchUrl: 'api/main/Room/SearchRoomTypes',
    floorSearchUrl: (zoneId) => (zoneId ? `api/main/Room/SearchFloors?zoneId=${zoneId}` : 'api/main/Room/SearchFloors'),
    searchZones: () => rx.of(ok(zones)),
    searchRoomTypes: () => rx.of(ok(types)),
    searchFloors: (zoneId) => { log.push(['searchFloors', zoneId]); return rx.of(ok(floors)); },
    getNextOrder: (floorId) => { asked++; log.push(['getNextOrder', floorId]); return rx.of(ok({ order: 100 + asked })); },
    create: (payload) => { log.push(['create', payload]); return rx.of(ok({ id: 77 })); },
    edit: (payload) => { log.push(['edit', payload]); return rx.of(ok({ id: payload.id })); },
    checkGate: () => rx.of(ok([])),
    countReferences: () => rx.of(ok([])),
  };
}

/** Mở hộp THÊM (không dto) như `openCreateDialog`: dựng + ngOnInit; `snapshot` = ảnh chụp giá trị lúc mở của lõi (`createSnapshot`). */
function openCreate({ prefillRoomTypeId = null, ...lists } = {}) {
  world.calls = [];
  world.initCalls = [];
  world.service = makeService(lists);
  const data = { command: null, dto: null, roleKey: {}, prefillRoomTypeId };
  const dialog = new Dialog({}, data, {});
  dialog.ngOnInit();
  return { dialog, data, service: world.service, snapshot: dialog.form.getRawValue() };
}

/** Người dùng chọn ba ô bằng TÌM KIẾM (mục ngoài 20 mục đầu), nhập Mã, bấm «Lưu và thêm mới» (saveApi + form về giá trị lúc mở + afterResetForNext của lõi). */
async function saveAndAddNext(ctx, { zone = 31, floor = 41, type = 51 } = {}) {
  const { dialog, snapshot } = ctx;
  dialog.onZonePicked(zone, [{ id: zone, displayName: `KV${zone} - Khu ${zone}` }]);
  dialog.onFloorPicked(floor, [{ id: floor, displayName: `T${floor} - Tầng ${floor}` }]);
  dialog.onRoomTypePicked(type, [{ id: type, displayName: `LP${type} - Loại ${type}` }]);
  dialog.form.get('code').setValue('P101');
  const saved = await dialog.saveApi(false);
  assert.equal(saved.status, true, 'form hợp lệ ⇒ gửi Create');
  resetForNext(dialog, snapshot);
}

const value = (dialog, name) => dialog.form.get(name).value;
const asked = (service) => service.log.filter(([k]) => k === 'getNextOrder').map(([, id]) => id);

test('«Lưu và thêm mới» chọn lại Khu vực · Tầng · Loại phòng THEO ID dù danh sách ban đầu (20 mục đầu) KHÔNG có các Id đó; hỏi GetNextOrder cho tầng giữ và điền Thứ tự kế tiếp', async () => {
  const ctx = openCreate();
  const { dialog, service } = ctx;
  await saveAndAddNext(ctx);
  assert.deepEqual([value(dialog, 'zoneId'), value(dialog, 'floorId'), value(dialog, 'roomTypeId')], [31, 41, 51], 'Id nằm NGOÀI 20 mục đầu vẫn được giữ — không rơi (zone 31, floor 41, type 51)');
  assert.equal(value(dialog, 'code'), null, 'Mã để trống để nhập phòng kế');
  assert.deepEqual(asked(service), [41, 41], 'GetNextOrder: một lần lúc chọn Tầng, một lần SAU «Lưu và thêm mới» cho tầng được giữ');
  assert.equal(value(dialog, 'order'), 102, 'Thứ tự = số của lần hỏi SAU reset (không phải số cũ)');
  assert.equal(dialog.zoneId$.value, 31, 'danh sách Tầng nạp lại theo Khu vực được giữ');
  assert.match(dialog.floorApiUrl, /zoneId=31$/);
  assert.equal(service.log.filter(([k]) => k === 'create').length, 1);
});

test('nhãn của mục chọn bằng tìm kiếm đi vào CHÍNH [selectedLabel] (zoneLabel / floorLabel / roomTypeLabel) — còn nguyên sau «Lưu và thêm mới»; đổi giá trị ⇒ nhãn cũ không còn gắn nhầm', async () => {
  const ctx = openCreate();
  const { dialog } = ctx;
  await saveAndAddNext(ctx);
  assert.equal(dialog.zoneLabel, 'KV31 - Khu 31');
  assert.equal(dialog.floorLabel, 'T41 - Tầng 41');
  assert.equal(dialog.roomTypeLabel, 'LP51 - Loại 51');
  // đổi Khu vực sang mục KHÁC ⇒ Tầng bị xoá (decisions #11) ⇒ không nhãn Tầng; nhãn Khu vực là của mục mới
  dialog.onZonePicked(32, [{ id: 32, displayName: 'KV32 - Khu 32' }]);
  assert.equal(value(dialog, 'floorId'), null);
  assert.equal(dialog.floorLabel, null, 'Tầng đã xoá ⇒ không còn nhãn');
  assert.equal(dialog.zoneLabel, 'KV32 - Khu 32');
  // chọn mục KHÔNG có trong danh sách đang hiện (không có nhãn) ⇒ không dùng lại nhãn của mục cũ
  dialog.onRoomTypePicked(52, [{ id: 99, displayName: 'LP99 - khác' }]);
  assert.equal(dialog.roomTypeLabel, null);
});

test('giá trị do MÁY chọn lại KHÔNG đánh dấu dirty / touched (đóng hộp ngay không bị hỏi bỏ thay đổi); Mã và Thứ tự dirty = false', async () => {
  const ctx = openCreate();
  const { dialog } = ctx;
  await saveAndAddNext(ctx);
  for (const name of ['zoneId', 'floorId', 'roomTypeId', 'order', 'code']) {
    assert.equal(dialog.form.get(name).dirty, false, `${name}.dirty`);
    assert.equal(dialog.form.get(name).touched, false, `${name}.touched`);
  }
  assert.equal(dialog.form.dirty, false, 'form.dirty');
});

test('Tầng chỉ giữ khi Khu vực được giữ: không có Khu vực ⇒ Tầng bị xoá, KHÔNG hỏi GetNextOrder, ô Tầng nạp lại rỗng; Loại phòng vẫn giữ', () => {
  const ctx = openCreate();
  const { dialog, service, snapshot } = ctx;
  dialog.keptForNext = { zoneId: null, floorId: 41, roomTypeId: 51 };
  resetForNext(dialog, snapshot);
  assert.deepEqual([value(dialog, 'zoneId'), value(dialog, 'floorId'), value(dialog, 'roomTypeId')], [null, null, 51]);
  assert.deepEqual(asked(service), [], 'không có tầng giữ ⇒ không hỏi');
  assert.equal(value(dialog, 'order'), null, 'Thứ tự để trống');
  assert.equal(dialog.zoneId$.value, null);
});

test('không có Loại phòng để giữ ⇒ điền theo bộ lọc của lưới CHỈ khi loại đó nằm trong danh sách; có Loại phòng giữ ⇒ bộ lọc không đè', async () => {
  const inList = openCreate({ prefillRoomTypeId: 7 });
  inList.dialog.keptForNext = { zoneId: 31, floorId: 41, roomTypeId: null };
  resetForNext(inList.dialog, inList.snapshot);
  assert.equal(value(inList.dialog, 'roomTypeId'), 7, 'theo bộ lọc của lưới');
  assert.equal(inList.dialog.form.get('roomTypeId').dirty, false);

  const outOfList = openCreate({ prefillRoomTypeId: 77 });
  outOfList.dialog.keptForNext = { zoneId: 31, floorId: 41, roomTypeId: null };
  resetForNext(outOfList.dialog, outOfList.snapshot);
  assert.equal(value(outOfList.dialog, 'roomTypeId'), null, 'loại của bộ lọc không có trong danh sách ⇒ để trống');

  const kept = openCreate({ prefillRoomTypeId: 7 });
  await saveAndAddNext(kept);
  assert.equal(value(kept.dialog, 'roomTypeId'), 51, 'đã có Loại phòng vừa dùng ⇒ giữ nó, bộ lọc không đè');
});

test('hộp SỬA: afterResetForNext KHÔNG đổi gì (không đổ ba ô, không hỏi GetNextOrder, nhãn dự phòng vẫn là TÊN ĐÃ LƯU của dòng)', () => {
  world.calls = [];
  world.initCalls = [];
  world.service = makeService();
  const dto = { id: 5, zoneId: 3, floorId: 4, roomTypeId: 6, code: 'P1', order: 9, status: true, zoneName: 'Khu 3', floorName: 'Tầng 4', roomTypeName: 'Loại 6', createdDate: '2026-11-01T08:00:00.1234567', updatedDate: null };
  const dialog = new Dialog({}, { command: { id: 5 }, dto, roleKey: {} }, {});
  dialog.ngOnInit();
  dialog.form.patchValue({ id: 5, zoneId: 3, floorId: 4, roomTypeId: 6, code: 'P1', order: 9, status: true });
  dialog.keptForNext = { zoneId: 31, floorId: 41, roomTypeId: 51 };   // dấu vết của một lần Thêm trước đó (không thể có ở hộp Sửa — vẫn phải không rò sang)
  dialog.afterResetForNext();
  assert.deepEqual([value(dialog, 'zoneId'), value(dialog, 'floorId'), value(dialog, 'roomTypeId')], [3, 4, 6]);
  assert.equal(value(dialog, 'order'), 9);
  assert.deepEqual(asked(world.service), []);
  assert.deepEqual([dialog.zoneLabel, dialog.floorLabel, dialog.roomTypeLabel], ['Khu 3', 'Tầng 4', 'Loại 6']);
  // người dùng chọn lại mục khác ⇒ không dùng tên đã lưu cho mục mới
  dialog.onZonePicked(8, [{ id: 8, displayName: 'KV8 - Khu 8' }]);
  assert.equal(dialog.zoneLabel, null);
});

test('ô Mã (R-02-05-13): hộp SỬA khoá NGAY khi mở và vẫn khoá SAU khi nạp xong (kể cả 0 tham chiếu); lệnh Sửa vẫn mang Mã; hộp THÊM mở được ô Mã', async () => {
  world.calls = [];
  world.initCalls = [];
  world.service = makeService();
  const dto = { id: 5, zoneId: 3, floorId: 4, roomTypeId: 6, code: 'P1', order: 9, status: true, createdDate: '2026-11-01T08:00:00.1234567', updatedDate: null };
  const dialog = new Dialog({}, { command: { id: 5 }, dto, roleKey: {} }, {});
  dialog.ngOnInit();
  assert.equal(dialog.form.get('code').disabled, true, 'khoá ngay khi mở (trước initFormWithDto — controlOptions chụp cờ này lúc dựng)');
  assert.equal(world.initCalls.length, 1);
  dialog.form.patchValue({ id: 5, zoneId: 3, floorId: 4, roomTypeId: 6, code: 'P1', order: 9, status: true });
  const [, afterLoaded] = world.initCalls[0];
  afterLoaded(dialog.form, { status: true }, dialog.data);   // GetById về
  assert.equal(dialog.form.get('code').disabled, true, 'sau khi nạp xong Mã VẪN khoá — không còn luật «mở khoá khi 0 tham chiếu»');
  assert.equal(dialog.form.value.code, undefined, 'ô khoá không nằm trong form.value');
  const res = await dialog.saveApi(true);
  assert.equal(res.status, true);
  const edit = world.service.log.find(([k]) => k === 'edit')[1];
  assert.equal(edit.code, 'P1', 'lệnh Sửa dựng từ getRawValue() nên vẫn mang Mã (máy chủ từ chối nếu khác — CODE_IMMUTABLE)');
  assert.equal(edit.confirmWarnings, false);

  const created = openCreate();
  assert.equal(created.dialog.form.get('code').enabled, true, 'hộp THÊM nhập được Mã');
});
