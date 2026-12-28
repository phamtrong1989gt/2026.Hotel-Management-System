// =============================================================================
// revenue-report-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Báo cáo doanh thu #46: NỐI DÂY giữa component / mẫu HTML / service / route / i18n và hàm thuần,
// đối chiếu MÃ BE thật (RevenueReportController, DTO / Query / Command RevenueReport*, RevenueReportRules, ERevenueReportKind) và spec (api.yaml, screens.yaml, script sso-110 + sso-132):
//   (1) service ↔ api.yaml + controller: đủ 18 endpoint, Xuất lấy blob + lỗi thô, In qua mutation pipe, KHÔNG create / edit / delete / import;
//   (2) quyền: controller = Index · Detail · Export · Print · Reconciliation · ReconciliationExport = REVENUE_REPORT_ROLE_ACTIONS = script sso-110 + sso-132; nút / hộp chi tiết gắn ĐÚNG hành động; route `revenue-report` = RouterLink; 7 route ↔ 7 tab;
//   (3) DTO / enum FE = BE; khoá cột bảng ⊂ trường DTO; cột screens.yaml ⊂ cột đã khai; (4) mở màn KHÔNG tự chạy; Xuất / In dùng bộ lọc ĐÃ chụp; đổi khách sạn dừng lượt cũ;
//   (5) i18n vi / en cùng khoá, đủ khoá mã dùng, câu lỗi KHỚP máy chủ; (6) Ghi chú giao dịch KHÔNG vào bản in; hộp M6 toàn màn hình không footer; vệ sinh khuôn.
//   Vì sao đọc chuỗi: cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó». Giới hạn: KHÔNG dựng component / gọi BE / xem trình duyệt.
//   Đột biến thử trên BẢN SAO ngoài cây git: đặt `REVENUE_REPORT_WIRING_DIR` (thư mục module FE), `REVENUE_REPORT_WIRING_ROUTES` (main.routes.ts).
//   Chạy: `node --test scripts/tests/revenue-report-wiring.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.REVENUE_REPORT_WIRING_DIR || join(APP, 'features', 'main', 'revenue-report');
const ROUTES_FILE = process.env.REVENUE_REPORT_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const REPO = join(ROOT, '..');
const BE = join(REPO, 'BE', 'Modules', 'App.Modules.PMS');
const SPEC = join(REPO, '_contracts', 'modules', 'RevenueReport');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const read = (...p) => code(raw(...p));

const PAGES = {
  occupancy: ['occupancy', 'revenue-report-occupancy'],
  adr: ['adr', 'revenue-report-adr'],
  revpar: ['revpar', 'revenue-report-revpar'],
  service: ['service-revenue', 'revenue-report-service-revenue'],
  night: ['night-audit', 'revenue-report-night-audit'],
  source: ['source', 'revenue-report-source'],
  reconciliation: ['reconciliation', 'revenue-report-reconciliation'],
  m2: ['occupancy-detail', 'revenue-report-occupancy-detail'],
  m6: ['service-revenue-detail', 'revenue-report-service-revenue-detail'],
};
const ts = Object.fromEntries(Object.entries(PAGES).map(([k, [d, f]]) => [k, read(DIR, d, `${f}.component.ts`)]));
const html = Object.fromEntries(Object.entries(PAGES).map(([k, [d, f]]) => [k, read(DIR, d, `${f}.component.html`)]));
const service = read(DIR, 'revenue-report.service.ts');
const model = read(DIR, 'revenue-report.model.ts');
const util = read(DIR, 'revenue-report.util.ts');
const base = read(DIR, 'parts', 'revenue-report-page.base.ts');
const toolbar = read(DIR, 'parts', 'revenue-report-toolbar.component.ts');
const tabs = read(DIR, 'parts', 'revenue-report-tabs.component.ts');
const columns = read(DIR, 'parts', 'revenue-report-columns.ts');
const print = read(DIR, 'parts', 'revenue-report-print.component.ts');
const printHtml = read(DIR, 'parts', 'revenue-report-print.component.html');
const blocks = read(DIR, 'parts', 'revenue-report-night-audit-blocks.component.ts');
const blocksHtml = read(DIR, 'parts', 'revenue-report-night-audit-blocks.component.html');
const routes = read(ROUTES_FILE);
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
const controller = raw(BE, 'Controllers', 'RevenueReportController.cs');
const rules = raw(BE, 'Application', 'RevenueReportRules.cs');
const sso = raw(REPO, 'scripts', 'sql', '2026-12-01_sso-110_revenue-report.sql');
const sso132 = raw(REPO, 'scripts', 'sql', '2026-12-20_sso-132_revenue-report-reconciliation.sql');
const apiYaml = raw(SPEC, 'api.yaml');
const screensYaml = raw(SPEC, 'screens.yaml');

