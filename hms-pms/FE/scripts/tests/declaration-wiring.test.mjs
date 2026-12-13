// =============================================================================
// declaration-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Khai báo lưu trú #37: NỐI DÂY giữa component / mẫu HTML / service / route / i18n và hàm thuần, đối chiếu MÃ BE thật:
//   (1) service ↔ DeclarationController: mọi route của controller có hàm gọi đúng đường; lệnh ghi qua mutation pipe; KHÔNG create / edit / delete / import;
//   (2) quyền: AuthorizePermission của controller = DECLARATION_ROLE_ACTIONS = script sso-108; route `declaration` = RouterLink trỏ màn gộp; tám đường cũ CHUYỂN HƯỚNG về màn gộp; không còn mẫu;
//   (3) ô lọc `param` (lessons #23) ⊂ thuộc tính lệnh tìm của BE (khoảng ngày `arrivalDate` / `date` ⇒ …From / …To);
//   (4) DTO / lệnh FE = BE (tên trường); thân lệnh dựng bằng hàm thuần ĐỦ trường (lessons #13);
//   (5) RequestIntent ở hộp Xuất / hộp xử lý / Thử lại: next TRƯỚC khi gọi, settle khi settled, reject khi rejected, dừng sau await (lessons #22, #25); dấu qua hàm băm (DEV CHỐT 4);
//   (6) hộp giao công an: `logViewNext = true` CHỈ trong view() (decisions #16), không ghi URL; in chỉ bản danh sách; (7) i18n vi / en cùng khoá, đủ mọi khoá chữ thuần dùng ở mã;
//   (8) không localStorage / sessionStorage / window.open thẳng; lưới tắt hàng tìm có FIND-NA.
//   Giới hạn: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO ngoài cây git: `DECLARATION_WIRING_DIR` (thư mục module FE), `DECLARATION_WIRING_ROUTES` (main.routes.ts).
//   Chạy: `node --test scripts/tests/declaration-wiring.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.DECLARATION_WIRING_DIR || join(APP, 'features', 'main', 'declaration');
const ROUTES_FILE = process.env.DECLARATION_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const REPO = join(ROOT, '..');
const BE = join(REPO, 'BE', 'Modules', 'App.Modules.PMS');
const SSO = join(REPO, 'scripts', 'sql', '2026-12-01_sso-108_declaration.sql');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const read = (...p) => code(raw(...p));

const service = read(DIR, 'declaration.service.ts');
const model = read(DIR, 'declaration.model.ts');
const util = read(DIR, 'declaration.util.ts');
const files = {
  m1: read(DIR, 'declaration.component.ts'), m1Html: raw(DIR, 'declaration.component.html'),
  m2: read(DIR, 'detail', 'declaration-detail.component.ts'), m2Html: raw(DIR, 'detail', 'declaration-detail.component.html'),
  m4b: read(DIR, 'parts', 'declaration-batches-box.component.ts'), m4bHtml: raw(DIR, 'parts', 'declaration-batches-box.component.html'),
  m5: read(DIR, 'export-confirm', 'declaration-export-confirm.component.ts'),
  m6: read(DIR, 'export-result', 'declaration-export-result.component.ts'),
  m8: read(DIR, 'process-dialog', 'declaration-process-dialog.component.ts'),
  m11: read(DIR, 'process-result', 'declaration-process-result.component.ts'),
  m13: read(DIR, 'parts', 'declaration-personal-box.component.ts'), m13Html: raw(DIR, 'parts', 'declaration-personal-box.component.html'),
  m16: read(DIR, 'parts', 'declaration-police-box.component.ts'), m16Html: raw(DIR, 'parts', 'declaration-police-box.component.html'),
  quick: read(DIR, 'parts', 'declaration-quick-filters.component.ts'), notice: read(DIR, 'parts', 'declaration-notice.component.ts'),
  print: read(DIR, 'parts', 'declaration-print.ts'),
};
const routes = read(ROUTES_FILE);
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
const controller = raw(BE, 'Controllers', 'DeclarationController.cs');

