// reservation-transactions-tab.test.mjs — tab «Giao dịch» của hộp chi tiết đơn (dev CHỐT 2026-12-11, thay tab «Thanh toán»): mọi giao dịch nhóm Folio → Trang, lọc loại / Folio / phòng.
// Kiểm HÀNH VI của hàm thuần `reservation.transactions.util.ts` (gom nhóm, cộng tiền) + vài điểm nối của màn (đọc mã nguồn — không dựng component).
//   Chạy: `node --test scripts/tests/reservation-transactions-tab.test.mjs`.
import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');

let u;
const cleanups = [];
before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.transactions.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

let nextId = 0;
/** Một giao dịch: dịch vụ dương, thanh toán âm (như sổ). `use` = phòng được đính; trang 100 = đã huỷ. */
const tx = (folioKey, page, nature, total, use = null, extra = {}) => ({
  id: ++nextId, folioKey, useReservationRoomId: use, page, nature, total, discount: 0, taxFee: 0, taxRate: 0, serviceRate: 0, isCancelled: page === 100, ...extra,
});
const FOLIOS = [{ key: 0 }, { key: 12, roomCode: '201', status: 1 }, { key: 13, roomCode: '202', status: 1 }, { key: 14, roomCode: '204', status: 0 }];
/** Folio 12 hai trang + một dòng huỷ; Folio 13 trả trước một phần cho phòng 202; quỹ chung có khoản thu chưa gắn phòng và một món đính phòng 201; Folio 14 chưa có gì. */
const items = () => [
  tx(0, 1, 1, -5_000_000),
  tx(0, 2, 0, 50_000, 12, { discount: 5_000, taxFee: 2_000 }),
  tx(12, 1, 0, 900_000, 12), tx(12, 1, 1, -900_000, 12), tx(12, 2, 0, 900_000, 12), tx(12, 100, 0, 70_000, 12),
  tx(13, 1, 0, 1_000_000, 13), tx(13, 1, 1, -2_000_000, 13),
];
const filter = (over = {}) => ({ folio: -1, room: -1, nature: null, showCancelled: false, ...over });
const allOpen = new Set([0, 12, 13, 14]);
const outline = (rows) => rows.map((r) => (r.type === 'folio' ? `F${r.folio}` : r.type === 'page' ? `p${r.page}` : 't'));

test('Tiền một nhóm: bỏ dòng đã huỷ; thanh toán âm ⇒ «Tiền thanh toán» dương; khoản hoàn (dương) trừ bớt; số dư = DV − đã thanh toán', () => {
  assert.deepEqual(u.txTotals([tx(1, 1, 0, 900_000), tx(1, 1, 1, -1_000_000), tx(1, 1, 1, 200_000), tx(1, 100, 0, 500_000)]), { service: 900_000, paid: 800_000, balance: 100_000 });
  assert.deepEqual(u.txTotals([]), { service: 0, paid: 0, balance: 0 });
});

test('Dòng bảng: Folio → Trang (chỉ khi từ 2 trang đang thấy) → giao dịch; Folio chưa có gì ⇒ khoá nút mở', () => {
  const rows = u.txRows(FOLIOS, items(), filter(), allOpen);
  assert.deepEqual(outline(rows), ['F0', 'p1', 't', 'p2', 't', 'F12', 'p1', 't', 't', 'p2', 't', 'F13', 't', 't', 'F14']);
  const folio12 = rows.find((r) => r.type === 'folio' && r.folio === 12);
  assert.deepEqual(folio12.totals, { service: 1_800_000, paid: 900_000, balance: 900_000 }, 'số của Folio không tính dòng huỷ');
  const empty = rows.at(-1);
  assert.deepEqual([empty.empty, empty.bare, empty.open], [true, true, false]);
  // thu gọn: chỉ còn dòng Folio
  assert.deepEqual(outline(u.txRows(FOLIOS, items(), filter(), new Set())), ['F0', 'F12', 'F13', 'F14']);
});

