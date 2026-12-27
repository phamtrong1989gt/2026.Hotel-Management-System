// Hộp chặn xoá danh mục in `<module>.refTable.<tableName>`; thiếu khoá thì người dùng thấy nguyên tên bảng máy chủ (vd «StockReceipt»).
// Bài này đọc hằng tên bảng ngay trong mã máy chủ rồi đòi mỗi tên có nhãn vi + en ở module tương ứng.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const here = (path) => fileURLToPath(new URL(path, import.meta.url));
const beDir = here('../../../BE/Modules/App.Modules.PMS/Application/');
const feDir = here('../../src/app/features/main/');

// Danh mục máy chủ → module FE in nhãn từng bảng.
const LABELLED = {
  AdvancedNote: 'advanced-note', BookingStatus: 'booking-status', ComplaintCategory: 'complaint-category', Floor: 'floor',
  GuestClass: 'guest-class', Payment: 'payment-method', Product: 'product', Room: 'room', RoomType: 'room-type',
  Service: 'service', ServiceType: 'service-type', Unit: 'measure-unit', Warehouse: 'warehouse', Zone: 'zone',
};
// Câu chặn của hai danh mục này chỉ nêu TỔNG số, không nêu tên bảng.
const TOTAL_ONLY = ['Partner', 'PartnerGroup'];

const declared = () => {
  const tables = new Map();
  for (const file of readdirSync(beDir).filter((f) => f.endsWith('.cs'))) {
    const found = [...readFileSync(beDir + file, 'utf8').matchAll(/const string (?:Reference)?Table\w+ = "(\w+)"/g)].map((m) => m[1]);
    if (!found.length) continue;
    const owner = file.replace(/(ReferenceCounts|Service(?=\.))?(\.\w+)?\.cs$/, '') || 'Service';
    tables.set(owner, [...new Set([...(tables.get(owner) ?? []), ...found])]);
  }
  return tables;
};

test('mọi danh mục máy chủ khai tên bảng tham chiếu đều được xếp loại ở đây', () => {
  const owners = [...declared().keys()].sort();
  assert.deepEqual(owners, [...Object.keys(LABELLED), ...TOTAL_ONLY].sort());
});

test('mọi tên bảng máy chủ có thể trả đều có nhãn ở cả vi và en', () => {
  const tables = declared();
  const missing = [];
  for (const [owner, module] of Object.entries(LABELLED)) {
    for (const lang of ['vi', 'en']) {
      const file = `${feDir}${module}/i18n/${lang}.json`;
      assert.ok(existsSync(file), file);
      const labels = JSON.parse(readFileSync(file, 'utf8').replace(/^\uFEFF/, ''))[module].refTable ?? {};
      for (const table of tables.get(owner) ?? []) if (!labels[table]) missing.push(`${module} ${lang} refTable.${table}`);
    }
  }
  assert.deepEqual(missing, []);
});
