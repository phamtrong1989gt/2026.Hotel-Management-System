// =============================================================================
// reservation-detail-mutation-129.test.mjs — BỐN đột biến còn lọt của hộp «Chi tiết đơn» (backlog «Đợt #121»; decisions #129; dev chốt nhóm «Siết test lỏng» 2026-12-09).
// Trước đây bốn chỗ này chỉ có regex trên mã nguồn (hoặc không có gì) nên đột biến vẫn xanh. Mọi ca dưới đây CHẠY mã thật của thành viên component (`_box-harness.mjs`: `box(key, heads, deps, state)`
// với `this` giả) và hàm thuần thật của `reservation.detail.util.ts`; riêng chỗ chỉ nằm ở mẫu HTML (lớp in đậm của dòng phụ) dùng regex CHẶT có nói lý do.
//   B1 `togglePage`  — đúng MỘT lần `cdr.detectChanges()` đồng bộ, lúc `pageClick` đã đặt (ô Material vẽ trạng thái vừa bấm) và tập chọn CHƯA ghi; xong thì `pageClick` về null, tập chọn mới, `markForCheck`.
//   B2 mục «Lưu trú» — giờ THỰC in đậm (`g-text--strong`), giờ dự kiến (chưa Check-in / out) KHÔNG đậm: hàm thuần `stayTimeLines` + khâu dựng `buildStayInfo` của component.
//   B3 thuê giờ      — chữ sau tiêu đề «Lưu trú» (`staySpanText`) và dải đầu đơn (`stayBand`): thuê giờ ⇒ «n giờ», KHÔNG «n đêm».
//   B4 «Dự kiến còn thu» — chỉ dòng này đậm: `moneySubs.expected` đúng khi còn đêm CHƯA ghi Folio (`roomNotPosted > 0`), sai ở mọi ca khác; mẫu chỉ gắn lớp đậm cho MỘT dòng phụ (regex chặt).
// Giới hạn nói thẳng: không dựng component Angular / DOM — lớp CSS có thật sự đậm trên màn chỉ do mẫu + SCSS của hộp quyết (ui-snap đã chụp ở #121).
// Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR`. Chạy: `node --test scripts/tests/reservation-detail-mutation-129.test.mjs` (ở FE/).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { loadTs } from './_ts-loader.mjs';
import { DIR, box, html, t } from './_box-harness.mjs';

let u;
let batch;
const cleanups = [];

before(async () => {
  const [util, batchUtil] = await Promise.all([loadTs(join(DIR, 'reservation.detail.util.ts')), loadTs(join(DIR, 'reservation.batch.util.ts'))]);
  [util, batchUtil].forEach((x) => cleanups.push(x.cleanup));
  u = util.mod;
  batch = batchUtil.mod;
});
after(() => cleanups.forEach((c) => c?.()));

// ───────────────────────── B1 togglePage ─────────────────────────

/** Hộp giả với mã THẬT của `togglePage` + `pageSelectableIds`; `cdr` giả GHI trạng thái ngay lúc `detectChanges()` chạy (chỗ Material đọc `pageClick`). */
function pageBox({ selectable = [1, 2, 3], selected = [], max = 100 } = {}) {
  const log = { detect: [], marks: [], sync: 0, order: [] };
  const x = box('detail', ['togglePage(', 'private get pageSelectableIds('], { togglePageSelection: batch.togglePageSelection }, {
    rowViews: [...selectable, 99].map((id) => ({ id, room: id === 99 ? null : { id } })), batchSelectable: (room) => room !== null,
    batchSelected: new Set(selected), maxRooms: max, batchLimitHit: false, pageClick: null,
    cdr: {
      detectChanges() { log.order.push('detect'); log.detect.push({ pageClick: x.pageClick ? { ...x.pageClick } : null, selected: [...x.batchSelected] }); },
      markForCheck() { log.order.push('mark'); log.marks.push([...x.batchSelected]); },
    },
    syncBatchModel() { log.order.push('sync'); log.sync++; },
  });
  return { x, log };
}

