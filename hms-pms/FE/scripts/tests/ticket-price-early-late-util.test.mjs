// =============================================================================
// ticket-price-early-late-util.test.mjs — canh HÀM THUẦN của trang «Phụ phí đến sớm và về muộn» (F-04-03): bản máy chủ tách thành hai phần «Đến sớm» / «Về muộn», trạng thái từng loại phòng,
//   bảng đang xem, bảng mới bật sẵn khi chưa có bảng đang áp dụng, thân lệnh lưu cả bảng (mốc vắng = xoá; ô trống giữ null; loại mốc theo phần; mốc phiên bản), nạp lại không dựng lại bảng không đổi,
//   câu diễn giải mốc giờ, thiếu giá giờ đầu (R-04-03-10/11/14/27/30/31/33/34/35/48).
//   Nguồn: ticket-price-early-late.util.ts, parts/tpel-board.model.ts, parts/tpel-tier-range.util.ts nạp bằng _ts-loader.mjs (không Angular / DOM). Giá bất thường / giá bị từ chối ở
//   `shared/rate-price.util` (bài thử của «Giá theo giờ» đã canh). Chạy: `node --test scripts/tests/ticket-price-early-late-util.test.mjs`.
//   Đột biến thử trên BẢN SAO: đặt `EAL_WIRING_DIR` trỏ tới thư mục module bản sao (đặt cạnh thư mục `shared` như bản thật).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.EAL_WIRING_DIR || join(APP, 'features', 'main', 'ticket-price-early-late');
let u;
let m;
let r;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'ticket-price-early-late.util.ts'));
  const board = await loadTs(join(DIR, 'parts', 'tpel-board.model.ts'));
  const range = await loadTs(join(DIR, 'parts', 'tpel-tier-range.util.ts'));
  u = util.mod;
  m = board.mod;
  r = range.mod;
  cleanups.push(util.cleanup, board.cleanup, range.cleanup);
});

after(() => cleanups.forEach((done) => done()));

const DAYS = ['priceMonday', 'priceTuesday', 'priceWednesday', 'priceThursday', 'priceFriday', 'priceSaturday', 'priceSunday'];
const prices = (value) => Object.fromEntries(DAYS.map((day) => [day, value]));
const tier = (id, hour, price) => ({ id, hour, ...prices(price) });
const table = (id, roomTypeId, isActive, early = [tier(id * 10, 1, 100)], late = [tier(id * 10 + 1, 1, 200)], extra = {}) => ({
  id, roomTypeId, partnerGroupId: 2, name: `Bảng ${id}`, isActive, early, late, createdDate: '2026-12-01T08:00:00', updatedDate: null, ...extra,
});
const room = (id, status = true) => ({ id, code: `R${id}`, name: `Phòng ${id}`, status });

test('R-04-03-14: bản máy chủ tách theo loại mốc — 0 vào «Đến sớm», 1 vào «Về muộn», mỗi phần giờ tăng dần; hai phần được trùng giờ', () => {
  const item = (id, type, hour, price) => ({ id, ticketPriceEALCheckInId: 5, type, hour, ...prices(price) });
  const view = u.viewOf({
    id: 5, roomTypeId: 1, partnerGroupId: 2, name: 'B', isActive: true, createdDate: '2026-12-01T08:00:00', updatedDate: null,
    items: [item(3, 1, 2, 30), item(1, 0, 3, 10), item(2, 1, 1, 20), item(4, 0, 1, 40)],
  });
  assert.deepEqual(view.early.map((t) => [t.id, t.hour, t.priceMonday]), [[4, 1, 40], [1, 3, 10]]);
  assert.deepEqual(view.late.map((t) => [t.id, t.hour, t.priceSunday]), [[2, 1, 20], [3, 2, 30]]);
  assert.equal(view.createdDate, '2026-12-01T08:00:00');
  assert.deepEqual(u.PHASE_TYPE, { early: 0, late: 1 });
});

