// =============================================================================
// shift-ux-review.test.mjs — NỐI DÂY phần «dev 2026-12-24 chốt review UX» của MOD-10 Shift + ShiftCashMovement (chỉ FE, không đổi nghiệp vụ):
//   D7  «Tra cứu ca»: ca ĐANG MỞ của người khác, người dùng có ForceClose ⇒ HAI nút hiện thẳng («Báo cáo» + «Đóng cưỡng bức», không menu «…»; thay quyết định Shift #54 «một nút»);
//       liên kết «Ca của bạn còn mở» (?shiftId= = ca của CHÍNH mình) không mở «Tra cứu ca», ở lại «Ca của tôi» (có nút «Đóng ca»).
//   S5c «Đóng cưỡng bức» + «Tham số ca»: [jumpToInvalid]; «Xem chênh lệch» không khoá theo ô số đếm; lỗi ô số đếm ⇒ lõi tô đỏ + nhảy tới ô; bỏ luật «y nguyên ⇒ khoá Lưu» (nút chính không khoá theo form).
//   R12-D (review độc lập 24/12) «Đóng cưỡng bức»: ô số đếm lỗi ⇒ CHỈ ô đó được chạm (ô Lý do đang ẩn không đỏ sẵn khi hiện sau «Xem chênh lệch»).
//   S6  «Nộp quỹ / Chi tiền mặt», «Tham số ca», «Đóng ca»: ô nhập vẽ NGAY khi mở; chỉ phần phụ thuộc API (tiền phải có trong két, bảng phép tính, giá trị tham số) giữ khung chờ cùng cỡ.
//   S1 / S2 / S3 / S4 / S11: không mã ca / mã khoản trên tiêu đề, «Ghi chú ca», tiền đầu ca kiểu Việt, một tên «Tiền phải có trong két», cột «Hành động» hiện nhãn, bảng trong hộp có dense + viền + trackBy, chính tả «Huỷ» / «Xoá».
//   Phần lớn ca chạy THÂN THẬT của phương thức component (lấy từ mã, `this` giả, hàm thuần thật) — đổi luồng / bỏ dòng ⇒ đỏ, không chỉ grep chuỗi (lessons #3).
//   Giới hạn nói thẳng: KHÔNG dựng Angular / gọi BE; hình trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO ngoài cây git: đặt `SHIFT_UX_DIR` (thư mục features/main chứa `shift` và `shift-cash-movement`).
//   Chạy: `node --test scripts/tests/shift-ux-review.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import ts from 'typescript';
import { APP, loadTs } from './_ts-loader.mjs';

const MAIN = process.env.SHIFT_UX_DIR || join(APP, 'features', 'main');
const SHIFT = join(MAIN, 'shift');
const SCM = join(MAIN, 'shift-cash-movement');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (base, ...p) => code(readFileSync(join(base, ...p), 'utf8'));
const json = (base, name) => JSON.parse(readFileSync(join(base, 'i18n', name), 'utf8'));

const { mod: util, cleanup: c1 } = await loadTs(join(SHIFT, 'shift.util.ts'));
after(() => c1());
const asked = { revealed: [] };
Object.assign(globalThis, util, {
  focusFirstInvalid: async (root) => { asked.revealed.push(root); },
});

