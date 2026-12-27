// =============================================================================
// complaint-wiring.test.mjs — canh NỐI DÂY của module Khiếu nại (#41 lượt FE): service ⇔ ComplaintController (23 endpoint, trừ hai đường dẫn màn không còn gọi; ghi qua mutation pipe), danh sách / hộp Ghi theo bản mẫu dev chốt 2026-12-11, thân lệnh ⇔ Command BE (ĐỦ trường — lessons #13),
//   DTO FE ⇔ DTO BE, khoá lọc ở tiêu đề cột ⇔ ComplaintSearchPagedCommand (lessons #23), chip «Chưa xử lý xong» chọn sẵn (decisions #17), MỌI lệnh ghi đi qua RequestIntent (lessons #22) + mustStop sau await
//   (lessons #25), quyền FE ⇔ [AuthorizePermission] của controller, route `complaint`, i18n vi / en cùng khoá + đủ khoá tĩnh mã dùng, KHÔNG Excel / xoá / hàng loạt (DEV CHỐT 5), không SCSS riêng.
//   Giới hạn nói thẳng: đọc chuỗi mã nguồn, KHÔNG dựng component / gọi BE. Đột biến thử trên BẢN SAO: `COMPLAINT_FE_DIR` (thư mục module), `COMPLAINT_ROUTES` (tệp route).
//   Chạy: `node --test scripts/tests/complaint-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.COMPLAINT_FE_DIR || join(APP, 'features', 'main', 'complaint');
const ROUTES_FILE = process.env.COMPLAINT_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const walk = (dir) => readdirSync(dir).flatMap((n) => (statSync(join(dir, n)).isDirectory() ? walk(join(dir, n)) : [join(dir, n)]));
const lower = (s) => s.charAt(0).toLowerCase() + s.slice(1);
/** Thuộc tính public của một lớp C# (kể cả lớp cha trong cùng thư mục Command). */
const props = (cs) => [...cs.matchAll(/public [\w<>?\[\], ]+ (\w+) \{ get; set; \}/g)].map((m) => lower(m[1]));
const command = (name) => {
  const text = raw(BE, 'Application', 'Command', `${name}.cs`);
  const base = /class \w+ : ((?!Base)\w+Command)\b/.exec(text)?.[1];   // lớp cha của LÕI (BaseSearchPagedCommand — phân trang / sắp) không nằm ở thư mục này
  return [...new Set([...props(text), ...(base ? command(base) : [])])].sort();
};
const dto = (name) => props(raw(BE, 'Application', 'DTO', `${name}.cs`)).sort();
const files = () => walk(DIR).filter((f) => /\.(ts|html)$/.test(f));
const model = () => raw(DIR, 'complaint.model.ts');
/** Trường của một interface TS (gộp interface cha cùng tệp qua `extends`). */
const ifaceFields = (text, iface) => {
  const m = new RegExp(`interface ${iface}(?: extends (\\w+))? \\{([^}]*)\\}`).exec(text);
  assert.ok(m, `có interface ${iface}`);
  const own = [...m[2].matchAll(/^\s*(\w+)\??:/gm)].map((x) => x[1]);
  return [...new Set([...own, ...(m[1] ? ifaceFields(text, m[1]) : [])])].sort();
};

