// =============================================================================
// e-invoice-dialogs-wiring.test.mjs — NỐI DÂY màn thật sau khi chuyển bản mẫu đã chốt (2026-12-15; decisions #31–#41; F-09-01 / F-09-02 / F-09-03):
//   (1) MỘT danh sách mọi trạng thái thay các tab; bốn route cũ chuyển hướng về `e-invoice`; các thư mục màn cũ không còn; mã ngoài `features/sample` không import tĩnh từ đó, route nạp lười bản mẫu phải chốt chỉ-dev (UL35);
//   (2) MỘT màn chi tiết cho mọi trạng thái + hộp chọn bill: Lưu ở ĐẦU hộp qua saveFlow của lõi, kiểm lỗi bằng LÕI (không «lỗi đầu», không cờ attempted / submitted, không tự focus khi mở),
//       khối lỗi chung chỉ cho lỗi không thuộc ô nào, ô nhập bảng truyền trackBy, không màu / cỡ cứng;
//   (3) hành vi giữ nguyên: ExpectedStamp, ý định gửi (RequestId), lệnh createDraft / editDraft, đổi khách sạn thì đóng, nút theo quyền (người chỉ xem không thấy nút sửa);
//   (4) tính năng mới: người mua theo kiểu (NĐ 254/2026), gom tiền phòng, điều chỉnh tay có chặn tổng lệch, tra cứu MST (nút «Tra cứu» + thẻ nguồn trên trang cấu hình, quyền riêng, fail-closed, không lộ khoá);
//   (5) i18n: vi và en cùng bộ khoá; mọi khoá được dùng đều có.
// Giới hạn: đọc chuỗi — KHÔNG dựng component / gọi BE / xem trình duyệt (ảnh chụp riêng).
// Đột biến thử trên BẢN SAO: đặt `EINVOICE_FE_DIR` (thư mục module) và `EINVOICE_APP_DIR` (src/app).
// Chạy: `node --test scripts/tests/e-invoice-dialogs-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs';
import { join, relative } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.EINVOICE_FE_DIR || join(APP, 'features', 'main', 'e-invoice');
const APP_DIR = process.env.EINVOICE_APP_DIR || APP;
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const read = (...p) => code(raw(...p));
const walk = (dir, out = []) => {
  for (const f of readdirSync(dir)) {
    const p = join(dir, f);
    if (statSync(p).isDirectory()) walk(p, out); else out.push(p);
  }
  return out;
};
const MODULE_FILES = walk(DIR);
const TS = MODULE_FILES.filter((f) => f.endsWith('.ts'));
const HTML = MODULE_FILES.filter((f) => f.endsWith('.html'));
const SCSS = MODULE_FILES.filter((f) => f.endsWith('.scss'));

