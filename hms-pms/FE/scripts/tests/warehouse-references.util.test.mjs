// =============================================================================
// warehouse-references.util.test.mjs — canh các HÀM THUẦN của màn Danh mục kho (src/app/features/main/warehouse/warehouse-references.util.ts).
//   Vì sao: khung giao diện KHÔNG có khoá cho hành vi theo DỮ LIỆU DÒNG (khoá ô Mã + công tắc, pill «Kho mặc định», dòng bị chặn ở hộp M6 — spec G3 / decisions.md #18) nên FE tự làm; sai ở đây là:
//     (1) nhận nhầm Kho chính ⇒ ô Mã của kho thường bị khoá, hoặc Kho chính được sửa Mã / xoá; (2) dòng bị chặn ở M6 bị LỌC khỏi hộp hoặc ghi chú nhầm dòng (đã chốt: KHÔNG lọc, vẫn tính vào tổng — decisions.md #10);
//     (3) câu «kho xuất của dịch vụ …» nêu quá 10 mã / lệch chữ với máy chủ (UI-02-16-3); (4) thân Sửa thiếu khoá `isActive` (JSON.stringify bỏ `undefined`) hoặc lọt `hotelId` (khách sạn do máy chủ suy từ vai trò, A-83);
//     (5) M4 chạy sai lúc (không phải lần TẮT một kho đang bật).
//   Mọi dữ liệu LẠ được xử lý an toàn (không ném lỗi, không biến «không đọc được» thành «không bị chặn» ở M6).
//   Nguồn kiểm: warehouse-references.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG thêm gói npm, KHÔNG cần Angular / DOM). Giới hạn nói thẳng: chỉ kiểm hàm thuần — KHÔNG dựng
//   component / gọi BE thật (luồng khoá ô lúc chạy, hộp M3 / M4 / M6, pill ở lưới là hành vi lúc chạy — soi tay).
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/warehouse-references.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join, resolve } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

let util;
let core;
const cleanups = [];

before(async () => {
  const u = await loadTs(join(APP, 'features', 'main', 'warehouse', 'warehouse-references.util.ts'));
  util = u.mod;
  cleanups.push(u.cleanup);
  // count-confirm.ts của lõi (`@ui/dialogs/count-confirm/count-confirm`) — bản THUẦN (chỉ `import type`), nạp được như floor.util.test.mjs; dùng để so khớp `activeCountOf` bản sao của util.
  const c = await loadTs(resolve(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'dialogs', 'count-confirm', 'count-confirm.ts'));
  core = c.mod;
  cleanups.push(c.cleanup);
});

after(() => cleanups.forEach((fn) => fn?.()));

const wireKeys = (obj) => Object.keys(JSON.parse(JSON.stringify(obj))).sort();
const rawForm = (over = {}) => ({ id: 0, code: '  KHO_BAR ', name: ' Quầy bar  ', isActive: true, ...over });
const moreLabel = (n) => `và ${n} dịch vụ khác`;

// ── Kho chính ────────────────────────────────────────────────────────────────

test('isMainWarehouseCode: KHO_CHINH không phân biệt hoa thường, cắt khoảng trắng; mã khác / dữ liệu lạ ⇒ false', () => {
  for (const ok of ['KHO_CHINH', 'kho_chinh', 'Kho_Chinh', '  KHO_CHINH  ']) assert.equal(util.isMainWarehouseCode(ok), true, ok);
  for (const no of ['KHO_CHINH2', 'KHO CHINH', 'KHO-CHINH', 'XKHO_CHINH', 'KHO_BAR', '', '   ', null, undefined, 0, {}, ['KHO_CHINH']]) assert.equal(util.isMainWarehouseCode(no), false, String(no));
  assert.equal(util.MAIN_WAREHOUSE_CODE, 'KHO_CHINH');
});

