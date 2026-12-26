// =============================================================================
// guest-report-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Báo cáo khách #48: NỐI DÂY giữa component / mẫu HTML / service / route / i18n và hàm thuần,
// đối chiếu MÃ BE thật (GuestReportController, DTO / Query / Command GuestReport*, GuestReportRules, EGuestReportKind) và spec (api.yaml, screens.yaml, script sso-114):
//   (1) service ↔ api.yaml + controller: đủ 12 endpoint, Xuất lấy blob + lỗi thô, In qua mutation pipe, KHÔNG create / edit / delete / import;
//   (2) quyền: controller = Index · Detail · Export · Print = GUEST_REPORT_ROLE_ACTIONS = script sso-114; hộp chi tiết gắn Detail; «Mở Folio» FAIL-CLOSED theo quyền Folio/Index;
//   (3) route `guest-report` = RouterLink sso-114; 6 route ↔ 6 tab ↔ component có thật; (4) DTO / enum FE = BE; khoá GET ⊂ Query BE (lessons #23); thân Xuất = OutputCommand; danh sách BE gắn binder;
//   (5) cột: khoá ⊂ trường DTO; cột screens.yaml ⊂ cột đã khai; Ghi chú KHÔNG vào khung in (OQ-M15-043); (6) mở màn KHÔNG tự chạy; lật trang F-15-17 / 18 / 19 gửi mốc / mã đơn của lần Xem;
//   (7) i18n vi / en cùng khoá, đủ khoá mã dùng, câu lỗi KHỚP máy chủ; (8) an toàn + vệ sinh khuôn.
//   Giới hạn: KHÔNG dựng component / gọi BE. Đột biến thử trên BẢN SAO: `GUEST_REPORT_WIRING_DIR` (thư mục module FE), `GUEST_REPORT_WIRING_ROUTES` (main.routes.ts), `GUEST_REPORT_WIRING_BE` (App.Modules.PMS).
//   Chạy: `node --test scripts/tests/guest-report-wiring.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, existsSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.GUEST_REPORT_WIRING_DIR || join(APP, 'features', 'main', 'guest-report');
const ROUTES_FILE = process.env.GUEST_REPORT_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const REPO = join(ROOT, '..');
const BE = process.env.GUEST_REPORT_WIRING_BE || join(REPO, 'BE', 'Modules', 'App.Modules.PMS');
const SPEC = join(REPO, '_contracts', 'modules', 'GuestReport');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (rel) => readFileSync(join(DIR, rel), 'utf8');
const src = (rel) => code(read(rel));
const beFile = (rel) => readFileSync(join(BE, rel), 'utf8');
const camel = (s) => s.charAt(0).toLowerCase() + s.slice(1);

/** Thuộc tính public (có get) của một lớp C# — chỉ của CHÍNH lớp (không lớp cha); `withBase` ⇒ cộng lớp cha GuestReport* cùng thư mục. */
function csProps(rel, withBase = false) {
  const text = beFile(rel).replace(/\[[\w.]*JsonIgnore\]\s*public[^\n]+\n/g, '');
  const props = [...text.matchAll(/public\s+[\w<>?,\s[\]]+?\s+(\w+)\s*\{\s*get;/g), ...text.matchAll(/public\s+[\w<>?,\s[\]]+?\s+(\w+)\s*=>/g)].map((x) => camel(x[1]));
  const base = /class\s+\w+(?:<[^>]+>)?\s*:\s*(GuestReport\w+)/.exec(text);
  if (withBase && base) props.push(...csProps(join(rel.split(/[\\/]/).slice(0, -1).join('/'), `${base[1]}.cs`), true));
  return [...new Set(props)];
}
/** Trường CHÍNH của một interface TS trong model FE (không trường kế thừa). */
function tsFields(name) {
  const text = src('guest-report.model.ts');
  const m = new RegExp(`export interface ${name}(?:<\\w+>)?(?:\\s+extends[^{]+)?\\s*\\{([^\\n{}]*)\\}\\s*$`, 'm').exec(text)
    ?? new RegExp(`export interface ${name}(?:<\\w+>)?(?:\\s+extends[^{]+)?\\s*\\{\\n([\\s\\S]*?)\\n\\}`).exec(text);
  assert.ok(m, `thiếu interface ${name}`);
  return [...m[1].matchAll(/(\w+)\??:/g)].map((x) => x[1]);
}
function files(dir = DIR, out = []) {
  for (const f of readdirSync(dir)) {
    const p = join(dir, f);
    if (statSync(p).isDirectory()) files(p, out);
    else if (/\.(ts|html)$/.test(f)) out.push(p);
  }
  return out;
}
const vi = () => JSON.parse(read('i18n/vi.json'));
const en = () => JSON.parse(read('i18n/en.json'));
const flat = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (typeof v === 'object' && v ? flat(v, `${p}${k}.`) : [`${p}${k}`]));
const get = (o, key) => key.split('.').reduce((a, k) => (a && typeof a === 'object' ? a[k] : undefined), o);
const controller = () => beFile(join('Controllers', 'GuestReportController.cs'));