test('Dòng đã huỷ: ẩn mặc định (Folio chỉ có trang 1 + huỷ thì không vẽ «Trang 1»); bật lên thì hiện nhóm «Đã huỷ» không có số tiền', () => {
  const list = [tx(13, 1, 0, 1_000_000, 13), tx(13, 100, 1, -500_000, 13)];
  assert.deepEqual(outline(u.txRows([FOLIOS[2]], list, filter(), allOpen)), ['F13', 't']);
  const shown = u.txRows([FOLIOS[2]], list, filter({ showCancelled: true }), allOpen);
  assert.deepEqual(outline(shown), ['F13', 'p1', 't', 'p100', 't']);
  assert.equal(shown.find((r) => r.page === 100).totals, undefined);
});

test('Lọc loại: giữ dòng Folio (số vẫn của cả Folio), Folio không có dòng khớp thì khoá nút mở nhưng không báo «chưa có giao dịch»', () => {
  const rows = u.txRows(FOLIOS, items(), filter({ nature: 1 }), allOpen);
  assert.deepEqual(outline(rows), ['F0', 'p1', 't', 'F12', 'p1', 't', 'F13', 't', 'F14']);
  assert.equal(rows.find((r) => r.folio === 13 && r.type === 'folio').totals.service, 1_000_000);
  const none = u.txRows([FOLIOS[2]], [tx(13, 1, 0, 1_000_000, 13)], filter({ nature: 1 }), allOpen);
  assert.deepEqual([none[0].empty, none[0].bare], [false, true]);
});

test('Lọc phòng = phòng được ĐÍNH khoản tiền (kể cả nằm ở Folio khác); Folio không có dòng khớp bị ẩn; «chưa gắn phòng» = không đính', () => {
  assert.deepEqual(outline(u.txRows(FOLIOS, items(), filter({ room: 12 }), allOpen)), ['F0', 'p2', 't', 'F12', 'p1', 't', 't', 'p2', 't']);
  assert.deepEqual(outline(u.txRows(FOLIOS, items(), filter({ room: 0 }), allOpen)), ['F0', 'p1', 't']);
  const sum = u.txSummary(items(), filter({ room: 12 }));
  assert.deepEqual(sum.room, { service: 1_850_000, paid: 900_000, balance: 950_000 }, 'dịch vụ của phòng 201 còn thiếu theo thanh toán đính phòng 201');
  assert.equal(u.txSummary(items(), filter({ room: 12, nature: 0 })).room, null, 'đang lọc loại ⇒ hàng tổng thường');
});

test('Lọc Folio; số trên chip theo Folio + phòng, bỏ dòng huỷ, không đổi theo chip đang bấm; hàng tổng đếm riêng dòng đã huỷ', () => {
  assert.deepEqual(outline(u.txRows(FOLIOS, items(), filter({ folio: 13 }), allOpen)), ['F13', 't', 't']);
  assert.deepEqual(u.txChipCounts(items(), filter({ nature: 1 })), { all: 7, service: 4, payment: 3 });
  assert.deepEqual(u.txChipCounts(items(), filter({ folio: 12 })), { all: 3, service: 2, payment: 1 });
  // Hàng tổng KHÔNG cộng lẫn dịch vụ với thanh toán (dev 2026-12-25): mặc định chỉ cộng 4 dòng dịch vụ còn hiệu lực; 3 dòng thanh toán (−7.900.000) không vào tổng.
  const plain = u.txSummary(items(), filter());
  assert.deepEqual(plain, { kind: 'service', count: 4, cancelled: 0, shown: 7, discount: 5_000, total: 2_850_000, room: null });
  assert.equal('taxFee' in plain, false, 'không còn tổng tiền thuế + phí');
  const withCancelled = u.txSummary(items(), filter({ showCancelled: true }));
  assert.deepEqual([withCancelled.kind, withCancelled.count, withCancelled.cancelled, withCancelled.shown, withCancelled.total], ['service', 4, 1, 8, 2_850_000], 'dòng huỷ không vào tổng, chỉ được đếm riêng');
  // lọc Folio áp cho cả hàng tổng: Folio 12 còn hai dòng dịch vụ hiệu lực (2 × 900.000), không lẫn dòng của quỹ chung / Folio 13
  assert.deepEqual(u.txSummary(items(), filter({ folio: 12 })), { kind: 'service', count: 2, cancelled: 0, shown: 3, discount: 0, total: 1_800_000, room: null });
});

