// sample-release.test.mjs — trang mẫu UI (features/sample) KHÔNG nằm trong bản phát hành (dev 2026-12-26: «sample không build»).
// Đi theo mọi lượt nạp mã (tĩnh lẫn nạp lười) từ src/main.ts như trình dựng, có áp `fileReplacements` của từng cấu hình ở angular.json.
// Vì sao cần thêm ngoài check-platform-glue mục 5b: cổng đó chỉ xem angular.json thay đúng `sample.routes.ts`; route nạp THẲNG một tệp mẫu khác
// (trước 2026-12-27 app.routes.ts nạp thẳng khung `sample-shell`) thì cổng vẫn xanh mà mã mẫu vẫn vào bản phát hành.
import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import ts from 'typescript';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const abs = (...p) => resolve(ROOT, ...p).replace(/\\/g, '/');
const SAMPLE = `${abs('src/app/features/sample')}/`;
const builds = JSON.parse(readFileSync(abs('angular.json'), 'utf8')).projects.pms.architect.build.configurations;
// Bí danh `@features/*`, `@modules/*`… của tsconfig ⇒ [tiền tố, các thư mục thật].
const aliases = Object.entries(ts.readConfigFile(abs('tsconfig.json'), ts.sys.readFile).config.compilerOptions.paths)
  .map(([alias, dirs]) => [alias.replace(/\*$/, ''), dirs.map((d) => abs(d.replace(/\*$/, '')))]);

const lost = [];
/** Tệp thật của một lượt nạp `spec` viết trong `from`; gói npm ⇒ null; đường dẫn của mình mà không thấy tệp ⇒ ghi vào `lost`. */
const locate = (spec, from) => {
  const alias = aliases.find(([prefix]) => spec.startsWith(prefix));
  if (!spec.startsWith('.') && !alias) return null;
  const bases = alias ? alias[1].map((dir) => `${dir}/${spec.slice(alias[0].length)}`) : [resolve(dirname(from), spec).replace(/\\/g, '/')];
  const found = bases.flatMap((b) => [`${b}.ts`, `${b}/index.ts`, b]).find((f) => /\.\w+$/.test(f) && existsSync(f));
  if (!found) lost.push(`${from} → ${spec}`);
  return found ?? null;
};

const links = new Map();
/** Các tệp mà `file` nạp trực tiếp (đọc và phân tích mỗi tệp một lần cho mọi cấu hình). */
const linksOf = (file) => {
  if (!links.has(file)) {
    const specs = /\.ts$/.test(file) && existsSync(file) ? ts.preProcessFile(readFileSync(file, 'utf8'), true, true).importedFiles.map((i) => i.fileName) : [];
    links.set(file, specs.map((s) => locate(s, file)).filter(Boolean));
  }
  return links.get(file);
};

/** Tệp của thư mục mẫu có mặt trong bản dựng `name` (đường dẫn tính từ thư mục mẫu, đã sắp xếp). */
const sampleFilesIn = (name) => {
  const swap = new Map((builds[name].fileReplacements ?? []).map((r) => [abs(r.replace), abs(r.with)]));
  const seen = new Set();
  const queue = [abs('src/main.ts')];
  while (queue.length) {
    const file = queue.pop();
    if (seen.has(file)) continue;
    seen.add(file);
    for (const next of linksOf(file)) queue.push(swap.get(next) ?? next);
  }
  assert.ok(seen.size > 500, `${name}: chỉ đi được ${seen.size} tệp ⇒ phép dò hỏng, không kết luận được`);
  return [...seen].filter((f) => f.startsWith(SAMPLE)).map((f) => f.slice(SAMPLE.length)).sort();
};

test('đối chứng: bản dev có khung mẫu và mọi trang mẫu khai ở sample.routes.ts; phép dò không bỏ sót đường nạp nào', () => {
  const files = sampleFilesIn('development');
  const screens = linksOf(`${SAMPLE}sample.routes.ts`).filter((f) => f.endsWith('.sample.component.ts')).map((f) => f.slice(SAMPLE.length));
  assert.ok(screens.length > 0, 'không đọc được trang mẫu nào ở sample.routes.ts');
  for (const f of ['sample.routes.ts', 'sample-shell.component.ts', ...screens]) assert.ok(files.includes(f), f);
  assert.ok(!files.includes('sample.routes.off.ts'), 'bản dev phải dùng bảng route mẫu đầy đủ');
  assert.deepEqual(lost, []);
});

for (const name of ['production', 'uat']) {
  test(`bản ${name}: không tệp mẫu nào ngoài bảng route rỗng`, () => {
    assert.deepEqual(sampleFilesIn(name), ['sample.routes.off.ts']);
  });
}

test('bảng route rỗng xuất đúng các tên của sample.routes.ts (lệch tên thì chỉ bản phát hành mới hỏng, tsc và ngc không thấy)', () => {
  const tables = (file) => [...readFileSync(`${SAMPLE}${file}`, 'utf8').matchAll(/^export const (\w+): Routes = (\[\];)?/gm)].map((m) => ({ name: m[1], empty: !!m[2] }));
  const full = tables('sample.routes.ts');
  const off = tables('sample.routes.off.ts');
  assert.ok(full.length > 0);
  assert.deepEqual(off.map((t) => t.name).sort(), full.map((t) => t.name).sort());
  for (const t of off) assert.ok(t.empty, `${t.name} phải là mảng rỗng`);
});

test('thư mục mẫu không có tệp dịch riêng (i18n-build gộp mọi features/**/i18n/*.json vào tệp dịch chung, kể cả bản phát hành)', () => {
  const entries = readdirSync(SAMPLE, { recursive: true }).map((e) => String(e).replace(/\\/g, '/'));
  assert.ok(entries.length > 50, `chỉ thấy ${entries.length} mục ⇒ phép dò hỏng, không kết luận được`);
  assert.deepEqual(entries.filter((e) => /(^|\/)i18n\/[^/]+\.json$/.test(e)), []);
});