test('Cột loại phòng: theo bảng ĐANG ÁP DỤNG — chưa có bảng · đang tắt · đủ · thiếu giá giờ đầu ở MỘT TRONG HAI phần (chỉ cách «mốc thấp hơn»); kèm số mốc từng phần', () => {
  const rooms = [room(1), room(2), room(3), room(4), room(5, false)];
  const tables = [
    table(1, 1, true), table(2, 2, false), table(3, 3, true, [tier(1, 1, 1)], [tier(2, 3, 1), tier(3, 5, 2)]), table(4, 4, true, [tier(4, 2, 1)], []),
    table(5, 5, false, [], []), table(6, 5, true),
  ];
  const byMode = (mode) => u.roomViews(rooms, tables, mode).map((v) => [v.id, v.status, v.early, v.late, v.stopped]);
  assert.deepEqual(byMode(0), [[1, 'ok', 1, 1, false], [2, 'off', 1, 1, false], [3, 'ok', 1, 2, false], [4, 'ok', 1, 0, false], [5, 'ok', 1, 1, true]]);
  assert.deepEqual(byMode(1).map((v) => v[1]), ['ok', 'off', 'gap', 'gap', 'ok']);
  assert.deepEqual(u.roomViews([room(9)], tables, 0)[0], { id: 9, name: 'Phòng 9', stopped: false, status: 'none', early: 0, late: 0 });
});

test('Bảng đang xem: bảng được chọn → bảng đang áp dụng → bảng đầu → null; chỉ trong loại phòng đó', () => {
  const tables = [table(1, 1, false), table(2, 1, true), table(3, 2, true)];
  assert.equal(u.tableOf(tables, 1, 1).id, 1);
  assert.equal(u.tableOf(tables, 1, null).id, 2);
  assert.equal(u.tableOf(tables, 1, 3).id, 2, 'Id của loại phòng khác không được lấy');
  assert.equal(u.tableOf([table(1, 1, false)], 1, null).id, 1);
  assert.equal(u.tableOf(tables, 7, null), null);
  assert.equal(u.tableOf(tables, null, null), null);
});

test('Bảng mới: mỗi phần một mốc 1 giờ để trống giá; bật sẵn khi chưa có bảng đang áp dụng của (loại phòng, nhóm); tên gợi ý thêm (n) khi đã có bảng', () => {
  const first = u.draftTable(1, 2, 'Deluxe', 'Khách lẻ', []);
  assert.equal(first.id, 0);
  assert.equal(first.name, 'Deluxe · Khách lẻ');
  assert.equal(first.isActive, true);
  for (const phase of ['early', 'late']) assert.deepEqual(first[phase].map((t) => [t.id, t.hour, t.priceMonday, t.priceSunday]), [[0, 1, null, null]], phase);
  const second = u.draftTable(1, 2, 'Deluxe', 'Khách lẻ', [table(1, 1, true)]);
  assert.deepEqual([second.isActive, second.name], [false, 'Deluxe · Khách lẻ (2)']);
  assert.equal(u.draftTable(1, 2, 'D', 'K', [table(1, 1, false)]).isActive, true, 'bảng cũ đang tắt ⇒ bảng mới vẫn bật');
  assert.equal(u.draftTable(1, 2, 'D', 'K', [table(1, 9, true)]).name, 'D · K', 'bảng của loại phòng khác không tính');
});

test('Thân lệnh lưu cả bảng: gộp hai phần, loại mốc theo phần; bảng mới để tên gợi ý ⇒ gửi tên TRỐNG, không mốc phiên bản; mốc mới id null; ô trống giữ null (không thành 0)', () => {
  const draft = u.draftTable(1, 2, 'Deluxe', 'Khách lẻ', []);
  const early = [{ id: 0, hour: 1, ...prices(100), priceSunday: null }];
  const late = [{ id: 0, hour: 2, ...prices(300) }];
  const body = u.savePayload(draft, { name: draft.name, isActive: true, early, late });
  assert.deepEqual(body, {
    id: null, roomTypeId: 1, partnerGroupId: 2, name: '', isActive: true, expectedUpdatedDate: null,
    items: [{ id: null, type: 0, hour: 1, ...prices(100), priceSunday: null }, { id: null, type: 1, hour: 2, ...prices(300) }],
  });
  assert.equal(u.savePayload(draft, { name: 'Giá lễ', isActive: false, early, late }).name, 'Giá lễ', 'người dùng đã đổi tên thì gửi đúng tên đó');
});