const list = read(DIR, 'e-invoice.component.ts');
const form = read(DIR, 'form', 'e-invoice-form.component.ts');
const formHtml = read(DIR, 'form', 'e-invoice-form.component.html');
const formHtmlRaw = raw(DIR, 'form', 'e-invoice-form.component.html');
const pick = read(DIR, 'bill-pick', 'e-invoice-bill-pick.component.ts');
const pickHtml = read(DIR, 'bill-pick', 'e-invoice-bill-pick.component.html');
const formBase = read(DIR, 'e-invoice.draft-form.base.ts');
const dialogBase = read(DIR, 'e-invoice.dialog.base.ts');
const service = read(DIR, 'e-invoice.service.ts');
const model = read(DIR, 'e-invoice.model.ts');
const issuesHtml = read(DIR, 'parts', 'e-invoice-issues.component.html');
const lookupDialog = read(DIR, 'tax-lookup', 'tax-lookup-source.dialog.component.ts');
const lookupDialogHtml = read(DIR, 'tax-lookup', 'tax-lookup-source.dialog.component.html');
const lookupCard = read(DIR, 'tax-lookup', 'tax-lookup-source-card.component.ts');
const lookupCardHtml = read(DIR, 'tax-lookup', 'tax-lookup-source-card.component.html');
const lookupService = read(DIR, 'tax-lookup', 'tax-lookup.service.ts');
const providerHtml = read(APP_DIR, 'features', 'main', 'einvoice-provider', 'einvoice-provider.component.html');
const providerTs = read(APP_DIR, 'features', 'main', 'einvoice-provider', 'einvoice-provider.component.ts');
const routes = read(APP_DIR, 'features', 'main', 'main.routes.ts');
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
const leaves = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`]));

// UL35 theo luật lõi (fe-layout-lint; ui-design.prompt «Bản mẫu sample»): ngoài features/sample KHÔNG import tĩnh từ đó; `import('…sample…')` lười chỉ được
// nằm trong route có `canMatch` chốt `!environment.production` (mũi tên nội tuyến, hoặc hằng khai ngay trong tệp) ⇒ bản production không khớp route mẫu.
const SAMPLE_REF = /features\/sample|\.\.?\/sample\/|from\s*['"][^'"]*\/sample\/[^'"]*['"]/;
const DEV_ARROW = /\(\)\s*=>\s*!environment\.production\b/;
// Đối tượng `{ … }` gần nhất bao vị trí `at` (không thấy ⇒ chuỗi rỗng ⇒ coi như không có chốt).
const enclosingObject = (text, at) => {
  let open = at;
  for (let depth = 0; --open >= 0;) {
    if (text[open] === '}') depth++;
    else if (text[open] === '{' && depth-- === 0) break;
  }
  if (open < 0) return '';
  for (let i = open, depth = 0; i < text.length; i++) {
    if (text[i] === '{') depth++;
    else if (text[i] === '}' && --depth === 0) return text.slice(open, i + 1);
  }
  return '';
};
const devOnlyRoute = (text, at) => {
  const guard = /\bcanMatch\s*:\s*\[([^\]]*)\]/.exec(enclosingObject(text, at));
  if (!guard) return false;
  return DEV_ARROW.test(guard[1]) || guard[1].split(',').some((name) => /^\s*\w+\s*$/.test(name)
    && new RegExp(`\\bconst\\s+${name.trim()}\\s*=\\s*${DEV_ARROW.source}`).test(text));
};
// Tệp ngoài features/sample có rò bản mẫu không: bỏ các lượt nạp lười đã chốt đúng, còn nhắc tới thư mục mẫu là rò.
const leaksSample = (source) => {
  const text = code(source);
  const allowed = [...text.matchAll(/\bimport\(\s*['"][^'"]*\bsample\/[^'"]*['"]\s*\)/g)].filter((m) => devOnlyRoute(text, m.index));
  const rest = allowed.reduceRight((left, m) => left.slice(0, m.index) + left.slice(m.index + m[0].length), text);
  return SAMPLE_REF.test(rest);
};

// ── (1) một danh sách, màn cũ biến mất, không import từ sample ──────────────────────────────────────
test('các thư mục màn cũ (lập, sửa, chọn bill, ký, đã phát hành) không còn; màn mới có đủ', () => {
  for (const d of ['create', 'edit', 'bills', 'sign', 'issued']) assert.equal(existsSync(join(DIR, d)), false, `${d}/ phải bị gỡ`);
  for (const f of ['form/e-invoice-form.component.ts', 'bill-pick/e-invoice-bill-pick.component.ts', 'tax-lookup/tax-lookup-source.dialog.component.ts', 'tax-lookup/tax-lookup-source-card.component.ts']) {
    assert.ok(existsSync(join(DIR, ...f.split('/'))), f);
  }
});

test('route: một route `e-invoice` (đường dẫn của RoleController giữ nguyên); bốn route con cũ chuyển hướng về đó, không xoá đột ngột', () => {
  assert.match(routes, /path: 'e-invoice',[^}]*loadComponent: \(\) => import\('\.\/e-invoice\/e-invoice\.component'\)/);
  for (const old of ['uninvoiced', 'bills', 'sign', 'issued']) assert.match(routes, new RegExp(`path: 'e-invoice/${old}', redirectTo: 'e-invoice', pathMatch: 'full'`), old);
  assert.doesNotMatch(routes, /import\('\.\/e-invoice\/(create|edit|bills|sign|issued)\//);
});

test('UL35: mã ngoài features/sample không import từ đó; route nạp lười bản mẫu phải chốt chỉ-dev', () => {
  const offenders = walk(APP_DIR)
    .filter((f) => /\.(ts|html|scss)$/.test(f) && !relative(APP_DIR, f).replace(/\\/g, '/').startsWith('features/sample/'))
    .filter((f) => leaksSample(readFileSync(f, 'utf8')))
    .map((f) => relative(APP_DIR, f));
  assert.deepEqual(offenders, []);
});

test('UL35: phép dò bắt đúng ca rò và cho qua route chỉ-dev', () => {
  const guard = 'const onlyDev = () => !environment.production;\n';
  const lazy = "loadChildren: () => import('./features/sample/sample.routes').then((r) => r.SAMPLE_ROUTES)";
  const cases = [
    ['import tĩnh', "import { X } from '../../sample/a/x.component';", true],
    ['import kiểu qua bí danh', "import type { Row } from '@app/features/sample/a/a.sample-data';", true],
    ['export lại', "export { X } from './sample/a/x';", true],
    ['route không chốt', `const r = [{ path: 'sample', ${lazy} }];`, true],
    ['chốt khác, không phải chỉ-dev', `const r = [{ path: 'sample', canMatch: [AuthGuard], ${lazy} }];`, true],
    ['chốt ngược chiều', `const onlyProd = () => environment.production;\nconst r = [{ path: 'sample', canMatch: [onlyProd], ${lazy} }];`, true],
    ['chốt ở route cha, không ở route nạp', `${guard}const r = [{ canMatch: [onlyDev], children: [{ path: 'sample', ${lazy} }] }];`, true],
    ['route chỉ-dev bằng hằng trong tệp', `${guard}const r = [{ path: 'sample', canMatch: [onlyDev], ${lazy}, data: { breadcrumb: '' } }];`, false],
    ['route chỉ-dev bằng mũi tên nội tuyến', `const r = [{ path: 'sample', canMatch: [() => !environment.production], ${lazy} }];`, false],
  ];
  for (const [name, source, leak] of cases) assert.equal(leaksSample(source), leak, name);
});

test('danh sách: MỘT lưới theo khoá cột riêng, chip cho sáu trạng thái, lọc theo mã đặt phòng, bulk Ký / Xoá nháp / xuất Excel theo quyền', () => {
  assert.match(list, /tableColumnSettingKey\s*=\s*'EInvoiceList'/);
  assert.match(list, /initStatusChips\(/);
  assert.match(list, /bookingReferences/, 'cột mã đặt phòng của từng hoá đơn');
  assert.match(list, /bookingReference/, 'lọc theo mã đặt phòng');
  assert.match(list, /bulkBtn\('draw'[\s\S]*role: this\.roleKey\['Sign'\]/, 'Ký nhiều theo quyền Sign');
  assert.match(list, /bulkBtn\('delete'[\s\S]*role: this\.roleKey\['DeleteDraft'\]/, 'Xoá nhiều nháp theo quyền DeleteDraft');
  assert.match(list, /exportBtn\(\(\) => this\.exportExcel\(\), this\.roleKey\['Export'\]\)/);
  assert.match(list, /colAction\(/);
  assert.doesNotMatch(list, /e-invoice-(create|edit)\.component|bill-picker/, 'không còn mở hộp lập / sửa cũ');
});

// ── (2) hình thức + kiểm lỗi bằng lõi ───────────────────────────────────────────────────────────────
test('Lưu ở ĐẦU hộp qua saveFlow của lõi (hộp chi tiết); không footer tự dựng; × hỏi «bỏ thay đổi?»', () => {
  assert.match(formHtml, /<g-dialog-header[\s\S]*\[saveFlow\]="canEdit \? saveFlow : undefined"[\s\S]*\[canClose\]="canClose"/);
  assert.match(form, /createDialogSaveFlow\(\(\) => \(\{[^}]*saveApi: this\.saveApi/);
  assert.doesNotMatch(formHtml, /<g-dialog-footer/, 'không footer của lõi (Lưu ở đầu hộp); chân hộp chỉ có nút Đóng');
  assert.match(lookupDialogHtml, /\[saveFlow\]="saveFlow"/, 'hộp nguồn tra cứu cũng lưu ở đầu hộp');
  assert.match(lookupDialog, /createDialogSaveFlow\(/);
});

test('không luồng lỗi tự viết: không «lỗi đầu tiên», không attempted / submitted, không tự focus khi mở, không khoá nút Lưu theo form lỗi (UL30 / UL31 / UL34)', () => {
  for (const [name, text] of [['form', form], ['pick', pick], ['formBase', formBase], ['dialogBase', dialogBase], ['lookupDialog', lookupDialog], ['lookupCard', lookupCard]]) {
    assert.doesNotMatch(text, /firstError|firstInvalid(?!Hook)|\battempted\b|\bsubmitted\b|\.focus\(\)|focusFirst|querySelector\([^)]*invalid/i, name);
    assert.doesNotMatch(text, /ngAfterViewInit[\s\S]{0,200}focus/, name);
  }
  assert.doesNotMatch(formHtml, /\[disabled\]="[^"]*form\.invalid/, 'nút Lưu không khoá theo form lỗi');
  assert.doesNotMatch(lookupDialogHtml, /\[disabled\]="[^"]*form\.invalid/);
});

test('khối lỗi chung chỉ cho lỗi KHÔNG thuộc ô nào: g-note--error có NOFIELD-OK / thuộc về tổng lệch (không có ô)', () => {
  for (const [name, html] of [['form', formHtmlRaw]]) {
    for (const m of html.matchAll(/class="g-note g-note--error"/g)) {
      const before = html.slice(Math.max(0, m.index - 400), m.index);
      assert.match(before, /NOFIELD-OK:/, `${name}: g-note--error cần chú thích NOFIELD-OK`);
    }
  }
  assert.match(formHtmlRaw, /NOFIELD-OK:[^>]*(tổng|lệch|không thuộc)/i);
});

test('bảng có ô nhập truyền trackBy (g-simple-table mặc định theo số thứ tự ⇒ phân trang ghi nhầm dòng)', () => {
  for (const f of HTML) {
    const text = raw(f);
    for (const block of text.match(/<g-simple-table[\s\S]*?(<\/g-simple-table>|\/>)/g) ?? []) {
      if (!/<ct-field|<ct-checkbox|ngModel|formControl|<input/.test(block)) continue;
      assert.match(block.slice(0, block.indexOf('>') + 1), /\[trackBy\]=/, `${relative(DIR, f)}: ${block.slice(0, 80)}`);
    }
  }
});

test('ô người mua: radio kiểu người mua, validator trên ô (Đơn vị: MST HOẶC mã ngân sách — lỗi ở CẢ HAI ô), ô tìm là ct-select-for-api của lõi', () => {
  assert.match(formHtml, /type="radio"[^>]*controlOptions\['buyerKind'\]/);
  assert.match(formBase, /organizationIdentityError\(/);
  assert.match(formBase, /taxCode[\s\S]{0,400}budgetUnitCode|budgetUnitCode[\s\S]{0,400}taxCode/);
  assert.match(formHtml, /ct-select-for-api/);
  assert.match(formBase, /BUYER_KIND\.Consumer/, 'Người tiêu dùng: không nhập gì');
  assert.match(formBase, /rangeWithMessage|patternWithMessage|requiredWithMessage|notBlank|Validators\.required/, 'validator thuần của lõi');
});

test('ô ít dùng ở «Tuỳ chọn khác» thu gọn; cờ là công tắc, không nhóm nút liền khối', () => {
  assert.match(formHtml, /<mat-expansion-panel[\s\S]*controlOptions\['hasTaxAuthorityCode'\][\s\S]*controlOptions\['linesMerged'\]/);
  assert.doesNotMatch(formHtml + pickHtml, /g-segmented|g-btn-group|type="choice"|mat-button-toggle/);
});

test('tiền phòng gom + gộp dòng độc lập: hai cờ riêng, gom mặc định bật, đổi cờ dựng lại dòng', () => {
  assert.match(formHtml, /roomNightsGrouped/);
  assert.match(formBase, /roomNightsGrouped/);
  assert.match(model, /roomNightsGrouped/);
  assert.match(service, /roomNightsGrouped/, 'PrepareDraft nhận cờ gom');
  assert.match(formBase + form, /roomNightsGrouped:\s*\[?\s*true|roomNightsGrouped.*\?\? true|roomNightsGrouped: !!/);
});

test('điều chỉnh tay: bảng sửa tại chỗ, thêm / xoá dòng, tổng lệch chặn Lưu (FE báo sớm, máy chủ vẫn chặn), «Bỏ điều chỉnh» gửi manualAdjusted=false, gửi ĐỦ dòng kèm giao dịch nguồn', () => {
  assert.match(form, /totalMismatch\(/);
  assert.match(form, /if \(this\.mismatch\)[\s\S]{0,200}return null/, 'có lệch ⇒ không gửi');
  assert.match(form, /manualAdjusted = this\.manualLines \? true : this\.reverted \? false : undefined/);
  assert.match(form, /adjustedLineInputs\(this\.manualLines\)/);
  assert.match(model, /sourceTransactionIds/);
  assert.match(formHtml, /<app-e-invoice-lines-edit/);
});

test('bảng điều chỉnh tay: ô Mã hàng LUÔN hiện ở mọi dòng sửa được (nhà cung cấp bắt buộc mã hàng mà dòng chưa có mã vẫn có chỗ gõ), không điều kiện theo dòng đang có mã', () => {
  const editHtml = read(DIR, 'parts', 'e-invoice-lines-edit.component.html');
  const editTs = read(DIR, 'parts', 'e-invoice-lines-edit.component.ts');
  assert.match(editHtml, /<ct-field[^>]*\[options\]="row\.options\['itemCode'\]"/);
  assert.doesNotMatch(editHtml.match(/[^\n]*row\.options\['itemCode'\][^\n]*/)?.[0] ?? '', /@if/, 'ô Mã hàng không nằm trong @if');
  assert.doesNotMatch(editHtml + editTs, /hasItemCode/);
});

test('đã ký trở đi: người chỉ xem không thấy nút sửa; người sửa được thấy nút mờ + câu giải thích; mọi ô khoá', () => {
  assert.match(form, /get viewer\(\): boolean \{ return !this\.hasRole\(this\.roles\['CreateDraft'\]\)/);
  assert.match(form, /get readOnly\(\): boolean \{ return this\.viewer \|\| this\.status !== EINVOICE_STATUS\.Draft/);
  assert.match(form, /showSignedNote/);
  assert.match(formHtml, /e-invoice\.detail\.signedNote/);
  assert.match(formHtml, /showSignedNote/);
});

// ── (3) hành vi giữ nguyên ───────────────────────────────────────────────────────────────────────
test('lệnh ghi: ý định (RequestId) + dấu ExpectedStamp của lần nạp + đóng khi ĐỔI khách sạn', () => {
  assert.match(form, /expectedStamp: this\.detail\.stamp/);
  assert.match(form, /sendWrite\('editDraft'/);
  assert.match(form, /sendWrite\('createDraft'/);
  assert.match(dialogBase, /newEInvoiceIntent\(/);
  assert.match(dialogBase, /onContextChanged\(change[\s\S]{0,300}sameHotel/);
  assert.match(dialogBase, /mustStop\(/, 'dừng sau await');
});

test('vướng máy chủ không khoá nút Lưu; vướng Chặn của dựng thử thì không gửi và có báo', () => {
  assert.match(form, /if \(this\.previewBlocked\)[\s\S]{0,200}saveBlocked[\s\S]{0,40}return null/);
  assert.match(form, /sendWrite\(/);
});

test('hộp chọn bill: tìm phía máy chủ (khách / đối tác, phòng, mã đặt phòng, ngày), khoảng ≤ 31 ngày, giữ lựa chọn qua trang, «chọn tất cả» qua selectAll, đóng trả danh sách bill', () => {
  assert.match(pick, /searchBills\(/);
  assert.match(pick, /billRangeTooLarge\(/);
  assert.match(pick, /selectAll:\s*true/);
  assert.match(pick, /showIneligible/);
  assert.match(pick, /new Map\(this\.chosen\(\)\)/, 'lựa chọn giữ qua trang (Map ngoài trang hiện tại)');
  assert.match(pick, /editingInvoiceId/);
  assert.match(pickHtml, /<app-e-invoice-bill-pick-table/);
  assert.doesNotMatch(pickHtml, /\{\{[^}]*\.code[^}]*\}\}/, 'không in mã ra màn');
});

test('câu vướng không lộ mã kỹ thuật: hộp vướng chỉ in câu, không in `code`', () => {
  assert.doesNotMatch(issuesHtml, /\{\{[^}]*\.code[^}]*\}\}/, 'không in mã ra màn');
  assert.match(issuesHtml, /\.message/);
});

test('mọi tệp ghi (Create / Edit / Sign / Reason) đi qua ý định có RequestId; không ghi trực tiếp bằng http ngoài service', () => {
  for (const f of TS.filter((x) => !/\.service\.ts$/.test(x) && !/\.model\.ts$/.test(x))) {
    assert.doesNotMatch(code(readFileSync(f, 'utf8')), /HttpClient|this\.http\./, relative(DIR, f));
  }
});

// ── (4) tra cứu mã số thuế (decisions #41) ──────────────────────────────────────────────────────
test('«Tra cứu» ở ô mã số thuế: gọi LookupTaxCode theo quyền Lập hoá đơn; chỉ máy chủ gọi nguồn ngoài (FE không bao giờ gọi địa chỉ nguồn)', () => {
  assert.match(service, /'\/LookupTaxCode'/);
  assert.match(formHtml, /lookupTaxCode\(\)|\(click\)="lookup/);
  assert.doesNotMatch(form + formBase, /fetch\(|new URL\(|XMLHttpRequest/, 'FE không gọi địa chỉ ngoài');
});

test('thẻ nguồn tra cứu nằm trên trang cấu hình, quyền RIÊNG của controller EInvoiceTaxLookup, fail-closed (không khai ⇒ không hiện; thiếu hành động ⇒ khoá giả)', () => {
  assert.match(providerTs, /EInvoiceTaxLookupSourceCardComponent/);
  assert.match(providerHtml, /<app-e-invoice-tax-lookup-source-card/);
  assert.match(lookupCard, /MODULE_NAME = 'EInvoiceTaxLookup'/);
  assert.match(lookupCard, /__no-role-\$\{action\}__/, 'khoá giả khi thiếu RoleAction');
  assert.match(lookupCard, /!!this\.controller && CheckRolesDirective\.allowed\(/, 'controller chưa khai ⇒ không ai có quyền');
  assert.match(lookupCardHtml, /@if \(canIndex\)/);
  assert.match(lookupCardHtml, /@if \(canCreate\)/);
  assert.match(lookupCardHtml, /@if \(canEdit\)/);
  assert.match(lookupCardHtml, /@if \(canDelete\)/);
  assert.match(lookupDialog, /get canTest\(\)[\s\S]{0,160}CheckRolesDirective\.allowed\(/, 'Gọi thử là quyền riêng');
  assert.match(lookupDialogHtml, /@if \(canTest\)/);
});

test('không lộ khoá: FE không đọc giá trị khoá từ máy chủ (chỉ tên), khoá đã lưu không hiện lại, ô khoá là mật khẩu, không ghi khoá ra log / storage', () => {
  assert.match(read(DIR, 'tax-lookup', 'tax-lookup.model.ts'), /headerNames: EInvoiceTaxLookupHeaderDTO\[\]/);
  const sourceDto = read(DIR, 'tax-lookup', 'tax-lookup.model.ts').match(/interface EInvoiceTaxLookupSourceDTO \{[\s\S]*?\n\}/)?.[0] ?? '';
  assert.ok(sourceDto.length > 50, 'tìm thấy DTO nguồn');
  assert.doesNotMatch(sourceDto, /\bheaders\??:|\bheaderValues\b/, 'DTO nguồn chỉ có tên khoá (headerNames), không có giá trị');
  assert.match(lookupDialogHtml, /type="password"/);
  assert.match(lookupDialogHtml, /headerStored/);
  for (const [name, text] of [['dialog', lookupDialog], ['card', lookupCard], ['service', lookupService]]) {
    assert.doesNotMatch(text, /console\.|localStorage|sessionStorage|appSessionStorage/, name);
  }
});

test('đổi BẤT KỲ chỗ nào của lời gọi (cách gọi, địa chỉ, nội dung) ⇒ khoá đã lưu phải nhập lại; đổi cấu hình gọi ⇒ bỏ kết quả gọi thử cũ; kết quả gọi thử do MÁY CHỦ ghi (hộp không gửi testOk)', () => {
  assert.match(lookupDialog, /!sameCall\(this\.storedCall,/);
  assert.doesNotMatch(lookupDialog, /originOf\(|originalOrigin/, 'không còn so theo máy chủ');
  assert.match(lookupDialog, /replaceKey\(row\)/);
  assert.match(lookupDialog, /invalidateReply\(\)/);
  assert.doesNotMatch(lookupDialog + read(DIR, 'tax-lookup', 'tax-lookup.model.ts'), /testOk/, 'máy khách không gửi kết quả gọi thử');
  assert.match(lookupDialog, /this\.recorded \|\|= !!res\.data\.recorded/);
  assert.match(lookupDialog, /this\.ref\.close\(this\.recorded \? true : null\)/, 'đã ghi kết quả ⇒ đóng hộp thì danh sách nạp lại');
});

test('cảnh báo «đừng đặt khoá trong địa chỉ / nội dung» hiện gần ô địa chỉ (vi + en), chưa chặn cứng tên tham số', () => {
  assert.match(lookupDialogHtml, /keyInUrlWarn/);
  assert.ok(lookupDialogHtml.indexOf('keyInUrlWarn') > lookupDialogHtml.indexOf("options['url']"), 'nằm dưới ô địa chỉ');
  for (const lang of [vi, en]) assert.match(lang['e-invoice'].lookupSource.keyInUrlWarn, /«/);
  assert.match(vi['e-invoice'].lookupSource.keyInUrlWarn, /Đừng đặt khoá API trong địa chỉ hay nội dung gọi/);
});

test('LookupTaxCode đi qua pipe GHI (không tự gọi lại): mỗi lần gọi phát tới mười cuộc gọi ra ngoài', () => {
  assert.match(service, /lookupTaxCode\([^)]*\)[^{]*\{\s*return this\.applyMutationPipe\(/);
  assert.doesNotMatch(service.match(/lookupTaxCode[\s\S]*?\n  \}/)?.[0] ?? '', /applyDefaultPipe|retry/);
});

test('validator trên ô của hộp nguồn: https · {mst} ở CẢ địa chỉ và nội dung POST · khoảng số; địa chỉ không ghi lên log', () => {
  assert.match(lookupDialog, /httpsUrlError\(/);
  assert.match(lookupDialog, /publicHostError\(/, 'tên miền công khai (không IP / tên nội bộ)');
  assert.match(lookupDialog, /portError\(/, 'cổng 443 / 8443');
  assert.match(lookupDialog, /taxCodeSlotError\(/);
  assert.match(lookupDialog, /rangeWithMessage\(0, 9999/);
  assert.match(lookupDialog, /rangeWithMessage\(1, 30/);
});

// ── (5) i18n ─────────────────────────────────────────────────────────────────────────────────────
test('mọi ct-field type="toggle" của module có khoá `<nhãn>-label` trong CẢ vi và en (dò từ mã nguồn: ct-slide-toggle tra `<options.label>-label`, thiếu ⇒ màn hiện khoá thô)', () => {
  const tsText = new Map(TS.map((f) => [f, code(readFileSync(f, 'utf8'))]));
  /** Chuỗi lớp: tệp của component rồi các lớp cha trong module (theo `extends`), để tìm tiền tố và bảng đổi nhãn. */
  const chainOf = (htmlFile) => {
    const out = [];
    let current = tsText.get(htmlFile.replace(/\.html$/, '.ts')) ?? '';
    while (current) {
      out.push(current);
      const parent = /\bextends\s+(\w+)/.exec(current)?.[1];
      current = parent ? [...tsText.values()].find((t) => new RegExp(`\\bclass\\s+${parent}\\b`).test(t)) ?? '' : '';
    }
    return out;
  };
  const toggles = [];
  for (const file of HTML) {
    for (const m of code(readFileSync(file, 'utf8')).matchAll(/<ct-field\b[^>]*>/g)) {
      if (!/\btype="toggle"/.test(m[0])) continue;
      const name = /\[options\]="\s*\w+\['(\w+)'\]/.exec(m[0])?.[1];
      assert.ok(name, `không đọc được tên ô của công tắc trong ${relative(DIR, file)}: ${m[0]}`);
      const chain = chainOf(file);
      const prefix = chain.map((t) => /(?:modulePrefix|PREFIX)\s*=\s*'([^']+)'/.exec(t)?.[1]).find(Boolean);
      assert.ok(prefix, `không tìm được tiền tố khoá của ${relative(DIR, file)}`);
      const override = chain.map((t) => new RegExp(`\\b${name}:\\s*'(e-invoice\\.[A-Za-z0-9_.-]+)'`).exec(t)?.[1]).find(Boolean);
      toggles.push({ file: relative(DIR, file), name, key: `${override ?? `${prefix}.${name}`}-label` });
    }
  }
  assert.ok(toggles.length >= 5, `bộ dò phải thấy các công tắc đã biết (form: foreigner · hasTaxAuthorityCode · linesMerged · roomNightsGrouped; hộp nguồn: isActive) — thấy ${toggles.map((x) => x.name)}`);
  for (const known of ['foreigner', 'hasTaxAuthorityCode', 'linesMerged', 'roomNightsGrouped', 'isActive']) assert.ok(toggles.some((x) => x.name === known), `bộ dò bỏ sót ${known}`);
  const has = (tree, key) => key.split('.').slice(1).reduce((node, part) => node?.[part], tree['e-invoice']) !== undefined;
  const missing = toggles.filter((x) => !has(vi, x.key) || !has(en, x.key)).map((x) => `${x.key} (${x.file}, ô ${x.name})`);
  assert.deepEqual(missing, []);
});

test('i18n: vi và en cùng bộ khoá; có khoá của màn mới', () => {
  const viKeys = leaves(vi['e-invoice']).sort();
  const enKeys = leaves(en['e-invoice']).sort();
  assert.deepEqual(viKeys, enKeys);
  for (const k of ['detail.kinds.0', 'detail.adjust', 'detail.mismatch', 'pick.title', 'pick.rangeTooLarge', 'lookupSource.card', 'lookupSource.sortOrder', 'lookupSource.range.timeoutSeconds', 'lookupSource.headersUnreadable', 'err.taxOrBudget']) {
    assert.ok(viKeys.some((x) => x === k || x.startsWith(`${k}.`)), k);
  }
  assert.doesNotMatch(vi['e-invoice'].lookupSource.saved, /dữ liệu giả/);
  assert.doesNotMatch(vi['e-invoice'].lookupSource.deleted, /dữ liệu giả/);
});

test('i18n: mọi khoá e-invoice.* được gọi trong module đều có trong vi (khoá có hậu tố động chỉ cần tồn tại tiền tố)', () => {
  const have = new Set(leaves(vi['e-invoice']));
  const missing = new Set();
  for (const f of [...TS, ...HTML]) {
    const text = readFileSync(f, 'utf8');
    for (const m of text.matchAll(/['"`]e-invoice\.([A-Za-z0-9_.-]*[A-Za-z0-9_])/g)) {
      const k = m[1];
      if (have.has(k) || [...have].some((x) => x.startsWith(`${k}.`))) continue;
      missing.add(`${k} (${relative(DIR, f)})`);
    }
  }
  assert.deepEqual([...missing], []);
});

