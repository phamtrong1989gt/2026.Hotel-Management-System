// night-audit-names.test.mjs — dev 2026-12-13: mã kỹ thuật («MOD-10», «NA-14») phải hiện thành TÊN; ô chọn lọc không tự thêm «Tất cả» (lõi đã có); cột nút có tiêu đề «Hành động».
import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = join(APP, 'features', 'main', 'night-audit');
const BE = join(APP, '..', '..', '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application');
const read = (...p) => readFileSync(join(...p), 'utf8');
const json = (lang) => JSON.parse(read(DIR, 'i18n', `${lang}.json`))['night-audit'];
const rules = read(BE, 'NightAuditRules.cs');

const { mod, cleanup } = await loadTs(join(DIR, 'night-audit.util.ts'));
after(cleanup);

test('codeName / issueName: có khoá thì ra tên, chưa có khoá thì giữ mã', () => {
  const dict = { 'night-audit.module.MOD-10': 'Ca làm việc', 'night-audit.checkName.NA-14': 'Ca của bạn còn mở', 'night-audit.checkName.QUA_THOI_HAN_MO_LAI': 'Thời hạn mở lại' };
  const t = (key) => dict[key] ?? key;
  assert.equal(mod.codeName(t, 'module', 'MOD-10'), 'Ca làm việc');
  assert.equal(mod.codeName(t, 'module', 'MOD-99'), 'MOD-99');
  assert.equal(mod.codeName(t, 'module', null), '');
  assert.equal(mod.issueName(t, { issueCode: 'CA_CUA_MINH_CON_MO', checkCode: 'NA-14' }), 'Ca của bạn còn mở', 'mã vướng chưa có tên ⇒ tên kiểm');
  assert.equal(mod.issueName(t, { issueCode: 'QUA_THOI_HAN_MO_LAI', checkCode: 'QUA_THOI_HAN_MO_LAI' }), 'Thời hạn mở lại');
  assert.equal(mod.issueName(t, { issueCode: '', checkCode: 'NA-14' }), 'Ca của bạn còn mở', 'ô lý do chưa biết mã vướng');
  assert.equal(mod.issueName(t, { issueCode: 'LA', checkCode: 'NA-99' }), 'LA');
  assert.deepEqual(mod.moduleOptions([{ module: 'MOD-10' }, { module: 'MOD-10' }], (m) => mod.codeName(t, 'module', m)), [{ id: 'MOD-10', name: 'Ca làm việc' }]);
});

test('mọi kiểm và module mà máy chủ đăng ký đều có tên vi + en', () => {
  const pairs = [...rules.matchAll(/\("(NA-\d\d)", "(MOD-\d\d)"\)/g)];
  assert.ok(pairs.length >= 30, 'đọc được danh sách cặp bắt buộc');
  const codes = new Set([...pairs.map((p) => p[1]), ...[...rules.matchAll(/const string Check\w+ = "(NA-\d\d)"/g)].map((m) => m[1])]);
  for (const lang of ['vi', 'en']) {
    const s = json(lang);
    for (const code of codes) assert.ok(s.checkName[code], `${lang}: thiếu tên kiểm ${code}`);
    for (const [, , module] of pairs) assert.ok(s.module[module], `${lang}: thiếu tên ${module}`);
  }
});

test('tên module ở máy chủ (câu báo) trùng tên ở giao diện', () => {
  const server = Object.fromEntries([...rules.matchAll(/"(MOD-\d\d)" => "([^"]+)",/g)].map((m) => [m[1], m[2]]));
  assert.deepEqual(server, json('vi').module);
});

test('ô chọn lọc KHÔNG tự thêm mục «Tất cả» (ct-select-for-storage đã có một mục)', () => {
  for (const file of [['close', 'night-audit-close.component.ts'], ['scan', 'night-audit-scan.component.ts']]) assert.doesNotMatch(read(DIR, ...file), /id: '', name:/, file.join('/'));
  assert.doesNotMatch(read(DIR, '..', 'shift-cash-movement', 'shift-cash-movement.component.ts'), /id: '', name:/);
});

test('cột nút có tiêu đề (không ẩn nhãn)', () => {
  for (const file of [['parts', 'night-audit-issue-list'], ['parts', 'night-audit-issue-table'], ['scan', 'night-audit-scan']]) {
    assert.doesNotMatch(read(DIR, file[0], `${file[1]}.component.ts`), /hideLabel/, file.join('/'));
  }
  assert.equal(json('vi').issue.fix, 'Hành động');
});

test('câu chữ trên màn không chèn mã kỹ thuật (NA-nn, MOD-nn, mã quyết định A-nnn)', () => {
  const leaves = (node, path = '') => (typeof node === 'string' ? [[path, node]] : Object.entries(node).flatMap(([k, v]) => leaves(v, `${path}.${k}`)));
  for (const lang of ['vi', 'en']) {
    for (const [path, text] of leaves(json(lang))) assert.doesNotMatch(text, /\b(NA|MOD)-\d\d\b|\bA-\d{2,3}\b/, `${lang}${path}`);
  }
});