test('R-04-03-48: Sửa gửi Id bảng + mốc phiên bản của bản ĐANG SỬA nguyên chuỗi; tên gửi nguyên; mốc vắng không có trong lệnh', () => {
  const saved = table(7, 1, true);
  const value = { name: saved.name, isActive: true, early: [{ id: 70, hour: '2', ...prices(5) }], late: [] };
  const body = u.savePayload(saved, value);
  assert.equal(body.id, 7);
  assert.equal(body.name, 'Bảng 7');
  assert.equal(body.expectedUpdatedDate, '2026-12-01T08:00:00');
  assert.deepEqual(body.items.map((i) => [i.id, i.type, i.hour]), [[70, 0, 2]]);
  assert.equal(u.savePayload({ ...saved, updatedDate: '2026-12-02T09:30:00.1234567' }, value).expectedUpdatedDate, '2026-12-02T09:30:00.1234567');
});

test('Nạp lại: bảng cùng mốc phiên bản giữ NGUYÊN đối tượng cũ (ô đang gõ không mất); bảng đã đổi / mới lấy bản mới; bảng đã xoá không còn', () => {
  const old = [table(1, 1, true), table(2, 2, true), table(3, 3, true)];
  const next = [{ ...old[0] }, { ...old[1], updatedDate: '2026-12-05T00:00:00' }, table(4, 4, false)];
  const kept = u.keepUnchanged(old, next);
  assert.strictEqual(kept[0], old[0]);
  assert.strictEqual(kept[1], next[1]);
  assert.strictEqual(kept[2], next[2]);
  assert.equal(kept.length, 3);
  const noStamp = [{ ...old[0], createdDate: null }];
  assert.equal(u.keepUnchanged(noStamp, noStamp.map((t) => ({ ...t })))[0] === noStamp[0], false, 'không có mốc ⇒ không đoán là không đổi');
});

test('R-04-03-11 · bảng sẽ bị tắt khi bật: bảng KHÁC đang áp dụng của cùng loại phòng; không tính chính nó, bảng tắt hay loại phòng khác', () => {
  const tables = [{ id: 1, roomTypeId: 6, isActive: false }, { id: 2, roomTypeId: 6, isActive: true }, { id: 3, roomTypeId: 8, isActive: true }];
  assert.equal(u.activeRival(tables, { id: 1, roomTypeId: 6 }), tables[1]);
  assert.equal(u.activeRival(tables, { id: 0, roomTypeId: 8 }), tables[2], 'bảng mới');
  assert.equal(u.activeRival(tables, { id: 2, roomTypeId: 6 }), null, 'chính nó');
  assert.equal(u.activeRival(tables, { id: 0, roomTypeId: 9 }), null);
});

test('R-04-03-11 · sau khi lưu: bảng vừa lưu thay theo Id (mới thì thêm); đang áp dụng ⇒ chỉ bảng đang áp dụng của CÙNG loại phòng tắt; lưu bảng tắt không đụng bảng khác', () => {
  const list = [table(1, 1, true), table(2, 1, false), table(3, 2, true)];
  const added = u.withSaved(list, table(4, 1, true));
  assert.deepEqual(added.map((t) => [t.id, t.isActive]), [[1, false], [2, false], [3, true], [4, true]]);
  assert.strictEqual(added[2], list[2], 'bảng loại phòng khác giữ nguyên đối tượng');
  assert.equal(list[0].isActive, true, 'không sửa danh sách cũ');
  assert.deepEqual(u.withSaved(list, table(2, 1, false)).map((t) => [t.id, t.isActive]), [[1, true], [2, false], [3, true]]);
});

test('Lệnh tạo mất phản hồi: chỉ nhận bảng có ĐÚNG phần, giờ và bảy giá vừa gửi (không xét Id, thứ tự)', () => {
  const sent = [{ id: null, type: 0, hour: 1, ...prices(100) }, { id: null, type: 1, hour: 2, ...prices(200) }];
  assert.equal(u.sameTiers(table(1, 1, true, [tier(8, 1, 100)], [tier(7, 2, 200)]), sent), true);
  assert.equal(u.sameTiers(table(1, 1, true, [tier(8, 1, 100)], [tier(7, 2, 201)]), sent), false, 'một giá khác ⇒ bảng của người khác');
  assert.equal(u.sameTiers(table(1, 1, true, [tier(7, 2, 200)], [tier(8, 1, 100)]), sent), false, 'đảo phần ⇒ khác');
  assert.equal(u.sameTiers(table(1, 1, true, [tier(8, 1, 100)], []), sent), false);
});