test('Hàng tổng theo chip loại: «Dịch vụ» / «Tất cả» ⇒ tiền dịch vụ; «Thanh toán» ⇒ tiền thanh toán (có dấu như sổ); lọc phòng vẫn chỉ cộng dịch vụ; chỉ có thanh toán ⇒ 0 dòng dịch vụ nhưng vẫn có hàng tổng', () => {
  assert.deepEqual(u.txSummary(items(), filter({ nature: 0 })), { kind: 'service', count: 4, cancelled: 0, shown: 4, discount: 5_000, total: 2_850_000, room: null });
  assert.deepEqual(u.txSummary(items(), filter({ nature: 1 })), { kind: 'payment', count: 3, cancelled: 0, shown: 3, discount: 0, total: -7_900_000, room: null });
  const room = u.txSummary(items(), filter({ room: 12 }));
  assert.deepEqual([room.kind, room.count, room.shown, room.discount, room.total], ['service', 3, 4, 5_000, 1_850_000], 'phòng 201: ba dòng dịch vụ, không trừ khoản đã thu 900.000');
  assert.equal(room.total, room.room.service, 'ô Tổng của hàng tổng = «Tiền DV» trong nhãn của phòng');
  const onlyPaid = u.txSummary([tx(0, 1, 1, -200_000)], filter());
  assert.deepEqual(onlyPaid, { kind: 'service', count: 0, cancelled: 0, shown: 1, discount: 0, total: 0, room: null }, 'đơn mới chỉ có tiền cọc: «Tiền DV (0 dòng)» 0 — không phải −200.000');
  assert.deepEqual(u.txSummary([tx(0, 100, 0, 50_000)], filter({ showCancelled: true })), { kind: 'service', count: 0, cancelled: 1, shown: 1, discount: 0, total: 0, room: null });
  // «k đã huỷ» đếm CÙNG LOẠI với n: một dịch vụ huỷ + một thanh toán huỷ ⇒ hàng «Tiền DV» ghi 1 đã huỷ, hàng «Tiền thanh toán» ghi 1 đã huỷ (không phải 2)
  const mixed = [tx(12, 1, 0, 100_000, 12, { discount: 1_000 }), tx(12, 1, 1, -100_000, 12, { discount: 9_999 }), tx(12, 100, 0, 70_000, 12), tx(12, 100, 1, -30_000, 12)];
  assert.deepEqual(u.txSummary(mixed, filter({ showCancelled: true })), { kind: 'service', count: 1, cancelled: 1, shown: 4, discount: 1_000, total: 100_000, room: null }, 'giảm giá chỉ cộng của dòng dịch vụ');
  assert.deepEqual(u.txSummary(mixed, filter({ showCancelled: true, nature: 1 })), { kind: 'payment', count: 1, cancelled: 1, shown: 2, discount: 9_999, total: -100_000, room: null });
});

test('Mở sẵn: ít giao dịch hoặc đang lọc ⇒ mở hết; đơn đoàn nhiều giao dịch ⇒ thu gọn; Folio lạ có giao dịch vẫn được vẽ', () => {
  assert.equal(u.txOpenKeys(FOLIOS, items(), filter()).size, 4);
  const many = Array.from({ length: u.TX_OPEN_ALL_LIMIT + 1 }, () => tx(12, 1, 0, 1000, 12));
  assert.equal(u.txOpenKeys(FOLIOS, many, filter()).size, 0);
  assert.equal(u.txOpenKeys(FOLIOS, many, filter({ room: 12 })).size, 4);
  assert.deepEqual(u.txFolios(FOLIOS, [tx(99, 1, 0, 1)]).map((f) => f.key), [0, 12, 13, 14, 99]);
});