const leaves = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`]));
/** Thuộc tính public của một lớp C# (camelCase), không gồm lớp cha. */
const csProps = (file) => [...raw(file).matchAll(/public\s+(?!class\b|enum\b|interface\b|static\b|async\b|override\b|const\b)[\w<>?,[\]]+\s+(\w+)\s*\{/g)].map((x) => x[1].charAt(0).toLowerCase() + x[1].slice(1));
/** Trường của một interface TS trong declaration.model.ts (kèm interface cha cùng tệp). */
const tsFields = (name) => {
  const body = new RegExp(`export interface ${name}(?: extends (\\w+))? \\{([\\s\\S]*?)\\n\\}`).exec(model);
  assert.ok(body, `thiếu interface ${name}`);
  const own = [...body[2].matchAll(/^\s+(\w+)\??:/gm)].map((x) => x[1]);
  return body[1] ? [...tsFields(body[1]), ...own] : own;
};
const sameSet = (a, b, msg) => assert.deepEqual([...new Set(a)].sort(), [...new Set(b)].sort(), msg);

test('service ↔ controller: mọi route BE có đường gọi ở FE; ghi qua mutation pipe; KHÔNG create / edit / delete / import', () => {
  const beRoutes = [...controller.matchAll(/\[Http(?:Get|Post)\("([A-Za-z]+)(?:\/\{id\})?"\)\]/g)].map((x) => x[1]);
  assert.equal(beRoutes.length, 21, 'controller có 21 route (api.yaml: 20 action + SearchHistory)');
  const retired = ['SearchExportable', 'SearchProcessing', 'SearchOverdue'];   // máy chủ giữ, màn gộp không gọi nữa (đợt gộp 2026-12-13)
  for (const r of retired) {
    assert.ok(beRoutes.includes(r), `BE phải GIỮ /${r}`);
    assert.ok(!service.includes(`/${r}`), `FE không còn gọi /${r}`);
  }
  for (const r of beRoutes) {
    if (r === 'SearchPaged' || retired.includes(r)) continue;   // SearchPaged = BaseCrudService.searchPaged
    assert.ok(service.includes(`'/${r}'`) || service.includes(`/${r}/`) || service.includes(`/${r}'`), `service thiếu đường /${r}`);
  }
  for (const w of ['Refresh', 'Export', 'PrintGuestList']) assert.match(service, new RegExp(`send\\('/${w}'`), `${w} phải qua send (mutation pipe)`);
  assert.match(service, /private send<T>[\s\S]*?applyMutationPipe/);
  assert.match(service, /confirm: '\/Confirm', reportError: '\/ReportError', retry: '\/Retry', redeclare: '\/Redeclare'/);
  assert.doesNotMatch(service, /\b(create|edit|delete|importExcel)\s*\(/);
});

test('quyền: controller = DECLARATION_ROLE_ACTIONS = sso-108; route declaration = RouterLink; đường cũ chuyển hướng về màn gộp; mẫu đã xoá', () => {
  const perms = [...new Set([...controller.matchAll(/AuthorizePermission\("(\w+)"\)/g)].map((x) => x[1]))];
  const fe = /DECLARATION_ROLE_ACTIONS = \[([^\]]+)\]/.exec(model)[1].match(/'(\w+)'/g).map((s) => s.slice(1, -1));
  sameSet(perms, fe, 'quyền FE ≠ BE');
  if (existsSync(SSO)) {
    const sql = raw(SSO);
    for (const p of fe) assert.match(sql, new RegExp(`N'Declaration', N'${p}'`), `sso-108 thiếu quyền ${p}`);
    assert.match(sql, /RouterLink declaration/);
  }
  assert.match(routes, /path: 'declaration',[^\n]*\n\s*loadComponent: \(\) => import\('\.\/declaration\/declaration\.component'\)\.then\(c => c\.DeclarationComponent\)/);
  for (const path of ['export', 'export/batches', 'process', 'overdue', 'personal-data', 'personal-data/pending', 'personal-data/expired', 'guest-list']) {
    const block = new RegExp(`path: 'declaration/${path.replace(/\//g, '\\/')}',\\s*canActivate: \\[[^\\n]*declarationRedirectUrl\\(state\\.url\\)\\)\\],\\s*children: \\[\\],`);
    assert.match(routes, block, `declaration/${path} phải chuyển hướng về màn gộp`);
  }
  const sampleRoutes = read(join(DIR, '..', '..', 'sample', 'sample.routes.ts'));
  assert.doesNotMatch(sampleRoutes, /declaration/i, 'mẫu đã chuyển sang màn thật — bỏ route mẫu');
  assert.ok(!existsSync(join(DIR, '..', '..', 'sample', 'declaration')), 'thư mục mẫu đã xoá');
});

