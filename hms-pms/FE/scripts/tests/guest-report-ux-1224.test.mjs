// =============================================================================
// guest-report-ux-1224.test.mjs — canh các sửa của «dev chốt review UX 2026-12-24» cho module Báo cáo khách #48 (features/main/guest-report):
//   S8  khoá Xuất / In khi ô lọc đã đổi mà chưa Xem lại (+ dòng nhắc, bỏ toast «Đang tạo tệp…»);
//   D12 «Theo đơn»: MỘT cột «Tiền DV» (= Tiền phòng + Dịch vụ khác) ở màn VÀ tệp Xuất (export.json) — hai cột cũ không còn;
//   S3  cột «Hành động»;  S4 bảng trong hộp `dense` + `trackBy`;  S9 bảng rộng ghim 2 cột đầu + đầu bảng, hộp chi tiết đơn đóng bằng Esc và KHÔNG chân «Đóng» (hộp toàn màn hình);  S11 chính tả.
// Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt — hàm thuần chạy thật, phần nối dây đọc chuỗi mã.
// Đột biến thử trên BẢN SAO ngoài cây git: `GUEST_REPORT_UX_DIR` (thư mục module FE), `GUEST_REPORT_UX_API` (BE/App.Api.PMS).
// Chạy: `node --test scripts/tests/guest-report-ux-1224.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.GUEST_REPORT_UX_DIR || join(APP, 'features', 'main', 'guest-report');
const API = process.env.GUEST_REPORT_UX_API || join(ROOT, '..', 'BE', 'App.Api.PMS');
// Bỏ chú thích để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const src = (rel) => code(readFileSync(join(DIR, rel), 'utf8'));
const lang = (l) => JSON.parse(readFileSync(join(DIR, 'i18n', `${l}.json`), 'utf8'))['guest-report'];

let u;
const cleanups = [];

