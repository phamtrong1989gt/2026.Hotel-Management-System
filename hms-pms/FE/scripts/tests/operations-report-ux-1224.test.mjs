// =============================================================================
// operations-report-ux-1224.test.mjs — canh các sửa của «dev chốt review UX 2026-12-24» cho module Báo cáo vận hành #47 (features/main/operations-report):
//   S8  khoá Xuất / In khi ô lọc đã đổi mà chưa Xem lại (+ dòng nhắc, bỏ toast «Đang tạo tệp…»);   S10a đổi thẻ Khách đến ↔ Khách đi tự đọc lại sau khi đã Xem;
//   D4a Dashboard là màn gốc `operations-report` (tab ĐẦU), Sổ công nợ ở `operations-report/ledger`, đường cũ `operations-report/dashboard` chuyển hướng;
//   D4b Dashboard mang Ngày xem sang báo cáo đích bằng `?date=`, trang đích đọc MỘT lần rồi Xem MỘT lần; «Khiếu nại mức cao» mở danh sách lọc mức Cao;
//   D12 «Tiền DV» là MỘT cột / ô (màn + tệp Xuất khớp nhau);  S2 đơn vị «đ»;  S3 «Hành động»;  S4 / S9 bảng trong hộp `dense` + `trackBy`, hộp chỉ xem đóng được bằng Esc, bảng rộng ghim cột;  S10b chữ rỗng.
// Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt — hàm thuần chạy thật, phần nối dây đọc chuỗi mã.
// Đột biến thử trên BẢN SAO ngoài cây git: `OPERATIONS_REPORT_UX_DIR` (thư mục module FE), `OPERATIONS_REPORT_UX_ROUTES` (main.routes.ts), `OPERATIONS_REPORT_UX_BE` (App.Modules.PMS).
// Chạy: `node --test scripts/tests/operations-report-ux-1224.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.OPERATIONS_REPORT_UX_DIR || join(APP, 'features', 'main', 'operations-report');
const ROUTES_FILE = process.env.OPERATIONS_REPORT_UX_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const BE = process.env.OPERATIONS_REPORT_UX_BE || join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
// Bỏ chú thích để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const src = (rel) => code(readFileSync(join(DIR, rel), 'utf8'));
const lang = (l) => JSON.parse(readFileSync(join(DIR, 'i18n', `${l}.json`), 'utf8'))['operations-report'];

let u;
let m;
let d;
const cleanups = [];

