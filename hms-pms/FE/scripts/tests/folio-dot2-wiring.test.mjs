// =============================================================================
// folio-dot2-wiring.test.mjs — canh NỐI DÂY của Folio ĐỢT 2 (#31, A-111): quyền từng nút / hộp (khoá `roleKey` ⇔ [AuthorizePermission] ⇔ script sso-099), thứ tự «hỏi xác nhận → gửi» của hộp nhạy cảm,
//   thứ tự «ghi nhận lần in → mở hộp in» của phiếu, khối «Điều kiện trả phòng», bảng bill còn số dư ⇔ SearchBills, dòng vướng GATE-07 (`blockedIds`),
//   số lượng CÒN LẠI ở hộp điều chỉnh, khoá mục xoá thông tin khách, và MỘT điểm nối «Mở Folio» ở hộp đơn của Đặt phòng (có kiểm quyền Folio/Index).
//   Giới hạn nói thẳng: đọc chuỗi mã nguồn, KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: `FOLIO_WIRING_DIR` (thư mục Folio), `FOLIO_WIRING_RESV` (thư mục detail của Đặt phòng).
//   Chạy: `node --test scripts/tests/folio-dot2-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_WIRING_DIR || join(APP, 'features', 'main', 'folio');
const RESV = process.env.FOLIO_WIRING_RESV || join(APP, 'features', 'main', 'reservation', 'detail');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const SQL2 = join(ROOT, '..', 'scripts', 'sql', '2026-12-01_sso-099_folio-dot-2.sql');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const ts = (name) => code(raw(DIR, name));
const NEW_ROLES = ['MoveTransaction', 'ReceiptView', 'ReceiptPrint', 'CheckoutCondition', 'PostPaymentOnBehalf', 'PostPaymentAllBills'];

