// =============================================================================
// revenue-report-ux-1224.test.mjs — canh các sửa của «dev chốt review UX 2026-12-24» cho module Báo cáo doanh thu #46 (features/main/revenue-report):
//   S8  khoá Xuất / Xem trước / In khi ô lọc đã đổi mà chưa Xem lại (+ dòng nhắc, bỏ toast «Đang tạo tệp…»);
//   D4b trang đích của «Xem chi tiết» ở Dashboard vận hành đọc `?date=` MỘT lần rồi Xem MỘT lần (Từ ngày = Đến ngày = date; chỉ Công suất / ADR / RevPAR / Doanh thu theo nhóm dịch vụ);
//   S1b «Ca {{n}}» thay «#mã ca»;  S1c bỏ «Thời gian chạy kiểm (giây)», «Sổ cái» → «Doanh thu ghi sổ»;  S2 «8%», «đ» ở khối Night Audit;
//   S4 / S9 bảng trong hộp `dense` + `trackBy`, hộp chỉ xem đóng được bằng Esc;  S11 chính tả.
// Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt — hàm thuần chạy thật, phần nối dây đọc chuỗi mã.
// Đột biến thử trên BẢN SAO ngoài cây git: `REVENUE_REPORT_UX_DIR` (thư mục module FE).
// Chạy: `node --test scripts/tests/revenue-report-ux-1224.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.REVENUE_REPORT_UX_DIR || join(APP, 'features', 'main', 'revenue-report');
// Bỏ chú thích để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const src = (rel) => code(readFileSync(join(DIR, rel), 'utf8'));
const lang = (l) => JSON.parse(readFileSync(join(DIR, 'i18n', `${l}.json`), 'utf8'))['revenue-report'];

let u;
let m;
const cleanups = [];