test('isMainRow: dòng đếm hàng loạt có cờ isMain thật; dòng lưới nhận biết bằng Mã; cờ không phải bool true ⇒ không tính; dữ liệu lạ ⇒ false', () => {
  assert.equal(util.isMainRow({ id: 1, code: 'KHO_CHINH', name: 'Kho chính' }), true);
  assert.equal(util.isMainRow({ id: 1, code: 'x', isMain: true }), true);
  assert.equal(util.isMainRow({ id: 2, code: 'KHO_BAR', isMain: false }), false);
  assert.equal(util.isMainRow({ id: 2, code: 'KHO_BAR', isMain: 'true' }), false, 'chuỗi «true» không phải bool true');
  assert.equal(util.isMainRow({ id: 2, code: 'KHO_BAR', isMain: 1 }), false);
  for (const bad of [null, undefined, 'KHO_CHINH', 7, true]) assert.equal(util.isMainRow(bad), false);
});

test('withMainLabel: Kho chính nhận nhãn, kho khác nhận chuỗi rỗng; sửa TẠI CHỖ (cùng mảng, cùng đối tượng); nhãn cũ ở dòng không còn là Kho chính bị xoá', () => {
  const main = { id: 1, code: 'KHO_CHINH' };
  const bar = { id: 2, code: 'KHO_BAR', mainLabel: 'nhãn cũ' };
  const rows = [main, bar];
  const out = util.withMainLabel(rows, 'Kho mặc định');
  assert.equal(out, rows, 'trả chính mảng đã sửa');
  assert.equal(rows[0], main);
  assert.equal(main.mainLabel, 'Kho mặc định');
  assert.equal(bar.mainLabel, '', 'kho thường không có pill (nhãn cũ bị xoá)');
});

test('withMainLabel: không phải mảng ⇒ trả nguyên; phần tử null / không phải đối tượng bị bỏ qua, không ném lỗi', () => {
  for (const bad of [undefined, null, 'x', 5, { code: 'KHO_CHINH' }]) assert.equal(util.withMainLabel(bad, 'L'), bad);
  const rows = [null, 'KHO_CHINH', 3, { code: 'kho_chinh' }];
  util.withMainLabel(rows, 'L');
  assert.equal(rows[3].mainLabel, 'L');
});

// ── M6: dòng bị chặn ─────────────────────────────────────────────────────────

test('M6: bulkBlockedActive — kho xuất của dịch vụ đang dùng ⇒ số dịch vụ; Kho chính ⇒ 0 (lý do Kho chính nêu riêng, KHÔNG nối câu thứ hai); dữ liệu lạ ⇒ 0', () => {
  assert.equal(util.bulkBlockedActive({ id: 2, code: 'KHO_BAR', count: 5, activeCount: 3, isMain: false }), 3);
  assert.equal(util.bulkBlockedActive({ id: 1, code: 'KHO_CHINH', count: 9, activeCount: 4, isMain: true }), 0, 'Kho chính: một dòng một lý do');
  assert.equal(util.bulkBlockedActive({ id: 1, code: 'KHO_CHINH', count: 0, activeCount: 0, isMain: true }), 0);
  for (const bad of [{ activeCount: 'x' }, { activeCount: -2 }, { activeCount: null }, { activeCount: NaN }, null, undefined, 'lạ', 7]) assert.equal(util.bulkBlockedActive(bad), 0);
});

test('M6: bulkLineParams — mainNote CHỈ ở dòng Kho chính; số n KHÔNG bị bớt (dòng bị chặn vẫn tính vào tổng, Kho chính có tham chiếu giữ nguyên n); không dòng nào bị loại', () => {
  const note = '— chặn Kho chính';
  // Dòng Kho chính CÓ tham chiếu (count 9, có 4 dịch vụ đang dùng làm kho xuất): hộp lõi nhận dòng này (count > 0) — n phải là 9 (không bị bớt về 0 / 4) và mang mainNote.
  const rows = [
    { id: 1, code: 'KHO_CHINH', name: 'Kho chính', count: 9, activeCount: 4, isMain: true },
    { id: 2, code: 'KHO_BAR', name: 'Quầy bar', count: 5, activeCount: 2, isMain: false },
    { id: 3, code: 'KHO_TANG', name: 'Kho tầng', count: 3, activeCount: 0, isMain: false },
  ];
  const lines = rows.map((r) => util.bulkLineParams(r, note));
  assert.equal(lines.length, 3);
  assert.deepEqual(lines[0], { code: 'KHO_CHINH', name: 'Kho chính', n: 9, mainNote: note });
  assert.equal(lines[0].n, 9, 'Kho chính: n = tổng bản ghi tham chiếu, KHÔNG phải 0');
  assert.deepEqual(lines[1], { code: 'KHO_BAR', name: 'Quầy bar', n: 5, mainNote: '' });
  assert.deepEqual(lines[2], { code: 'KHO_TANG', name: 'Kho tầng', n: 3, mainNote: '' });
  assert.deepEqual(lines.map((l) => l.n), [9, 5, 3]);
});