// ── Quyền ──────────────────────────────────────────────────────────────────
test('Sáu quyền đợt 2: FE ⇔ [AuthorizePermission] của BE ⇔ script sso-099 (script PHẢI có — mất script ⇒ đỏ)', () => {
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
  assert.equal(/openReplace|ReplaceTransaction/.test(main), false, 'đã bỏ «Huỷ và ghi lại» (dev 2026-12-11)');
  assert.equal((main.match(/role: rk\.MoveTransaction/g) ?? []).length, 3, '«Chuyển trang», «Chuyển FOLIO» và «Chia cho các phòng» cùng dùng MoveTransaction');
  assert.match(main, /openSplit\(\): void \{\s*const row = this\.splitRow;\s*if \(!row \|\| !this\.splitState\(\)\.enabled\) return;/);
  assert.match(main, /moveAction\(this\.card, this\.movePlanNow\(\), this\.hasRole\(this\.data\.roleKey\.MoveTransaction\)\)/);
  assert.match(main, /openMove\(mode: FolioMoveMode\): void \{\s*const plan = this\.movePlanNow\(\);\s*if \(!this\.moveState\(\)\.enabled\) return;/);
  assert.match(main, /openOnBehalf\(\): void \{\s*if \(!this\.postState\(this\.data\.roleKey\.PostPaymentOnBehalf\)\.enabled\) return;/);
  assert.match(main, /openPayAll\(\): void \{\s*if \(!this\.hasRole\(this\.data\.roleKey\.PostPaymentAllBills\)\) return;/);
  assert.match(main, /openReceipt\(\): void \{\s*if \(!this\.receiptRoleOk\) return;/);
  assert.match(main, /get receiptRoleOk\(\): boolean \{ return this\.hasRole\(this\.data\.roleKey\.ReceiptView\) && this\.hasRole\(this\.data\.roleKey\.Index\); \}/, 'phiếu kèm thông tin khách (FolioPageInfo) ⇒ cần CẢ ReceiptView và Index (decisions #35)');
  assert.match(html, /@if \(receiptRoleOk\) \{[^}]*openReceipt\(\)/, 'nút In phiếu gác bằng cả hai quyền');
  for (const [role, call] of [['PostPaymentOnBehalf', 'openOnBehalf'], ['PostPaymentAllBills', 'openPayAll']]) {
    assert.match(html, new RegExp(`@if \\(hasRole\\(data\\.roleKey\\.${role}\\)\\) \\{[^}]*${call}\\(\\)`), `nút ${call} gác bằng ${role}`);
  }
  // quyền hộp: nút lưu của mỗi hộp gắn quyền của CHÍNH lệnh
  for (const [file, role] of [['move/folio-move-form.component.html', 'MoveTransaction'], ['split/folio-split-form.component.html', 'MoveTransaction'], ['on-behalf/folio-on-behalf-form.component.html', 'PostPaymentOnBehalf'], ['pay-all/folio-pay-all-form.component.html', 'PostPaymentAllBills']]) {
    assert.match(code(raw(DIR, file)), new RegExp(`\\[roleEdit\\]="data\\.roleKey\\.${role}"`), `${file}: roleEdit ${role}`);
  }
});

// ── Hộp nhạy cảm: hỏi xác nhận RỒI mới gửi ─────────────────────────────────
test('Hộp nhạy cảm (chuyển · thanh toán thay · thanh toán các bill): hỏi xác nhận TRƯỚC khi gửi, đóng hộp hỏi ⇒ không gửi', () => {
  for (const [file, send] of [
    ['move/folio-move-form.component.ts', 'this.submit('], ['split/folio-split-form.component.ts', 'this.submit('], ['on-behalf/folio-on-behalf-form.component.ts', 'return this.send(false)'], ['pay-all/folio-pay-all-form.component.ts', 'return this.send(false)'],
  ]) {
    const text = ts(file);
    const save = /private async save\(\): Promise<any> \{[\s\S]*?\n  \}/.exec(text)?.[0] ?? '';
    // Khuôn hộp ghi đợt 1: `confirmWrite` / `confirmPayment` (mẫu câu chung của hộp thu chi, D1a) gọi `askConfirm`.
    const asked = /await this\.(askConfirm|confirmWrite|confirmPayment)\(/.exec(save);
    assert.ok(asked, `${file}: save() hỏi xác nhận`);
    assert.ok(asked.index < save.indexOf(send), `${file}: hỏi xác nhận TRƯỚC khi gửi`);
    assert.match(save, /if \(!ok \|\| this\.destroyed\) return null;/, `${file}: không xác nhận thì không gửi`);
  }
});

test('Hộp đợt 2 chỉ lưu khi đủ điều kiện: tải xong · hợp lệ · kế hoạch / bill / thay đổi', () => {
  assert.match(ts('move/folio-move-form.component.ts'), /!this\.canSend \|\| !this\.form\.valid \|\| this\.tooMany \|\| this\.plan\.ids\.length === 0 \|\| this\.plan\.orphanIds\.length > 0 \|\| !this\.plan\.sameBill/);
  assert.match(ts('on-behalf/folio-on-behalf-form.component.ts'), /!this\.canSend \|\| this\.noDebt \|\| !this\.form\.valid/);
  assert.match(ts('pay-all/folio-pay-all-form.component.ts'), /!this\.canSend \|\| this\.billsState !== 'ready' \|\| this\.plan\.rows\.length === 0 \|\| !this\.form\.valid/);
  assert.match(ts('pay-all/folio-pay-all-form.component.ts'), /if \(!result && !this\.destroyed\) this\.loadBills\(\);/, 'lệnh không thành công ⇒ đọc lại bảng bill');
});

// ── Phiếu thanh toán ───────────────────────────────────────────────────────
test('Phiếu (M20): In = tải PDF máy chủ dựng (máy chủ ghi lần in TRƯỚC khi dựng); bị từ chối ⇒ không tải, báo ở đầu thân; nút In khoá theo trạng thái', () => {
  const text = ts('receipt/folio-receipt-dialog.component.ts');
  const print = /async print\(\): Promise<void> \{[\s\S]*?\n  \}\n/.exec(text)?.[0] ?? '';
  assert.ok(print.length > 100, 'có hàm print');
  assert.match(print, /if \(!this\.printState\.enabled \|\| this\.folioKey === null\) return;/);
  const sendAt = print.indexOf('this.service.receiptPdf(');
  const guardAt = print.indexOf('if (!file?.content)');
  const saveAt = print.indexOf('printReportPdf(file)');
  assert.ok(sendAt > 0 && guardAt > sendAt && saveAt > guardAt, 'thứ tự: gửi → kiểm → in');
  assert.match(print.slice(guardAt, saveAt), /return;/, 'không có tệp ⇒ return');
  assert.doesNotMatch(text, /window\.print\(\)|receiptPrint\(/, 'không còn đường in của trình duyệt, không ghi lần in riêng từ FE');
  assert.match(ts('folio.service.ts'), /this\.url \+ '\/ReceiptPdf'/);
  assert.match(text, /receiptPrintAction\(this\.body, this\.folioKey !== null, this\.printing \|\| this\.bodyState === 'loading', this\.hasRole\(this\.data\.roleKey\.ReceiptPrint\)\)/);
  assert.match(code(raw(DIR, 'receipt', 'folio-receipt-dialog.component.html')), /\[actions\]="headerActions"/);
});

test('Phiếu (M20): xem trước dùng quyền ReceiptView, đổi Folio ⇒ trang về «Tất cả trang»; mọi lượt nạp dừng khi hộp đóng / khách sạn đổi', () => {
  const text = ts('receipt/folio-receipt-dialog.component.ts');
  assert.match(text, /this\.form\.get\('page'\)!\.setValue\(RECEIPT_ALL_PAGES, \{ emitEvent: false \}\);\s*this\.loadBody\(\);/);
  assert.match(text, /seq !== this\.bodySeq/);
  assert.ok((text.match(/mustStop\(/g) ?? []).length >= 3);
});

// ── Điều kiện trả phòng ────────────────────────────────────────────────────
test('Khối «Điều kiện trả phòng» (M24): chỉ khi có quyền + Folio phòng-đơn Booked / Checkin; tải lại theo `reloadKey`; ẩn khi máy chủ báo không áp dụng', () => {
  const main = ts('main/folio-main.component.ts');
  assert.match(main, /get conditionShown\(\): boolean \{ return conditionVisible\(this\.card, this\.hasRole\(this\.data\.roleKey\.CheckoutCondition\)\); \}/);
  assert.match(code(raw(DIR, 'main', 'folio-main.component.html')), /@if \(conditionShown && card\) \{\s*<app-folio-checkout-condition/);
  assert.match(main, /refresh\(all: boolean\): void \{\s*if \(all\) \{\s*this\.conditionReload\+\+;/);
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
    assert.match(code(raw(DIR, f)), /<g-simple-table [^>]*\[rowTone\]="blockedTone"/, `${f}: dòng vướng tô đỏ`);
    // dev 2026-12-24 (S1c): KHÔNG còn câu liệt kê Id vướng — dòng đã tô đỏ, câu báo nói bằng TÊN dòng (`txLabelOf`).
    assert.equal(/blockedIds\.(join|length)/.test(code(raw(DIR, f))), false, `${f}: không liệt kê Id giao dịch vướng`);
    assert.match(ts(f.replace('.html', '.ts')), /protected override txLabelOf\(id: number\): string \| null \{/, `${f}: có tên đọc được của dòng vướng`);
  }
  assert.match(base, /get blockedTone\(\)[\s\S]{0,260}isBlockedRow\(ids, row\.id\) \? 'error' : null/, 'hàm tô mới mỗi lần blockedIds đổi — bảng lõi chỉ vẽ lại khi đầu vào đổi');
});

test('Máy chủ vẫn trả số lượng CÒN LẠI của giao dịch (GetTransaction.RemainingQuantity) cho hộp Chi tiết; hộp «Điều chỉnh một phần» đã gỡ (dev 2026-12-08)', () => {
  const dto = raw(BE, 'Application', 'DTO', 'FolioTransactionDetailDTO.cs');
  assert.ok(dto.includes('RemainingQuantity') && dto.includes('RemainingTotal'));
  assert.ok(raw(BE, 'Application', 'DTO', 'FolioItemDTO.cs').includes('RemainingQuantity'));
  assert.equal(existsSync(join(DIR, 'adjust')), false, 'thư mục adjust/ của hộp Điều chỉnh một phần đã xoá');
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
  assert.match(tsText, /get folioAllowed\(\): boolean \{ return !this\.readOnly && this\.folioRight; \}/, 'đơn chỉ xem (khách sạn khác / chưa tải) ⇒ không hiện «Mở Folio»');
  assert.match(tsText, /get folioRight\(\): boolean \{\s*const key = roleKeyOf\(this\.roleContext, 'Folio', 'Index'\);\s*return !this\.hotelChanged && !!key && this\.hasRole\(key\);\s*\}/, 'thu nốt tiền của đơn đã trả hết phòng (R-06-01-30): chỉ cần quyền, vẫn chặn khi đổi khách sạn');
  assert.match(tsText, /openFolio\(folioKey: number \| null = null\): void \{\s*if \(!this\.host\.folioRight\) return;/);
  assert.match(tsText, /roleKeyOf\(this\.roleContext, 'Folio', action\) \?\? `__no-role-\$\{action\}__`/);
  assert.match(tsText, /this\.dialog\.open\(FolioMainComponent, \{\s*data: \{ reservationId: this\.data\.id, folioKey, modulePrefix: 'folio', moduleName: 'Folio', roleKey, onChanged: \(\) => this\.changed\(\) \}/);
  assert.match(tsText, /panelClass: \['dialog-fullscreen'\]/);
  // Hộp chi tiết (ui-design-detail.md 2.1 · 2.4.4 · 2.5; v2 #108; dev GIỮ cả hai lối ở bảng điều khiển — Reservation #109 mục 8): BỐN LỐI VÀO — (1) nút Folio đầu hộp, (2) dòng «Folio phòng»
  // của ct-info bảng điều khiển, (3) mục «Mở Folio» trong menu ⋮ thao tác phòng (RoomOp 'folio'), (4) tên Folio ở dòng nhóm tab Giao dịch — MỘT điểm nối openFolio(), mọi lối theo folioAllowed.
  // (2) Reservation v2 V2-10 (decisions #108): giá trị bấm được (ct-info click) CHỈ khi folioAllowed
  assert.match(tsText, /if \(this\.folioAllowed\) \{\s*folio\.value = t\('reservation\.panel\.folioOpen', \{ v: this\.folioWords\(balance\) \}\);\s*folio\.click = \(\) => this\.openFolio\(\);/, '«Mở Folio» cùng hàng Folio phòng ở bảng điều khiển');
  // (3) #109 N2: mục ⋮ — hiện theo folioAllowed, bấm gọi đúng openFolio()
  assert.match(tsText, /case 'folio': return this\.folioAllowed;/, 'mục ⋮ «Mở Folio» gác folioAllowed (bỏ gác ⇒ người thiếu Folio/Index thấy mục)');
  assert.match(tsText, /case 'folio': return this\.openFolio\(\);/, 'mục ⋮ mở qua điểm nối duy nhất');
  // (4) tab Giao dịch — tên Folio bấm được chỉ khi folioAllowed và hộp không đóng băng (đổi khách sạn); mở ĐÚNG Folio
  assert.match(html, /<app-reservation-transactions-tab [^>]*\[folioAllowed\]="folioAllowed" \(openFolio\)="openFolio\(\$event\)"/);
  const txHtml = code(raw(RESV, 'reservation-transactions-tab.component.html'));
  assert.match(txHtml, /@if \(folioAllowed && !frozen\) \{\s*<g-button type="text" size="sm" [^>]*\(click\)="openFolio\.emit\(row\.folio\)">/, 'tên Folio chỉ bấm được khi có quyền + không đóng băng');
  assert.match(tsText, /data: \{ reservationId: this\.data\.id, folioKey, modulePrefix: 'folio',/, 'mở Folio ở đúng Folio đã bấm');
  assert.match(tsText, /\{ icon: 'receipt_long', [^}]*show: this\.folioAllowed, click: \(\) => this\.openFolio\(\) \}/, 'nút Folio ở đầu hộp theo folioAllowed');
  assert.equal((tsText.match(/this\.dialog\.open\(FolioMainComponent/g) ?? []).length, 1, 'một chỗ mở Folio duy nhất');
  assert.equal((tsText.match(/FolioMainComponent/g) ?? []).length, 2, 'import + một lần mở');
  // màn chọn đơn của Folio vẫn còn
  assert.match(code(raw(DIR, 'folio.component.ts')), /openFolio\(row: FolioReservationRow \| null\): void/);
});

// ── Vòng sửa sau review đợt 2 ──────────────────────────────────────────────
test('Phiếu (M20): lưu «Thông tin khách» từ phiếu ⇒ khi hộp con ĐÓNG nạp lại thân phiếu', () => {
  const receipt = ts('receipt/folio-receipt-dialog.component.ts');
  assert.match(receipt, /this\.data\.openPageInfo\(folio\.folioKey, this\.page, receiptFolioCode\(folio\.folioKey, \(key, params\) => this\.translate\.instant\(key, params\)\), \(\) => this\.loadBody\(\)\)/);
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
  assert.match(ts('folio.write-base.ts'), /blockedNote\(sent\.outcome\.code, sent\.outcome\.message \?\? '', this\.blockedIds,/, 'mọi hộp ghi dùng câu giải thích theo mã (khi mọi khối cùng mã)');
  assert.match(ts('folio.util.ts'), /const key = blockedMessageKey\(code\);/, 'blockedNote dựa vào blockedMessageKey');
});

test('Điều kiện trả phòng (M24): BE trả MoreBillCount ⇒ FE hiện «Còn [M] bill chưa hiện» (vi + en), không cắt lặng lẽ', () => {
  assert.match(raw(BE, 'Application', 'DTO', 'FolioCheckoutConditionDTO.cs'), /int MoreBillCount \{ get; set; \}/);
  assert.match(ts('folio.model.ts'), /moreBillCount\?: number;/);
  assert.match(code(raw(DIR, 'checkout-condition', 'folio-checkout-condition.component.html')), /@if \(\(dto\.moreBillCount \?\? 0\) > 0\) \{[\s\S]*?folio\.condition\.moreBills[\s\S]*?count: dto\.moreBillCount/);
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).folio.condition.moreBills.includes('{{count}}'));
  assert.match(raw(BE, 'Application', 'FolioService.Checkout.cs'), /MoreBillCount = Math\.Max\(billTotal - allBills\.Count, 0\)/);
});
