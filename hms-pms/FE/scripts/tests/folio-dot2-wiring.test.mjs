// =============================================================================
// folio-dot2-wiring.test.mjs — canh NỐI DÂY của Folio ĐỢT 2 (#31, A-111): quyền từng nút / hộp (khoá `roleKey` ⇔ [AuthorizePermission] ⇔ script sso-099), thứ tự «hỏi xác nhận → gửi» của hộp nhạy cảm,
//   thứ tự «ghi nhận lần in → mở hộp in» của phiếu, điều kiện mở «Huỷ và ghi lại», khối «Điều kiện trả phòng», bảng bill còn số dư ⇔ SearchBills, dòng vướng GATE-07 (`blockedIds`),
//   số lượng CÒN LẠI ở hộp điều chỉnh, khoá mục xoá thông tin khách, và MỘT điểm nối «Mở Folio» ở hộp đơn của Đặt phòng (có kiểm quyền Folio/Index).
//   Giới hạn nói thẳng: đọc chuỗi mã nguồn, KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: `FOLIO_WIRING_DIR` (thư mục Folio), `FOLIO_WIRING_RESV` (thư mục detail của Đặt phòng).
//   Chạy: `node --test scripts/tests/folio-dot2-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_WIRING_DIR || join(APP, 'features', 'main', 'folio');
const RESV = process.env.FOLIO_WIRING_RESV || join(APP, 'features', 'main', 'reservation', 'detail');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const SQL2 = join(ROOT, '..', 'scripts', 'sql', '2026-12-01_sso-099_folio-dot-2.sql');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const ts = (name) => code(raw(DIR, name));
const NEW_ROLES = ['MoveTransaction', 'ReceiptView', 'ReceiptPrint', 'CheckoutCondition', 'PostPaymentOnBehalf', 'PostPaymentAllBills', 'ReplaceTransaction'];

// ── Quyền ──────────────────────────────────────────────────────────────────
test('Bảy quyền đợt 2: FE ⇔ [AuthorizePermission] của BE ⇔ script sso-099 (script PHẢI có — mất script ⇒ đỏ)', () => {
  assert.ok(existsSync(SQL2), 'script sso-099 phải tồn tại');
  const controller = raw(BE, 'Controllers', 'FolioController.cs');
  const model = code(raw(DIR, 'folio.model.ts'));
  const list = [...(/FOLIO_ROLE_ACTIONS = \[([\s\S]*?)\] as const/.exec(model)?.[1] ?? '').matchAll(/'(\w+)'/g)].map((x) => x[1]);
  for (const role of NEW_ROLES) {
    assert.ok(list.includes(role), `FE khai ${role}`);
    assert.ok(controller.includes(`AuthorizePermission("${role}")`), `BE có ${role}`);
    assert.ok(raw(SQL2).includes(`N'Folio', N'${role}'`), `sso-099 đăng ký ${role}`);
  }
});

