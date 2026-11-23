// =============================================================================
// floor.util.test.mjs — canh các HÀM THUẦN của màn Tầng (src/app/features/main/floor/floor.util.ts) + cách màn nối chúng với helper lõi «đếm trước rồi xác nhận» và tệp i18n.
//   Vì sao: (1) Thêm gửi `zoneId`, Sửa KHÔNG gửi `zoneId` (khu vực BẤT BIẾN sau khi tạo, decisions #1) và cả hai KHÔNG gửi hotelId (A-83); ô số trống ⇒ null tường minh, KHÔNG âm thầm 0 (decisions #17);
//   (2) Thứ tự điền sẵn THEO KHU VỰC chỉ khi người dùng CHƯA gõ / xoá ô (dirty; chạm / rời ô / markAllAsTouched không tính), và khu vực đang chọn vẫn là khu vực đã hỏi — xoá trắng thì KHÔNG điền lại, phản hồi của khu vực cũ về muộn bị bỏ (R-02-03-9; PRD 9.13);
//   (3) khu vực điền sẵn từ bộ lọc của lưới CHỈ khi lọc đúng MỘT khu vực và khu vực đó đang Sử dụng (có trong danh sách của ô chọn) — decisions #21;
//   (4) hộp M6 (hàng loạt) TÍNH CẢ dòng sẽ bị chặn vào tổng và ghi «sẽ bị chặn (còn N phòng đang Sử dụng)» CHỈ ở dòng đó (decisions #8) — kiểm bằng helper lõi THẬT (`@ui/dialogs/count-confirm/count-confirm`) + khoá i18n THẬT;
//   (5) hộp M4 (Sửa): còn phòng đang Sử dụng ⇒ KHÔNG mở hộp, trả 'cancelled' kèm `blocked`; chỉ còn phòng đã ngừng ⇒ hỏi; không còn ⇒ đi thẳng; tiêu đề nêu Tên tầng (`titleParams`);
//   (6) i18n vi / en cùng bộ khoá lá và đủ khoá của hai hộp xác nhận.
//   Nguồn kiểm: floor.util.ts + count-confirm.ts của lõi nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG thêm gói npm, KHÔNG cần Angular / DOM). Giới hạn nói thẳng: chỉ kiểm hàm thuần + helper thuần + tệp i18n —
//   KHÔNG dựng component / gọi BE / vẽ hộp.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/floor.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

let util;
let confirm;
let cleanups = [];

before(async () => {
  const u = await loadTs(join(APP, 'features', 'main', 'floor', 'floor.util.ts'));
  util = u.mod;
  const c = await loadTs(resolve(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'dialogs', 'count-confirm', 'count-confirm.ts'));
  confirm = c.mod;
  cleanups = [u.cleanup, c.cleanup];
});

after(() => cleanups.forEach((fn) => fn?.()));

const I18N_DIR = join(APP, 'features', 'main', 'floor', 'i18n');
const vi = JSON.parse(readFileSync(join(I18N_DIR, 'vi.json'), 'utf8'));
const en = JSON.parse(readFileSync(join(I18N_DIR, 'en.json'), 'utf8'));

/** Giá trị thô GIỐNG `form.getRawValue()` của hộp: đủ ô, kể cả `id: 0` của chế độ Thêm và `zoneName` chỉ đọc. */
const raw = (over = {}) => ({ id: 0, zoneId: 4, zoneName: 'Khu A', code: '  T1 ', name: ' Tầng 1  ', order: 5, status: true, ...over });

/** Danh sách khoá lá của một đối tượng i18n lồng nhau (đường dẫn chấm), đã sắp. */
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();

