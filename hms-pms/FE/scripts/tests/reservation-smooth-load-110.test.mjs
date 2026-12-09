// =============================================================================
// reservation-smooth-load-110.test.mjs — «NẠP MƯỢT» hộp có gọi API (đợt #110 phần B — dev CHỐT 2026-12-05: «form nháy nháy rất xấu», ví dụ hộp Đổi loại phòng; Reservation decisions #110).
//   (1) HÀNH VI hàm thuần `reloadView` (reservation.ui.util.ts): chưa có nội dung ⇒ khung xương đúng chỗ; đã có ⇒ GIỮ nội dung cũ, mờ + dấu chờ chỉ khi chờ > 250 ms;
//   (2) NỐI DÂY: các khối đã sửa KHÔNG còn mẫu «đang tải ⇒ thay cả khối» (một dòng «đang tải» / khung xương hiện ngay / dòng «Đang kiểm tra…» chèn giữa form), nút ghi khoá khi đang tính.
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` / `ROOM_PLAN_DIR`. Chạy: `node --test scripts/tests/reservation-smooth-load-110.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const RP = process.env.ROOM_PLAN_DIR || join(APP, 'features', 'main', 'room-plan');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');

let u;
const cleanups = [];
before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.ui.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

test('B2 / B3: reloadView — chưa có nội dung ⇒ khung xương; đã có ⇒ giữ nội dung, mờ + dấu chờ CHỈ khi LoadGate.shown (> 250 ms); xong ⇒ vẽ thường', () => {
  assert.deepEqual(u.reloadView(true, false, false), { skeleton: true, dim: false, mark: false }, 'nạp đầu < 250 ms: khung xương vô hình giữ chỗ, không dấu chờ');
  assert.deepEqual(u.reloadView(true, true, false), { skeleton: true, dim: false, mark: true });
  assert.deepEqual(u.reloadView(true, false, true), { skeleton: false, dim: false, mark: false }, 'tính lại nhanh: KHÔNG đổi gì trên màn (không nháy)');
  assert.deepEqual(u.reloadView(true, true, true), { skeleton: false, dim: true, mark: true }, 'tính lại chậm: giữ nội dung cũ, mờ + dấu chờ');
  assert.deepEqual(u.reloadView(false, true, true), { skeleton: false, dim: false, mark: false });
  assert.deepEqual(u.reloadView(false, false, false), { skeleton: false, dim: false, mark: false });
});

