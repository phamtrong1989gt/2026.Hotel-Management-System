// =============================================================================
// probe-3-hop-edit.test.mjs — đợt «3 hộp Sửa đỏ ở máy canh mới» (dev CHỐT 2026-12-06 «chốt»; phiên lõi đo `ui-snap --probe-form`, dev server 4900, 1366):
//   (1) Customer — bước c′ ĐỎ: xoá «Họ tên» rồi bấm «Lưu & đóng» ⇒ nút bị KHOÁ khi form sai (ô không đỏ, con trỏ không nhảy). Chữa: `[jumpToInvalid]="true"` trên `g-dialog-footer` (lõi lo đánh dấu ô + nhảy ô lỗi đầu).
//   (2) Hotel — bước d ĐỎ (nháy khi mở: 0 ô rồi 27 ô, cao 526 → 691px). Chữa: `patchDtoOnce = true`, form LUÔN có mặt (không `@case ('loading')` g-skeleton thay form), các thẻ mở sẵn ngay lúc mở, dải tóm tắt giữ chỗ + ẩn theo `dtoPending`.
//   (3) Room — bước d ĐỎ (nhãn ba ô chọn đổi chữ «Tầng 1» → «TANG_1 - Tầng 1» ở ~389 ms). Chữa: `patchDtoOnce = true` + `detailApi()` chờ chi tiết CÙNG ba danh sách ban đầu (`detailWithOptions`) + khu vực của Tầng lấy từ dòng lưới (`zoneIdAtOpen`).
//   HÀNH VI THẬT (không regex): (a) CHÍNH `DialogSaveFlow` của lõi chạy với chế độ lỗi suy từ footer THẬT của từng hộp (có `[jumpToInvalid]="true"` ⇒ `jump`, không ⇒ `ignore` như footer lõi): form có ô sai ⇒ nút KHÔNG khoá,
//   bấm Lưu ⇒ không gọi saveApi, mọi ô đã chạm, con trỏ vào ô sai ĐẦU theo thứ tự DOM; (b) `detailWithOptions` + `zoneIdAtOpen` chạy rxjs thật. Phần nối dây (.ts / .html) soát mã đã BỎ chú thích.
//   Đột biến trên BẢN SAO: `PROBE3_FE_DIR` = bản sao thư mục `src/app/features` (cần cả `main/{customer,hotel,room}` và `shared`) — xem báo cáo của đợt: mỗi sửa bị phá ⇒ ít nhất một ca ĐỎ.
//   Chạy: `node --test scripts/tests/probe-3-hop-edit.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const FEATURES = process.env.PROBE3_FE_DIR || join(APP, 'features');
const MAIN = join(FEATURES, 'main');
const CORE_FLOW = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'dialogs', 'dialog-save-flow', 'dialog-save-flow.ts');
const rx = createRequire(join(ROOT, 'package.json'))('rxjs');
const RX_NAMES = ['Observable', 'ReplaySubject', 'catchError', 'debounce', 'defaultIfEmpty', 'forkJoin', 'of', 'timer', 'map', 'take'];
const rxStub = `import { createRequire } from 'node:module';
  const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
  ${RX_NAMES.map((n) => `export const ${n} = rx.${n};`).join('\n')}`;

const raw = (...p) => readFileSync(join(...p), 'utf8');
/** Bỏ chú thích HTML / khối / dòng — mọi regex nối dây chạy trên MÃ, không trên lời giải thích (lời giải thích nhắc tên cờ đã bỏ). */
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
/** Đoạn từ `start` tới trước `end` (đầu tiên sau `start`). */
const body = (src, start, end) => {
  const from = src.indexOf(start);
  assert.ok(from >= 0, `không thấy «${start}»`);
  const to = end ? src.indexOf(end, from + start.length) : src.length;
  assert.ok(to >= 0, `không thấy «${end}» sau «${start}»`);
  return src.slice(from, to);
};