test('ô lọc `param` (lessons #23) ⊂ thuộc tính lệnh tìm của BE; chip gọi Count; nút bật / tắt nằm ở tham số (Xóa bộ lọc đặt lại được)', () => {
  const cmd = (n) => csProps(join(BE, 'Application', 'Command', `${n}.cs`));
  const base = ['pageIndex', 'pageSize', 'sortBy', 'sortType'];
  const expand = (p) => (p === 'arrivalDate' ? ['arrivalDateFrom', 'arrivalDateTo'] : p === 'date' ? ['dateFrom', 'dateTo'] : [p]);
  const check = (src, allowed, name) => {
    const params = [...src.matchAll(/param: '(\w+)'/g)].map((x) => x[1]);
    assert.ok(params.length > 0, `${name}: không thấy ô lọc`);
    for (const p of params) for (const k of expand(p)) assert.ok(allowed.includes(k), `${name}: param ${p} ⇒ ${k} không có trong lệnh BE`);
  };
  const search = [...cmd('DeclarationSearchCommand'), ...base];
  check(files.m1, search, 'màn gộp');
  check(files.m13, [...cmd('DeclarationPersonalDataSearchCommand'), ...base], 'hộp dữ liệu cá nhân');
  for (const key of ['overdueOnly', 'showObsolete', 'onlyCheckinReverted', 'exportId']) assert.ok(search.includes(key), `lệnh tìm BE thiếu ${key}`);
  assert.match(files.m1, /initStatusChips\(\{ param: 'status', multi: true, order: STATUS_ORDER \}[\s\S]*?this\.service\.count\(p\)/, 'chip màn gộp gọi Count');
  assert.match(files.m1, /toggleQuick\(key: DeclarationQuickKey\): void \{[\s\S]*?const p = this\.params as[\s\S]*?this\.search\(\);/, 'nút bật / tắt ghi vào params rồi tải lại');
  assert.match(files.m1, /exportCountParams\(filter\)/, 'số «Xuất tất cả» đếm theo cùng bộ lọc');
  assert.match(files.m1Html, /toolbar-actions[\s\S]*?\[overdueOnly\]="quickOn\('overdueOnly'\)"/);
  for (const [k, html] of [['m1', files.m1Html], ['m13', files.m13Html]]) assert.match(html, /\[paramKey\]="findKey\(col\)"/, `${k}: ô lọc phải dùng findKey`);
});

test('DTO / lệnh FE = BE (tên trường); thân lệnh dựng ĐỦ trường', () => {
  const dto = (n) => csProps(join(BE, 'Application', 'DTO', `${n}.cs`));
  for (const n of ['DeclarationItemDTO', 'DeclarationExportBatchDTO', 'DeclarationHistoryDTO', 'DeclarationRefreshResultDTO', 'DeclarationRowResultDTO', 'DeclarationExportResultDTO',
    'DeclarationProcessResultDTO', 'DeclarationOverdueCountsDTO', 'DeclarationFilterDefaultsDTO', 'DeclarationPersonalDataItemDTO', 'DeclarationGuestListRowDTO', 'DeclarationGuestListPrintDTO']) {
    sameSet(tsFields(n), dto(n), `${n} lệch BE`);
  }
  sameSet(tsFields('DeclarationDetailDTO'), [...dto('DeclarationItemDTO'), ...dto('DeclarationDetailDTO')], 'DeclarationDetailDTO lệch BE');
  const cmd = (n) => csProps(join(BE, 'Application', 'Command', `${n}.cs`));
  sameSet(tsFields('DeclarationExportCommand'), cmd('DeclarationExportCommand'));
  sameSet(tsFields('DeclarationProcessCommand'), cmd('DeclarationProcessCommand'));
  sameSet(tsFields('DeclarationRefreshCommand'), cmd('DeclarationRefreshCommand'));
  sameSet(tsFields('DeclarationGuestListCommand'), [...cmd('DeclarationGuestListCommand'), 'pageIndex', 'pageSize']);
  const exportBody = /export function buildExportCommand[\s\S]*?return \{([\s\S]*?)\};/.exec(util)[1];
  for (const f of cmd('DeclarationExportCommand')) assert.match(exportBody, new RegExp(`\\b${f}\\b`), `buildExportCommand thiếu ${f}`);
  const processBody = /export function buildProcessCommand[\s\S]*?return \{([\s\S]*?)\};/.exec(util)[1];
  for (const f of cmd('DeclarationProcessCommand')) assert.match(processBody, new RegExp(`\\b${f}\\b`), `buildProcessCommand thiếu ${f}`);
  const enumBe = raw(BE, 'Domain', 'EStayDeclarationStatus.cs');
  for (const [k, v] of Object.entries({ Incomplete: 0, Ready: 1, Exported: 2, Declared: 3, Error: 4 })) {
    assert.match(enumBe, new RegExp(`${k} = ${v}`));
    assert.match(model, new RegExp(`${k}: ${v}`));
  }
});

test('RequestIntent ở hộp Xuất / hộp xử lý / Thử lại: next TRƯỚC gọi, settle / reject theo kết cục, dừng sau await; dấu không chữ tự do; IN_PROGRESS giữ mã', () => {
  for (const [name, src, call] of [['M5', files.m5, 'this.service.exportDeclaration('], ['M8', files.m8, 'this.service.process('], ['retry ở màn gộp', files.m1, "this.service.process('retry'"]]) {
    const next = src.indexOf('.next(');
    const send = src.indexOf(call);
    assert.ok(next > 0 && send > next, `${name}: intent.next phải đứng trước khi gọi API`);
    assert.match(src, /if \(outcome\.settled\) \w*\.?intent\.settle\(attempt\.requestId\);|if \(outcome\.settled\) intent\.settle\(attempt\.requestId\);/, `${name}: thiếu settle`);
    assert.match(src, /else if \(outcome\.rejected\) [\w.]*intent\.reject\(attempt\.requestId\);/, `${name}: thiếu reject`);
    assert.match(src, /mustStop\(/, `${name}: thiếu dừng sau await`);
    assert.match(src, /readCommandOutcome\(res\)/);
  }
  assert.match(files.m5, /exportFingerprint\(/);
  assert.match(files.m8, /processFingerprint\(/);
  const fpBody = (name) => (util.match(new RegExp(`export function ${name}[\\s\\S]*?\\n}`)) ?? [''])[0];
  assert.ok(fpBody('processFingerprint').length > 0 && !/textDigest|cmd\.text|cmd\.keyword/.test(fpBody('processFingerprint')), 'dấu xử lý KHÔNG chứa chữ tự do, kể cả dạng băm (A-130)');
  assert.ok(/textDigest\(cmd\.keyword\)/.test(fpBody('exportFingerprint')) && !/(?<!textDigest\()cmd\.keyword/.test(fpBody('exportFingerprint')), 'dấu xuất chỉ chứa từ khoá dạng băm');
  assert.match(files.m5, /if \(outcome\.code === DECLARATION_IN_PROGRESS\) \{[\s\S]*?return;\s*\}\s*if \(outcome\.settled\)/, 'M5: IN_PROGRESS giữ mã — kiểm TRƯỚC settle / reject (A-130 mục 1)');
  assert.match(files.m5, /pendingKey\('declaration', [\s\S]*?'export'\)/);
  assert.match(files.m8, /buildProcessCommand\(/);
  assert.match(files.m1, /filter: \{ \.\.\.this\.loadedFilter \}/, 'xuất theo bộ lọc của LƯỢT TẢI (lessons #14)');
  assert.match(files.m1, /const rows = \[\.\.\.this\.selection\.selected\]\.filter\(/, 'xử lý theo dòng đang chọn đủ điều kiện (lessons #19)');
  assert.match(files.m1, /selection\.selected\.filter\(\(r\) => r\.canExport\)/, 'xuất theo dòng chọn: chỉ dòng máy chủ cho');
  assert.match(files.m1, /sameHotel\(this\.dataHotel, this\.roleContext\.currentDepartment\)\) return;/, 'đồng bộ tài khoản cùng khách sạn không xoá bộ lọc (lessons #14)');
});

test('hộp giao công an: logView chỉ khi bấm Xem; không ghi URL; chưa Xem thì không tải; in chỉ bản danh sách; một mục «Tất cả» cho Quốc tịch', () => {
  const sets = [...files.m16.matchAll(/this\.logViewNext = true/g)];
  assert.equal(sets.length, 1, 'logViewNext = true đúng một chỗ');
  const viewFn = /\n  view\(\): void \{([\s\S]*?)\n  \}/.exec(files.m16)[1];
  assert.match(viewFn, /this\.logViewNext = true/);
  assert.match(files.m16, /const logView = this\.logViewNext;\s*this\.logViewNext = false;/, 'cờ phải tắt ngay sau lượt đầu');
  assert.match(files.m16, /override isChangeUrl = false/);
  assert.match(files.m16, /if \(!this\.viewed \|\| !this\.applied\) \{/);
  assert.match(files.m16, /buildGuestListCommand\(a\.range, a\.nationalityKind, a\.declarationState, a\.roomCode, false, 1, DECLARATION_GUEST_LIST_MAX\)/, 'Xuất / In: không logView, mọi dòng');
  assert.match(files.m16, /filter\(\(id\) => id !== DECLARATION_NATIONALITY_KIND\.All\)/, 'Quốc tịch: «Tất cả» chỉ là mục rỗng của ô chọn');
  assert.doesNotMatch(files.m16Html, /g-text--warning/);
  assert.match(files.m16, /printSheetOnly\(/);
  assert.match(files.print, /classList\.add\(PRINTING_CLASS\)[\s\S]*?view\.print\(\)/);
  const styles = read(join(APP, '..', 'styles.scss'));
  assert.match(styles, /body\.pms-printing > :not\(\.pms-print-root\) \{ display: none; \}/, 'kiểu in của app chỉ để lại bản sao bản in');
});

test('i18n: vi / en cùng khoá; mọi khoá chữ thuần dùng ở mã có bản dịch', () => {
  const vk = leaves(vi).sort();
  sameSet(vk, leaves(en), 'vi / en lệch khoá');
  const all = Object.values(files).join('\n') + util + model + raw(DIR, 'parts', 'declaration-pills.ts') + raw(DIR, 'export-result', 'declaration-export-result.component.html');
  const used = [...all.matchAll(/['"`](declaration\.[A-Za-z0-9_.]+)['"`]/g)].map((x) => x[1]).filter((k) => !k.endsWith('.'));
  const missing = [...new Set(used)].filter((k) => !vk.includes(k));
  assert.deepEqual(missing, [], `thiếu khoá: ${missing.join(', ')}`);
  for (const a of ['confirm', 'reportError', 'redeclare']) for (const s of ['title', 'note', 'ok']) assert.ok(vk.includes(`declaration.processDialog.${a}.${s}`));
  for (const a of ['confirm', 'reportError', 'retry', 'redeclare']) assert.ok(vk.includes(`declaration.result.title.${a}`));
  for (let i = 0; i <= 4; i++) assert.ok(vk.includes(`declaration.statuses.${i}`));
  for (const c of ['KHONG_DOC_DUOC_GIAY_TO', 'LOI_TAO_FILE', 'CONG_TU_CHOI', 'other']) assert.ok(vk.includes(`declaration.errorCodes.${c}`), `thiếu tên mã lỗi ${c}`);
  for (let v = 0; v <= 2; v++) assert.ok(vk.includes(`declaration.personal.empty${v}`));
  for (const r of ['noSystemDate', 'running', 'required', 'inverted', 'tooLarge']) assert.ok(vk.includes(`declaration.refresh.block.${r}`));
});

test('bảo mật / bố cục: không kho trình duyệt thẳng, không window.open; lưới tắt hàng tìm có FIND-NA', () => {
  const all = Object.values(files).join('\n') + service + util;
  assert.doesNotMatch(all, /\blocalStorage\b|\bsessionStorage\b|window\.open\(|innerHTML|bypassSecurityTrust/);
  for (const html of [files.m4bHtml, files.m16Html]) {
    const idx = html.indexOf('[isShowFindRow]="false"');
    assert.ok(idx > 0, 'hộp lô và hộp giao công an tắt hàng tìm');
    const before = html.slice(0, idx).split('\n').slice(-3).join('\n');
    assert.match(before, /FIND-NA:\s*\S/, 'lưới tắt hàng tìm phải có FIND-NA ngay trước');
  }
  assert.doesNotMatch(files.m1 + files.m4b + files.m13, /exportExcel\(|openImportDialog\(|bulkDelete\(/, 'KHÔNG Xuất Excel / Nhập / Xoá ở màn gộp, hộp lô, hộp dữ liệu cá nhân');
});

test('rà soát 2026-12-13: xem lô = Index / tải = Export · «Xuất tất cả» giữ số khi cùng bộ lọc · «Tải lại» nạp cả số đếm · tên người làm · dọn bản in · đổi chip bỏ dòng cũ', () => {
  assert.match(files.m1, /openBatches\(\): void \{\s*if \(!this\.hasRole\(this\.roleKey\['Index'\]\)\) return;/);
  assert.match(files.m1, /this\.openBatches\(\), \{ role: this\.roleKey\['Index'\]/);
  assert.match(files.m4b, /role: this\.roleKey\['Export'\]/);
  const loadAll = files.m1.match(/private loadExportAllCount[\s\S]*?\n  }/)[0];
  assert.match(loadAll, /if \(key !== this\.exportAllKey\) this\.dropExportAllCount\(\);/);
  assert.doesNotMatch(loadAll, /this\.exportAllN = 0/, 'không đặt 0 trước mỗi lần đếm');
  assert.match(loadAll, /error: \(\) => \{ this\.dropExportAllCount\(\)/);
  assert.match(files.m1, /reloadWithCounts\(\): void \{\s*this\.search\(\);\s*this\.loadCounts\(\);/);
  assert.match(files.m1, /override get basePageActions\(\)[\s\S]{0,200}reloadWithCounts/);
  assert.match(files.m1, /this\.headerActions = [\s\S]{0,200}reloadWithCounts/);
  assert.match(files.m2, /userId === 0 \? 'declaration\.systemUser' : 'declaration\.unknownUser'/);
  assert.match(files.print, /export function printSheetOnly[\s\S]*?clearPrintSheet\(\);/);
  assert.match(files.m16, /onDestroy\(clearPrintSheet\)/);
  assert.match(files.m13, /setView\(view: number\): void \{[\s\S]*?this\.listData = \[\];[\s\S]*?this\.search\(\);/);
});

test('đổi khách sạn: ba hộp kết quả đóng như các hộp còn lại (lessons #14)', () => {
  const refresh = read(DIR, 'refresh-result', 'declaration-refresh-result.component.ts');
  for (const [name, src] of [['kết quả xuất', files.m6], ['kết quả xử lý', files.m11], ['kết quả làm mới', refresh]]) {
    assert.match(src, /private readonly openedHotel = this\.roleContext\.currentDepartment;/, name);
    assert.match(src, /override onContextChanged\(change: ContextChange\): void \{\s*super\.onContextChanged\(change\);\s*if \(change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(null\);/, name);
  }
});