test('M6: bulkLineParams chỉ chuyển nguyên số của BE — dòng Kho chính 0 tham chiếu (chỉ có ở dữ liệu BE; helper lõi `readCountResponse` lọc `count = 0` nên hộp bỏ dòng này — decisions #27) vẫn cho n = 0, mainNote đúng', () => {
  assert.deepEqual(util.bulkLineParams({ id: 1, code: 'KHO_CHINH', name: 'Kho chính', count: 0, activeCount: 0, isMain: true }, 'N'), { code: 'KHO_CHINH', name: 'Kho chính', n: 0, mainNote: 'N' });
});

test('activeCountOf của util (bản sao có chủ ý) khớp `activeCountOf` của lõi (count-confirm.ts:146) trên cùng bảng đầu vào — lõi đổi luật mà util không đổi ⇒ ĐỎ', () => {
  const inputs = [
    { activeCount: 4 }, { activeCount: 0 }, { activeCount: -1 }, { activeCount: NaN }, { activeCount: Infinity }, { activeCount: -Infinity }, { activeCount: '3' }, { activeCount: null }, { activeCount: undefined },
    { activeCount: 0.5 }, { activeCount: 1e9 }, {}, { count: 7 }, null, undefined, 'lạ', 7, true, [], [{ activeCount: 2 }],
  ];
  for (const row of inputs) assert.equal(util.activeCountOf(row), core.activeCountOf(row), `lệch ở ${JSON.stringify(row)}`);
});

test('M6: bulkLineParams chịu dữ liệu lạ (không ném lỗi, mainNote rỗng)', () => {
  for (const bad of [null, undefined, 'lạ', 7, {}]) assert.equal(util.bulkLineParams(bad, 'X').mainNote, '');
});

// ── M4: dòng bảng + câu chặn «kho xuất của dịch vụ» ──────────────────────────

test('M4: referenceLineParams — nhãn bảng qua hàm dịch; bảng chưa có nhãn ⇒ nguyên tên bảng; dữ liệu lạ không ném lỗi', () => {
  const labelOf = (t) => ({ Service: 'Dịch vụ', StockTransfer: 'Chuyển kho' }[t] ?? '');
  assert.deepEqual(util.referenceLineParams({ tableName: 'Service', count: 4 }, labelOf), { table: 'Dịch vụ', n: 4 });
  assert.deepEqual(util.referenceLineParams({ tableName: 'StockTransfer', count: 2 }, labelOf), { table: 'Chuyển kho', n: 2 });
  assert.deepEqual(util.referenceLineParams({ tableName: 'BangLa', count: 1 }, labelOf), { table: 'BangLa', n: 1 });
  assert.deepEqual(util.referenceLineParams(null, labelOf), { table: '', n: undefined });
});

test('activeServiceUsageOf: cộng số dịch vụ đang dùng, gom mã (cắt khoảng trắng, bỏ rỗng / trùng, giữ thứ tự, TỐI ĐA 10)', () => {
  const rows = [
    { tableName: 'Service', count: 12, activeCount: 3, activeCodes: [' DV01 ', 'DV02', 'DV01', '', null, 7, 'DV03'] },
    { tableName: 'StockCount', count: 4, activeCount: 0, activeCodes: [] },
  ];
  assert.deepEqual(util.activeServiceUsageOf(rows), { activeCount: 3, codes: ['DV01', 'DV02', 'DV03'] });
  const many = Array.from({ length: 15 }, (_, i) => `DV${String(i + 1).padStart(2, '0')}`);
  const usage = util.activeServiceUsageOf([{ tableName: 'Service', count: 15, activeCount: 15, activeCodes: many }]);
  assert.equal(usage.activeCount, 15);
  assert.equal(usage.codes.length, 10, 'nêu tối đa 10 mã (UI-02-16-3)');
  assert.deepEqual(usage.codes, many.slice(0, 10));
  assert.equal(util.MAX_SERVICE_CODES, 10);
});

