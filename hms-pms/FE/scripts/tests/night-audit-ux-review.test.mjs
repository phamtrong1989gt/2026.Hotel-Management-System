// =============================================================================
// night-audit-ux-review.test.mjs — NỐI DÂY phần «dev 2026-12-24 chốt review UX» của MOD-11 NightAudit (chỉ FE, không đổi nghiệp vụ; Đóng ngày vẫn chặn cứng khi còn ca mở):
//   D2  Đóng ngày xong ⇒ đóng CẢ hộp xác nhận lẫn hộp «Đóng ngày», về trang «Ngày hệ thống» (không tự chạy xem trước ngày kế).
//   S5a Ba hộp xác nhận (Đóng ngày / Mở lại ngày / Sửa ngày hệ thống): nút chính chỉ khoá khi đang nạp / bị chặn / đang gửi — KHÔNG theo form; bấm khi còn ô lỗi ⇒ lõi tô đỏ + nhảy tới ô.
//   S5b «Sửa ngày hệ thống» và «Rà soát dữ liệu»: lỗi ngày là validator của chính ô ngày (form thật), không còn khung báo lỗi riêng; «Chạy rà soát» không khoá theo lỗi này.
//   S10 Ba hộp xác nhận: × / «Huỷ» sau khi đã gõ lý do ⇒ hỏi «Bỏ thay đổi chưa lưu?» (`[canClose]` + `confirmDiscard`, UL26).
//   R5  (review độc lập 24/12) «Sửa ngày hệ thống» sửa xong ⇒ bỏ N VÀ làm trống ô «Ngày mới» (ô thật của form), không kích lượt xem trước thứ hai; dải «Rà soát» không hiện mã kiểm / mã module trần.
//   S1 / S2 / S9 / S11: không «ms», không mã kỹ thuật trên màn (mã vướng chỉ ở chú giải «Cần hỗ trợ kỹ thuật»), số đếm viết kiểu Việt, ô Ghi chú của nhật ký cắt «…», chính tả «Huỷ» / «Xoá».
//   Phần lớn ca chạy THÂN THẬT của phương thức component (lấy từ mã, `this` giả, hàm thuần thật) — đổi luồng / bỏ dòng ⇒ đỏ, không chỉ grep chuỗi (lessons #3).
//   Giới hạn nói thẳng: KHÔNG dựng Angular / gọi BE; hình trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO ngoài cây git: đặt `NIGHT_AUDIT_DIR` (thư mục module) trỏ tới bản sao.
//   Chạy: `node --test scripts/tests/night-audit-ux-review.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import ts from 'typescript';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.NIGHT_AUDIT_DIR || join(APP, 'features', 'main', 'night-audit');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');

