// =============================================================================
// night-audit-dot3-wiring.test.mjs — NỐI DÂY của MOD-11 ĐỢT 3 (A-135; F-11-05 / 06) + phần còn lại của A-134: route ↔ trang ↔ hộp ↔ service ↔ hàm thuần ↔ ý định lệnh ↔ i18n.
//   Phần lớn ca chạy THÂN THẬT của phương thức component (lấy từ mã, `this` giả, hàm thuần thật) — đổi luồng / bỏ dòng ⇒ đỏ, không chỉ grep chuỗi (lessons #3).
//   Giới hạn nói thẳng: KHÔNG dựng Angular / gọi BE; hình trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO ngoài cây git: đặt `NIGHT_AUDIT_DIR` (thư mục module) và `NIGHT_AUDIT_ROUTES` (main.routes.ts) trỏ tới bản sao.
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/night-audit-dot3-wiring.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import ts from 'typescript';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.NIGHT_AUDIT_DIR || join(APP, 'features', 'main', 'night-audit');
const ROUTES_FILE = process.env.NIGHT_AUDIT_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));

const service = read('night-audit.service.ts');
const hub = read('night-audit.component.ts');
const setPage = read('set-date', 'night-audit-set-date.component.ts');
const setHtml = read('set-date', 'night-audit-set-date.component.html');
const setConfirm = read('set-date', 'night-audit-set-date-confirm.component.ts');
const setConfirmHtml = read('set-date', 'night-audit-set-date-confirm.component.html');
const scanPage = read('scan', 'night-audit-scan.component.ts');
const scanHtml = read('scan', 'night-audit-scan.component.html');
const reopenHtml = read('reopen', 'night-audit-reopen.component.html');
const issueTable = read('parts', 'night-audit-issue-table.component.ts');
const intent = read('night-audit.intent.ts');
const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
const vi = JSON.parse(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8'))['night-audit'];
const en = JSON.parse(readFileSync(join(DIR, 'i18n', 'en.json'), 'utf8'))['night-audit'];

const { mod: util, cleanup: c1 } = await loadTs(join(DIR, 'night-audit.util.ts'));
const { mod: sd, cleanup: c2 } = await loadTs(join(DIR, 'set-date', 'night-audit-set-date.util.ts'));
const { mod: sc, cleanup: c3 } = await loadTs(join(DIR, 'scan', 'night-audit-scan.util.ts'));
const { mod: intentMod, cleanup: c4 } = await loadTs(join(DIR, 'night-audit.intent.ts'), {
  stubs: {
    '@core/storage/ns-storage': 'export const appSessionStorage = { getItem: () => null, setItem: () => {}, removeItem: () => {} };',
    rxjs: 'export function firstValueFrom(o: any): Promise<any> { return o && o.fail ? Promise.reject(new Error("net")) : Promise.resolve(o.value); }',
  },
});
after(() => { c1(); c2(); c3(); c4(); });

Object.assign(globalThis, util, sd, sc, {
  sendWithIntent: intentMod.sendWithIntent,
  dupIsSame: intentMod.dupIsSame,
  pageBtn: (icon, label, click, opts = {}) => ({ icon, label, click, ...opts }),
  NightAuditSetDateConfirmComponent: class {},
  firstValueFrom: (o) => Promise.resolve(o.value),
});

/** Lấy THÂN THẬT của một phương thức trong mã component, dựng thành hàm chạy với `this` giả. */
function method(text, signature, isAsync = false, params = []) {
  const found = new RegExp(`${signature} \\{\\r?\\n([\\s\\S]*?)\\r?\\n  \\}`).exec(text);
  assert.ok(found, `không thấy phương thức /${signature}/`);
  const body = found[1].replace(/super\.\w+\(\);/g, 'this.__super();');
  const js = ts.transpileModule(`${isAsync ? 'async ' : ''}function run(${params.join(', ')}) {\n${body}\n}`, { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  return new Function(`${js}\nreturn run;`)();
}

test('route: Sửa ngày + Rà soát không còn route — là HỘP có đầu hộp, nút chính ở chân hộp, đóng được', () => {
  assert.doesNotMatch(routes, /path: 'night-audit\/(set-date|scan)'/);
  for (const [page, html, name] of [[setPage, setHtml, 'NightAuditSetDateComponent'], [scanPage, scanHtml, 'NightAuditScanComponent']]) {
    assert.match(page, new RegExp(`private readonly dialogRef: MatDialogRef<${name}>`));
    assert.match(page, /close\(\): void \{ this\.dialogRef\.close\(\); \}/);
    assert.match(page, /openFix\(target: NightAuditFixTarget\): void \{\s+openInNewTab\(/);
    assert.match(html, /<g-dialog-header [^>]*\[close\]="close\.bind\(this\)"/);
    assert.match(html, /<mat-dialog-actions[\s\S]*\(click\)="close\(\)"/);
    assert.doesNotMatch(html, /<g-header /);
  }
});

test('service: 9 endpoint đợt 3 đúng đường dẫn + đúng pipe (đọc / ghi); ScanExport nhận blob + RAW_ERROR', () => {
  for (const [fn, url, pipe] of [
    ['previewSetDate', '/PreviewSetDate', 'applyDefaultPipe'], ['setDateIssues', '/SetDateIssues', 'applyDefaultPipe'], ['setDate', '/SetDate', 'applyMutationPipe'],
    ['scanInfo', '/ScanInfo', 'applyDefaultPipe'], ['scan', '/Scan', 'applyMutationPipe'], ['scanDay', '/ScanDay', 'applyMutationPipe'],
    ['scanResult', '/ScanResult', 'applyDefaultPipe'], ['scanIssues', '/ScanIssues', 'applyDefaultPipe'],
  ]) {
    const m = new RegExp(`  ${fn}\\([^)]*\\)[^{]*\\{\\r?\\n\\s+return this\\.(\\w+)\\(this\\.http\\.(get|post)<[^(]+>\\(this\\.url \\+ '([^']+)'`).exec(service);
    assert.ok(m, fn);
    assert.equal(m[1], pipe, `${fn}: pipe`);
    assert.equal(m[3], url, `${fn}: url`);
  }
  assert.match(service, /scanExport\([^)]*\): Observable<HttpResponse<Blob>> \{\s+return this\.http\.post\(this\.url \+ '\/ScanExport', query, \{ responseType: 'blob', observe: 'response', context: new HttpContext\(\)\.set\(RAW_ERROR, true\) \}\);/);
});

test('trang gốc: nút Sửa ngày theo quyền SetDate, nút Rà soát theo ScanIndex; điều hướng night-audit/<màn>', () => {
  assert.match(hub, /\{ screen: 'set-date', role: 'SetDate', icon: 'edit_calendar'/);
  assert.match(hub, /\{ screen: 'scan', role: 'ScanIndex', icon: 'fact_check'/);
});

test('A-134: câu dự phòng của dải Mở lại ngày dùng blockCount (chỉ vướng Chặn), không dùng totalIssueCount', () => {
  assert.match(reopenHtml, /'night-audit\.reopen\.bandBlocked' \| translate: \{ date: day\(preview\.reopenDate\), n: \(preview\.blockCount \| naCount\) \}/);
  assert.doesNotMatch(reopenHtml, /bandBlocked' \| translate: \{[^}]*totalIssueCount/);
});

test('màn Sửa ngày: chỉ đọc khi có quyền SetDate; đổi ô N ⇒ xem trước với N mới; xem trước gửi ĐÚNG N đang chọn; khoá nút theo setDateLockReason', () => {
  const init = method(setPage, 'override ngOnInit\\(\\)');
  for (const [has, expected] of [[true, 1], [false, 0]]) {
    let runs = 0;
    init.call({ __super() {}, watchNewDate() {}, hasRole: () => has, roleKey: { SetDate: 'k' }, runPreview: () => { runs++; } });
    assert.equal(runs, expected);
  }
  const change = method(setPage, 'onNewDate\\(value: unknown\\): void', false, ['value']);
  const s = { picked: null, runs: 0, runPreview() { this.runs++; } };
  change.call(s, new Date(2026, 10, 22));
  assert.equal(s.picked, '2026-11-22');
  assert.equal(s.runs, 1);
  const run = method(setPage, 'runPreview\\(\\): void');
  const sent = [];
  run.call({ seq: 0, preview: null, picked: '2026-11-22', pageSize: 50, roleContext: { currentDepartment: 1 }, service: { previewSetDate: (q) => { sent.push(q); return { subscribe: () => ({ unsubscribe() {} }) }; } } });
  assert.deepEqual(sent[0], { newDate: '2026-11-22', pageIndex: 1, pageSize: 50 });
  assert.match(setPage, /get lockReason\(\): string \| null \{\s+return setDateLockReason\(this\.preview, this\.picked, this\.state === 'loading' \|\| this\.refreshing\);/);
  assert.match(setHtml, /@if \(hasRole\(roleKey\.SetDate\)\) \{[\s\S]*?<g-button [^>]*icon="edit_calendar"[^>]*\[disabled\]="lockReason !== null" \(click\)="openConfirm\(\)"/);
  // S5b (dev 2026-12-24): ô «Ngày mới N» là ô THẬT của form; lỗi của N là validator của ô (lõi hiện dưới ô), không còn khung báo lỗi riêng
  assert.match(setHtml, /<ct-date [^>]*\[options\]="pickOptions\['newDate'\]"/);
  assert.doesNotMatch(setHtml, /g-note--error|dateErrorMessage|ngModel/);
  assert.match(setPage, /private watchNewDate\(\): void \{\s*this\.pickForm\.controls\.newDate\.valueChanges\.pipe\([^\n]*\.subscribe\(\(value\) => this\.onNewDate\(value\)\);/);
  const rule = method(setPage, 'private newDateRule\\(control: AbstractControl\\): ValidationErrors \\| null', false, ['control']);
  const day = new Date(2026, 10, 22);
  const errored = (over) => ({ preview: { dateErrorCode: 'DATE_BEFORE', dateErrorMessage: 'Ngày mới phải sau ngày đóng gần nhất.', newDate: '2026-11-22T00:00:00', ...over } });
  assert.deepEqual(rule.call(errored({}), { value: day }), { server: 'Ngày mới phải sau ngày đóng gần nhất.' }, 'lượt xem trước báo lỗi đúng ngày đang chọn ⇒ lỗi ở ô');
  assert.equal(rule.call(errored({}), { value: new Date(2026, 10, 23) }), null, 'lỗi của ngày khác không đè lên ngày đang chọn');
  assert.equal(rule.call(errored({ dateErrorCode: null }), { value: day }), null, 'không có mã lỗi ⇒ hợp lệ');
  assert.equal(rule.call({ preview: null }, { value: day }), null);
  assert.equal(rule.call(errored({}), { value: null }), null, 'ô trống không mang lỗi');
  assert.match(setHtml, /<app-night-audit-issue-table mode="reopen" [^>]*\(pageChange\)="onIssuePage\(\$event\)"/);
});

test('hộp Sửa ngày — kết cục: OK ⇒ xong (bỏ N) · ERR-DAY / ERR-STATE đóng + đọc lại · GATE_BLOCKED đóng + báo · ERR-BUSY giữ hộp; gửi N · D · ExpectedLogId của lượt xem trước', async () => {
  const run = method(setConfirm, 'async confirm\\(\\): Promise<void>', true);
  const mk = (res) => {
    const calls = [];
    return {
      calls, canConfirm: true, destroyed: false, saving: false, topNote: null,
      data: { preview: { businessDate: '2026-11-21T00:00:00', newDate: '2026-11-19T00:00:00', expectedLogId: null } },
      form: { valid: true, getRawValue: () => ({ note: '  nhập sai ngày ' }), markAllAsTouched() {} }, async revealErrors() { calls.push('revealed'); }, roleContext: { currentDepartment: 5 }, translate: { instant: (k) => k }, cdr: { markForCheck() {} },
      intent: { next: () => ({ requestId: 'rq-9', ownRepeat: false, sameContent: true }), settle: () => calls.push('settle'), reject: () => calls.push('reject') },
      service: { setDate: (cmd) => { calls.push(`send:${cmd.newDate}:${cmd.expectedDate}:${cmd.expectedLogId}:${cmd.note}:${cmd.requestId}`); return { value: res }; } },
      finish(tone, _title, done) { calls.push(`finish:${tone}:${done}`); },
    };
  };
  const env = (status, code) => ({ status, message: code, data: { resultCode: code } });
  const ok = mk({ status: true, message: 'Đã sửa', data: { resultCode: 'OK', isDuplicate: false } });
  await run.call(ok);
  assert.equal(ok.calls[0], 'send:2026-11-19:2026-11-21:null:nhập sai ngày:rq-9');
  assert.equal(ok.calls.at(-1), 'finish:success:true');
  for (const [code, expected] of [['ERR-DAY', 'finish:error:false'], ['ERR-STATE', 'finish:error:false'], ['GATE_BLOCKED', 'finish:warn:false']]) {
    const s = mk(env(false, code));
    await run.call(s);
    assert.equal(s.calls.at(-1), expected, code);
  }
  const busy = mk(env(false, 'ERR-BUSY'));
  await run.call(busy);
  assert.ok(!busy.calls.some((c) => c.startsWith('finish')));
  assert.equal(busy.topNote.tone, 'warn');
  assert.match(setConfirm, /newNightAuditIntent\(this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment, 'set-date'\)/);
  assert.match(intent, /scope: 'close' \| 'reopen' \| 'set-date'/);
  assert.match(setConfirmHtml, /\[disabled\]="!canConfirm"/);
  // S5a: nút chính chỉ khoá khi đang gửi; lý do trống ⇒ lõi tô đỏ + nhảy tới ô, KHÔNG gửi
  assert.match(setConfirm, /get canConfirm\(\): boolean \{\s*return !this\.saving;\s*\}/);
  const invalid = mk(env(false, 'ERR-BUSY'));
  invalid.form.valid = false;
  await run.call(invalid);
  assert.deepEqual(invalid.calls, ['revealed'], 'lý do chưa hợp lệ ⇒ tô đỏ + nhảy, không gửi');
});

test('màn Rà soát: Chạy gửi buildScanCommand của bộ lọc; khoá khi khoảng sai / chưa có ngày hệ thống / đang chạy; Chạy lại riêng ngày gửi đúng lượt + ngày', () => {
  const run = method(scanPage, 'run\\(\\): void');
  const calls = [];
  const s = { filter: { from: '2026-11-14', to: '2026-11-21', module: 'MOD-08', checkCode: null }, runLocked: false, dateForm: { valid: true }, revealErrors() { calls.push('revealed'); }, hasRole: () => true, roleKey: { ScanRun: 'k' }, service: { scan: (c) => ({ cmd: c }) }, startRun: (o) => calls.push(o.cmd) };
  run.call(s);
  assert.deepEqual(calls[0], { fromDate: '2026-11-14', toDate: '2026-11-21', module: 'MOD-08', checkCode: null });
  run.call({ ...s, runLocked: true, startRun: () => calls.push('x') });
  assert.equal(calls.length, 1, 'khoá ⇒ không gọi');
  // S5b (dev 2026-12-24): khoảng ngày sai KHÔNG khoá nút — bấm thì lõi tô đỏ ô + nhảy tới ô, KHÔNG gửi
  run.call({ ...s, dateForm: { valid: false }, startRun: () => calls.push('sent') });
  assert.deepEqual(calls.slice(1), ['revealed'], 'khoảng ngày sai ⇒ báo ở ô, không gửi');
  const locked = Object.getOwnPropertyDescriptor({ get runLocked() { return method(scanPage, 'get runLocked\\(\\): boolean').call(this); } }, 'runLocked');
  const lockState = (over) => locked.get.call({ running: false, info: { hasBusinessDate: true }, ...over });
  assert.equal(lockState({}), false);
  assert.equal(lockState({ running: true }), true);
  assert.equal(lockState({ info: { hasBusinessDate: false } }), true);
  assert.doesNotMatch(method(scanPage, 'get runLocked\\(\\): boolean').toString(), /rangeError|dateForm/, 'nút không khoá theo lỗi khoảng ngày');
  const rescan = method(scanPage, 'rescanDay\\(day: NightAuditScanDayDTO\\): void', false, ['day']);
  const r = [];
  rescan.call({ running: false, result: { scanRunId: 'scan-7' }, hasRole: () => true, roleKey: {}, service: { scanDay: (id, d) => ({ id, d }) }, startRun: (o) => r.push(o) }, { date: '2026-11-20T00:00:00' });
  assert.deepEqual(r[0], { id: 'scan-7', d: '2026-11-20' });
});

test('màn Rà soát: đổi module bỏ mã kiểm không thuộc module; xuất gửi ĐÚNG bộ lọc bảng Vướng đang hiển thị; rời màn huỷ yêu cầu đang chạy', async () => {
  const setFilter = method(scanPage, 'setFilter\\(key: keyof NightAuditScanFilter, value: unknown\\): void', false, ['key', 'value']);
  const s = { info: { checks: [{ checkCode: 'NA-06', module: 'MOD-08' }, { checkCode: 'NA-11', module: 'MOD-10' }] }, filter: { from: null, to: null, module: null, checkCode: 'NA-06' } };
  setFilter.call(s, 'module', 'MOD-10');
  assert.equal(s.filter.checkCode, null);
  setFilter.call(s, 'from', new Date(2026, 10, 14));
  assert.equal(s.filter.from, '2026-11-14');
  const exportFile = method(scanPage, 'async exportFile\\(\\): Promise<void>', true);
  const sent = [];
  await exportFile.call({
    result: { scanRunId: 'scan-3' }, exportLocked: false, viewDate: '2026-11-20', viewLevel: 'BLOCK', hasRole: () => true, roleKey: {}, roleContext: { currentDepartment: 1 }, destroyed: false,
    service: { scanExport: (q) => { sent.push(q); return { value: {} }; } }, saveFile: async () => '', gSnack: { error() {} }, translate: { instant: (k) => k }, cdr: { markForCheck() {} },
  });
  assert.deepEqual(sent[0], { scanRunId: 'scan-3', date: '2026-11-20', level: 'BLOCK' });
  assert.match(scanPage, /ngOnDestroy\(\): void \{\s+this\.destroyed = true;\s+this\.runSub\?\.unsubscribe\(\);/);
  assert.match(scanHtml, /@if \(hasRole\(roleKey\.ScanRun\)\) \{\s*<g-button [^>]*icon="play_arrow"[^>]*\[disabled\]="runLocked" \[loading\]="running" \(click\)="run\(\)"/);
  assert.match(scanPage, /pageBtn\('download', [^\n]*\{ role: this\.roleKey\.ScanExport, [^\n]*disabled: this\.exportLocked/);
  assert.match(scanHtml, /@if \(!row\.done && hasRole\(roleKey\.ScanRun\)\)/);
  assert.match(scanHtml, /<app-night-audit-issue-table mode="scan"/);
  assert.match(issueTable, /this\.mode === 'scan' \? this\.scanColumns/);
});

test('i18n: mọi khoá đợt 3 dùng trong mã có ở CẢ vi và en; câu SRS của hộp xác nhận nguyên văn', () => {
  const used = new Set();
  for (const text of [setPage, setHtml, setConfirm, setConfirmHtml, scanPage, scanHtml, read('set-date', 'night-audit-set-date.util.ts'), read('scan', 'night-audit-scan.util.ts')]) {
    for (const m of text.matchAll(/'night-audit\.((?:setDate|setDateConfirm|scan)\.[A-Za-z]+)'/g)) used.add(m[1]);
  }
  assert.ok(used.size > 30, `thấy ${used.size} khoá`);
  const get = (obj, key) => key.split('.').reduce((o, k) => o?.[k], obj);
  for (const k of used) {
    assert.equal(typeof get(vi, k), 'string', `vi thiếu ${k}`);
    assert.equal(typeof get(en, k), 'string', `en thiếu ${k}`);
  }
  assert.equal(vi.setDateConfirm.question, 'Sửa ngày hệ thống từ {{from}} sang {{to}}? Mọi form đang mở ở ngày cũ sẽ phải tải lại.');
  assert.equal(vi.setDateConfirm.reasonRequired, 'Vui lòng nhập lý do sửa ngày hệ thống.');
});

test('A-138 (3): đổi bộ lọc / trang TRONG LÚC chạy không làm kẹt «đang chạy» — phản hồi của lượt chạy vẫn được nhận (bộ đếm riêng runSeq); lượt đọc cũ bị bỏ khi kết quả mới tới', () => {
  const startRun = method(scanPage, "private startRun\\(call: ReturnType<NightAuditService\\['scan'\\]>\\): void", false, ['call']);
  const loadIssues = method(scanPage, 'loadIssues\\(\\): void');
  const applyResult = method(scanPage, 'private applyResult\\(dto: NightAuditScanResultDTO\\): void', false, ['dto']);
  let emitRun;
  const pending = [];
  const s = {
    seq: 5, runSeq: 0, destroyed: false, running: false, result: { scanRunId: 'old' }, issues: [], issueTotal: 0, issuesBusy: false, expired: false, pageIndex: 1, pageSize: 50, viewDate: null, viewLevel: null,
    roleContext: { currentDepartment: 3 }, cdr: { markForCheck() {} }, translate: { instant: (k) => k }, gSnack: { error() {} },
    responseAdapter: { mutation: (r) => ({ ok: r.status === true, message: r.message }), payload: (r) => r.data },
    service: { scanIssues: () => ({ subscribe: (o) => { pending.push(o); return { unsubscribe() {} }; } }) },
    applyResult(dto) { applyResult.call(this, dto); }, dropExpired() { this.result = null; this.expired = true; },
  };
  s.loadIssues = function () { loadIssues.call(this); };
  startRun.call(s, { subscribe: (o) => { emitRun = o.next; return { unsubscribe() {} }; } });
  assert.equal(s.running, true);
  s.loadIssues();   // người dùng đổi bộ lọc khi đang chạy
  emitRun({ status: true, data: { scanRunId: 'new', issues: [{ id: 1 }], issueTotal: 1 } });
  assert.equal(s.running, false, 'không kẹt «đang chạy»');
  assert.equal(s.result.scanRunId, 'new');
  pending[0].next({ status: true, data: { items: [{ id: 'cũ' }], total: 9 } });   // trang của kết quả CŨ tới muộn
  assert.equal(s.issueTotal, 1, 'trang của lượt cũ bị bỏ');
  assert.match(scanPage, /private runSeq = 0;/);
  assert.match(readFileSync(join(DIR, 'scan', 'night-audit-scan.component.ts'), 'utf8'), /\*\/\r?\n  private startRun\(/, 'startRun có chú thích /** … */ (method-docs)');
});

test('review (10): lượt hết hạn ⇒ bỏ kết quả, hiện «hãy chạy lại», Xuất khoá — đọc trang / chạy lại ngày / xuất đều nhận mã SCAN_RUN_EXPIRED', () => {
  const loadIssues = method(scanPage, 'loadIssues\\(\\): void');
  const drop = method(scanPage, 'private dropExpired\\(\\): void');
  let next;
  const s = {
    seq: 0, destroyed: false, result: { scanRunId: 'r1' }, issues: [{}], issueTotal: 5, issuesBusy: false, expired: false, pageIndex: 1, pageSize: 50, viewDate: null, viewLevel: null,
    roleContext: { currentDepartment: 3 }, cdr: { markForCheck() {} }, translate: { instant: (k) => k }, gSnack: { error: () => { throw new Error('không được báo lỗi chung'); } },
    responseAdapter: { mutation: (r) => ({ ok: r.status === true, message: r.message }), payload: (r) => r.data },
    service: { scanIssues: () => ({ subscribe: (o) => { next = o.next; return { unsubscribe() {} }; } }) },
  };
  s.dropExpired = function () { drop.call(this); };
  loadIssues.call(s);
  next({ status: false, message: 'Kết quả rà soát đã hết hạn', data: { resultCode: 'SCAN_RUN_EXPIRED' } });
  assert.equal(s.result, null);
  assert.equal(s.expired, true);
  assert.equal(sc.scanExportLocked(s.result, false), true);
  assert.match(scanHtml, /@if \(expired\) \{[\s\S]*?'night-audit\.scan\.expired'/);
  assert.match(scanPage, /if \(saved\.code === NIGHT_AUDIT_SCAN_EXPIRED\) this\.dropExpired\(\);/);
  assert.equal(typeof vi.scan.expired, 'string');
  assert.equal(typeof en.scan.expired, 'string');
});

test('A-138 (4): dải trạng thái Sửa ngày đọc getter bandOk / bandIcon (không đọc cờ can*Date ở template)', () => {
  assert.doesNotMatch(setHtml, /preview\.canSetDate/);
  assert.match(setHtml, /\[class\.g-status-band--ok\]="bandOk"/);
  const ok = method(setPage, 'get bandOk\\(\\): boolean');
  assert.equal(ok.call({ preview: { canSetDate: true } }), true);
  assert.equal(ok.call({ preview: null }), false);
});

test('hộp Mở lại / Sửa ngày: mọi mã kiểm GATE-06 mà máy chủ trả đều có tên đọc được (vi + en) — thiếu là bảng «Điều kiện» hiện mã thô', () => {
  const app = join(APP, '..', '..', '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application');
  const cs = (name) => readFileSync(join(app, name), 'utf8');
  const constant = (text, name) => new RegExp(`const string ${name} = "([A-Z0-9_]+)"`).exec(text)?.[1];
  const codes = new Set([constant(cs('NightAuditRules.cs'), 'CheckSetDateRegistration')]);
  for (const file of readdirSync(app).filter((f) => f.endsWith('Check.cs'))) {
    const text = cs(file);
    for (const m of text.matchAll(/=\s*new\((?:(\w+)\.)?(\w+), [^;]*NightAuditGate\.Reopen\)/g)) {
      codes.add(constant(m[1] ? cs(`${m[1]}.cs`) : text, m[2]) ?? `KHONG_DOC_DUOC:${file}`);
    }
  }
  assert.ok(codes.size >= 8, `thấy ${codes.size} mã`);
  for (const code of codes) for (const [lang, dict] of [['vi', vi], ['en', en]]) assert.equal(typeof dict.checkName[code], 'string', `${lang} thiếu checkName.${code}`);
});

test('ba hộp theo khách sạn: chỉ làm lại khi khách sạn THẬT SỰ đổi — đồng bộ danh mục không xoá ngày đã chọn, không huỷ lượt đang chạy', () => {
  for (const [name, text] of [['reopen', read('reopen', 'night-audit-reopen.component.ts')], ['set-date', setPage], ['scan', scanPage]]) {
    assert.match(text, /if \(change\.kind !== 'account' \|\| sameHotel\(this\.openedHotel as number, this\.roleContext\.currentDepartment\)\) return;/, name);
    assert.match(text, /this\.openedHotel = this\.roleContext\.currentDepartment;/, name);
  }
});
