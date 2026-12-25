// =============================================================================
// warehouse-i18n.test.mjs — canh tệp i18n của màn Danh mục kho (src/app/features/main/warehouse/i18n/{vi,en}.json).
//   Vì sao: thiếu một khoá ở MỘT ngôn ngữ ⇒ ngôn ngữ đó hiện khoá thô; hộp xác nhận lõi (`createCountConfirm` / `createGuardedBulkConfirm`) đòi NĂM hậu tố khoá `title · summary · line · ok · cancel` (+ `blockedNote` khi dùng
//   `blockedBy`) — thiếu `title` / `summary` / `line` ⇒ hộp hiện nguyên tên khoá. Màn còn đọc khoá nhãn bảng tham chiếu (`refTable.*`), câu chặn «kho xuất của dịch vụ» (`note.*`) và nhãn ô (UI-11: mỗi ô `controlOptions.x` có `{prefix}.x`, công tắc thêm `x-label`).
//   Kiểm: (1) vi · en CÙNG bộ khoá lá và CÙNG bộ tham số `{{…}}` ở từng khoá; (2) hai hộp xác nhận đủ khoá theo `countConfirmI18nKeys` của lõi (nạp bản thuần của lõi, không chép danh sách); (3) hai khoá câu chặn mà `usedByActiveServiceKey`
//   có thể trả ra đều tồn tại và nhận đúng tham số; (4) đủ nhãn năm bảng tham chiếu (WAREHOUSE_REFERENCE_TABLES) + nhãn ô + nhãn nút hàng loạt.
//   Giới hạn nói thẳng: chỉ kiểm tệp i18n — KHÔNG kiểm chữ hiện đúng ở giao diện (soi tay, chưa kiểm trình duyệt).
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/warehouse-i18n.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { APP, loadTs } from './_ts-loader.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
/** count-confirm.ts của lõi (`@ui/dialogs/count-confirm/count-confirm`) — bản THUẦN (chỉ `import type`), nạp được vào `node --test`. */
const COUNT_CONFIRM = join(HERE, '..', '..', '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'dialogs', 'count-confirm', 'count-confirm.ts');

let core;
let model;
let util;
const cleanups = [];

before(async () => {
  const a = await loadTs(COUNT_CONFIRM);
  core = a.mod;
  cleanups.push(a.cleanup);
  const b = await loadTs(join(APP, 'features', 'main', 'warehouse', 'warehouse.model.ts'));
  model = b.mod;
  cleanups.push(b.cleanup);
  const c = await loadTs(join(APP, 'features', 'main', 'warehouse', 'warehouse-references.util.ts'));
  util = c.mod;
  cleanups.push(c.cleanup);
});

after(() => cleanups.forEach((fn) => fn?.()));

const dir = join(APP, 'features', 'main', 'warehouse', 'i18n');
const vi = JSON.parse(readFileSync(join(dir, 'vi.json'), 'utf8'));
const en = JSON.parse(readFileSync(join(dir, 'en.json'), 'utf8'));

/** Khoá lá của một đối tượng i18n lồng nhau → { đường dẫn chấm: chuỗi }. */
function leafMap(obj, prefix = '') {
  const out = {};
  for (const [k, v] of Object.entries(obj)) {
    if (v !== null && typeof v === 'object') Object.assign(out, leafMap(v, `${prefix}${k}.`));
    else out[`${prefix}${k}`] = v;
  }
  return out;
}

/** Tập tham số `{{…}}` của một chuỗi (đã sắp, không trùng). */
const params = (s) => [...new Set([...String(s).matchAll(/\{\{\s*(\w+)\s*\}\}/g)].map((m) => m[1]))].sort();

/** Đọc một khoá lá theo đường dẫn chấm (không có ⇒ undefined). */
const get = (lang, path) => path.split('.').reduce((o, k) => (o == null ? undefined : o[k]), lang.warehouse);

test('i18n: mỗi tệp một khoá gốc `warehouse` (modulePrefix = kebab = tên thư mục); vi và en CÙNG bộ khoá lá', () => {
  assert.deepEqual(Object.keys(vi), ['warehouse']);
  assert.deepEqual(Object.keys(en), ['warehouse']);
  assert.deepEqual(Object.keys(leafMap(vi)).sort(), Object.keys(leafMap(en)).sort());
});

test('i18n: mọi khoá có chuỗi không rỗng ở cả vi và en, và CÙNG bộ tham số {{…}} (đổi tên tham số ở một ngôn ngữ ⇒ hộp hiện «{{n}}» thô)', () => {
  const lv = leafMap(vi);
  const le = leafMap(en);
  for (const key of Object.keys(lv)) {
    assert.ok(typeof lv[key] === 'string' && lv[key].trim().length > 0, `vi.${key} rỗng`);
    assert.ok(typeof le[key] === 'string' && le[key].trim().length > 0, `en.${key} rỗng`);
    assert.deepEqual(params(lv[key]), params(le[key]), `tham số của ${key} lệch giữa vi và en`);
  }
});

test('i18n: hai hộp xác nhận đủ khoá theo `countConfirmI18nKeys` của lõi — M4 (inDialog, có titleParams + blockedBy ở hộp Sửa không nối blockedNote) · M6 (hàng loạt, có blockedNote)', () => {
  for (const [prefix, withBlocked] of [['warehouse.confirm.deactivate', false], ['warehouse.confirm.deactivateBulk', true]]) {
    for (const key of core.countConfirmI18nKeys(prefix, withBlocked)) {
      const path = key.replace(/^warehouse\./, '');
      for (const [name, lang] of [['vi', vi], ['en', en]]) assert.ok(typeof get(lang, path) === 'string' && get(lang, path).length > 0, `thiếu ${name}: ${key}`);
    }
  }
  assert.equal(core.countConfirmI18nKeys('x', true).length, 6, 'lõi: sáu khoá khi dùng blockedBy');
});

test('i18n: tham số của từng khoá khớp nơi truyền — M4 title {name} · summary (không tham số) · line {table,n}; M6 title {n} · summary (không tham số) · line {code,name,n,mainNote} · blockedNote {n}', () => {
  for (const lang of [vi, en]) {
    assert.deepEqual(params(get(lang, 'confirm.deactivate.title')), ['name']);
    assert.deepEqual(params(get(lang, 'confirm.deactivate.summary')), [], 'dev 2026-12-24: tóm tắt nêu loại, không «{n} bản ghi»');
    assert.deepEqual(params(get(lang, 'confirm.deactivate.line')), ['n', 'table']);
    assert.deepEqual(params(get(lang, 'confirm.deactivateBulk.title')), ['n']);
    assert.deepEqual(params(get(lang, 'confirm.deactivateBulk.summary')), []);
    assert.deepEqual(params(get(lang, 'confirm.deactivateBulk.line')), ['code', 'mainNote', 'n', 'name']);
    assert.deepEqual(params(get(lang, 'confirm.deactivateBulk.blockedNote')), ['n'], 'helper lõi truyền { n } (không phải {{a}} như bản chép tay cũ)');
    assert.deepEqual(params(get(lang, 'confirm.delete.message')), ['code']);
    assert.deepEqual(params(get(lang, 'deleteBlocked')), ['n'], 'câu lùi của lõi deleteGate (chỉ truyền { n })');
    assert.deepEqual(params(get(lang, 'deleteBlockedBy')), ['list'], 'câu nêu loại do checkDelete dựng');
    assert.deepEqual(params(get(lang, 'chipAria')), ['count', 'label']);
  }
});

test('i18n: hai khoá câu chặn «kho xuất của dịch vụ» mà usedByActiveServiceKey có thể trả ra đều có; khoá nêu mã nhận {codes,more}, khoá chỉ nêu số nhận {n}; «và N dịch vụ khác» nhận {n}', () => {
  const withCodes = util.usedByActiveServiceKey({ activeCount: 2, codes: ['A', 'B'] });
  const countOnly = util.usedByActiveServiceKey({ activeCount: 2, codes: [] });
  for (const lang of [vi, en]) {
    assert.deepEqual(params(get(lang, withCodes)), ['codes', 'more']);
    assert.deepEqual(params(get(lang, countOnly)), ['n']);
    assert.deepEqual(params(get(lang, 'note.andMore')), ['n']);
  }
  assert.ok(get(vi, 'note.usedByActiveService').startsWith('Kho đang là kho xuất của dịch vụ'), 'cùng chữ với câu của máy chủ (UsedByActiveServiceMessage)');
});

test('i18n: đủ nhãn năm bảng tham chiếu, nhãn ô (UI-11: code · name · isActive + isActive-label), nhãn nút hàng loạt, tiêu đề hộp, pill Kho mặc định, trợ giúp', () => {
  for (const [name, lang] of [['vi', vi], ['en', en]]) {
    for (const table of model.WAREHOUSE_REFERENCE_TABLES) assert.ok(get(lang, `refTable.${table}`), `thiếu ${name}: refTable.${table}`);
    for (const key of ['code', 'name', 'isActive', 'isActive-label', 'createdDate', 'updatedDate', 'title', 'title-l', 'modal-create', 'modal-edit', 'mainPill', 'bulkActivate', 'bulkDeactivate', 'bulkDelete', 'bulkDeleteTitle', 'bulkDeleteMessage',
      'helpTitle', 'helpBody', 'chipsLabel', 'chipAria', 'emptyFiltered', 'emptyClear', 'empty', 'emptyAdd', 'loadError.title', 'loadError.hint', 'note.main']) {
      assert.ok(get(lang, key), `thiếu ${name}: ${key}`);
    }
  }
  assert.equal(model.WAREHOUSE_REFERENCE_TABLES.length, 5, 'DC-12: năm bảng tham chiếu');
  assert.equal(model.WAREHOUSE_PAGE_SIZE, 50, 'R-02-16-19: cỡ trang mặc định 50');
});