const files = {
  customerHtml: raw(MAIN, 'customer', 'edit', 'customer-edit.component.html'),
  customerTs: raw(MAIN, 'customer', 'edit', 'customer-edit.component.ts'),
  hotelHtml: raw(MAIN, 'hotel', 'edit', 'hotel-edit.component.html'),
  hotelTs: raw(MAIN, 'hotel', 'edit', 'hotel-edit.component.ts'),
  roomHtml: raw(MAIN, 'room', 'edit', 'room-edit.component.html'),
  roomTs: raw(MAIN, 'room', 'edit', 'room-edit.component.ts'),
};
const customerHtml = code(files.customerHtml);
const customerTs = code(files.customerTs);
const hotelHtml = code(files.hotelHtml);
const hotelTs = code(files.hotelTs);
const roomHtml = code(files.roomHtml);
const roomTs = code(files.roomTs);

let flowMod;
let openUtil;
const cleanups = [];
before(async () => {
  const flow = await loadTs(CORE_FLOW, { stubs: { '@core/utils/server-field-error.util': 'export function placeServerFieldError() { return false; }' } });
  flowMod = flow.mod;
  cleanups.push(flow.cleanup);
  const util = await loadTs(join(MAIN, 'room', 'edit', 'room-edit-open.util.ts'), { stubs: { rxjs: rxStub } });
  openUtil = util.mod;
  cleanups.push(util.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

// ── (1) CUSTOMER · c′ + hành vi footer của cả ba hộp (hotel · room phải GIỮ xanh) ─────────────────────────────────────────

/** Thẻ mở của `g-dialog-footer` trong mẫu ĐÃ BỎ chú thích (một thẻ, có thể nhiều dòng). */
const footerTag = (html) => {
  const tag = /<g-dialog-footer\b[^>]*>/.exec(html)?.[0];
  assert.ok(tag, 'mẫu không có <g-dialog-footer>');
  return tag;
};
/** Chế độ lỗi của footer lõi theo Input `[jumpToInvalid]`: `footer.component.ts` → `invalidMode: this.jumpToInvalid ? 'jump' : 'ignore'`. */
const invalidModeOf = (html) => (/\[jumpToInvalid\]="true"/.test(footerTag(html)) ? 'jump' : 'ignore');

/** Form giả (cùng hình dạng FormGroup: controls theo thứ tự khai báo = thứ tự DOM) đủ cho `DialogSaveFlow` của lõi. `defs`: tên → [giá trị, validator]. */
function fakeForm(defs) {
  const controls = {};
  for (const [name, [value, validator]] of Object.entries(defs)) {
    controls[name] = { value, touched: false, get invalid() { return validator(this.value) !== null; } };
  }
  return {
    controls,
    get valid() { return !this.invalid; },
    get invalid() { return Object.values(controls).some((c) => c.invalid); },
    pending: false,
    markAllAsTouched() { for (const c of Object.values(controls)) c.touched = true; },
    get: (name) => controls[name],
  };
}
const required = (v) => (v === null || v === undefined || String(v).trim() === '' ? { required: true } : null);

/** Dựng `DialogSaveFlow` THẬT của lõi quanh form giả + một «DOM» giả trả các ô `.ng-invalid` theo thứ tự ô; trả cả dấu vết (saveApi gọi mấy lần, con trỏ rơi vào ô nào). */
function flowFor(html, form) {
  const calls = { saveApi: 0, focused: [], repaint: 0 };
  const root = {
    querySelectorAll: () => Object.entries(form.controls).filter(([, c]) => c.invalid).map(([name]) => ({
      name, contains: () => false, matches: () => true, scrollIntoView() {}, focus() { calls.focused.push(name); },
    })),
  };
  const flow = new flowMod.DialogSaveFlow(
    { adapter: { mutation: () => ({ ok: true }), payload: () => null }, notify: { open() {}, warn() {} }, surfaced: { consume: () => false }, lastValue: async () => null, repaint: () => { calls.repaint++; }, hostComponent: () => undefined, root: () => root, nextFrame: async () => {}, delay: async () => {} },
    () => ({ form, data: {}, saveApi: () => { calls.saveApi++; return null; }, close: () => {}, invalidMode: invalidModeOf(html) }),
  );
  return { flow, calls };
}

/** Hộp Customer sau c′: «Họ tên» đã nạp rồi bị xoá bằng phím, ô khác còn giá trị. Thứ tự ô theo mẫu: Họ tên · Giới tính · Quốc tịch. */
const customerFormAfterClearingName = () => fakeForm({ fullName: ['', required], sex: [1, required], nationalityId: [237, required] });

test('1 (c′ — hành vi): footer THẬT của Customer ⇒ form có ô sai thì nút Lưu KHÔNG khoá; bấm Lưu ⇒ không gọi saveApi, MỌI ô đã chạm (ô đỏ), con trỏ vào «Họ tên» (ô sai đầu)', async () => {
  const form = customerFormAfterClearingName();
  const { flow, calls } = flowFor(customerHtml, form);
  assert.equal(invalidModeOf(customerHtml), 'jump', 'footer Customer phải bật [jumpToInvalid]="true"');
  assert.equal(flow.formBlocksSave, false, 'nút Lưu KHÔNG được khoá khi form sai (lõi chỉ khoá khi PENDING) — trước đây khoá ⇒ ô không đỏ, con trỏ không nhảy');
  const result = await flow.save(0);
  assert.equal(result, null, 'form sai ⇒ không ghi');
  assert.equal(calls.saveApi, 0, 'không gọi saveApi khi form sai');
  assert.ok(Object.values(form.controls).every((c) => c.touched), 'mọi ô đã chạm ⇒ ô sai hiện đỏ + câu lỗi');
  assert.deepEqual(calls.focused, ['fullName'], 'con trỏ vào ô sai ĐẦU theo thứ tự DOM (Họ tên)');
  assert.ok(calls.repaint >= 1, 'hộp được vẽ lại để ô đỏ hiện');
});

test('2 (đối chứng): footer KHÔNG có [jumpToInvalid] ⇒ nút khoá theo form lỗi — đúng cái lõi đo đỏ (bảo đảm test 1 phân biệt được hai chế độ)', async () => {
  const stripped = customerHtml.replace(/\s*\[jumpToInvalid\]="true"/, '');
  assert.equal(invalidModeOf(stripped), 'ignore');
  const { flow } = flowFor(stripped, customerFormAfterClearingName());
  assert.equal(flow.formBlocksSave, true, 'không jump ⇒ khoá khi form sai');
});

test('3: form HỢP LỆ ⇒ Lưu & đóng vẫn gọi saveApi đúng một lần (sửa không làm hộp ngừng lưu); hộp Hotel · Room (đã xanh c′) giữ hành vi cũ', async () => {
  for (const [name, html] of [['customer', customerHtml], ['hotel', hotelHtml], ['room', roomHtml]]) {
    const ok = fakeForm({ a: ['x', required], b: [1, required] });
    const { flow, calls } = flowFor(html, ok);
    assert.equal(invalidModeOf(html), 'jump', `${name}: footer bật [jumpToInvalid]="true"`);
    await flow.save(0);
    assert.equal(calls.saveApi, 1, `${name}: form hợp lệ ⇒ lưu`);
    const bad = fakeForm({ first: ['', required], second: ['', required] });
    const second = flowFor(html, bad);
    assert.equal(second.flow.formBlocksSave, false, `${name}: nút không khoá khi form sai`);
    await second.flow.save(0);
    assert.deepEqual(second.calls.focused, ['first'], `${name}: con trỏ vào ô sai đầu`);
    assert.equal(second.calls.saveApi, 0, `${name}: form sai ⇒ không ghi`);
  }
});

test('4 (nối dây Customer): footer có [jumpToInvalid]="true" và KHÔNG khoá nút theo form; vẫn giữ [readonly]="isViewOnly" (chỉ xem ẩn Lưu) + [saveApi]; chú thích đầu tệp không còn nói «khoá khi form chưa hợp lệ»', () => {
  const tag = footerTag(customerHtml);
  assert.match(tag, /\[jumpToInvalid\]="true"/);
  // 2026-12-24 (review UX S6, dev chốt): chân hộp chỉ-xem theo isFooterReadonly = khoá / nạp lỗi (KHÔNG tính lúc đang nạp, để nút không ẩn rồi nhảy); chỗ chặn ghi vẫn dùng isViewOnly.
  assert.match(tag, /\[readonly\]="isFooterReadonly"/, 'chỉ xem: chân hộp chỉ còn Đóng — giữ');
  assert.match(customerTs, /get isFooterReadonly\(\): boolean \{\s*return this\.isEditing && \(this\.lockKey !== '' \|\| this\.detailState === 'failed'\);/, 'isFooterReadonly = hồ sơ khoá hoặc nạp lỗi');
  assert.match(tag, /\[saveApi\]="saveApi"/);
  assert.doesNotMatch(tag, /\[disabled\]|\[loading\]|form\.invalid|!form\.valid/, 'KHÔNG tự khoá nút theo form (luật «Validate = CHỈ lõi»)');
  assert.doesNotMatch(files.customerHtml, /khoá khi form chưa hợp lệ/, 'chú thích cũ mô tả nút khoá theo form lỗi — đã sai');
  assert.match(files.customerHtml, /\[jumpToInvalid\]="true"/, 'chú thích mô tả cơ chế mới');
  // Không đường «lỗi tự viết» trong hộp (UL31): không tự focus khi mở, không getter lỗi đầu, không cờ attempted.
  assert.doesNotMatch(customerTs, /\.focus\(|\battempted\b|\bsubmitted\b|markAllAsTouched|get errorKey|get firstError/);
});

// ── (2) HOTEL · d (nháy khi mở) ───────────────────────────────────────────────────────────────────────────────────────

test('5 (nối dây Hotel): hộp Sửa bật patchDtoOnce; thân hộp KHÔNG bị thay bằng skeleton khi đang nạp (T4) — form luôn có mặt, chỉ lỗi nạp mới thay bằng g-error-state', () => {
  assert.match(hotelTs, /protected override readonly patchDtoOnce = true;/);
  assert.doesNotMatch(hotelHtml, /g-skeleton|@case \('loading'\)/, 'không còn khối skeleton thay form (hộp mở 0 ô rồi 27 ô)');
  assert.doesNotMatch(hotelTs, /GSkeletonComponent/, 'import skeleton đã bỏ cùng khối mẫu');
  const sw = body(hotelHtml, '@switch (loadState)', '</mat-dialog-content>');
  assert.match(sw, /@case \('error'\) \{[^}]*g-error-state/, 'lỗi nạp ⇒ g-error-state + Thử lại giữ nguyên');
  assert.match(sw, /@default \{\s*<form \[formGroup\]="form"/, 'mọi trạng thái còn lại (kể cả đang nạp) ⇒ form có mặt');
  assert.equal((sw.match(/@case \(/g) ?? []).length, 1, 'chỉ MỘT @case (error) — không thêm nhánh theo trạng thái nạp chen vào');
  assert.doesNotMatch(hotelHtml, /\[dependsOn\]/, 'hộp không có ô [dependsOn] ⇒ patchDtoOnce không làm lệch giá trị ô con (nếu thêm sau: gọi updateValueAndValidity ở afterDtoApplied)');
});

test('6 (nối dây Hotel): dải tóm tắt NGOÀI mat-dialog-content giữ chỗ từ lúc mở và ẩn theo dtoPending; các thẻ mở sẵn CHỐT ở ngOnInit (không mở thẻ sau khi nạp ⇒ không giãn thẻ trước mắt)', () => {
  assert.match(hotelHtml, /@if \(loadState !== 'error'\) \{\s*<div class="g-card g-card--band" \[class\.is-invisible\]="dtoPending">/);
  assert.doesNotMatch(hotelHtml, /@if \(loadState === 'ready'\)/, 'dải không còn xuất hiện CÙNG LÚC với thân (chiều cao hộp đổi 677 → 691px)');
  const init = body(hotelTs, '  ngOnInit() {', '  get recordId(): number {');
  assert.match(init, /if \(!this\.isCreate\) this\.openIds = this\.initialOpenIds\(\);/, 'hộp Sửa mở sẵn mọi thẻ ngay ở ngOnInit');
  assert.ok(init.indexOf('this.nextLinks = this.buildNextLinks();') < init.indexOf('this.openIds = this.initialOpenIds()'), 'thẻ «Thiết lập tiếp theo» phụ thuộc nextLinks ⇒ dựng nextLinks TRƯỚC');
  assert.ok(init.indexOf('this.refreshDerived();') < init.indexOf('this.openIds = this.initialOpenIds()'), '`deactivated` (từ dòng lưới) dựng TRƯỚC khi chọn thẻ');
  const loaded = body(hotelTs, '  private onDetailLoaded(): void {', '  reload(initial = false): void {');
  assert.doesNotMatch(loaded, /this\.openIds = this\.initialOpenIds\(\);/, 'sau khi nạp KHÔNG gán lại vô điều kiện');
  assert.match(loaded, /if \(ids\.join\('\|'\) !== this\.openIds\.join\('\|'\)\) this\.openIds = ids;/, 'chỉ gán khi tập thẻ thật sự đổi');
});

test('7 (nối dây Hotel): hộp Thêm không đổi — loadState khởi tạo `ready`, isCreate chốt ở constructor, detailApi chỉ do base gọi khi có dto; mọi lượt «Tải lại / Thử lại» của hộp Sửa còn nguyên', () => {
  assert.match(hotelTs, /loadState: 'loading' \| 'ready' \| 'error' = 'ready';/);
  assert.match(hotelTs, /this\.isCreate = !data\?\.dto;/);
  assert.match(hotelTs, /reload\(initial = false\): void \{/);
  assert.match(hotelHtml, /\(retry\)="reload\(true\)"/);
  assert.match(hotelHtml, /\[readonly\]="loadState !== 'ready'"/, 'chân hộp ẩn Lưu khi chưa nạp xong / lỗi nạp');
});

// ── (3) ROOM · d (nhãn ba ô chọn đổi chữ) ─────────────────────────────────────────────────────────────────────────────

/** Nguồn phát tay: `emit` / `finish` / `fail` — để điều khiển thứ tự về của chi tiết và các danh sách. */
function source() {
  const subject = new rx.Subject();
  return { subject, emit: (v) => subject.next(v), finish: () => subject.complete(), fail: (e) => subject.error(e) };
}
function collect(observable) {
  const out = { values: [], error: null, done: false };
  const sub = observable.subscribe({ next: (v) => out.values.push(v), error: (e) => { out.error = e; }, complete: () => { out.done = true; } });
  return { out, sub };
}

test('8 (hành vi thật): detailWithOptions — chi tiết về TRƯỚC mà còn danh sách chưa về ⇒ CHƯA phát; đủ ba danh sách ⇒ phát ĐÚNG MỘT lần phong bì chi tiết (không đổi hình dạng)', () => {
  const detail = source();
  const zones = source();
  const floors = source();
  const types = source();
  const { out } = collect(openUtil.detailWithOptions(detail.subject, { zones: zones.subject, floors: floors.subject, roomTypes: types.subject }));
  const envelope = { status: true, data: { id: 7, zoneName: 'Khu A' } };
  detail.emit(envelope); detail.finish();
  zones.emit([{ id: 1, displayName: 'KHU_A - Khu A' }]); zones.finish();
  types.emit([]); types.finish();
  assert.deepEqual(out.values, [], 'còn danh sách Tầng chưa về ⇒ hộp chưa được đổ dto (thân vẫn vô hình)');
  floors.emit([{ id: 3, displayName: 'TANG_1 - Tầng 1' }]);   // Tầng theo khu vực không bao giờ hoàn tất (BehaviorSubject) ⇒ chỉ lấy lần phát ĐẦU
  assert.equal(out.values.length, 1);
  assert.equal(out.values[0], envelope, 'phát NGUYÊN phong bì chi tiết (cùng tham chiếu) — base đổ vào form như cũ');
  assert.equal(out.done, true);
  floors.emit([{ id: 4 }]);
  assert.equal(out.values.length, 1, 'lần phát sau của danh sách không kích hoạt thêm lần đổ nào');
});

test('9 (hành vi thật): danh sách về TRƯỚC chi tiết ⇒ phát khi chi tiết về; mọi nguồn được gọi CÙNG LÚC (không nối đuôi — hộp không chờ gấp bốn)', () => {
  const started = [];
  const make = (name) => new rx.Observable(() => { started.push(name); });
  const detail = source();
  const zones = source();
  const { out } = collect(openUtil.detailWithOptions(detail.subject, { zones: zones.subject }));
  zones.emit([]); zones.finish();
  assert.deepEqual(out.values, [], 'chi tiết chưa về');
  detail.emit('E'); detail.finish();
  assert.deepEqual(out.values, ['E']);
  // song song: đăng ký MỘT lần ⇒ cả bốn nguồn đã được đăng ký ngay (trước khi nguồn nào trả)
  collect(openUtil.detailWithOptions(make('detail'), { zones: make('zones'), floors: make('floors'), roomTypes: make('types') }));
  assert.deepEqual(started.sort(), ['detail', 'floors', 'types', 'zones']);
});

test('10 (hành vi thật): danh sách LỖI / RỖNG không chặn hộp (ô chọn vẫn gõ để tìm); chi tiết LỖI ⇒ lỗi như cũ (base đổ dòng lưới + báo)', () => {
  const detail = source();
  const bad = source();
  const empty = source();
  const { out } = collect(openUtil.detailWithOptions(detail.subject, { zones: bad.subject, floors: empty.subject }));
  bad.fail(new Error('mạng'));
  empty.finish();   // hoàn tất mà không phát
  detail.emit('E'); detail.finish();
  assert.deepEqual(out.values, ['E'], 'danh sách lỗi / hoàn tất rỗng ⇒ vẫn phát');
  assert.equal(out.error, null);

  const detail2 = source();
  const list = source();
  const second = collect(openUtil.detailWithOptions(detail2.subject, { zones: list.subject }));
  list.emit([]); list.finish();
  detail2.fail(new Error('GetById lỗi'));
  assert.equal(second.out.values.length, 0);
  assert.equal(second.out.error?.message, 'GetById lỗi', 'chi tiết lỗi ⇒ lỗi chuyển nguyên');
});

test('11 (hành vi thật): zoneIdAtOpen — hộp patchDtoOnce chưa đổ dto ở ngOnInit ⇒ khu vực của DÒNG LƯỚI; form đã có thì form thắng; Thêm / không hợp lệ ⇒ null', () => {
  assert.equal(openUtil.zoneIdAtOpen(null, { zoneId: 5 }), 5, 'Sửa: form còn trống ⇒ lấy dòng lưới (danh sách Tầng nạp ngay lúc mở)');
  assert.equal(openUtil.zoneIdAtOpen(undefined, { zoneId: 5 }), 5);
  assert.equal(openUtil.zoneIdAtOpen(3, { zoneId: 5 }), 3, 'form đã có giá trị ⇒ form thắng');
  assert.equal(openUtil.zoneIdAtOpen('4', null), 4, 'chuỗi số của ô chọn');
  assert.equal(openUtil.zoneIdAtOpen(null, null), null, 'Thêm: chưa có khu vực ⇒ danh sách Tầng rỗng như cũ');
  assert.equal(openUtil.zoneIdAtOpen(null, { zoneId: 0 }), null, '0 / âm / rác ⇒ null');
  assert.equal(openUtil.zoneIdAtOpen('abc', { zoneId: -2 }), null);
});

test('12 (nối dây Room): patchDtoOnce + detailApi chờ ba danh sách; danh sách và khu vực của Tầng dựng TRƯỚC initFormWithDto (vì detailApi chạy bên trong nó); không còn đọc khu vực từ form lúc ngOnInit', () => {
  assert.match(roomTs, /protected override readonly patchDtoOnce = true;/);
  assert.match(roomTs, /override detailApi\(\): Observable<any> \{\s*return detailWithOptions\(super\.detailApi\(\), \{ zones: this\.zoneOptions\$, floors: this\.floorOptions\$, roomTypes: this\.roomTypeOptions\$ \}\);\s*\}/);
  assert.match(roomTs, /import \{ detailWithOptions, zoneIdAtOpen \} from '\.\/room-edit-open\.util';/);
  const init = body(roomTs, '  ngOnInit() {', '  override detailApi()');
  const at = (needle) => { const i = init.indexOf(needle); assert.ok(i >= 0, `ngOnInit thiếu «${needle}»`); return i; };
  const initForm = at('this.initFormWithDto(');
  assert.ok(at('this.zoneOptions$ = this.loadOptions<RoomZoneOptionDTO>(') < initForm, 'danh sách Khu vực dựng trước initFormWithDto');
  assert.ok(at('this.roomTypeOptions$ = this.loadOptions<RoomTypeOptionDTO>(') < initForm, 'danh sách Loại phòng dựng trước initFormWithDto');
  assert.ok(at("this.zoneId$.next(zoneIdAtOpen(this.form.get('zoneId')?.value, this.data?.dto))") < initForm, 'khu vực của Tầng (từ dòng lưới) đặt trước initFormWithDto');
  assert.doesNotMatch(init, /this\.zoneId\$\.next\(positiveIntOrNull\(this\.form\.get\('zoneId'\)\?\.value\)\)/, 'không còn đọc khu vực từ form lúc mở (hộp patchDtoOnce chưa đổ dto ⇒ luôn null ⇒ Tầng nạp muộn)');
  assert.match(init, /if \(this\.isCreate\) this\.initCreateMode\(\);/, 'hộp Thêm vẫn nối luồng Thứ tự điền sẵn');
  assert.match(roomTs, /private afterLoaded\(\): void \{\s*this\.zoneId\$\.next\(positiveIntOrNull\(this\.form\.get\('zoneId'\)\?\.value\)\);/, 'sau nạp: khu vực từ chi tiết (distinct ⇒ không nạp lại nếu không đổi)');
});

test('13 (nối dây Room): ba ô chọn cùng MỘT định dạng nhãn «Mã - Tên» (nameField displayName) và nhận đúng danh sách ban đầu của chúng; selectedLabel chỉ là dự phòng', () => {
  for (const [field, list, label] of [['zoneId', 'zoneOptions$', 'zoneLabel'], ['floorId', 'floorOptions$', 'floorLabel'], ['roomTypeId', 'roomTypeOptions$', 'roomTypeLabel']]) {
    const tag = new RegExp(`<ct-select-for-api\\b[^>]*\\[selectedValue\\]="form\\.get\\('${field}'\\)\\?\\.value"[^>]*>`).exec(roomHtml)?.[0];
    assert.ok(tag, `không thấy ô chọn ${field}`);
    assert.match(tag, /nameField="displayName"/, `${field}: nhãn theo displayName của danh sách («Mã - Tên»)`);
    assert.ok(tag.includes(`[filteredOptions]="${list}"`), `${field}: nhận ${list}`);
    assert.ok(tag.includes(`[selectedLabel]="${label}"`), `${field}: dự phòng ${label}`);
  }
  assert.doesNotMatch(roomHtml, /nameField="name"/, 'không ô chọn nào lệch định dạng nhãn');
});
