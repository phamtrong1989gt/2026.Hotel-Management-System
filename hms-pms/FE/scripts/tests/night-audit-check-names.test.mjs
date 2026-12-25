// =============================================================================
// night-audit-check-names.test.mjs — canh danh mục TÊN KIỂM Night Audit giữ ở hai nơi cho khớp chữ:
//   BE `NightAuditCheckNames` (báo cáo Night Audit: màn khối (g) + bản in PDF) ↔ FE `night-audit/i18n/vi.json` (`night-audit.checkName` + `night-audit.level`: màn Đóng ngày / Nhật ký).
//   Vì sao: báo cáo không hiện mã NA-nn / R / W / H; nếu một bên đổi chữ mà bên kia không đổi thì cùng một kiểm có hai tên khác nhau trên hai màn.
//   Giới hạn: chỉ so chữ vi (en do FE tự giữ); KHÔNG chạy BE.
//   Chạy: `node --test scripts/tests/night-audit-check-names.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const BE_FILE = process.env.NIGHT_AUDIT_NAMES_BE || join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'NightAuditCheckNames.cs');
const FE_FILE = process.env.NIGHT_AUDIT_NAMES_FE || join(APP, 'features', 'main', 'night-audit', 'i18n', 'vi.json');

const be = readFileSync(BE_FILE, 'utf8');
const fe = JSON.parse(readFileSync(FE_FILE, 'utf8'))['night-audit'];

test('tên kiểm NA-nn: BE = FE (mỗi mã BE có đúng chữ ở màn Đóng ngày)', () => {
  const pairs = [...be.matchAll(/\["(NA-\d\d)"\] = "([^"]+)"/g)].map((m) => [m[1], m[2]]);
  assert.ok(pairs.length >= 30, 'đọc được danh mục tên kiểm ở BE');
  for (const [code, name] of pairs) assert.equal(fe.checkName[code], name, `${code}: BE «${name}» ≠ FE «${fe.checkName[code]}»`);
  const feCodes = Object.keys(fe.checkName).filter((k) => /^NA-\d\d$/.test(k));
  const beCodes = new Set(pairs.map((p) => p[0]));
  // NA-36 «Kiểm tra của kênh bán»: tên do FE đặt (dev 2026-12-24 S1b — màn không được hiện mã thô); BE chưa có trong NightAuditCheckNames.cs ⇒ việc của BE (backlog NightAudit).
  const FE_ONLY = new Set(['NA-36']);
  for (const code of feCodes.filter((c) => !FE_ONLY.has(c))) assert.ok(beCodes.has(code), `${code} có ở FE nhưng thiếu ở BE (báo cáo sẽ hiện mã thô)`);
  for (const code of FE_ONLY) assert.ok(fe.checkName[code] && !beCodes.has(code), `${code}: danh sách FE-only phải khớp thực tế (xoá khỏi danh sách khi BE đã có tên)`);
});

test('chữ của mức H / R / W: BE = FE', () => {
  const level = (c, expected) => {
    const m = new RegExp(`"${c}" => "([^"]+)"`).exec(be);
    assert.ok(m, `BE thiếu mức ${c}`);
    assert.equal(m[1], expected, `mức ${c}`);
  };
  level('H', fe.level.HIGH);
  level('R', fe.level.REASON);
  level('W', fe.level.WARN);
});