before(async () => {
  const a = await loadTs(join(DIR, 'revenue-report.util.ts'));
  const b = await loadTs(join(DIR, 'revenue-report.model.ts'));
  u = a.mod;
  m = b.mod;
  cleanups.push(a.cleanup, b.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const K = () => m.REVENUE_REPORT_KIND;
const f = (over = {}) => ({ ...u.emptyFilter(), ...over });

// ── S8 ─────────────────────────────────────────────────────────────────────
test('S8: filtersDiffer so theo GIÁ TRỊ; chưa Xem (applied null) ⇒ không «đổi»; outputBlock có lý do `changed` SAU lỗi / đang chạy', () => {
  const applied = f({ fromDate: '2026-12-01', toDate: '2026-12-07', roomTypeIds: [1, 2], serviceTypeIds: [4] });
  assert.equal(u.filtersDiffer(null, applied), false);
  assert.equal(u.filtersDiffer(applied, { ...applied }), false);
  assert.equal(u.filtersDiffer(applied, { ...applied, roomTypeIds: [2, 1] }), false, 'thứ tự mảng không tính');
  assert.equal(u.filtersDiffer(applied, { ...applied, toDate: '2026-12-08' }), true);
  assert.equal(u.filtersDiffer(applied, { ...applied, serviceTypeIds: [] }), true);
  assert.equal(u.filtersDiffer(applied, { ...applied, groupByDate: true }), true);
  assert.equal(u.filtersDiffer(f({ date: null }), f({ date: undefined })), false);
  assert.equal(u.outputBlock(false, false, false, true), 'notViewed');
  assert.equal(u.outputBlock(true, true, false, true), 'failed');
  assert.equal(u.outputBlock(true, false, true, true), 'running');
  assert.equal(u.outputBlock(true, false, false, true), 'changed');
  assert.equal(u.outputBlock(true, false, false, false), null);
});

test('S8 nối dây: Xuất / Xem trước / In khoá theo outputBlockKey, dòng nhắc ở thanh công cụ, KHÔNG toast «Đang tạo tệp…»', () => {
  const base = src('parts/revenue-report-page.base.ts');
  assert.match(base, /get filterChanged\(\): boolean \{ return this\.viewed && filtersDiffer\(this\.applied, this\.filter\); \}/);
  assert.match(base, /outputBlock\(this\.viewed, this\.failed, this\.running \|\| this\.busy, this\.filterChanged\)/);
  assert.doesNotMatch(base, /exporting/, 'bỏ toast «Đang tạo tệp…»');
  const bar = src('parts/revenue-report-toolbar.component.ts');
  assert.match(bar, /@if \(host\.filterChanged\) \{\s*<p class="g-text--xs g-text--warn g-m-0" role="status">\{\{ 'revenue-report\.block\.changed' \| translate \}\}<\/p>/);
  assert.equal((bar.match(/\[attr\.title\]="host\.outputBlockKey \? \(host\.outputBlockKey \| translate\) : null"/g) ?? []).length, 3, 'Xuất, Xem trước và In cùng có tooltip lý do');
  for (const l of ['vi', 'en']) {
    assert.ok(lang(l).block.changed, `block.changed ${l}`);
    assert.equal(lang(l).exporting, undefined, `bỏ khoá exporting ${l}`);
  }
  assert.equal(lang('vi').block.changed, 'Bộ lọc đã đổi — bấm Xem để cập nhật');
});

// ── D4b ────────────────────────────────────────────────────────────────────
test('D4b: readDrill đọc `date`; applyDrill đặt Từ ngày = Đến ngày cho 4 báo cáo của nút «Xem chi tiết», ngày sau D hoặc trang khác ⇒ null', () => {
  assert.deepEqual(u.readDrill((k) => (k === 'date' ? '2026-12-20' : null)), { date: '2026-12-20' });
  assert.equal(u.readDrill(() => null), null);
  assert.equal(u.readDrill(() => 'abc'), null);
  const drill = { date: '2026-12-20' };
  for (const kind of [K().Occupancy, K().Adr, K().Revpar, K().ServiceRevenue]) {
    const next = u.applyDrill(kind, f({ fromDate: '2026-12-01', toDate: '2026-12-24', roomTypeIds: [3] }), drill, '2026-12-24');
    assert.equal(next.fromDate, '2026-12-20', `fromDate ${kind}`);
    assert.equal(next.toDate, '2026-12-20', `toDate ${kind}`);
    assert.deepEqual(next.roomTypeIds, [3], 'ô khác giữ nguyên');
  }
  // A-238: lối «Xem báo cáo Night Audit» sau khi Đóng ngày mang đúng ngày vừa đóng.
  assert.equal(u.applyDrill(K().NightAudit, f(), drill, '2026-12-24').date, '2026-12-20');
  assert.equal(u.applyDrill(K().NightAudit, f(), drill, '2026-12-19'), null);
  assert.equal(u.applyDrill(K().RevenueBySource, f(), drill, '2026-12-24'), null);
  assert.equal(u.applyDrill(K().Adr, f(), null, '2026-12-24'), null, 'không tham số ⇒ không tự Xem');
  assert.equal(u.applyDrill(K().Adr, f(), drill, '2026-12-19'), null, 'ngày sau D ⇒ bỏ (máy chủ từ chối)');
});

test('D4b nối dây: đọc ActivatedRoute MỘT lần, lấy ra là hết TRƯỚC khi áp, Xem sau khi nạp ngữ cảnh (không lặp khi đổi khách sạn)', () => {
  const base = src('parts/revenue-report-page.base.ts');
  assert.match(base, /this\.drill = new ReportDrill\(readDrill\(\(k\) => route\?\.snapshot\.queryParamMap\.get\(k\) \?\? null\)\);/);
  assert.match(base, /private runDrill\(\): void \{\s*const drill = this\.drill\.take\(\);\s*const next = applyDrill\(this\.kind, this\.filter, drill, this\.systemDate\);\s*if \(!drill \|\| !next\) return;\s*this\.filter = next;\s*this\.view\(\);\s*this\.drill\.viewed\(drill, this\.turn, this\.applied\);\s*\}/);
  assert.match(base, /if \(ctx\) this\.afterContext\(ctx\);\s*if \(ctx && !keepFilter\) this\.runDrill\(\);/);
});

// ── S1 · S2 ────────────────────────────────────────────────────────────────
test('S1b / S1c / S2: «Ca {{n}}» thay mã ca; «Doanh thu ghi sổ»; bỏ «thời gian chạy kiểm»; «8%» và «đ» có chỗ nối dây', () => {
  for (const l of ['vi', 'en']) {
    assert.ok(lang(l).shiftOf, `shiftOf ${l}`);
    assert.ok(lang(l).unit.money, `unit.money ${l}`);
    assert.equal(lang(l).na.checkSeconds, undefined, `bỏ checkSeconds ${l}`);
  }
  assert.equal(lang('vi').shiftOf, 'Ca {{n}}');
  assert.equal(lang('vi').unit.money, 'đ');
  assert.equal(lang('vi').reconciliation.ledger, 'Doanh thu ghi sổ');
  const cols = src('parts/revenue-report-columns.ts');
  assert.match(cols, /t\.shift\.replace\('\{\{n\}\}', String\(v\)\)/);
  assert.doesNotMatch(cols, /`#\$\{/, 'không còn «#mã» trong cột');
  const na = src('parts/revenue-report-night-audit-blocks.component.html');
  assert.doesNotMatch(na, /checkSeconds/);
  for (const field of ['roomRevenue', 'adr', 'revpar', 'partnerCollection', 'deposit']) assert.match(na, new RegExp(`money\\(data\\.${field}\\)`), field);
  const page = src('parts/revenue-report-page.base.ts');
  assert.match(page, /pct\(value: number \| null \| undefined\): string \{[\s\S]*?\$\{formatNumberText\(n, locale, \{ min: 0, max: 2 \}\)\}%/);
  assert.match(src('service-revenue/revenue-report-service-revenue.component.html'), /rate: pct\(m\.taxRate\)/);
  const vi = readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8');
  assert.doesNotMatch(vi, /[Xx]óa|[Hh]ủy/, 'chính tả «Xoá» / «Huỷ»');
});

// ── S4 · S9 ────────────────────────────────────────────────────────────────
test('S4 / S9: bảng trong 2 hộp chi tiết `dense` + `[trackBy]`; hộp chỉ xem đóng được bằng Esc', () => {
  for (const p of ['occupancy-detail/revenue-report-occupancy-detail', 'service-revenue-detail/revenue-report-service-revenue-detail']) {
    assert.match(src(`${p}.component.html`), /<g-simple-table dense [^>]*\[trackBy\]="trackRow"/, p);
    assert.match(src(`${p}.component.ts`), /trackRow\s*=|trackRow\(/, `${p} trackRow`);
  }
  for (const p of ['occupancy/revenue-report-occupancy', 'service-revenue/revenue-report-service-revenue']) {
    assert.match(src(`${p}.component.ts`), /openEditDialogAny\(\w+, \{[^\n]*\}, 'dialog-[\w-]+', \(\) => undefined, undefined, \{ disableClose: false \}\);/, p);
  }
});
