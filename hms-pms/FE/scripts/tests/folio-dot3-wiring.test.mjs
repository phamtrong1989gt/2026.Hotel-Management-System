// =============================================================================
// folio-dot3-wiring.test.mjs — canh NỐI DÂY của Folio ĐỢT 3 (#31, A-136): quyền (FE ⇔ [AuthorizePermission] ở FolioController.Ops.cs ⇔ script sso-116), nút M1 hiện theo quyền,
//   bốn endpoint mới của dịch vụ FE ⇔ route BE, hộp dùng ĐÚNG lệnh + RequestIntent + hỏi xác nhận TRƯỚC khi gửi (tiêu điểm «Tạo»), Thử lại gửi mã lô gốc, M5 «Lưu và thêm mới» GIỮ dịch vụ
//   (BR-M08-047: chụp giá trị TRƯỚC khi footer đặt lại, chỉ giữ khi đã ghi), mọi khoá i18n dùng ở mẫu mới có ở vi + en.
//   Giới hạn nói thẳng: đọc chuỗi mã nguồn, KHÔNG dựng component / gọi BE. Đột biến trên BẢN SAO: `FOLIO_WIRING_DIR` (thư mục Folio).
//   Chạy: `node --test scripts/tests/folio-dot3-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_WIRING_DIR || join(APP, 'features', 'main', 'folio');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const SQL3 = join(ROOT, '..', 'scripts', 'sql', '2026-12-01_sso-116_folio-dot-3.sql');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const src = (name) => code(raw(DIR, name));
const NEW_FILES = ['room-charge/folio-room-charge-dialog.component', 'service-by-room/folio-service-by-room-form.component', 'adjust-after/folio-adjust-after-form.component'];

