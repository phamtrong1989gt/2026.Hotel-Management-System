// =============================================================================
// catalog-code-lock.test.mjs — KHOÁ Ô MÃ khi SỬA ở MỌI hộp danh mục (dev 2026-12-09 «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»).
//   Luật: Mã KHÔNG đổi được sau khi tạo (máy chủ từ chối CODE_IMMUTABLE «Mã không đổi được sau khi tạo» — BE test CatalogCodeImmutableTests). Hộp Sửa khoá ô Mã bằng `disable()` NGAY khi mở
//   (TRƯỚC `initFormWithDto`, vì `controlOptions` chụp `disabled` lúc dựng — fe-codegen-guide §1f), biểu tượng khoá thay biểu tượng thẻ.
//   RỦI RO ĐÃ CANH (mỗi hộp một ca): ô bị `disable()` KHÔNG nằm trong `form.value` ⇒ lệnh Sửa dựng từ `form.value` sẽ THIẾU Mã và máy chủ báo «Mã không được để trống». Mỗi hộp phải dựng lệnh Sửa từ
//   `this.form.getRawValue()` (không dùng `this.form.value`), và hàm dựng thân lệnh (nếu có) phải mang Mã.
//   Phạm vi: 17 hộp (15 module danh mục + Dịch vụ + Loại dịch vụ). Hotel là NGOẠI LỆ (không thuộc danh sách).
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn của từng hộp + chạy HÀM THUẦN dựng thân lệnh + chạy FormGroup thật của Angular; KHÔNG dựng cả component (kéo theo base dialog, DI, dịch).
//   Đột biến thử trên bản sao: bỏ dòng `disable(...)` khỏi ngOnInit của một hộp ⇒ ca «khoá TRƯỚC initFormWithDto» của hộp đó đỏ; đổi `getRawValue()` thành `value` ⇒ ca «getRawValue» đỏ.
// =============================================================================

import '@angular/compiler';
import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { APP, loadTs } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
// Bỏ chú thích khối, chú thích dòng và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '').replace(/\r/g, '');
const read = (...p) => code(readFileSync(join(MAIN, ...p), 'utf8'));

/** `builder`: [tệp util, tên hàm, (raw) => đối số] — hàm thuần dựng thân lệnh Sửa; thiếu ⇒ hộp gửi thẳng `getRawValue()`. */
const DIALOGS = [
  { m: 'zone' },
  { m: 'floor', builder: ['floor/floor.util.ts', 'buildSavePayload', (raw) => [raw, true]] },
  { m: 'room-type', builder: ['room-type/room-type.util.ts', 'buildSavePayload', (raw) => [raw, true]] },
  { m: 'room', builder: ['room/room.util.ts', 'buildEditPayload', (raw) => [raw, false]], createFlag: 'isCreate' },
  { m: 'partner', builder: ['partner/partner.util.ts', 'buildWritePayload', (raw) => [raw, 1, true]], editFlag: 'isEditing' },
  { m: 'partner-group', builder: ['partner-group/partner-group.util.ts', 'buildWritePayload', (raw) => [raw, 1, true]] },
  { m: 'product', builder: ['product/product-payload.util.ts', 'buildEditPayload', (raw) => [raw, 7]], createFlag: 'isCreate' },
  { m: 'measure-unit' },
  { m: 'guest-class' },
  { m: 'booking-status' },
  { m: 'payment-method' },
  { m: 'warehouse', builder: ['warehouse/warehouse-references.util.ts', 'buildEditPayload', (raw) => [raw, 3]] },
  { m: 'advanced-note', builder: ['advanced-note/advanced-note-payload.util.ts', 'buildSavePayload', (raw) => [raw, true]] },
  { m: 'complaint-category' },
  { m: 'notification-template' },
  { m: 'service-type', serviceStyle: false },
  { m: 'service', serviceStyle: true },
];