test('activeServiceUsageOf: không có dịch vụ đang dùng / dữ liệu lạ ⇒ null; thiếu mã vẫn có số', () => {
  for (const bad of [undefined, null, 'x', 5, {}, [], [{ tableName: 'Service', count: 3, activeCount: 0, activeCodes: ['A'] }], [{ activeCount: 'x' }], [null, 'lạ']]) assert.equal(util.activeServiceUsageOf(bad), null);
  assert.deepEqual(util.activeServiceUsageOf([{ tableName: 'Service', count: 2, activeCount: 2 }]), { activeCount: 2, codes: [] });
  assert.deepEqual(util.activeServiceUsageOf([{ tableName: 'Service', count: 2, activeCount: 2, activeCodes: 'DV01' }]), { activeCount: 2, codes: [] });
});

test('usedByActiveServiceParams: nêu đủ mã thì không «và N dịch vụ khác»; còn dư thì «và N dịch vụ khác» sau một dấu cách (cùng chữ với câu của máy chủ)', () => {
  assert.deepEqual(util.usedByActiveServiceParams({ activeCount: 2, codes: ['DV01', 'DV02'] }, moreLabel), { codes: 'DV01, DV02', more: '' });
  assert.deepEqual(util.usedByActiveServiceParams({ activeCount: 13, codes: Array.from({ length: 10 }, (_, i) => `D${i}`) }, moreLabel), { codes: 'D0, D1, D2, D3, D4, D5, D6, D7, D8, D9', more: ' và 3 dịch vụ khác' });
  assert.deepEqual(util.usedByActiveServiceParams({ activeCount: 1, codes: ['DV01'] }, moreLabel).more, '');
});

test('usedByActiveServiceKey: có mã ⇒ câu nêu mã; không có mã ⇒ câu chỉ nêu SỐ (không hiện câu cụt «dịch vụ ; …»)', () => {
  assert.equal(util.usedByActiveServiceKey({ activeCount: 1, codes: ['DV01'] }), 'note.usedByActiveService');
  assert.equal(util.usedByActiveServiceKey({ activeCount: 3, codes: [] }), 'note.usedByActiveServiceCount');
});

test('isDeactivation: CHỈ true → false (kho đang Sử dụng bị tắt) mới chạy M4; mọi giá trị khác (kể cả lạ / chuỗi) ⇒ false', () => {
  assert.equal(util.isDeactivation(true, false), true);
  for (const [prev, next] of [[false, false], [true, true], [false, true], [true, null], [true, undefined], [undefined, false], [null, false], ['true', false], [true, 'false'], [1, 0], [true, 0]]) {
    assert.equal(util.isDeactivation(prev, next), false, `${prev} → ${next}`);
  }
});

// ── Thân gửi đi ──────────────────────────────────────────────────────────────

test('buildCreatePayload: đúng ba khoá code · name · isActive; cắt khoảng trắng; KHÔNG id, KHÔNG hotelId dù form / getRawValue có mang (A-83 — đột biến «thêm hotelId» phải ĐỎ)', () => {
  const p = util.buildCreatePayload(rawForm({ id: 5, hotelId: 9, HotelId: 9 }));
  assert.deepEqual(wireKeys(p), ['code', 'isActive', 'name']);
  assert.equal(p.code, 'KHO_BAR');
  assert.equal(p.name, 'Quầy bar');
  assert.equal(p.isActive, true);
});

test('buildCreatePayload: Trạng thái false được GIỮ; vắng / lạ ⇒ bật (mặc định CHỈ ở lệnh Thêm — R-02-16-10)', () => {
  assert.equal(util.buildCreatePayload(rawForm({ isActive: false })).isActive, false);
  for (const v of [undefined, null, '', 'false', 0]) assert.equal(util.buildCreatePayload(rawForm({ isActive: v })).isActive, true, String(v));
});

