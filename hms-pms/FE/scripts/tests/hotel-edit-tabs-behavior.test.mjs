// =============================================================================
// hotel-edit-tabs-behavior.test.mjs — hộp khách sạn dạng TAB DỌC (ui-design.md §11): mỗi lúc chỉ một nhóm hiện, nên mọi câu báo phải kéo người dùng tới đúng nhóm.
//   Chạy THẬT nguyên văn các hàm của `HotelEditComponent` (trích từ tệp nguồn, biên dịch, thay phụ thuộc giả): lỗi trùng của máy chủ, câu chặn Ngừng sử dụng, ảnh logo sai loại sau khi form được đổ im lặng.
//   Đột biến: HOTEL_EDIT_DIR trỏ tới bản sao thư mục `features/main/hotel`.
// =============================================================================
import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { join } from 'node:path';
import ts from 'typescript';
import { APP, ROOT, extractExportedFunctions, loadTs } from './_ts-loader.mjs';

const DIR = process.env.HOTEL_EDIT_DIR || join(APP, 'features', 'main', 'hotel');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8').replace(/\r\n/g, '\n');
const PLATFORM = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit, 'platform');
const { Subject, catchError, firstValueFrom, map, of, throwError } = createRequire(join(ROOT, 'package.json'))('rxjs');
const PNG = 'data:image/png;base64,iVBORw0KGgo=';
const GIF = 'data:image/gif;base64,R0lGODlhAQABAAAAACw=';

let FormControl; let FormGroup; let util; let groups;
const cleanups = [];
before(async () => {
  await import('@angular/compiler');
  ({ FormControl, FormGroup } = await import('@angular/forms'));
  const u = await loadTs(join(DIR, 'hotel-payload.util.ts'));
  const g = await loadTs(join(DIR, 'parts', 'hotel-groups.ts'), { stubs: { '@angular/forms': 'export const Validators = {};' } });
  util = u.mod; groups = g.mod;
  cleanups.push(u.cleanup, g.cleanup);
});
after(() => cleanups.forEach((c) => c()));

/** Lớp chạy được gồm đúng các thành viên nêu tên của `HotelEditComponent` (hoặc của lớp trong `source`). */
function harness(names, deps, source = raw('edit', 'hotel-edit.component.ts')) {
  const parts = names.map((name) => {
    const found = new RegExp(`^  (?:private |protected |override |async )*${name}\\([^\\n]*\\{\\n[\\s\\S]*?^  \\}$`, 'm').exec(source)?.[0];
    assert.ok(found, `không trích được ${name}`);
    return found.replace(/^ {2}override /, '  ');
  });
  const js = ts.transpileModule(`class Harness {\n${parts.join('\n\n')}\n}`, { compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.ESNext } }).outputText;
  return new Function(...Object.keys(deps), `${js}\nreturn Harness;`)(...Object.values(deps));
}

const cdr = { markForCheck() {}, detectChanges() {} };

/** Hộp đang Sửa khách sạn `dto`, người dùng đang ở nhóm `group`; `reply` = phong bì máy chủ trả khi Lưu. */
function saving({ dto = { id: 1, status: true, channelSyncEnabled: false }, status = true, group = 'company', reply }) {
  const Harness = harness(['submit'], {
    firstValueFrom, map, groupOfField: groups.groupOfField, editStamp: () => null, isStaleReply: () => false, buildEditPayload: () => ({}), buildCreatePayload: () => ({}),
    HOTEL_FIELD_CONFIRM_WARNINGS: 'ConfirmWarnings', HOTEL_FIELD_CONFIRM_DEACTIVATE: 'ConfirmDeactivate',
  });
  const calls = [];
  const box = Object.assign(new Harness(), {
    cdr, group, statusBlockedMsg: '', recordId: 1, data: { dto }, form: new FormGroup({ status: new FormControl(status) }), translate: { instant: (k) => k },
    responseAdapter: { mutation: (r) => ({ ok: r.status, field: r.field, message: r.message }) }, syncAfterKeptOpen() {},
    service: { editHotel: () => { calls.push('Edit'); return of(reply); }, createHotel: () => { calls.push('CreateHotel'); return of(reply); } },
  });
  return { box, calls };
}