before(async () => {
  const a = await loadTs(join(DIR, 'operations-report.util.ts'));
  const b = await loadTs(join(DIR, 'operations-report.model.ts'));
  const c = await loadTs(join(DIR, 'parts', 'operations-dashboard.util.ts'));
  u = a.mod;
  m = b.mod;
  d = c.mod;
  cleanups.push(a.cleanup, b.cleanup, c.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const K = () => m.OPERATIONS_REPORT_KIND;
const f = (over = {}) => ({ ...u.emptyFilter(), ...over });

// ── S10a ───────────────────────────────────────────────────────────────────
test('S10a: đổi thẻ Khách đến ↔ Khách đi — ô Trạng thái về mặc định thẻ mới; ĐÃ Xem ⇒ đọc lại, CHƯA Xem ⇒ không chạy; chọn lại đúng thẻ ⇒ không đổi', () => {
  const arrival = f({ tab: 0, statuses: [1], date: '2026-12-01' });
  const toDeparture = u.switchArrivalTab(arrival, 1, true);
  assert.equal(toDeparture.rerun, true);
  assert.equal(toDeparture.filter.tab, 1);
  assert.deepEqual(toDeparture.filter.statuses, u.defaultStatuses(1));
  assert.equal(toDeparture.filter.date, '2026-12-01', 'ô khác giữ nguyên');
  assert.equal(u.switchArrivalTab(arrival, 1, false).rerun, false, 'chưa Xem ⇒ không chạy (UI-15-06-3)');
  const same = u.switchArrivalTab(arrival, 0, true);
  assert.equal(same.rerun, false);
  assert.equal(same.filter, arrival, 'cùng thẻ ⇒ trả đúng bộ lọc cũ');
});

test('S10a nối dây: thẻ chọn bằng switchArrivalTab rồi đọc lại khi `rerun`', () => {
  const page = src('arrival/operations-report-arrival.component.ts');
  assert.match(page, /switchArrivalTab\(this\.filter, index, this\.viewed\)/);
  // 2026-12-24 R12-G b: đổi thẻ nhanh khi lượt Xem trước còn bay ⇒ `restartView` (bỏ lượt cũ), KHÔNG `view()` (bị khoá «đang đọc» ⇒ thẻ mới không được đọc). Hành vi: operations-report-race-1224.test.mjs.
  assert.match(page, /if \(plan\.rerun\) this\.restartView\(\);/);
  assert.doesNotMatch(page, /if \(plan\.rerun\) this\.view\(\);/);
});

// ── S8 ─────────────────────────────────────────────────────────────────────
test('S8: filtersDiffer so theo GIÁ TRỊ (trống = null = false, cắt khoảng trắng, mảng không theo thứ tự); chưa Xem (applied null) ⇒ không «đổi»', () => {
  const applied = f({ date: '2026-12-01', keyword: 'abc', statuses: [1, 2], roomTypeIds: [3] });
  assert.equal(u.filtersDiffer(null, applied), false);
  assert.equal(u.filtersDiffer(applied, { ...applied }), false);
  assert.equal(u.filtersDiffer(applied, { ...applied, keyword: '  abc ' }), false, 'khoảng trắng đầu / cuối không tính');
  assert.equal(u.filtersDiffer(applied, { ...applied, statuses: [2, 1] }), false, 'thứ tự mảng không tính');
  assert.equal(u.filtersDiffer(f({ partnerId: null }), f({ partnerId: undefined })), false);
  assert.equal(u.filtersDiffer(applied, { ...applied, date: '2026-12-02' }), true);
  assert.equal(u.filtersDiffer(applied, { ...applied, statuses: [1] }), true);
  assert.equal(u.filtersDiffer(applied, { ...applied, onlyWarning: true }), true);
});

test('S8: outputBlock — thứ tự lý do chưa Xem > lỗi > đang chạy > ô lọc đã đổi; sạch ⇒ null', () => {
  assert.equal(u.outputBlock(false, false, false, true), 'notViewed');
  assert.equal(u.outputBlock(true, true, false, true), 'failed');
  assert.equal(u.outputBlock(true, false, true, true), 'running');
  assert.equal(u.outputBlock(true, false, false, true), 'changed');
  assert.equal(u.outputBlock(true, false, false, false), null);
  assert.equal(u.outputBlock(true, false, false), null, 'tham số thứ tư vắng ⇒ không đổi hành vi cũ');
});

test('S8 nối dây: Xuất / In khoá theo outputBlockKey (có `changed`), dòng nhắc ở thanh công cụ, KHÔNG toast «Đang tạo tệp…»', () => {
  const base = src('parts/operations-report-page.base.ts');
  assert.match(base, /get filterChanged\(\): boolean \{ return this\.viewed && filtersDiffer\(this\.applied, this\.filter\); \}/);
  assert.match(base, /outputBlock\(this\.viewed, this\.failed, this\.running \|\| this\.busy, this\.filterChanged\)/);
  assert.doesNotMatch(base, /exporting/, 'bỏ toast «Đang tạo tệp…»');
  const bar = src('parts/operations-report-toolbar.component.ts');
  assert.match(bar, /@if \(host\.filterChanged\) \{\s*<p class="g-text--xs g-text--warn g-m-0" role="status">\{\{ 'operations-report\.block\.changed' \| translate \}\}<\/p>/);
  assert.equal((bar.match(/\[attr\.title\]="host\.outputBlockKey \? \(host\.outputBlockKey \| translate\) : null"/g) ?? []).length, 2, 'Xuất và In cùng có tooltip lý do');
  for (const l of ['vi', 'en']) {
    assert.ok(lang(l).block.changed, `block.changed ${l}`);
    assert.equal(lang(l).exporting, undefined, `bỏ khoá exporting ${l}`);
  }
  assert.equal(lang('vi').block.changed, 'Bộ lọc đã đổi — bấm Xem để cập nhật');
});

// ── D4a ────────────────────────────────────────────────────────────────────
test('D4a: Dashboard là báo cáo ĐẦU ở route gốc `operations-report`; Sổ công nợ ở `operations-report/ledger`; đường cũ chuyển hướng về gốc', () => {
  const tabs = src('operations-report-entries.ts');
  const entries = [...tabs.matchAll(/page: OPERATIONS_REPORT_PAGE\.(\w+), key: '[^']+', icon: '[^']+', path: \[([^\]]+)\]/g)]
    .map((x) => [x[1], x[2].match(/'([\w-]+)'/g).map((s) => s.slice(1, -1)).join('/')]);
  assert.deepEqual(entries, [
    ['Dashboard', 'operations-report'], ['Ledger', 'operations-report/ledger'], ['Arrival', 'operations-report/arrival-departure'],
    ['Flash', 'operations-report/daily-flash'], ['Stock', 'operations-report/stock'], ['Control', 'operations-report/internal-control'],
  ]);
  const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
  const load = (p) => new RegExp(`path: '${p}',\\s*loadComponent: \\(\\) => import\\('\\./([^']+)'\\)\\.then\\(c => c\\.(\\w+)\\)`).exec(routes);
  assert.deepEqual(load('operations-report')?.slice(1), ['operations-report/dashboard/operations-report-dashboard.component', 'OperationsReportDashboardComponent']);
  assert.deepEqual(load('operations-report/ledger')?.slice(1), ['operations-report/ledger/operations-report-ledger.component', 'OperationsReportLedgerComponent']);
  assert.match(routes, /path: 'operations-report\/dashboard',\s*redirectTo: 'operations-report',\s*pathMatch: 'full'/);
  // Không còn liên kết nào tới đường cũ của Sổ công nợ (`['operations-report']` đứng một mình ở chỗ điều hướng).
  const all = ['dashboard/operations-report-dashboard.component.ts', 'parts/operations-dashboard.util.ts', 'ledger/operations-report-ledger.component.ts'].map(src).join('\n');
  assert.doesNotMatch(all, /operations-report\/dashboard/);
});

// ── D4b ────────────────────────────────────────────────────────────────────
test('D4b: readDrill đọc `date` đúng dạng; applyDrill áp cho báo cáo mở từ ô của Dashboard, đúng kỳ của ô', () => {
  assert.deepEqual(u.readDrill((k) => (k === 'date' ? '2026-12-20' : null)), { date: '2026-12-20' });
  assert.equal(u.readDrill(() => null), null);
  assert.equal(u.readDrill(() => 'hôm qua'), null, 'ngày sai dạng ⇒ bỏ');
  const drill = { date: '2026-12-20' };
  const next = u.applyDrill(K().ArrivalDeparture, f({ date: '2026-12-24', statuses: [1] }), drill);
  assert.equal(next.date, '2026-12-20');
  assert.deepEqual(next.statuses, [1], 'ô khác giữ nguyên');
  assert.equal(u.applyDrill(K().Stock, f(), drill), null, 'trang khác không nhận ?date');
  assert.equal(u.applyDrill(K().DailyFlash, f(), drill), null);
  // 2026-12-26 (decisions #39): ô tiền mở báo cáo gốc đúng kỳ của ô ⇒ hàng tổng khớp số vừa bấm.
  assert.equal(u.applyDrill(K().CityLedger, f(), drill).asOfDate, '2026-12-20');
  const control = u.applyDrill(K().InternalControl, f({ fromDate: '2026-10-01', toDate: '2026-12-24' }), drill);
  assert.deepEqual([control.fromDate, control.toDate], ['2026-12-01', '2026-12-20']);
  assert.deepEqual(u.applyDrill(K().GuestLedger, f({ balanceKind: 0 }), drill), f({ balanceKind: 0 }), 'số tại thời điểm xem: không đổi ô lọc, chỉ Xem ngay');
  for (const k of [K().GuestLedger, K().CityLedger, K().InternalControl]) assert.equal(u.applyDrill(k, f(), null), null, 'mở từ menu ⇒ không tự Xem');
  assert.equal(u.applyDrill(K().ArrivalDeparture, f(), null), null, 'không tham số ⇒ không tự Xem');
});

test('D4b: Dashboard — drillQuery chỉ nhận yyyy-MM-dd; «Khiếu nại mức cao» mang severity=2; đích khác không mang tham số', () => {
  assert.deepEqual(d.drillQuery('2026-12-20'), { date: '2026-12-20' });
  assert.deepEqual(d.drillQuery('2026-12-20T00:00:00'), { date: '2026-12-20' });
  assert.equal(d.drillQuery(null), undefined);
  assert.equal(d.drillQuery('20/12/2026'), undefined);
  assert.deepEqual(d.ATTENTION_ROUTES.complaintHigh, ['complaint']);
  assert.deepEqual(d.ATTENTION_QUERIES.complaintHigh, { severity: '2' });
  assert.equal(d.ATTENTION_QUERIES.complaint, undefined, 'dòng «đang mở» mở danh sách mặc định');
  assert.equal(d.ATTENTION_QUERIES.roomPlan, undefined);
  assert.equal(d.ATTENTION_QUERIES.shift, undefined);
});

test('D4b nối dây: liên kết của Dashboard mang Ngày xem; Sổ công nợ mở đúng thẻ; trang đích đọc ActivatedRoute MỘT lần, lấy ra là hết TRƯỚC khi áp, Xem sau khi nạp ngữ cảnh', () => {
  const page = src('dashboard/operations-report-dashboard.component.ts');
  assert.match(page, /const day = this\.drillDay;[\s\S]*?buildDashLinks\(role, day, this\.can, live\)/);
  assert.match(src('ledger/operations-report-ledger.component.ts'), /queryParamMap\.get\('book'\) === 'city'\) this\.ledgerKind = OPERATIONS_REPORT_KIND\.CityLedger;/);
  const base = src('parts/operations-report-page.base.ts');
  assert.match(base, /this\.drill = new ReportDrill\(readDrill\(\(k\) => route\?\.snapshot\.queryParamMap\.get\(k\) \?\? null\)\);/);
  assert.match(base, /private runDrill\(\): void \{\s*const drill = this\.drill\.take\(\);\s*const next = applyDrill\(this\.reportKey, this\.filter, drill\);\s*if \(!drill \|\| !next\) return;\s*this\.filter = next;\s*this\.view\(\);\s*this\.drill\.viewed\(drill, this\.turn, this\.applied\);\s*\}/);
  assert.match(base, /if \(ctx\) this\.afterContext\(ctx\);\s*if \(ctx && !keepFilter\) this\.runDrill\(\);/);
  const attention = src('parts/operations-dashboard.util.ts');
  assert.match(attention, /goto: i\.can\.complaint \? 'complaintHigh' : null/);
});

// ── D12 · S2 ───────────────────────────────────────────────────────────────
test('D12: Báo cáo nhanh chỉ MỘT ô «Tiền DV» (không «Trong đó» tiền phòng / thuê giờ / dịch vụ khác); S2 tiền có «đ»', () => {
  const html = src('parts/operations-report-flash-blocks.component.html');
  assert.doesNotMatch(html, /roomPart|hourPart|otherPart/);
  assert.match(html, /money\(data\.totalRevenue\)/);
  assert.match(html, /money\(data\.roomRevenue\)/, 'ADR / RevPAR giữ «Doanh thu phòng»');
  const vi = lang('vi');
  assert.equal(vi.col.totalRevenue, 'Tiền DV');
  for (const l of ['vi', 'en']) for (const k of ['roomPart', 'hourPart', 'otherPart']) assert.equal(lang(l).col[k], undefined, `${k} ${l}`);
  assert.match(src('parts/operations-report-flash-blocks.component.ts'), /money\(value: number \| null \| undefined\): string \{/);
  assert.match(src('parts/ops-dash-trend.component.ts'), /moneyText\(/);
  assert.equal(vi.dashboard.trend.million, '{{n}} triệu');
});

test('D12 BE: tệp Xuất Báo cáo nhanh khớp màn — «Tiền DV» là MỘT dòng, không còn «Trong đó: Tiền phòng / Thuê giờ / Dịch vụ khác»', () => {
  const cs = code(readFileSync(join(BE, 'Application', 'OperationsReportService.Output.cs'), 'utf8'));
  assert.match(cs, /Block = "Doanh thu", Label = "Tiền DV", Value = Money\(flash\.TotalRevenue\)/);
  assert.doesNotMatch(cs, /Trong đó: (Tiền phòng|Thuê giờ|Dịch vụ khác)/);
  assert.doesNotMatch(cs, /Label = "Tổng doanh thu"/);
});

// ── S3 · S11 · S10b ────────────────────────────────────────────────────────
test('S3 / S11 / S10b: cột «Hành động», chính tả «Xoá / Huỷ», chữ rỗng của «Phòng trống đêm mai»', () => {
  for (const l of ['vi', 'en']) {
    const text = readFileSync(join(DIR, 'i18n', `${l}.json`), 'utf8');
    if (l === 'vi') {
      assert.doesNotMatch(text, /[Xx]óa|[Hh]ủy/, 'chính tả «Xoá» / «Huỷ»');
      assert.equal(lang(l).col.actions, 'Hành động');
    }
    assert.ok(lang(l).dashboard.tomorrowEmpty, `tomorrowEmpty ${l}`);
  }
  assert.equal(lang('vi').dashboard.tomorrowEmpty, 'Khách sạn chưa có loại phòng');
  assert.match(src('parts/ops-dash-tomorrow-list.component.ts'), /emptyKey="operations-report\.dashboard\.tomorrowEmpty"/);
});

// ── S4 · S9 ────────────────────────────────────────────────────────────────
test('S4: bảng trong 4 hộp chi tiết gọn (`dense`) và có `[trackBy]`; hàm trackRow có thật', () => {
  const dialogs = ['arrival-rooms/operations-report-arrival-rooms', 'city-ledger-detail/operations-report-city-ledger-detail', 'deposit-detail/operations-report-deposit-detail', 'stock-movements/operations-report-stock-movements'];
  for (const p of dialogs) {
    const html = src(`${p}.component.html`);
    assert.match(html, /<g-simple-table dense [^>]*\[trackBy\]="trackRow"/, p);
    assert.match(src(`${p}.component.ts`), /trackRow\s*=|trackRow\(/, `${p} trackRow`);
  }
});

test('S9: bảng rộng ghim 2 cột đầu + đầu bảng (Khách đến và đi, Sổ công nợ, Tồn kho); hộp chỉ xem đóng được bằng Esc', () => {
  for (const p of ['arrival/operations-report-arrival', 'ledger/operations-report-ledger', 'stock/operations-report-stock']) {
    assert.match(src(`${p}.component.html`), /<g-simple-table [^>]*\[stickyStart\]="2" stickyHeader/, p);
  }
  for (const p of ['arrival/operations-report-arrival', 'stock/operations-report-stock']) {
    assert.match(src(`${p}.component.ts`), /\{ disableClose: false \}\)/, p);
  }
  const ledger = src('ledger/operations-report-ledger.component.ts');
  assert.equal((ledger.match(/\{ disableClose: false \}\)/g) ?? []).length, 2, 'hộp Tiền cọc và City Ledger');
});
