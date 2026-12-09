// =============================================================================
// reservation-detail-v2.test.mjs — HỘP CHI TIẾT ĐƠN v2 (dev CHỐT 2026-12-04, Reservation decisions #108; ui-design-detail.md «v2» V2-1…18 + 5 câu mặc định UI-06-01-16…20).
//   (1) HÀNH VI các hàm thuần mới của `reservation.detail.util.ts`: chip có số (ẩn 0), hàng công cụ theo số phòng-đơn, dòng đếm trạng thái, phần NL / TE / EB, dòng phụ ba ô tiền
//       («Dự kiến còn thu»), chú giải theo trang, ô trải thuê giờ, bề rộng «Loại phòng» nhận phần dư, tự cuộn hôm nay với khối dính thật (DT-14 — 4 ca), mục HÀNG LOẠT,
//       lọc loại Lịch sử, chip loại Thanh toán, trạng thái rỗng Thanh toán;
//   (2) NỐI DÂY (đọc chuỗi mã nguồn — không TestBed): dải 7 ô ở [summary-band], tab Thanh toán / Thông tin đơn / Lịch sử theo v2, i18n vi / en đúng chữ đã chốt.
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module). Chạy: `node --test scripts/tests/reservation-detail-v2.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const i18n = (lang) => JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation;

let u;
const cleanups = [];
before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

// ───────────── (1) HÀNH VI ─────────────

test('V2-6 / V2-11 (UI-06-01-17 ẨN): chip chỉ khi có số > 0; «Tất cả» + chip ĐANG CHỌN luôn hiện; hàng công cụ: đơn ≤ 1 phòng-đơn không chip / không Tìm, không còn nút ⇒ không vẽ hàng', () => {
  const chips = [{ key: 'all', count: 4 }, { key: 'booked', count: 4 }, { key: 'checkin', count: 0 }, { key: 'cancel', count: 0 }, { key: 'noShow', count: null }];
  assert.deepEqual(u.visibleChips(chips, () => false).map((c) => c.key), ['all', 'booked'], 'chip 0 / chưa đếm ẩn');
  assert.deepEqual(u.visibleChips(chips, (c) => c.key === 'cancel').map((c) => c.key), ['all', 'booked', 'cancel'], 'chip đang chọn số 0 vẫn hiện (còn lối bỏ lọc)');
  assert.deepEqual(u.visibleChips([{ key: 'all', count: 0 }], () => false).map((c) => c.key), ['all'], '«Tất cả» luôn hiện');
  // #114 bỏ ô tìm chung (lọc trong cột) · #114b ô «Tìm tên khách» VỀ hàng công cụ (cột Khách hiện số) — cùng điều kiện chip
  assert.deepEqual(u.roomToolbarPlan(1, false, false), { chips: false, search: false, row: false }, 'khách lẻ 1 phòng: không hàng');
  assert.deepEqual(u.roomToolbarPlan(1, false, true), { chips: false, search: false, row: true }, '1 phòng + quyền Sửa giá: hàng chỉ có nút');
  assert.deepEqual(u.roomToolbarPlan(1, true, false), { chips: true, search: true, row: true }, 'đang lọc ⇒ giữ chip + ô tìm để bỏ lọc');
  assert.deepEqual(u.roomToolbarPlan(4, false, false), { chips: true, search: true, row: true });
  assert.deepEqual(u.roomToolbarPlan(null, false, false), { chips: false, search: false, row: false }, 'chưa có số ⇒ không vẽ');
});

test('V2-2 · V2-3 · V2-4 (UI-06-01-16 CÓ): dòng đếm trạng thái chỉ khi ≥ 2 trạng thái; NL / TE / EB chỉ khi có TE / EB, bỏ phần 0; dòng phụ ba ô tiền CHỈ khi có nghĩa + «Dự kiến còn thu»', () => {
  assert.equal(u.statusLineShown([]), false);
  assert.equal(u.statusLineShown([{ key: 'booked', n: 4 }]), false, 'một trạng thái ⇒ pill đã nói');
  assert.equal(u.statusLineShown([{ key: 'checkin', n: 1 }, { key: 'booked', n: 3 }]), true);
  assert.deepEqual(u.guestParts(16, 0, 0), [], '«16 khách» — không «(16 NL, 0 TE, 0 EB)»');
  assert.deepEqual(u.guestParts(6, 1, 0), [{ key: 'adults', n: 6 }, { key: 'childrens', n: 1 }]);
  assert.deepEqual(u.guestParts(2, 0, 1), [{ key: 'adults', n: 2 }, { key: 'babies', n: 1 }]);
  assert.deepEqual(u.moneySubLines(null), { planned: null, deposit: null, balance: null });
  // đơn mới chưa ghi Folio (ảnh v2): «Dự kiến còn thu 22.400.000» thay «Chưa ghi Folio»; không «Đã ghi Folio 0» / «gồm cọc 0»
  const fresh = { balance: 0, roomPlanned: 22_400_000, roomPosted: 0, roomNotPosted: 22_400_000, depositTotal: 0, expectedToCollect: 22_400_000 };
  assert.deepEqual(u.moneySubLines(fresh), { planned: null, deposit: null, balance: { key: 'expected', v: 22_400_000 } });
  // đã ghi hết, khách còn nợ: câu tình trạng
  const posted = { balance: 500_000, roomPlanned: 1_000_000, roomPosted: 1_000_000, roomNotPosted: 0, depositTotal: 200_000, expectedToCollect: 500_000 };
  assert.deepEqual(u.moneySubLines(posted), { planned: 1_000_000, deposit: 200_000, balance: { key: 'error' } });
  assert.deepEqual(u.moneySubLines({ ...posted, balance: 0, depositTotal: 0 }).balance, { key: 'success' }, '«Đã cân»');
});

test('V2-8 · V2-9: dòng thuê giờ trải các cột đêm từ đêm đầu; chú giải CHỈ mục có trên trang', () => {
  assert.equal(u.hourlySpan(true, 'n:2026-12-05', 'n:2026-12-05', 4), 4);
  assert.equal(u.hourlySpan(true, 'n:2026-12-06', 'n:2026-12-05', 4), null, 'chỉ ô đêm ĐẦU trải');
  assert.equal(u.hourlySpan(false, 'n:2026-12-05', 'n:2026-12-05', 4), null, 'thuê ngày không trải');
  assert.equal(u.hourlySpan(true, 'n:2026-12-05', 'n:2026-12-05', 1), null, 'một đêm không cần trải');
  const nights = ['2026-12-05', '2026-12-06', '2026-12-07', '2026-12-08'];
  const cell = (date, isPosted = false, isManual = false) => ({ date: `${date}T00:00:00`, isPosted, isManual });
  assert.deepEqual(u.legendKeys([{ rentalType: 0, cells: nights.map((d) => cell(d)) }], nights), [], 'đủ đêm, giá bảng ⇒ không chú giải nào');
  assert.deepEqual(u.legendKeys([{ rentalType: 0, cells: nights.map((d, i) => cell(d, i === 0, i === 3)) }], nights), ['manual', 'posted']);
  assert.deepEqual(u.legendKeys([{ rentalType: 0, cells: [cell('2026-12-07'), cell('2026-12-08')] }], nights), ['out'], 'thuê ngày thiếu đêm của trang ⇒ «Ngoài lưu trú»');
  assert.deepEqual(u.legendKeys([{ rentalType: 1, cells: [] }], nights), [], 'thuê giờ không phải «ngoài lưu trú»');
  assert.deepEqual(u.legendKeys([{ rentalType: 0, cells: [cell('2026-12-05', true, true)] }], ['2026-12-05']), ['posted'], 'đã ghi Folio thắng giá tay');
});

test('V2-7 · DT-14 (chạy lại 4 ca với khối dính THẬT): «Loại phòng» nhận phần dư; tự cuộn đặt hôm nay ngay sau khối dính, không bao giờ bị che', () => {
  assert.equal(u.typeColumnWidth(1520, 4), 1520 - (u.gridWidth(4) - 116));   // #113: nhóm dính phải 434 px · #121: + cột «Nhận / Trả» 116 px ⇒ khung 1520 mới dư cho Loại phòng
  assert.equal(u.typeColumnWidth(1400, 4), 116, '#121: khung 1400 hết phần dư ⇒ tối thiểu');
  assert.equal(u.typeColumnWidth(800, 30), 116, 'nhiều đêm ⇒ tối thiểu, cuộn ngang');
  const vp = 1260;   // #113: nhóm dính phải 434 px · #114b: khối trái 500 px ⇒ khung đủ «đêm trước + hôm nay» cho cả khối + 60 (500 + 60 + 220 + 434 = 1214)
  for (const block of [u.GRID_ROOM_WIDTH, u.GRID_ROOM_WIDTH + 60]) {
    assert.equal(u.todayScrollLeft(0, 30, vp, block), 0, 'ca 1: hôm nay là đêm đầu ⇒ đầu lưới');
    assert.equal(u.todayScrollLeft(15, 30, vp, block), 116 + 14 * 110, 'ca 2: đêm giữa ⇒ đêm trước hôm nay ngay sau khối dính (#121: cuộn qua cột «Nhận / Trả»)');
    assert.ok(u.todayVisible(u.todayScrollLeft(15, 30, vp, block), 15, vp, block));
    assert.equal(u.todayScrollLeft(29, 30, vp, block), 116 + 28 * 110, 'ca 3: đêm cuối');
    assert.ok(u.todayVisible(u.todayScrollLeft(29, 30, vp, block), 29, vp, block));
    assert.equal(u.todayScrollLeft(-1, 30, vp, block), 0, 'ca 4: ngoài khoảng ⇒ đầu lưới');
  }
  const wide = u.GRID_ROOM_WIDTH + 200;
  assert.equal(u.todayScrollLeft(5, 30, 1250, wide), 116 + 5 * 110, 'khối dính rộng hơn + khung hẹp ⇒ hôm nay ngay sau khối dính');
  assert.ok(u.todayVisible(u.todayScrollLeft(5, 30, 1250, wide), 5, 1250, wide));
});

test('V2-15 · V2-17 · V2-18: lọc loại Lịch sử (≤ 1 loại ⇒ không vẽ); mục HÀNG LOẠT dựng từ loại lô + số trong DTO; dòng giải thích khi thiếu LOG / PRICE', () => {
  const order = ['LOG', 'PRICE', 'MOVE', 'BATCH'];
  assert.deepEqual(u.historyKindOptions(order, order), ['all', ...order]);
  assert.deepEqual(u.historyKindOptions(['BATCH', 'MOVE'], order), ['all', 'MOVE', 'BATCH'], 'theo thứ tự chuẩn');
  assert.deepEqual(u.historyKindOptions(['MOVE'], order), [], 'một loại ⇒ không nhóm nút');
  assert.equal(u.historyHiddenByRole(order), false);
  assert.equal(u.historyHiddenByRole(['MOVE', 'BATCH']), true);
  assert.equal(u.historyHiddenByRole(['LOG', 'MOVE']), true, 'thiếu PRICE cũng báo');
  const batch = { kind: 'BATCH', action: 'M06-BATCH_CHANGE_CHECKOUT_DATE', batchTotal: 4, batchProcessed: 4, batchErrors: 0 };
  assert.deepEqual(u.batchHistoryView(batch), { op: 5, total: 4, ok: 4, errors: 0 }, '«Đổi ngày trả (hàng loạt)» · «4 phòng · xong 4 · lỗi 0»');
  assert.deepEqual(u.batchHistoryView({ ...batch, batchTotal: null, batchProcessed: null, batchErrors: null }), { op: 5, total: 0, ok: 0, errors: 0 });
  assert.equal(u.batchHistoryView({ ...batch, kind: 'LOG' }), null);
  assert.equal(u.batchHistoryView({ ...batch, action: 'ChangeCheckOutDate' }), null, 'loại lạ ⇒ giữ chữ máy chủ');
});

test('V2-11 · V2-13: chip loại Thanh toán có SỐ giao dịch hiệu lực (Đặt cọc · Thanh toán · Hoàn tiền · Công nợ); rỗng THẬT (kể cả đã huỷ) ⇒ chỉ trạng thái rỗng', () => {
  const list = { totalsByKind: [{ kind: 0, amount: 400_000, count: 2 }, { kind: 1, amount: 2_000_000, count: 1 }] };
  assert.deepEqual(u.paymentChipCounts(list), [
    { key: 'all', kind: null, count: 3 }, { key: 'k1', kind: 1, count: 1 }, { key: 'k0', kind: 0, count: 2 }, { key: 'k2', kind: 2, count: 0 }, { key: 'k3', kind: 3, count: 0 }]);
  assert.deepEqual(u.paymentChipCounts(null)[0], { key: 'all', kind: null, count: 0 });
  assert.equal(u.paymentsAllEmpty({ total: 0 }, null, true), true);
  assert.equal(u.paymentsAllEmpty({ total: 0 }, 1, true), false, 'đang lọc một loại ⇒ vẫn vẽ hàng chip (bỏ lọc được)');
  assert.equal(u.paymentsAllEmpty({ total: 0 }, null, false), false, 'đang ẩn giao dịch huỷ ⇒ có thể còn dòng huỷ');
  assert.equal(u.paymentsAllEmpty({ total: 2 }, null, true), false);
  assert.equal(u.paymentsAllEmpty(null, null, true), false);
});

// ───────────── (2) NỐI DÂY ─────────────

test('V2-1 · V2-4: dải đầu 7 ô ở khe [summary-band] (g-card--band), thứ tự ô, MỘT ⓘ ở Số dư Folio; tiền mờ + aria-busy khi nạp lại; lỗi ⇒ «—» có STAT-NA + ⟳', () => {
  const rawHtml = raw(DIR, 'detail', 'reservation-detail.component.html');
  const html = code(rawHtml);
  const head = html.slice(html.indexOf('<g-dialog-header'), html.indexOf('</g-dialog-header>'));
  const band = head.slice(head.indexOf('summary-band'), head.indexOf('} @else if (loadState'));
  assert.match(head, /<div class="g-card g-card--band rv-band" summary-band role="group" \[class\.rv-band--busy\]="moneyLoading"/);
  assert.deepEqual([...band.matchAll(/data-band="(\w+)"/g)].map((m) => m[1]), ['status', 'partner', 'orderer', 'stay', 'planned', 'service', 'paid', 'balance'], '#111: 8 ô — + «Tổng tiền dịch vụ» sau Tiền phòng');
  assert.equal((band.match(/data-money \[attr\.aria-busy\]="moneyLoading \? 'true' : null"/g) ?? []).length, 4, 'bốn ô tiền (#111 + Tổng tiền dịch vụ) mờ + aria-busy khi nạp lại (U22 / L6)');
  assert.equal((band.match(/>info<\/mat-icon>/g) ?? []).length, 1, 'MỘT ⓘ (Số dư Folio)');
  assert.ok(!/plannedTip|paidTip/.test(band));
  assert.equal((band.match(/<mat-icon aria-hidden="true">/g) ?? []).length, 1, 'không icon nhãn (B-1) — chỉ icon của pill trạng thái');
  const rawBand = rawHtml.slice(rawHtml.indexOf('summary-band'), rawHtml.indexOf('} @else if (loadState'));
  assert.equal((rawBand.match(/<!-- STAT-NA/g) ?? []).length, 4, 'mỗi ô tiền lỗi «—» có chú thích STAT-NA (#111: 4 ô)');
  assert.match(band, /\(click\)="retryMoney\(\)"/);
  assert.match(head, /\} @else if \(loadState === 'loading'\) \{\s*<div class="g-card g-card--band" summary-band aria-hidden="true">/, 'lượt nạp đầu: khung xương giữ chỗ (không nhảy)');
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(ts, /return statusLineShown\(parts\) \? parts\.map/);
  assert.match(ts, /get stayCell\(\): StayBand \{ return stayBand\(this\.reservation \?\? \{\}, this\.counts, this\.bandText\); \}/, '#111: ô Lưu trú qua hàm thuần stayBand (NL / TE / EB ở tooltip — guestParts trong util)');
  assert.match(ts, /b\.key === 'expected' \? this\.translate\.instant\('reservation\.band\.balance\.expected', \{ v: this\.money\(b\.v\) \}\)/);
  assert.match(ts, /retryMoney\(\): void \{\s*if \(this\.hotelChanged\) return;\s*this\.moneyLoading = true;\s*this\.loadMoney\(/);
});

test('V2-5 · V2-6 · V2-9 · V2-10: lưới — chip đã lọc trong g-list-toolbar; phân trang chỉ khi > 20; chú giải theo trang; bảng điều khiển «Nhận / Trả / người / Folio» (#121); câu chưa có khách ngắn', () => {
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(html, /@if \(roomsTotal > pageSizeOptions\[0\]\) \{\s*<mat-paginator footer-paginator/, 'V2-9: phân trang chỉ khi > cỡ trang nhỏ nhất');
  assert.match(html, /@for \(k of legend; track k\)/, 'V2-9: chú giải theo trang');
  assert.match(ts, /this\.legend = legendKeys\(grid\.rows, shownDays, this\.allNights \? undefined : shownDays\);/);
  assert.match(html, /\[totalLabel\]="'reservation\.grid\.totalRooms' \| translate"/);
  assert.match(html, /\[searchLabel\]="roomToolbar\.search \? 'reservation\.grid\.searchGuest' : undefined"/, 'V2-6 → #113 → #114 → #114b: ô «Tìm tên khách» của lõi ở hàng công cụ theo kế hoạch hàng');
  assert.match(html, /\} @else if \(roomToolbar\.row\) \{\s*<g-list-toolbar /, 'V2-6: không còn gì ⇒ không vẽ hàng');
  assert.match(ts, /roomToolbarPlan\(this\.counts\?\.total \?\? this\.roomsTotal, this\.filtered, this\.priceEditVisible \|\| this\.nightsToggle\.canToggle\)/);
  assert.match(ts, /readonly cellSpanOf: SimpleTableCellSpan<PriceRowView> = \(row, column\) => hourlySpan\(row\.hourly && !row\.filler, column\.key, this\.shownCols\[0\]\?\.key \?\? null, this\.shownCols\.length\);/);
  // V2-10 → #121: 4 dòng — Nhận · Trả (hàm thuần stayTimeLines) · người · Folio phòng; không «Tiền phòng»
  const stay = ts.slice(ts.indexOf('private buildStayInfo(): CtInfoOption[] {'), ts.indexOf('get editAllowed()'));
  assert.deepEqual([...stay.matchAll(/label: t\('reservation\.panel\.(\w+)'\)/g)].map((m) => m[1]).sort(), ['folioRow', 'people']);
  assert.match(stay, /const times = stayTimeLines\(r, \{ t, stamp: \(value\) => formatDateTime\(value, 'dd\/MM\/yyyy HH:mm'\) \}\);\s*return \[\s*\.\.\.times\.map\(/);
  assert.deepEqual(u.stayTimeLines({}, { t: (k) => k, stamp: (v) => v }).map((x) => x.label), ['reservation.panel.in', 'reservation.panel.out']);
  assert.ok(!/roomMoney|rowTotal/.test(stay), 'bỏ «Tiền phòng» (= cột Tổng cùng dòng)');
  assert.match(ts, /if \(room\.status === RESERVATION_STATUS\.Booked\) return this\.translate\.instant\('reservation\.panel\.noGuestBooked'\);/);
});

test('V2-11 · V2-12 · V2-13: tab Thanh toán — không thẻ card-stat; rỗng thật ⇒ chỉ g-empty-state; khung bảng con chip + nút bật / tắt đã huỷ; hàng tổng theo chip; một dòng chỉ xem dưới bảng', () => {
  const html = code(raw(DIR, 'detail', 'reservation-payments-tab.component.html'));
  const ts = code(raw(DIR, 'detail', 'reservation-payments-tab.component.ts'));
  assert.ok(!/card-stat|g-grid-5|<ct-checkbox/.test(html), 'bỏ 5 thẻ + ô tích');
  assert.match(html, /@if \(allEmpty\) \{\s*<g-empty-state icon="payments" title="reservation\.pay\.empty" description="reservation\.pay\.emptyHint" \[actionLabel\]="folioAllowed && !frozen \? 'reservation\.pay\.openFolio' : undefined"/);
  assert.match(html, /<div class="g-table-wrap">\s*<g-list-toolbar \[chips\]="shownChips" \[isChipActive\]="isChipActive" \(chipSelect\)="selectChip\(\$event\)">\s*<g-button toolbar-actions [^>]*toggle \[pressed\]="includeCancelled"/);
  assert.match(html, /<g-simple-table [^>]*\[framed\]="false" \[footer\]="footer" \[footerLabel\]="footerLabel"/);
  assert.ok(html.indexOf("'reservation.pay.readOnlyShort'") > html.indexOf('</g-simple-table>'), 'câu chỉ xem DƯỚI bảng');
  assert.ok(!/openFolio\.emit\(\)">\{\{ 'reservation\.pay\.openFolio'/.test(html.slice(html.indexOf('<g-list-toolbar'))), 'bỏ nút Folio ở hàng công cụ (một việc một lối)');
  assert.match(ts, /this\.allEmpty = paymentsAllEmpty\(this\.list, this\.kind, this\.includeCancelled\);/);
  assert.match(ts, /this\.shownChips = visibleChips\(chips, this\.isChipActive\);/);
  assert.match(ts, /\? \{ key: 'reservation\.pay\.footerNet', params: \{ n: this\.rows\.length \} \}\s*: \{ key: 'reservation\.pay\.footerKind'/, '«n dòng · tổng ròng» / «Tổng đặt cọc»');
  assert.match(ts, /selectChip\(chip: StatusChip\): void \{\s*const kind = \(chip\.id \?\? null\) as number \| null;\s*if \(this\.frozen \|\| kind === this\.kind\) return;/);
});

test('V2-14 → #109 → #121: tab Thông tin đơn — BA cột thẻ (g-grid-3), mỗi thẻ một ct-info hoặc đoạn Ghi chú; không nút; bỏ g-audit-line (hành vi ở reservation-detail-109 / -121)', () => {
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const tab = html.slice(html.indexOf('<ng-template gTab="info">'), html.indexOf('</ng-template>', html.indexOf('<ng-template gTab="info">')));
  assert.match(tab, /<div class="g-grid-3">\s*@for \(column of infoBoxes; track \$index\) \{\s*<div class="g-stack">\s*@for \(box of column; track box\.title; let last = \$last\) \{\s*<section class="g-card g-card--titled pms-card-raised" \[class\.g-flex-1\]="last">/);
  assert.match(tab, /@if \(box\.isNote\) \{\s*<p class="g-m-0 rv-note">\{\{ box\.note \}\}<\/p>\s*\} @else \{\s*<ct-info \[options\]="box\.options" layout="inline" labelWidth="148px" gap="xs" \/>/);
  assert.ok(!/layout="table"/.test(tab), '#121: bỏ bảng 2 cột của #109');
  assert.ok(!/<g-button|openEdit|openSensitive/.test(tab), 'không nút (Sửa đơn + Đổi đối tác ở đầu hộp)');
  assert.ok(!/g-audit-line|auditText/.test(tab), '#109: bỏ dòng mờ cuối tab (Ngày tạo / Người tạo… vào nhóm Theo dõi)');
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.ok(!/get auditText\(\)/.test(ts), '#109: bỏ getter auditText');
  const build = ts.slice(ts.indexOf('private buildInfo(): void {'), ts.indexOf('\n  }\n', ts.indexOf('private buildInfo(): void {')));
  assert.match(build, /const lines = infoLines\(dto, this\.counts, \{/, '#109: hàng / điều kiện / ẩn danh ở hàm thuần infoLines (canh hành vi ở reservation-detail-109)');
  assert.match(build, /this\.infoBoxes = infoColumns\(lines\)\.map\(/, '#121: chia thẻ ở hàm thuần infoColumns (tiêu đề nhóm → tiêu đề thẻ)');
  assert.match(build, /isNote: !!card\.note, note: card\.note \? String\(card\.lines\[0\]\?\.value \?\? '—'\) : ''/, 'thẻ Ghi chú = đoạn chữ riêng');
});

test('V2-15 · V2-16 · V2-17 · V2-18: tab Lịch sử — nút phân đoạn loại KHÔNG số, ô Phòng cỡ sm --rv-w-room, BẢNG dense «Thời điểm · Phòng · Việc · Người làm», tiêu đề lô từ i18n sẵn có, dòng giải thích', () => {
  const html = code(raw(DIR, 'detail', 'reservation-history-tab.component.html'));
  const ts = code(raw(DIR, 'detail', 'reservation-history-tab.component.ts'));
  assert.match(html, /@if \(kindOptions\.length\) \{\s*<ct-choice-group size="sm" \[stretch\]="false" \[hideLabel\]="true" \[ariaLabel\]="'reservation\.history\.kindAria' \| translate" \[dataSource\]="kindOptions"/);
  assert.ok(!/<g-status-chips|g-meta-list|dayTitle/.test(html), 'bỏ chip «–» và dòng thời gian nhóm ngày');
  assert.match(html, /<ct-select-for-storage plain class="input-sm mb-0 rv-hroom" \[dataSource\]="roomChoices" \[ngModel\]="roomId \?\? 0"/);
  assert.ok(!/placeholderOptionSelect/.test(html), 'nhánh plain không vẽ placeholderOptionSelect — mục «Mọi phòng» phải nằm trong dataSource (ảnh chụp kiểm: ô trống)');
  assert.match(ts, /this\.roomChoices = \[\{ id: 0, name: this\.translate\.instant\('reservation\.history\.allRooms'\) \}, \.\.\.this\.roomOptions\];/, 'V2-15: mục đầu «Mọi phòng» = 0');
  assert.match(ts, /if \(changes\['roomOptions'\] \|\| !this\.roomChoices\.length\) this\.buildRoomChoices\(\);/);
  assert.match(ts, /:host \{ --rv-w-room: 220px; \}/);
  assert.match(ts, /\.rv-hfilter \{ padding-block-start: var\(--g-space-2\); \}/, 'nhãn nổi «Phòng» không bị .rv-scroll cắt');
  assert.match(html, /<div class="g-table-wrap rv-hwrap">\s*<g-simple-table [^>]*\[framed\]="false"/, 'khung bảng tự bọc border-box — không tràn 2px sinh thanh cuộn ngang');
  assert.match(ts, /\.rv-hwrap \{ box-sizing: border-box; \}/);
  assert.match(html, /@if \(hiddenByRole\) \{\s*<span class="g-text--xs g-text--muted g-mt-2 g-mb-2">\{\{ 'reservation\.history\.hiddenByRole' \| translate \}\}<\/span>/, 'V2-18: chữ muted, không g-note; #109: cách bộ lọc bằng lớp khoảng cách lõi');
  assert.match(html, /<g-simple-table class="pms-table-m3 pms-table-m3--rows" \[columns\]="columns" \[rows\]="items" caption="reservation\.history\.caption" dense/, '#121: hình thức bảng M3 đặt trên CHÍNH bảng');
  assert.deepEqual([...ts.matchAll(/\{ key: '(\w+)', label: 'reservation\.history\.col\.\w+'/g)].map((m) => m[1]), ['at', 'roomLabel', 'what', 'user', 'act']);
  assert.match(ts, /\{ key: 'at', label: 'reservation\.history\.col\.at', width: '160px', cell: cellDateTime\(\) \}/, '#121: chữ 14px ⇒ 160 px');
  assert.match(ts, /value: \(r\) => r\.roomLabel \|\| '—'/, 'Phòng «—» khi mục cấp đơn');
  assert.match(ts, /const key = view \? BATCH_OP_KEYS\[view\.op\] : undefined;\s*return key \? this\.translate\.instant\('reservation\.history\.batchTitle', \{ op: this\.translate\.instant\(`reservation\.batch\.op\.\$\{key\}`\) \}\) : item\.title;/);
  assert.match(ts, /this\.hiddenByRole = this\.kindsKnown && historyHiddenByRole\(this\.allowedKinds\);/, '#109: chỉ sau phản hồi đầu');
  assert.match(html, /@if \(hasMore\) \{/, 'giữ «Tải thêm»');
});

test('i18n v2: chữ đã chốt ở CẢ vi + en (dải 7 ô, «Dự kiến còn thu», câu chưa có khách, sổ quỹ chung, Thanh toán, Lịch sử); bỏ khoá thừa', () => {
  const vi = i18n('vi');
  const en = i18n('en');
  assert.equal(vi.band.balance.expected, 'Dự kiến còn thu {{v}}');
  assert.equal(vi.band.roomsGuests, '{{rooms}} phòng · {{guests}} khách');
  assert.equal(vi.band.status, 'Trạng thái');
  assert.equal(vi.band.partner, 'Đối tác');
  assert.equal(vi.panel.noGuestBooked, 'Phòng chưa có khách. Thêm ít nhất một khách để Check-in.');
  assert.equal(vi.info.autoMoveToMain, 'Ghi tiền mặc định vào sổ quỹ chung', 'thay «Tự chuyển qua FOLIO Main» (R-08-02-9)');
  assert.equal(vi.pay.readOnlyShort, 'Chỉ xem. Ghi đặt cọc, thanh toán, hoàn tiền ở Folio.');
  assert.equal(vi.history.hiddenByRole, 'Thao tác sửa đơn và sửa giá chỉ hiện với quyền Nhật ký hành động.');
  assert.equal(vi.history.batchTitle, '{{op}} (hàng loạt)');
  assert.equal(vi.history.batchLine, '{{total}} phòng · xong {{ok}} · lỗi {{errors}}');
  assert.equal(vi.grid.totalRooms, 'Phòng', 'bỏ chữ nội bộ «Phòng-đơn» ở chân lưới');
  for (const [lang, r] of [['vi', vi], ['en', en]]) {
    for (const k of ['stayLabel', 'roomsGuests', 'plannedSub', 'paidSub', 'retryMoney']) assert.ok(r.band[k]?.trim(), `${lang}: band.${k}`);
    for (const k of ['adults', 'childrens', 'babies']) assert.ok(r.band.part[k]?.includes('{{n}}'), `${lang}: band.part.${k}`);
    for (const k of ['in', 'out', 'timePlanned', 'timeActual', 'movesFailed', 'people', 'folioRow', 'folioOpen', 'adultsLong', 'childrensLong']) assert.ok(r.panel[k]?.trim(), `${lang}: panel.${k}`);
    for (const k of ['stayDates', 'actual']) assert.equal(r.panel[k], undefined, `${lang}: #121 bỏ panel.${k} (thay bằng hai dòng Nhận / Trả)`);
    for (const k of ['chipAll', 'footerNet', 'footerKind', 'noMatch', 'readOnlyShort']) assert.ok(r.pay[k]?.trim(), `${lang}: pay.${k}`);
    for (const k of ['at', 'room', 'what', 'user', 'act']) assert.ok(r.history.col[k]?.trim(), `${lang}: history.col.${k}`);
    assert.ok(r.history.kindAria?.trim() && r.history.caption?.trim(), `${lang}: history.kindAria / caption`);
    for (const k of ['stay', 'rooms', 'money', 'posted', 'deposit', 'plannedTip', 'paidTip']) assert.equal(r.band[k], undefined, `${lang}: bỏ band.${k}`);
    for (const k of ['cardsAria', 'count', 'filtering', 'net', 'netTip', 'readOnlyNote']) assert.equal(r.pay[k], undefined, `${lang}: bỏ pay.${k}`);
  }
});