test('B1 togglePage: đúng MỘT detectChanges đồng bộ, lúc pageClick = ô vừa bấm và tập chọn CHƯA ghi; xong ⇒ pageClick null, tập chọn mới, markForCheck sau cùng', () => {
  const { x, log } = pageBox({ selected: [50] });
  x.togglePage(true);
  assert.equal(log.detect.length, 1, 'đúng một lần vẽ đồng bộ (đột biến chèn thêm / bỏ lời gọi ⇒ đỏ)');
  assert.deepEqual(log.detect[0].pageClick, { all: true, some: false }, 'lúc vẽ: ô «chọn tất cả» mang đúng trạng thái người dùng vừa bấm (Material tự đặt) — không phải trạng thái thật');
  assert.deepEqual(log.detect[0].selected, [50], 'lúc vẽ: tập chọn CHƯA ghi (vẽ trước, ghi sau)');
  assert.equal(x.pageClick, null, 'xong lượt: pageClick về null ⇒ ô theo trạng thái thật');
  assert.deepEqual([...x.batchSelected].sort((a, b) => a - b), [1, 2, 3, 50], 'chọn cả trang (3 phòng chọn được), giữ trang khác (50); dòng không chọn được (99) bị bỏ');
  assert.deepEqual(log.order, ['detect', 'sync', 'mark'], 'thứ tự: vẽ đồng bộ → đồng bộ SelectionModel → markForCheck cuối');
  assert.equal(log.marks.length, 1);
  assert.deepEqual(log.marks[0].sort((a, b) => a - b), [1, 2, 3, 50], 'markForCheck chạy khi tập chọn đã là bản mới');
});

test('B1 togglePage: bỏ chọn trang ⇒ pageClick {all:false}; chạm trần ⇒ vẫn vẽ trạng thái VỪA BẤM một lượt rồi ghi trạng thái thật (không đứng ở «đã tích»)', () => {
  const off = pageBox({ selected: [1, 2, 3, 50] });
  off.x.togglePage(false);
  assert.deepEqual(off.log.detect.map((d) => d.pageClick), [{ all: false, some: false }]);
  assert.deepEqual([...off.x.batchSelected], [50], 'bỏ chọn phòng của trang, giữ trang khác');
  assert.equal(off.x.batchLimitHit, false);

  const capped = pageBox({ selectable: [1, 2, 3], max: 2 });
  capped.x.togglePage(true);
  assert.deepEqual(capped.log.detect.map((d) => d.pageClick), [{ all: true, some: false }], 'lúc vẽ vẫn là ô vừa bấm');
  assert.equal(capped.x.batchSelected.size, 2, 'chọn tới trần CF-10');
  assert.equal(capped.x.batchLimitHit, true, 'vượt trần ⇒ câu ERR-LIMIT');
  assert.equal(capped.x.pageClick, null, 'sau đó ô theo tập chọn thật (một phần)');
  assert.equal(capped.log.detect.length, 1);
});

// ───────────────────────── B2 giờ thực in đậm ─────────────────────────

const stamp = (value) => `S[${value}]`;
const room = (over = {}) => ({ id: 7, rentalType: 0, nights: 2, adults: 2, childrens: 0, isBreakfast: false, checkInTime: '2026-12-01T14:00:00', checkOutTime: '2026-12-03T12:00:00', actualCheckInTime: null, actualCheckOutTime: null, folioBalance: 0, ...over });

test('B2 stayTimeLines: có giờ thực ⇒ actual=true + dòng phụ «Thực tế · dự kiến»; chưa có ⇒ actual=false, một dòng «dự kiến», KHÔNG dòng phụ', () => {
  const x = { t, stamp };
  const booked = u.stayTimeLines(room(), x);
  assert.deepEqual(booked.map((l) => [l.actual, l.hint]), [[false, ''], [false, '']], 'đơn Booked: cả hai dòng là giờ dự kiến — không đậm, không dòng phụ');
  assert.ok(booked.every((l) => l.label.includes('reservation.panel.timePlanned')), 'giờ dự kiến kèm nhãn «dự kiến»');
  const inHouse = u.stayTimeLines(room({ actualCheckInTime: '2026-12-01T15:10:00' }), x);
  assert.deepEqual(inHouse.map((l) => l.actual), [true, false], 'đang ở: Nhận = giờ thực (đậm), Trả vẫn dự kiến (không đậm)');
  assert.equal(inHouse[0].value, 'S[2026-12-01T15:10:00]', 'giờ thực thay giá trị, không kèm «dự kiến»');
  assert.ok(inHouse[0].hint.startsWith('reservation.panel.timeActual'), 'dòng phụ giữ giờ dự kiến để đối chiếu');
  assert.deepEqual(u.stayTimeLines(room({ actualCheckInTime: '2026-12-01T15:10:00', actualCheckOutTime: '2026-12-03T11:00:00' }), x).map((l) => l.actual), [true, true]);
  assert.deepEqual(u.stayTimeLines({}, x).map((l) => [l.actual, l.value]), [[false, '—'], [false, '—']], 'không có giờ nào ⇒ «—», không đậm');
});