/** Giá trị thô GIỐNG `form.getRawValue()` của hộp Sửa: đủ ô, Mã (đã khoá) vẫn có mặt. */
const raw = (over = {}) => ({
  id: 7, code: '  KEEP01 ', name: ' Tên ', status: true, isActive: true, zoneId: 4, floorId: 11, roomTypeId: 2, order: 5, guestNumber: 2, partnerGroupId: 3,
  unitId: 3, price: 25000, importPrice: 18000, minimumInventory: 10, maximumInventory: 200, useWarehouse: false, serviceIds: [7, 9], ...over,
});

/** Thân của `ngOnInit() { ... }` (tới dòng `  }` đầu tiên thụt hai ô). */
const ngOnInitBody = (ts) => /\n  ngOnInit\(\) \{([\s\S]*?)\n  \}\n/.exec(ts)?.[1] ?? '';

const cleanups = [];
const utils = new Map();
before(async () => {
  for (const d of DIALOGS) {
    if (!d.builder) continue;
    const loaded = await loadTs(join(MAIN, d.builder[0]));
    cleanups.push(loaded.cleanup);
    utils.set(d.m, loaded.mod);
  }
});
after(() => cleanups.forEach((c) => c?.()));

for (const d of DIALOGS) {
  const ts = () => read(d.m, 'edit', `${d.m}-edit.component.ts`);
  const html = () => read(d.m, 'edit', `${d.m}-edit.component.html`);

  test(`${d.m}: hộp Sửa KHOÁ ô Mã NGAY khi mở — TRƯỚC initFormWithDto (controlOptions chụp disabled lúc dựng)`, () => {
    const src = ts();
    if (d.m === 'service') {
      // Dịch vụ: ô khai `disabled: editing` NGAY ở FormBuilder (editing = !!data?.dto).
      assert.match(src, /const editing = !!data\?\.dto;/);
      assert.match(src, /code: \[\{ value: null, disabled: editing \}/);
      return;
    }
    const body = ngOnInitBody(src);
    // Mẫu thông báo khoá cả Mã · Loại · Kênh bằng một vòng lặp (R-14-01-2/5/6).
    const loop = d.m === 'notification-template' ? body.indexOf("for (const name of ['code', 'triggerCode', 'channel']) this.form.get(name)?.disable({ emitEvent: false })") : -1;
    const lock = loop >= 0 ? loop : body.indexOf(".get('code')?.disable({ emitEvent: false })");
    assert.ok(lock >= 0, `${d.m}: ngOnInit phải khoá ô Mã khi Sửa`);
    assert.ok(lock < body.indexOf('this.initFormWithDto('), `${d.m}: khoá phải đứng TRƯỚC initFormWithDto`);
    // Chỉ khoá khi SỬA (Thêm mới ô Mã mở): có điều kiện bao quanh dòng khoá.
    assert.match(body.slice(Math.max(0, lock - 80), lock), /if \(/, `${d.m}: khoá phải có điều kiện «đang sửa»`);
  });

  test(`${d.m}: ô Mã đổi biểu tượng thẻ → khoá khi Sửa`, () => {
    const h = html();
    const control = /<ct-(?:textbox|field)\b[^>]*controlOptions\.code[^>]*>/.exec(h)?.[0] ?? '';
    assert.ok(control, `${d.m}: thiếu ô Mã trong mẫu`);
    assert.match(control, /\[prefixIcon\]="[^"]*'lock'[^"]*"/, `${d.m}: biểu tượng khoá khi Sửa`);
    assert.match(control, /'tag'/, `${d.m}: biểu tượng thẻ khi Thêm`);
  });

  test(`${d.m}: lệnh Sửa dựng từ getRawValue() — ô khoá không nằm trong form.value`, () => {
    const src = ts();
    assert.match(src, /this\.form\.getRawValue\(\)/, `${d.m}: phải đọc getRawValue()`);
    assert.doesNotMatch(src, /this\.form\.value\b/, `${d.m}: KHÔNG dựng lệnh từ this.form.value (thiếu Mã đã khoá)`);
  });

  if (d.builder) {
    test(`${d.m}: hàm dựng thân lệnh Sửa mang Mã từ giá trị thô của ô đã khoá (máy chủ cắt khoảng trắng đầu / cuối)`, () => {
      const [, fn, args] = d.builder;
      const body = utils.get(d.m)[fn](...args(raw()));
      assert.equal(String(body.code ?? '').trim(), 'KEEP01', `${d.m}.${fn}: Mã phải có mặt trong thân lệnh Sửa`);
    });
  }
}

test('Cơ chế: ô disable() KHÔNG nằm trong form.value nhưng vẫn nằm trong getRawValue() (lý do mọi hộp phải đọc getRawValue); ô khoá không chặn form hợp lệ', () => {
  const form = new FormGroup({ id: new FormControl(7), code: new FormControl('KEEP01', [Validators.required]), name: new FormControl('Tên', [Validators.required]) });
  form.get('code').disable({ emitEvent: false });
  assert.equal('code' in form.value, false, 'form.value bỏ ô đã khoá');
  assert.equal(form.getRawValue().code, 'KEEP01', 'getRawValue giữ ô đã khoá');
  assert.equal(form.valid, true, 'ô đã khoá không tính vào hợp lệ');
});

// ── Đơn vị tính ĐÃ DÙNG ⇒ khoá ô TÊN (R-01-03-11, dev 2026-12-09; thay hộp M5 «xác nhận đổi tên») ─────────────────────────────────────────────────

test('measure-unit: ô Tên khoá khi đơn vị đã dùng — đếm CountReferences cùng lúc GetById, ghi chú MỘT dòng cố định (không nhảy chiều cao), không còn hộp M5', () => {
  const ts = read('measure-unit', 'edit', 'measure-unit-edit.component.ts');
  const h = read('measure-unit', 'edit', 'measure-unit-edit.component.html');
  const body = ngOnInitBody(ts);
  assert.ok(body.indexOf("this.form.get('name')?.disable({ emitEvent: false })") >= 0 && body.indexOf("this.form.get('name')?.disable") < body.indexOf('this.initFormWithDto('), 'khoá tạm ô Tên TRƯỚC initFormWithDto');
  assert.match(body, /this\.nameLock = 'loading'/);
  assert.match(body, /if \(this\.isEdit\) void this\.loadNameLock\(\);/, 'đếm sau khi nối initFormWithDto, CHỈ khi Sửa');
  assert.match(ts, /state = refs\.total > 0 \? 'locked' : 'none';/, 'đã dùng ⇒ khoá; chưa dùng ⇒ mở');
  assert.match(ts, /let state: NameLockState = 'unknown';/, 'không đếm được ⇒ giữ khoá (fail-closed)');
  assert.match(ts, /if \(restoreOnLock && state === 'locked'\) this\.form\.get\('name'\)\?\.setValue\(this\.data\?\.dto\?\.name/, 'bị máy chủ từ chối ⇒ chép Tên gốc rồi khoá');
  assert.match(ts, /this\.updateControlOptionsValueByName\('name'\)/, 'dựng lại controlOptions sau mỗi lần đổi khoá (§1f)');
  assert.match(h, /<p class="g-field__note">\{\{ nameNote \}\}&nbsp;<\/p>/, 'dòng ghi chú cố định, &nbsp; giữ chỗ');
  assert.match(h, /controlOptions\.name" \[prefixIcon\]="nameLock === 'none' \? 'label' : 'lock'"/);
  // Đã bỏ hẳn luồng «đổi tên có xác nhận» (M5) và cờ confirmUnitRename.
  for (const [what, text] of [['component', ts], ['template', h], ['model', read('measure-unit', 'measure-unit.model.ts')]]) {
    assert.doesNotMatch(text, /confirmUnitRename|isUnitRenamed|confirmRename|MeasureUnitRenameConfirm|confirm\.rename/, `${what}: còn dấu vết luồng M5 đã bỏ`);
  }
  for (const lang of ['vi', 'en']) {
    const j = JSON.parse(readFileSync(join(MAIN, 'measure-unit', 'i18n', `${lang}.json`), 'utf8'))['measure-unit'];
    assert.ok(j.note.nameLocked.includes('{{n}}') && j.note.lockUnknown.length > 0, `${lang}: thiếu note.nameLocked / note.lockUnknown`);
    assert.equal(j.confirm.rename, undefined, `${lang}: còn khoá confirm.rename`);
  }
});