test('Service: mọi đường dẫn có thật ở ComplaintController (trừ Summary, SearchReservations — còn ở máy chủ, màn không gọi); lệnh ghi qua applyMutationPipe, đọc qua applyDefaultPipe', () => {
  const svc = code(raw(DIR, 'complaint.service.ts'));
  const paths = [...new Set([...svc.matchAll(/this\.url \+ '\/(\w+)'|`\$\{this\.url\}\/(\w+)/g)].map((m) => m[1] || m[2]))];
  const be = raw(BE, 'Controllers', 'ComplaintController.cs');
  const routes = [...be.matchAll(/\[Http(?:Get|Post)\("(\w+)/g)].map((m) => m[1]);
  assert.equal(routes.length, 23, 'controller có 23 endpoint');
  const unused = ['Summary', 'SearchReservations'];   // đổi 2026-12-11: bỏ ba thẻ đếm; ô đơn gộp dùng ReservationOptions
  for (const r of routes) assert.equal(paths.includes(r), !unused.includes(r), `${r}: FE gọi đúng tập đường dẫn`);
  for (const p of paths) assert.ok(routes.includes(p), `BE có ${p}`);
  for (const post of [...be.matchAll(/\[HttpPost\("(\w+)"\)\]/g)].map((m) => m[1])) {
    const at = svc.indexOf(`'/${post}'`);
    assert.ok(at > 0 && svc.lastIndexOf('applyMutationPipe', at) > svc.lastIndexOf('applyDefaultPipe', at), `${post} qua applyMutationPipe`);
  }
});

test('Thân lệnh FE ⇔ Command BE: ĐÚNG và ĐỦ trường (lessons #13)', () => {
  const m = model();
  const pairs = {
    CreateComplaintPayload: 'CreateComplaintCommand', EditComplaintPayload: 'EditComplaintCommand', AssignComplaintPayload: 'AssignComplaintCommand', ComplaintStatePayload: 'ComplaintStateCommand',
    ResolveComplaintPayload: 'ResolveComplaintCommand', ReopenComplaintPayload: 'ReopenComplaintCommand', CompensateComplaintPayload: 'CompensateComplaintCommand',
    LinkComplaintTransactionPayload: 'LinkComplaintTransactionCommand', UnlinkComplaintTransactionPayload: 'UnlinkComplaintTransactionCommand',
  };
  for (const [fe, be] of Object.entries(pairs)) assert.deepEqual(ifaceFields(m, fe), command(be), `${fe} ⇔ ${be}`);
});

test('DTO FE ⇔ DTO BE (đọc đúng tên trường camelCase)', () => {
  const m = model();
  for (const name of ['ComplaintItemDTO', 'ComplaintDetailDTO', 'ComplaintRoomDTO', 'ComplaintTransactionDTO',
    'ComplaintReservationDTO', 'ComplaintCategoryOptionDTO', 'ComplaintUserOptionDTO', 'ComplaintBillDTO', 'ComplaintCompensationContextDTO', 'ComplaintSaveResultDTO']) {
    assert.deepEqual(ifaceFields(m, name), dto(name), name);
  }
});

test('Lọc ở tiêu đề cột: `param` ⇔ ComplaintSearchPagedCommand (lessons #23); chip Trạng thái chọn NHIỀU, mặc định «0,2»', () => {
  const be = command('ComplaintSearchPagedCommand');
  const ts = code(raw(DIR, 'complaint.component.ts'));
  for (const key of ['keyword', 'complaintCategoryId', 'severity', 'status', 'assignedUserId', 'compensation']) {
    assert.ok(ts.includes(`param: '${key}'`), `cột lọc khai param '${key}'`);
    assert.ok(be.includes(key), `Command BE có ${key}`);
  }
  assert.ok(/col\('createdDate', \{[^}]*find: findDateRange\(\{ compact: true \}\)/.test(ts), 'Ngày ghi nhận lọc khoảng (createdDateFrom / To)');
  for (const key of ['createdDateFrom', 'createdDateTo']) assert.ok(be.includes(key), `Command BE có ${key}`);
  assert.match(ts, /initStatusChips\(\{ param: 'status', multi: true/);
  assert.match(ts, /p\['status'\] = defaultStatusParam\(\)/, 'chọn sẵn «Chưa xử lý xong» khi URL không có trạng thái');
  assert.match(ts, /toSearchQuery\(/, 'tham số gửi BE dựng bằng toSearchQuery (status thành mảng)');
  assert.ok(!/convertArrayParamsToString/.test(ts), 'KHÔNG nối phẩy (BE không có binder dấu phẩy)');
  // 2026-12-06 (_pending g-cell-find): ô chữ trần 100 của lõi; bộ lọc sai lọt qua URL ⇒ máy chủ từ chối, câu ở vùng rỗng — không chặn lặng lẽ, không g-note riêng.
  const html = code(raw(DIR, 'complaint.component.html'));
  assert.match(ts, /col\('description', \{[^}]*find: \{ \.\.\.findText\(\{ placeholder: 'complaint\.keywordShort', maxLength: COMPLAINT_KEYWORD_MAX \}\), param: 'keyword' \}/, 'ô từ khoá ở cột «Nội dung», trần 100 (find.maxLength)');
  assert.match(ts, /protected override showSearchRejection = true;/, 'bật câu từ chối của máy chủ ở vùng rỗng');
  assert.ok(!/override searchPage\(\)/.test(ts), 'KHÔNG chặn lặng lẽ trước khi gọi máy chủ');
  assert.ok(!/serverNote/.test(ts + html), 'KHÔNG g-note từ chối riêng (trùng câu của lõi)');
});

test('MỌI lệnh ghi đi qua RequestIntent (lessons #22) và dừng sau await (lessons #25)', () => {
  const writes = ['createComplaint', 'editComplaint', 'assign', 'start', 'resolve', 'reopen', 'compensate', 'linkCompensation', 'unlinkCompensation', 'linkRefund', 'unlinkRefund'];
  let seen = 0;
  for (const f of files().filter((x) => x.endsWith('.ts') && !x.endsWith('complaint.service.ts'))) {
    const text = code(readFileSync(f, 'utf8'));
    for (const w of writes) {
      for (const m of text.matchAll(new RegExp(`this\\.service\\.${w}\\(`, 'g'))) {
        seen++;
        const before = text.slice(Math.max(0, m.index - 160), m.index);
        assert.match(before, /\(requestId(: string)?\) => (\(?this\.isEdit \? )?/, `${f}: ${w} gọi trong hàm nhận requestId của ý định`);
      }
    }
  }
  assert.ok(seen >= writes.length, 'đủ lời gọi ghi');
  const base = code(raw(DIR, 'complaint.write-base.ts'));
  assert.match(base, /sendWithIntent\(intent, fingerprintOf\(draft\), call\)/);
  assert.match(base, /await sendWithIntent[\s\S]{0,120}if \(mustStop\(/, 'mustStop NGAY sau await gửi lệnh');
  const detail = code(raw(DIR, 'detail', 'complaint-detail.component.ts'));
  assert.match(detail, /await sendWithIntent[\s\S]{0,200}if \(mustStop\(/, 'Bắt đầu xử lý: mustStop sau await');
  for (const f of ['edit/complaint-edit.component.ts', 'compensate/complaint-compensate-form.component.ts', 'link/complaint-link-form.component.ts']) {
    assert.match(code(raw(DIR, f)), /await this\.askConfirm\([\s\S]*?\}\);\s*if \(!ok \|\| this\.afterAwaitStopped\(turn\)\) return;/, `${f}: dừng sau hộp xác nhận`);
  }
  const intent = code(raw(DIR, 'complaint.intent.ts'));
  assert.match(intent, /if \(outcome\.settled\) intent\.settle\(attempt\.requestId\);\s*else if \(outcome\.rejected\) intent\.reject\(attempt\.requestId\);/);
});

test('Hộp Sửa: chặn Lưu tới khi GetById xong (lessons #27); gộp bản đọc lại theo khách sạn (lessons #25); hộp đền bù không coi ô tiền bị từ chối là trống (lessons #18)', () => {
  const edit = code(raw(DIR, 'edit', 'complaint-edit.component.ts'));
  assert.match(edit, /\(!this\.isEdit \|\| this\.loaded !== null\)/, 'canSave đòi bản đã nạp khi Sửa');
  assert.match(edit, /this\.service\.detail\(/, 'Sửa nạp lại GetById');
  assert.match(edit, /mergeReloaded\(/);
  assert.match(edit, /buildEditPayload\(loaded, raw/, 'mốc lấy từ bản đã nạp');
  const comp = code(raw(DIR, 'compensate', 'complaint-compensate-form.component.ts'));
  assert.match(comp, /readMoney\(control\.value, null\)/, 'luật ô tiền đọc GIÁ TRỊ — ct-money tự gắn moneyInput');
  assert.doesNotMatch(comp, /return control\.errors/, 'không trả lại lỗi lượt trước (ô đỏ mãi)');
  assert.match(comp, /\[maxDecimals\]|buildCompensatePayload\(ctx, raw/);
  assert.match(raw(DIR, 'compensate', 'complaint-compensate-form.component.html'), /type="money"[^>]*\[maxDecimals\]="0"/, 'ô tiền nguyên đồng');
});

test('Quyền FE ⇔ [AuthorizePermission] của controller; nút gắn quyền đúng (decisions #12–#14)', () => {
  const be = raw(BE, 'Controllers', 'ComplaintController.cs');
  const perms = [...new Set([...be.matchAll(/AuthorizePermission\("(\w+)"\)/g)].map((m) => m[1]))].sort();
  const fe = /COMPLAINT_ROLE_ACTIONS = \[([^\]]+)\]/.exec(model())[1].match(/'(\w+)'/g).map((s) => s.slice(1, -1)).sort();
  assert.deepEqual(fe, perms);
  const detail = code(raw(DIR, 'detail', 'complaint-detail.component.ts'));
  for (const [act, role] of [['complaint.act.edit', 'Edit'], ['complaint.act.assign', 'Start'], ['complaint.act.start', 'Start'], ['complaint.act.resolve', 'Resolve'], ['complaint.act.reopen', 'Reopen']]) {
    assert.match(detail, new RegExp(`'${act.replace(/\./g, '\\.')}'\\), role: rk\\['${role}'\\]`), `${act} ⇒ quyền ${role}`);
  }
  assert.match(detail, /get canCompensate\(\): boolean \{ return this\.hasRole\(this\.data\.roleKey\?\.\['Compensate'\]\); \}/);
  const list = code(raw(DIR, 'complaint.component.ts'));
  assert.match(list, /role: this\.roleKey\['Create'\], primary: true/);
  assert.match(list, /role: this\.roleKey\['Detail'\]/);
  assert.match(list, /this\.historyPageAction/);
  assert.match(list, /this\.historyRowAction/);
});

test('Route `complaint` ⇒ ComplaintComponent; KHÔNG Excel / xoá / hàng loạt; style ở tệp .scss cạnh component; Eager', () => {
  const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
  assert.match(routes, /path: 'complaint',\s*loadComponent: \(\) => import\('\.\/complaint\/complaint\.component'\)\.then\(c => c\.ComplaintComponent\)/);
  for (const f of files()) {
    const text = code(readFileSync(f, 'utf8'));
    assert.ok(!/exportExcel|importBtn|exportBtn|openImportDialog|bulkDelete|deleteRow|bulkBtn|colSelect\(/.test(text), `${f}: không Excel / xoá / hàng loạt`);
    if (f.endsWith('.component.ts')) assert.match(text, /ChangeDetectionStrategy\.Eager/, `${f}: Eager`);
  }
  // Dev 2026-12-20: không viết style trong .ts — style nằm ở tệp .scss cạnh component.
  for (const f of files()) assert.doesNotMatch(readFileSync(f, 'utf8'), /^\s*styles\s*:/m, `${f}: không khối styles trong .ts`);
  assert.equal(walk(DIR).filter((f) => f.endsWith('.scss')).length, 1, 'đúng một tệp style: ô danh sách');
});

test('i18n: vi / en CÙNG bộ khoá; mọi khoá tĩnh `complaint.*` mã dùng đều có', () => {
  const flat = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? flat(v, `${p}${k}.`) : [`${p}${k}`]));
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  const viKeys = flat(vi).sort();
  assert.deepEqual(viKeys, flat(en).sort(), 'vi ⇔ en');
  const known = new Set(viKeys);
  const used = new Set(files().flatMap((f) => [...code(readFileSync(f, 'utf8')).matchAll(/'(complaint\.[a-zA-Z0-9_.]+[a-zA-Z0-9_])'/g)].map((m) => m[1])));
  const dynamicPrefixes = ['complaint.statusName.', 'complaint.severityName.', 'complaint.roomStatus.', 'complaint.compensationFilter.', 'complaint.postBlock.', 'complaint.form.', 'complaint.done.'];
  for (const k of used) {
    if (dynamicPrefixes.some((p) => k === p.slice(0, -1))) continue;
    assert.ok(known.has(k), `thiếu khoá ${k}`);
  }
  for (const k of ['age.minutes', 'age.hours', 'age.days', 'statusName.open', 'statusName.inProgress', 'statusName.resolved', 'severityName.low', 'severityName.medium', 'severityName.high', 'compensationFilter.0', 'compensationFilter.1', 'compensationFilter.2',
    'postBlock.notConfigured', 'postBlock.ended', 'postBlock.stateUnknown', 'err.amount.cap', 'err.amount.notOwing', 'err.amount.notWhole', 'err.resolve.required', 'err.reopen.tooLong',
    'link.compensation.title', 'link.refund.title', 'unlink.compensation.title', 'unlink.refund.title', 'done.link.refund', 'done.unlink.compensation', 'resolve.title', 'reopen.title']) {
    assert.ok(known.has(`complaint.${k}`), `có khoá động complaint.${k}`);
  }
});

test('Danh sách (dev chốt 2026-12-11): thứ tự cột; Trạng thái không ô lọc; không thẻ đếm / hàng chip tự đặt; từ khoá không lặp trong «Bộ lọc»; cấu hình cột cũ ⇒ bố cục mới', () => {
  const ts = code(raw(DIR, 'complaint.component.ts'));
  const html = code(raw(DIR, 'complaint.component.html'));
  const keys = [...ts.matchAll(/^\s*col\('(\w+)'/gm)].map((m) => m[1]);
  assert.deepEqual(keys, ['id', 'roomCode', 'status', 'severity', 'description', 'assignedUserId', 'openAge', 'complaintCategoryId', 'bookingReference', 'createdDate', 'compensationAmount',
    'createdUser', 'currentRoomCode']);
  assert.match(ts, /col\('status', \{ width: '\d+px', cell: cellPill\(COMPLAINT_STATUS_PILL\) \}\)/, 'cột Trạng thái không có ô lọc (lọc bằng chip)');
  // A-238: cột phụ ẩn mặc định, người dùng bật ở «Cấu hình cột»
  assert.deepEqual([...ts.matchAll(/^\s*col\('(\w+)', \{[^\n]*hidden: true/gm)].map((m) => m[1]).sort(), ['bookingReference', 'compensationAmount', 'complaintCategoryId', 'createdUser', 'currentRoomCode']);
  assert.match(ts, /col\('currentRoomCode', \{[^}]*hidden: true/);
  assert.doesNotMatch(html + ts, /g-stat-tile|loadSummary|applyTile|g-status-chips|clearFilterN/);
  assert.match(html, /<g-table-template \[host\]="this"/, 'chip + «Bộ lọc» do hàng công cụ của lõi vẽ');
  assert.doesNotMatch(ts, /otherSearchTemplate/);
  assert.match(ts, /if \(isOutdatedColumnLayout\(saved\)\)/, 'luật bố cục cột cũ là hàm thuần (hành vi test ở complaint-util)');
});

test('«Bộ lọc» của lõi: chỉ trường máy chủ trả; trường có cột lấy ô chọn của cột; màn không khai trường nâng cao ngoài cột', async () => {
  assert.doesNotMatch(code(raw(DIR, 'complaint.component.ts')), /advancedFieldLabels/, 'không còn trường nâng cao ngoài cột');
  const kit = JSON.parse(raw(ROOT, 'fe-app.json')).kit;
  const { mod, cleanup } = await loadTs(join(ROOT, kit, 'platform', 'ui', 'advanced-search', 'advanced-search.state.ts'));
  try {
    const columns = [
      { key: 'stt' },
      { key: 'severity', label: 'complaint.severity', find: { type: 'select', param: 'severity' } },
      { key: 'description', label: 'complaint.colContent', find: { type: 'text', param: 'keyword' } },
      { key: 'assignedUserId', label: 'complaint.assignedUserId', find: { type: 'select', param: 'assignedUserId' } },
    ];
    const server = [
      { name: 'severity', type: 'enum', operators: ['eq', 'neq', 'in'] },
      { name: 'assignedUserId', type: 'number', operators: ['eq', 'neq', 'in'] },
    ];
    const by = Object.fromEntries(mod.buildFields(server, columns, {}).map((f) => [f.name, f]));
    assert.deepEqual(Object.keys(by).sort(), ['assignedUserId', 'severity']);
    assert.equal(by.severity.param, 'severity');
    assert.equal(by.assignedUserId.param, 'assignedUserId');
  } finally {
    cleanup();
  }
});

test('Hộp Ghi / Sửa: MỘT ô «Phòng / đơn» tìm ở máy chủ (mở sẵn, không ô «Tìm đơn»); Mức độ là ô chọn; đổi khách sạn đóng hộp nên gợi ý cũ không còn', () => {
  const edit = code(raw(DIR, 'edit', 'complaint-edit.component.ts'));
  const body = code(raw(DIR, 'parts', 'complaint-form-body.component.ts'));
  assert.match(body, /type="select-api" \[options\]="options\(\)\['reservationId'\]" \[apiUrl\]="apiUrl\(\)"/);
  assert.match(body, /\[selectedLabel\]="selectedLabel\(\)" \[loadInitial\]="true"/);
  assert.match(body, /type="select" \[options\]="options\(\)\['severity'\]"/);
  assert.doesNotMatch(edit + body, /reservationKeyword|searchReservations/);
  assert.match(edit, /get reservationApiUrl\(\): string \{ return this\.service\.reservationOptionsUrl; \}/);
  assert.match(edit, /class ComplaintEditComponent extends ComplaintWriteBase/);
  const html = raw(DIR, 'edit', 'complaint-edit.component.html');
  assert.match(html, /<g-dialog-footer [^>]*\[jumpToInvalid\]="true"[^>]*\[hideSaveNew\]="true"/);
  assert.match(html, /\[readonly\]="saveUnavailable" \[saveApi\]="saveFromFooter"/);
  assert.doesNotMatch(html, /mat-dialog-actions/, 'chân hộp là của lõi (form-dialog F1)');
  assert.match(edit, /readonly saveFromFooter = async \(\): Promise<null> => \{ await this\.save\(\); return null; \};/, 'ghi / báo / đóng do save() lo, chân hộp không làm thêm');
  assert.match(edit, /beforeFocusInvalid\(\): void \{ this\.cdr\.detectChanges\(\); \}/);
  assert.doesNotMatch(edit, /revealErrors/, 'không tự viết luồng nhảy tới ô lỗi');
  assert.doesNotMatch(edit, /onContextChanged/, 'không ghi đè luật đóng hộp của khung ghi chung');
  assert.match(code(raw(DIR, 'complaint.write-base.ts')), /class ComplaintWriteBase extends WriteDialogBase</);
  assert.doesNotMatch(code(raw(DIR, 'complaint.write-base.ts')), /onContextChanged/, 'khung khiếu nại không ghi đè luật đóng hộp của khung chung');
  const base = code(raw((process.env.WRITE_DIALOG_BASE || join(APP, 'features', 'shared', 'write-dialog.base.ts'))));
  assert.match(base, /change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(\)/);
});