/** `buildStayInfo` THẬT với `selected` = phòng-đơn; dịch / định dạng giả ghi khoá. */
function stayBox(selected) {
  return box('detail', ['buildStayInfo(', 'private folioWords('], { stayTimeLines: u.stayTimeLines, balanceToneClass: (v) => (v ? 'g-text--error' : 'g-text--muted'), nothingPosted: (...a) => a.every((x) => !x), formatDateTime: (v) => `F[${v}]` }, {
    selected, rowViews: [], folioAllowed: false, money: (v) => `M(${v})`, openFolio() {},
  });
}
const boldOf = (info) => info.map((o) => o.valueClass === 'g-text--strong');

test('B2 buildStayInfo: CHỈ dòng giờ THỰC mang g-text--strong; giờ dự kiến, «người», «Folio phòng» không đậm', () => {
  const none = stayBox(room()).buildStayInfo();
  assert.equal(none.length, 4, 'Nhận · Trả · người · Folio phòng');
  assert.deepEqual(boldOf(none), [false, false, false, false], 'chưa Check-in: không dòng nào đậm (đột biến «luôn đậm» ⇒ đỏ)');
  assert.ok(!none.some((o) => 'valueClass' in o && o.valueClass === 'g-text--strong'));
  const inHouse = stayBox(room({ actualCheckInTime: '2026-12-01T15:10:00' })).buildStayInfo();
  assert.deepEqual(boldOf(inHouse), [true, false, false, false], 'đã Check-in: chỉ «Nhận» đậm (đột biến «không đậm khi có giờ thực» ⇒ đỏ)');
  const out = stayBox(room({ actualCheckInTime: '2026-12-01T15:10:00', actualCheckOutTime: '2026-12-03T11:00:00' })).buildStayInfo();
  assert.deepEqual(boldOf(out), [true, true, false, false], 'đã Check-out: cả «Nhận» và «Trả» đậm');
  assert.deepEqual(stayBox(null).buildStayInfo(), [], 'chưa chọn phòng ⇒ không dòng');
});

// ───────────────────────── B3 thuê giờ ⇒ «n giờ», không «n đêm» ─────────────────────────

const spanBox = (selected) => box('detail', ['get staySpanText('], {}, { selected });

test('B3 staySpanText: thuê giờ ⇒ «n giờ» (làm tròn giờ, không âm), thuê ngày ⇒ «n đêm»; không chọn phòng ⇒ rỗng', () => {
  const hourly = spanBox(room({ rentalType: 1, nights: 1, checkInTime: '2026-12-01T10:00:00', checkOutTime: '2026-12-01T14:00:00' })).staySpanText;
  assert.equal(hourly, 'reservation.band.hours:{"n":4}', 'thuê giờ: 4 giờ');
  assert.ok(!hourly.includes('nights'), 'thuê giờ KHÔNG ghi «n đêm» dù room.nights = 1');
  assert.equal(spanBox(room({ rentalType: 1, nights: 3, checkInTime: '2026-12-01T10:00:00', checkOutTime: '2026-12-01T12:20:00' })).staySpanText, 'reservation.band.hours:{"n":2}', '2 giờ 20 ⇒ làm tròn 2');
  assert.equal(spanBox(room({ rentalType: 1, checkInTime: '2026-12-01T14:00:00', checkOutTime: '2026-12-01T10:00:00' })).staySpanText, 'reservation.band.hours:{"n":0}', 'giờ trả trước giờ nhận ⇒ 0, không âm');
  assert.equal(spanBox(room({ rentalType: 0, nights: 3 })).staySpanText, 'reservation.band.nights:{"n":3}', 'thuê ngày: n đêm lấy từ phòng-đơn');
  assert.equal(spanBox(null).staySpanText, '');
});