test('Hai quyền đợt 3: FE khai ⇔ BE [AuthorizePermission] ở FolioController.Ops.cs ⇔ sso-116 đăng ký; script KHÔNG cấp quyền', () => {
  assert.ok(existsSync(SQL3), 'script sso-116 phải tồn tại');
  const model = src('folio.model.ts');
  const list = [...(/FOLIO_ROLE_ACTIONS = \[([\s\S]*?)\] as const/.exec(model)?.[1] ?? '').matchAll(/'(\w+)'/g)].map((x) => x[1]);
  const ops = raw(BE, 'Controllers', 'FolioController.Ops.cs');
  const sql = raw(SQL3).replace(/\/\*[\s\S]*?\*\//g, '').replace(/--.*$/gm, '');
  for (const role of ['PostRoomCharge', 'Adjust']) {
    assert.ok(list.includes(role), `FE khai ${role}`);
    assert.ok(ops.includes(`AuthorizePermission("${role}")`), `BE có ${role}`);
    assert.ok(sql.includes(`N'Folio', N'${role}'`), `sso-116 đăng ký ${role}`);
  }
  assert.ok(ops.includes('AuthorizePermission("PostService")') && ops.includes('PostServiceByRoom'), 'M7 gác bằng PostService');
  assert.ok(!/INSERT\s+(INTO\s+)?adm\.RoleDetail/i.test(sql), 'không cấp quyền cho vai trò nào');
  assert.match(sql, /DECLARE @DryRun\s+bit\s+=\s*1/);
});

test('Bốn endpoint FE ⇔ route BE (GET RoomChargePreview; POST PostRoomCharge / PostServiceByRoom / Adjust); lệnh ghi qua mutation pipe', () => {
  const svc = src('folio.service.ts');
  const ops = raw(BE, 'Controllers', 'FolioController.Ops.cs');
  for (const [verb, route] of [['get', 'RoomChargePreview'], ['post', 'PostRoomCharge'], ['post', 'PostServiceByRoom'], ['post', 'Adjust']]) {
    assert.ok(svc.includes(`this.http.${verb}<ApiResponseData<`) && svc.includes(`this.url + '/${route}'`), `FE gọi ${verb.toUpperCase()} ${route}`);
    assert.ok(ops.includes(`[Http${verb === 'get' ? 'Get' : 'Post'}("${route}")]`), `BE có ${route}`);
  }
  for (const m of ['postRoomCharge', 'postServiceByRoom', 'adjustAfter']) {
    assert.match(svc, new RegExp(`${m}\\([^)]*\\)[^{]*\\{\\s*return this\\.applyMutationPipe`), `${m} không retry (mutation pipe)`);
  }
});

test('Nút M1 hiện THEO QUYỀN và mở đúng hộp (cỡ hộp theo screens.yaml: xl / 2xl / fullscreen)', () => {
  const html = code(raw(DIR, 'main', 'folio-main.component.html'));
  const ts = src('main/folio-main.component.ts');
  // v2.3 #6 (H7): lối vào đợt 3 là MỤC của menu («Ghi khác ▾»; bốn biến thể tiền phòng ở «Tiền phòng ▾» từ 2026-12-11), vẫn gác theo quyền như cũ
  assert.match(html, /@if \(hasRole\(data\.roleKey\.PostService\)\) \{\s*<button mat-menu-item[^>]*\(click\)="openServiceByRoom\(\)"/);
  assert.match(html, /@if \(hasRole\(data\.roleKey\.PostRoomCharge\)\) \{[\s\S]*?openRoomCharge\(b\)/);
  assert.match(html, /@if \(hasRole\(data\.roleKey\.Adjust\)\) \{\s*(<mat-divider \/>\s*)?<button mat-menu-item[^>]*\(click\)="openAdjustAfter\(\)"/);
  assert.match(html, /@if \(hasRole\(data\.roleKey\.PostRoomCharge\)\) \{[\s\S]*?@for \(b of roomChargeBindings; track b\) \{\s*<button mat-menu-item[^>]*\(click\)="openRoomCharge\(b\)"/, 'H7: bốn biến thể là mục DỌC của menu');
  assert.match(ts, /openServiceByRoom\(\): void \{\s*if \(!this\.hasRole\(this\.data\.roleKey\.PostService\)\) return;\s*this\.openChild\(FolioServiceByRoomFormComponent, this\.writeData\(\), 'dialog-xl'\)/);
  assert.match(ts, /openRoomCharge\(bindingCode: string\): void \{\s*if \(!this\.hasRole\(this\.data\.roleKey\.PostRoomCharge\)\) return;\s*this\.openChild\(FolioRoomChargeDialogComponent, \{ \.\.\.this\.writeData\(\), bindingCode \}, 'dialog-2xl'\)/);
  // H6 (ui-design v2.2): nạp điều kiện mở TRƯỚC (openWhenReady) — không thoả ⇒ CHỈ hộp thông báo, KHÔNG mở M21 toàn màn hình; thoả ⇒ mở với kết quả đã nạp (hộp không gọi lại)
  const open = /openAdjustAfter\(\): void \{[\s\S]*?\n  \}\n/.exec(ts)?.[0] ?? '';
  assert.match(open, /^openAdjustAfter\(\): void \{\s*if \(!this\.hasRole\(this\.data\.roleKey\.Adjust\)\) return;/);
  assert.match(open, /const rows = this\.chosenRows;/);
  assert.match(open, /openWhenReady\(source, \(ready\) => \{/);
  assert.match(open, /loadAdjustAfterStart\(this\.service, this\.data\.reservationId,/);
  const notice = open.indexOf('if (head && !head.eligible)');
  const dialogAt = open.indexOf('this.openChild(FolioAdjustAfterFormComponent, { ...this.writeData(), rows, ready: of(start) }, \'dialog-fullscreen\')');
  assert.ok(notice > 0 && dialogAt > notice, 'kiểm eligible TRƯỚC khi mở hộp');
  assert.match(open.slice(notice, dialogAt), /ConfirmationDialogComponent[\s\S]*?hideCancel: true[\s\S]*?return;/, 'không thoả ⇒ chỉ thông báo rồi dừng');
  assert.match(open, /error: \(\) => \{[\s\S]*?this\.openChild\(FolioAdjustAfterFormComponent, \{ \.\.\.this\.writeData\(\), rows \}, 'dialog-fullscreen'\)/, 'lượt nạp lỗi ⇒ vẫn mở hộp để hộp tự báo lỗi + Thử lại');
  assert.match(open, /mustStop\(this\.destroyed, turn, this\.roleContext\.currentDepartment, false\)/);
  const child = src('adjust-after/folio-adjust-after-form.component.ts');
  assert.match(child, /takeReady\(this\.data, \(\) => loadAdjustAfterStart\(/, 'hộp dùng kết quả nạp trước nếu có, không thì tự nạp CÙNG nguồn');
  assert.ok(!html.includes('folio.main.laterNote'), 'bỏ câu «làm ở đợt sau» (ui-design §8)');
});

test('Hộp mới: footer gác đúng quyền; hỏi xác nhận TRƯỚC khi gửi; gửi qua RequestIntent; xác nhận tạo có tiêu điểm «Tạo» (UI-08-03-10)', () => {
  const role = { 'room-charge/folio-room-charge-dialog.component': 'PostRoomCharge', 'service-by-room/folio-service-by-room-form.component': 'PostService', 'adjust-after/folio-adjust-after-form.component': 'Adjust' };
  for (const f of NEW_FILES) {
    const ts = src(`${f}.ts`);
    const html = code(raw(DIR, `${f}.html`));
    assert.ok(html.includes(`[roleEdit]="data.roleKey.${role[f]}"`), `${f}: footer gác ${role[f]}`);
    assert.ok(html.includes('[hideSaveNew]="true"'), `${f}: không «Lưu & thêm mới» (UL22)`);
    const ask = ts.indexOf('await this.askConfirm(');
    const send = ts.indexOf('sendWithIntent(this.intent');
    assert.ok(ask > 0 && send > ask, `${f}: hỏi xác nhận rồi mới gửi theo ý định`);
  }
  assert.match(src('room-charge/folio-room-charge-dialog.component.ts'), /focusOk: true/);
  assert.match(src('service-by-room/folio-service-by-room-form.component.ts'), /focusOk: true/);
  assert.match(src('post-service/folio-post-service-form.component.ts'), /focusOk: true/);
  assert.match(src('payment/folio-payment-form.component.ts'), /focusOk: true/);
});

test('Lô: Thử lại / Tiếp tục gửi MÃ LÔ GỐC + đọc lại ngày hệ thống; «Xác nhận lại» là lô MỚI (retryOf null)', () => {
  const ts = src('room-charge/folio-room-charge-dialog.component.ts');
  assert.match(ts, /async retry\(\): Promise<void> \{\s*const root = this\.result\?\.batchRequestId;[\s\S]*?const date = await this\.freshSystemDate\(\);[\s\S]*?await this\.commit\(this\.lastLines, root, date\)/);
  assert.match(ts, /async reconfirm\(\)[\s\S]*?await this\.commit\(this\.view\.reconfirm, null, date\)/);
  assert.equal(/async reconfirm\(\)[^}]*this\.lastLines =/.test(ts), false, 'không gán lastLines trước hộp hỏi (review minor 6)');
  const m7 = src('service-by-room/folio-service-by-room-form.component.ts');
  assert.match(m7, /retry\(\): void \{\s*const root = this\.result\?\.batchRequestId;[\s\S]*?this\.confirmAndSend\(this\.lastRows, root\)/);
  assert.match(m7, /if \(!this\.canConfirm\) return this\.errorResult/);
});

test('F-08-08: mở bằng xem trước KHÔNG dòng (M23 khi không thoả), ghi chỉ khi canConfirm (bill về 0 theo bản xem trước mới nhất)', () => {
  const ts = src('adjust-after/folio-adjust-after-form.component.ts');
  assert.match(ts, /if \(!dto\.eligible\) \{[\s\S]*?ConfirmationDialogComponent[\s\S]*?hideCancel: true[\s\S]*?this\.close\(\)/);
  assert.match(ts, /if \(!this\.canConfirm\) return this\.errorResult/);
  assert.match(ts, /get canConfirm\(\): boolean \{ return adjustCanConfirm\(this\.preview, this\.previewSignature, this\.signature/);
});

test('M5 «Lưu và thêm mới» (BR-M08-047): chụp giá trị form TRƯỚC khi gửi, chỉ giữ khi đã ghi, đặt lại bằng resetForNextValues (GIỮ dịch vụ — không bỏ selectedService)', () => {
  const ts = src('post-service/folio-post-service-form.component.ts');
  assert.match(ts, /const snapshot = this\.form\.getRawValue\(\)[\s\S]*?const result = await this\.submit\([\s\S]*?this\.keptForNext = result \? snapshot : null;/);
  const reset = /afterResetForNext = \(\): void => \{([\s\S]*?)\n  \};/.exec(ts)?.[1] ?? '';
  assert.match(reset, /resetForNextValues\(\{ serviceId: kept\['serviceId'\]/);
  assert.match(reset, /this\.selectedService = service;/);
});

test('Mọi khoá i18n tĩnh dùng ở mẫu / mã mới có ở vi.json và en.json', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  const has = (obj, key) => key.split('.').reduce((o, k) => (o && typeof o === 'object' ? o[k] : undefined), obj) !== undefined;
  const keys = new Set();
  for (const f of [...NEW_FILES.flatMap((x) => [`${x}.html`, `${x}.ts`]), 'main/folio-main.component.html']) {
    for (const m of raw(DIR, f).matchAll(/'(folio\.[A-Za-z0-9_.-]+)'/g)) if (!m[1].endsWith('.')) keys.add(m[1]);
  }
  assert.ok(keys.size > 40, `đọc được khoá (${keys.size})`);
  for (const k of keys) {
    assert.ok(has(vi, k), `vi thiếu ${k}`);
    assert.ok(has(en, k), `en thiếu ${k}`);
  }
  for (const code of ['HOP_LE', 'TRUNG', 'THIEU_GIA', 'THIEU_MOC_GIO', 'CHUA_CO_GIO_RA', 'PHONG_KHONG_CON_CHECKIN', 'CAN_XAC_NHAN_LAI', 'ERR-DAY', 'ERR-BUSY']) {
    assert.ok(has(vi, `folio.rowCode.${code}`) && has(en, `folio.rowCode.${code}`), `mã dòng ${code}`);
  }
  for (const b of ['ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT']) assert.ok(has(vi, `folio.roomCharge.variant.${b}`) && has(en, `folio.roomCharge.variant.${b}`));
});

test('hộp tính tiền phòng: trong Folio của đơn chỉ tính đơn đó; toàn khách sạn CHỈ mở từ nút đầu trang màn Folio, Đóng ngày không còn lối này', () => {
  const dir = new URL('../../src/app/features/main/folio/room-charge/', import.meta.url);
  const ts = readFileSync(new URL('folio-room-charge-dialog.component.ts', dir), 'utf8');
  const html = readFileSync(new URL('folio-room-charge-dialog.component.html', dir), 'utf8');
  assert.doesNotMatch(ts + html, /scopeOrder|setScope|roomCharge\.scope|bookingFilter|applyBooking/);
  assert.equal([...ts.matchAll(/reservationId: this\.scopeId[,\s]/g)].length, 2, 'hai lần xem trước');
  assert.match(ts, /buildRoomChargePayload\(this\.data\.bindingCode, lines, page, note, expectedDate, this\.scopeId,/);
  assert.match(ts, /get scopeId\(\): number \| null \{ return this\.data\.hotelWide \? null : this\.reservationId; \}/);
  assert.match(ts, /if \(this\.data\.hotelWide\) \{[\s\S]*?key: 'bookingReference'/, 'cột Đơn chỉ khi tính cả khách sạn');
  const folio = readFileSync(new URL('../main/folio-main.component.ts', dir), 'utf8');
  assert.doesNotMatch(folio, /hotelWide/, 'Folio không mở phạm vi khách sạn');
  const list = readFileSync(new URL('../folio.component.ts', dir), 'utf8');
  assert.match(list, /bindingCode: 'ROOM_DAY', hotelWide: true, onChanged: \(\) => this\.searchPage\(\)/);
  assert.match(list, /this\.canChargeRooms \? \[pageBtn\('hotel', this\.translate\.instant\('folio\.menu\.roomChargeHotel'\)[^\n]*role: this\.roleKey\.PostRoomCharge/, 'nút đầu trang theo quyền Folio/PostRoomCharge');
  assert.match(list, /openHotelRoomCharge\(\): void \{\s*if \(!this\.canChargeRooms\) return;/);
  assert.match(list, /super\.ngOnInit\(\);\s*this\.openFromAddress\(\);/, '?reservationId= đọc trước lần tải đầu');
  assert.match(list, /delete params\['reservationId'\];\s*if \(Number\.isInteger\(id\) && id > 0\) this\.openFolio\(/);
  const na = new URL('../../src/app/features/main/night-audit/', import.meta.url);
  for (const file of ['close/night-audit-close.component.ts', 'close/night-audit-close.component.html', 'parts/night-audit-issue-list.component.ts', 'parts/night-audit-issue-list.component.html', 'parts/night-audit-close-work.component.ts', 'parts/night-audit-close-work.component.html']) {
    assert.doesNotMatch(readFileSync(new URL(file, na), 'utf8'), /chargeRooms|ChargeRooms|FolioRoomCharge|openRoomCharge|hotelWide/, file + ' không còn lối tính tiền phòng');
  }
});