/** Lấy THÂN THẬT của một phương thức trong mã component, dựng thành hàm chạy với `this` giả. */
function method(text, signature, isAsync = false, params = []) {
  const found = new RegExp(`${signature} \\{\\r?\\n([\\s\\S]*?)\\r?\\n  \\}`).exec(text);
  assert.ok(found, `không thấy phương thức /${signature}/`);
  const js = ts.transpileModule(`${isAsync ? 'async ' : ''}function run(${params.join(', ')}) {\n${found[1]}\n}`, { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  return new Function(`${js}\nreturn run;`)();
}
/** Thân một getter dựng thành hàm (`get name(): T {`). */
const getter = (text, name) => method(text, `get ${name}\\(\\)(?:: [^{]+)?`);
const tr = { instant: (key, params) => (params ? `${key}|${Object.entries(params).map(([k, v]) => `${k}=${v}`).join(',')}` : key) };

// ── D7 ──────────────────────────────────────────────────────────────────────

test('D7: «Tra cứu ca» — HAI nút hiện thẳng: «Báo cáo» (Detail) + «Đóng cưỡng bức» (ForceClose, chỉ ca ĐANG MỞ của người khác); không nút nào vào menu «…»', () => {
  const list = read(SHIFT, 'list', 'shift-list.component.ts');
  const made = [];
  globalThis.rowBtn = (icon, click, opts) => { made.push({ icon, click, ...opts }); return { icon, ...opts }; };
  const actions = getter(list, 'rowActions').call({
    translate: tr, roleKey: { Detail: 'D', ForceClose: 'F' }, roleContext: { accountInfo: { id: 5 } }, openReport() {}, openForceClose() {},
  });
  assert.equal(actions.length, 2);
  assert.deepEqual(made.map((b) => [b.icon, b.role, b.out]), [['description', 'D', true], ['gavel', 'F', true]], 'báo cáo + đóng cưỡng bức, cả hai nằm ngoài menu');
  const show = made[1].show;
  assert.equal(show({ status: util.SHIFT_STATUS?.Open ?? 0, userId: 9 }), true, 'ca đang mở của người khác ⇒ hiện');
  assert.equal(show({ status: 0, userId: 5 }), false, 'ca của chính mình ⇒ không hiện');
  assert.equal(show({ status: 2, userId: 9 }), false, 'ca đã đóng ⇒ không hiện');
  assert.equal(made[0].show, undefined, 'nút Báo cáo hiện ở mọi dòng');
  assert.doesNotMatch(list, /return \[\s*rowBtn\('gavel'[\s\S]*?\];\s*\}\s*return \[/, 'không còn nhánh «một nút»');
});

test('D7: liên kết ?shiftId= = ca của CHÍNH mình ⇒ ở lại «Ca của tôi» (gỡ tham số, không mở «Tra cứu ca»); chưa biết ca của mình thì chờ; ca người khác / ?view= tường minh ⇒ mở như cũ', () => {
  const shell = read(SHIFT, 'shift.component.ts');
  const open = method(shell, 'private openFromAddress\\(viewParam: string \\| null, shiftParam: string \\| null\\): void', false, ['viewParam', 'shiftParam']);
  const checked = method(shell, 'onCurrentChecked\\(ownShiftId: number \\| null\\): void', false, ['ownShiftId']);
  const make = (own) => {
    const calls = [];
    const self = {
      calls, ownShiftId: own, waitingLink: null, payouts: { close() { calls.push('payouts.close'); } }, lookup: { close() { calls.push('lookup.close'); } },
      openPayouts() { calls.push('openPayouts'); }, openLookup(view, id) { calls.push(`openLookup:${view}:${id}`); }, clearAddress() { calls.push('clearAddress'); },
    };
    self.openFromAddress = (v, s) => open.call(self, v, s);
    self.onCurrentChecked = (id) => checked.call(self, id);
    return self;
  };
  // chưa biết ca của mình ⇒ chờ, chưa mở hộp nào
  const waiting = make(undefined);
  open.call(waiting, null, '7');
  assert.deepEqual(waiting.calls, [], 'chờ «Ca của tôi» nạp xong, chưa đóng / mở hộp nào');
  assert.deepEqual(waiting.waitingLink, { view: null, shiftId: '7' });
  waiting.calls.length = 0;
  waiting.onCurrentChecked(7);
  assert.ok(!waiting.calls.some((c) => c.startsWith('openLookup')), 'ca của mình ⇒ KHÔNG mở «Tra cứu ca»');
  assert.ok(waiting.calls.includes('clearAddress'), 'gỡ ?shiftId= khỏi địa chỉ');
  assert.equal(waiting.waitingLink, null);
  // chờ rồi hoá ra là ca người khác / mình không có ca ⇒ mở «Tra cứu ca»
  for (const own of [3, null]) {
    const other = make(undefined);
    open.call(other, null, '7');
    other.calls.length = 0;
    other.onCurrentChecked(own);
    assert.ok(other.calls.includes('openLookup:list:7'), `ca của mình = ${own} ⇒ ca 7 là ca người khác ⇒ mở «Tra cứu ca»`);
  }
  // đã biết ca của mình
  const known = make(7);
  open.call(known, null, '7');
  assert.deepEqual(known.calls.filter((c) => c !== 'payouts.close' && c !== 'lookup.close'), ['clearAddress']);
  const knownOther = make(7);
  open.call(knownOther, null, '9');
  assert.ok(knownOther.calls.includes('openLookup:list:9'));
  const explicit = make(7);
  open.call(explicit, 'list', '7');
  assert.ok(explicit.calls.includes('openLookup:list:7'), '?view=list tường minh thì làm đúng như xin');
  const requests = make(7);
  open.call(requests, 'requests', '7');
  assert.ok(requests.calls.includes('openLookup:requests:7'));
  // không có liên kết sâu ⇒ không chờ
  const plain = make(undefined);
  open.call(plain, null, null);
  assert.equal(plain.waitingLink, null);
  assert.ok(!plain.calls.some((c) => c.startsWith('openLookup')));
});

// ── S5c ─────────────────────────────────────────────────────────────────────

test('S5c: «Đóng cưỡng bức» — «Xem chênh lệch» không khoá theo ô số đếm; ô số đếm lỗi ⇒ lõi tô đỏ + nhảy tới ô, KHÔNG gửi; footer [jumpToInvalid]', async () => {
  const html = read(SHIFT, 'force', 'shift-force-form.component.html');
  assert.match(html, /<g-button icon="visibility" \[disabled\]="!hasRole\(data\.roleKey\.ForceClose\)" \(click\)="view\(\)"/);
  assert.doesNotMatch(html, /form\.get\('countedCash'\)\?\.invalid/);
  assert.match(html, /<g-dialog-footer [^>]*\[jumpToInvalid\]="true" \/>/);
  const ts = read(SHIFT, 'force', 'shift-force-form.component.ts');
  const view = method(ts, 'async view\\(\\): Promise<void>', true);
  const calls = [];
  asked.revealed.length = 0;
  const control = { invalid: true, markAsTouched: () => calls.push('touched') };
  await view.call({
    form: { get: () => control, markAllAsTouched: () => calls.push('ALL-TOUCHED') }, cdr: { detectChanges: () => calls.push('detect') }, host: { nativeElement: 'HOST' }, busy: false,
    service: { forceViewDifference: () => { calls.push('SENT'); return {}; } },
  });
  assert.deepEqual(calls, ['touched', 'detect'], 'tô đỏ CHỈ ô số đếm (không markAllAsTouched), không gửi');
  assert.deepEqual(asked.revealed, ['HOST'], 'nhảy tới ô lỗi đầu bằng lõi');
  // lý do chỉ bắt buộc từ lúc ô lý do được vẽ (sau «Xem») — lỗi luôn nằm ở một ô đang thấy
  assert.match(ts, /forceReason: \[null, \[\(c: AbstractControl\) => \(this\.viewed && cleanText\(c\.value\) === null \? \{ required: true \} : null\)/);
  assert.match(method(ts, 'recount\\(\\): void').toString(), /updateValueAndValidity/);
});

test('R12-D: «Đóng cưỡng bức» — «Xem chênh lệch» khi ô đếm lỗi chỉ chạm ô đếm; ô Lý do (đang ẩn, chỉ bắt buộc sau khi xem) KHÔNG đỏ sẵn khi hiện; không gửi', async () => {
  await import('@angular/compiler');   // @angular/forms (bản biên dịch một phần) cần trình biên dịch JIT khi nạp trong node
  const { FormControl, FormGroup } = await import('@angular/forms');
  const ts = read(SHIFT, 'force', 'shift-force-form.component.ts');
  const view = method(ts, 'async view\\(\\): Promise<void>', true);
  // hai ô THẬT như hộp thật: ô đếm bắt buộc; ô Lý do chỉ bắt buộc khi đã Xem (this.viewed)
  const host = { viewed: null, sent: 0, revealed: 0 };
  const form = new FormGroup({
    countedCash: new FormControl(null, [(c) => (c.value === null || c.value === '' ? { required: true } : null)]),
    forceReason: new FormControl(null, [(c) => (host.viewed && !c.value ? { required: true } : null)]),
  });
  asked.revealed.length = 0;
  await view.call({
    form, busy: false, host: { nativeElement: 'HOST' }, cdr: { detectChanges() { host.revealed++; } },
    service: { forceViewDifference: () => { host.sent++; return {}; } },
  });
  assert.equal(form.controls.countedCash.touched, true, 'ô số đếm được chạm ⇒ lõi tô đỏ');
  assert.equal(form.controls.forceReason.touched, false, 'ô Lý do chưa chạm');
  assert.equal(host.sent, 0, 'không gửi');
  assert.deepEqual(asked.revealed, ['HOST'], 'nhảy tới ô lỗi bằng lõi');
  // sau khi Xem xong ô Lý do hiện + bắt buộc ⇒ chưa gõ gì thì chưa đỏ (chưa chạm); chỉ đỏ khi người dùng chạm / bấm Xác nhận
  host.viewed = { countedCash: 1 };
  form.controls.forceReason.updateValueAndValidity({ emitEvent: false });
  assert.equal(form.controls.forceReason.invalid, true);
  const shown = (c) => c.invalid && (c.touched || c.dirty);
  assert.equal(shown(form.controls.forceReason), false, 'ô Lý do vừa hiện không đỏ sẵn');
  assert.equal(shown(form.controls.countedCash), true, 'ô đếm vẫn đỏ');
});

test('S5c: «Tham số ca» — footer [jumpToInvalid], không còn luật cấp hộp «y nguyên ⇒ khoá Lưu» (Lưu y nguyên: máy chủ trả thành công, không ghi — R-10-06-22)', () => {
  const html = read(SHIFT, 'setting', 'shift-setting-form.component.html');
  const ts = read(SHIFT, 'setting', 'shift-setting-form.component.ts');
  assert.match(html, /<g-dialog-footer [^>]*\[jumpToInvalid\]="true" \/>/);
  assert.doesNotMatch(ts, /unchanged|settingUnchanged/, 'nút chính không khoá theo form');
});

// ── S6 ──────────────────────────────────────────────────────────────────────

test('S6: «Tham số ca» — ô vẽ NGAY khi mở (không thay cả hộp bằng khung chờ), khoá tới khi giá trị về; nạp lỗi ⇒ báo lỗi phía trên', () => {
  const html = read(SHIFT, 'setting', 'shift-setting-form.component.html');
  const ts = read(SHIFT, 'setting', 'shift-setting-form.component.ts');
  assert.doesNotMatch(html, /@if \(state === 'loading'\)|<g-skeleton/, 'không còn khung chờ thay cả hộp');
  const formAt = html.indexOf('<form [formGroup]="form"');
  assert.ok(formAt > 0);
  assert.ok(html.slice(0, formAt).includes("@if (state === 'failed') {"), 'báo lỗi nạp nằm TRÊN form, không bọc form');
  assert.match(html, /<form [^>]*\[attr\.inert\]="saving \|\| state !== 'ready' \? '' : null"/);
  assert.match(ts, /this\.form\.disable\(\{ emitEvent: false \}\);[^\n]*\n\s*this\.load\(\);/, 'mở hộp: ô khoá rồi mới nạp');
  assert.match(method(ts, 'private apply\\(dto: ShiftSettingDTO, form: SettingForm = settingFormOf\\(dto\\)\\): void', false, ['dto', 'form']).toString(), /this\.form\.enable\(\{ emitEvent: false \}\);[\s\S]*this\.form\.reset\(/, 'giá trị về ⇒ mở khoá rồi đổ giá trị');
});

test('S6: «Đóng ca» — ô «Tiền đếm» + dòng chênh lệch vẽ NGAY; chỉ bảng phép tính giữ khung chờ cùng cỡ; nút chính khoá khi phiếu đang nạp', () => {
  const html = read(SHIFT, 'parts', 'shift-close-body.component.html');
  const switchAt = html.indexOf('@switch (phase())');
  const fieldAt = html.indexOf(`<ct-field type="money" [options]="options()['countedCash']"`);
  assert.ok(switchAt > 0 && fieldAt > switchAt);
  const switchBlock = html.slice(switchAt, html.indexOf('<section class="g-fg">', switchAt));
  assert.ok(switchBlock.includes('<g-skeleton') && switchBlock.includes('app-shift-calc-ladder'), 'khung chờ + bảng phép tính nằm trong @switch');
  assert.ok(!switchBlock.includes('ct-field'), 'ô nhập không nằm trong @switch của pha nạp');
  assert.match(read(SHIFT, 'close', 'shift-close-form.component.html'), /<g-dialog-footer [^>]*\[loading\]="sheetState === 'loading'"[^>]*\[jumpToInvalid\]="true"/);
});

test('S6: «Nộp quỹ / Chi tiền mặt» — ô vẽ NGAY; chỉ dòng «Tiền phải có trong két» + «Còn lại sau…» giữ khung chờ cùng cỡ khi người dùng đọc được phiếu; nạp lỗi ⇒ báo lỗi phía trên', () => {
  const html = read(SCM, 'add', 'shift-cash-movement-add-form.component.html');
  const ts = read(SCM, 'add', 'shift-cash-movement-add-form.component.ts');
  assert.doesNotMatch(html, /@if \(state === 'loading'\) \{\s*<g-skeleton \[rows\]="4"/, 'không còn khung chờ thay cả hộp');
  assert.ok(html.indexOf("@if (state === 'failed')") < html.indexOf('<form [formGroup]="form"'), 'báo lỗi nằm TRÊN form');
  assert.equal((html.match(/@else if \(drawerPending\) \{/g) ?? []).length, 2, 'hai chỗ giữ khung chờ: dòng tiền trong két + dòng «Còn lại»');
  assert.match(html, /<form [^>]*\[attr\.inert\]="saving \|\| state !== 'ready' \? '' : null"/);
  const one = /get drawerPending\(\): boolean \{ return ([^;]+); \}/.exec(ts);
  assert.ok(one, 'không thấy get drawerPending');
  const pending = new Function(`return function () { return ${one[1]}; };`)();
  assert.equal(pending.call({ state: 'loading', data: { showDrawer: true }, drawer: null }), true);
  assert.equal(pending.call({ state: 'loading', data: { showDrawer: false }, drawer: null }), false, 'không đọc được phiếu ⇒ không giữ chỗ cho dòng sẽ không hiện');
  assert.equal(pending.call({ state: 'ready', data: { showDrawer: true }, drawer: null }), false);
  assert.equal(pending.call({ state: 'loading', data: { showDrawer: true }, drawer: { expected: 1, opening: 1 } }), false, 'nạp lại: giữ số cũ, không nháy khung chờ');
});

// ── S1 / S2 / S3 / S4 ───────────────────────────────────────────────────────

test('S1d: tiêu đề gọi tên ca «của <tên>, mở <giờ ngày>» (thiếu thì tiêu đề không tên), không mã ca / mã yêu cầu; hộp Chi tiết khoản không còn dòng «Mã khoản»', () => {
  const dto = { id: 41, userId: 3, userObject: { displayName: 'Lan' }, businessDate: '2026-12-23T00:00:00', openedAt: '2026-12-24T07:30:00' };
  const force = getter(read(SHIFT, 'force', 'shift-force-form.component.ts'), 'titleText');
  assert.equal(force.call({ translate: tr, data: { dto } }), 'shift.modal-force|user=Lan,at=23/12/2026 07:30');
  assert.equal(force.call({ translate: tr, data: { dto: { ...dto, userObject: null } } }), 'shift.modal-force-plain');
  const report = getter(read(SHIFT, 'report', 'shift-report.component.ts'), 'titleText');
  assert.equal(report.call({ translate: tr, report: null, data: { dto } }), 'shift.report.title|user=Lan,at=23/12/2026 07:30');
  assert.equal(report.call({ translate: tr, report: { shift: { ...dto, userObject: null } }, data: { dto } }), 'shift.report.titlePlain');
  const req = { id: 9, shiftId: 41, createdUserObject: { displayName: 'Lan' }, openedBusinessDate: '2026-12-23T00:00:00', openedAt: '2026-12-24T07:30:00' };
  const detail = getter(read(SHIFT, 'close-request', 'shift-close-request-detail.component.ts'), 'titleText');
  assert.equal(detail.call({ translate: tr, data: { dto: req } }), 'shift.request.title|user=Lan,at=23/12/2026 07:30');
  assert.equal(detail.call({ translate: tr, data: { dto: null } }), 'shift.request.titlePlain');
  const one = getter(read(SHIFT, 'close-request', 'shift-close-request.component.ts'), 'oneShiftLabel');
  assert.equal(one.call({ translate: tr, listData: [req] }), 'shift.oneShift|user=Lan,at=23/12/2026 07:30');
  assert.equal(one.call({ translate: tr, listData: [] }), 'shift.oneShiftPlain');
  const vi = json(SHIFT, 'vi.json').shift;
  const en = json(SHIFT, 'en.json').shift;
  for (const bundle of [vi, en]) {
    for (const key of ['modal-force', 'oneShift']) assert.doesNotMatch(bundle[key], /\{\{\s*id\s*\}\}/, key);
    assert.doesNotMatch(bundle.request.title, /\{\{\s*(id|shift)\s*\}\}/);
    assert.doesNotMatch(bundle.report.title, /\{\{\s*id\s*\}\}/);
    assert.doesNotMatch(bundle.note.approve.message + bundle.note.reject.message, /\{\{\s*id\s*\}\}/);
  }
  assert.equal(vi['modal-force'], 'Đóng cưỡng bức ca của {{user}}, mở {{at}}');
  assert.equal(vi.request.title, 'Yêu cầu đóng ca của {{user}}, mở {{at}}');
  const detailTs = read(SCM, 'detail', 'shift-cash-movement-detail.component.ts');
  assert.doesNotMatch(detailTs, /row\('id'/, 'không dòng «Mã khoản»');
  assert.equal(json(SCM, 'vi.json')['shift-cash-movement'].marks, 'Ghi chú ca');
  assert.equal(json(SCM, 'vi.json')['shift-cash-movement'].columns.marks, 'Ghi chú ca');
});

test('S2: «Tiền đầu ca hiện tại» viết kiểu Việt (formatMoneyVi, không số trần 500000)', () => {
  const ts = read(SHIFT, 'edit-opening', 'shift-edit-opening-form.component.ts');
  assert.match(ts, /get currentOpeningText\(\): string \{ return formatMoneyVi\(this\.data\.currentOpeningCash, \{ maxDecimals: 0 \}\); \}/);
  assert.match(read(SHIFT, 'edit-opening', 'shift-edit-opening-form.component.html'), /'shift\.currentOpening' \| translate: \{ cash: currentOpeningText \}/);
});

test('S3: MỘT tên «Tiền phải có trong két» cho số tiền trong két; cột nút ghi «Hành động» (nhãn hiện)', () => {
  const flat = (o) => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? flat(v).map(([p, x]) => [`${k}.${p}`, x]) : [[k, v]]));
  const vi = json(SHIFT, 'vi.json').shift;
  for (const [key, value] of flat(vi).filter(([k]) => /(^|\.)expectedCash$|^calc\.expected$/.test(k))) assert.equal(value, 'Tiền phải có trong két', key);
  assert.equal(json(SCM, 'vi.json')['shift-cash-movement'].form.drawer, 'Tiền phải có trong két');
  for (const [key, value] of flat(vi)) assert.doesNotMatch(String(value), /Tiền mặt phải có|Tiền trong két phải có|Trong két phải có/, key);
  const block = read(SHIFT, 'parts', 'shift-activity-block.component.ts');
  assert.match(block, /\{ key: 'action', label: 'base\.action', width: '96px', align: 'end' \}/);
  assert.doesNotMatch(block, /key: 'action'[^}]*hideLabel/);
});

test('S4: mọi bảng trong hộp báo cáo ca / khối chênh lệch dùng dense + viền mảnh + trackBy', () => {
  for (const [rel, expected] of [[['report', 'shift-report.component.html'], 8], [['difference-panel', 'shift-difference-panel.component.html'], 2]]) {
    const html = read(SHIFT, ...rel);
    const tables = html.match(/<g-simple-table\b[^>]*>/g) ?? [];
    assert.equal(tables.length, expected, rel.join('/'));
    for (const tag of tables) assert.match(tag, /\bdense\b[^>]*class="pms-table-bordered"[^>]*\[trackBy\]="trackRow"/, tag);
  }
  assert.match(read(SHIFT, 'report', 'shift-report.component.ts'), /readonly trackRow = trackReportRow;/);
  assert.match(read(SHIFT, 'difference-panel', 'shift-difference-panel.component.ts'), /readonly trackRow = trackReportRow;/);
});

test('S11: chính tả «Huỷ» / «Xoá» trong chữ hiển thị của Shift + ShiftCashMovement (vi)', () => {
  const walk = (o) => Object.values(o).flatMap((v) => (v && typeof v === 'object' ? walk(v) : [String(v)]));
  for (const base of [SHIFT, SCM]) for (const value of walk(json(base, 'vi.json'))) assert.doesNotMatch(value, /Hủy|hủy|Xóa|xóa/, value);
  assert.equal(json(SHIFT, 'vi.json').shift.emptyClear, 'Xoá bộ lọc');
});