test('R-04-03-30 · ô chọn nhóm: nhóm ngừng sử dụng và nhóm chưa có phụ phí đang áp dụng được nói rõ', () => {
  const suffix = { noPrice: '(chưa có phụ phí)', stopped: '(ngừng sử dụng)' };
  const list = u.groupChoices([
    { id: 1, name: 'Lẻ', status: true, hasActivePrice: true },
    { id: 2, name: 'OTA', status: true, hasActivePrice: false },
    { id: 3, name: 'Cũ', status: false, hasActivePrice: false },
  ], suffix);
  assert.deepEqual(list, [{ id: 1, name: 'Lẻ' }, { id: 2, name: 'OTA (chưa có phụ phí)' }, { id: 3, name: 'Cũ (ngừng sử dụng) (chưa có phụ phí)' }]);
});

test('R-04-03-34/35: câu «mốc áp cho khách đến sớm / về muộn bao lâu» theo hai cách chọn mốc; quá mốc cuối giữ giá mốc cuối', () => {
  const hours = r.validHours([3, 1, 3, null, 'x', 30, 6]);
  assert.deepEqual(hours, [1, 3, 6]);
  assert.deepEqual(hours.map((h) => r.tierRange(h, hours, 0)), [{ key: 'upTo', params: { to: 1 } }, { key: 'between', params: { from: 1, to: 3 } }, { key: 'over', params: { from: 3 } }]);
  assert.deepEqual(hours.map((h) => r.tierRange(h, hours, 1)), [{ key: 'upTo', params: { to: 2 } }, { key: 'between', params: { from: 2, to: 5 } }, { key: 'over', params: { from: 5 } }]);
  assert.deepEqual(r.tierRange(2, [2], 0), { key: 'all' });
  assert.deepEqual(r.tierRange(0, [0, 2], 0), { key: 'unused' }, 'số giờ tính luôn từ 1 (R-04-03-33) ⇒ mốc 0 không dùng đến');
  assert.equal(r.tierRange(9, hours, 0), null);
  assert.equal(r.tierRange(null, hours, 0), null);
});

test('R-04-03-31: thiếu giá giờ đầu chỉ với cách «mốc thấp hơn»', () => {
  assert.equal(r.gapUpTo([3, 5], 1), 2);
  assert.equal(r.gapUpTo([1, 5], 1), null);
  assert.equal(r.gapUpTo([3, 5], 0), null);
  assert.equal(r.gapUpTo([], 1), null);
});

test('sameAsShown: vừa lưu xong giữ lưới / bảng mới đã bị đổi — đổi mốc, giờ, giá, tên hay cờ ở bất kỳ phần nào đều ra khác; khoảng trắng quanh tên và thứ tự mốc của bảng thì không', () => {
  const draft = u.draftTable(1, 2, 'Deluxe', 'Khách lẻ', []);
  const rows = () => ({ early: draft.early.map(({ id, ...row }) => ({ ...row })), late: draft.late.map(({ id, ...row }) => ({ ...row })) });
  const same = (name = draft.name, active = draft.isActive, list = rows()) => m.sameAsShown(draft, name, active, list);
  assert.equal(same(), true, 'bảng mới còn y như lúc mở');
  assert.equal(same(` ${draft.name} `), true);
  assert.equal(m.sameAsShown({ ...draft, early: [...draft.early].reverse() }, draft.name, draft.isActive, rows()), true);
  assert.equal(same('Tên khác'), false);
  assert.equal(same(draft.name, !draft.isActive), false);
  for (const phase of ['early', 'late']) {
    const added = rows(); added[phase].push({ ...added[phase][0], hour: 4 });
    assert.equal(same(draft.name, draft.isActive, added), false, `thêm mốc ${phase}`);
    const removed = rows(); removed[phase] = [];
    assert.equal(same(draft.name, draft.isActive, removed), false, `bỏ mốc ${phase}`);
    const hour = rows(); hour[phase][0].hour = 6;
    assert.equal(same(draft.name, draft.isActive, hour), false, `đổi giờ ${phase}, chưa gõ giá`);
    const zero = rows(); zero[phase][0].priceSunday = 0;
    assert.equal(same(draft.name, draft.isActive, zero), false, `giá 0 khác ô trống ${phase}`);
  }
});