before(async () => {
  const a = await loadTs(join(DIR, 'guest-report.util.ts'));
  u = a.mod;
  cleanups.push(a.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const f = (over = {}) => ({ ...u.emptyFilter(), ...over });

// ── S8 ─────────────────────────────────────────────────────────────────────
test('S8: filtersDiffer so theo GIÁ TRỊ; chưa Xem (applied null) ⇒ không «đổi»; outputBlock có lý do `changed` SAU lỗi / đang chạy', () => {
  const applied = f({ fromDate: '2026-12-01', toDate: '2026-12-07' });
  assert.equal(u.filtersDiffer(null, applied), false);
  assert.equal(u.filtersDiffer(applied, { ...applied }), false);
  assert.equal(u.filtersDiffer(applied, { ...applied, toDate: '2026-12-08' }), true);
  assert.equal(u.filtersDiffer(f({ keyword: 'abc' }), f({ keyword: ' abc ' })), false, 'khoảng trắng đầu / cuối không tính');
  assert.equal(u.filtersDiffer(f({ keyword: 'abc' }), f({ keyword: 'abd' })), true);
  assert.equal(u.outputBlock(false, false, false, true), 'notViewed');
  assert.equal(u.outputBlock(true, true, false, true), 'failed');
  assert.equal(u.outputBlock(true, false, true, true), 'running');
  assert.equal(u.outputBlock(true, false, false, true), 'changed');
  assert.equal(u.outputBlock(true, false, false, false), null);
});

test('S8 nối dây: Xuất / In khoá theo outputBlockKey, dòng nhắc ở thanh công cụ, KHÔNG toast «Đang tạo tệp…»', () => {
  const base = src('parts/guest-report-page.base.ts');
  assert.match(base, /get filterChanged\(\): boolean \{ return this\.viewed && filtersDiffer\(this\.applied, this\.filter\); \}/);
  assert.match(base, /outputBlock\(this\.viewed, this\.failed, this\.running \|\| this\.busy, this\.filterChanged\)/);
  assert.doesNotMatch(base, /exporting/, 'bỏ toast «Đang tạo tệp…»');
  const bar = src('parts/guest-report-toolbar.component.ts');
  assert.match(bar, /@if \(host\.filterChanged\) \{\s*<p class="g-text--xs g-text--warn g-m-0" role="status">\{\{ 'guest-report\.block\.changed' \| translate \}\}<\/p>/);
  assert.equal((bar.match(/\[attr\.title\]="host\.outputBlockKey \? \(host\.outputBlockKey \| translate\) : null"/g) ?? []).length, 2, 'Xuất và In cùng có tooltip lý do');
  for (const l of ['vi', 'en']) {
    assert.ok(lang(l).block.changed, `block.changed ${l}`);
    assert.equal(lang(l).exporting, undefined, `bỏ khoá exporting ${l}`);
  }
  assert.equal(lang('vi').block.changed, 'Bộ lọc đã đổi — bấm Xem để cập nhật');
});

// ── D12 ────────────────────────────────────────────────────────────────────
test('D12: «Theo đơn» một cột «Tiền DV» ở màn (cột + nhãn + model) và ở tệp Xuất; hai cột Tiền phòng / Dịch vụ khác không còn', () => {
  const cols = src('parts/guest-report-columns.ts');
  assert.match(cols, /money\('serviceAmount'\), money\('discount'\)/);
  assert.doesNotMatch(cols, /money\('roomCharge'\)|money\('otherServices'\)/);
  assert.match(src('guest-report.model.ts'), /serviceAmount: number;/);
  for (const l of ['vi', 'en']) {
    assert.ok(lang(l).col.serviceAmount, `col.serviceAmount ${l}`);
    assert.equal(lang(l).col.roomCharge, undefined, `bỏ col.roomCharge ${l}`);
    assert.equal(lang(l).col.otherServices, undefined, `bỏ col.otherServices ${l}`);
  }
  assert.equal(lang('vi').col.serviceAmount, 'Tiền DV');
  const exportJson = JSON.parse(readFileSync(join(API, 'Export', 'GuestReport', 'Orders', 'export.json'), 'utf8'));
  const props = JSON.stringify(exportJson);
  assert.match(props, /"PropertyName":"ServiceAmount","Header":"Tiền DV \(luỹ kế\)"/);
  assert.doesNotMatch(props, /"PropertyName":"RoomCharge"|"PropertyName":"OtherServices"/);
});

// ── S3 · S11 ───────────────────────────────────────────────────────────────
test('S3 / S11: cột «Hành động»; chính tả «Xoá / Huỷ»', () => {
  assert.equal(lang('vi').col.actions, 'Hành động');
  const vi = readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8');
  assert.doesNotMatch(vi, /[Xx]óa|[Hh]ủy/);
});

// ── S4 · S9 ────────────────────────────────────────────────────────────────
test('S4 / S9: bảng hộp chi tiết đơn `dense` + `[trackBy]`; bảng rộng ghim 2 cột + đầu bảng; hộp toàn màn hình đóng bằng Esc và KHÔNG chân «Đóng»', () => {
  const html = src('order-detail/guest-report-order-detail.component.html');
  assert.match(html, /<g-simple-table dense [^>]*\[trackBy\]="trackRow"/);
  assert.doesNotMatch(html, /mat-dialog-actions/, 'hộp toàn màn hình không chân «Đóng»');
  assert.match(src('order-detail/guest-report-order-detail.component.ts'), /trackRow\s*=|trackRow\(/);
  for (const p of ['orders/guest-report-orders', 'service-usage/guest-report-service-usage']) {
    assert.match(src(`${p}.component.html`), /<g-simple-table [^>]*\[stickyStart\]="2" stickyHeader/, p);
  }
  assert.match(src('orders/guest-report-orders.component.ts'), /'dialog-fullscreen', \(\) => undefined, undefined, \{ disableClose: false \}\);/);
});