test('service ↔ api.yaml + controller: đủ 13 endpoint; Xuất = blob + RAW_ERROR; In qua mutation pipe; KHÔNG create / edit / delete / import', () => {
  const svc = src('guest-report.service.ts');
  const api = readFileSync(join(SPEC, 'api.yaml'), 'utf8');
  const actions = [...api.matchAll(/- action: (\w+)/g)].map((x) => x[1]);
  assert.equal(actions.length, 13);
  const ctl = controller();
  for (const a of actions) {
    assert.match(ctl, new RegExp(`\\[Http(?:Get|Post)\\("${a}"\\)\\]`), `controller thiếu ${a}`);
    if (a === 'GetPartners') assert.match(svc, /url \+ '\/GetPartners'/);
    else if (a === 'Export' || a === 'Print' || a === 'PrintPdf') assert.match(svc, new RegExp(`'/${a}'`), a);
    else assert.match(svc, new RegExp(`this\\.read\\('/${a}'`), `service thiếu ${a}`);
  }
  assert.match(svc, /\/Export', cmd, \{ responseType: 'blob', observe: 'response', context: new HttpContext\(\)\.set\(RAW_ERROR, true\) \}/);
  assert.match(svc, /applyMutationPipe\(this\.http\.post<ApiResponseData<GuestReportPrintDTO>>\(this\.url \+ '\/Print'/);
  assert.match(svc, /applyMutationPipe\(this\.http\.post<ApiResponseData<ReportPdfFile>>\(this\.url \+ '\/PrintPdf'/);
  assert.match(svc, /'\/api\/main\/GuestReport'/);
  assert.doesNotMatch(svc, /\b(create|edit|update|delete|remove|import)\w*\(/i);
  assert.doesNotMatch(svc, /hotelId/i, 'HotelId KHÔNG do client gửi (A-83)');
});

test('quyền: controller = Index · Detail · Export · Print = hằng FE = sso-114; Detail chỉ hộp chi tiết; Folio FAIL-CLOSED', () => {
  const ctl = controller();
  const perms = [...new Set([...ctl.matchAll(/\[AuthorizePermission\("(\w+)"\)\]/g)].map((x) => x[1]))].sort();
  assert.deepEqual(perms, ['Detail', 'Export', 'Index', 'Print']);
  assert.match(ctl, /\[AuthorizePermission\("Detail"\)\]\s*\[HttpGet\("GetOrderDetail"\)\]/);
  assert.equal([...ctl.matchAll(/AuthorizePermission\("Detail"\)/g)].length, 1);
  const model = src('guest-report.model.ts');
  assert.match(model, /GUEST_REPORT_ROLE_ACTIONS = \['Index', 'Detail', 'Export', 'Print'\] as const/);
  const sql = readFileSync(join(REPO, 'scripts', 'sql', '2026-12-01_sso-114_guest-report.sql'), 'utf8');
  for (const p of perms) assert.match(sql, new RegExp(`\\(N'GuestReport', N'${p}'`), `sso-114 thiếu ${p}`);
  assert.match(sql, /N'guest-report', 0, 1\)/, 'RouterLink = route FE');
  const base = src('parts/guest-report-page.base.ts');
  assert.match(base, /moduleName = 'GuestReport'/);
  assert.match(base, /failClosedRoleKeys\(this\.roleKey, declared, GUEST_REPORT_ROLE_ACTIONS\)/);
  assert.match(base, /get showExport\(\): boolean \{ return this\.hasRole\(this\.roleKey\['Export'\]\); \}/);
  assert.match(base, /get showPrint\(\): boolean \{ return this\.hasRole\(this\.roleKey\['Print'\]\); \}/);
  const orders = src('orders/guest-report-orders.component.ts');
  assert.match(orders, /canOpenOrder\(row, this\.hasRole\(this\.roleKey\['Detail'\]\)\)/);
  assert.match(orders, /roleKeyOf\(this\.roleContext, 'Folio', 'Index'\);\s*return !!key && this\.hasRole\(key\);/, 'Folio: chưa seed ⇒ ẩn');
  assert.match(orders, /`__no-role-\$\{action\}__`/);
  const html = src('orders/guest-report-orders.component.html');
  assert.match(html, /@if \(row\.reservationId && folioAllowed\)/);
  assert.match(html, /@if \(row\.reservationId && canOpen\(row\)\)/);
});

test('route: `guest-report` = RouterLink sso-114; 6 route ↔ 6 tab ↔ component có thật', () => {
  const routes = readFileSync(ROUTES_FILE, 'utf8');
  const block = /── module 48 GuestReport[\s\S]*?── hết module 48 ──/.exec(routes)?.[0];
  assert.ok(block, 'thiếu khối module 48');
  const paths = [...block.matchAll(/path: '([\w/-]+)'/g)].map((x) => x[1]);
  const tabs = src('parts/guest-report-tabs.component.ts');
  const tabPaths = [...tabs.matchAll(/path: \[([^\]]+)\]/g)].map((x) => x[1].replace(/['\s]/g, '').split(',').join('/'));
  assert.deepEqual(paths, tabPaths);
  assert.equal(paths[0], 'guest-report');
  for (const mm of block.matchAll(/import\('\.\/(guest-report\/[\w/-]+)'\)\.then\(c => c\.(\w+)\)/g)) {
    const file = join(APP, 'features', 'main', `${mm[1]}.ts`);
    assert.ok(existsSync(file), file);
    assert.match(readFileSync(file, 'utf8'), new RegExp(`export class ${mm[2]} `));
  }
});

test('DTO FE = DTO BE (trường của chính lớp); enum FE = BE; khoá GET ⊂ Query BE; thân Xuất = OutputCommand; danh sách BE gắn binder dấu phẩy', () => {
  const dto = (n) => csProps(join('Application', 'DTO', `GuestReport${n}.cs`)).sort();
  for (const n of ['ContextDTO', 'HeaderDTO', 'OptionDTO', 'PageDTO', 'GuestRowDTO', 'GuestSummaryDTO', 'GuestPageDTO', 'CancelRowDTO', 'CancelPageDTO', 'StayRowDTO', 'StayPageDTO',
    'ServiceItemDTO', 'ServiceUsageRowDTO', 'MismatchDTO', 'ServiceUsagePageDTO', 'PaymentRowDTO', 'PaymentMethodRowDTO', 'ShiftRowDTO', 'PaymentPageDTO', 'OrderRowDTO', 'OrderPageDTO',
    'OrderDetailRowDTO', 'OrderGroupDTO', 'OrderDetailDTO', 'PrintDTO']) {
    assert.deepEqual(tsFields(`GuestReport${n}`).sort(), dto(n), `GuestReport${n}`);
  }
  assert.deepEqual(tsFields('GuestReportOutputCommand').sort(), csProps(join('Application', 'Command', 'GuestReportOutputCommand.cs')).sort());
  const kindBody = /enum EGuestReportKind[^{]*\{([\s\S]*?)\}/.exec(beFile('Domain/EGuestReportKind.cs'))[1];
  const beKind = Object.fromEntries([...kindBody.matchAll(/(\w+)\s*=\s*(\d+)/g)].map((x) => [x[1], +x[2]]));
  const feKind = Object.fromEntries([...(/GUEST_REPORT_KIND = \{([\s\S]*?)\}/.exec(src('guest-report.model.ts'))[1]).matchAll(/(\w+): (\d+)/g)].map((x) => [x[1], +x[2]]));
  assert.deepEqual(feKind, beKind);
  const util = src('guest-report.util.ts');
  const body = /export function buildQuery\([\s\S]*?\n\}/.exec(util)[0];
  const keys = [...new Set([...body.matchAll(/(?:put(?:Ids)?\(q, |q\[)'(\w+)'/g)].map((x) => x[1]))];
  const cmd = (n) => csProps(join('Application', 'Command', `${n}.cs`), true);
  const all = new Set([...cmd('GuestReportRangeQuery'), ...cmd('GuestReportCancelQuery'), ...cmd('GuestReportStayQuery'), ...cmd('GuestReportServiceUsageQuery'), ...cmd('GuestReportPaymentQuery'),
    ...cmd('GuestReportOrderQuery')]);
  for (const k of keys) assert.ok(all.has(k), `buildQuery ghi '${k}' — BE không đọc`);
  for (const k of ['pageIndex', 'pageSize']) assert.ok(all.has(k));
  assert.ok(cmd('GuestReportOrderRowsQuery').includes('reservationIds') && cmd('GuestReportOrderRowsQuery').includes('readMark'));
  assert.match(src('orders/guest-report-orders.component.ts'), /orderRows\(\{ reservationIds: ids\.join\(','\), readMark: this\.readMark \}\)/);
  for (const k of ['reservationId', 'readMark', 'pageIndex', 'pageSize']) assert.ok(cmd('GuestReportOrderDetailQuery').includes(k), k);
  assert.match(src('order-detail/guest-report-order-detail.component.ts'), /\{ reservationId: this\.data\.dto\.reservationId, pageIndex: this\.pageIndex, pageSize: this\.pageSize \}/);
  assert.match(util, /function putIds[\s\S]*?ids\.join\(','\)/);
  for (const n of ['GuestReportCancelQuery', 'GuestReportStayQuery', 'GuestReportServiceUsageQuery', 'GuestReportPaymentQuery', 'GuestReportOrderQuery', 'GuestReportOrderRowsQuery']) {
    const t = beFile(join('Application', 'Command', `${n}.cs`));
    const lists = [...t.matchAll(/((?:\s*\[[^\]]+\]\s*)*)\s*public List<int> (\w+)/g)];
    assert.ok(lists.length > 0, n);
    for (const l of lists) {
      assert.match(l[1], /\[ModelBinder\(BinderType = typeof\(CommaSeparatedIntListBinder\)\)\]/, `${n}.${l[2]} thiếu binder dấu phẩy`);
      assert.match(l[1], /\[JsonConverter\(typeof\(CommaSeparatedListJsonConverter\)\)\]/, `${n}.${l[2]} thiếu bộ đổi JSON`);
    }
  }
});

test('cột: khoá ⊂ trường DTO; cột screens.yaml ⊂ cột đã khai; Ghi chú + Tác vụ KHÔNG vào khung in', () => {
  const cols = src('parts/guest-report-columns.ts');
  const fnKeys = (fn) => {
    const body = new RegExp(`export function ${fn}\\([\\s\\S]*?\\n\\}`).exec(cols)[0];
    return [...body.matchAll(/(?:\{ key: |(?:money|count|percent|average|quantity|text|flag)\()'(\w+)'/g)].map((x) => x[1]);
  };
  const map = {
    guestColumns: 'GuestRowDTO', cancelColumns: 'CancelRowDTO', stayColumns: 'StayRowDTO', usageColumns: 'ServiceUsageRowDTO', paymentColumns: 'PaymentRowDTO', methodColumns: 'PaymentMethodRowDTO',
    shiftColumns: 'ShiftRowDTO', orderColumns: 'OrderRowDTO', orderDetailColumns: 'OrderDetailRowDTO',
  };
  for (const [fn, dto] of Object.entries(map)) {
    const fields = tsFields(`GuestReport${dto}`);
    for (const k of fnKeys(fn)) if (k !== 'stt' && k !== 'actions') assert.ok(fields.includes(k), `${fn}: '${k}' không có ở GuestReport${dto}`);
  }
  const screens = readFileSync(join(SPEC, 'screens.yaml'), 'utf8');
  const byDto = {};
  let current = null;
  for (const line of screens.split('\n')) {
    const d = /dto: GuestReport(\w+)/.exec(line);
    if (d) current = d[1];
    const f = /\{ field: (\w+) \}/.exec(line);
    if (f && current) (byDto[current] ??= []).push(f[1]);
  }
  const dtoFn = Object.fromEntries(Object.entries(map).map(([fn, dto]) => [dto, fn]));
  for (const [dto, fields] of Object.entries(byDto)) {
    const fn = dtoFn[dto];
    assert.ok(fn, `screens.yaml dto ${dto} chưa có cột`);
    const declared = new Set([...fnKeys(fn), 'label', 'id']);
    for (const f of fields) assert.ok(declared.has(f) || tsFields(`GuestReport${dto}`).includes(f), `${dto}.${f}`);
  }
  assert.match(cols, /const SCREEN_ONLY = new Set\(\['actions', 'note'\]\)/);
  const print = src('parts/guest-report-print.component.ts');
  assert.match(print, /withoutScreenOnly\(usageColumns\(this\.yn\)\)/);
  assert.match(print, /withoutScreenOnly\(orderColumns\(\)\)/);
  assert.doesNotMatch(read('parts/guest-report-print.component.html'), /\.note\b/);
});

test('chạy: mở màn KHÔNG tự chạy; Xem chụp bộ lọc; Xuất / In dùng bộ lọc ĐÃ chụp; lật trang gửi mốc / mã đơn của lần Xem; đổi khách sạn dừng lượt cũ + đóng hộp', () => {
  const base = src('parts/guest-report-page.base.ts');
  assert.match(base, /override ngOnInit\(\) \{\s*super\.ngOnInit\(\);\s*this\.loadContext\(false\);\s*\}/);
  assert.match(base, /if \(!this\.viewed \|\| !this\.applied\) \{/);
  assert.match(base, /this\.applied = this\.snapshot\(this\.filter\);/);
  assert.match(base, /buildOutputCommand\(this\.kind, this\.applied\)/g);
  assert.equal([...base.matchAll(/buildOutputCommand\(this\.kind, this\.applied\)/g)].length, 2, 'Xuất + In');
  assert.match(base, /mustStop\(this\.destroyed, turn, this\.turn, gen, this\.generation\)/);
  assert.match(base, /GUEST_REPORT_SLOW_MS/);
  assert.match(base, /printPdf\(buildOutputCommand\(this\.kind, this\.applied\)\)[\s\S]*?printReportPdf\(file\)/);
  assert.doesNotMatch(base, /window\.print\(\);/);
  for (const page of ['guests/guest-report-guests', 'cancel/guest-report-cancel', 'stay/guest-report-stay', 'service-usage/guest-report-service-usage', 'payments/guest-report-payments', 'orders/guest-report-orders']) {
    const t = src(`${page}.component.ts`);
    if (page.startsWith('payments/')) {
      // Ngoại lệ DUY NHẤT: mở từ ô «Thực thu trong ngày» của Dashboard (`?date=` hợp lệ) ⇒ Xem một lần rồi bỏ ngày (R-15-10-44); không có ngày thì dừng TRƯỚC khi Xem.
      assert.equal([...t.matchAll(/this\.view\(\)/g)].length, 1, page);
      assert.match(t, /const day = this\.drill\.take\(\);\s*const next = dayRangeFilter\(this\.filter, day\);\s*if \(!day \|\| !next\) return;\s*this\.filter = next;\s*this\.view\(\);\s*this\.drill\.viewed\(day, this\.turn, this\.applied\);/, page);
    } else assert.doesNotMatch(t, /this\.view\(\)/, `${page}: không tự chạy`);
    assert.match(src(`${page}.component.html`), /<app-guest-report-toolbar \[host\]="this">/);
    assert.match(src(`${page}.component.html`), /<g-error-state /);
    assert.match(src(`${page}.component.html`), /<ct-date-range /);
  }
  for (const page of ['service-usage/guest-report-service-usage', 'payments/guest-report-payments']) {
    const t = src(`${page}.component.ts`);
    assert.match(t, /buildQuery\(this\.kind, applied, pageIndex, pageSize, this\.readMark\)/);
    assert.match(t, /protected override onView\(\): void \{\s*this\.readMark = null;/);
  }
  const orders = src('orders/guest-report-orders.component.ts');
  assert.match(orders, /orderPageIds\(this\.orderIds, pageIndex, pageSize\)/);
  assert.match(orders, /this\.orderIds = null;\s*this\.readMark = null;\s*super\.onView\(\);/);
  assert.match(src('order-detail/guest-report-order-detail.component.ts'), /if \(change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(\);/);
  assert.match(orders, /'dialog-fullscreen'/);
});

test('i18n: vi / en cùng khoá; đủ khoá mã dùng; câu KHỚP câu máy chủ', () => {
  const v = vi();
  const e = en();
  assert.deepEqual(Object.keys(v), ['guest-report']);
  assert.deepEqual(flat(e).sort(), flat(v).sort());
  const missing = [];
  for (const file of files()) {
    const t = code(readFileSync(file, 'utf8'));
    for (const mm of t.matchAll(/'(guest-report\.[\w.-]*\w)'/g)) {
      const k = mm[1];
      if (/\.(?:col|err|viewBlock|block|tabs|viewModes|basisModes|statuses|kinds)$/.test(k)) continue;
      if (get(v, k) === undefined) missing.push(`${k} (${file})`);
    }
  }
  assert.deepEqual(missing, []);
  const cols = src('parts/guest-report-columns.ts');
  for (const mm of cols.matchAll(/(?:money|count|percent|average|quantity|text)\('\w+', '(\w+)'\)|(?:money|count|percent|average|quantity|text|flag)\('(\w+)'\)(?!,)/g)) {
    const k = mm[1] ?? mm[2];
    assert.equal(typeof get(v, `guest-report.col.${k}`), 'string', `col.${k}`);
  }
  for (const c of ['DATE_REQUIRED', 'DATE_ORDER', 'DATE_AFTER_SYSTEM', 'RANGE_TOO_LONG', 'KIND_REQUIRED', 'SHIFT_INVALID', 'KEYWORD_TOO_LONG', 'TOO_MANY_USERS']) {
    assert.equal(typeof get(v, `guest-report.err.${c}`), 'string', c);
  }
  const rules = beFile('Application/GuestReportRules.cs');
  const msg = (n) => new RegExp(`${n} = "([^"]+)"`).exec(rules)[1];
  assert.equal(get(v, 'guest-report.err.DATE_REQUIRED'), msg('MsgDateRequired'));
  assert.equal(get(v, 'guest-report.err.DATE_ORDER'), msg('MsgDateOrder'));
  assert.equal(get(v, 'guest-report.err.RANGE_TOO_LONG'), msg('MsgRangeTooLong'));
  assert.equal(get(v, 'guest-report.err.KIND_REQUIRED'), msg('MsgKindRequired'));
  assert.equal(get(v, 'guest-report.err.SHIFT_INVALID'), msg('MsgShiftInvalid'));
  assert.equal(get(v, 'guest-report.noSystemDate'), msg('MsgNoSystemDate'));
  assert.equal(get(v, 'guest-report.loadFailed'), msg('MsgReportFailed'));
  assert.equal(get(v, 'guest-report.empty'), msg('MsgNoData'));
  assert.equal(get(v, 'guest-report.err.DATE_AFTER_SYSTEM'), /MsgDateAfterSystem\(DateTime systemDate\) => \$"([^"]+)"/.exec(rules)[1].replace('{Day(systemDate)}', '{{day}}'));
  for (const k of [0, 1, 2, 3]) {
    const label = /PaymentKindLabel\(byte\? kind\) => kind switch \{([^}]+)\}/.exec(rules)[1];
    assert.ok(label.includes(`"${get(v, `guest-report.payments.kinds.${k}`)}"`), `nhãn Loại ${k} = nhãn máy chủ`);
  }
});

test('an toàn + vệ sinh khuôn: không window.open / innerHTML / kho trình duyệt / CSS riêng; không chỗ giữ chỗ lạc; không đọc họ tên ở F-15-14', () => {
  for (const file of files()) {
    const raw = readFileSync(file, 'utf8');
    const t = code(raw);
    assert.doesNotMatch(t, /window\.open\(|innerHTML|bypassSecurityTrust|localStorage|sessionStorage|\beval\(/, file);
    assert.doesNotMatch(t, /echarts|chart\.js|ng2-charts|ngx-charts/i, file);
    // Đợt 6 (dev duyệt 2026-12-09): DUY NHẤT thanh lọc dùng một tệp CSS chung `report-filter.scss` (hàng ô rộng theo nội dung); màn khác vẫn không CSS riêng.
    const allowed = /guest-report-toolbar\.component\.ts$/.test(file) ? t.replace("styleUrl: '../../report-filter/report-filter.scss',", '') : t;
    assert.doesNotMatch(allowed, /styleUrls?:|styles:\s*\[/, `${file}: không CSS riêng`);
    assert.doesNotMatch(raw, /\$\{\{|TODO|FIXME|scriptssql|\{\{\s*\}\}/, `${file}: chỗ giữ chỗ lạc`);
  }
  assert.doesNotMatch(src('guests/guest-report-guests.component.html'), /fullName|guestName/i);
});