const leaves = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`]));
/** Thuộc tính public của một lớp C# (camelCase; bỏ dòng `class`, thuộc tính tính toán `=>` vẫn tính). */
const csProps = (file) => [...raw(file).replace(/\[[\w.]*JsonIgnore\]\s*public[^\n]+\n/g, '').matchAll(/public\s+(?!class\b|enum\b|interface\b|static\b|async\b|override\b|sealed\b)[\w<>?,[\]]+\s+(\w+)\s*(?:\{|=>)/g)].map((x) => x[1].charAt(0).toLowerCase() + x[1].slice(1));
/** Trường của một interface TS trong revenue-report.model.ts. */
const tsFields = (name) => {
  const one = new RegExp(`export interface ${name}(?:<\\w+>)? \\{([^\\n]*)\\}\\s*$`, 'm').exec(model);   // khai một dòng
  const body = one ?? new RegExp(`export interface ${name}(?:<\\w+>)? \\{([\\s\\S]*?)\\n\\}`).exec(model);
  assert.ok(body, `thiếu interface ${name}`);
  return [...body[1].matchAll(/(?:^|[{;]|\n)\s*(\w+)\??:/g)].map((x) => x[1]);
};
/** Thân một hàm `export function <name>` của tệp cột. */
const fnBody = (name) => {
  const start = columns.indexOf(`export function ${name}(`);
  assert.ok(start >= 0, `thiếu ${name}`);
  const next = columns.indexOf('export function ', start + 10);
  return columns.slice(start, next < 0 ? undefined : next);
};
/** Khoá cột khai trong một hàm cột (`key: 'x'` + `money('x'` / `count('x'` / `percent('x'` / `quantity('x'` + nhãn Tạm tính). */
const colKeys = (name) => {
  const body = fnBody(name);
  const keys = [...body.matchAll(/key: '(\w+)'/g), ...body.matchAll(/(?:money|count|percent|quantity)(?:<\w+>)?\('(\w+)'/g)].map((x) => x[1]);
  if (/provisional\(t\)/.test(body)) keys.push('provisional');
  return [...new Set(keys)].filter((k) => k !== 'stt');
};
/** Các khoá i18n `revenue-report.xxx` viết NGUYÊN VĂN trong mã (bỏ khoá ghép). */
const usedKeys = (...texts) => [...new Set(texts.flatMap((t) => [...t.matchAll(/['"`](revenue-report\.[A-Za-z0-9_.-]+)['"`]/g)].map((x) => x[1])))].filter((k) => !k.endsWith('.'));
const msg = (name) => new RegExp(`${name} = "([^"]+)"`).exec(rules)[1];

test('service ↔ api.yaml + controller: đủ 18 endpoint; Xuất = blob + RAW_ERROR; In qua mutation pipe; KHÔNG create / edit / delete / import', () => {
  const routesBe = [...controller.matchAll(/\[Http(Get|Post)\("(\w+)"\)\]/g)].map((x) => x[2]);
  const routesSpec = [...apiYaml.matchAll(/^\s+route: (\w+)/gm)].map((x) => x[1]);
  assert.equal(routesBe.length, 18);
  assert.deepEqual([...routesBe].sort(), [...routesSpec].sort());
  for (const r of routesBe) assert.match(service, new RegExp(`'/${r}'`), `service thiếu /${r}`);
  assert.match(service, /'\/api\/main\/RevenueReport'/);
  assert.match(service, /exportReport\(cmd: RevenueReportOutputCommand\)[\s\S]*?responseType: 'blob'[\s\S]*?RAW_ERROR, true/);
  assert.match(service, /printReport\(cmd: RevenueReportOutputCommand\)[\s\S]*?applyMutationPipe/);
  assert.match(service, /printPdf\(cmd: RevenueReportOutputCommand\)[\s\S]*?applyMutationPipe[\s\S]*?'\/PrintPdf'/);
  assert.match(service, /viewPdf\(cmd: RevenueReportOutputCommand\)[\s\S]*?applyMutationPipe[\s\S]*?'\/ViewPdf'/);
  assert.match(service, /exportReconciliation\(cmd: RevenueReportReconciliationExportCommand\)[\s\S]*?'\/ExportReconciliation'[\s\S]*?responseType: 'blob'[\s\S]*?RAW_ERROR, true/);
  assert.doesNotMatch(service, /override\s+(create|edit|delete|importExcel|searchPaged)\b|\bcreate\(|\bedit\(|\bdelete\(/);
  assert.doesNotMatch(service, /hotelId/i, 'HotelId KHÔNG do client gửi (A-83)');
});

test('quyền: controller = REVENUE_REPORT_ROLE_ACTIONS = script sso-110 + sso-132; nút / hộp gắn ĐÚNG hành động', () => {
  const acts = [...new Set([...controller.matchAll(/AuthorizePermission\("(\w+)"\)/g)].map((x) => x[1]))].sort();
  assert.deepEqual(acts, ['Detail', 'Export', 'Index', 'Print', 'Reconciliation', 'ReconciliationExport']);
  const fe = /REVENUE_REPORT_ROLE_ACTIONS = \[([^\]]+)\]/.exec(model)[1].match(/'(\w+)'/g).map((s) => s.slice(1, -1)).sort();
  assert.deepEqual(fe, acts);
  for (const a of acts) assert.match(sso + sso132, new RegExp(`\\(N'RevenueReport', N'${a}'`), `script SSO thiếu ${a}`);
  // ba endpoint Detail ⇔ ba lối mở dùng quyền Detail
  const detailRoutes = [...controller.matchAll(/AuthorizePermission\("Detail"\)\]\s*\[HttpGet\("(\w+)"\)/g)].map((x) => x[1]).sort();
  assert.deepEqual(detailRoutes, ['GetNightAuditTransactions', 'GetOccupancyDetail', 'GetServiceRevenueDetail']);
  assert.match(ts.occupancy, /canOpen\(row[^)]*\): boolean \{\s*return this\.hasRole\(this\.roleKey\['Detail'\]\)/);
  assert.match(ts.service, /canOpen\(row[^)]*\): boolean \{\s*return this\.hasRole\(this\.roleKey\['Detail'\]\)/);
  assert.match(ts.night, /this\.report && this\.hasRole\(this\.roleKey\['Detail'\]\)\) this\.search\(\)/);
  assert.match(html.night, /\[class\.is-hidden\]="!viewed \|\| failed \|\| !hasRole\(roleKey\['Detail'\]\)"/);
  // Xuất ⇔ Export, In ⇔ Print (nút + hàm)
  assert.match(toolbar, /@if \(host\.hasRole\(host\.roleKey\[host\.exportAction\]\)\) \{[\s\S]*?host\.exportReport\(\)/);
  assert.match(toolbar, /@if \(host\.printable && host\.hasRole\(host\.roleKey\['Print'\]\)\) \{[\s\S]*?host\.print\(\)/);
  assert.match(base, /async exportReport\(\)[\s\S]*?this\.hasRole\(this\.roleKey\[this\.exportAction\]\)/);
  assert.match(base, /readonly exportAction: string = 'Export';/);
  // F-15-11: quyền Xem / Xuất RIÊNG, không «In»; tab chỉ hiện khi có quyền (fail-closed)
  assert.match(ts.reconciliation, /override readonly exportAction: string = 'ReconciliationExport';/);
  assert.match(ts.reconciliation, /override readonly printable: boolean = false;/);
  assert.match(ts.reconciliation, /return this\.hasRole\(this\.roleKey\['Reconciliation'\]\) \? super\.viewBlockKey : 'revenue-report\.viewBlock\.noRole';/);
  assert.match(tabs, /action: 'Reconciliation' \}/);
  assert.match(tabs, /return !!key && CheckRolesDirective\.allowed\(key, this\.roleContext\.allowActions\);/);
  assert.match(ts.reconciliation, /roleKeyOf\(this\.roleContext, 'EInvoice', 'Index'\);\s*return !!key && CheckRolesDirective\.allowed/);
  assert.match(base, /async print\(\)[\s\S]*?this\.hasRole\(this\.roleKey\['Print'\]\)/);
  assert.match(base, /failClosedRoleKeys\(this\.roleKey, declared, REVENUE_REPORT_ROLE_ACTIONS\)/);
  assert.match(base, /moduleName = 'RevenueReport'/);
});

test('route: `revenue-report` = RouterLink sso-110; 7 route ↔ 7 tab ↔ component có thật', () => {
  assert.match(sso, /N'payments', N'revenue-report'/);
  const paths = [...routes.matchAll(/path: '(revenue-report[^']*)',[^\n]*\n\s*loadComponent: \(\) => import\('\.\/([^']+)'\)\.then\(c => c\.(\w+)\)/g)];
  assert.equal(paths.length, 7);
  for (const [, , file, cls] of paths) {
    assert.ok(existsSync(join(DIR, '..', `${file}.ts`)), `thiếu tệp ${file}`);
    assert.match(raw(DIR, '..', `${file}.ts`), new RegExp(`export class ${cls} `));
  }
  const tabPaths = [...tabs.matchAll(/path: \[([^\]]+)\]/g)].map((x) => x[1].match(/'([^']+)'/g).map((s) => s.slice(1, -1)).join('/'));
  assert.deepEqual([...tabPaths].sort(), paths.map((p) => p[1]).sort());
});

test('DTO FE = DTO BE (đủ trường); ERevenueReportKind / EReservationRoomStatus FE = BE', () => {
  const dtoDir = join(BE, 'Application', 'DTO');
  for (const name of ['Adr', 'Revpar', 'Occupancy', 'OccupancyDetail', 'Service', 'Source', 'Transaction', 'Payment', 'Shift', 'Check', 'Seal'].map((n) => `RevenueReport${n}RowDTO`)
    .concat(['RevenueReportContextDTO', 'RevenueReportClosedDayDTO', 'RevenueReportHeaderDTO', 'RevenueReportMismatchDTO', 'RevenueReportNightAuditDTO', 'RevenueReportOptionDTO', 'RevenueReportPageDTO', 'RevenueReportPrintDTO', 'RevenueReportReconciliationDTO', 'RevenueReportReconciliationRowDTO', 'RevenueReportUnbilledRowDTO'])) {
    const fe = tsFields(name);
    for (const p of csProps(join(dtoDir, `${name}.cs`))) assert.ok(fe.includes(p), `${name} thiếu ${p}`);
  }
  assert.deepEqual(tsFields('RevenueReportReconciliationExportCommand').sort(), csProps(join(BE, 'Application', 'Command', 'RevenueReportReconciliationExportCommand.cs')).sort());
  const out = tsFields('RevenueReportOutputCommand');
  assert.deepEqual([...out].sort(), csProps(join(BE, 'Application', 'Command', 'RevenueReportOutputCommand.cs')).sort());
  const kinds = Object.fromEntries([...raw(BE, 'Domain', 'ERevenueReportKind.cs').matchAll(/(\w+) = (\d+)/g)].map((x) => [x[1], Number(x[2])]));
  for (const [k, v] of Object.entries(kinds)) assert.match(model, new RegExp(`\\b${k}: ${v},`), `kind ${k}`);
  const status = /enum EReservationRoomStatus[^{]*\{([\s\S]*?)\}/.exec(raw(BE, 'Domain', 'Reservation.cs'))[1];
  const sv = Object.fromEntries([...status.matchAll(/(\w+) = (\d+)/g)].map((x) => [x[1], Number(x[2])]));
  assert.match(model, new RegExp(`RESERVATION_ROOM_STATUS = \\{ NoShow: ${sv.NoShow}, Booked: ${sv.Booked}, Cancel: ${sv.Cancel}, Checkin: ${sv.Checkin}, Checkout: ${sv.Checkout} \\}`));
  assert.match(model, new RegExp(`REVENUE_REPORT_PAGE_SIZE = ${/DefaultPageSize = (\d+)/.exec(rules)[1]};`));
  assert.match(model, new RegExp(`REVENUE_REPORT_MAX_DAYS = ${/MaxDays = (\d+)/.exec(rules)[1]};`));
  assert.match(model, /REVENUE_REPORT_PAGE_SIZES: readonly number\[\] = \[20, 50, 100\]/);
});

test('cột: khoá ⊂ trường DTO; cột screens.yaml ⊂ cột đã khai; Ghi chú giao dịch KHÔNG vào bản in (decisions #14)', () => {
  const map = {
    occupancyColumns: 'RevenueReportOccupancyRowDTO', adrColumns: 'RevenueReportAdrRowDTO', revparColumns: 'RevenueReportRevparRowDTO', serviceRevenueColumns: 'RevenueReportServiceRowDTO',
    sourceColumns: 'RevenueReportSourceRowDTO', occupancyDetailColumns: 'RevenueReportOccupancyDetailRowDTO', serviceDetailColumns: 'RevenueReportTransactionRowDTO',
    nightAuditTransactionColumns: 'RevenueReportTransactionRowDTO', nightAuditServiceColumns: 'RevenueReportServiceRowDTO', nightAuditPaymentColumns: 'RevenueReportPaymentRowDTO',
    nightAuditShiftColumns: 'RevenueReportShiftRowDTO', nightAuditCheckColumns: 'RevenueReportCheckRowDTO', nightAuditSealColumns: 'RevenueReportSealRowDTO',
    unbilledBillColumns: 'RevenueReportUnbilledRowDTO',
  };
  for (const [fn, dto] of Object.entries(map)) {
    const fields = tsFields(dto);
    for (const k of colKeys(fn)) assert.ok(fields.includes(k), `${fn}: cột ${k} không có ở ${dto}`);
  }
  const screenCols = (name) => {
    const start = screensYaml.indexOf(`- name: ${name}\n`);
    const next = screensYaml.indexOf('\n  - name: ', start + 5);
    return [...screensYaml.slice(start, next < 0 ? undefined : next).matchAll(/\{ field: (\w+) \}/g)].map((x) => x[1]);
  };
  const declared = (fns) => new Set(fns.flatMap(colKeys));
  const cases = {
    RevenueOccupancy: ['occupancyColumns'], RevenueAdr: ['adrColumns'], RevenueRevpar: ['revparColumns'], RevenueServiceRevenue: ['serviceRevenueColumns'], RevenueBySource: ['sourceColumns'],
    RevenueOccupancyDetail: ['occupancyDetailColumns'], RevenueServiceRevenueDetail: ['serviceDetailColumns'],
  };
  // M8: bảng nhóm thuế suất là HTML tay (khoá ô ở component), bảng bill là g-simple-table
  const reconciliationCols = new Set(['label', ...[...ts.reconciliation.matchAll(/key: '(\w+)'/g)].map((x) => x[1]), ...colKeys('unbilledBillColumns')]);
  const reconciliationScreen = screenCols('RevenueReconciliation');
  assert.equal(reconciliationScreen.length, 17);
  for (const f of reconciliationScreen) assert.ok(reconciliationCols.has(f), `RevenueReconciliation: thiếu cột ${f}`);
  for (const [screen, fns] of Object.entries(cases)) {
    const have = declared(fns);
    for (const f of screenCols(screen)) if (f !== 'mismatch') assert.ok(have.has(f), `${screen}: thiếu cột ${f}`);
  }
  // M7: bảng giao dịch đủ cột screens; khối đầu báo cáo có trên màn (khối tám thẻ)
  const naCols = declared(['nightAuditTransactionColumns']);
  for (const f of ['id', 'createdDate', 'bookingReference', 'roomCode', 'page', 'serviceName', 'quantity', 'total', 'transactionKind', 'note']) assert.ok(naCols.has(f), `M7 thiếu ${f}`);
  for (const f of ['available', 'sold', 'occupancyPercent', 'arrivals', 'departures', 'roomRevenue', 'adr', 'revpar', 'debtChange', 'deposit']) assert.match(blocksHtml, new RegExp(`data\\.${f}\\b`), `M7 thiếu ${f}`);
  assert.doesNotMatch(print + printHtml + blocks + blocksHtml, /nightAuditTransactionColumns|transactionColumns/);
  // M5: cột Lệch hiện bằng nhãn «Lệch n đồng» cạnh Tổng cộng
  assert.match(html.service, /@if \(row\.mismatch\) \{[^}]*revenue-report\.mismatchLabel/);
});

test('chạy: mở màn KHÔNG tự chạy; Xem chụp bộ lọc; Xuất / In / lật trang dùng bộ lọc ĐÃ chụp; đổi khách sạn dừng lượt cũ (lessons #14, #25)', () => {
  assert.match(base, /override searchPage\(\): void \{\s*if \(!this\.viewed \|\| !this\.applied\) \{/);
  assert.match(base, /view\(\): void \{\s*if \(this\.viewBlockKey\) return;\s*this\.generation\+\+;\s*this\.applied = \{ \.\.\.this\.filter,/);
  assert.match(base, /this\.readPage\(this\.applied!, pageIndex, pageSize\)/);
  assert.match(base, /firstValueFrom\(this\.requestExportFile\(this\.applied\)\)/);
  assert.match(base, /return this\.service\.exportReport\(buildOutputCommand\(this\.kind as RevenueReportKind, applied\)\);/);
  assert.match(base, /printPdf\(buildOutputCommand\(this\.kind as RevenueReportKind, applied\)\)/);
  assert.match(base, /const res = await firstValueFrom\(request\(this\.applied\)\);/);
  assert.match(ts.reconciliation, /return this\.service\.reconciliation\(\{ fromDate: applied\.fromDate, toDate: applied\.toDate, pageIndex, pageSize \}\)/);
  assert.match(ts.reconciliation, /return this\.service\.exportReconciliation\(\{ fromDate: applied\.fromDate, toDate: applied\.toDate \}\);/);
  assert.match(base, /rxFilter\(\(\) => !mustStop\(this\.destroyed, turn, this\.turn, gen, this\.generation\)\)/);
  assert.equal((base.match(/if \(mustStop\(this\.destroyed, turn, this\.turn, gen, this\.generation\)\) return;/g) ?? []).length >= 3, true, 'dừng sau mỗi await / lượt nạp');
  assert.match(base, /if \(change\.kind !== 'account'\)[\s\S]*?this\.generation\+\+;\s*this\.viewed = false;\s*this\.applied = null;/);
  assert.match(base, /isPathToParrams = false/);
  assert.match(base, /isChangeUrl = false/);
  assert.match(base, /resetFilter\(\): void \{ this\.filter = defaultFilter\(this\.kind, this\.context\); \}/);
  // vượt trần ⇒ dải g-note (không toast); lỗi khác ⇒ toast
  assert.match(base, /if \(message && isLimitMessage\(message\)\) this\.limitNote = message;\s*else if \(message\) this\.gSnack\.error/);
  assert.match(base, /if \(isLimitMessage\(message\)\) this\.limitNote = message;\s*else this\.gSnack\.error/);
  assert.match(toolbar, /@if \(host\.limitNote\) \{\s*<p class="g-note g-note--warn/);
  // In: tải PDF do máy chủ dựng, KHÔNG in bằng trình duyệt
  assert.match(base, /if \(!result\) \{[\s\S]*?\}\s*await deliver\(result\);/);
  assert.match(base, /\(file: ReportPdfFile\) => printReportPdf\(file\)/);
  assert.doesNotMatch(base, /window\.print\(\);/);
  // từng trang: đọc ĐÚNG endpoint của báo cáo qua buildQuery
  const reads = { occupancy: 'occupancy', adr: 'adr', revpar: 'revpar', service: 'serviceRevenue', source: 'revenueBySource' };
  for (const [page, fn] of Object.entries(reads)) assert.match(ts[page], new RegExp(`return this\\.service\\.${fn}\\(buildQuery\\(this\\.kind, applied, pageIndex, pageSize\\)\\)`), page);
  assert.match(ts.night, /this\.service\.nightAudit\(buildQuery\(this\.kind, applied, 1, this\.defaultPageSize\)\)/);
  assert.match(ts.night, /nightAuditTransactionQuery\(this\.applied\?\.date \?\? null, this\.report\?\.header\?\.readMark, pageIndex, pageSize\)/);
  // mỗi màn: thanh chọn báo cáo + hàng lọc chung + bảng có hàng Tổng
  for (const page of ['occupancy', 'adr', 'revpar', 'service', 'night', 'source', 'reconciliation']) {
    assert.match(html[page], /<app-revenue-report-tabs \[kind\]="kind" \/>/, page);
    assert.match(html[page], /<app-revenue-report-toolbar \[host\]="this">/, page);
    assert.match(html[page], /<mat-paginator class="paginator-table"[^>]*\(page\)="handlePage\(\$event\)"/, page);
  }
  for (const page of ['occupancy', 'adr', 'revpar', 'service', 'source']) assert.match(html[page], /\[footer\]="result\?\.total"/, page);
});

test('hộp M2 / M6: mở theo hàm thuần (đúng điều kiện), M2 dialog-xl có nút Đóng, M6 dialog-fullscreen KHÔNG footer (UL10); đổi khách sạn ⇒ đóng hộp', () => {
  assert.match(ts.occupancy, /occupancyDetailQuery\(this\.applied, row, 1, this\.defaultPageSize\)[\s\S]*?'dialog-xl'/);
  assert.match(ts.service, /serviceDetailQuery\(this\.applied, row, 1, this\.defaultPageSize, this\.result\?\.header\?\.readMark\)[\s\S]*?'dialog-fullscreen'/);   // M6 cùng mốc đọc của lần Xem (review #46)
  assert.match(ts.service, /mismatchUser\(m, this\.translate\.instant\('revenue-report\.systemUser'\)\)/);   // dải lệch hiện tên người ghi / «Hệ thống»
  assert.match(html.m2, /<mat-dialog-actions[\s\S]*?close\(\)/);
  assert.doesNotMatch(html.m6, /mat-dialog-actions|g-dialog-footer/);
  for (const d of [ts.m2, ts.m6]) assert.match(d, /if \(change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(\);/);
  assert.match(ts.m2, /this\.service\.occupancyDetail\(\{ \.\.\.this\.data\.dto\.query, pageIndex: this\.pageIndex, pageSize: this\.pageSize \}\)/);
  assert.match(ts.m6, /this\.service\.serviceRevenueDetail\(\{ \.\.\.this\.data\.dto\.query, pageIndex: this\.pageIndex, pageSize: this\.pageSize \}\)/);
  assert.match(ts.m6, /this\.footer = \{ quantity: r\.quantity \?\? null, netAmount: r\.netAmount, serviceCharge: r\.serviceCharge, tax: r\.tax, total: r\.total \}/);
});

test('chỉ số null ⇒ «—» (không «0%»): số ngoài bảng qua metricText; cột bảng không đổi null thành 0', () => {
  assert.match(base, /return metricText\(value, \(n\) => formatNumberText\(n, locale, \{ min: decimals, max: decimals \}\)\);/);
  assert.match(blocks, /return metricText\(value,/);
  assert.doesNotMatch(columns, /zeroText|\?\? 0\b/);
  for (const t of [...Object.values(html), blocksHtml, printHtml]) assert.doesNotMatch(t, /0%|\?\? 0 \}\}/);
});

test('i18n: vi / en cùng khoá; đủ khoá mã dùng; câu KHỚP câu máy chủ', () => {
  assert.deepEqual(leaves(en).sort(), leaves(vi).sort());
  const viKeys = new Set(leaves(vi));
  const all = [service, util, base, toolbar, tabs, columns, print, printHtml, blocks, blocksHtml, ...Object.values(ts), ...Object.values(html)];
  for (const k of usedKeys(...all)) if (k !== 'revenue-report.col') assert.ok(viKeys.has(k), `thiếu khoá ${k}`);   // `P` = tiền tố cột
  // nhãn cột dựng bằng `${P}.<nhãn>` / money('x', '<nhãn>')…
  const colLabels = [...columns.matchAll(/\$\{P\}\.(\w+)/g), ...columns.matchAll(/(?:money|count|percent|quantity)(?:<\w+>)?\('\w+', '(\w+)'\)/g)].map((x) => x[1]);
  for (const l of colLabels) assert.ok(viKeys.has(`revenue-report.col.${l}`), `thiếu nhãn cột ${l}`);
  // khoá ghép theo mã (`…viewModes.${id}`, `periodModes.`, `discountFilters.`)
  for (const [prefix, ids] of [['occupancy.viewModes', [0, 1]], ['service.viewModes', [0, 1]], ['source.viewModes', [0, 1]], ['periodModes', [0, 1]], ['service.discountFilters', [0, 1, 2]]]) {
    for (const id of ids) assert.ok(viKeys.has(`revenue-report.${prefix}.${id}`), `${prefix}.${id}`);
  }
  for (const k of ['ledger', 'invoice', 'diff', 'beforeTax', 'tax', 'total']) assert.ok(viKeys.has(`revenue-report.reconciliation.${k}`), `reconciliation.${k}`);
  for (const b of ['notViewed', 'failed', 'running']) assert.ok(viKeys.has(`revenue-report.block.${b}`), b);
  for (const b of /export type RevenueReportViewBlock = ([^;]+);/.exec(util)[1].match(/'(\w+)'/g).map((s) => s.slice(1, -1))) assert.ok(viKeys.has(`revenue-report.viewBlock.${b}`), b);
  for (const e of /export type RevenueReportFilterError = ([^;]+);/.exec(util)[1].match(/'(\w+)'/g).map((s) => s.slice(1, -1))) assert.ok(viKeys.has(`revenue-report.err.${e}`), e);
  const r = vi['revenue-report'];
  assert.equal(r.noSystemDate, msg('MsgNoSystemDate'));
  assert.equal(r.err.DATE_REQUIRED, msg('MsgDateRequired'));
  assert.equal(r.err.DATE_ORDER, msg('MsgDateOrder'));
  assert.equal(r.err.DATE_AFTER_SYSTEM_OCCUPANCY, msg('MsgOccupancyAfterSystem'));
  assert.equal(r.err.RANGE_TOO_LONG, msg('MsgRangeTooLong'));
  assert.equal(r.err.DATE_AFTER_SYSTEM_RECONCILIATION, msg('MsgReconciliationAfterSystem'));
  assert.equal(r.reconciliation.noInvoices, msg('MsgNoInvoiceNote'));
  assert.equal(r.loadFailed, msg('MsgReportFailed'));
  assert.equal(r.na.noClosedDay, msg('MsgNoClosedDay'));
  assert.equal(r.roomDayNotConfigured, msg('MsgRoomDayNotConfigured'));
  assert.equal(r.empty, msg('MsgNoData'));
  assert.equal(r.note.systemDay, msg('MsgSystemDayNote'));
  assert.equal(r.note.reopened, msg('MsgReopenedNote'));
  assert.equal(r.note.adjustment, msg('MsgAdjustmentNote'));
  assert.equal(r.note.roomTypeMoved, msg('MsgRoomTypeMovedNote'));
  assert.equal(r.source.ungrouped, msg('LabelUngrouped'));
  for (const key of ['periodModes', 'occupancy.viewModes', 'service.viewModes', 'source.viewModes']) {
    const node = key.split('.').reduce((n, p) => n[p], r);
    assert.ok(node['0'] && node['1'], key);
  }
  assert.ok(r.service.discountFilters['2']);
  assert.equal(r.roomStatus['3'], 'In-house');   // UI-15-01-15
  assert.equal(r.roomStatus['4'], 'Checked out');
});

test('an toàn + vệ sinh khuôn: không window.open / innerHTML / kho trình duyệt; không chỗ giữ chỗ lạc', () => {
  const all = [service, util, base, toolbar, tabs, columns, print, printHtml, blocks, blocksHtml, ...Object.values(ts), ...Object.values(html)];
  for (const t of all) {
    assert.doesNotMatch(t, /window\.open|innerHTML|bypassSecurityTrust|localStorage|sessionStorage|eval\(/);
  }
  for (const t of [printHtml, blocksHtml, ...Object.values(html)]) {
    assert.doesNotMatch(t, /\$\{/);
    assert.equal((t.match(/\{\{/g) ?? []).length, (t.match(/\}\}/g) ?? []).length);
  }
  assert.doesNotMatch(util, /from '@/, 'hàm thuần không kéo Angular / lõi');
});

test('Xem bản in: cùng quyền Print + bộ lọc đã chụp; thư viện viewer chỉ nạp khi dùng', () => {
  assert.match(base, /async preview\(\): Promise<void> \{\s*await this\.runPrint\([\s\S]*?viewPdf\(buildOutputCommand\(this\.kind as RevenueReportKind, applied\)\)[\s\S]*?openReportViewer\(this\.dialog, session, /);   // truyền CẢ phiên (mang cờ officeDownload), không chỉ mã phiên
  assert.match(base, /private async runPrint<T>[\s\S]*?if \(this\.outputBlockKey \|\| !this\.applied \|\| !this\.hasRole\(this\.roleKey\['Print'\]\)\) return;/);
  assert.match(toolbar, /@if \(host\.printable && host\.hasRole\(host\.roleKey\['Print'\]\)\) \{[\s\S]*?host\.preview\(\)[\s\S]*?host\.print\(\)/);
  const util = readFileSync(new URL('../../src/app/features/shared/report-view.util.ts', import.meta.url), 'utf8');
  assert.match(util, /await import\('@report-viewer\/report-viewer\.dialog\.component'\)/);
  assert.doesNotMatch(util, /^import [^\n]*@report-viewer/m, 'import tĩnh sẽ kéo DevExpress vào gói đầu');
});