test('buildEditPayload: đúng bốn khoá id · code · name · isActive; KHÔNG hotelId; id lấy từ tham số', () => {
  const p = util.buildEditPayload(rawForm({ id: 0, hotelId: 9, HotelId: 9 }), 7);
  assert.deepEqual(wireKeys(p), ['code', 'id', 'isActive', 'name']);
  assert.equal(p.id, 7);
  assert.equal(p.code, 'KHO_BAR');
  assert.equal(p.name, 'Quầy bar');
});

test('buildEditPayload: Trạng thái là bool THẬT hoặc null TƯỜNG MINH (khoá luôn có mặt trong JSON — lệnh Sửa là bool? + [Required], không mặc định ngầm bật lại kho đang ngừng)', () => {
  assert.equal(util.buildEditPayload(rawForm({ isActive: true }), 1).isActive, true);
  assert.equal(util.buildEditPayload(rawForm({ isActive: false }), 1).isActive, false);
  for (const v of [undefined, null, '', 'true', 'false', 1, 0]) {
    const wire = JSON.parse(JSON.stringify(util.buildEditPayload(rawForm({ isActive: v }), 1)));
    assert.ok('isActive' in wire, 'khoá isActive phải có mặt trong JSON');
    assert.equal(wire.isActive, null, `giá trị ${String(v)} không phải bool ⇒ null (máy chủ từ chối), KHÔNG mặc định true / false`);
  }
});

test('buildEditPayload: Kho chính — ô Mã và Trạng thái đã khoá vẫn nằm trong getRawValue nên được gửi nguyên (KHO_CHINH · true); Tên sửa được', () => {
  const p = util.buildEditPayload({ id: 1, code: 'KHO_CHINH', name: ' Kho trung tâm ', isActive: true }, 1);
  assert.deepEqual(p, { id: 1, code: 'KHO_CHINH', name: 'Kho trung tâm', isActive: true });
});

test('trimmed / boolOrNull: dữ liệu lạ không ném lỗi', () => {
  assert.equal(util.trimmed(null), '');
  assert.equal(util.trimmed(5), '');
  assert.equal(util.trimmed('  a '), 'a');
  assert.equal(util.boolOrNull(true), true);
  assert.equal(util.boolOrNull(false), false);
  for (const v of [undefined, null, 0, 1, 'true', {}, []]) assert.equal(util.boolOrNull(v), null);
});

// ── M3 — câu chặn Xoá nêu LOẠI (dev 2026-12-24 chốt review UX S10 / luật 11) ─────────────────────────────

test('deleteBlockedList: nêu «số + loại» cho mỗi bảng có count > 0, nối bằng «, »; bảng 0 / số lạ bị bỏ; nhãn chữ thường kiểu Việt; số qua hàm định dạng', () => {
  const labels = { Service: 'Dịch vụ', TransactionItem: 'Giao dịch', StockCount: 'Kiểm kê' };
  const fmt = (n) => (n >= 1000 ? '1.234' : String(n));
  const text = util.deleteBlockedList([
    { tableName: 'Service', count: 3 }, { tableName: 'TransactionItem', count: 1234 }, { tableName: 'StockCount', count: 0 }, { tableName: 'Lạ', count: 'x' },
  ], (t) => labels[t] ?? '', fmt);
  assert.equal(text, '3 dịch vụ, 1.234 giao dịch');
});

test('deleteBlockedList: bảng chưa có nhãn ⇒ nguyên tên bảng; dữ liệu không phải mảng / dòng lạ ⇒ chuỗi rỗng, không ném lỗi', () => {
  assert.equal(util.deleteBlockedList([{ tableName: 'Mới', count: 2 }], () => '', String), '2 mới');
  for (const v of [undefined, null, {}, 'x', 5, [], [null], [{}], [{ tableName: 'Service' }]]) assert.equal(util.deleteBlockedList(v, () => 'X', String), '');
});
