// =============================================================================
// room.util.test.mjs — canh các HÀM THUẦN của màn Phòng (src/app/features/main/room/room.util.ts · blocks/room-blocks.util.ts) + cách màn nối chúng với helper lõi «đếm trước rồi xác nhận» và với i18n:
//   (1) Thêm gửi ĐÚNG sáu khoá (không id, không hotelId — A-83, không cột buồng phòng — R-02-05-7); Sửa gửi ĐỦ tám khoá kể cả `confirmWarnings` TƯỜNG MINH `false` (lessons #13) và ba khoá ngoại ĐỔI ĐƯỢC (R-02-05-9);
//       ô số trống / lạ ⇒ null (không âm thầm 0); `status` chỉ là bool THẬT hoặc null;
//   (2) Thứ tự điền sẵn THEO TẦNG chỉ khi người dùng CHƯA gõ / xoá ô (dirty) và tầng đang chọn vẫn là tầng đã hỏi; đổi Khu vực ⇒ XOÁ lựa chọn Tầng (decisions #11 / #18); ô lọc Tầng của lưới kèm `?zoneId=`;
//   (3) cổng GATE-08: loại thay đổi của một lần Sửa (đổi loại · tắt · cả hai · bật lại KHÔNG qua cổng), gom nhiều lần kiểm theo MỨC NẶNG NHẤT, `saveConfirmMode` (Chặn > Cảnh báo / còn tham chiếu khi tắt > ghi thẳng);
//   (4) Tạo theo dải: miền các ô (số lượng 1–1000 …), «mã đầu · mã cuối», lọc + phân trang 100 dòng, đếm theo kết quả;
//   (5) hộp B24 hàng loạt: helper lõi + `summaryParams.gate` ⇒ MỘT hộp nêu cổng + tổng + từng phòng; danh sách đếm rỗng ⇒ KHÔNG hộp (lessons #5);
//   (6) hai khối con: làm sạch GetByRoom, thân lệnh Thêm, khoá quyền FAIL-CLOSED của controller con; (7) i18n vi / en cùng bộ khoá lá, đủ khoá của hộp B24, cột khai ở *.columns.ts ⊆ trường DTO.
//   Nguồn kiểm: room.util.ts + count-confirm.ts của lõi nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG thêm gói npm, KHÔNG cần Angular / DOM). Giới hạn nói thẳng: KHÔNG dựng component / gọi BE; hình dạng thật trên trình duyệt CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `ROOM_FE_DIR` trỏ tới bản sao thư mục module đã bị phá (xem báo cáo gen-module — mỗi ca khẳng định có ít nhất một đột biến làm nó ĐỎ).
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/room.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.ROOM_FE_DIR || join(APP, 'features', 'main', 'room');
let util;
let blocks;
let columns;
let bulkColumns;
let confirm;
let cleanups = [];

before(async () => {
  const u = await loadTs(join(DIR, 'room.util.ts'));
  const b = await loadTs(join(DIR, 'blocks', 'room-blocks.util.ts'));
  const c1 = await loadTs(join(DIR, 'blocks', 'room-blocks.columns.ts'));
  const c2 = await loadTs(join(DIR, 'bulk', 'room-bulk.columns.ts'));
  const c = await loadTs(resolve(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'dialogs', 'count-confirm', 'count-confirm.ts'));
  util = u.mod; blocks = b.mod; columns = c1.mod; bulkColumns = c2.mod; confirm = c.mod;
  cleanups = [u.cleanup, b.cleanup, c1.cleanup, c2.cleanup, c.cleanup];
});

after(() => cleanups.forEach((fn) => fn?.()));