const board = read('close', 'night-audit-close.component.ts');
const closeConfirm = read('close', 'night-audit-close-confirm.component.ts');
const closeConfirmHtml = read('close', 'night-audit-close-confirm.component.html');
const reopenConfirm = read('reopen', 'night-audit-reopen-confirm.component.ts');
const reopenConfirmHtml = read('reopen', 'night-audit-reopen-confirm.component.html');
const setPage = read('set-date', 'night-audit-set-date.component.ts');
const setConfirm = read('set-date', 'night-audit-set-date-confirm.component.ts');
const setConfirmHtml = read('set-date', 'night-audit-set-date-confirm.component.html');
const scanPage = read('scan', 'night-audit-scan.component.ts');
const scanHtml = read('scan', 'night-audit-scan.component.html');
const vi = JSON.parse(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8'))['night-audit'];
const en = JSON.parse(readFileSync(join(DIR, 'i18n', 'en.json'), 'utf8'))['night-audit'];

const { mod: util, cleanup: c1 } = await loadTs(join(DIR, 'night-audit.util.ts'));
const { mod: sc, cleanup: c2 } = await loadTs(join(DIR, 'scan', 'night-audit-scan.util.ts'));
const { mod: sd, cleanup: c3 } = await loadTs(join(DIR, 'set-date', 'night-audit-set-date.util.ts'));
after(() => { c1(); c2(); c3(); });

// Hàm thuần thật làm biến toàn cục cho thân phương thức; `confirmDiscard` / `firstValueFrom` giả để đếm số lần HỎI.
const asked = { n: 0, answer: true };
Object.assign(globalThis, util, sd, sc, {
  NightAuditCloseConfirmComponent: class {},
  confirmDiscard: () => { asked.n++; return { value: asked.answer }; },
  firstValueFrom: (o) => Promise.resolve(o.value),
  afterCloseConfirm: util.afterCloseConfirm,
});

/** Lấy THÂN THẬT của một phương thức trong mã component, dựng thành hàm chạy với `this` giả. */
function method(text, signature, isAsync = false, params = []) {
  const found = new RegExp(`${signature} \\{\\r?\\n([\\s\\S]*?)\\r?\\n  \\}`).exec(text);
  assert.ok(found, `không thấy phương thức /${signature}/`);
  return build(found[1], isAsync, params);
}
/** Như `method` nhưng cho thuộc tính mũi tên: `readonly name = async (): Promise<boolean> => { … };`. */
function arrow(text, name, isAsync = false, params = []) {
  const found = new RegExp(`readonly ${name} = (?:async )?\\([^)]*\\)(?:: [^=]+)? => \\{\\r?\\n([\\s\\S]*?)\\r?\\n  \\};`).exec(text);
  assert.ok(found, `không thấy thuộc tính mũi tên ${name}`);
  return build(found[1], isAsync, params);
}
function build(body, isAsync, params) {
  const js = ts.transpileModule(`${isAsync ? 'async ' : ''}function run(${params.join(', ')}) {\n${body.replace(/super\.\w+\(\);/g, 'this.__super();')}\n}`, { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  return new Function(`${js}\nreturn run;`)();
}

// ── D2 ──────────────────────────────────────────────────────────────────────

test('D2: hàm thuần afterCloseConfirm — đã đóng ngày ⇒ rời hộp «Đóng ngày»; chưa đóng ⇒ xem trước lại', () => {
  assert.equal(util.afterCloseConfirm(true), 'leave');
  assert.equal(util.afterCloseConfirm(false), 'preview');
});

test('D2: hộp «Đóng ngày» mở hộp xác nhận với onDone(closed): đã đóng ⇒ đóng cả hộp (về trang «Ngày hệ thống»), KHÔNG chạy xem trước ngày kế; chưa đóng ⇒ xem trước lại', () => {
  const opened = [];
  const make = () => {
    const calls = [];
    return { calls, preview: { businessDate: '2026-12-26' }, leaveClosed(day) { calls.push(`leave:${day}`); }, lockReason: null, roleKey: { CloseDay: 'h' }, hasRole: () => true, modulePrefix: 'night-audit', moduleName: 'NightAudit', runPreview() { calls.push('preview'); }, close() { calls.push('close'); }, dialog: { open: (_c, cfg) => opened.push(cfg) } };
  };
  const open = method(board, 'openConfirm\\(\\): void');
  const done = make();
  open.call(done);
  opened.at(-1).data.onDone(true);
  assert.deepEqual(done.calls, ['leave:2026-12-26'], 'Đóng ngày xong ⇒ chỉ đóng hộp (mang ngày vừa đóng — A-238), không tự xem trước ngày kế');
  const notDone = make();
  open.call(notDone);
  opened.at(-1).data.onDone(false);
  assert.deepEqual(notDone.calls, ['preview'], 'chưa đóng (ERR-DAY / bị chặn) ⇒ xem trước lại như cũ');
});

test('D2: hộp xác nhận báo onDone(true) CHỈ khi thành công (OK / ERR-DUP cùng nội dung), onDone(false) khi lỗi / cảnh báo / «Đóng» của hộp bị chặn; rồi đóng hộp', () => {
  const finish = method(closeConfirm, "private finish\\(tone: 'success' \\| 'warn' \\| 'error', title: string\\): void", false, ['tone', 'title']);
  for (const [tone, expected] of [['success', true], ['warn', false], ['error', false]]) {
    const calls = [];
    finish.call({ gSnack: { success() {}, warn() {}, error() {} }, data: { onDone: (closed) => calls.push(`done:${closed}`) }, dialogRef: { close: (v) => calls.push(`close:${v}`) } }, tone, 't');
    assert.deepEqual(calls, [`done:${expected}`, 'close:true'], tone);
  }
  const refresh = method(closeConfirm, 'closeAndRefresh\\(\\): void');
  const calls = [];
  refresh.call({ data: { onDone: (closed) => calls.push(`done:${closed}`) }, dialogRef: { close: (v) => calls.push(`close:${v}`) } });
  assert.deepEqual(calls, ['done:false', 'close:false'], '«Đóng» của hộp bị chặn ⇒ màn xem trước lại, không rời hộp «Đóng ngày»');
  assert.match(closeConfirm, /onDone\?: \(closed: boolean\) => void;/);
  assert.match(board, /onDone: \(closed: boolean\) => \(afterCloseConfirm\(closed\) === 'leave' \? this\.leaveClosed\(day\) : this\.runPreview\(\)\)/);
  assert.match(board, /const day = this\.preview\?\.businessDate;/, 'ngày vừa đóng = ngày đang xem trước (A-238)');
});

// ── S5a ─────────────────────────────────────────────────────────────────────

test('S5a: ba hộp xác nhận — nút chính khoá chỉ khi đang nạp / đang chạy lại kiểm / bị chặn / đang gửi, KHÔNG theo form.valid; mở khoá còn lại cho lõi tô đỏ + nhảy tới ô', () => {
  assert.match(closeConfirm, /get canConfirm\(\): boolean \{\s*return this\.state === 'ready' && !!this\.preview && !this\.blocked && !this\.checking && !this\.saving;\s*\}/);
  assert.match(reopenConfirm, /get canConfirm\(\): boolean \{\s*return !this\.saving;\s*\}/);
  assert.match(setConfirm, /get canConfirm\(\): boolean \{\s*return !this\.saving;\s*\}/);
  for (const text of [closeConfirm, reopenConfirm, setConfirm]) {
    assert.doesNotMatch(method(text, 'get canConfirm\\(\\): boolean').toString(), /form/, 'canConfirm không đọc form');
    assert.match(method(text, 'private async revealErrors\\(\\): Promise<void>', true).toString(), /markAllAsTouched[\s\S]*detectChanges[\s\S]*focusFirstInvalid/, 'tô đỏ mọi ô rồi nhảy tới ô lỗi đầu bằng lõi');
    assert.match(text, /import \{ focusFirstInvalid \} from '@ui\/dialogs\/dialog-save-flow\/focus-first-invalid';/);
  }
  for (const html of [closeConfirmHtml, reopenConfirmHtml, setConfirmHtml]) assert.match(html, /\[disabled\]="!canConfirm"/);
});

test('S5a: revealErrors chạy markAllAsTouched → detectChanges → focusFirstInvalid(host) đúng thứ tự', async () => {
  const calls = [];
  globalThis.focusFirstInvalid = async (root) => { calls.push(`focus:${root}`); };
  for (const text of [closeConfirm, reopenConfirm, setConfirm]) {
    calls.length = 0;
    await method(text, 'private async revealErrors\\(\\): Promise<void>', true).call({ form: { markAllAsTouched: () => calls.push('touched') }, cdr: { detectChanges: () => calls.push('detect') }, host: { nativeElement: 'HOST' } });
    assert.deepEqual(calls, ['touched', 'detect', 'focus:HOST']);
  }
});

// ── S10 ─────────────────────────────────────────────────────────────────────

test('S10: ba hộp xác nhận — × / «Huỷ» sau khi đã gõ ⇒ hỏi «Bỏ thay đổi chưa lưu?»; chưa gõ ⇒ đóng thẳng; đang gửi ⇒ giữ hộp', async () => {
  for (const [name, text] of [['close', closeConfirm], ['reopen', reopenConfirm], ['set-date', setConfirm]]) {
    const confirmClose = arrow(text, 'confirmClose', true);
    const self = (over) => ({ saving: false, form: { dirty: true }, blocked: false, state: 'ready', dialog: {}, translate: {}, ...over });
    asked.n = 0; asked.answer = true;
    assert.equal(await confirmClose.call(self({ form: { dirty: false } })), true, `${name}: chưa gõ ⇒ đóng thẳng`);
    assert.equal(asked.n, 0, `${name}: chưa gõ ⇒ không hỏi`);
    assert.equal(await confirmClose.call(self({})), true, `${name}: đã gõ + «Bỏ thay đổi» ⇒ đóng`);
    assert.equal(asked.n, 1, `${name}: đã gõ ⇒ hỏi MỘT lần`);
    asked.answer = false;
    assert.equal(await confirmClose.call(self({})), false, `${name}: đã gõ + «Ở lại» ⇒ giữ hộp`);
    asked.n = 0;
    assert.equal(await confirmClose.call(self({ saving: true })), false, `${name}: đang gửi ⇒ giữ hộp`);
    assert.equal(asked.n, 0, `${name}: đang gửi ⇒ không mở hộp hỏi`);
  }
  // hộp Đóng ngày bị chặn: chữ đã gõ không gửi được nữa ⇒ đóng thẳng dù form dirty; lỗi tải: «Thử lại» còn giữ chữ ⇒ vẫn hỏi (dev 2026-12-28)
  const confirmClose = arrow(closeConfirm, 'confirmClose', true);
  asked.n = 0; asked.answer = false;
  assert.equal(await confirmClose.call({ saving: false, form: { dirty: true }, blocked: true, state: 'ready', dialog: {}, translate: {} }), true);
  assert.equal(await confirmClose.call({ saving: false, form: { dirty: true }, blocked: false, state: 'error', dialog: {}, translate: {} }), false);
  assert.equal(asked.n, 1);
  assert.equal(await confirmClose.call({ saving: false, form: { dirty: false }, blocked: false, state: 'error', dialog: {}, translate: {} }), true);
});

test('S10: «Huỷ» hỏi rồi mới đóng; đầu hộp có [canClose] (UL26) và vẫn [close]="cancel"', async () => {
  for (const text of [closeConfirm, reopenConfirm, setConfirm]) {
    const request = method(text, 'async requestCancel\\(\\): Promise<void>', true);
    for (const [allow, closed] of [[true, 1], [false, 0]]) {
      let n = 0;
      await request.call({ confirmClose: async () => allow, cancel: () => { n++; } });
      assert.equal(n, closed);
    }
    assert.match(text, /confirmDiscard\(this\.dialog, this\.translate\)/);
    assert.match(text, /import \{ confirmDiscard \} from '@ui\/dialogs\/unsaved-changes\/unsaved-changes\.guard';/);
  }
  for (const html of [closeConfirmHtml, reopenConfirmHtml, setConfirmHtml]) {
    assert.match(html, /<g-dialog-header [^>]*\[canClose\]="confirmClose" \[close\]="cancel"/);
    assert.match(html, /\[disabled\]="saving" \(click\)="requestCancel\(\)"/);
    assert.doesNotMatch(html, /\(click\)="cancel\(\)"/, 'nút «Huỷ» không gọi cancel trực tiếp (bỏ qua hỏi)');
  }
});

// ── S5b ─────────────────────────────────────────────────────────────────────

test('S5b: khoảng ngày của «Rà soát dữ liệu» chia theo từng ô — thiếu ngày ở ô thiếu · Đến > hệ thống ở ô Đến · Từ > Đến / quá trần ở CẢ HAI ô', () => {
  const D = '2026-11-21T00:00:00';
  const e = (from, to) => sc.scanRangeFieldErrors(from, to, D, 31);
  assert.deepEqual(e('2026-11-14', '2026-11-21'), { from: null, to: null });
  assert.deepEqual(e(null, '2026-11-21'), { from: { key: 'night-audit.scan.errDate' }, to: null });
  assert.deepEqual(e('2026-11-14', null), { from: null, to: { key: 'night-audit.scan.errDate' } });
  assert.equal(e(null, null).from.key, 'night-audit.scan.errDate');
  assert.equal(e(null, null).to.key, 'night-audit.scan.errDate');
  const swapped = e('2026-11-22', '2026-11-21');
  assert.equal(swapped.from.key, 'night-audit.scan.errFromAfterTo');
  assert.equal(swapped.to.key, 'night-audit.scan.errFromAfterTo');
  const future = e('2026-11-20', '2026-11-22');
  assert.equal(future.from, null);
  assert.deepEqual(future.to, { key: 'night-audit.scan.errToAfterSystem', params: { date: '21/11/2026' } });
  const tooLong = e('2026-10-21', '2026-11-21');
  assert.deepEqual([tooLong.from?.key, tooLong.to?.key], ['night-audit.scan.errTooLong', 'night-audit.scan.errTooLong']);
});

test('S5b: «Rà soát dữ liệu» — hai ô ngày là ô thật của form (validator của ô), không khung báo lỗi riêng, «Chạy rà soát» không khoá theo lỗi ngày và nhảy tới ô lỗi', () => {
  assert.match(scanHtml, /<ct-date [^>]*\[options\]="dateOptions\['from'\]"/);
  assert.match(scanHtml, /<ct-date [^>]*\[options\]="dateOptions\['to'\]"/);
  assert.doesNotMatch(scanHtml, /rangeError|<ct-date[^>]*ngModel/, 'không khung báo lỗi riêng, ô ngày không còn ngModel');
  assert.doesNotMatch(scanHtml, /g-note--error/);
  assert.match(scanPage, /from: new FormControl<Date \| null>\(null, \[\(c\) => this\.rangeRule\(c, 'from'\)\]\)/);
  assert.match(scanPage, /to: new FormControl<Date \| null>\(null, \[\(c\) => this\.rangeRule\(c, 'to'\)\]\)/);
  const locked = method(scanPage, 'get runLocked\\(\\): boolean');
  assert.equal(locked.call({ running: false, info: { hasBusinessDate: true } }), false, 'khoảng sai không khoá');
  assert.equal(locked.call({ running: true, info: { hasBusinessDate: true } }), true);
  assert.equal(locked.call({ running: false, info: { hasBusinessDate: false } }), true);
  // validator của ô: kiểm theo cả hai ô, chia theo ô
  const rule = method(scanPage, "private rangeRule\\(control: AbstractControl, name: 'from' \\| 'to'\\): ValidationErrors \\| null", false, ['control', 'name']);
  const info = { businessDate: '2026-11-21T00:00:00', maxDays: 31 };
  const group = (from, to) => ({ get: (k) => ({ value: k === 'from' ? from : to }) });
  assert.equal(rule.call({ info: null }, { parent: group(null, null) }, 'from'), null, 'chưa đọc đầu màn ⇒ không kiểm');
  assert.equal(rule.call({ info }, { parent: null }, 'from'), null, 'ô chưa vào form ⇒ không kiểm');
  const swappedFrom = rule.call({ info }, { parent: group(new Date(2026, 10, 22), new Date(2026, 10, 21)) }, 'from');
  assert.deepEqual(swappedFrom, { scanRange: { messageKey: 'night-audit.scan.errFromAfterTo', params: undefined } });
  assert.equal(rule.call({ info }, { parent: group(new Date(2026, 10, 14), new Date(2026, 10, 22)) }, 'from'), null, 'Đến > hệ thống chỉ là lỗi của ô Đến');
  assert.equal(rule.call({ info }, { parent: group(new Date(2026, 10, 14), new Date(2026, 10, 22)) }, 'to').scanRange.messageKey, 'night-audit.scan.errToAfterSystem');
});

// ── R5 (review độc lập 24/12) ───────────────────────────────────────────────

test('R5: «Sửa ngày hệ thống» — sửa xong ⇒ bỏ N VÀ làm trống ô «Ngày mới» (ô, chạm, lỗi), không kích lượt xem trước thứ hai; kết cục khác ⇒ giữ ô, xem trước lại', async () => {
  await import('@angular/compiler');   // @angular/forms (bản biên dịch một phần) cần trình biên dịch JIT khi nạp trong node
  const { FormControl, FormGroup } = await import('@angular/forms');
  const afterConfirm = method(setPage, 'private afterConfirm\\(done: boolean\\): void', false, ['done']);
  const mk = () => {
    // ô THẬT của form như màn thật; validator giả lập lỗi của máy chủ gắn với ngày đang có trong ô
    const pickForm = new FormGroup({ newDate: new FormControl(new Date(2026, 10, 22), [(c) => (c.value ? { server: 'Ngày mới chưa thoả điều kiện' } : null)]) });
    const s = { picked: '2026-11-22', pickForm, runs: 0, valueEvents: 0, runPreview() { this.runs++; } };
    pickForm.controls.newDate.markAsTouched();
    pickForm.controls.newDate.valueChanges.subscribe(() => { s.valueEvents++; });
    return s;
  };
  const done = mk();
  afterConfirm.call(done, true);
  assert.equal(done.picked, null, 'trang báo «chưa chọn N»');
  assert.equal(done.pickForm.controls.newDate.value, null, 'ô «Ngày mới» cũng trống (không còn giữ ngày cũ)');
  assert.equal(done.pickForm.controls.newDate.touched, false, 'ô về nguyên trạng: chưa chạm');
  assert.equal(done.pickForm.controls.newDate.errors, null, 'lỗi của ngày cũ không còn nằm ở ô');
  assert.equal(done.valueEvents, 0, 'reset không phát valueChanges ⇒ không kích onNewDate / lượt xem trước thứ hai');
  assert.equal(done.runs, 1, 'đọc lại đúng MỘT lượt');
  const other = mk();
  afterConfirm.call(other, false);
  assert.equal(other.picked, '2026-11-22', 'kết cục khác: N giữ nguyên');
  assert.ok(other.pickForm.controls.newDate.value instanceof Date, 'kết cục khác: ô giữ ngày đang chọn');
  assert.equal(other.runs, 1);
  // hộp xác nhận thật gọi đúng hàm này khi đóng
  assert.match(setPage, /onDone: \(done: boolean\) => this\.afterConfirm\(done\)/);
});

test('R5: dải tóm tắt «Rà soát dữ liệu» — module / kiểm hiện TÊN đọc được qua naName (không «MOD-08» / «NA-15» trần), nhãn «Kiểm tra»; khi không lọc hiện «Tất cả»', () => {
  const band = /'night-audit\.scan\.bandRange' \| translate: \{[^}]*\}/.exec(scanHtml)?.[0] ?? '';
  assert.ok(band, 'không thấy dải bandRange');
  assert.match(band, /module: result\.module \? \(result\.module \| naName: 'module'\) : \('night-audit\.filter\.all' \| translate\)/);
  assert.match(band, /check: result\.checkCode \? \(result\.checkCode \| naName\) : \('night-audit\.filter\.all' \| translate\)/);
  assert.doesNotMatch(band, /result\.(module|checkCode) \|\|/, 'không đẩy mã trần vào câu');
  assert.doesNotMatch(vi.scan.bandRange, /Mã kiểm/, 'nhãn không ghi «Mã kiểm» (ô lọc gọi là «Kiểm tra»)');
  assert.match(vi.scan.bandRange, /Kiểm tra: \{\{check\}\}/);
  assert.doesNotMatch(vi.scan.totals, /mã kiểm/i, 'tiêu đề «Tổng vướng» gọi là «kiểm tra» như ô lọc (nội dung là TÊN kiểm, không phải mã)');
  assert.match(en.scan.bandRange, /Check: \{\{check\}\}/);
  // tên thật của mã: dùng đúng hàm thuần của pipe
  const t = (key) => ({ 'night-audit.checkName.NA-15': 'Tiền phòng ghi trùng', 'night-audit.module.MOD-08': 'Folio' })[key] ?? key;
  assert.equal(util.codeName(t, 'checkName', 'NA-15'), 'Tiền phòng ghi trùng');
  assert.equal(util.codeName(t, 'module', 'MOD-08'), 'Folio');
});

// ── S1 / S2 / S9 / S11 ──────────────────────────────────────────────────────

test('S1: không «ms» / «Thời gian (ms)» trên màn — khoá, cột, tham số', () => {
  const flat = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? flat(v, `${p}${k}.`) : [[`${p}${k}`, v]]));
  for (const [lang, bundle] of [['vi', vi], ['en', en]]) {
    for (const [key, value] of flat(bundle)) {
      assert.doesNotMatch(key, /durationMs/i, `${lang}: khoá ${key}`);
      assert.doesNotMatch(String(value), /\{\{\s*ms\s*\}\}|\bms\b|UTC/, `${lang}: ${key} còn «ms» / «UTC»`);
    }
  }
  for (const rel of [['scan', 'night-audit-scan.component.ts'], ['scan', 'night-audit-scan.component.html'], ['parts', 'night-audit-check-table.component.ts'], ['parts', 'night-audit-close-summary.component.html'],
    ['reopen', 'night-audit-reopen.component.html'], ['set-date', 'night-audit-set-date.component.html'], ['log', 'night-audit-log.component.ts'], ['log', 'night-audit-log-detail.component.ts']]) {
    assert.doesNotMatch(read(...rel), /durationMs|checkDurationMs/, rel.join('/'));
  }
});

