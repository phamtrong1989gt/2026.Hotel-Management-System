// =============================================================================
// night-audit-dot2-wiring.test.mjs — NỐI DÂY của MOD-11 ĐỢT 2 (A-114; F-11-02 / 03 / 04): route ↔ trang ↔ hộp ↔ service ↔ hàm thuần ↔ ý định lệnh ↔ i18n.
//   Phần lớn ca chạy THÂN THẬT của phương thức component (lấy từ mã, `this` giả, hàm thuần thật) — đổi luồng / bỏ dòng ⇒ đỏ, không chỉ grep chuỗi (lessons #3).
//   Giới hạn nói thẳng: KHÔNG dựng Angular / gọi BE; hình trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO ngoài cây git: đặt `NIGHT_AUDIT_DIR` (thư mục module) và `NIGHT_AUDIT_ROUTES` (main.routes.ts) trỏ tới bản sao.
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/night-audit-dot2-wiring.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import ts from 'typescript';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.NIGHT_AUDIT_DIR || join(APP, 'features', 'main', 'night-audit');
const ROUTES_FILE = process.env.NIGHT_AUDIT_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));

const service = read('night-audit.service.ts');
const hub = read('night-audit.component.ts');
const closePage = read('close', 'night-audit-close.component.ts');
const closeHtml = read('close', 'night-audit-close.component.html');
const confirm = read('close', 'night-audit-close-confirm.component.ts');
const confirmHtml = read('close', 'night-audit-close-confirm.component.html');
const reopenPage = read('reopen', 'night-audit-reopen.component.ts');
const reopenHtml = read('reopen', 'night-audit-reopen.component.html');
const reopenConfirm = read('reopen', 'night-audit-reopen-confirm.component.ts');
const reopenConfirmHtml = read('reopen', 'night-audit-reopen-confirm.component.html');
const logPage = read('log', 'night-audit-log.component.ts');
const logHtml = read('log', 'night-audit-log.component.html');
const logDetail = read('log', 'night-audit-log-detail.component.ts');
const issueTable = read('parts', 'night-audit-issue-table.component.ts');
const issueTableHtml = read('parts', 'night-audit-issue-table.component.html');
const issueList = read('parts', 'night-audit-issue-list.component.ts');
const issueListHtml = read('parts', 'night-audit-issue-list.component.html');
const closeParts = ['summary', 'work'].flatMap((n) => [read('parts', `night-audit-close-${n}.component.ts`), read('parts', `night-audit-close-${n}.component.html`)]);
const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
const vi = JSON.parse(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8'))['night-audit'];
const en = JSON.parse(readFileSync(join(DIR, 'i18n', 'en.json'), 'utf8'))['night-audit'];

const { mod: util, cleanup: c1 } = await loadTs(join(DIR, 'night-audit.util.ts'));
const { mod: intentMod, cleanup: c2 } = await loadTs(join(DIR, 'night-audit.intent.ts'), {
  stubs: {
    '@core/storage/ns-storage': 'export const appSessionStorage = { getItem: () => null, setItem: () => {}, removeItem: () => {} };',
    rxjs: 'export function firstValueFrom(o: any): Promise<any> { return o && o.fail ? Promise.reject(new Error("net")) : Promise.resolve(o.value); }',
  },
});
after(() => { c1(); c2(); });

/** Hàm thuần thật của module đặt làm biến toàn cục cho thân phương thức (thân dùng tên tự do như `previewExpired`, `pageBtn`). */
Object.assign(globalThis, util, {
  sendWithIntent: intentMod.sendWithIntent,
  dupIsSame: intentMod.dupIsSame,
  pageBtn: (icon, label, click, opts = {}) => ({ icon, label, click, ...opts }),
  reasonValidator: () => null,
  Validators: { required: 'REQUIRED' },
  NightAuditCloseConfirmComponent: class {},
  NightAuditReopenConfirmComponent: class {},
  NightAuditLogDetailComponent: class {},
});

/**
 * Hàm làm gì: lấy THÂN THẬT của một phương thức (kể cả `async`) trong mã component rồi dựng thành hàm chạy được với `this` giả (`super.x()` → `this.__super()`).
 * Tham số: `text` mã đã bỏ chú thích; `signature` regex dòng khai. Trả về: hàm. Ném: khi không thấy phương thức (test đỏ).
 */
function method(text, signature, isAsync = false, params = []) {
  const found = new RegExp(`${signature} \\{\\r?\\n([\\s\\S]*?)\\r?\\n  \\}`).exec(text);
  assert.ok(found, `không thấy phương thức /${signature}/`);
  const body = found[1].replace(/super\.\w+\(\);/g, 'this.__super();');
  const js = ts.transpileModule(`${isAsync ? 'async ' : ''}function run(${params.join(', ')}) {\n${body}\n}`, { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  return new Function(`${js}\nreturn run;`)();
}

/** Observable giả đồng bộ: `subscribe({ next })` gọi ngay với `res`. */
const now = (res) => ({ subscribe: (o) => { o.next(res); return { unsubscribe() {} }; } });
/** Bộ bóc phong bì giả cùng hợp đồng `ResponseAdapter` (mutation / payload). */
const adapter = { mutation: (r) => ({ ok: r.status === true, message: r.message }), payload: (r) => r.data };
const preview = (over = {}) => ({ previewRunId: 'run-1', hasBusinessDate: true, businessDate: '2026-11-14T00:00:00', nextDate: '2026-11-15T00:00:00', blockCount: 0, canClose: true, reasonCheckCodes: [], issues: [], issueTotal: 0, checks: [], ...over });

test('route: chỉ trang gốc có route; Đóng ngày · Mở lại ngày · Nhật ký là HỘP, không route', () => {
  assert.match(routes, /path: 'night-audit',\s*loadComponent: \(\) => import\('\.\/night-audit\/night-audit\.component'\)/);
  assert.doesNotMatch(routes, /path: 'night-audit\/(close|reopen|log|set-date|scan)'/);
  for (const [page, name] of [[closePage, 'NightAuditCloseComponent'], [reopenPage, 'NightAuditReopenComponent'], [logPage, 'NightAuditLogComponent']]) {
    assert.match(page, new RegExp(`private readonly dialogRef: MatDialogRef<${name}>`));
    assert.match(page, /close\(\): void \{ this\.dialogRef\.close\(\); \}/);
  }
  for (const html of [closeHtml, reopenHtml, logHtml]) {
    assert.match(html, /<g-dialog-header [^>]*\[close\]="close\.bind\(this\)"/);
    assert.doesNotMatch(html, /<g-header /);
  }
  for (const html of [reopenHtml, logHtml]) assert.match(html, /<mat-dialog-actions[\s\S]*\(click\)="close\(\)"/);
  // Đóng ngày: KHÔNG chân hộp — nút «Đóng» cạnh «Đóng ngày» dễ lẫn, đóng hộp bằng × / Esc.
  assert.doesNotMatch(closeHtml, /<mat-dialog-actions/);
});

test('service: 10 endpoint đúng đường dẫn + đúng pipe (đọc 8 · ghi 2); CountByAction đổi sang dòng đếm chip của lõi', () => {
  const reads = [...service.matchAll(/applyDefaultPipe\(this\.http\.get<[^>]+>>\((?:this\.url \+ '\/(\w+)'|`\$\{this\.url\}\/(\w+)\/)/g)].map((m) => m[1] ?? m[2]);
  // Đợt 3 (A-135) thêm PreviewSetDate / SetDateIssues / ScanInfo / ScanResult / ScanIssues — phần riêng ở night-audit-dot3-wiring.test.mjs.
  assert.deepEqual(reads.sort(), ['CloseIssues', 'CountByAction', 'CurrentDate', 'GetById', 'PreviewClose', 'PreviewReopen', 'ReopenIssues', 'SearchPaged', 'PreviewSetDate', 'SetDateIssues', 'ScanInfo', 'ScanResult', 'ScanIssues'].sort());
  const writes = [...service.matchAll(/applyMutationPipe\(this\.http\.post<[^>]+>>\(this\.url \+ '\/(\w+)', command\)\)/g)].map((m) => m[1]);
  assert.deepEqual(writes, ['CloseDay', 'ReopenDay', 'SetDate', 'Scan']);   // đợt 3: ScanDay gửi { scanRunId, date } — canh ở night-audit-dot3-wiring
  assert.match(service, /map\(\(res\) => \(\{ \.\.\.res, data: actionCountRows\(res\?\.data\) \}\)/);
});

test('trang gốc: «Đóng ngày» và chức năng phụ mở HỘP đúng cỡ, không điều hướng; đóng hộp thì trang đọc lại ngày', () => {
  assert.match(hub, /close: \{ component: NightAuditCloseComponent, size: 'dialog-2xl', locked: false \}/);
  assert.match(hub, /\{ screen: 'log', role: 'Index'/);
  assert.match(hub, /\{ screen: 'reopen', role: 'ReopenDay'/);
  assert.match(hub, /get canCloseDay\(\): boolean \{ return this\.hasRole\(this\.roleKey\.CloseDay\)/);
  assert.match(hub, /reopen: \{ component: NightAuditReopenComponent, size: 'dialog-xl', locked: false \}/);
  assert.match(hub, /log: \{ component: NightAuditLogComponent, size: 'dialog-2xl', locked: false \}/);
  // Đang nhập (Sửa ngày) / đang chạy (Rà soát): lỡ Esc hay bấm nền không được đóng.
  assert.match(hub, /'set-date': \{ component: NightAuditSetDateComponent, size: 'dialog-xl', locked: true \}/);
  assert.match(hub, /scan: \{ component: NightAuditScanComponent, size: 'dialog-2xl', locked: true \}/);
  const go = method(hub, 'go\\(screen: NightAuditScreen\\)', false, ['screen']);
  Object.assign(globalThis, { takeUntilDestroyed: () => null, POPUPS: { close: { component: 'C', size: 'dialog-2xl', locked: false }, reopen: { component: 'R', size: 'dialog-xl', locked: false } } });
  const opened = []; const moved = []; let reloads = 0; let closed;
  const self = {
    modulePrefix: 'night-audit', moduleName: 'NightAudit', roleKey: {}, canViewDate: true, reload() { reloads++; },
    dialog: { open: (c, o) => { opened.push([c, o]); return { afterClosed: () => ({ pipe: () => ({ subscribe: (f) => { closed = f; } }) }) }; } }, router: { navigate: (p) => moved.push(p) }, roleContext: { currentRoleCodePath: 'r' },
  };
  go.call(self, 'close');
  assert.deepEqual([opened[0][0], opened[0][1].panelClass], ['C', ['dialog-2xl', 'pms-dialog-tall']]);
  go.call(self, 'reopen');
  assert.deepEqual([opened[1][0], opened[1][1].panelClass], ['R', ['dialog-xl']]);
  assert.equal(moved.length, 0, 'không chức năng nào rời trang');
  assert.equal(reloads, 0, 'đang mở hộp thì chưa đọc lại');
  closed();
  assert.equal(reloads, 1, 'đóng hộp ⇒ đọc lại ngày');
});

test('màn Đóng ngày: chỉ chạy xem trước khi có quyền CloseDay; nút Đóng ngày khoá theo closeLockReason kèm chú thích; mở hộp `dialog-xl` không đóng bằng Esc', () => {
  const init = method(closePage, 'override ngOnInit\\(\\)');
  for (const allowed of [true, false]) {
    let ran = 0;
    init.call({ __super() {}, translate: { instant: (k) => k }, roleKey: { CloseDay: 'h' }, hasRole: () => allowed, runPreview() { ran++; } });
    assert.equal(ran, allowed ? 1 : 0);
  }
  // dev 2026-12-12: «Đóng ngày» KHÔNG ở đầu trang — nút lớn trong khối trạng thái, chỉ khi không còn Chặn; khoá theo closeLockReason
  const actions = method(closePage, 'get pageActions\\(\\)').call({ roleKey: { CloseDay: 'hc', Index: 'hi' }, translate: { instant: (k) => k }, baseHelpAction: { help: true }, state: 'ready', refreshing: false });
  assert.ok(!actions.some((a) => a.label === 'night-audit.closeDay.title'), 'đầu trang không còn nút Đóng ngày');
  assert.match(closeHtml, /<app-night-audit-close-summary[^>]*\[locked\]="lockReason !== null" \(closeDay\)="openConfirm\(\)"/);
  const summary = readFileSync(join(DIR, 'parts', 'night-audit-close-summary.component.html'), 'utf8');
  assert.match(summary, /@if \(closable\(\)\) \{\s*<section class="g-card g-status-band nas__band nas__hero"[\s\S]*?<g-button class="nas__close" size="lg"[^>]*\[disabled\]="locked\(\)" \(click\)="closeDay\.emit\(\)"/);
  const summaryTs = readFileSync(join(DIR, 'parts', 'night-audit-close-summary.component.ts'), 'utf8');
  assert.match(summaryTs, /closable = computed\(\(\) => !!this\.band\(\) && this\.band\(\)!\.tone !== 'error'\)/, 'còn Chặn thì không có nút');
  const opened = [];
  method(closePage, 'openConfirm\\(\\): void').call({ lockReason: null, roleKey: { CloseDay: 'h' }, hasRole: () => true, modulePrefix: 'night-audit', moduleName: 'NightAudit', runPreview() {}, dialog: { open: (c, cfg) => opened.push(cfg) } });
  assert.deepEqual([opened[0].panelClass, opened[0].disableClose], [['dialog-xl'], true]);
  method(closePage, 'openConfirm\\(\\): void').call({ lockReason: 'x', roleKey: {}, hasRole: () => true, dialog: { open: () => opened.push('LEAK') } });
  assert.equal(opened.length, 1, 'nút khoá thì không mở hộp');
});

test('màn Đóng ngày: đổi trang / lọc đọc bản lưu tạm theo ĐÚNG lượt; quá 60 phút hoặc máy chủ chạy lượt mới ⇒ xem trước lại cả màn', () => {
  const load = method(closePage, 'loadIssues\\(\\): void');
  const make = (over) => ({
    preview: preview(), lastReadAt: Date.now(), seq: 0, destroyed: false, moduleFilter: 'MOD-08', levelFilter: 'BLOCK', pageIndex: 2, pageSize: 50, issues: [], issueTotal: 0,
    roleContext: { currentDepartment: 5 }, responseAdapter: adapter, cdr: { markForCheck() {} }, reran: 0, runPreview() { this.reran++; }, fail(m) { this.failed = m; }, ...over,
  });
  const sent = [];
  const fresh = make({ service: { closeIssues: (q) => { sent.push(q); return now({ status: true, data: { previewRunId: 'run-1', restarted: false, items: [{ issueCode: 'X' }], total: 7 } }); } } });
  load.call(fresh);
  assert.deepEqual(sent[0], { previewRunId: 'run-1', module: 'MOD-08', level: 'BLOCK', pageIndex: 2, pageSize: 50 });
  assert.deepEqual([fresh.issues.length, fresh.issueTotal, fresh.reran], [1, 7, 0]);
  const restarted = make({ service: { closeIssues: () => now({ status: true, data: { previewRunId: 'run-9', restarted: true, items: [], total: 0 } }) } });
  load.call(restarted);
  assert.equal(restarted.reran, 1, 'restarted ⇒ chạy lượt xem trước mới (PREVIEW_EXPIRED không báo lỗi)');
  const stale = make({ lastReadAt: Date.now() - 61 * 60 * 1000, service: { closeIssues: () => { throw new Error('không được đọc bản lưu tạm đã hết hạn'); } } });
  load.call(stale);
  assert.equal(stale.reran, 1);
});

test('màn Đóng ngày: phản hồi của lượt cũ / khách sạn khác bị bỏ (lessons #25)', () => {
  const run = method(closePage, 'runPreview\\(\\): void');
  let next;
  const self = {
    preview: null, seq: 0, destroyed: false, moduleFilter: '', levelFilter: '', pageSize: 50, roleContext: { currentDepartment: 5 }, responseAdapter: adapter, cdr: { markForCheck() {} },
    service: { previewClose: () => ({ subscribe: (o) => { next = o.next; return { unsubscribe() {} }; } }) }, applied: 0, apply() { this.applied++; }, fail() {},
  };
  run.call(self);
  self.roleContext.currentDepartment = 6;
  next({ status: true, data: preview() });
  assert.equal(self.applied, 0, 'đổi khách sạn giữa lượt ⇒ bỏ');
  self.roleContext.currentDepartment = 6;
  run.call(self);
  const first = next;
  run.call(self);
  first({ status: true, data: preview() });
  assert.equal(self.applied, 0, 'lượt cũ về muộn ⇒ bỏ');
  next({ status: true, data: preview() });
  assert.equal(self.applied, 1);
});

test('hộp xác nhận: ô lý do theo mã kiểm, GIỮ chữ đã gõ khi xem trước lại (ERR-STATE), bỏ ô không còn cần; nhãn «Lý do cho «tên điều kiện»»', () => {
  const apply = method(confirm, 'apply\\(dto: NightAuditClosePreviewDTO\\): void', false, ['dto']);
  const controls = { note: { v: 'ghi chú' }, reason_NA_12: { v: 'lý do cũ của NA-12' } };
  const form = {
    getRawValue: () => Object.fromEntries(Object.entries(controls).map(([k, c]) => [k, c.v])),
    get: (k) => controls[k], removeControl: (k) => delete controls[k], addControl: (k, c) => { controls[k] = c; },
  };
  const self = {
    form, slots: [{ checkCode: 'NA-12', issueCode: 'A', control: 'reason_NA_12' }, { checkCode: 'NA-01', issueCode: 'B', control: 'reason_NA_01' }], modulePrefix: 'night-audit',
    fb: { control: (v, validators) => ({ v, validators }) }, translate: { instant: (k, p) => (p ? `${k}|${p.name}` : k === 'night-audit.checkName.NA-37' ? 'Ngày hệ thống bị trễ' : k) },
    appCommon: { getAllControlOptions: () => Object.fromEntries(Object.keys(controls).map((k) => [k, { key: k }])) },
  };
  controls.reason_NA_01 = { v: 'bỏ' };
  apply.call(self, preview({ reasonCheckCodes: ['NA-12', 'NA-37'], issues: [{ checkCode: 'NA-37', level: 'REASON', issueCode: 'NGAY_HE_THONG_TRE' }] }));
  assert.deepEqual(Object.keys(controls).sort(), ['note', 'reason_NA_12', 'reason_NA_37']);
  assert.equal(controls.reason_NA_12.v, 'lý do cũ của NA-12', 'chữ đã gõ được giữ');
  assert.equal(self.controlOptions.reason_NA_37.label, 'night-audit.confirm.reasonFor|Ngày hệ thống bị trễ', 'nhãn ghi tên điều kiện, không ghi mã');
  assert.ok(controls.reason_NA_37.validators.includes('REQUIRED'), 'ô lý do mới mang Validators.required (FORM-REQ-04 — không gán tay options.required)');
  assert.equal(self.state, 'ready');
});

/** Dựng `this` giả cho `confirm()` của hộp Đóng ngày với phản hồi `res` (hoặc lỗi mạng). */
function closeConfirmSelf(res) {
  const calls = [];
  return {
    calls, canConfirm: true, preview: preview(), slots: [], destroyed: false, saving: false, topNote: null,
    form: { valid: true, getRawValue: () => ({ note: '  ' }), markAllAsTouched() { calls.push('touched'); } }, async revealErrors() { calls.push('revealed'); },
    roleContext: { currentDepartment: 5 }, translate: { instant: (k) => k }, cdr: { markForCheck() {} },
    intent: { next: () => ({ requestId: 'rq-1', ownRepeat: false, sameContent: true }), settle: (id) => calls.push(`settle:${id}`), reject: (id) => calls.push(`reject:${id}`) },
    service: { closeDay: (cmd) => { calls.push(`send:${cmd.requestId}:${cmd.expectedDate}`); return res === 'NET' ? { fail: true } : { value: res }; } },
    finish(tone, text) { calls.push(`finish:${tone}:${text}`); }, load() { calls.push('load'); }, apply(p) { calls.push(`apply:${p.previewRunId}`); },
  };
}

test('hộp xác nhận Đóng ngày — kết cục M3 chạy THÂN THẬT của confirm(): OK đóng · ERR-DAY đóng + lỗi · ERR-STATE giữ + xem trước lại · ERR-BUSY giữ · GATE_BLOCKED chuyển bị chặn · mất mạng giữ mã', async () => {
  const run = method(confirm, 'async confirm\\(\\): Promise<void>', true);
  const env = (status, code, message, data = {}) => ({ status, message, data: { resultCode: code, isDuplicate: code === 'ERR-DUP', ...data } });

  const ok = closeConfirmSelf(env(true, 'OK', 'Đã đóng ngày 14/11/2026.'));
  await run.call(ok);
  assert.deepEqual(ok.calls, ['send:rq-1:2026-11-14T00:00:00', 'settle:rq-1', 'finish:success:Đã đóng ngày 14/11/2026.']);

  const day = closeConfirmSelf(env(false, 'ERR-DAY', 'Ngày hệ thống đã đổi'));
  await run.call(day);
  assert.deepEqual(day.calls.slice(1), ['reject:rq-1', 'finish:error:Ngày hệ thống đã đổi']);

  const state = closeConfirmSelf(env(false, 'ERR-STATE', 'Còn mã kiểm cần lý do'));
  await run.call(state);
  assert.deepEqual(state.calls.slice(1), ['settle:rq-1', 'load'], 'ERR-STATE: mã mới (settle) + xem trước lại, KHÔNG đóng hộp');
  assert.deepEqual(state.topNote, { tone: 'error', text: 'Còn mã kiểm cần lý do' });

  const busy = closeConfirmSelf(env(false, 'ERR-BUSY', 'Hệ thống đang bận'));
  await run.call(busy);
  assert.ok(!busy.calls.some((c) => c.startsWith('finish') || c === 'load'), 'ERR-BUSY giữ hộp');
  assert.equal(busy.topNote.tone, 'warn');

  const blocked = closeConfirmSelf(env(false, 'GATE_BLOCKED', 'Không thể đóng ngày', { preview: preview({ previewRunId: 'run-b', blockCount: 2, canClose: false }) }));
  await run.call(blocked);
  assert.ok(blocked.calls.includes('apply:run-b') && !blocked.calls.some((c) => c.startsWith('finish')));

  const net = closeConfirmSelf('NET');
  await run.call(net);
  assert.ok(!net.calls.some((c) => c.startsWith('settle') || c.startsWith('reject')), 'mất phản hồi ⇒ giữ mã (không khép, không trừ)');
  assert.equal(net.topNote.text, 'night-audit.confirm.sendFailed');

  const locked = closeConfirmSelf(env(true, 'OK', ''));
  locked.canConfirm = false;
  await run.call(locked);
  assert.deepEqual(locked.calls, [], 'đang gửi / đang nạp / bị chặn ⇒ không làm gì, KHÔNG gửi');
  // S5a (dev 2026-12-24): nút chính KHÔNG khoá theo ô lý do; bấm khi còn ô lỗi ⇒ lõi tô đỏ + nhảy tới ô, KHÔNG gửi
  const invalid = closeConfirmSelf(env(true, 'OK', ''));
  invalid.form.valid = false;
  await run.call(invalid);
  assert.deepEqual(invalid.calls, ['revealed'], 'ô lý do chưa hợp lệ ⇒ tô đỏ + nhảy tới ô, KHÔNG gửi');
});

test('hộp Mở lại ngày — kết cục M3: ERR-DAY / ERR-STATE đóng hộp + M1 tải lại · GATE_BLOCKED đóng + báo · ERR-BUSY giữ hộp + mã; gửi ExpectedLogId của lượt xem trước', async () => {
  const run = method(reopenConfirm, 'async confirm\\(\\): Promise<void>', true);
  const mk = (res) => {
    const calls = [];
    return {
      calls, canConfirm: true, destroyed: false, saving: false, topNote: null,
      data: { preview: { businessDate: '2026-11-15T00:00:00', expectedLogId: 77 } },
      form: { valid: true, getRawValue: () => ({ note: '  Đóng nhầm ' }), markAllAsTouched() {} }, async revealErrors() { calls.push('revealed'); }, roleContext: { currentDepartment: 5 }, translate: { instant: (k) => k }, cdr: { markForCheck() {} },
      intent: { next: () => ({ requestId: 'rq-2', ownRepeat: false, sameContent: true }), settle: () => calls.push('settle'), reject: () => calls.push('reject') },
      service: { reopenDay: (cmd) => { calls.push(`send:${cmd.expectedLogId}:${cmd.note}`); return { value: res }; } },
      finish(tone) { calls.push(`finish:${tone}`); },
    };
  };
  const env = (status, code) => ({ status, message: code, data: { resultCode: code } });
  for (const [code, expected] of [['ERR-DAY', 'finish:error'], ['ERR-STATE', 'finish:error'], ['GATE_BLOCKED', 'finish:warn']]) {
    const s = mk(env(false, code));
    await run.call(s);
    assert.equal(s.calls.at(-1), expected, code);
    assert.equal(s.calls[0], 'send:77:Đóng nhầm');
  }
  const busy = mk(env(false, 'ERR-BUSY'));
  await run.call(busy);
  assert.ok(!busy.calls.some((c) => c.startsWith('finish')));
  assert.equal(busy.topNote.tone, 'warn');
});

test('ý định lệnh (lessons #22): OK / ERR-STATE khép ⇒ mã mới; ERR-BUSY bị từ chối ⇒ giữ mã cũ; mất mạng ⇒ giữ mã', async () => {
  const ids = [];
  const intent = intentMod.newNightAuditIntent('', 0, 'close');   // không có người dùng ⇒ không lưu chung, chỉ giữ trong đối tượng
  const send = (res) => intentMod.sendWithIntent(intent, 'fp', (id) => { ids.push(id); return res === 'NET' ? { fail: true } : { value: res }; });
  await send({ status: false, message: 'bận', data: { resultCode: 'ERR-BUSY' } });
  await send({ status: false, message: 'state', data: { resultCode: 'ERR-STATE' } });
  await send({ status: true, data: { resultCode: 'OK' } });
  await send('NET').catch(() => {});
  await send({ status: true, data: { resultCode: 'OK' } });
  assert.equal(ids[0], ids[1], 'ERR-BUSY ⇒ lần sau dùng ĐÚNG mã cũ');
  assert.notEqual(ids[1], ids[2], 'ERR-STATE ⇒ mã mới');
  assert.notEqual(ids[2], ids[3], 'OK ⇒ mã mới');
  assert.equal(ids[3], ids[4], 'mất phản hồi ⇒ bấm lại dùng đúng mã cũ');
});

test('màn Mở lại ngày + nhật ký: quyền, lọc ngày đúng khoá BE, chip Loại, chặn gọi khi Từ > Đến, hộp xem nạp lại theo Id', () => {
  const init = method(reopenPage, 'override ngOnInit\\(\\)');
  let ran = 0;
  init.call({ __super() {}, roleKey: { ReopenDay: 'h' }, hasRole: () => false, runPreview() { ran++; } });
  assert.equal(ran, 0, 'không quyền ReopenDay ⇒ không gọi PreviewReopen');
  assert.match(reopenPage, /panelClass: \['dialog-md'\]/);
  assert.match(reopenHtml, /@if \(!hideIssues\) \{/);
  assert.match(reopenHtml, /@if \(deadline\.hint\) \{/);

  assert.match(logPage, /initStatusChips\(\{ param: 'actionFilter', multi: false \}, \(\) => this\.actionOptions, \(p\) => this\.service\.countByAction\(p\)\)/);
  assert.match(logPage, /find: \{ type: 'select', items: \(\) => this\.actionOptions, param: 'actionFilter', isNumber: true \}/);
  assert.match(logHtml, /\(ngModelChangeFrom\)="setDate\('fromDate', \$event\)" \(ngModelChangeTo\)="setDate\('toDate', \$event\)"/);
  const cmd = readFileSync(join(APP, '..', '..', '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'Command', 'NightAuditLogSearchPagedCommand.cs'), 'utf8');
  for (const prop of ['FromDate', 'ToDate', 'ActionFilter']) assert.match(cmd, new RegExp(`public [^ ]+ ${prop} \\{`), `khoá BE ${prop}`);

  const search = method(logPage, 'override searchPage\\(\\): void');
  let loaded = 0;
  const self = { params: { fromDate: '2026-11-15', toDate: '2026-11-14' }, cdr: { markForCheck() {} }, __super() { loaded++; } };
  search.call(self);
  assert.deepEqual([self.rangeError, loaded], [true, 0], 'Từ > Đến ⇒ KHÔNG gọi máy chủ');
  self.params.toDate = '2026-11-16';
  search.call(self);
  assert.deepEqual([self.rangeError, loaded], [false, 1]);

  assert.match(logDetail, /this\.service\.logById\(this\.data\.id\)/);
  assert.match(logPage, /panelClass: \['dialog-xl'\]/);
});

test('bảng Vướng: lối sửa CHỈ qua resolveFixLink; «Cần hỗ trợ kỹ thuật» khi không có lối; phân trang 50 / 100; màn cha điều hướng dưới vai trò đang dùng', () => {
  assert.match(issueTable, /fixTarget\(row: NightAuditIssueDTO\): NightAuditFixTarget \| null \{ return resolveFixLink\(row\.fixLink\); \}/);
  assert.match(issueTableHtml, /@let target = fixTarget\(row\);[\s\S]*@(?:else )?if \(target\)[\s\S]*\(click\)="openFix\.emit\(target\)"[\s\S]*@else if \(support\(row\)\)/);
  assert.match(issueTable, /support\(row: NightAuditIssueDTO\): boolean \{ return needsSupport\(row\); \}/, '«Cần hỗ trợ kỹ thuật» qua needsSupport của util (không có lối sửa mở được)');
  assert.match(issueTable, /pageSizeOptions = \[NIGHT_AUDIT_PAGE_SIZE, NIGHT_AUDIT_PAGE_MAX\]/);
  for (const page of [reopenPage, closePage]) assert.match(page, /openFix\(target: NightAuditFixTarget\): void \{\s+openInNewTab\(/, 'mở tab mới, hộp giữ nguyên (dev 2026-12-13)');
  assert.match(closeHtml, /\(openFix\)="openFix\(\$event\)"/);
  assert.doesNotMatch(issueTableHtml + closeHtml + reopenHtml, /\[href\]|window\.open|innerHTML/);
});

test('màn Đóng ngày: chưa có ngày hệ thống thì khoá cả «Kiểm tra lại»; «Nhật ký đóng ngày» hiện thẳng; hộp cao cố định, bảng cuộn trong hộp', () => {
  const actions = method(closePage, 'get pageActions\\(\\)');
  const base = { roleKey: { CloseDay: 'hc', Index: 'hi' }, translate: { instant: (k) => k }, baseHelpAction: {}, state: 'ready', refreshing: false, lockReason: null };
  assert.equal(actions.call({ ...base, preview: preview() })[0].disabled, false);
  assert.equal(actions.call({ ...base, preview: preview({ hasBusinessDate: false }) })[0].disabled, true);
  const log = actions.call(base).find((a) => a.label === 'night-audit.log.title');
  assert.equal(log.out, true);
  assert.match(closeHtml, /<mat-dialog-content class="nac">\s*<div class="body-modal brd-body /);
  const closeScss = readFileSync(join(DIR, 'close', 'night-audit-close.component.scss'), 'utf8');
  assert.match(closeScss, /\.nac \{ height: 80vh; \}/);
});

test('dev 2026-12-13: ba hộp dùng dải ô của lõi dưới tiêu đề; hộp Đóng ngày không chia tab — hai nhóm, mỗi nhóm một bảng', () => {
  for (const name of ['close', 'reopen', 'set-date']) {
    const html = readFileSync(join(DIR, name, `night-audit-${name}.component.html`), 'utf8');
    assert.match(html, /<app-night-audit-band summary-band \[cells\]="facts" \/>/, name);
    assert.doesNotMatch(html, /<ct-info|<dl /, name);
  }
  const band = readFileSync(join(DIR, 'parts', 'night-audit-band.component.ts'), 'utf8');
  assert.match(band, /class="g-card g-card--band"[\s\S]*class="g-band-items"[\s\S]*g-band-item__label[\s\S]*g-band-item__value/);
  const workHtml = readFileSync(join(DIR, 'parts', 'night-audit-close-work.component.html'), 'utf8');
  assert.doesNotMatch(workHtml, /g-tabs/);
  assert.match(workHtml, /night-audit\.issue\.title[\s\S]*<app-night-audit-issue-list [\s\S]*night-audit\.check\.title[\s\S]*<app-night-audit-check-table /);
});

test('bảng Vướng của màn Đóng ngày: gom dòng LIỀN NHAU thành nhóm, không đổi thứ tự, không mất dòng; lối sửa như bảng phẳng', async () => {
  const { mod, cleanup } = await loadTs(join(DIR, 'parts', 'night-audit-issue-groups.ts'));
  try {
    const it = (issueCode, message) => ({ level: 'BLOCK', checkCode: 'NA-03', issueCode, module: 'MOD-06', message });
    const items = [it('A', '1'), it('A', '2'), it('B', '3'), it('A', '4')];
    const open = mod.buildListRows(items, new Set(), 1, 50, 4);
    assert.deepEqual(open.map((r) => (r.kind === 'group' ? `[${r.first.issueCode}:${r.count}]` : r.issue.message)), ['[A:2]', '1', '2', '[B:1]', '3', '[A:1]', '4']);
    assert.equal(new Set(open.map((r) => r.key)).size, open.length, 'khoá dòng không trùng');
    assert.ok(open.every((r) => r.kind !== 'group' || !r.partial), 'một trang đủ dòng ⇒ không ghi «ở trang này»');
    const shut = mod.buildListRows(items, new Set([mod.groupIdOf(items[0])]), 2, 4, 20);
    assert.deepEqual(shut.filter((r) => r.kind === 'issue').map((r) => r.issue.message), ['3'], 'thu nhóm A ⇒ chỉ còn dòng nhóm B');
    assert.deepEqual(shut.filter((r) => r.kind === 'group').map((r) => r.partial), [true, false, true], 'nhóm đầu / cuối trang có thể bị cắt ngang');
  } finally { cleanup(); }
  assert.match(issueList, /return resolveFixLink\(i\.fixLink\);/);
  assert.match(issueList, /return needsSupport\(i\);/);
  assert.match(issueList, /pageSizeOptions = \[NIGHT_AUDIT_PAGE_SIZE, NIGHT_AUDIT_PAGE_MAX\]/);
  assert.match(issueListHtml, /@if \(target\)[\s\S]*\(click\)="openFix\.emit\(target\)"[\s\S]*@else if \(support\(row\.issue\)\)/);
  assert.doesNotMatch(issueListHtml, /\[href\]|window\.open|innerHTML/);
});

test('hộp xác nhận: nút chính khoá theo canConfirm; bị chặn chỉ còn «Đóng»; nhóm có icon (UL24); không tô đỏ nút Đóng ngày (UI-11-02-5)', () => {
  assert.match(confirmHtml, /\[disabled\]="!canConfirm" \[loading\]="saving \|\| checking" \(click\)="confirm\(\)"/);
  assert.match(confirmHtml, /@if \(blocked \|\| state === 'error'\) \{\s*<g-button[^>]*\(click\)="requestCancel\(\)"/);
  assert.equal((confirmHtml.match(/<h3 class="g-h6 g-m-0"><mat-icon>/g) ?? []).length, 3);
  assert.doesNotMatch(confirmHtml, /color="danger"/);
  // S5a (dev 2026-12-24, nợ UD-10): nút chính chỉ khoá khi nạp / bị chặn / đang gửi — KHÔNG theo form.valid
  assert.match(confirm, /get canConfirm\(\): boolean \{\s*return this\.state === 'ready' && !!this\.preview && !this\.blocked && !this\.checking && !this\.saving;\s*\}/);
  assert.match(reopenConfirmHtml, /color="primary"[^>]*\[disabled\]="!canConfirm"/);
  assert.match(confirm, /newNightAuditIntent\(this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment, 'close'\)/);
  assert.match(reopenConfirm, /newNightAuditIntent\(this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment, 'reopen'\)/);
});

test('i18n: vi và en cùng bộ khoá (kể cả lồng); mọi khoá `night-audit.*` mã đợt 2 dùng đều có; câu SRS đúng chữ', () => {
  const flatten = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? flatten(v, `${p}${k}.`) : [`${p}${k}`]));
  const viKeys = new Set(flatten(vi));
  assert.deepEqual([...flatten(en)].sort(), [...viKeys].sort());
  const all = [service, hub, closePage, closeHtml, confirm, confirmHtml, reopenPage, reopenHtml, reopenConfirm, reopenConfirmHtml, logPage, logHtml, logDetail, issueTable, issueTableHtml, read('night-audit.util.ts'), read('parts', 'night-audit-check-table.component.html'), read('parts', 'night-audit-check-table.component.ts'), read('log', 'night-audit-log-detail.component.html'), issueList, issueListHtml, ...closeParts].join('\n');
  const used = new Set([...all.matchAll(/['"]night-audit\.([A-Za-z.-]+[A-Za-z])['"]/g)].map((m) => m[1]));
  assert.ok(used.size >= 80, `chỉ thấy ${used.size} khoá — bộ dò hỏng?`);
  for (const key of used) assert.ok(viKeys.has(key), `thiếu khoá night-audit.${key}`);
  for (const level of ['BLOCK', 'HIGH', 'REASON', 'WARN']) assert.ok(viKeys.has(`level.${level}`));
  for (const k of ['date', 'action', 'userName', 'createdDate', 'note', 'warningCount', 'highWarningCount', 'previousDate', 'checkCount', 'sealTransactionCount', 'sealRevenue', 'sealPayment', 'sealCash']) assert.ok(viKeys.has(k), `nhãn cột ${k}`);
  assert.equal(vi.closeDay.bandBlocked, 'Không thể đóng ngày {{date}}: còn {{n}} vướng mức Chặn.');
  assert.equal(vi.confirm.reasonInvalid, 'Lý do phải từ 10 đến 500 ký tự.');
  assert.equal(vi.reopenConfirm.reasonRequired, 'Vui lòng nhập lý do mở lại ngày.');
  assert.equal(vi.log.empty, 'Chưa có lần đóng ngày, mở lại ngày hoặc sửa ngày hệ thống nào.');
  assert.equal(vi.log.rangeInvalid, 'Từ ngày không được lớn hơn Đến ngày.');
  assert.equal(vi.reopen.deadlineNotAllowed, 'Không cho mở lại');
  assert.equal(vi.close, 'Đóng', 'nút «Đóng» của hộp M1 không bị khoá lồng đè');
});

test('dev 2026-12-13: mọi bảng của module kẻ viền (pms-table-bordered) và mở đầu bằng cột STT', () => {
  const htmls = ['parts/night-audit-check-table', 'parts/night-audit-issue-table', 'parts/night-audit-issue-list', 'close/night-audit-close-confirm', 'log/night-audit-log-detail', 'scan/night-audit-scan'];
  for (const name of htmls) {
    const html = readFileSync(join(DIR, ...`${name}.component.html`.split('/')), 'utf8');
    const tables = html.match(/<g-simple-table [^>]*>/g) ?? [];
    assert.ok(tables.length > 0, name);
    for (const tag of tables) assert.match(tag, /^<g-simple-table class="pms-table-bordered" /, name);
  }
  const lists = {
    'parts/night-audit-check-table': ['closeColumns', 'namedColumns'], 'parts/night-audit-issue-table': ['reopenColumns', 'scanColumns'],
    'close/night-audit-close-confirm': ['warningColumns'], 'log/night-audit-log-detail': ['summaryColumns'], 'scan/night-audit-scan': ['rowColumns', 'dayColumns'],
  };
  for (const [name, columns] of Object.entries(lists)) {
    const src = readFileSync(join(DIR, ...`${name}.component.ts`.split('/')), 'utf8');
    for (const list of columns) assert.match(src, new RegExp(`${list}: SimpleTableColumn<\\w+>\\[\\] = \\[\\s*\\{ key: 'stt', type: 'stt', label: 'base\\.order'`), `${name} ${list}`);
  }
  assert.match(issueList, /\{ key: 'no', label: 'base\.order'/);
  assert.match(issueListHtml, /<ng-template gSimpleCell="no" let-row>\s*@if \(row\.kind === 'issue'\)/);
});

test('bảng Vướng gom nhóm: số thứ tự theo dòng vướng — nối trang, không tính dòng đầu nhóm, thu nhóm không đánh số lại', async () => {
  const { mod, cleanup } = await loadTs(join(DIR, 'parts', 'night-audit-issue-groups.ts'));
  try {
    const it = (issueCode) => ({ level: 'BLOCK', checkCode: 'NA-03', issueCode, module: 'MOD-06', message: issueCode });
    const items = [it('A'), it('A'), it('B'), it('A')];
    const numbers = (rows) => rows.filter((r) => r.kind === 'issue').map((r) => r.no);
    assert.deepEqual(numbers(mod.buildListRows(items, new Set(), 2, 4, 20)), [5, 6, 7, 8]);
    assert.deepEqual(numbers(mod.buildListRows(items, new Set([mod.groupIdOf(items[0])]), 1, 50, 4)), [3]);
  } finally { cleanup(); }
});

test('dev 2026-12-13: số vướng theo mức nằm ở hàng chip đầu bảng (thay năm ô số và ô chọn «Mức»)', () => {
  const work = readFileSync(join(DIR, 'parts', 'night-audit-close-work.component.ts'), 'utf8');
  const workHtml = readFileSync(join(DIR, 'parts', 'night-audit-close-work.component.html'), 'utf8');
  const summary = readFileSync(join(DIR, 'parts', 'night-audit-close-summary.component.html'), 'utf8');
  assert.match(work, /\{ BLOCK: p\?\.blockCount, HIGH: p\?\.highWarningCount, REASON: p\?\.reasonWarningCount, WARN: p\?\.warningCount \}/);
  assert.match(work, /this\.levelChange\.emit\(chip\.id === null \? '' : NIGHT_AUDIT_LEVELS\[chip\.id\]\)/);
  assert.match(workHtml, /<g-status-chips [^>]*\[chips\]="levelChips\(\)" \[isActive\]="isLevelActive"/);
  assert.doesNotMatch(workHtml + summary, /g-stat-tile|ncw__w-level/);
  assert.match(logHtml, /<div table-top><g-status-chips class="status-chips--flush" /);
});

test('đổi lọc / trang TRONG LÚC xem trước lại: chạy lại lượt xem trước, không đọc riêng trang (huỷ lượt đang chạy là kẹt vạch tiến trình)', () => {
  Object.assign(globalThis, { previewExpired: () => false, staleTurn: () => false });
  for (const [name, gate] of [['close', {}], ['reopen', {}], ['set-date', { hasGate: true }]]) {
    const src = readFileSync(join(DIR, name, `night-audit-${name}.component.ts`), 'utf8');
    const loadIssues = method(src, 'loadIssues\\(\\): void');
    let previews = 0;
    let reads = 0;
    const read = () => { reads++; return { subscribe: () => ({ unsubscribe() {} }) }; };
    const s = {
      preview: { previewRunId: 'r' }, refreshing: true, lastReadAt: 0, seq: 0, roleContext: { currentDepartment: 1 }, ...gate,
      runPreview() { previews++; }, service: { closeIssues: read, reopenIssues: read, setDateIssues: read },
    };
    loadIssues.call(s);
    assert.deepEqual([previews, reads], [1, 0], name);
    loadIssues.call({ ...s, refreshing: false });
    assert.deepEqual([previews, reads], [1, 1], name);
  }
});

test('dev 2026-12-13: «Mở chỗ sửa» mở TAB MỚI — hộp không đóng, trang không đổi', async () => {
  const { mod, cleanup } = await loadTs(join(DIR, 'night-audit.util.ts'));
  const previous = globalThis.document;
  const opened = [];
  const inPage = [];
  globalThis.document = {
    createElement: (tag) => ({ tag, click() { opened.push({ tag: this.tag, href: this.href, target: this.target, rel: this.rel, attached: inPage.includes(this) }); }, remove() { inPage.splice(inPage.indexOf(this), 1); } }),
    body: { appendChild: (node) => inPage.push(node) },
  };
  try {
    const router = { createUrlTree: (commands, extras) => ({ commands, extras }), serializeUrl: (tree) => tree.commands.join('/') + '?' + new URLSearchParams(tree.extras.queryParams) };
    mod.openInNewTab(router, 'LE_TAN-7', ['reservation'], { id: 5 });
    // rel="opener": tab mới phải được chép phiên (sessionStorage) — đổi thành noopener là người không «Ghi nhớ đăng nhập» bị đẩy về trang đăng nhập.
    assert.deepEqual(opened, [{ tag: 'a', href: '/manage/LE_TAN-7/reservation?id=5', target: '_blank', rel: 'opener', attached: true }]);
    assert.equal(inPage.length, 0, 'gỡ liên kết sau khi bấm');
  } finally { globalThis.document = previous; cleanup(); }
  for (const name of ['close', 'reopen', 'set-date', 'scan']) {
    const src = readFileSync(join(DIR, name, `night-audit-${name}.component.ts`), 'utf8');
    assert.match(src, /openFix\(target: NightAuditFixTarget\): void \{\s+openInNewTab\(this\.router, this\.roleContext\.currentRoleCodePath, target\.path, target\.queryParams\);\s+\}/, name);
    assert.doesNotMatch(src, /router\.navigate/, name);
  }
});
