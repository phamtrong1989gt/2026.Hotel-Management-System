// =============================================================================
// operations-report-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Báo cáo vận hành #47: NỐI DÂY giữa component / mẫu HTML / service / route / i18n và hàm thuần,
// đối chiếu MÃ BE thật (OperationsReportController, DTO / Query / Command OperationsReport*, OperationsReportRules, enum Domain) và spec (api.yaml, screens.yaml, script sso-112):
//   (1) service ↔ api.yaml + controller: đủ 17 endpoint, Xuất lấy blob + lỗi thô, In qua mutation pipe, KHÔNG create / edit / delete / import;
//   (2) quyền: controller = Index · Detail · Export · Print = OPERATIONS_REPORT_ROLE_ACTIONS = script sso-112; hộp chi tiết gắn Detail; Xuất / In gắn Export / Print; Dashboard không Xuất / In;
//   (3) route `operations-report` = RouterLink sso-112; 6 route ↔ 6 báo cáo ↔ component có thật; (4) DTO / enum FE = BE; khoá tham số GET ⊂ thuộc tính Query BE (lessons #23); thân Xuất = OutputCommand;
//   danh sách của Query / Command BE gắn binder dấu phẩy (A-131 mục 1 — FE gửi «1,2»); (5) cột: khoá ⊂ trường DTO; cột screens.yaml ⊂ cột đã khai; Ghi chú biến động KHÔNG vào bản in;
//   (6) mở màn KHÔNG tự chạy (trừ Dashboard); Xuất / In / hộp chi tiết dùng bộ lọc ĐÃ chụp; đổi khách sạn dừng lượt cũ + đóng hộp (lessons #14, #25);
//   (7) i18n vi / en cùng khoá, đủ khoá mã dùng, câu lỗi KHỚP máy chủ; (8) an toàn + vệ sinh khuôn (biểu đồ / CSS riêng CHỈ ở các khối `ops-dash-*` và trang Dashboard — dev duyệt ui-design.md M9 mục 3, 2026-12-16).
//   Vì sao đọc chuỗi: cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó». Giới hạn: KHÔNG dựng component / gọi BE / xem trình duyệt.
//   Đột biến thử trên BẢN SAO ngoài cây git: đặt `OPERATIONS_REPORT_WIRING_DIR` (thư mục module FE), `OPERATIONS_REPORT_WIRING_ROUTES` (main.routes.ts), `OPERATIONS_REPORT_WIRING_BE` (App.Modules.PMS).
//   Chạy: `node --test scripts/tests/operations-report-wiring.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, existsSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.OPERATIONS_REPORT_WIRING_DIR || join(APP, 'features', 'main', 'operations-report');
const ROUTES_FILE = process.env.OPERATIONS_REPORT_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const REPO = join(ROOT, '..');
const BE = process.env.OPERATIONS_REPORT_WIRING_BE || join(REPO, 'BE', 'Modules', 'App.Modules.PMS');
const SPEC = join(REPO, '_contracts', 'modules', 'OperationsReport');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (rel) => readFileSync(join(DIR, rel), 'utf8');
const src = (rel) => code(read(rel));
const beFile = (rel) => readFileSync(join(BE, rel), 'utf8');
const camel = (s) => s.charAt(0).toLowerCase() + s.slice(1);