test('Màn: một lần đọc theo đơn, CHỈ XEM (không nút ghi, không ô tích chọn dòng), mặc định ẩn dòng huỷ, dòng thanh toán để trống SL / đơn giá', () => {
  const raw = (f) => readFileSync(join(DIR, 'detail', f), 'utf8');
  const ts = raw('reservation-transactions-tab.component.ts');
  const html = raw('reservation-transactions-tab.component.html').replace(/<!--[\s\S]*?-->/g, '');
  assert.match(ts, /this\.service\.transactions\(this\.reservationId\)/);
  assert.match(ts, /showCancelled: false \};/);
  assert.ok(!/selectable|applyMutationPipe|PostPayment|CancelTransaction/.test(ts + html), 'không thao tác ghi');
  for (const key of ['qty', 'price', 'discount', 'feeRate', 'taxRate']) assert.match(html, new RegExp(`gSimpleCell="${key}" let-row>@if \\(row\\.tx && row\\.tx\\.nature === 0\\)`), key);
  assert.match(html, /@if \(list\?\.truncated\)/, 'quá giới hạn thì nói rõ số cộng chỉ tính phần đang có');
});

test('Cột «Phòng» của dòng không đính phòng: ô bảng hiện «Chưa đính» (không xuống dòng, title đủ «Không đính phòng»); ô lọc «Phòng» giữ nhãn đầy đủ', () => {
  const raw = (f) => readFileSync(join(DIR, f), 'utf8');
  const html = raw(join('detail', 'reservation-transactions-tab.component.html')).replace(/<!--[\s\S]*?-->/g, '');
  const ts = raw(join('detail', 'reservation-transactions-tab.component.ts'));
  assert.match(html, /class="g-text--warn g-text--truncate" \[attr\.title\]="'reservation\.tx\.noRoom' \| translate">\{\{ 'reservation\.tx\.noRoomShort' \| translate \}\}/, 'ô bảng: chữ ngắn + title đủ, giữ màu cảnh báo');
  assert.ok(!/\{\{ 'reservation\.tx\.noRoom' \| translate \}\}/.test(html), 'ô bảng không còn in nhãn đầy đủ');
  assert.match(ts, /name: this\.translate\.instant\('reservation\.tx\.noRoom'\)/, 'ô lọc Phòng giữ nhãn đầy đủ');
  const vi = JSON.parse(raw(join('i18n', 'vi.json'))).reservation.tx;
  const en = JSON.parse(raw(join('i18n', 'en.json'))).reservation.tx;
  assert.equal(vi.noRoom, 'Không đính phòng');
  assert.equal(vi.noRoomShort, 'Chưa đính');
  assert.ok(typeof en.noRoom === 'string' && typeof en.noRoomShort === 'string', 'en có đủ hai khoá');
});