/** Dịch giả lập dùng CHÍNH tệp vi.json: tra khoá `floor.…`, nội suy `{{x}}`; khoá thiếu ⇒ trả đúng tên khoá (như ngx-translate). */
const translate = {
  instant(key, params) {
    const text = key.split('.').slice(1).reduce((node, part) => (node && typeof node === 'object' ? node[part] : undefined), vi.floor);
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

test('buildSavePayload: Thêm có zoneId, KHÔNG id; đúng năm khoá; Mã / Tên đã cắt khoảng trắng', () => {
  const p = util.buildSavePayload(raw(), false);
  assert.deepEqual(Object.keys(JSON.parse(JSON.stringify(p))).sort(), ['code', 'name', 'order', 'status', 'zoneId']);
  assert.equal(p.zoneId, 4);
  assert.equal(p.code, 'T1');
  assert.equal(p.name, 'Tầng 1');
  assert.equal(p.order, 5);
});

test('buildSavePayload: Sửa có id, KHÔNG zoneId dù form / getRawValue mang zoneId (khu vực BẤT BIẾN — đột biến «thêm zoneId vào lệnh Sửa» phải ĐỎ)', () => {
  const wire = JSON.parse(JSON.stringify(util.buildSavePayload(raw({ id: 9, zoneId: 99 }), true)));
  assert.ok(!('zoneId' in wire) && !('ZoneId' in wire), 'thân Sửa không được có zoneId');
  assert.ok(!('zoneName' in wire), 'thân Sửa không được có zoneName (ô chỉ đọc)');
  assert.deepEqual(Object.keys(wire).sort(), ['code', 'id', 'name', 'order', 'status']);
  assert.equal(wire.id, 9);
});

test('buildSavePayload: thân gửi KHÔNG có hotelId dù form mang (HotelId do máy chủ suy từ vai trò, A-83 — đột biến «thêm hotelId» phải ĐỎ)', () => {
  for (const isEdit of [false, true]) {
    const wire = JSON.parse(JSON.stringify(util.buildSavePayload(raw({ id: 3, hotelId: 5, HotelId: 5 }), isEdit)));
    assert.ok(!('hotelId' in wire) && !('HotelId' in wire), `thân ${isEdit ? 'Sửa' : 'Thêm'} không được có hotelId`);
  }
});

test('buildSavePayload: ô số trống / lạ ⇒ null tường minh (không 0); Khu vực rỗng / 0 / lạ ⇒ null; Trạng thái luôn là bool', () => {
  const p = util.buildSavePayload(raw({ zoneId: '', order: null }), false);
  const wire = JSON.parse(JSON.stringify(p));
  assert.ok('order' in wire && wire.order === null, 'khoá order phải nằm trong thân gửi (null), không bị JSON bỏ mất');
  assert.ok('zoneId' in wire && wire.zoneId === null, 'khoá zoneId phải nằm trong thân Thêm (null)');
  for (const bad of [0, -3, 2.5, 'x', undefined, NaN]) assert.equal(util.buildSavePayload(raw({ zoneId: bad }), false).zoneId, null, `zoneId lạ ${String(bad)} ⇒ null`);
  assert.equal(util.buildSavePayload(raw({ order: '' }), true).order, null);
  assert.equal(util.buildSavePayload(raw({ order: '7' }), true).order, 7);
  assert.equal(util.buildSavePayload(raw({ status: undefined }), true).status, false);
  assert.equal(util.buildSavePayload(raw({ code: null, name: undefined }), false).code, '');
  assert.equal(util.buildSavePayload(raw({ zoneId: '4' }), false).zoneId, 4, 'chuỗi số hợp lệ ⇒ số');
});

test('nextOrderOf: chỉ nhận số NGUYÊN trong 0–9999; phản hồi lạ ⇒ null (không đoán)', () => {
  assert.equal(util.nextOrderOf({ order: 1 }), 1);
  assert.equal(util.nextOrderOf({ order: 0 }), 0);
  assert.equal(util.nextOrderOf({ order: 9999 }), 9999);
  for (const bad of [undefined, null, 'x', 7, [], {}, { order: -1 }, { order: 10000 }, { order: 2.5 }, { order: 'abc' }, { order: null }, { Order: 3 }]) {
    assert.equal(util.nextOrderOf(bad), null, `phải bỏ qua ${JSON.stringify(bad)}`);
  }
});

test('canApplyNextOrder: chỉ điền khi người dùng CHƯA gõ / xoá ô Thứ tự (dirty) và khu vực đang chọn vẫn là khu vực đã hỏi', () => {
  const ok = { requestedZoneId: 4, currentZoneId: 4, orderTouchedByUser: false };
  assert.equal(util.canApplyNextOrder(ok), true);
  assert.equal(util.canApplyNextOrder({ ...ok, currentZoneId: '4' }), true, 'khu vực dạng chuỗi số vẫn khớp');
  assert.equal(util.canApplyNextOrder({ ...ok, orderTouchedByUser: true }), false, 'đã gõ / xoá trắng (ô dirty) ⇒ KHÔNG điền (xoá trắng thì Lưu khoá, không điền lại — R-02-03-9)');
  assert.equal(util.canApplyNextOrder({ ...ok, currentZoneId: 5 }), false, 'đổi khu vực nhanh: phản hồi của khu vực cũ về muộn ⇒ bỏ');
  assert.equal(util.canApplyNextOrder({ ...ok, currentZoneId: null }), false, 'xoá khu vực ⇒ không điền');
  assert.equal(util.canApplyNextOrder({ ...ok, currentZoneId: '' }), false);
  assert.equal(util.canApplyNextOrder({ requestedZoneId: null, currentZoneId: null, orderTouchedByUser: false }), false, 'chưa chọn khu vực ⇒ ô Thứ tự để trống (PRD 9.13)');
});

test('zoneIdFromFilter: chỉ khi lưới lọc ĐÚNG MỘT khu vực (số / chuỗi số / mảng một phần tử); còn lại ⇒ null', () => {
  assert.equal(util.zoneIdFromFilter(3), 3);
  assert.equal(util.zoneIdFromFilter('3'), 3, 'URL ?zoneId=3 trả chuỗi');
  assert.equal(util.zoneIdFromFilter([3]), 3);
  assert.equal(util.zoneIdFromFilter(['3']), 3);
  for (const bad of [undefined, null, '', 0, -1, 'abc', 2.5, [], [1, 2], [''], {}, true]) assert.equal(util.zoneIdFromFilter(bad), null, `không điền sẵn với ${JSON.stringify(bad)}`);
});

test('zoneOptionsOf: giữ phần tử có id nguyên dương, tự dựng nhãn «Mã - Tên» khi thiếu; không phải mảng ⇒ rỗng', () => {
  const list = util.zoneOptionsOf([{ id: 1, code: 'A', name: 'Khu A', displayName: 'A - Khu A' }, { id: '2', code: 'B', name: 'Khu B' }, { id: 0, code: 'X' }, null, 'lạ', { code: 'Y' }]);
  assert.deepEqual(list.map((z) => z.id), [1, 2]);
  assert.equal(list[1].displayName, 'B - Khu B');
  for (const bad of [undefined, null, 'x', 7, {}]) assert.deepEqual(util.zoneOptionsOf(bad), []);
});

test('resolvePrefillZone: chỉ điền khi khu vực lọc có trong danh sách khu vực ĐANG Sử dụng của ô chọn (khu vực đã ngừng ⇒ không điền)', () => {
  const active = util.zoneOptionsOf([{ id: 1, code: 'A', name: 'A' }, { id: 4, code: 'D', name: 'D' }]);
  assert.equal(util.resolvePrefillZone(4, active), 4);
  assert.equal(util.resolvePrefillZone('4', active), 4);
  assert.equal(util.resolvePrefillZone(7, active), null, 'khu vực không có trong danh sách (đã ngừng / ngoài 20 mục) ⇒ KHÔNG điền');
  for (const bad of [null, undefined, '', 0, 'x']) assert.equal(util.resolvePrefillZone(bad, active), null);
  assert.equal(util.resolvePrefillZone(4, []), null);
});

test('isDeactivating: CHỈ khi đã lưu = true và form = false; giá trị lạ ⇒ false (không hỏi)', () => {
  assert.equal(util.isDeactivating(true, false), true);
  for (const [saved, next] of [[true, true], [false, false], [false, true], [undefined, false], [null, false], ['true', false], [true, undefined], [true, null], [1, 0]]) {
    assert.equal(util.isDeactivating(saved, next), false, `${String(saved)} → ${String(next)}`);
  }
});

test('activeRoomCountOf: đọc số phòng đang Sử dụng của dòng CountReferencesBatch; vắng / lạ / âm ⇒ 0', () => {
  assert.equal(util.activeRoomCountOf({ id: 1, code: 'A', name: 'A', count: 5, activeRoomCount: 2 }), 2);
  for (const bad of [undefined, null, 'x', 7, {}, { activeRoomCount: 'x' }, { activeRoomCount: -1 }, { activeRoomCount: null }, { activeRoomCount: NaN }, { activeCount: 3 }]) assert.equal(util.activeRoomCountOf(bad), 0, `phải bằng 0 với ${JSON.stringify(bad)}`);
});

test('M6: helper lõi + blockedBy = activeRoomCountOf ⇒ dòng bị chặn VẪN tính vào tổng, ghi chú «sẽ bị chặn (còn N phòng đang Sử dụng)» CHỈ ở dòng đó, mọi dòng đều hiện', async () => {
  const { shown, deps } = depsFor(true);
  const rows = [
    { id: 1, code: 'T1', name: 'Tầng 1', count: 3, activeRoomCount: 0 },
    { id: 2, code: 'T2', name: 'Tầng 2', count: 5, activeRoomCount: 2 },
    { id: 3, code: 'T3', name: 'Tầng 3', count: 1, activeRoomCount: 1 },
  ];
  const result = await confirm.countThenConfirmBulk({
    ids: [1, 2, 3],
    countApi: () => Promise.resolve({ status: true, data: rows }),
    i18nPrefix: 'floor.confirm.deactivateBulk',
    blockedBy: util.activeRoomCountOf,
  }, deps);
  assert.equal(result, 'proceed');
  assert.equal(shown.length, 1, 'MỘT hộp chung');
  const lines = shown[0].message.split('\n');
  assert.equal(lines[0], 'Các tầng đã chọn đang được tổng cộng 9 phòng tham chiếu:', 'tổng = 3 + 5 + 1: dòng bị chặn vẫn được tính');
  assert.deepEqual(lines.slice(1), [
    '• T1 – Tầng 1: 3 phòng',
    '• T2 – Tầng 2: 5 phòng — sẽ bị chặn (còn 2 phòng đang Sử dụng)',
    '• T3 – Tầng 3: 1 phòng — sẽ bị chặn (còn 1 phòng đang Sử dụng)',
  ]);
  assert.equal(shown[0].title, 'Ngừng sử dụng các tầng đã chọn?');
  assert.equal(shown[0].okLabel, 'Xác nhận');
  assert.equal(shown[0].cancelLabel, 'Từ chối');
});

test('M6: MỌI dòng đều bị chặn vẫn hiện hộp (không lọc dòng); Từ chối ⇒ cancelled; danh sách đếm rỗng ⇒ đi thẳng, KHÔNG hộp', async () => {
  const blocked = [{ id: 2, code: 'T2', name: 'Tầng 2', count: 5, activeRoomCount: 5 }];
  const a = depsFor(false);
  assert.equal(await confirm.countThenConfirmBulk({ ids: [2], countApi: () => Promise.resolve({ status: true, data: blocked }), i18nPrefix: 'floor.confirm.deactivateBulk', blockedBy: util.activeRoomCountOf }, a.deps), 'cancelled');
  assert.equal(a.shown.length, 1, 'hộp vẫn hiện dù mọi dòng bị chặn');
  const b = depsFor(true);
  assert.equal(await confirm.countThenConfirmBulk({ ids: [1], countApi: () => Promise.resolve({ status: true, data: [] }), i18nPrefix: 'floor.confirm.deactivateBulk', blockedBy: util.activeRoomCountOf }, b.deps), 'proceed');
  assert.equal(b.shown.length, 0, 'không còn tham chiếu ⇒ không hộp');
});

test('M6: dùng `activeCountOf` mặc định của lõi (đọc `activeCount`) cho dữ liệu của Floor ⇒ KHÔNG ghi chú chặn — vì BE Floor trả `activeRoomCount` (đột biến «bỏ blockedBy tay» phải ĐỎ)', async () => {
  const { shown, deps } = depsFor(true);
  await confirm.countThenConfirmBulk({ ids: [2], countApi: () => Promise.resolve({ status: true, data: [{ id: 2, code: 'T2', name: 'Tầng 2', count: 5, activeRoomCount: 2 }] }), i18nPrefix: 'floor.confirm.deactivateBulk', blockedBy: confirm.activeCountOf }, deps);
  assert.ok(!shown[0].message.includes('sẽ bị chặn'), 'activeCountOf mặc định không thấy activeRoomCount ⇒ phải truyền util.activeRoomCountOf');
});

test('M4: còn phòng ĐANG Sử dụng ⇒ KHÔNG mở hộp, cancelled kèm blocked; chỉ còn phòng đã ngừng ⇒ hỏi (tiêu đề nêu Tên tầng, dòng «Phòng: n»); không còn ⇒ đi thẳng; không đếm được ⇒ failed', async () => {
  const run = (data, answer = true, mode = 'dialog') => {
    const ctx = depsFor(answer);
    const promise = confirm.countThenConfirm({
      countApi: () => Promise.resolve(data),
      i18nPrefix: 'floor.confirm.deactivate',
      mode,
      titleParams: { name: 'Tầng 5' },
      blockedBy: confirm.activeCountOf,
      lineParams: (row) => ({ table: translate.instant(`floor.refTable.${row.tableName}`), n: row.count }),
    }, ctx.deps);
    return promise.then((res) => ({ res, shown: ctx.shown }));
  };

  const active = await run({ status: true, data: [{ tableName: 'Room', count: 4, activeCount: 3 }] });
  assert.equal(active.res.outcome, 'cancelled');
  assert.equal(active.res.blocked, 3, 'blocked = số phòng đang Sử dụng (màn dựa vào đây để biết «bị chặn», khác Huỷ M4)');
  assert.equal(active.shown.length, 0, 'KHÔNG mở hộp khi bị chặn (xác nhận cũng bị máy chủ chặn CHILD_ACTIVE)');

  const stopped = await run({ status: true, data: [{ tableName: 'Room', count: 2, activeCount: 0 }] }, false);
  assert.equal(stopped.res.outcome, 'cancelled');
  assert.equal(stopped.res.blocked, undefined, 'Huỷ M4 ⇒ KHÔNG có blocked (màn trả null, không ghi)');
  assert.equal(stopped.shown.length, 1);
  assert.equal(stopped.shown[0].title, "Ngừng sử dụng tầng 'Tầng 5'?");
  assert.deepEqual(stopped.shown[0].message.split('\n'), ['Tầng đang có 2 phòng đã ngừng sử dụng tham chiếu', '• Phòng: 2']);
  assert.equal(stopped.shown[0].okLabel, 'Ngừng sử dụng');
  assert.equal(stopped.shown[0].cancelLabel, 'Huỷ');

  const accepted = await run({ status: true, data: [{ tableName: 'Room', count: 2, activeCount: 0 }] }, true);
  assert.equal(accepted.res.outcome, 'proceed');

  const none = await run({ status: true, data: [] });
  assert.equal(none.res.outcome, 'proceed');
  assert.equal(none.shown.length, 0);

  for (const bad of [{ status: false, message: 'Lỗi BE' }, { status: true, data: 'x' }, { status: true, data: [{ tableName: 'Room' }] }, undefined]) {
    const failed = await run(bad);
    assert.equal(failed.res.outcome, 'failed', `không đếm được (${JSON.stringify(bad)}) ⇒ failed ⇒ KHÔNG ghi (fail-closed)`);
    assert.equal(failed.shown.length, 0);
  }
});

test('i18n: vi và en cùng bộ khoá lá; hai hộp xác nhận đủ năm khoá + blockedNote nhận {{n}}; có tham số tên tầng / khu vực', () => {
  assert.deepEqual(Object.keys(vi), ['floor']);
  assert.deepEqual(Object.keys(en), ['floor']);
  assert.deepEqual(leaves(vi), leaves(en));
  for (const [prefix, withBlockedNote] of [['floor.confirm.deactivate', false], ['floor.confirm.deactivateBulk', true]]) {
    for (const key of confirm.countConfirmI18nKeys(prefix, withBlockedNote)) {
      for (const [lang, bundle] of [['vi', vi], ['en', en]]) {
        const text = key.split('.').slice(1).reduce((node, part) => node?.[part], bundle.floor);
        assert.ok(typeof text === 'string' && text.length > 0, `thiếu ${key} (${lang})`);
      }
    }
  }
  for (const bundle of [vi, en]) {
    assert.ok(bundle.floor.confirm.deactivateBulk.blockedNote.includes('{{n}}'), 'blockedNote phải nhận {{n}} (helper lõi truyền { n })');
    assert.ok(bundle.floor.confirm.deactivate.title.includes('{{name}}'), 'tiêu đề M4 phải nêu Tên tầng ({{name}} — titleParams)');
    assert.ok(bundle.floor.confirm.delete.message.includes('{{name}}') && bundle.floor.confirm.delete.message.includes('{{zone}}'), 'M3 phải nêu Tên tầng + Khu vực');
    assert.ok(bundle.floor.deleteBlocked.includes('{{n}}'));
    assert.ok(bundle.floor.chipAria.includes('{{label}}') && bundle.floor.chipAria.includes('{{count}}'));
    assert.ok(bundle.floor.refTable.Room, 'thiếu refTable.Room');
  }
  // Mỗi ô của form có nhãn (UI-11) + các khoá màn danh sách / hộp dùng.
  for (const key of ['zoneId', 'zoneName', 'code', 'name', 'order', 'status', 'status-label', 'createdDate', 'updatedDate', 'sectionMain', 'sectionSetting', 'zonePlaceholder', 'zoneSearch', 'helpTitle', 'helpBody', 'emptyNoZone']) {
    assert.ok(vi.floor[key], `thiếu ${key} (vi)`);
    assert.ok(en.floor[key], `thiếu ${key} (en)`);
  }
  // Không còn khoá của luồng cũ (note nhúng trong dòng) — tránh hiện ghi chú chặn hai lần.
  assert.ok(!vi.floor.confirm.deactivateBulk.line.includes('{{note}}'), 'dòng M6 không còn {{note}}: ghi chú chặn do helper lõi nối qua blockedNote');
});