test('S1: tên kiểm NA-36 có ở vi + en; mã vướng / mã kiểm chỉ nằm ở chú giải «Cần hỗ trợ kỹ thuật», không ở title khác', () => {
  assert.ok(vi.checkName['NA-36'] && en.checkName['NA-36'], 'NA-36 có tên ở cả hai ngôn ngữ');
  for (const rel of [['parts', 'night-audit-check-table.component.html'], ['parts', 'night-audit-issue-list.component.html'], ['parts', 'night-audit-issue-table.component.html'], ['scan', 'night-audit-scan.component.html'],
    ['log', 'night-audit-log-detail.component.html'], ['close', 'night-audit-close-confirm.component.html']]) {
    const text = read(...rel);
    const titles = [...text.matchAll(/\[(?:matTooltip|title)\]="([^"]*(?:issueCode|checkCode|\.key)[^"]*)"/g)].map((m) => m[1]);
    for (const t of titles) assert.match(t, /needsSupport/, `${rel.join('/')}: chú giải mã chỉ ở biểu tượng «Cần hỗ trợ kỹ thuật» — ${t}`);
  }
  assert.equal(vi.clockDate, 'Ngày thật hôm nay');
  assert.equal(vi.issue.groupKey, 'Đối tượng');
  assert.equal(vi.scan.checkCode, 'Kiểm tra');
});