test('dev 2026-12-25 (cùng kiểu Màn Folio): cột «Phí» · «Thuế» ghi phần trăm thay cột số tiền «Thuế & phí»; hàng tổng «Tiền DV» / «Tiền thanh toán» nối đúng', () => {
  const raw = (f) => readFileSync(join(DIR, 'detail', f), 'utf8');
  const ts = raw('reservation-transactions-tab.component.ts');
  const html = raw('reservation-transactions-tab.component.html').replace(/<!--[\s\S]*?-->/g, '');
  const cols = ts.slice(ts.indexOf('readonly columns: SimpleTableColumn<TxViewRow>[] = ['), ts.indexOf('readonly isChipActive'));
  const keys = [...cols.matchAll(/\{ key: '(\w+)'/g)].map((m) => m[1]);
  assert.deepEqual(keys, ['date', 'service', 'room', 'qty', 'price', 'discount', 'feeRate', 'taxRate', 'total', 'user', 'note'], 'thứ tự cột');
  assert.match(cols, /\{ key: 'feeRate', label: 'reservation\.tx\.col\.feeRate', headerTooltip: 'reservation\.tx\.col\.feeRateTip', width: '(\d+)px', type: 'number' \}/);
  assert.match(cols, /\{ key: 'taxRate', label: 'reservation\.tx\.col\.taxRate', headerTooltip: 'reservation\.tx\.col\.taxRateTip', width: '(\d+)px', type: 'number' \}/);
  const width = (k) => Number(new RegExp("key: '" + k + "'[^\\n]*?width: '(\\d+)px'").exec(cols)?.[1]);
  assert.ok(width('feeRate') >= 46 && width('taxRate') >= 60, 'đủ rộng cho tiêu đề «Phí» / «Thuế»: bảng kẻ ô của tab chật hơn Màn Folio — ảnh 2026-12-25 cột 54 px làm cắt «Th…»');
  assert.ok(width('feeRate') + width('taxRate') <= 108, 'hai cột phần trăm chỉ rộng hơn cột «Thuế & phí» cũ (100 px) tối đa 8 px');
  // dòng nhóm trải từ «Ngày HT» tới trước «Tổng»: phải bằng số cột đứng trước «Tổng»
  assert.equal(Number(/column\.key === 'date' \? (\d+) : 1\)/.exec(ts)?.[1]), keys.indexOf('total'), 'cellSpan của dòng Folio / Trang');
  assert.match(html, /gSimpleCell="feeRate" let-row>@if \(row\.tx && row\.tx\.nature === 0\) \{ <span \[class\.g-text--muted\]="!row\.tx\.serviceRate">\{\{ rate\(row\.tx\.serviceRate\) \}\}<\/span> \}/, 'Phí = tỷ lệ phí phục vụ; 0% và «—» hiện mờ như Màn Folio');
  assert.match(html, /gSimpleCell="taxRate" let-row>@if \(row\.tx && row\.tx\.nature === 0\) \{ <span \[class\.g-text--muted\]="!row\.tx\.taxRate">\{\{ rate\(row\.tx\.taxRate\) \}\}<\/span> \}/, 'Thuế = thuế suất');
  assert.doesNotMatch(ts + html, /taxFee/, 'danh sách không còn số tiền thuế + phí');
  assert.match(ts, /import \{[^}]*\bfolioRate\b[^}]*\} from '\.\.\/\.\.\/folio\/folio\.util';/, 'dùng lại hàm phần trăm của Màn Folio (hành vi 8,5% · 0% · thiếu số ⇒ «—» đã có test ở folio-util)');
  assert.match(ts, /rate\(value: number \| null \| undefined\): string \{ return folioRate\(value\); \}/);
  assert.match(ts, /if \(sum\.room\) \{\s*this\.footerLabel = \{\s*key: 'reservation\.tx\.footerRoom',\s*params: \{ room: [^\n]*service: this\.money\(sum\.room\.service\), paid: this\.money\(sum\.room\.paid\), balance: this\.balanceText\(sum\.room\.balance\) \},/, 'đang lọc phòng: nhãn ba số của phòng giữ nguyên');
  assert.match(ts, /this\.footer = sum\.shown \? \(sum\.kind === 'payment' \? \{ total: sum\.total \} : \{ discount: sum\.discount, total: sum\.total \}\) : null;/, 'hàng tổng: Giảm giá + Tổng (thanh toán: chỉ Tổng), giữ chỗ khi còn dòng đang hiện');
  assert.match(ts, /const base = sum\.kind === 'payment' \? 'reservation\.tx\.footerPaid' : 'reservation\.tx\.footer';\s*this\.footerLabel = \{ key: sum\.cancelled \? `\$\{base\}Cancelled` : base, params: \{ n: sum\.count, k: sum\.cancelled \} \};/, 'nhãn theo loại đang cộng, n = số dòng của loại đó');
  assert.match(html, /\[footer\]="footer" \[footerLabel\]="footerLabel" footerLabelColumn="service"/);
  const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', lang + '.json'), 'utf8')).reservation.tx;
  const vi = i18n('vi');
  assert.deepEqual([vi.footer, vi.footerCancelled, vi.footerPaid, vi.footerPaidCancelled], ['Tiền DV ({{n}} dòng)', 'Tiền DV ({{n}} dòng) · {{k}} đã huỷ', 'Tiền thanh toán ({{n}} dòng)', 'Tiền thanh toán ({{n}} dòng) · {{k}} đã huỷ']);
  assert.deepEqual([vi.col.feeRate, vi.col.feeRateTip, vi.col.taxRate, vi.col.taxRateTip, vi.col.taxFee], ['Phí', 'Phí phục vụ (%)', 'Thuế', 'Thuế suất (%)', undefined], 'nhãn dev chốt: «Phí», không «Phí DV»');
  const en = i18n('en');
  for (const k of ['footer', 'footerCancelled', 'footerPaid', 'footerPaidCancelled']) assert.ok(en[k]?.includes('{{n}}'), 'en ' + k);
  for (const k of ['feeRate', 'feeRateTip', 'taxRate', 'taxRateTip']) assert.ok(en.col[k], 'en col.' + k);
});
