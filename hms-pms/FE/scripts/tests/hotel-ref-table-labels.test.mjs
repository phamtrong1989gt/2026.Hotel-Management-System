// hotel-ref-table-labels.test.mjs — hộp «Ngừng sử dụng khách sạn?» đếm mọi bảng thuộc khách sạn (thực thể `IHotelScoped` ở BE). Bảng thiếu nhãn `hotel.refTable.<Bảng>` thì hộp hiện tên bảng tiếng Anh ⇒ module mới phải thêm nhãn.
import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const MODULE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');

/** Tên các thực thể có `IHotelScoped` trong khai báo lớp. */
function scopedTables() {
  return readdirSync(MODULE, { recursive: true }).filter((f) => f.endsWith('.cs') && !/[\\/](bin|obj)[\\/]/.test(f))
    .flatMap((f) => [...readFileSync(join(MODULE, f), 'utf8').matchAll(/^\s*public (?:sealed |partial )*class (\w+)\s*:([^{\n]*)/gm)])
    .filter((m) => /\bIAggregateRoot\b/.test(m[2]) && /\bIHotelScoped\b/.test(m[2])).map((m) => m[1]);
}

test('mọi bảng thuộc khách sạn có nhãn đọc được ở vi và en', { skip: !existsSync(MODULE) && 'không có mã BE cạnh FE' }, () => {
  const tables = scopedTables();
  assert.ok(tables.length >= 70, `chỉ thấy ${tables.length} bảng — đổi cách khai thực thể?`);
  for (const lang of ['vi', 'en']) {
    const labels = JSON.parse(readFileSync(join(APP, 'features', 'main', 'hotel', 'i18n', `${lang}.json`), 'utf8')).hotel.refTable;
    assert.deepEqual(tables.filter((t) => !labels[t]), [], lang);
  }
});