test('«Xoá nháp» ở đầu hộp nháp (chi tiết + điều chỉnh) hiện THẲNG thành nút nguy hiểm, không giấu trong menu ⋮ (dev 2026-12-15)', () => {
  for (const f of [['form', 'e-invoice-form.component.ts'], ['adjustment', 'e-invoice-adjustment.component.ts']]) {
    const text = read(DIR, ...f);
    const m = /\{\s*label:\s*t\('e-invoice\.deleteDraft'\)[^}]*\}/.exec(text);
    assert.ok(m, `${f[1]}: không thấy khai nút «Xoá nháp» (e-invoice.deleteDraft)`);
    assert.match(m[0], /out:\s*true/, `${f[1]}: «Xoá nháp» phải khai out: true (nút riêng ở đầu hộp)`);
    assert.doesNotMatch(m[0], /out:\s*false/, `${f[1]}: «Xoá nháp» không được vào menu ⋮`);
    assert.match(m[0], /color:\s*'danger'/, `${f[1]}: «Xoá nháp» là nút nguy hiểm`);
  }
});

test('không màu / cỡ cứng, không !important, không ::ng-deep trong scss của màn mới', () => {
  for (const f of SCSS.filter((x) => /\/(form|bill-pick|tax-lookup)\//.test(x.replace(/\\/g, '/')))) {
    const text = code(readFileSync(f, 'utf8'));
    assert.doesNotMatch(text, /#[0-9a-fA-F]{3,8}\b|rgba?\(|!important|::ng-deep/, relative(DIR, f));
  }
});