test('B3 stayBand (dải đầu đơn): thuê giờ ⇒ dòng phụ «n giờ» không «đêm»; thuê ngày ⇒ «n đêm» không «giờ»', () => {
  const x = { t, dow: (d) => `D${d}`, time: (v) => v.slice(11, 16) };
  const hourly = u.stayBand({ arrival: '2026-12-01T10:00:00', departure: '2026-12-01T14:00:00', rentalType: 1 }, null, x);
  assert.ok(hourly.sub.includes('reservation.band.hours:{"n":4}'), hourly.sub);
  assert.ok(!hourly.sub.includes('nights') && !hourly.tip.includes('nights'), 'thuê giờ: không «đêm» ở dòng phụ lẫn tooltip');
  const daily = u.stayBand({ arrival: '2026-12-01T14:00:00', departure: '2026-12-04T12:00:00', rentalType: 0 }, null, x);
  assert.ok(daily.sub.includes('reservation.band.nights:{"n":3}'), daily.sub);
  assert.ok(!daily.sub.includes('hours'), 'thuê ngày: không «giờ»');
});

// ───────────────────────── B4 «Dự kiến còn thu» ─────────────────────────

const money = (over = {}) => ({ balance: 0, roomPlanned: 0, roomPosted: 0, roomNotPosted: 0, depositTotal: 0, expectedToCollect: 0, ...over });
const subsBox = (moneySummary, moneyFailed = false) => box('detail', ['get moneySubs('], { moneySubLines: u.moneySubLines }, { moneySummary, moneyFailed, money: (v) => `M(${v})` });

test('B4 moneySubs.expected: đúng CHỈ khi còn đêm chưa ghi Folio (roomNotPosted > 0) — dòng «Dự kiến còn thu x»; mọi ca khác (câu tình trạng, lỗi tải, chưa có số) ⇒ false', () => {
  const owing = subsBox(money({ balance: 200_000, roomPlanned: 1_000_000, roomPosted: 400_000, roomNotPosted: 600_000, expectedToCollect: 800_000 })).moneySubs;
  assert.equal(owing.expected, true, 'còn đêm chưa ghi ⇒ in đậm');
  assert.equal(owing.balance, 'reservation.band.balance.expected:{"v":"M(800000)"}', 'câu = «Dự kiến còn thu» với số expectedToCollect');
  for (const [name, summary] of [
    ['số dư 0, đã ghi đủ ⇒ «Đã cân»', money({ balance: 0, roomPlanned: 1_000_000, roomPosted: 1_000_000 })],
    ['số dư 0, chưa ghi gì ⇒ «Chưa ghi Folio»', money({ balance: 0, roomPlanned: 1_000_000 })],
    ['khách còn nợ (số dư > 0) nhưng đã ghi đủ đêm', money({ balance: 500_000, roomPlanned: 500_000, roomPosted: 500_000 })],
    ['số dư âm (thu thừa)', money({ balance: -50_000, roomPlanned: 500_000, roomPosted: 500_000 })],
    ['không có gì', money()],
  ]) {
    const subs = subsBox(summary).moneySubs;
    assert.equal(subs.expected, false, `${name}: KHÔNG in đậm (đột biến «luôn đậm» ⇒ đỏ)`);
    assert.ok(!subs.balance.includes('expected'), `${name}: không câu «Dự kiến còn thu»`);
  }
  assert.equal(subsBox(null).moneySubs.expected, false, 'chưa nạp tiền ⇒ không đậm');
  const failed = subsBox(money({ roomNotPosted: 600_000, expectedToCollect: 800_000 }), true).moneySubs;
  assert.deepEqual([failed.paid, failed.balance, failed.expected], ['', '', false], 'lỗi tải tiền ⇒ không dòng phụ, không đậm');
});

test('B4 mẫu: lớp in đậm `rv-band__sub--strong` gắn cho ĐÚNG MỘT dòng phụ — dòng của Số dư Folio, theo `subs.expected` (regex chặt: lớp này chỉ có trong mẫu HTML, không có hàm để chạy)', () => {
  const h = html('detail');
  const uses = [...h.matchAll(/rv-band__sub--strong/g)];
  assert.equal(uses.length, 1, 'đúng một nơi dùng lớp đậm — thêm nơi thứ hai (vd dòng phụ khác luôn đậm) ⇒ đỏ');
  assert.match(h, /<span class="rv-band__sub" \[class\.rv-band__sub--strong\]="subs\.expected" \[attr\.title\]="subs\.balance">\{\{ subs\.balance \}\}<\/span>/, 'gắn ĐIỀU KIỆN theo subs.expected trên dòng subs.balance (không `="true"`, không lớp tĩnh)');
  for (const plain of ['subs.paid']) assert.match(h, new RegExp(`<span class="rv-band__sub" \\[attr\\.title\\]="${plain.replace('.', '\\.')}">`), `${plain}: dòng phụ thường, không đậm`);
});