test('máy chủ báo trùng Mã / Tên khi đang ở nhóm khác ⇒ mở nhóm chứa ô đó (lỗi theo ô không có thông báo nổi)', async () => {
  for (const isEdit of [true, false]) for (const field of ['Code', 'Name', 'taxCode']) {
    const { box } = saving({ reply: { status: false, field, message: 'Đã tồn tại' } });
    assert.equal((await box.submit(isEdit)).field, field, 'phong bì vẫn trả về để luồng lưu đặt lỗi dưới ô');
    assert.equal(box.group, 'general', `${isEdit ? 'Sửa' : 'Thêm'} · ${field}`);
  }
});

test('lỗi của ô thuộc nhóm khác ⇒ đúng nhóm đó; ô lạ hoặc lưu thành công ⇒ đứng yên', async () => {
  const at = async (reply) => { const { box } = saving({ reply }); await box.submit(true); return box.group; };
  assert.equal(await at({ status: false, field: 'GateRunTimeoutSeconds', message: 'x' }), 'dayClose');
  assert.equal(await at({ status: false, field: 'KhongCo', message: 'x' }), 'company');
  assert.equal(await at({ status: true }), 'company');
});

test('Ngừng sử dụng khi kênh bán còn bật, đang ở nhóm khác ⇒ mở nhóm có công tắc và câu báo, không gọi API', async () => {
  const { box, calls } = saving({ dto: { id: 1, status: true, channelSyncEnabled: true }, status: false });
  assert.equal(await box.submit(true), null);
  assert.deepEqual([box.group, box.statusBlockedMsg, box.form.get('status').value, calls.length], ['general', 'hotel.deactivateBlockedChannel', true, 0]);
});

/** Hộp có ô logo, form được đổ IM LẶNG như lõi (`patchDtoOnce`). */
function logoBox(saved) {
  const Harness = harness(['rejectUnsupportedLogo', 'applyDto', 'afterResetForNext'], { isSupportedLogoImage: util.isSupportedLogoImage, takeUntilDestroyed: () => (source) => source });
  const picker = { error: '' };
  const form = new FormGroup({ logoImage: new FormControl(null) });
  const box = Object.assign(new Harness(), {
    cdr, form, acceptedLogo: null, data: { dto: { logoImage: saved } }, channelForm: new FormGroup({}), formTabs: () => ({ logoPicker: () => picker }), refreshTitle() {}, syncChannelLock() {}, loadDepartments() {},
    setFormFromDto() { form.patchValue({ logoImage: this.data.dto.logoImage }, { emitEvent: false }); },
  });
  box.rejectUnsupportedLogo();
  box.applyDto();
  return { box, picker, logo: form.get('logoImage') };
}

test('khách sạn đã có logo, chọn nhầm ảnh GIF ⇒ ô quay về logo đang lưu (không thành trống rồi bị xoá khi Lưu)', () => {
  const { logo, picker } = logoBox(PNG);
  logo.setValue(GIF);
  assert.equal(logo.value, PNG);
  assert.equal(picker.error, 'hotel.logoImageType');
});

test('bỏ logo rồi chọn nhầm ảnh ⇒ vẫn trống; thêm khách sạn kế tiếp không dính logo của khách sạn trước', () => {
  const { box, logo } = logoBox(PNG);
  logo.setValue(null);
  logo.setValue(GIF);
  assert.equal(logo.value, null);
  logo.setValue(PNG);
  logo.reset(null, { emitEvent: false });
  box.afterResetForNext();
  logo.setValue(GIF);
  assert.equal(logo.value, null);
});