test('sso-099 «default: deny»: script KHÔNG cấp quyền cho vai trò nào (không INSERT adm.RoleDetail; có lưới «RoleDetail bị đổi»); bốn hành động nhạy cảm được nêu', () => {
  assert.ok(existsSync(SQL2), 'script sso-099 phải tồn tại');
  const sql = raw(SQL2);
  const body = sql.replace(/\/\*[\s\S]*?\*\//g, '').replace(/--.*$/gm, '');
  assert.equal(/INSERT\s+(INTO\s+)?adm\.RoleDetail/i.test(body), false, 'script không cấp quyền cho vai trò nào (default: deny)');
  assert.equal(/UPDATE\s+adm\.RoleDetail|DELETE\s+(FROM\s+)?adm\.RoleDetail/i.test(body), false, 'script không thu / sửa quyền của vai trò');
  assert.match(body, /52188[\s\S]{0,200}adm\.RoleDetail|adm\.RoleDetail[\s\S]{0,200}52188/, 'lưới: RoleDetail đổi ⇒ THROW 52188 + ROLLBACK');
  assert.match(sql, /default: deny[\s\S]{0,120}MoveTransaction, PostPaymentOnBehalf, PostPaymentAllBills, ReplaceTransaction/, 'bốn hành động nhạy cảm nêu rõ');
});

test('M1: mỗi nút / mục menu đợt 2 gắn ĐÚNG khoá quyền và kiểm điều kiện trước khi mở hộp', () => {
  const main = ts('main/folio-main.component.ts');
  const html = code(raw(DIR, 'main', 'folio-main.component.html'));
  assert.match(main, /role: rk\.ReplaceTransaction/);
  assert.equal((main.match(/role: rk\.MoveTransaction/g) ?? []).length, 2, 'cả «Chuyển trang» và «Chuyển FOLIO» dùng MoveTransaction');
  assert.match(main, /moveAction\(this\.card, this\.movePlanNow\(\), this\.hasRole\(this\.data\.roleKey\.MoveTransaction\)\)/);
  assert.match(main, /openMove\(mode: FolioMoveMode\): void \{\s*const plan = this\.movePlanNow\(\);\s*if \(!this\.moveState\(\)\.enabled\) return;/);
  assert.match(main, /replaceAction\(this\.card, rows\.length, this\.replaceRoleOk\)\.enabled/);
  assert.match(main, /get replaceRoleOk\(\): boolean \{ return this\.hasRole\(this\.data\.roleKey\.ReplaceTransaction\) && this\.hasRole\(this\.data\.roleKey\.Detail\); \}/, 'M14 mở bằng GetTransaction (Detail) nên gác CẢ HAI quyền');
  assert.match(main, /replaceAction\(this\.card, this\.selectedIds\.length, this\.replaceRoleOk\)/, 'mục menu cũng gác cả hai');
  assert.match(main, /openOnBehalf\(\): void \{\s*if \(!this\.postState\(this\.data\.roleKey\.PostPaymentOnBehalf\)\.enabled\) return;/);
  assert.match(main, /openPayAll\(\): void \{\s*if \(!this\.hasRole\(this\.data\.roleKey\.PostPaymentAllBills\)\) return;/);
  assert.match(main, /openReceipt\(\): void \{\s*if \(!this\.receiptRoleOk\) return;/);
  assert.match(main, /get receiptRoleOk\(\): boolean \{ return this\.hasRole\(this\.data\.roleKey\.ReceiptView\) && this\.hasRole\(this\.data\.roleKey\.Index\); \}/, 'phiếu kèm thông tin khách (FolioPageInfo) ⇒ cần CẢ ReceiptView và Index (decisions #35)');
  assert.match(html, /@if \(receiptRoleOk\) \{[^}]*openReceipt\(\)/, 'nút In phiếu gác bằng cả hai quyền');
  for (const [role, call] of [['PostPaymentOnBehalf', 'openOnBehalf'], ['PostPaymentAllBills', 'openPayAll']]) {
    assert.match(html, new RegExp(`@if \\(hasRole\\(data\\.roleKey\\.${role}\\)\\) \\{[^}]*${call}\\(\\)`), `nút ${call} gác bằng ${role}`);
  }
  // quyền hộp: nút lưu của mỗi hộp gắn quyền của CHÍNH lệnh
  for (const [file, role] of [['move/folio-move-form.component.html', 'MoveTransaction'], ['on-behalf/folio-on-behalf-form.component.html', 'PostPaymentOnBehalf'], ['pay-all/folio-pay-all-form.component.html', 'PostPaymentAllBills'], ['replace/folio-replace-form.component.html', 'ReplaceTransaction']]) {
    assert.match(code(raw(DIR, file)), new RegExp(`\\[roleEdit\\]="data\\.roleKey\\.${role}"`), `${file}: roleEdit ${role}`);
  }
});

// ── Hộp nhạy cảm: hỏi xác nhận RỒI mới gửi ─────────────────────────────────
test('Hộp nhạy cảm (chuyển · thanh toán thay · thanh toán các bill · huỷ và ghi lại): hỏi xác nhận TRƯỚC khi gửi, đóng hộp hỏi ⇒ không gửi', () => {
  for (const [file, send] of [
    ['move/folio-move-form.component.ts', 'this.submit('], ['on-behalf/folio-on-behalf-form.component.ts', 'return this.send(false)'], ['pay-all/folio-pay-all-form.component.ts', 'return this.send(false)'],
    ['replace/folio-replace-form.component.ts', 'this.submit('],
  ]) {
    const text = ts(file);
    const save = /private async save\(\): Promise<any> \{[\s\S]*?\n  \}/.exec(text)?.[0] ?? '';
    assert.ok(save.includes('await this.askConfirm('), `${file}: save() hỏi xác nhận`);
    assert.ok(save.indexOf('await this.askConfirm(') < save.indexOf(send), `${file}: hỏi xác nhận TRƯỚC khi gửi`);
    assert.match(save, /if \(!ok \|\| this\.destroyed\) return null;/, `${file}: không xác nhận thì không gửi`);
  }
});

test('Hộp đợt 2 chỉ lưu khi đủ điều kiện: tải xong · hợp lệ · kế hoạch / bill / thay đổi', () => {
  assert.match(ts('move/folio-move-form.component.ts'), /!this\.canSend \|\| !this\.form\.valid \|\| this\.tooMany \|\| this\.plan\.ids\.length === 0 \|\| this\.plan\.orphanIds\.length > 0 \|\| !this\.plan\.sameBill/);
  assert.match(ts('on-behalf/folio-on-behalf-form.component.ts'), /!this\.canSend \|\| this\.noDebt \|\| !this\.form\.valid/);
  assert.match(ts('pay-all/folio-pay-all-form.component.ts'), /!this\.canSend \|\| this\.billsState !== 'ready' \|\| this\.plan\.rows\.length === 0 \|\| !this\.form\.valid/);
  assert.match(ts('replace/folio-replace-form.component.ts'), /!this\.canSend \|\| !this\.form\.valid \|\| !this\.hasChange \|\| this\.productsError \|\| this\.inactiveBlocked/);
  assert.match(ts('pay-all/folio-pay-all-form.component.ts'), /if \(!result && !this\.destroyed\) this\.loadBills\(\);/, 'lệnh không thành công ⇒ đọc lại bảng bill');
});

// ── Phiếu thanh toán ───────────────────────────────────────────────────────
test('Phiếu (M20): GHI NHẬN lần in rồi MỚI mở hộp in; ghi nhận không được ⇒ không mở; nút In khoá theo trạng thái', () => {
  const text = ts('receipt/folio-receipt-dialog.component.ts');
  const print = /async print\(\): Promise<void> \{[\s\S]*?\n  \}\n/.exec(text)?.[0] ?? '';
  assert.ok(print.length > 100, 'có hàm print');
  assert.match(print, /if \(!this\.printState\.enabled \|\| this\.folioKey === null\) return;/);
  const logAt = print.indexOf('this.service.receiptPrint(');
  const guardAt = print.indexOf('mayOpenPrint(outcome.ok, logged)');
  const openAt = print.indexOf('window.print()');
  assert.ok(logAt > 0 && guardAt > logAt && openAt > guardAt, 'thứ tự: ghi nhận → kiểm → mở hộp in');
  assert.match(print.slice(guardAt, openAt), /return;/, 'ghi nhận lỗi ⇒ return, không đi tiếp tới window.print');
  assert.equal((text.match(/window\.print\(\)/g) ?? []).length, 1, 'MỘT chỗ mở hộp in');
  assert.match(text, /receiptPrintAction\(this\.body, this\.folioKey !== null, this\.printing \|\| this\.bodyState === 'loading', this\.hasRole\(this\.data\.roleKey\.ReceiptPrint\)\)/);
  assert.match(code(raw(DIR, 'receipt', 'folio-receipt-dialog.component.html')), /\[actions\]="headerActions"/);
});

test('Phiếu (M20): xem trước dùng quyền ReceiptView, đổi Folio ⇒ trang về «Tất cả trang»; mọi lượt nạp dừng khi hộp đóng / khách sạn đổi', () => {
  const text = ts('receipt/folio-receipt-dialog.component.ts');
  assert.match(text, /this\.form\.get\('page'\)!\.setValue\(RECEIPT_ALL_PAGES, \{ emitEvent: false \}\);\s*this\.loadBody\(\);/);
  assert.match(text, /seq !== this\.bodySeq/);
  assert.ok((text.match(/mustStop\(/g) ?? []).length >= 3);
});

// ── Huỷ và ghi lại ─────────────────────────────────────────────────────────
test('Huỷ và ghi lại (M14): nạp giao dịch rồi kiểm điều kiện của máy chủ TRƯỚC khi mở hộp (KHÔNG còn khoá chiết khấu cục bộ); không đủ điều kiện ⇒ hộp thông báo chỉ nút Đóng', () => {
  const main = ts('main/folio-main.component.ts');
  const open = /openReplace\(\): void \{[\s\S]*?\n  \}\n/.exec(main)?.[0] ?? '';
  const blockAt = open.indexOf('tx.replaceBlockCode');
  const openAt = open.indexOf('this.openChild(FolioReplaceFormComponent');
  assert.ok(blockAt > 0 && openAt > blockAt, 'kiểm điều kiện trước openChild');
  assert.equal(/replaceBlockedLocally|discountBlocked/.test(main), false, 'đã bỏ khoá chiết khấu cục bộ (BE trả DiscountRate / DiscountPrice cũ)');
  assert.match(open, /hideCancel: true/);
  assert.match(open, /rows\.length !== 1\) return;/);
  assert.match(ts('replace/folio-replace-form.component.ts'), /buildReplacePayload\(this\.form\.getRawValue\(\), this\.tx, this\.reservationId, this\.selectedService, this\.productRows, this\.expectedDate, ''\)/);
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  assert.equal(vi.folio.replace.discountBlocked, undefined, 'khoá i18n của khoá chiết khấu đã bỏ');
});

test('Huỷ và ghi lại: hợp đồng BE — chi tiết giao dịch trả DiscountRate / DiscountPrice CŨ; FE mở hộp với giá trị cũ và LUÔN gửi đủ cả hai (BE ERR-INPUT nếu thiếu cả hai)', () => {
  const detailCs = raw(BE, 'Application', 'DTO', 'FolioTransactionDetailDTO.cs');
  assert.ok(detailCs.includes('ReplaceBlockCode') && detailCs.includes('ReplaceBlockMessage'));
  assert.match(detailCs, /decimal\? DiscountRate \{ get; set; \}/);
  assert.match(detailCs, /decimal\? DiscountPrice \{ get; set; \}/);
  const model = code(raw(DIR, 'folio.model.ts'));
  assert.match(model, /discountRate\?: number \| null; discountPrice\?: number \| null;/, 'FE khai hai trường chiết khấu cũ của chi tiết giao dịch');
  const util = ts('folio.dot2.util.ts');
  assert.match(util, /discountRate: revenue \? tx\.discountRate \|\| null : null, discountPrice: revenue \? tx\.discountPrice \|\| null : null/, 'hộp mở với chiết khấu CŨ');
  assert.match(util, /discountRate: revenue \? numOrNull\(raw\['discountRate'\]\) \?\? 0 : null, discountPrice: revenue \? numOrNull\(raw\['discountPrice'\]\) \?\? 0 : null/, 'lệnh LUÔN mang đủ hai trường (lessons #13)');
  const service = raw(BE, 'Application', 'FolioService.Replace.cs');
  assert.match(service, /m\.DiscountRate is null && m\.DiscountPrice is null && \(old\.TotalDiscount != 0/, 'BE từ chối khi thiếu cả hai mà giao dịch cũ có chiết khấu');
  const read = raw(BE, 'Application', 'FolioService.Read.cs');
  assert.match(read, /dto\.DiscountRate = tx\.DiscountRate \?\? 0;/, 'GetTransaction điền chiết khấu cũ');
  assert.equal(raw(DIR, 'replace', 'folio-replace-form.component.ts').includes('discountRate: [null,'), false, 'ô chiết khấu KHÔNG mở rỗng');
});

// ── Điều kiện trả phòng ────────────────────────────────────────────────────
test('Khối «Điều kiện trả phòng» (M24): chỉ khi có quyền + Folio phòng-đơn Booked / Checkin; tải lại theo `reloadKey`; ẩn khi máy chủ báo không áp dụng', () => {
  const main = ts('main/folio-main.component.ts');
  assert.match(main, /get conditionShown\(\): boolean \{ return conditionVisible\(this\.card, this\.hasRole\(this\.data\.roleKey\.CheckoutCondition\)\); \}/);
  assert.match(code(raw(DIR, 'main', 'folio-main.component.html')), /@if \(conditionShown && card\) \{\s*<app-folio-checkout-condition/);
  assert.match(main, /refresh\(all: boolean\): void \{\s*if \(all\) this\.conditionReload\+\+;/);
  const block = ts('checkout-condition/folio-checkout-condition.component.ts');
  assert.match(block, /changes\['reservationId'\] \|\| changes\['folioKey'\]/);
  assert.match(block, /else if \(!dto\.applicable\) \{\s*this\.dto = null;\s*this\.state = 'hidden';/);
  assert.match(block, /mustStop\(this\.destroyed, turn, this\.roleContext\.currentDepartment, false\) \|\| seq !== this\.seq/);
  assert.match(code(raw(DIR, 'checkout-condition', 'folio-checkout-condition.component.html')), /@if \(state !== 'hidden'\)/);
  for (const f of ['checkout-condition/folio-checkout-condition.component.html', 'receipt/folio-receipt-dialog.component.html']) {
    for (const h of code(raw(DIR, f)).matchAll(/<h3 class="g-h6[^>]*>([\s\S]*?)<\/h3>/g)) assert.match(h[1], /<mat-icon/, `${f}: tiêu đề nhóm thiếu icon (UL24)`);
  }
});

// ── Bill còn số dư ⇔ SearchBills ───────────────────────────────────────────
test('Hộp M12 đọc bill bằng SearchBills lọc BalanceSign NonZero + OnlyOpenFolios (BE thật có đủ), cỡ trang = trần trang của BE, tối đa hai trang', () => {
  const text = ts('pay-all/folio-pay-all-form.component.ts');
  assert.match(text, /balanceSign: 'NonZero', onlyOpenFolios: true, pageIndex, pageSize: PAY_ALL_PAGE_SIZE/);
  const cmd = raw(BE, 'Application', 'Command', 'FolioBillSearchCommand.cs');
  assert.ok(cmd.includes('BalanceSign') && cmd.includes('OnlyOpenFolios'));
  assert.ok(raw(BE, 'Application', 'FolioService.Read.cs').includes('"nonzero"'), 'BE hiểu «NonZero» (chữ thường hoá)');
  const maxPage = /MaxPageSize = (\d+)/.exec(raw(BE, 'Application', 'FolioRules.cs'))?.[1];
  const feSize = /PAY_ALL_PAGE_SIZE = (\d+)/.exec(code(raw(DIR, 'folio.dot2.util.ts')))?.[1];
  assert.equal(feSize, maxPage, 'cỡ trang FE = MaxPageSize của BE');
  assert.match(text, /head\.total > PAY_ALL_PAGE_SIZE && rows\.length >= PAY_ALL_PAGE_SIZE/);
  assert.ok(text.includes('responseAdapter.paged<FolioBillDTO>'), 'bóc phân trang chuẩn (totalRecord)');
});

// ── Dòng vướng GATE-07 · số lượng còn lại · khoá mục xoá ──────────────────
test('Dòng vướng GATE-07: hộp ghi lấy `blockedIds` của lần gửi gần nhất (xoá khi gửi lại); hộp huỷ / chuyển tô đỏ đúng các dòng đó', () => {
  const base = ts('folio.write-base.ts');
  assert.match(base, /this\.blockedIds = \[\];\s*const turn/);
  assert.match(base, /this\.blockedIds = kind === 'ok' \|\| kind === 'dup' \? \[\] : \[\.\.\.\(result\?\.blockedIds \?\? \[\]\)\];/);
  for (const f of ['cancel/folio-cancel-form.component.html', 'move/folio-move-form.component.html']) {
    assert.match(code(raw(DIR, f)), /<tr \[class\.is-error\]="isBlocked\(row\)">/, `${f}: dòng vướng tô đỏ`);
    assert.match(code(raw(DIR, f)), /blockedIds\.length > 0/, `${f}: nêu danh sách mã vướng`);
  }
  for (const f of ['cancel/folio-cancel-form.component.ts', 'move/folio-move-form.component.ts']) assert.match(ts(f), /isBlockedRow\(this\.blockedIds, row\.id\)/);
});

test('Hộp điều chỉnh: số lượng tối đa = số lượng CÒN LẠI của máy chủ (GetTransaction.RemainingQuantity); kiểu Số lượng / Sản phẩm chặn Lưu tới khi tải xong', () => {
  const text = ts('adjust/folio-adjust-form.component.ts');
  assert.match(text, /adjustMaxQuantity\(dto\.remainingQuantity, this\.data\.rows\[0\]\.quantity\)/);
  assert.match(text, /adjustMaxQuantity\(this\.remaining, this\.data\.rows\[0\]\.quantity\)/);
  assert.match(text, /remaining: i\.remaining/);
  assert.match(text, /productsOverRemaining\(this\.productRows\)/);
  assert.match(code(raw(DIR, 'adjust', 'folio-adjust-form.component.html')), /row\.remaining/);
  const dto = raw(BE, 'Application', 'DTO', 'FolioTransactionDetailDTO.cs');
  assert.ok(dto.includes('RemainingQuantity') && dto.includes('RemainingTotal'));
  assert.ok(raw(BE, 'Application', 'DTO', 'FolioItemDTO.cs').includes('RemainingQuantity'));
});

test('Mục «Xoá thông tin khách của đơn»: khoá theo số bill có thông tin khách ở CẢ menu lẫn hàm xử lý; số đó lấy từ FolioOverviewDTO', () => {
  const main = ts('main/folio-main.component.ts');
  assert.equal((main.match(/clearInfoAction\(this\.card, this\.hasRole\(/g) ?? []).length, 2, 'menu và clearPageInfo() đều kiểm');
  assert.equal((main.match(/this\.overview\?\.billsWithInfoCount/g) ?? []).length, 2);
  assert.ok(raw(BE, 'Application', 'DTO', 'FolioOverviewDTO.cs').includes('BillsWithInfoCount'));
});

// ── Điểm nối «Mở Folio» ở hộp đơn của Đặt phòng ────────────────────────────
test('«Mở Folio» ở hộp đơn của Đặt phòng: MỘT điểm nối, hiện khi có Folio/Index (quyền module khác, fail-closed), mở đúng đơn đang xem', () => {
  const tsText = code(raw(RESV, 'reservation-detail.component.ts'));
  const html = code(raw(RESV, 'reservation-detail.component.html'));
  assert.match(tsText, /get folioAllowed\(\): boolean \{\s*const key = roleKeyOf\(this\.roleContext, 'Folio', 'Index'\);\s*return !this\.readOnly && !!key && this\.hasRole\(key\);\s*\}/, 'đơn chỉ xem (khách sạn khác / chưa tải) ⇒ không hiện «Mở Folio»');
  assert.match(tsText, /openFolio\(\): void \{\s*if \(!this\.folioAllowed\) return;/);
  assert.match(tsText, /roleKeyOf\(this\.roleContext, 'Folio', action\) \?\? `__no-role-\$\{action\}__`/);
  assert.match(tsText, /this\.dialog\.open\(FolioMainComponent, \{\s*data: \{ reservationId: this\.data\.id, modulePrefix: 'folio', moduleName: 'Folio', roleKey, onChanged: \(\) => this\.changed\(\) \}/);
  assert.match(tsText, /panelClass: \['dialog-fullscreen'\]/);
  // Hộp chi tiết (ui-design-detail.md 2.1 · 2.4.4 · 2.5; v2 #108; dev GIỮ cả hai lối ở bảng điều khiển — Reservation #109 mục 8): BỐN LỐI VÀO — (1) nút Folio đầu hộp, (2) dòng «Folio phòng»
  // của ct-info bảng điều khiển, (3) mục «Mở Folio» trong menu ⋮ thao tác phòng (RoomOp 'folio'), (4) liên kết «Folio · trang» ở dòng tab Thanh toán — MỘT điểm nối openFolio(), mọi lối theo folioAllowed.
  // (2) Reservation v2 V2-10 (decisions #108): giá trị bấm được (ct-info click) CHỈ khi folioAllowed
  assert.match(tsText, /if \(this\.folioAllowed\) \{\s*folio\.value = t\('reservation\.panel\.folioOpen', \{ v: this\.money\(balance\) \}\);\s*folio\.click = \(\) => this\.openFolio\(\);/, '«Mở Folio» cùng hàng Folio phòng ở bảng điều khiển');
  // (3) #109 N2: mục ⋮ — hiện theo folioAllowed, bấm gọi đúng openFolio()
  assert.match(tsText, /case 'folio': return this\.folioAllowed;/, 'mục ⋮ «Mở Folio» gác folioAllowed (bỏ gác ⇒ người thiếu Folio/Index thấy mục)');
  assert.match(tsText, /case 'folio': return this\.openFolio\(\);/, 'mục ⋮ mở qua điểm nối duy nhất');
  // (4) #109 N2: tab Thanh toán — liên kết «Folio · trang» chỉ khi folioAllowed và hộp không đóng băng (đổi khách sạn)
  assert.match(html, /<app-reservation-payments-tab [^>]*\[folioAllowed\]="folioAllowed" \(openFolio\)="openFolio\(\)"/);
  const payHtml = code(raw(RESV, 'reservation-payments-tab.component.html'));
  assert.match(payHtml, /<ng-template gSimpleCell="folioLabel" let-row>\s*@if \(folioAllowed && !frozen\) \{\s*<g-button type="text" size="sm" \(click\)="openFolio\.emit\(\)">/, 'liên kết dòng chỉ khi có quyền + không đóng băng');
  assert.match(tsText, /\{ icon: 'receipt_long', [^}]*show: this\.folioAllowed, click: \(\) => this\.openFolio\(\) \}/, 'nút Folio ở đầu hộp theo folioAllowed');
  assert.equal((tsText.match(/this\.dialog\.open\(FolioMainComponent/g) ?? []).length, 1, 'một chỗ mở Folio duy nhất');
  assert.equal((tsText.match(/FolioMainComponent/g) ?? []).length, 2, 'import + một lần mở');
  // màn chọn đơn của Folio vẫn còn
  assert.match(code(raw(DIR, 'folio.component.ts')), /openFolio\(row: FolioReservationRow \| null\): void/);
});

// ── Vòng sửa sau review đợt 2 ──────────────────────────────────────────────
test('Phiếu (M20): lưu «Thông tin khách» từ phiếu ⇒ khi hộp con ĐÓNG nạp lại thân phiếu', () => {
  const receipt = ts('receipt/folio-receipt-dialog.component.ts');
  assert.match(receipt, /this\.data\.openPageInfo\(folio\.folioKey, this\.page, folio\.label, \(\) => this\.loadBody\(\)\)/);
  const main = ts('main/folio-main.component.ts');
  assert.match(main, /private openPageInfoOf\(folioKey: number, page: number, folioLabel: string, onClosed\?: \(\) => void\): void \{/);
  assert.match(main, /const ref = this\.dialog\.open\(FolioPageInfoFormComponent[\s\S]*?\}\);\s*if \(onClosed\) this\.subscriptions\.push\(ref\.afterClosed\(\)\.subscribe\(\(\) => onClosed\(\)\)\);/);
  assert.match(main, /openPageInfo: \(folioKey: number, page: number, folioLabel: string, onClosed\?: \(\) => void\) => this\.openPageInfoOf\(folioKey, page, folioLabel, onClosed\)/);
});

test('Chuyển (M15 / M16): dòng điều chỉnh ở trang khác của bảng ⇒ mã ADJUSTMENT_PAIR có câu giải thích riêng (vi + en); bảng giao dịch CÓ phân trang', () => {
  const html = code(raw(DIR, 'main', 'folio-main.component.html'));
  assert.match(html, /<mat-paginator[^>]*txPage\?\.total/, 'bảng giao dịch có phân trang ⇒ dòng điều chỉnh có thể nằm trang khác');
  for (const lang of ['vi', 'en']) {
    const json = JSON.parse(raw(DIR, 'i18n', `${lang}.json`));
    assert.ok(json.folio.code.ADJUSTMENT_PAIR.length > 60, `${lang}: câu giải thích ADJUSTMENT_PAIR`);
  }
  assert.match(ts('folio.util.ts'), /FOLIO_CODES\.AdjustmentPair\) return 'folio\.code\.ADJUSTMENT_PAIR'/);
  assert.match(ts('folio.write-base.ts'), /blockedMessageKey\(sent\.outcome\.code\)/, 'mọi hộp ghi dùng câu giải thích theo mã');
});

test('Điều kiện trả phòng (M24): BE trả MoreBillCount ⇒ FE hiện «Còn [M] bill chưa hiện» (vi + en), không cắt lặng lẽ', () => {
  assert.match(raw(BE, 'Application', 'DTO', 'FolioCheckoutConditionDTO.cs'), /int MoreBillCount \{ get; set; \}/);
  assert.match(ts('folio.model.ts'), /moreBillCount\?: number;/);
  assert.match(code(raw(DIR, 'checkout-condition', 'folio-checkout-condition.component.html')), /@if \(\(dto\.moreBillCount \?\? 0\) > 0\) \{[\s\S]*?folio\.condition\.moreBills[\s\S]*?count: dto\.moreBillCount/);
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).folio.condition.moreBills.includes('{{count}}'));
  assert.match(raw(BE, 'Application', 'FolioService.Checkout.cs'), /MoreBillCount = Math\.Max\(billTotal - allBills\.Count, 0\)/);
});