test('S2: số đếm trong câu báo viết kiểu Việt qua bộ định dạng có sẵn (pipe naCount), không để số trần', () => {
  const pipe = read('night-audit-count.pipe.ts');
  assert.match(pipe, /formatNumberCell\(value \?\? 0, 'vi', \{ decimals: 0 \}\) \?\? '0'/);
  assert.match(pipe, /name: 'naCount'/);
  for (const [rel, re] of [
    [['parts', 'night-audit-close-summary.component.html'], /closeDay\.bandTotal' \| translate: \{ n: \(p\?\.totalIssueCount \| naCount\) \}/],
    [['reopen', 'night-audit-reopen.component.html'], /closeDay\.bandTotal' \| translate: \{ n: \(preview\.totalIssueCount \| naCount\) \}/],
    [['set-date', 'night-audit-set-date.component.html'], /closeDay\.bandTotal' \| translate: \{ n: \(preview\.totalIssueCount \| naCount\) \}/],
    [['scan', 'night-audit-scan.component.html'], /scan\.bandDone' \| translate: \{ done: \(result\.doneDayCount \| naCount\), n: \(result\.dayCount \| naCount\) \}/],
    [['parts', 'night-audit-issue-list.component.html'], /\| translate: \{ n: \(row\.count \| naCount\) \}/],
  ]) assert.match(read(...rel), re, rel.join('/'));
  assert.equal(vi.closeDay.bandTotal, 'Tổng {{n}} vướng');
  assert.equal(en.closeDay.bandTotal, '{{n}} issue(s) in total');
});

test('S9: cột Ghi chú của «Nhật ký đóng ngày» cắt «…» (g-cell tự gắn chú giải khi rê chuột), không bọc dòng làm hàng cao lên', () => {
  const log = read('log', 'night-audit-log.component.ts');
  assert.match(log, /col\('note', \{ width: '160px', sortable: false, cell: cellText\(\) \}\)/);
  assert.doesNotMatch(log, /wrap: true/);
});

test('S11: chính tả «Huỷ» / «Xoá» trong chữ hiển thị (vi) — không «Hủy» / «Xóa»', () => {
  const flat = (o) => Object.values(o).flatMap((v) => (v && typeof v === 'object' ? flat(v) : [String(v)]));
  for (const value of flat(vi)) assert.doesNotMatch(value, /Hủy|hủy|Xóa|xóa/, value);
  assert.equal(vi.confirm.cancel, 'Quay lại', 'nút thoát hộp Đóng ngày không gọi là «Huỷ» (dev 2026-12-31)');
  assert.equal(vi.filter.clear, 'Xoá lọc');
  assert.equal(vi.log.clearFilter, 'Xoá bộ lọc');
  for (const text of [closeConfirmHtml, reopenConfirmHtml, setConfirmHtml]) assert.doesNotMatch(raw === undefined ? '' : text, /Hủy/);
});