test('«Lưu và thêm mới» xong, chưa gõ gì ⇒ hai ô giờ không bị tính là đã sửa (không hỏi «Bỏ thay đổi chưa lưu?» khi Đóng)', () => {
  // Chạy `onPick` thật của ct-time: ô giờ vừa bị xoá trống thì Material báo lại «không có giờ» và ct-time so với giá trị form vừa ghi.
  const CtTime = harness(['onPick'], {}, readFileSync(join(PLATFORM, 'ui', 'forms', 'ct-time', 'ct-time.component.ts'), 'utf8').replace(/\r\n/g, '\n'));
  const source = raw('edit', 'hotel-edit.component.ts');
  for (const name of ['settingCheckInTime', 'settingCheckOutTime']) {
    const literal = new RegExp(`^ +${name}: \\[(null|'[^']*'),`, 'm').exec(source)?.[1];
    assert.ok(literal, `không thấy giá trị ban đầu của ${name}`);
    const control = new FormControl(literal === 'null' ? null : literal.slice(1, -1));
    const form = new FormGroup({ [name]: control });
    const opened = form.getRawValue();
    const field = Object.assign(new CtTime(), {
      ngModel: control.value, setBad() {}, inputText: () => '', change: { emit() {} },
      emitModelChange(v) { this.ngModel = v; control.markAsDirty(); control.setValue(v, { emitModelToViewChange: false }); },
    });
    control.registerOnChange((v) => { field.ngModel = v; });
    field.onPick(new Date(2026, 11, 28, 14, 0));
    assert.deepEqual([control.value, form.dirty], ['14:00', true], `${name}: người dùng chọn giờ`);
    form.reset(opened);
    field.onPick(null);
    assert.deepEqual([form.dirty, !control.value], [false, true], name);
  }
});

test('Lưu khi còn ô sai ở nhóm khác ⇒ mở nhóm chứa ô đó và vẽ ngay, trước khi lõi đưa con trỏ tới; ô lạ ⇒ đứng yên', () => {
  // Hàm tìm phần của lõi lấy nguyên văn.
  const js = ts.transpileModule(extractExportedFunctions(join(PLATFORM, 'ui', 'form-sections', 'form-sections.logic.ts'), ['sectionIdOfElement']), { compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.ESNext } }).outputText;
  const sectionIdOfElement = new Function(`${js.replace(/^export /gm, '')}\nreturn sectionIdOfElement;`)();
  const Harness = harness(['beforeFocusInvalid'], { sectionIdOfElement, HOTEL_GROUPS: groups.HOTEL_GROUPS, groupOfField: groups.groupOfField });
  const jump = (info) => { const drawn = []; const box = Object.assign(new Harness(), { group: 'general', cdr: { detectChanges() { drawn.push(box.group); } } }); box.beforeFocusInvalid(info); return [box.group, drawn]; };
  const node = (section, parentElement = null) => ({ id: '', parentElement, getAttribute: (name) => (name === 'data-g-section' ? section : null) });
  assert.deepEqual(jump({ element: node(null, node('dayClose')), path: 'code' }), ['dayClose', ['dayClose']], 'theo phần tử trước');
  assert.deepEqual(jump({ element: null, path: 'companyName' }), ['company', ['company']], 'không có phần tử thì theo tên ô');
  assert.deepEqual(jump({ element: node('phan-la'), path: 'khongCo.x' }), ['general', []]);
});

/** Hộp Thêm có ô «Đơn vị / Mã» và ô Tên; mỗi lượt tra đơn vị là một luồng do test phát. */
function departmentBox({ isCreate = true, name = null } = {}) {
  const Harness = harness(['loadDepartments', 'onDepartmentPicked', 'fillNameFromDepartment', 'get selectedCode', 'afterResetForNext'], { map, catchError, of, trimmed: util.trimmed });
  const asked = [];
  const box = Object.assign(new Harness(), {
    cdr, isCreate, recordId: 7, form: new FormGroup({ code: new FormControl(null), name: new FormControl(name) }), responseAdapter: { payload: (r) => r?.data ?? null },
    service: { searchDepartments: (key, hotelId) => { const reply = new Subject(); asked.push({ key, hotelId, reply }); return reply; } },
  });
  const answer = (at, ...codes) => asked[at].reply.next({ data: codes.map((code) => ({ code, name: `Đơn vị ${code}` })) });
  return { box, asked, answer, name: () => box.form.get('name').value };
}