test('B3 / B4 / B5 — hộp Nhạy cảm (Đổi loại phòng / đối tác / nhóm giá): khối Ảnh hưởng GIỮ dòng cũ khi tính lại, không còn MỘT dòng «đang tải»; nút ghi khoá khi đang tính', () => {
  const ts = code(raw(DIR, 'sensitive', 'reservation-sensitive-form.component.ts'));
  const html = code(raw(DIR, 'sensitive', 'reservation-sensitive-form.component.html'));
  assert.ok(!/if \(this\.previewLoading\) return \[/.test(ts), 'impact KHÔNG thay cả danh sách bằng một dòng khi đang nạp');
  assert.match(ts, /readonly previewGate = new LoadGate\(\(\) => this\.cdr\.markForCheck\(\)\);\s*get previewLoading\(\): boolean \{ return this\.previewGate\.pending; \}/);
  assert.match(ts, /return reloadView\(this\.previewLoading, this\.previewGate\.shown, !!this\.preview \|\| !target \|\| target === this\.currentId\);/);
  assert.match(html, /@let rv = impactView;[\s\S]*?@if \(rv\.mark\) \{<mat-spinner class="spinner-xs"/, 'dấu chờ nhỏ ở tiêu đề khối');
  assert.match(html, /<div class="g-meta-list g-meta-list--wrap g-text--sm" \[class\.is-loading\]="rv\.dim" \[class\.is-hidden\]="rv\.skeleton">/, 'giữ dòng cũ, mờ nhẹ');
  assert.match(html, /@if \(rv\.skeleton\) \{\s*<g-skeleton \[class\.is-invisible\]="!previewGate\.shown"/, 'chưa có xem trước ⇒ khung xương đúng chỗ, vô hình < 250 ms');
  assert.match(html, /\[disabled\]="hotelChanged \|\| busy \|\| loadState !== 'ready' \|\| previewLoading \|\|/, 'B5: khoá nút ghi khi đang tính (g-button giữ chữ / độ rộng)');
});

test('B3 / B5 — hộp Sửa phòng: báo giá tính lại qua LoadGate, khối «Thay đổi khi lưu» giữ dòng (mờ), nút ghi khoá', () => {
  const ts = code(raw(DIR, 'room', 'reservation-room-form.component.ts'));
  const html = code(raw(DIR, 'room', 'reservation-room-form.component.html'));
  assert.match(ts, /if \(!query\) return of\(null\);\s*this\.quoteGate\.start\(\);/);
  assert.match(ts, /if \(this\.destroyed\) return;\s*this\.quoteGate\.stop\(\);\s*this\.quote = quote;/);
  assert.match(html, /<div class="g-meta-list g-meta-list--wrap" \[class\.is-loading\]="rv\.dim">/);
  assert.equal((html.match(/loadState !== 'ready' \|\| quoteGate\.pending"/g) ?? []).length, 2, 'cả hai nút ghi khoá khi đang tính giá');
});

test('B2 / B3 — hộp lô (Hàng loạt · Tự xếp · Nhập khách): bảng kết quả nạp qua LoadGate; khung xương chỉ khi CHƯA có kết quả; nạp lại ⇒ giữ bảng cũ (mờ)', () => {
  assert.match(code(raw(DIR, 'batch', 'reservation-batch-base.ts')), /readonly resultGate = new LoadGate\(\(\) => this\.cdr\.markForCheck\(\)\);\s*get resultLoading\(\): boolean \{ return this\.resultGate\.pending; \}/);
  for (const f of ['batch/reservation-batch-form.component.html', 'auto-assign/reservation-auto-assign-form.component.html', 'import-guests/reservation-import-guests-form.component.html']) {
    const html = code(raw(DIR, ...f.split('/')));
    assert.ok(!/@if \((?:loading \|\| )?resultLoading\) \{/.test(html), `${f}: không thay cả khối bằng khung xương mỗi lần nạp lại`);
    assert.match(html, /resultLoading && !result\)\)? \{\s*<g-skeleton \[class\.is-invisible\]="[^"]*!resultGate\.shown"/, `${f}: khung xương có trễ`);
    assert.match(html, /<app-reservation-batch-result \[result\]="result" \[class\.is-loading\]="resultGate\.shown"/, `${f}: giữ bảng cũ, mờ nhẹ`);
  }
});

test('B3 / B4 — RoomPlan Tạo đơn M5: không chèn / gỡ dòng «Đang kiểm tra…» giữa form; dấu chờ nhỏ ở tiêu đề khối Phòng; lỗi cũ giữ tới khi có kết quả', () => {
  const ts = code(raw(RP, 'create', 'room-plan-create.component.ts'));
  const html = code(raw(RP, 'create', 'room-plan-create.component.html'));
  assert.ok(!/@if \(checking\)/.test(html), 'không còn dòng trạng thái chèn giữa form');
  assert.match(ts, /readonly checkGate = new LoadGate\(\(\) => this\.cdr\.markForCheck\(\)\);\s*get checking\(\): boolean \{ return this\.checkGate\.pending; \}/);
  assert.match(html, /reservation\.create\.step\.rooms' \| translate \}\}<\/span>@if \(checkGate\.shown\) \{<mat-spinner class="spinner-xs"/);
  const start = ts.slice(ts.indexOf('this.checking = true;'), ts.indexOf('this.checking = true;') + 200);
  assert.ok(!/checkErrors = \[\]/.test(start), 'B4: không xoá khối lỗi cũ khi bắt đầu kiểm');
});

test('B2 — hộp Khách mới: ô Địa chỉ giữ bề rộng trong lúc nạp Hạng khách (không nhảy khi danh mục về)', () => {
  const html = code(raw(DIR, 'guest', 'reservation-guest-form.component.html'));
  assert.match(html, /\[class\.g-col-2\]="guestClasses\.length \|\| !guestClassesLoaded" \[class\.g-col-full\]="guestClassesLoaded && !guestClasses\.length"/);
  assert.match(code(raw(DIR, 'guest', 'reservation-guest-form.component.ts')), /error: \(\) => \{ this\.guestClasses = \[\]; this\.guestClassesLoaded = true;/);
});
