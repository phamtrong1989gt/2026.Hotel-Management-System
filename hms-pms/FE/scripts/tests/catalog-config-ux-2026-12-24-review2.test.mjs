// =============================================================================
// catalog-config-ux-2026-12-24-review2.test.mjs — canh đợt SỬA sau review độc lập 2026-12-24 (dev chốt mặc định) cho cụm CẤU HÌNH PMS:
//   NotificationTemplate, NotificationRule, Room, Floor, Service, ShiftDefinition, GuestClass. Chỉ FE (không đổi nghiệp vụ / BE).
//   R11     ĐÃ HUỶ theo điều phối (380px là quyết định dev 2026-12-09, do lot5-ui-ux.test.mjs canh) — không có ca ở đây.
//   R12-H a Phòng: danh sách KHU VỰC đầy cỡ trần (≥ 20) ⇒ ô lọc Khu vực VÀ ô lọc Tầng về select-api (tầng nạp theo từng khu vực của danh sách bị cắt nên cũng thiếu) — hàm thuần + CHẠY THẬT `applyFilterLookups`.
//   R12-H b Tầng / Dịch vụ: nạp danh sách ô lọc LỖI ⇒ về select-api (không để ô chọn mở ra rỗng) — CHẠY THẬT bộ nạp của dự án + `applyZoneFilter` / `applyServiceTypeFilter` rút nguyên văn từ component.
//   R12-H c Phòng: «Tải lại tất cả» (`catalog` + `manual`) nạp lại cả ba danh sách ô lọc; phản hồi của lượt cũ bị bỏ — CHẠY THẬT `onContextChanged` / `loadFilterLookups`.
//   R12-H d `helpBody` của Danh mục ca / Hạng khách khớp chữ hiện hành («Ngừng sử dụng», «Sử dụng lại»; không «Ngừng dùng», «Không sử dụng»).
//   Cách làm: hàm thuần nạp bằng `_ts-loader`; các thành viên của component được TRÍCH NGUYÊN VĂN rồi chạy với stub tối thiểu (rxjs thật, bộ nạp `createUnitOptionsLoader` thật).
//   Đột biến thử trên BẢN SAO: đặt `CATALOG_UX_MAIN` trỏ tới `<bản sao>/features/main` (bản sao CẢ thư mục `features` để import `../../shared` còn đúng) đã bị phá ⇒ test PHẢI đỏ.
//   Chạy: `node --test scripts/tests/catalog-config-ux-2026-12-24-review2.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import ts from 'typescript';
import { Subject, forkJoin, map, of, switchMap, throwError } from 'rxjs';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const MAIN = process.env.CATALOG_UX_MAIN || join(APP, 'features', 'main');
const readRaw = (...p) => readFileSync(join(MAIN, ...p), 'utf8').replace(/\r\n/g, '\n');
/** Chỉ MÃ: bỏ chú thích khối, dòng và HTML. */
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readRaw(...p));

const cleanups = [];
let roomUtil; let floorUtil; let servicePayload; let unitOptions;