const vi = JSON.parse(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8'));
const en = JSON.parse(readFileSync(join(DIR, 'i18n', 'en.json'), 'utf8'));
const model = readFileSync(join(DIR, 'room.model.ts'), 'utf8');
const blocksModel = readFileSync(join(DIR, 'blocks', 'room-blocks.model.ts'), 'utf8');

/** Danh sách khoá lá của một đối tượng i18n lồng nhau (đường dẫn chấm), đã sắp. */
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();

/** Tên trường của MỘT interface trong mã nguồn model (đọc chuỗi, đếm ngoặc nhọn — model có `class` nên không nạp được vào node thuần). */
function fieldsOf(src, name) {
  const start = src.indexOf(`export interface ${name} {`);
  assert.ok(start >= 0, `không thấy interface ${name}`);
  let depth = 0;
  let end = start;
  for (let i = src.indexOf('{', start); i < src.length; i++) {
    if (src[i] === '{') depth++;
    if (src[i] === '}' && --depth === 0) { end = i; break; }
  }
  return [...src.slice(src.indexOf('{', start) + 1, end).matchAll(/(\w+)\??:/g)].map((m) => m[1]);
}

/** Dịch giả lập dùng CHÍNH tệp vi.json: tra khoá `room.…`, nội suy `{{x}}`; khoá thiếu ⇒ trả đúng tên khoá (như ngx-translate). */
const translate = {
  instant(key, params) {
    const text = key.split('.').slice(1).reduce((node, part) => (node && typeof node === 'object' ? node[part] : undefined), vi.room);
    return typeof text === 'string' ? text.replace(/\{\{(\w+)\}\}/g, (_, k) => String(params?.[k] ?? '')) : key;
  },
};

/** Phụ thuộc giả của helper lõi: phong bì `{ status, data }`; hộp xác nhận ghi lại dữ liệu và trả `answer`. */
function depsFor(answer = true) {
  const shown = [];
  return {
    shown,
    deps: {
      adapter: { mutation: (r) => ({ ok: r?.status === true, message: r?.message ?? '' }), payload: (r) => r?.data },
      notify: { warn() {} },
      translate,
      first: (source) => Promise.resolve(source),
      confirm: async (data) => { shown.push(data); return answer; },
    },
  };
}

/** Giá trị thô GIỐNG `form.getRawValue()` của hộp: đủ ô, kể cả `id: 0` của chế độ Thêm. */
const raw = (over = {}) => ({ id: 7, zoneId: 4, floorId: 11, roomTypeId: 2, code: '  P101 ', order: 5, status: true, ...over });

const gate = (roomId, verdict, message = '') => ({ roomId, code: `P${roomId}`, verdict, message });

// ─── (1) payload ───────────────────────────────────────────────────────────────

test('buildCreatePayload: ĐÚNG năm khoá (không id / hotelId / cột buồng phòng / confirmWarnings / status — phòng mới LUÔN Sử dụng, decisions #29); Mã đã cắt khoảng trắng; ba khoá ngoại + Thứ tự là số', () => {
  const p = util.buildCreatePayload(raw({ hotelId: 99, housekeepingStatus: 1, confirmWarnings: true }));
  assert.deepEqual(Object.keys(p).sort(), ['code', 'floorId', 'order', 'roomTypeId', 'zoneId']);
  assert.deepEqual(p, { zoneId: 4, floorId: 11, roomTypeId: 2, code: 'P101', order: 5 });
  assert.equal('status' in util.buildCreatePayload(raw({ status: false })), false, 'form có status=false cũng KHÔNG đi lên máy chủ');
});

test('buildCreatePayload: ô trống / lạ ⇒ null tường minh (KHÔNG 0 — BE từ chối dưới đúng ô); Thứ tự 0 hợp lệ giữ nguyên', () => {
  const p = util.buildCreatePayload(raw({ zoneId: '', floorId: 0, roomTypeId: 'abc', order: '', code: '   ' }));
  assert.equal(p.zoneId, null); assert.equal(p.floorId, null); assert.equal(p.roomTypeId, null); assert.equal(p.order, null); assert.equal(p.code, '');
  assert.equal(util.buildCreatePayload(raw({ order: 0 })).order, 0);
  assert.equal(util.buildCreatePayload(raw({ order: '12' })).order, 12);
});

test('buildEditPayload: ĐỦ tám khoá EditRoomCommand — id, ba khoá ngoại ĐỔI ĐƯỢC, code, order, status, confirmWarnings TƯỜNG MINH false (lessons #13: client bỏ trường ⇒ lặng lẽ đổi giá trị)', () => {
  const p = util.buildEditPayload(raw({ hotelId: 99 }), false);
  assert.deepEqual(Object.keys(p).sort(), ['code', 'confirmWarnings', 'floorId', 'id', 'order', 'roomTypeId', 'status', 'zoneId']);
  assert.deepEqual(p, { id: 7, zoneId: 4, floorId: 11, roomTypeId: 2, code: 'P101', order: 5, status: true, confirmWarnings: false });
  assert.equal('hotelId' in p, false);
});

test('buildEditPayload: confirmWarnings CHỈ true khi nơi gọi truyền đúng true; status chỉ là bool THẬT (không mặc định false / true); khoá ngoại đổi được đi theo form', () => {
  assert.equal(util.buildEditPayload(raw(), true).confirmWarnings, true);
  assert.equal(util.buildEditPayload(raw(), 'true').confirmWarnings, false, 'giá trị lạ không được coi là xác nhận');
  assert.equal(util.buildEditPayload(raw({ status: false }), false).status, false);
  assert.equal(util.buildEditPayload(raw({ status: undefined }), false).status, null);
  assert.equal(util.buildEditPayload(raw({ status: 'true' }), false).status, null);
  const moved = util.buildEditPayload(raw({ zoneId: 9, floorId: 30, roomTypeId: 5 }), false);
  assert.deepEqual([moved.zoneId, moved.floorId, moved.roomTypeId], [9, 30, 5]);
});

// ─── (2) Thứ tự điền sẵn · Khu vực → Tầng ─────────────────────────────────────

test('nextOrderOf: chỉ nhận số NGUYÊN trong 0–9999; phản hồi lạ ⇒ null (không đoán)', () => {
  assert.equal(util.nextOrderOf({ order: 5 }), 5);
  assert.equal(util.nextOrderOf({ order: '7' }), 7);
  assert.equal(util.nextOrderOf({ order: 0 }), 0);
  assert.equal(util.nextOrderOf({ order: 9999 }), 9999);
  for (const bad of [null, undefined, [], 'x', { order: 10000 }, { order: -1 }, { order: 1.5 }, {}, { order: null }]) assert.equal(util.nextOrderOf(bad), null, JSON.stringify(bad));
});

test('canApplyNextOrder: chỉ điền khi người dùng CHƯA gõ / xoá ô Thứ tự (dirty) và tầng đang chọn vẫn là tầng đã hỏi (phản hồi của tầng cũ về muộn bị bỏ)', () => {
  assert.equal(util.canApplyNextOrder({ requestedFloorId: 3, currentFloorId: 3, orderTouchedByUser: false }), true);
  assert.equal(util.canApplyNextOrder({ requestedFloorId: 3, currentFloorId: '3', orderTouchedByUser: false }), true);
  assert.equal(util.canApplyNextOrder({ requestedFloorId: 3, currentFloorId: 3, orderTouchedByUser: true }), false, 'người dùng đã gõ / xoá trắng');
  assert.equal(util.canApplyNextOrder({ requestedFloorId: 3, currentFloorId: 4, orderTouchedByUser: false }), false, 'đã đổi sang tầng khác');
  assert.equal(util.canApplyNextOrder({ requestedFloorId: null, currentFloorId: null, orderTouchedByUser: false }), false);
});

test('floorAfterZoneChange: đổi Khu vực ⇒ XOÁ Tầng (null); khu vực không đổi ⇒ giữ Tầng (số hoặc chuỗi số)', () => {
  assert.equal(util.floorAfterZoneChange(4, 5, 11), null, 'đổi khu vực ⇒ tầng cũ thuộc khu vực cũ');
  assert.equal(util.floorAfterZoneChange(4, null, 11), null, 'xoá khu vực ⇒ tầng cũng bỏ');
  assert.equal(util.floorAfterZoneChange(null, 5, null), null);
  assert.equal(util.floorAfterZoneChange(4, 4, 11), 11);
  assert.equal(util.floorAfterZoneChange('4', 4, '11'), 11, 'cùng khu vực dù khác kiểu số / chuỗi');
});

test('zoneIdFromFilter + floorFilterApi: chỉ khi lưới lọc ĐÚNG MỘT khu vực thì ô lọc Tầng kèm ?zoneId= (SearchFloors rỗng nếu thiếu ZoneId)', () => {
  assert.equal(util.zoneIdFromFilter(4), 4);
  assert.equal(util.zoneIdFromFilter('4'), 4);
  assert.equal(util.zoneIdFromFilter([4]), 4);
  for (const bad of [undefined, null, '', [], [1, 2], 0, 'x']) assert.equal(util.zoneIdFromFilter(bad), null, JSON.stringify(bad));
  assert.equal(util.floorFilterApi(4), 'api/main/Room/SearchFloors?zoneId=4&activeOnly=false', 'ô lọc chọn được cả tầng đã Ngừng sử dụng');
  assert.equal(util.floorFilterApi(null), 'api/main/Room/SearchFloors');
  assert.equal(util.floorFilterApi([1, 2]), 'api/main/Room/SearchFloors');
});

test('optionsOf: giữ phần tử có id nguyên dương, tự dựng nhãn «Mã - Tên» khi thiếu; không phải mảng ⇒ rỗng', () => {
  assert.deepEqual(util.optionsOf('x'), []);
  const out = util.optionsOf([{ id: 3, code: 'A', name: 'Khu A', displayName: 'A - Khu A' }, { id: 4, code: 'B', name: 'Khu B' }, { id: 0, code: 'C' }, null, 'x', { id: 5, code: 'E', name: 'Khu E', displayName: '  ' }]);
  assert.deepEqual(out.map((x) => [x.id, x.displayName]), [[3, 'A - Khu A'], [4, 'B - Khu B'], [5, 'E - Khu E']]);
});

test('pickedLabelOf (nhãn mục chọn bằng tìm kiếm cho «Lưu và thêm mới»): tìm theo Id (số / chuỗi số) trong danh sách ĐANG HIỆN; displayName → fullName → name như ô chọn của lõi; không thấy / lạ ⇒ null', () => {
  const shown = [{ id: 31, displayName: 'KV31 - Khu 31', name: 'Khu 31' }, { id: '32', name: 'Khu 32' }, { id: 33, fullName: 'Khu 33 đầy đủ', name: 'Khu 33' }, { id: 34, displayName: '  ', name: '  ' }, null, 'x'];
  assert.equal(util.pickedLabelOf(shown, 31), 'KV31 - Khu 31');
  assert.equal(util.pickedLabelOf(shown, '31'), 'KV31 - Khu 31', 'Id dạng chuỗi số vẫn khớp');
  assert.equal(util.pickedLabelOf(shown, 32), 'Khu 32', 'thiếu displayName ⇒ name');
  assert.equal(util.pickedLabelOf(shown, 33), 'Khu 33 đầy đủ', 'thiếu displayName ⇒ fullName (trước name)');
  assert.equal(util.pickedLabelOf(shown, 34), null, 'mục không có chữ ⇒ null (không dựng nhãn rỗng)');
  assert.equal(util.pickedLabelOf(shown, 99), null, 'Id không có trong danh sách ⇒ null');
  for (const bad of [null, undefined, '', 0, -3, 1.5, 'abc']) assert.equal(util.pickedLabelOf(shown, bad), null, `Id lạ ${String(bad)}`);
  for (const items of [null, undefined, 'x', {}, 7]) assert.equal(util.pickedLabelOf(items, 31), null, 'danh sách không phải mảng ⇒ null');
});

// ─── (3) cổng GATE-08 ─────────────────────────────────────────────────────────

test('gateKindsOf: đổi loại ⇒ ChangeRoomType; tắt ⇒ Deactivate; cả hai ⇒ cả hai theo thứ tự; bật lại / không đổi ⇒ rỗng (bật lại KHÔNG qua cổng — R-02-05-12)', () => {
  const saved = { roomTypeId: 2, status: true };
  assert.deepEqual(util.gateKindsOf(saved, { roomTypeId: 3, status: true }), [0]);
  assert.deepEqual(util.gateKindsOf(saved, { roomTypeId: 2, status: false }), [1]);
  assert.deepEqual(util.gateKindsOf(saved, { roomTypeId: 3, status: false }), [0, 1]);
  assert.deepEqual(util.gateKindsOf(saved, { roomTypeId: '2', status: true }), [], 'cùng loại dù khác kiểu số / chuỗi');
  assert.deepEqual(util.gateKindsOf({ roomTypeId: 2, status: false }, { roomTypeId: 2, status: true }), [], 'bật lại không qua cổng');
  assert.deepEqual(util.gateKindsOf(null, { roomTypeId: 3, status: false }), [], 'chưa biết bản ghi đã lưu ⇒ không đoán (máy chủ vẫn chạy cổng ở lệnh Sửa)');
  assert.equal(util.isDeactivating(true, false), true);
  for (const [a, b] of [[false, false], [true, true], [false, true], [undefined, false], ['true', false]]) assert.equal(util.isDeactivating(a, b), false);
});

test('gateItemsOf + mergeGateItems + summarizeGate: làm sạch phản hồi; gộp theo phòng lấy MỨC NẶNG NHẤT, nối thông điệp khác nhau; đếm Hợp lệ / Cảnh báo / Chặn', () => {
  assert.deepEqual(util.gateItemsOf('x'), []);
  const items = util.gateItemsOf([gate(1, 0), gate(2, 1, 'BK-1'), gate(3, 2, 'Đang Checkin'), gate(4, 3, 'lạ'), { roomId: 0, verdict: 0 }, null]);
  assert.deepEqual(items.map((x) => x.roomId), [1, 2, 3], 'verdict ngoài 0 / 1 / 2 và Id lạ bị bỏ');
  const merged = util.mergeGateItems([[gate(1, 1, 'A'), gate(2, 0)], [gate(1, 2, 'B'), gate(2, 1, 'C'), gate(1, 2, 'B')]]);
  assert.equal(merged.length, 2);
  assert.deepEqual([merged[0].verdict, merged[0].message], [2, 'A · B']);
  assert.deepEqual([merged[1].verdict, merged[1].message], [1, 'C']);
  const s = util.summarizeGate([gate(1, 0), gate(2, 1, 'x'), gate(3, 2, 'y'), gate(4, 2, 'z')]);
  assert.deepEqual([s.valid, s.warning, s.blocked], [1, 1, 2]);
  assert.deepEqual(s.blockedItems.map((x) => x.roomId), [3, 4]);
});

test('saveConfirmMode: Chặn ⇒ block (kể cả khi còn Cảnh báo); Cảnh báo ⇒ confirm; tắt mà còn tham chiếu ⇒ confirm; tắt không tham chiếu / chỉ đổi loại có tham chiếu ⇒ proceed', () => {
  assert.equal(util.saveConfirmMode([gate(1, 2, 'Checkin'), gate(1, 1, 'BK')], true, 9), 'block');
  assert.equal(util.saveConfirmMode([gate(1, 1, 'BK-1 10/12–12/12')], false, 0), 'confirm');
  assert.equal(util.saveConfirmMode([gate(1, 0)], true, 3), 'confirm');
  assert.equal(util.saveConfirmMode([gate(1, 0)], true, 0), 'proceed');
  assert.equal(util.saveConfirmMode([gate(1, 0)], false, 5), 'proceed', 'đổi loại thuần: tham chiếu DC-12 chỉ cảnh báo khi NGỪNG sử dụng (R-02-05-15)');
  assert.equal(util.saveConfirmMode([], false, 0), 'proceed');
});

test('gateLines: «Mã: thông điệp», tối đa N dòng rồi gom «… và k phòng khác»; thông điệp rỗng ⇒ chỉ Mã', () => {
  const items = [gate(1, 1, 'a'), gate(2, 1, ''), gate(3, 1, 'c')];
  assert.deepEqual(util.gateLines(items, 2, (n) => `+${n}`), ['P1: a', 'P2', '+1']);
  assert.deepEqual(util.gateLines(items, 5, (n) => `+${n}`), ['P1: a', 'P2', 'P3: c']);
});

test('gateLines: câu máy chủ đã mở đầu bằng «Phòng ‹mã›» ⇒ in nguyên câu, KHÔNG lặp mã; câu của loại phòng hoặc của phòng khác trùng phần đầu mã ⇒ vẫn kèm mã', () => {
  const row = (code, message) => ({ roomId: 1, code, verdict: 1, message });
  const booked = 'Phòng 102 có đơn BK-2026-00024 từ 02/01/2027 đến 03/01/2027';
  const shortage = 'Loại phòng Deluxe không còn đủ phòng cho các đơn đã đặt: thiếu 1 phòng từ ngày 02/01/2027';
  assert.deepEqual(util.gateLines([row('102', booked), row('502', shortage), row('10', booked)], 5, (n) => `+${n}`), [booked, `502: ${shortage}`, `10: ${booked}`]);
});

test('i18n Phòng: chữ trên màn không dùng từ kỹ thuật «cổng đặt phòng» / «module»; câu nhắc xếp lại phòng nêu tên màn', () => {
  for (const [bundle, tech] of [[vi, /cổng đặt phòng|module/i], [en, /booking gate|module/i]]) assert.doesNotMatch(JSON.stringify(bundle.room), tech);
  assert.match(vi.room.confirm.save.warnFooter, /Sơ đồ phòng hoặc Đặt phòng/);
});

test('referenceRowsOf + referenceTotal: chỉ giữ bảng có count nguyên > 0; phản hồi lạ ⇒ rỗng; tổng bỏ qua dòng vắng / âm', () => {
  assert.deepEqual(util.referenceRowsOf('x'), []);
  const rows = util.referenceRowsOf([{ tableName: 'Transaction', count: 3 }, { tableName: 'Complaint', count: 0 }, { tableName: '', count: 2 }, { tableName: 'RoomBlock', count: 1.5 }, { tableName: 'RoomBlock', count: 2 }, null]);
  assert.deepEqual(rows, [{ tableName: 'Transaction', count: 3 }, { tableName: 'RoomBlock', count: 2 }]);
  assert.equal(util.referenceTotal(rows), 5);
  assert.equal(util.referenceTotal([{ count: -3 }, null, { count: 'x' }, { count: 4 }]), 4);
});

// ─── (4) Tạo theo dải ─────────────────────────────────────────────────────────

const range = (over = {}) => util.buildRangePayload({ zoneId: 1, floorId: 2, roomTypeId: 3, prefix: ' P ', startNumber: 501, count: 14, step: 1, digits: 4, ...over });

test('buildRangePayload: Tiền tố cắt khoảng trắng, số trống ⇒ null; isRangePayloadValid — biên số lượng 1–1000, bước ≥ 1, chữ số 1–20, tiền tố ≤ 40, số bắt đầu ≥ 0', () => {
  assert.equal(range().prefix, 'P');
  assert.equal(range({ count: '' }).count, null);
  assert.equal(util.isRangePayloadValid(range()), true);
  assert.equal(util.isRangePayloadValid(range({ count: 1000 })), true);
  assert.equal(util.isRangePayloadValid(range({ count: 1001 })), false, 'RANGE_TOO_LARGE «Tối đa 1000 phòng mỗi lần»');
  assert.equal(util.isRangePayloadValid(range({ count: 0 })), false);
  assert.equal(util.isRangePayloadValid(range({ step: 0 })), false);
  assert.equal(util.isRangePayloadValid(range({ digits: 21 })), false);
  assert.equal(util.isRangePayloadValid(range({ digits: 20 })), true);
  assert.equal(util.isRangePayloadValid(range({ startNumber: -1 })), false);
  assert.equal(util.isRangePayloadValid(range({ startNumber: 0 })), true);
  assert.equal(util.isRangePayloadValid(range({ prefix: 'x'.repeat(41) })), false);
  assert.equal(util.isRangePayloadValid(range({ prefix: 'x'.repeat(40) })), true);
  assert.equal(util.isRangePayloadValid(range({ floorId: null })), false, 'thiếu Tầng');
  assert.equal(util.isRangePayloadValid(range({ count: 1.5 })), false);
});

test('rangeSpan: «mã đầu · mã cuối · số phòng» (đệm số 0, bước nhảy); chưa hợp lệ ⇒ null', () => {
  assert.deepEqual(util.rangeSpan(range()), { first: 'P0501', last: 'P0514', count: 14 });
  assert.deepEqual(util.rangeSpan(range({ prefix: '', startNumber: 1, count: 3, step: 10, digits: 3 })), { first: '001', last: '021', count: 3 });
  assert.equal(util.rangeSpan(range({ count: null })), null);
  assert.equal(util.rangeSpan(range({ digits: 0 })), null);
  assert.equal(util.rangeCodeAt('A', 9, 1, 1, 1), 'A10', 'số dài hơn số chữ số không bị cắt');
});

test('rangeResultOf + filterRangeItems + rangeCounts + phân trang 100: làm sạch phản hồi; lọc theo kết quả; 250 dòng ⇒ 3 trang; trang kẹp trong [1, số trang]', () => {
  assert.equal(util.rangeResultOf(null), null);
  assert.equal(util.rangeResultOf({ items: 'x' }), null);
  const items = Array.from({ length: 250 }, (_, i) => ({ index: i + 1, code: `P${i}`, order: i, result: i % 5 === 0 ? 'SKIPPED' : 'VALID', reason: '' }));
  const res = util.rangeResultOf({ items: [...items, { code: 'bad' }, null], validCount: 200, skippedCount: 50, blockedCount: 0, canCreate: true });
  assert.equal(res.items.length, 250);
  assert.equal(res.canCreate, true);
  assert.equal(util.rangeResultOf({ items: [], canCreate: 'true' }).canCreate, false, 'canCreate chỉ đúng khi là true thật');
  assert.deepEqual(util.rangeCounts(res.items), { SKIPPED: 50, VALID: 200 });
  assert.equal(util.filterRangeItems(res.items, 'SKIPPED').length, 50);
  assert.equal(util.filterRangeItems(res.items, null).length, 250);
  assert.equal(util.rangePageCount(250), 3);
  assert.equal(util.rangePageCount(0), 1);
  assert.equal(util.rangePageCount(100), 1);
  assert.equal(util.rangePageCount(101), 2);
  assert.equal(util.rangePageOf(res.items, 1).length, 100);
  assert.equal(util.rangePageOf(res.items, 3).length, 50);
  assert.equal(util.rangePageOf(res.items, 99).length, 50, 'trang quá lớn bị kẹp về trang cuối');
  assert.equal(util.rangePageOf(res.items, 0)[0].index, 1, 'trang 0 / âm bị kẹp về trang 1');
});

// ─── (5) hàng loạt «nhập MỘT giá trị» + B24 ──────────────────────────────────

test('roomIdsOf / isBatchSizeOk / thân lệnh hàng loạt: Id nguyên dương bỏ trùng; 1–100 phòng; «nhập MỘT giá trị» gửi selectedIds + giá trị (null khi lạ, KHÔNG 0)', () => {
  assert.deepEqual(util.roomIdsOf([{ id: 3 }, { id: 3 }, { id: '4' }, { id: 0 }, null, {}]), [3, 4]);
  assert.equal(util.isBatchSizeOk([]), false);
  assert.equal(util.isBatchSizeOk(Array(100).fill(1)), true);
  assert.equal(util.isBatchSizeOk(Array(101).fill(1)), false);
  assert.deepEqual(util.buildChangeTypeBody([1, 2], 7), { selectedIds: [1, 2], roomTypeId: 7 });
  assert.deepEqual(util.buildChangeTypeBody([1], 'x'), { selectedIds: [1], roomTypeId: null });
  assert.deepEqual(util.buildAssignNoteBody([1, 2], '9'), { selectedIds: [1, 2], advancedNoteId: 9 });
  assert.deepEqual(util.buildAssignNoteBody([1], 0), { selectedIds: [1], advancedNoteId: null });
  assert.deepEqual(util.buildGateBody([5], 1), { roomIds: [5], kind: 1 });
});

test('B24 hàng loạt Ngừng sử dụng: helper lõi + summaryParams.gate ⇒ MỘT hộp: câu cổng + tổng + «• Mã: n bản ghi» từng phòng (chỉ phòng còn tham chiếu); tiêu đề / nhãn nút theo i18n', async () => {
  const { shown, deps } = depsFor(true);
  const rows = [{ id: 1, code: 'P101', count: 3 }, { id: 2, code: 'P102', count: 5 }];
  const gateText = `${translate.instant('room.confirm.deactivateBulk.gate', { warn: 1, blocked: 2 })}\nP102: Đang Checkin\n`;
  const result = await confirm.countThenConfirmBulk({
    ids: [1, 2, 3],
    countApi: () => Promise.resolve({ status: true, data: rows }),
    i18nPrefix: 'room.confirm.deactivateBulk',
    summaryParams: { gate: gateText },
  }, deps);
  assert.equal(result, 'proceed');
  assert.equal(shown.length, 1, 'MỘT hộp chung');
  const lines = shown[0].message.split('\n');
  assert.equal(lines[0], '1 phòng có cảnh báo · 2 phòng bị chặn (phòng bị chặn sẽ báo lỗi ở bảng kết quả).');
  assert.equal(lines[1], 'P102: Đang Checkin');
  assert.equal(lines[2], 'Các phòng đã chọn đang được tổng cộng 8 bản ghi khác tham chiếu:', 'tổng = 3 + 5');
  assert.deepEqual(lines.slice(3), ['• P101: 3 bản ghi', '• P102: 5 bản ghi']);
  assert.equal(shown[0].title, 'Ngừng sử dụng các phòng đã chọn?');
  assert.equal(shown[0].okLabel, 'Xác nhận');
  assert.equal(shown[0].cancelLabel, 'Từ chối');
});

test('B24: không còn phòng nào tham chiếu ⇒ KHÔNG hộp, đi thẳng (lessons #5 — helper LỌC dòng đếm 0); Từ chối ⇒ cancelled; phản hồi lỗi ⇒ failed (fail-closed, KHÔNG ghi)', async () => {
  const none = depsFor(true);
  assert.equal(await confirm.countThenConfirmBulk({ ids: [1], countApi: () => Promise.resolve({ status: true, data: [] }), i18nPrefix: 'room.confirm.deactivateBulk' }, none.deps), 'proceed');
  assert.equal(none.shown.length, 0);
  const no = depsFor(false);
  assert.equal(await confirm.countThenConfirmBulk({ ids: [1], countApi: () => Promise.resolve({ status: true, data: [{ id: 1, code: 'P1', count: 2 }] }), i18nPrefix: 'room.confirm.deactivateBulk' }, no.deps), 'cancelled');
  const bad = depsFor(true);
  assert.equal(await confirm.countThenConfirmBulk({ ids: [1], countApi: () => Promise.resolve({ status: false, message: 'lỗi' }), i18nPrefix: 'room.confirm.deactivateBulk' }, bad.deps), 'failed');
  assert.equal(bad.shown.length, 0);
});

// ─── (6) hai khối con ─────────────────────────────────────────────────────────

test('childRoleKeys: khoá Index / Edit / Delete của controller CON; thiếu controller / hành động ⇒ khoá giả `__no-role-…__` (FAIL-CLOSED — hasRole(undefined) của lõi trả TRUE)', () => {
  const ctrls = [{ id: 'Room', roleActions: [{ actionName: 'Edit', hashRole: 'r-edit' }] }, { id: 'RoomConnection', roleActions: [{ actionName: 'Index', hashRole: 'c-idx' }, { actionName: 'Edit', hashRole: 'c-edit' }, { actionName: 'Other', hashRole: 'zzz' }] }];
  assert.deepEqual(util.childRoleKeys(ctrls, 'RoomConnection'), { Index: 'c-idx', Edit: 'c-edit', Delete: '__no-role-Delete__' });
  assert.deepEqual(util.childRoleKeys(ctrls, 'RoomAdvancedNote'), { Index: '__no-role-Index__', Edit: '__no-role-Edit__', Delete: '__no-role-Delete__' }, 'không lấy quyền của Room cho khối con');
  assert.deepEqual(util.childRoleKeys(undefined, 'RoomConnection'), { Index: '__no-role-Index__', Edit: '__no-role-Edit__', Delete: '__no-role-Delete__' });
  assert.equal(util.childRoleKeys([{ id: 'RoomConnection', roleActions: [{ actionName: 'Edit', hashRole: '' }] }], 'RoomConnection').Edit, '__no-role-Edit__', 'hashRole rỗng ⇒ khoá giả');
});

test('room-blocks.util: làm sạch GetByRoom (thiếu Id ⇒ bỏ dòng; Trạng thái chỉ true thật; Loại trống = Chưa phân loại), thân lệnh Thêm (null khi lạ), nhãn «Mã – Tên»', () => {
  const conns = blocks.connectionRowsOf([{ roomId: 1, otherRoomId: 2, code: 'P2', zoneName: 'A', floorName: 'T1', roomTypeName: 'Dlx', otherStatus: true }, { roomId: 1, otherRoomId: 0 }, null, { roomId: 1, otherRoomId: 3, otherStatus: 'true' }]);
  assert.deepEqual(conns.map((x) => [x.otherRoomId, x.otherStatus, x.code]), [[2, true, 'P2'], [3, false, '']]);
  assert.deepEqual(blocks.connectionRowsOf('x'), []);
  const notes = blocks.noteRowsOf([{ roomId: 1, advancedNoteId: 5, code: 'N', name: 'Ghi', type: 2, status: true }, { roomId: 1, advancedNoteId: 6, type: null, status: false }, { roomId: 1, advancedNoteId: 0 }]);
  assert.deepEqual(notes.map((x) => [x.advancedNoteId, x.type, x.status]), [[5, 2, true], [6, null, false]]);
  assert.deepEqual(blocks.buildConnectionPayload(1, '2'), { roomId: 1, connectedRoomId: 2 });
  assert.deepEqual(blocks.buildConnectionPayload(1, ''), { roomId: 1, connectedRoomId: null });
  assert.deepEqual(blocks.buildNotePayload(1, 0), { roomId: 1, advancedNoteId: null });
  assert.equal(blocks.noteLabelOf({ code: 'HB', name: 'Hướng biển' }), 'HB – Hướng biển');
  assert.equal(blocks.noteLabelOf({ code: 'HB', name: '' }), 'HB');
  // câu khoá của khối con: đã đổi khách sạn ⇒ hotelChanged (ưu tiên, kể cả khi đang Thêm); còn lại ⇒ saveFirst (review Room 2026-12-02).
  assert.equal(blocks.blockLockKey(true), 'room.blocks.hotelChanged');
  assert.equal(blocks.blockLockKey(false), 'room.blocks.saveFirst');
});

// ─── (7) cột + i18n ───────────────────────────────────────────────────────────

test('cột khai ở *.columns.ts: khoá cột ⊆ trường DTO (trừ stt / actions / cột tổng hợp), nhãn là khoá i18n có thật ở vi + en', () => {
  const lookup = (bundle, key) => key.split('.').slice(1).reduce((node, part) => node?.[part], bundle.room);
  const sets = [
    [columns.CONNECTION_COLUMNS, fieldsOf(blocksModel, 'RoomConnectionDTO'), ['stt', 'actions', 'status']],
    [columns.NOTE_COLUMNS, fieldsOf(blocksModel, 'RoomAdvancedNoteDTO'), ['stt', 'actions']],
    [bulkColumns.GATE_COLUMNS, fieldsOf(model, 'RoomGateItemDTO'), ['stt']],
    [bulkColumns.RANGE_COLUMNS, fieldsOf(model, 'RoomRangeItemDTO'), []],
  ];
  for (const [cols, dtoFields, synthetic] of sets) {
    assert.ok(dtoFields.length >= 4, 'đọc được trường DTO từ mã model');
    for (const c of cols) {
      if (!synthetic.includes(c.key)) assert.ok(dtoFields.includes(c.key), `cột ${c.key} không có trong DTO (${dtoFields.join(', ')})`);
      if (c.label) for (const [lang, bundle] of [['vi', vi], ['en', en]]) assert.ok(typeof lookup(bundle, c.label) === 'string', `thiếu nhãn ${c.label} (${lang})`);
    }
  }
  assert.equal(columns.CONNECTION_COLUMNS.find((c) => c.key === 'status').value({ otherStatus: false }), false, 'cột Trạng thái đọc `otherStatus`');
});

test('i18n: vi và en cùng bộ khoá lá; hộp B24 đủ năm khoá, summary nhận {{gate}} + {{n}}; các câu có tham số; mọi khoá nhãn của form / lưới có mặt', () => {
  assert.deepEqual(Object.keys(vi), ['room']);
  assert.deepEqual(Object.keys(en), ['room']);
  assert.deepEqual(leaves(vi), leaves(en));
  for (const key of confirm.countConfirmI18nKeys('room.confirm.deactivateBulk')) {
    for (const [lang, bundle] of [['vi', vi], ['en', en]]) {
      const text = key.split('.').slice(1).reduce((node, part) => node?.[part], bundle.room);
      assert.ok(typeof text === 'string' && text.length > 0, `thiếu ${key} (${lang})`);
    }
  }
  for (const bundle of [vi, en]) {
    const r = bundle.room;
    assert.ok(r.confirm.deactivateBulk.summary.includes('{{gate}}') && r.confirm.deactivateBulk.summary.includes('{{n}}'), 'summary nhận {{gate}} (summaryParams) và {{n}} (tổng của helper lõi)');
    assert.ok(r.confirm.deactivateBulk.line.includes('{{code}}') && r.confirm.deactivateBulk.line.includes('{{n}}'));
    assert.ok(r.deleteBlocked.includes('{{n}}') && r.codeLocked === undefined, 'đã bỏ khoá Mã theo đếm tham chiếu (dev 2026-12-09)');
    assert.ok(r.confirm.save.title.includes('{{code}}') && r.confirm.blocked.title.includes('{{code}}') && r.confirm.delete.message.includes('{{code}}'));
    assert.ok(r.confirm.save.refLine.includes('{{table}}') && r.confirm.save.refLine.includes('{{n}}'));
    assert.ok(r.orderRange.includes('{{min}}') && r.orderRange.includes('{{max}}'));
    assert.ok(r.chipAria.includes('{{label}}') && r.chipAria.includes('{{count}}'));
    for (const t of ['ReservationRoom', 'ReservationRoomPrice', 'RoomMoveHistory', 'StayDeclaration', 'RoomBlock', 'Transaction', 'Complaint', 'BatchOperationItem']) assert.ok(r.refTable[t], `thiếu refTable.${t}`);
    for (const k of ['VALID', 'SKIPPED', 'BLOCKED', 'CREATED', 'FAILED']) assert.ok(r.range.result[k], `thiếu range.result.${k}`);
  }
  for (const key of ['zoneId', 'zoneName', 'floorId', 'floorName', 'roomTypeId', 'roomTypeName', 'code', 'order', 'status', 'status-label', 'createdDate', 'updatedDate', 'housekeepingStatus', 'prefix', 'startNumber', 'count', 'step', 'digits', 'ack',
    'sectionPlace', 'sectionInfo', 'title', 'title-l', 'modal-create', 'modal-edit', 'helpTitle', 'helpBody', 'emptyNoZone']) {
    assert.ok(vi.room[key], `thiếu ${key} (vi)`);
    assert.ok(en.room[key], `thiếu ${key} (en)`);
  }
});

// ── review Room 2026-12-02: khoá lạc quan của Sửa + đổi khách sạn khi hộp đang mở + ô lọc mọi trạng thái ──────────────────────────────────

test('Khoá lạc quan: Sửa gửi expectedUpdatedDate = mốc bản ghi HIỆN TẠI (updatedDate, chưa sửa lần nào ⇒ createdDate) NGUYÊN chuỗi; thiếu mốc ⇒ null (máy chủ từ chối, KHÔNG gửi mốc giả)', async () => {
  const loadedStamp = await loadTs(join(APP, 'features', 'shared', 'catalog-edit-stamp.util.ts'));
  const stamp = loadedStamp.mod;
  loadedStamp.cleanup();
  const payload = util.buildEditPayload(raw(), false);
  const sent = stamp.withEditStamp(payload, { createdDate: '2026-01-01T08:00:00', updatedDate: '2026-02-03T09:10:11.1234567' });
  assert.equal(sent.expectedUpdatedDate, '2026-02-03T09:10:11.1234567');
  assert.equal(stamp.withEditStamp(payload, { createdDate: '2026-01-01T08:00:00', updatedDate: null }).expectedUpdatedDate, '2026-01-01T08:00:00', 'chưa sửa lần nào ⇒ createdDate');
  assert.equal(stamp.withEditStamp(payload, null).expectedUpdatedDate, null);
  assert.equal(stamp.withEditStamp(payload, { createdDate: '2026-01-01T08:00:00', updatedDate: '' }).expectedUpdatedDate, null, 'updatedDate sai dạng ⇒ KHÔNG rơi về createdDate (sẽ ERR-STATE oan)');
  assert.equal(stamp.isStaleReply({ ok: false, field: 'ExpectedUpdatedDate' }), true);
  assert.equal(stamp.isStaleReply({ ok: false, field: 'Code' }), false);
  assert.equal(stamp.isStaleReply({ ok: true, field: 'ExpectedUpdatedDate' }), false);
});

test('Ô lọc lưới: Khu vực / Loại phòng / Tầng gửi activeOnly=false (chọn được cả mục đã Ngừng); ô chọn của hộp Thêm / Sửa KHÔNG gửi (service.zoneSearchUrl / roomTypeSearchUrl trần)', async () => {
  const loadedModel = await loadTs(join(DIR, 'room.model.ts'));
  const model = loadedModel.mod;
  loadedModel.cleanup();
  assert.equal(model.ROOM_ZONE_FILTER_API, 'api/main/Room/SearchZones?activeOnly=false');
  assert.equal(model.ROOM_TYPE_FILTER_API, 'api/main/Room/SearchRoomTypes?activeOnly=false');
  assert.equal(model.ROOM_FLOOR_FILTER_API, 'api/main/Room/SearchFloors', 'chưa lọc khu vực ⇒ địa chỉ trần (BE trả rỗng)');
  assert.equal(util.floorFilterApi(null), 'api/main/Room/SearchFloors');
});

test('roomContextEffect: đổi ĐƠN VỊ khi hộp mở ⇒ hotelChanged + bỏ lựa chọn khu vực / tầng / loại; cùng đơn vị ⇒ chỉ nạp lại (giữ lựa chọn); chỉ account mới đổi khách sạn; «Tải lại tất cả» thủ công nạp lại', () => {
  const diff = util.roomContextEffect({ kind: 'account' }, 11, 22);
  assert.deepEqual(diff, { hotelChanged: true, reloadLookups: true, clearNote: true, clearCatalogSelection: true });
  const same = util.roomContextEffect({ kind: 'account' }, 11, 11);
  assert.deepEqual(same, { hotelChanged: false, reloadLookups: true, clearNote: true, clearCatalogSelection: false }, 'làm mới tài khoản cùng đơn vị: nạp lại, GIỮ loại phòng / khu vực đã chọn');
  assert.equal(util.roomContextEffect({ kind: 'catalog', manual: true }, 11, 22).hotelChanged, false, 'chỉ sự kiện account mới đổi khách sạn');
  assert.equal(util.roomContextEffect({ kind: 'catalog', manual: true }, 11, 11).reloadLookups, true);
  assert.deepEqual(util.roomContextEffect({ kind: 'catalog' }, 11, 22), { hotelChanged: false, reloadLookups: false, clearNote: false, clearCatalogSelection: false });
  assert.equal(util.roomContextEffect({ kind: 'account' }, null, 0).hotelChanged, false, 'null và 0 cùng nghĩa «chưa gắn đơn vị» (sameHotel)');
});