/** Thuộc tính public của một lớp C# (camelCase) — kể cả lớp cha trong cùng thư mục Command. */
function csProps(rel) {
  const text = beFile(rel).replace(/\[[\w.]*JsonIgnore\]\s*public[^\n]+\n/g, '');
  const props = [...text.matchAll(/public\s+[\w<>?,\s[\]]+?\s+(\w+)\s*\{\s*get;/g)].map((x) => camel(x[1]));
  const base = /class\s+\w+(?:<[^>]+>)?\s*:\s*(OperationsReport\w+)/.exec(text);
  if (base) props.push(...csProps(join('Application', 'Command', `${base[1]}.cs`)));
  return props;
}
/** Trường của một interface TS trong model FE. */
function tsFields(name, file = 'operations-report.model.ts') {
  const text = src(file);
  const m = new RegExp(`export interface ${name}(?:<\\w+>)?\\s*\\{([^\\n{}]*)\\}\\s*$`, 'm').exec(text)
    ?? new RegExp(`export interface ${name}(?:<\\w+>)?\\s*\\{\\n([\\s\\S]*?)\\n\\}`).exec(text);
  assert.ok(m, `thiếu interface ${name}`);
  return [...m[1].matchAll(/(\w+)\??:/g)].map((x) => x[1]);
}
/** Mọi tệp .ts / .html của module. */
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

test('service ↔ api.yaml + controller: đủ 18 endpoint; Xuất = blob + RAW_ERROR; In qua mutation pipe; KHÔNG create / edit / delete / import', () => {
  const svc = src('operations-report.service.ts');
  const api = readFileSync(join(SPEC, 'api.yaml'), 'utf8');
  const ctl = beFile('Controllers/OperationsReportController.cs');
  const apiRoutes = [...api.matchAll(/^\s+route:\s*(\w+)/gm)].map((x) => x[1]);
  const ctlRoutes = [...ctl.matchAll(/\[Http(?:Get|Post)\("(\w+)"\)\]/g)].map((x) => x[1]);
  assert.equal(apiRoutes.length, 18);
  assert.deepEqual([...ctlRoutes].sort(), [...apiRoutes].sort(), 'controller = api.yaml');
  for (const r of apiRoutes) assert.match(svc, new RegExp(`['"]/${r}['"]`), `service gọi ${r}`);
  assert.match(svc, /'\/api\/main\/OperationsReport'/);
  assert.match(svc, /exportReport[\s\S]*?responseType: 'blob', observe: 'response', context: new HttpContext\(\)\.set\(RAW_ERROR, true\)/);
  assert.match(svc, /printReport[\s\S]*?applyMutationPipe\(this\.http\.post/);
  assert.match(svc, /printPdf\(cmd[\s\S]*?applyMutationPipe[\s\S]*?'\/PrintPdf'/);
  assert.match(src('parts/operations-report-page.base.ts'), /printPdf\(buildOutputCommand\(key, this\.applied\)\)[\s\S]*?printReportPdf\(file\)/);
  assert.doesNotMatch(src('parts/operations-report-page.base.ts'), /window\.print\(\);/);
  assert.doesNotMatch(svc, /\b(create|edit|delete|import)\s*\(/i);
  assert.doesNotMatch(svc, /hotelId/i, 'A-83: không gửi HotelId');
});

test('quyền: controller = Index · Detail · Export · Print = OPERATIONS_REPORT_ROLE_ACTIONS = script sso-112; nút / hộp gắn ĐÚNG hành động', () => {
  const ctl = beFile('Controllers/OperationsReportController.cs');
  const actions = [...new Set([...ctl.matchAll(/\[AuthorizePermission\("(\w+)"\)\]/g)].map((x) => x[1]))].sort();
  const model = src('operations-report.model.ts');
  const fe = /OPERATIONS_REPORT_ROLE_ACTIONS = \[([^\]]+)\]/.exec(model)[1].match(/'(\w+)'/g).map((s) => s.slice(1, -1)).sort();
  assert.deepEqual(fe, actions);
  const sql = readFileSync(join(REPO, 'scripts', 'sql', '2026-12-01_sso-112_operations-report.sql'), 'utf8');
  for (const a of actions) assert.match(sql, new RegExp(`\\(N'OperationsReport', N'${a}'`), `sso-112 có ${a}`);
  const base = src('parts/operations-report-page.base.ts');
  assert.match(base, /moduleName = 'OperationsReport'/);
  assert.match(base, /showExport\(\): boolean \{ return hasExport\(this\.reportKey\) && this\.hasRole\(this\.roleKey\['Export'\]\)/);
  assert.match(base, /showPrint\(\): boolean \{ return hasPrint\(this\.reportKey\) && this\.hasRole\(this\.roleKey\['Print'\]\)/);
  assert.match(base, /exportReport\(\)[\s\S]*?!this\.showExport/);
  assert.match(base, /print\(\)[\s\S]*?!this\.showPrint/);
  assert.match(base, /failClosedRoleKeys\(this\.roleKey, declared, OPERATIONS_REPORT_ROLE_ACTIONS\)/);
  assert.match(src('ledger/operations-report-ledger.component.ts'), /canOpenDeposit\(row[^)]*\): boolean \{ return this\.hasRole\(this\.roleKey\['Detail'\]\) && canOpenDeposit\(row\)/);
  assert.match(src('ledger/operations-report-ledger.component.ts'), /canOpenCity\(row[^)]*\): boolean \{ return this\.hasRole\(this\.roleKey\['Detail'\]\) && canOpenCityLedger\(row\)/);
  assert.match(src('stock/operations-report-stock.component.ts'), /canOpen\(row[^)]*\): boolean \{ return this\.hasRole\(this\.roleKey\['Detail'\]\) && canOpenStockMovements\(row\)/);
  const tb = src('parts/operations-report-toolbar.component.ts');
  assert.match(tb, /@if \(host\.showExport\)/);
  assert.match(tb, /@if \(host\.showPrint\)/);
});

test('route: `operations-report` = RouterLink sso-112; 6 route ↔ 6 báo cáo ↔ component có thật', () => {
  const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
  const sql = readFileSync(join(REPO, 'scripts', 'sql', '2026-12-01_sso-112_operations-report.sql'), 'utf8');
  assert.match(sql, /N'operations-report', 0, 1\)/, 'RouterLink = operations-report');
  const tabs = src('operations-report-entries.ts');
  const tabPaths = [...tabs.matchAll(/path: \[([^\]]+)\]/g)].map((x) => x[1].match(/'([\w-]+)'/g).map((s) => s.slice(1, -1)).join('/'));
  assert.equal(tabPaths.length, 6);
  for (const p of tabPaths) {
    const m = new RegExp(`path: '${p}',[\\s\\S]*?import\\('\\./([^']+)'\\)\\.then\\(c => c\\.(\\w+)\\)`).exec(routes);
    assert.ok(m, `route ${p}`);
    const file = join(APP, 'features', 'main', `${m[1]}.ts`);
    assert.ok(existsSync(file), `tệp ${m[1]}`);
    assert.match(readFileSync(file, 'utf8'), new RegExp(`export class ${m[2]}\\b`));
  }
  assert.equal(tabPaths[0], 'operations-report');
});

test('DTO FE = DTO BE (đủ trường); enum FE = BE; khoá GET ⊂ Query BE (lessons #23); thân Xuất = OutputCommand; danh sách BE gắn binder dấu phẩy', () => {
  const dtoDir = join('Application', 'DTO');
  for (const name of ['ContextDTO', 'HeaderDTO', 'OptionDTO', 'GuestLedgerRowDTO', 'DepositRowDTO', 'DepositBillDTO', 'CityLedgerRowDTO', 'CityLedgerDetailRowDTO', 'ArrivalRowDTO',
    'ArrivalGroupRowDTO', 'ArrivalSummaryDTO', 'ArrivalPageDTO', 'TopServiceDTO', 'DailyFlashDTO', 'StockRowDTO', 'StockMovementRowDTO', 'TomorrowRowDTO', 'DashboardDTO',
    'DashboardRevenueDTO', 'DashboardPreviousDTO', 'DashboardTrendDayDTO', 'DashboardForwardNightDTO',
    'InternalControlRowDTO', 'InternalStockRowDTO', 'InternalControlDTO', 'PrintDTO', 'PageDTO']) {
    const be = csProps(join(dtoDir, `OperationsReport${name}.cs`)).sort();
    const fe = tsFields(`OperationsReport${name}`).sort();
    assert.deepEqual(fe, be, `OperationsReport${name}`);
  }
  // Gói B (GetOverview): model của khối nằm ở parts/operations-dashboard.model.ts, tên FE bắt đầu bằng «Overview».
  for (const [be, fe] of [['OverviewDTO', 'OperationsReportOverviewDTO'], ['MovementDTO', 'OverviewMovementDTO'], ['RoomMixDTO', 'OverviewRoomMixDTO'], ['AttentionDTO', 'OverviewAttentionDTO']]) {
    assert.deepEqual(tsFields(fe, join('parts', 'operations-dashboard.model.ts')).sort(), csProps(join(dtoDir, `OperationsReport${be}.cs`)).sort(), fe);
  }
  assert.deepEqual(tsFields('OperationsReportOutputCommand').sort(), csProps(join('Application', 'Command', 'OperationsReportOutputCommand.cs')).sort());
  const enumValues = (rel, name) => {
    const t = beFile(rel);
    const body = new RegExp(`enum ${name}[^{]*\\{([\\s\\S]*?)\\}`).exec(t)[1];
    return Object.fromEntries([...body.matchAll(/(\w+)\s*=\s*(\d+)/g)].map((x) => [x[1], +x[2]]));
  };
  const model = src('operations-report.model.ts');
  const feConst = (name) => Object.fromEntries([...new RegExp(`${name} = \\{([\\s\\S]*?)\\}`).exec(model)[1].matchAll(/(\w+): (\d+)/g)].map((x) => [x[1], +x[2]]));
  assert.deepEqual(feConst('OPERATIONS_REPORT_KIND'), enumValues('Domain/EOperationsReportKind.cs', 'EOperationsReportKind'));
  assert.deepEqual(feConst('OPERATIONS_DATA_STATE'), enumValues('Domain/EOperationsDataState.cs', 'EOperationsDataState'));
  assert.deepEqual(feConst('STOCK_LEVEL'), enumValues('Domain/EStockLevel.cs', 'EStockLevel'));
  assert.deepEqual(feConst('STOCK_MOVEMENT_TYPE'), enumValues('Domain/StockMovement.cs', 'EStockMovementType'));
  assert.deepEqual(feConst('RESERVATION_ROOM_STATUS'), enumValues('Domain/Reservation.cs', 'EReservationRoomStatus'));
  // Khoá tham số GET mà buildQuery / hộp chi tiết ghi ⊂ thuộc tính Query BE tương ứng.
  const util = src('operations-report.util.ts');
  const keysOf = (fnName) => {
    const body = new RegExp(`export function ${fnName}\\([\\s\\S]*?\\n\\}`).exec(util)[0];
    return [...new Set([...body.matchAll(/(?:put(?:Ids)?\(q, |q\[)'(\w+)'/g), ...body.matchAll(/\{ (\w+): row\.\w+ \}/g), ...body.matchAll(/, (reservationId): row\./g)].map((x) => x[1]))];
  };
  const cmd = (n) => csProps(join('Application', 'Command', `${n}.cs`));
  const allQuery = new Set([...cmd('OperationsReportGuestLedgerQuery'), ...cmd('OperationsReportDepositQuery'), ...cmd('OperationsReportCityLedgerQuery'), ...cmd('OperationsReportArrivalQuery'),
    ...cmd('OperationsReportDayQuery'), ...cmd('OperationsReportStockQuery'), ...cmd('OperationsReportInternalControlQuery')]);
  for (const k of keysOf('buildQuery')) assert.ok(allQuery.has(k), `buildQuery ghi '${k}' — BE không đọc`);
  for (const k of keysOf('cityLedgerDetailQuery')) assert.ok(cmd('OperationsReportCityLedgerDetailQuery').includes(k), `M3 '${k}'`);
  for (const k of keysOf('stockMovementsQuery')) assert.ok(cmd('OperationsReportStockMovementQuery').includes(k), `M8 '${k}'`);
  assert.ok(cmd('OperationsReportArrivalRoomsQuery').includes('reservationId'));
  assert.ok(cmd('OperationsReportReservationQuery').includes('reservationId'));
  // A-131 mục 1: FE gửi danh sách GET dạng «1,2» ⇒ MỌI List<int> của Query / Command BE phải gắn binder dấu phẩy + bộ đổi JSON.
  assert.match(util, /function putIds[\s\S]*?ids\.join\(','\)/);
  for (const n of ['OperationsReportArrivalQuery', 'OperationsReportStockQuery', 'OperationsReportStockMovementQuery', 'OperationsReportOutputCommand']) {
    const t = beFile(join('Application', 'Command', `${n}.cs`));
    const lists = [...t.matchAll(/((?:\s*\[[^\]]+\]\s*)*)\s*public List<int>\? (\w+)/g)];
    assert.ok(lists.length > 0, n);
    for (const l of lists) {
      assert.match(l[1], /\[ModelBinder\(BinderType = typeof\(CommaSeparatedIntListBinder\)\)\]/, `${n}.${l[2]} thiếu binder dấu phẩy`);
      assert.match(l[1], /\[JsonConverter\(typeof\(CommaSeparatedListJsonConverter\)\)\]/, `${n}.${l[2]} thiếu bộ đổi JSON`);
    }
  }
});

test('cột: khoá ⊂ trường DTO; cột screens.yaml ⊂ cột đã khai; Ghi chú biến động KHÔNG vào bản in; cột Tác vụ không in', () => {
  const cols = src('parts/operations-report-columns.ts');
  const fnBody = (name) => new RegExp(`export function ${name}\\([\\s\\S]*?\\n\\}`).exec(cols)[0];
  const keysIn = (body) => [...new Set([...body.matchAll(/(?:money|count|percent|quantity|text)(?:<\w+>)?\('(\w+)'/g), ...body.matchAll(/\{ key: '(\w+)'/g)].map((x) => x[1]))]
    .filter((k) => k !== 'stt' && k !== 'actions');
  const map = {
    guestLedgerColumns: 'OperationsReportGuestLedgerRowDTO', depositColumns: 'OperationsReportDepositRowDTO', cityLedgerColumns: 'OperationsReportCityLedgerRowDTO',
    depositBillColumns: 'OperationsReportDepositBillDTO', cityLedgerDetailColumns: 'OperationsReportCityLedgerDetailRowDTO', arrivalColumns: 'OperationsReportArrivalRowDTO',
    arrivalGroupColumns: 'OperationsReportArrivalGroupRowDTO', topServiceColumns: 'OperationsReportTopServiceDTO', stockColumns: 'OperationsReportStockRowDTO',
    stockMovementColumns: 'OperationsReportStockMovementRowDTO', tomorrowColumns: 'OperationsReportTomorrowRowDTO', internalControlColumns: 'OperationsReportInternalControlRowDTO',
    internalStockColumns: 'OperationsReportInternalStockRowDTO',
  };
  const declared = {};
  for (const [fn, dto] of Object.entries(map)) {
    const fields = tsFields(dto);
    declared[dto] = keysIn(fnBody(fn));
    for (const k of declared[dto]) assert.ok(fields.includes(k), `${fn}: '${k}' không có ở ${dto}`);
  }
  const screens = readFileSync(join(SPEC, 'screens.yaml'), 'utf8');
  for (const block of screens.split(/\n\s+- kind: readonly-table/).slice(1)) {
    const dto = /dto: (\w+)/.exec(block)[1];
    const fields = [...block.split(/\n\s+- kind:/)[0].matchAll(/\{ field: (\w+) \}/g)].map((x) => x[1]);
    for (const fld of fields) assert.ok(declared[dto]?.includes(fld), `screens.yaml ${dto}.${fld} chưa có cột`);
  }
  const print = src('parts/operations-report-print.component.ts');
  assert.doesNotMatch(print, /stockMovementColumns/, 'R-15-09-23: Ghi chú biến động không in');
  assert.match(print, /withoutActions\(guestLedgerColumns\(\)\)/);
  assert.match(print, /withoutActions\(depositColumns\(\)\)/);
  assert.match(print, /arrivalColumns\(this\.tab, [^,]+, false\)/);
});

test('chạy: mở màn KHÔNG tự chạy (trừ Dashboard); Xem chụp bộ lọc; Xuất / In / hộp dùng bộ lọc ĐÃ chụp; đổi khách sạn dừng lượt cũ + đóng hộp (lessons #14, #25)', () => {
  const base = src('parts/operations-report-page.base.ts');
  const init = /override ngOnInit\(\) \{([\s\S]*?)\n  \}/.exec(base)[1];
  assert.doesNotMatch(init, /view\(|search\(/, 'UI-15-05-3: không tự chạy');
  assert.match(base, /override searchPage\(\): void \{\s*if \(!this\.viewed \|\| !this\.applied\)/);
  assert.match(base, /this\.applied = this\.snapshot\(this\.filter\)/);
  assert.match(base, /buildOutputCommand\(key, this\.applied\)/g);
  assert.doesNotMatch(base, /buildOutputCommand\([^)]*this\.filter/);
  assert.match(base, /readPage\(this\.applied!, pageIndex, pageSize\)/);
  assert.match(base, /rxFilter\(\(\) => !mustStop\(this\.destroyed, turn, this\.turn, gen, this\.generation\)\)/);
  assert.match(base, /if \(change\.kind !== 'account'\)[\s\S]*?this\.generation\+\+;[\s\S]*?this\.applied = null;/);
  const awaits = [...base.matchAll(/await firstValueFrom[^\n]*\n\s*if \(mustStop\(/g)];
  assert.equal(awaits.length, 2, 'dừng sau await của Xuất và In');
  assert.match(src('dashboard/operations-report-dashboard.component.ts'), /afterContext\([^)]*\): void \{\s*this\.can = this\.permissions\(\);\s*if \(!this\.viewBlockKey\) this\.view\(\);/, 'R-15-10-6: Dashboard tự nạp');
  for (const page of ['ledger/operations-report-ledger', 'arrival/operations-report-arrival', 'daily-flash/operations-report-daily-flash', 'stock/operations-report-stock', 'internal-control/operations-report-internal-control']) {
    assert.doesNotMatch(src(`${page}.component.ts`), /afterContext\([^)]*\): void \{[^}]*this\.view\(\)/, `${page} không tự chạy`);
  }
  for (const q of [/cityLedgerDetailQuery\(this\.applied, row/, /depositDetailQuery\(row\)/]) assert.match(src('ledger/operations-report-ledger.component.ts'), q);
  assert.match(src('arrival/operations-report-arrival.component.ts'), /arrivalRoomsQuery\(this\.applied, row/);
  assert.match(src('stock/operations-report-stock.component.ts'), /stockMovementsQuery\(this\.applied, row/);
  assert.match(src('parts/operations-report-detail-dialog.base.ts'), /if \(change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(\);/);
  assert.match(src('internal-control/operations-report-internal-control.component.ts'), /onView\(\): void \{\s*this\.stockPageIndex = 1;/);
});

test('hộp: M2 dialog-md · M3 dialog-lg · M5 / M8 dialog-xl; footer chỉ «Đóng»; đọc bằng endpoint đúng', () => {
  assert.match(src('ledger/operations-report-ledger.component.ts'), /OperationsReportDepositDetailComponent, [\s\S]*?'dialog-md'/);
  assert.match(src('ledger/operations-report-ledger.component.ts'), /OperationsReportCityLedgerDetailComponent, [\s\S]*?'dialog-lg'/);
  assert.match(src('arrival/operations-report-arrival.component.ts'), /OperationsReportArrivalRoomsComponent, [\s\S]*?'dialog-xl'/);
  assert.match(src('stock/operations-report-stock.component.ts'), /OperationsReportStockMovementsComponent, [\s\S]*?'dialog-xl'/);
  const pairs = { 'deposit-detail/operations-report-deposit-detail': 'depositDetail', 'city-ledger-detail/operations-report-city-ledger-detail': 'cityLedgerDetail',
    'arrival-rooms/operations-report-arrival-rooms': 'arrivalDepartureRooms', 'stock-movements/operations-report-stock-movements': 'stockMovements' };
  for (const [f, fn] of Object.entries(pairs)) {
    assert.match(src(`${f}.component.ts`), new RegExp(`this\\.service\\.${fn}\\(params\\)`));
    const html = src(`${f}.component.html`);
    assert.match(html, /<mat-dialog-actions align="end">\s*<g-button[^>]*\(click\)="close\(\)">\{\{ 'operations-report\.close' \| translate \}\}<\/g-button>\s*<\/mat-dialog-actions>/);
  }
});

test('i18n: vi / en cùng khoá; đủ khoá mã dùng; câu KHỚP câu máy chủ', () => {
  const v = vi();
  const e = en();
  assert.deepEqual(Object.keys(v), ['operations-report']);
  assert.deepEqual(flat(e).sort(), flat(v).sort());
  const missing = [];
  for (const file of files()) {
    const t = code(readFileSync(file, 'utf8'));
    for (const mm of t.matchAll(/'(operations-report\.[\w.-]*\w)'/g)) {
      const k = mm[1];
      if (/\.(?:col|err|viewBlock|block|tabs|statuses|summary|empty|viewModes|balanceKinds|dataState)$/.test(k)) continue;
      if (get(v, k) === undefined) missing.push(`${k} (${file})`);
    }
  }
  assert.deepEqual(missing, []);
  for (const code2 of ['DATE_REQUIRED', 'DATE_ORDER', 'DATE_AFTER_SYSTEM', 'DATE_AFTER_SYSTEM_DAY', 'DATE_AFTER_SYSTEM_STOCK', 'RANGE_TOO_LONG', 'KEYWORD_TOO_SHORT', 'KEYWORD_TOO_LONG', 'TOO_MANY_WAREHOUSES']) {
    assert.equal(typeof get(v, `operations-report.err.${code2}`), 'string', code2);
  }
  for (const b of ['noRole', 'loadingContext', 'noContext', 'noSystemDate', 'filter', 'running']) assert.equal(typeof get(v, `operations-report.viewBlock.${b}`), 'string');
  for (const b of ['notViewed', 'failed', 'running']) assert.equal(typeof get(v, `operations-report.block.${b}`), 'string');
  const rules = beFile('Application/OperationsReportRules.cs');
  const msg = (n) => new RegExp(`${n} = "([^"]+)"`).exec(rules)[1];
  const fn = (n) => new RegExp(`${n}\\(DateTime systemDate\\) => \\$"([^"]+)"`).exec(rules)[1].replace('{Day(systemDate)}', '{{day}}');
  assert.equal(get(v, 'operations-report.err.DATE_REQUIRED'), msg('MsgDateRequired'));
  assert.equal(get(v, 'operations-report.err.DATE_ORDER'), msg('MsgDateOrder'));
  assert.equal(get(v, 'operations-report.err.RANGE_TOO_LONG'), msg('MsgRangeTooLong'));
  assert.equal(get(v, 'operations-report.err.KEYWORD_TOO_SHORT'), msg('MsgKeywordTooShort'));
  assert.equal(get(v, 'operations-report.err.DATE_AFTER_SYSTEM_STOCK'), msg('MsgStockAfterSystem'));
  assert.equal(get(v, 'operations-report.err.DATE_AFTER_SYSTEM_DAY'), fn('MsgDayAfterSystem'));
  assert.equal(get(v, 'operations-report.err.DATE_AFTER_SYSTEM'), fn('MsgToAfterSystem'));
  assert.equal(get(v, 'operations-report.ledger.asOfAfterSystem'), fn('MsgAsOfAfterSystem'));
  assert.equal(get(v, 'operations-report.noSystemDate'), msg('MsgNoSystemDate'));
  assert.equal(get(v, 'operations-report.loadFailed'), msg('MsgReportFailed'));
  assert.equal(get(v, 'operations-report.roomDayNotConfigured'), msg('MsgRoomDayNotConfigured'));
  assert.equal(get(v, 'operations-report.ledger.depositNote'), msg('MsgDepositNote'));
  assert.equal(get(v, 'operations-report.dashboard.roomRevenueMissing'), msg('MsgRoomRevenueMissing'));
  // Nhãn ô Trạng thái = nhãn máy chủ (OperationsReportRules.StatusLabel).
  assert.equal(get(v, 'operations-report.arrival.statuses.0.1'), 'Due in');
  assert.equal(get(v, 'operations-report.arrival.statuses.1.3'), 'Due out');
  assert.match(rules, /Booked => "Due in"/);
  assert.match(rules, /Checkin => departures \? "Due out" : "In-house"/);
});

test('an toàn + vệ sinh khuôn: không window.open / innerHTML / kho trình duyệt; biểu đồ + CSS riêng CHỈ ở Dashboard (dev duyệt); không chỗ giữ chỗ lạc', () => {
  for (const file of files()) {
    const raw = readFileSync(file, 'utf8');
    const t = code(raw);
    assert.doesNotMatch(t, /window\.open\(|innerHTML|bypassSecurityTrust|localStorage|sessionStorage|\beval\(/, file);
    // Dashboard M9 (dev duyệt 2026-12-16): ECharts CHỈ ở lớp nền biểu đồ + hai khối có biểu đồ; CSS riêng CHỈ ở trang Dashboard và khối `ops-dash-*`. Năm báo cáo còn lại giữ luật cũ.
    const chartFile = /parts[\\/]ops-dash-(chart\.base|trend\.component|forward\.component)\.ts$/.test(file);
    const ownCss = /parts[\\/]ops-dash-[\w-]+\.component\.ts$|dashboard[\\/]operations-report-dashboard\.component\.ts$/.test(file);
    if (!chartFile) assert.doesNotMatch(t, /echarts|chart\.js|ng2-charts|ngx-charts/i, `${file}: không thư viện biểu đồ ngoài khối biểu đồ Dashboard`);
    assert.doesNotMatch(t, /chart\.js|ng2-charts|ngx-charts/i, `${file}: chỉ ECharts của dự án`);
    // Đợt 6 (dev duyệt 2026-12-09): DUY NHẤT thanh lọc dùng một tệp CSS chung `report-filter.scss` (hàng ô rộng theo nội dung); màn khác vẫn không CSS riêng.
    const allowed = /operations-report-toolbar\.component\.ts$/.test(file) ? t.replace("styleUrl: '../../report-filter/report-filter.scss',", '') : t;
    if (!ownCss) assert.doesNotMatch(allowed, /styleUrls?:|styles:\s*\[/, `${file}: không CSS riêng`);
    else assert.doesNotMatch(t, /#[0-9a-f]{3,8}\b(?![\w-])[^'"`]*;|rgba?\(|!important|::ng-deep/i, `${file}: CSS trong tệp chỉ dùng token lõi`);
    assert.doesNotMatch(raw, /\$\{\{|TODO|FIXME|scriptssql|\{\{\s*\}\}/, `${file}: chỗ giữ chỗ lạc`);
  }
  assert.equal(existsSync(join(DIR, 'operations-report.component.scss')), false);
  // Tệp .scss của Dashboard: token lõi — không màu cứng, không ép độ ưu tiên, không xuyên khung.
  const sheets = ['parts', 'dashboard'].flatMap((d) => readdirSync(join(DIR, d)).filter((f) => f.endsWith('.scss')).map((f) => join(d, f)));
  assert.ok(sheets.length >= 2);
  for (const rel of sheets) assert.doesNotMatch(code(read(rel)), /#[0-9a-f]{3,8}\b|rgba?\(|!important|::ng-deep/i, rel);
});