before(async () => {
  const room = await loadTs(join(MAIN, 'room', 'room.util.ts'));
  const floor = await loadTs(join(MAIN, 'floor', 'floor.util.ts'));
  const service = await loadTs(join(MAIN, 'service', 'service-payload.util.ts'));
  const shared = await loadTs(join(APP, 'features', 'shared', 'unit-options.util.ts'));   // bộ nạp dùng chung — KHÔNG đột biến
  roomUtil = room.mod; floorUtil = floor.mod; servicePayload = service.mod; unitOptions = shared.mod;
  cleanups.push(room.cleanup, floor.cleanup, service.cleanup, shared.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

/** Trích NGUYÊN VĂN các thành viên của lớp (theo mẫu), biên dịch thành lớp chạy được với `deps` làm tên tự do. */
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

/** Ô lọc select-api giả của lõi (`findSelectApi`): chỉ cần `type` + địa chỉ + tham số. */
const findSelectApiStub = (api, opts) => ({ type: 'select-api', api, ...opts });
const noopDestroy = () => (source) => source;   // `takeUntilDestroyed` giả: không huỷ

// ── R12-H a: danh sách khu vực chạm trần ───────────────────────────────────────────────────────────────────────────────────────

test('R12-H a (hàm thuần): khu vực đầy cỡ trần ⇒ ô Khu vực VÀ ô Tầng về select-api; tầng đầy ⇒ chỉ ô Tầng; loại phòng đầy ⇒ chỉ ô Loại phòng; dưới trần ⇒ cả ba chọn sẵn', () => {
  const cap = roomUtil.ROOM_FILTER_LOOKUP_CAP;
  assert.equal(cap, 20);
  const none = { zoneApi: false, floorApi: false, roomTypeApi: false };
  assert.deepEqual(roomUtil.filterModesOf(3, [2, 5, 0], 4), none);
  assert.deepEqual(roomUtil.filterModesOf(19, [19, 19], 19), none, '19 mục chưa chạm trần');
  assert.deepEqual(roomUtil.filterModesOf(0, [], 0), none, 'khách sạn chưa có gì');
  assert.deepEqual(roomUtil.filterModesOf(20, [1, 1], 4), { zoneApi: true, floorApi: true, roomTypeApi: false }, 'khu vực chạm trần 20 ⇒ tầng thiếu theo');
  assert.deepEqual(roomUtil.filterModesOf(25, [], 0), { zoneApi: true, floorApi: true, roomTypeApi: false });
  assert.deepEqual(roomUtil.filterModesOf(3, [2, 20, 1], 4), { zoneApi: false, floorApi: true, roomTypeApi: false }, 'một khu vực đủ 20 tầng ⇒ chỉ ô Tầng');
  assert.deepEqual(roomUtil.filterModesOf(3, [2, 2, 1], 20), { zoneApi: false, floorApi: false, roomTypeApi: true });
  assert.deepEqual(roomUtil.filterModesOf(3, [2], 4, 3), { zoneApi: true, floorApi: true, roomTypeApi: true }, 'trần tuỳ chỉnh');
});

/** Phong bì thành công / lỗi giả của máy chủ (khớp stub `responseAdapter` bên dưới). */
const okEnvelope = (data) => ({ ok: true, data });
const failEnvelope = { ok: false, data: null };
/** `n` mục `{ id, code, name }` bắt đầu từ `from`. */
const rowsOf = (n, label, from = 1) => Array.from({ length: n }, (_, i) => ({ id: from + i, code: `${label}${from + i}`, name: `${label} ${from + i}` }));

/** Dựng Phòng THẬT một phần (nạp / áp ô lọc / «Tải lại tất cả») với dịch vụ giả có nhật ký gọi. `source` có thể đổi giữa các bước. */
function makeRoom() {
  const Harness = harnessOf(['room', 'room.component.ts'], [
    /^ {2}private zoneFindSelect\(\): FindDef \{.*\}$/m,
    /^ {2}private floorFindSelect\(\): FindDef \{.*\}$/m,
    /^ {2}private roomTypeFindSelect\(\): FindDef \{.*\}$/m,
    /^ {2}private loadFilterLookups\(\): void \{[\s\S]*?\n {2}\}/m,
    /^ {2}private applyFilterLookups\([\s\S]*?\n {2}\}/m,
    /^ {2}private reloadFilterLookups\(\): void \{[\s\S]*?\n {2}\}/m,
    /^ {2}private setFilterModes\([\s\S]*?\n {2}\}/m,
    /^ {2}protected override onContextChanged\(change: ContextChange\): void \{[\s\S]*?\n {2}\}/m,
  ], {
    forkJoin, switchMap, map, of, takeUntilDestroyed: noopDestroy, findSelectApi: findSelectApiStub,
    optionsOf: roomUtil.optionsOf, filterOptionsOf: roomUtil.filterOptionsOf, floorFilterOptionsOf: roomUtil.floorFilterOptionsOf, filterModesOf: roomUtil.filterModesOf,
    floorFilterApi: roomUtil.floorFilterApi, zoneIdFromFilter: roomUtil.zoneIdFromFilter, ROOM_ZONE_FILTER_API: 'api/zones', ROOM_TYPE_FILTER_API: 'api/types',
  });
  const h = new Harness();
  const log = [];
  const source = { zones: () => of(okEnvelope([])), floors: () => of(okEnvelope([])), types: () => of(okEnvelope([])) };
  Object.assign(h, {
    zoneFilterOptions: [], floorFilterOptions: [], roomTypeFilterOptions: [],
    zoneFilterIsApi: false, floorFilterIsApi: false, roomTypeFilterIsApi: false, filterLookupsRequested: false, filterLookupsTurn: 0, floorFilterZone: null,
    params: {}, updates: 0, updateTableColumns: () => { h.updates++; }, cdr: { markForCheck: () => {} },
    destroyRef: {}, hasRole: () => true, roleKey: { Index: 'Room.Index' },
    responseAdapter: { mutation: (res) => ({ ok: res.ok }), payload: (res) => res.data },
    service: {
      searchFilterZones: () => { log.push('zones'); return source.zones(); },
      searchFilterFloors: (zoneId) => { log.push(`floors:${zoneId}`); return source.floors(zoneId); },
      searchFilterRoomTypes: () => { log.push('types'); return source.types(); },
    },
    roleContext: { currentDepartment: 7 }, loadedDepartment: 7,
  });
  h.columnConfigs = [
    { key: 'zoneName', find: h.zoneFindSelect() }, { key: 'floorName', find: h.floorFindSelect() }, { key: 'roomTypeName', find: h.roomTypeFindSelect() },
  ];
  const kinds = () => Object.fromEntries(h.columnConfigs.map((c) => [c.key, c.find.type]));
  return { h, log, source, kinds };
}

/** Nguồn dữ liệu: `zones` khu vực; mỗi khu vực `floorsPerZone` tầng (hoặc hàm theo id khu vực); `types` loại phòng. */
function serve(source, { zones, floorsPerZone = 1, types = 3, floorBase = 100 }) {
  source.zones = () => of(okEnvelope(rowsOf(zones, 'Z')));
  source.floors = (zoneId) => of(okEnvelope(rowsOf(typeof floorsPerZone === 'function' ? floorsPerZone(zoneId) : floorsPerZone, 'F', floorBase * zoneId)));
  source.types = () => of(okEnvelope(rowsOf(types, 'T')));
}

test('R12-H a (chạy thật): 20 khu vực ⇒ ô Khu vực gõ-tìm (select-api) VÀ ô Tầng cũng gõ-tìm; 19 khu vực ⇒ cả hai chọn sẵn đủ danh sách', () => {
  const small = makeRoom();
  serve(small.source, { zones: 19, floorsPerZone: 2, types: 4 });
  small.h.loadFilterLookups();
  assert.deepEqual(small.kinds(), { zoneName: 'select', floorName: 'select', roomTypeName: 'select' });
  assert.equal(small.h.zoneFilterOptions.length, 19);
  assert.equal(small.h.floorFilterOptions.length, 38, 'tầng của cả 19 khu vực');
  assert.equal(small.h.roomTypeFilterOptions.length, 4);

  const capped = makeRoom();
  serve(capped.source, { zones: 20, floorsPerZone: 2, types: 4 });
  capped.h.loadFilterLookups();
  assert.deepEqual(capped.kinds(), { zoneName: 'select-api', floorName: 'select-api', roomTypeName: 'select' }, 'khu vực chạm trần ⇒ khu vực + tầng về select-api, loại phòng giữ chọn sẵn');
  assert.equal(capped.h.columnConfigs[0].find.api, 'api/zones');
  assert.ok(capped.h.updates >= 1, 'cột được cập nhật');
});

test('R12-H a (chạy thật): một khu vực đủ 20 tầng ⇒ chỉ ô Tầng gõ-tìm; loại phòng đủ 20 ⇒ chỉ ô Loại phòng gõ-tìm', () => {
  const floors = makeRoom();
  serve(floors.source, { zones: 3, floorsPerZone: (zoneId) => (zoneId === 2 ? 20 : 2), types: 4 });
  floors.h.loadFilterLookups();
  assert.deepEqual(floors.kinds(), { zoneName: 'select', floorName: 'select-api', roomTypeName: 'select' });
  const types = makeRoom();
  serve(types.source, { zones: 3, floorsPerZone: 2, types: 20 });
  types.h.loadFilterLookups();
  assert.deepEqual(types.kinds(), { zoneName: 'select', floorName: 'select', roomTypeName: 'select-api' });
});

// ── R12-H c: «Tải lại tất cả» ─────────────────────────────────────────────────────────────────────────────────────────────────────

test('R12-H c (chạy thật): «Tải lại tất cả» (catalog + manual) nạp lại CẢ BA danh sách ô lọc và tính lại kiểu ô; catalog không manual / keys thì KHÔNG nạp', () => {
  const { h, log, source, kinds } = makeRoom();
  serve(source, { zones: 3, floorsPerZone: 1, types: 2 });
  h.loadFilterLookups();
  assert.deepEqual(log, ['zones', 'types', 'floors:1', 'floors:2', 'floors:3'], 'lượt nạp đầu: khu vực + loại phòng, rồi tầng của từng khu vực');
  const first = log.length;
  assert.equal(h.zoneFilterOptions.length, 3);
  assert.equal(h.roomTypeFilterOptions.length, 2);
  for (const change of [{ kind: 'catalog' }, { kind: 'catalog', manual: false }, { kind: 'catalog', keys: ['roomTypes'] }]) {
    h.onContextChanged(change);
    assert.equal(log.length, first, `${JSON.stringify(change)} không được nạp lại`);
  }
  // khu vực / loại phòng mới thêm sau khi mở màn, lần này nhiều tới trần ⇒ nạp lại phải thấy và đổi kiểu ô
  serve(source, { zones: 4, floorsPerZone: 1, types: 20 });
  h.onContextChanged({ kind: 'catalog', manual: true });
  assert.ok(log.length > first, 'đã gọi máy chủ lại');
  assert.equal(log.slice(first).filter((x) => x === 'zones').length, 1);
  assert.equal(log.slice(first).filter((x) => x === 'types').length, 1);
  assert.equal(log.slice(first).filter((x) => x.startsWith('floors:')).length, 4, 'tầng của cả 4 khu vực');
  assert.equal(h.zoneFilterOptions.length, 4);
  assert.equal(h.floorFilterOptions.length, 4);
  assert.equal(h.roomTypeFilterOptions.length, 20);
  assert.deepEqual(kinds(), { zoneName: 'select', floorName: 'select', roomTypeName: 'select-api' });
});

test('R12-H c (chạy thật): «Tải lại tất cả» khi phản hồi lượt trước còn treo ⇒ phản hồi muộn của lượt cũ bị bỏ; thiếu quyền Index ⇒ không gọi', () => {
  const { h, source } = makeRoom();
  const stale = new Subject();
  source.zones = () => stale;
  source.floors = () => of(okEnvelope([]));
  source.types = () => of(okEnvelope(rowsOf(2, 'T')));
  h.loadFilterLookups();                                              // lượt 1 đang treo (chờ khu vực)
  serve(source, { zones: 5, floorsPerZone: 1, types: 3 });
  h.onContextChanged({ kind: 'catalog', manual: true });              // lượt 2 xong ngay
  assert.equal(h.zoneFilterOptions.length, 5);
  stale.next(okEnvelope(rowsOf(2, 'OLD')));                           // lượt 1 về muộn
  stale.complete();
  assert.equal(h.zoneFilterOptions.length, 5, 'kết quả lượt cũ không được ghi đè');
  assert.ok(h.zoneFilterOptions.every((z) => !z.name.startsWith('OLD')));

  const denied = makeRoom();
  denied.h.hasRole = () => false;
  serve(denied.source, { zones: 3 });
  denied.h.onContextChanged({ kind: 'catalog', manual: true });
  assert.deepEqual(denied.log, []);
});

test('R12-H c (nối dây): `onContextChanged` của Phòng gọi `reloadFilterLookups` TRƯỚC khi rẽ nhánh `account`', () => {
  const src = read('room', 'room.component.ts');
  const body = /protected override onContextChanged\(change: ContextChange\): void \{[\s\S]*?\n {2}\}/.exec(src)?.[0] ?? '';
  assert.ok(body.indexOf("change.kind === 'catalog' && change.manual === true") >= 0, 'nhánh «Tải lại tất cả»');
  assert.ok(body.indexOf('this.reloadFilterLookups()') < body.indexOf("change.kind !== 'account'"), 'nhánh catalog đứng trước nhánh account');
});

// ── R12-H b: nạp danh sách lọc lỗi ──────────────────────────────────────────────────────────────────────────────────────────────

/** Dựng Tầng THẬT một phần (bộ nạp + `applyZoneFilter`) với `searchZones` giả; `answer` là hàm trả luồng cho mỗi lần gọi. */
function makeFloor() {
  const Harness = harnessOf(['floor', 'floor.component.ts'], [
    /^ {2}private readonly zoneLoader = createUnitOptionsLoader\([\s\S]*?\n {2}\);/m,
    /^ {2}private applyZoneFilter\([\s\S]*?\n {2}\}/m,
    /^ {2}private loadZoneFilter\(\): void \{[\s\S]*?\n {2}\}/m,
  ], {
    createUnitOptionsLoader: unitOptions.createUnitOptionsLoader, unitOptionsOf: unitOptions.unitOptionsOf, takeUntilDestroyed: noopDestroy,
    lookupMayBeTruncated: floorUtil.lookupMayBeTruncated, FLOOR_ZONE_LOOKUP_CAP: floorUtil.FLOOR_ZONE_LOOKUP_CAP, findSelectApi: findSelectApiStub, FLOOR_ZONE_FILTER_API: 'api/zones',
  });
  const h = new Harness();
  const state = { answer: () => of(okEnvelope([])), calls: 0 };
  Object.assign(h, {
    zoneFilterOptions: [], updates: 0, updateTableColumns: () => { h.updates++; }, cdr: { markForCheck: () => {} },
    destroyRef: {}, hasRole: () => true, roleKey: { Index: 'Floor.Index' },
    responseAdapter: { mutation: (res) => ({ ok: res.ok }), payload: (res) => res.data },
    service: { searchZones: () => { state.calls++; return state.answer(); } },
  });
  h.columnConfigs = [{ key: 'zoneName', find: { type: 'select', items: () => h.zoneFilterOptions, param: 'zoneId' } }];
  return { h, state, kind: () => h.columnConfigs[0].find.type };
}

test('R12-H b Tầng (chạy thật): nạp khu vực LỖI (phong bì lỗi hoặc lỗi mạng) ⇒ ô lọc Khu vực về select-api, KHÔNG chọn sẵn danh sách rỗng; lượt sau nạp được ⇒ chọn sẵn lại', () => {
  for (const failure of [() => of(failEnvelope), () => throwError(() => new Error('mạng')), () => of(okEnvelope('không phải mảng'))]) {
    const { h, state, kind } = makeFloor();
    state.answer = failure;
    h.loadZoneFilter();
    assert.equal(kind(), 'select-api', 'lỗi ⇒ gõ-tìm');
    assert.equal(h.columnConfigs[0].find.api, 'api/zones');
    assert.equal(h.zoneFilterOptions.length, 0);
    state.answer = () => of(okEnvelope(rowsOf(5, 'Z')));              // lượt tải lưới kế tiếp: bộ nạp thấy lượt trước lỗi ⇒ gọi lại
    h.loadZoneFilter();
    assert.equal(state.calls, 2);
    assert.equal(kind(), 'select', 'nạp được 5 khu vực ⇒ chọn sẵn');
    assert.equal(h.zoneFilterOptions.length, 5);
  }
});

test('R12-H b Tầng (chạy thật): đầy cỡ trần ⇒ select-api; đang nạp lại (reset) giữ nguyên kiểu hiện có, không nháy về ô rỗng; 19 mục ⇒ chọn sẵn', () => {
  const { h, state, kind } = makeFloor();
  state.answer = () => of(okEnvelope(rowsOf(20, 'Z')));
  h.loadZoneFilter();
  assert.equal(kind(), 'select-api', '20 khu vực = chạm trần');
  const updates = h.updates;
  h.zoneLoader.reset();                                               // đổi khách sạn / «Tải lại tất cả» ⇒ apply([], 'loading')
  assert.equal(kind(), 'select-api', 'đang nạp: giữ kiểu hiện có');
  assert.equal(h.updates, updates, 'không dựng lại cột khi chỉ đang nạp');
  state.answer = () => of(okEnvelope(rowsOf(19, 'Z')));
  h.loadZoneFilter();
  assert.equal(kind(), 'select');
  const loading = makeFloor();
  loading.state.answer = () => new Subject();                         // lượt nạp treo: ô chọn sẵn (rỗng tạm) như trước, không đổi kiểu
  loading.h.loadZoneFilter();
  assert.equal(loading.kind(), 'select');
  assert.equal(loading.h.updates, 0);
});

/** Dựng Dịch vụ THẬT một phần (bộ nạp loại dịch vụ + `applyServiceTypeFilter`). */
function makeService() {
  const DestroyRef = Symbol('DestroyRef');
  const Harness = harnessOf(['service', 'service.component.ts'], [
    /^ {2}private readonly serviceTypeLoader = createUnitOptionsLoader\([\s\S]*?\n {2}\);/m,
    /^ {2}private applyServiceTypeFilter\([\s\S]*?\n {2}\}/m,
    /^ {2}private loadServiceTypes\(\): void \{[\s\S]*?\n {2}\}/m,
  ], {
    createUnitOptionsLoader: unitOptions.createUnitOptionsLoader, unitOptionsOf: unitOptions.unitOptionsOf, takeUntilDestroyed: noopDestroy, DestroyRef,
    lookupMayBeTruncated: servicePayload.lookupMayBeTruncated, SERVICE_TYPE_LOOKUP_CAP: servicePayload.SERVICE_TYPE_LOOKUP_CAP, findSelectApi: findSelectApiStub, SERVICE_TYPE_FILTER_API: 'api/service-types',
  });
  const h = new Harness();
  const state = { answer: () => of(okEnvelope([])), calls: 0 };
  Object.assign(h, {
    serviceTypeFilterOptions: [], updates: 0, updateTableColumns: () => { h.updates++; }, cdr: { markForCheck: () => {} },
    injector: { get: () => ({}) }, hasRole: () => true, roleKey: { Index: 'Service.Index' },
    responseAdapter: { mutation: (res) => ({ ok: res.ok }), payload: (res) => res.data },
    service: { searchServiceTypeFilter: () => { state.calls++; return state.answer(); } },
  });
  h.columnConfigs = [{ key: 'serviceTypeName', find: { type: 'select', items: () => h.serviceTypeFilterOptions, param: 'serviceTypeId' } }];
  return { h, state, kind: () => h.columnConfigs[0].find.type };
}

test('R12-H b Dịch vụ (chạy thật): nạp loại dịch vụ LỖI ⇒ ô lọc về select-api; lượt sau nạp được ⇒ chọn sẵn; đầy cỡ trần 50 ⇒ select-api; đang nạp giữ kiểu', () => {
  for (const failure of [() => of(failEnvelope), () => throwError(() => new Error('mạng')), () => of(okEnvelope(null))]) {
    const { h, state, kind } = makeService();
    state.answer = failure;
    h.loadServiceTypes();
    assert.equal(kind(), 'select-api', 'lỗi ⇒ gõ-tìm');
    assert.equal(h.columnConfigs[0].find.api, 'api/service-types');
    state.answer = () => of(okEnvelope(rowsOf(6, 'S')));
    h.loadServiceTypes();
    assert.equal(state.calls, 2);
    assert.equal(kind(), 'select');
    assert.equal(h.serviceTypeFilterOptions.length, 6);
  }
  const { h, state, kind } = makeService();
  state.answer = () => of(okEnvelope(rowsOf(servicePayload.SERVICE_TYPE_LOOKUP_CAP, 'S')));
  h.loadServiceTypes();
  assert.equal(kind(), 'select-api', 'đủ 50 = chạm trần');
  h.serviceTypeLoader.reset();
  assert.equal(kind(), 'select-api', 'đang nạp: giữ kiểu hiện có');
  state.answer = () => of(okEnvelope(rowsOf(49, 'S')));
  h.loadServiceTypes();
  assert.equal(kind(), 'select');
});

test('R12-H b (nối dây): bộ nạp của Tầng / Dịch vụ chuyển trạng thái nạp cho hàm áp ô lọc (không bỏ rơi tham số thứ hai)', () => {
  const floor = read('floor', 'floor.component.ts');
  assert.match(floor, /\(options, state\) => this\.applyZoneFilter\(options, state\)/);
  assert.match(floor, /private applyZoneFilter\(options: UnitOption\[\], state: UnitOptionsState\): void/);
  const service = read('service', 'service.component.ts');
  assert.match(service, /\(options, state\) => this\.applyServiceTypeFilter\(options, state\)/);
  assert.match(service, /private applyServiceTypeFilter\(options: UnitOption\[\], state: UnitOptionsState\): void/);
});

// ── R12-H d: helpBody ────────────────────────────────────────────────────────────────────────────────────────────────────────────

test('R12-H d: helpBody của Danh mục ca nêu đúng nhãn nút dòng hiện hành («Ngừng sử dụng» / «Sử dụng lại»), không còn «Ngừng dùng / Dùng lại»; en khớp nhãn en', () => {
  for (const lang of ['vi', 'en']) {
    const dict = JSON.parse(readRaw('shift-definition', 'i18n', `${lang}.json`))['shift-definition'];
    assert.ok(dict.helpBody.includes(`«${dict.deactivate}»`), `${lang}: helpBody phải nêu «${dict.deactivate}» (nhãn nút dòng)`);
    assert.ok(dict.helpBody.includes(`«${dict.reactivate}»`), `${lang}: helpBody phải nêu «${dict.reactivate}» (nhãn nút dòng)`);
    assert.ok(!/Ngừng dùng|Dùng lại|Đang dùng/.test(dict.helpBody), `${lang}: còn chữ cũ`);
  }
  assert.match(JSON.parse(readRaw('shift-definition', 'i18n', 'vi.json'))['shift-definition'].helpBody, /«Ngừng sử dụng» và «Sử dụng lại»/);
  assert.ok(!/[Xx]óa|[Hh]ủy/.test(readRaw('shift-definition', 'i18n', 'vi.json')), 'chính tả xoá / huỷ');
});

test('R12-H d: helpBody của Hạng khách chuyển sang «Ngừng sử dụng» (không «Không sử dụng»); en khớp nhãn «Not in use» của lõi', () => {
  const vi = JSON.parse(readRaw('guest-class', 'i18n', 'vi.json'))['guest-class'];
  const en = JSON.parse(readRaw('guest-class', 'i18n', 'en.json'))['guest-class'];
  assert.match(vi.helpBody, /chuyển hạng sang «Ngừng sử dụng»/);
  assert.ok(!/Không sử dụng|Ngừng dùng/.test(vi.helpBody), 'còn chữ cũ');
  assert.match(en.helpBody, /switch it to «Not in use»/);
  const coreDir = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'i18n');
  if (existsSync(join(coreDir, 'vi.json'))) {   // nhãn của lõi là nguồn: helpBody phải nêu đúng nhãn đó
    const pill = (lang) => JSON.parse(readFileSync(join(coreDir, `${lang}.json`), 'utf8')).base.pill;
    assert.ok(vi.helpBody.includes(`«${pill('vi').notInUse}»`), 'nhãn vi của lõi');
    assert.ok(en.helpBody.includes(`«${pill('en').notInUse}»`), 'nhãn en của lõi');
  }
  assert.ok(!/[Xx]óa|[Hh]ủy/.test(readRaw('guest-class', 'i18n', 'vi.json')), 'chính tả xoá / huỷ');
});

test('i18n: vi và en của Danh mục ca / Hạng khách vẫn cùng bộ khoá lá sau khi sửa helpBody', () => {
  const leaves = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? leaves(v, `${p}${k}.`) : [`${p}${k}`])).sort();
  for (const m of ['shift-definition', 'guest-class']) assert.deepEqual(leaves(JSON.parse(readRaw(m, 'i18n', 'vi.json'))), leaves(JSON.parse(readRaw(m, 'i18n', 'en.json'))), m);
});