test('chọn đơn vị A rồi đổi nhanh sang B: câu trả lời của A về sau không điền nhầm Tên', () => {
  const { box, answer, name } = departmentBox();
  box.onDepartmentPicked('KS01');
  box.onDepartmentPicked('KS02');
  answer(1, 'KS02');
  assert.equal(name(), 'Đơn vị KS02');
  answer(0, 'KS01');
  assert.deepEqual([box.selectedCode, name()], ['KS02', 'Đơn vị KS02']);

  const late = departmentBox();
  late.box.onDepartmentPicked('KS01');
  late.box.onDepartmentPicked('KS02');
  late.answer(0, 'KS01');
  assert.equal(late.name(), null, 'A về trước B cũng không điền');
  late.box.onDepartmentPicked(null);
  late.answer(1, 'KS02');
  assert.equal(late.name(), null, 'đã bỏ chọn thì thôi');
});

test('chọn một đơn vị ⇒ điền sẵn Tên; Tên đã có của khách sạn đang Sửa thì giữ', () => {
  const add = departmentBox();
  add.box.onDepartmentPicked(' KS01 ');
  add.answer(0, 'ks01');
  assert.equal(add.name(), 'Đơn vị ks01', 'so mã không phân biệt hoa thường');
  const editing = departmentBox({ isCreate: false, name: 'Tên cũ' });
  editing.box.onDepartmentPicked('KS02');
  editing.answer(0, 'KS02');
  assert.deepEqual([editing.name(), editing.asked[0].hotelId], ['Tên cũ', 7]);
});

test('«Lưu và thêm mới» ⇒ về nhóm đầu và hỏi lại danh sách đơn vị (đơn vị vừa dùng không còn trong ô chọn); tra lỗi ⇒ danh sách trống', () => {
  const { box, asked, answer } = departmentBox();
  let shown;
  const open = () => { box.departmentInitial$.subscribe((list) => { shown = list.map((x) => x.code); }); };   // như ô chọn của lõi: danh sách ban đầu đổi thì nghe luồng mới
  box.loadDepartments();
  const before = box.departmentInitial$;
  open();
  answer(0, 'KS01', 'KS02');
  assert.deepEqual(shown, ['KS01', 'KS02']);
  box.group = 'hours';
  box.afterResetForNext();
  assert.notEqual(box.departmentInitial$, before, 'phải là luồng mới thì ô chọn mới nghe lại');
  open();
  answer(1, 'KS02');
  assert.deepEqual([shown, box.group, asked.map((a) => [a.key, a.hotelId])], [['KS02'], 'general', [['', null], ['', null]]]);
  box.service.searchDepartments = () => throwError(() => new Error('mất mạng'));
  box.loadDepartments();
  open();
  assert.deepEqual(shown, []);
});

test('khách sạn đang ngừng sử dụng ⇒ câu nhắc ở đầu hộp, còn tới khi LƯU bật lại (gạt công tắc chưa đủ); hộp Thêm không có', () => {
  const box = Object.assign(new (harness(['get channelInactive'], {}))(), { isCreate: false, data: { dto: { status: false } }, form: new FormGroup({ status: new FormControl(false) }) });
  assert.equal(box.channelInactive, true);
  box.form.get('status').setValue(true);
  assert.equal(box.channelInactive, true, 'mới gạt công tắc, chưa lưu');
  box.data.dto = { status: true };
  assert.equal(box.channelInactive, false);
  assert.equal(Object.assign(box, { isCreate: true, data: { dto: { status: false } } }).channelInactive, false);

  const html = raw('parts', 'hotel-form-tabs.component.html').replace(/<!--[\s\S]*?-->/g, '');
  const note = /^@if \(channelInactive\(\)\) \{\s*<div class="g-note g-note--warn[^"]*">[\s\S]*?'hotel\.note\.hotelOff' \| translate[\s\S]*?\n\}\n<div class="hft"/.exec(html.trimStart());
  assert.ok(note, 'câu nhắc đứng trên cột tab nên nhóm nào cũng thấy');
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(raw('i18n', `${lang}.json`)).hotel.note.hotelOff, lang);
});

test('nhóm đang chọn KHÔNG tự đặt visibility: visible — lõi ẩn thân hộp bằng visibility lúc chờ dữ liệu, đặt vậy thì lộ ô trống', () => {
  const css = raw('parts', 'hotel-form-tabs.component.scss').replace(/\/\*[\s\S]*?\*\//g, '').replace(/\/\/.*$/gm, '');
  assert.doesNotMatch(css, /visibility:\s*visible/);
  assert.match(css, /\.hft__panel\.is-shown \{ visibility: inherit; \}/);
});
