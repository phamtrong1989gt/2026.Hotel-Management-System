// A-237 (K3-8): bộ lint / format chưa bao giờ được cài — lệnh và tệp cấu hình chết không được quay lại.
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { test } from 'node:test';

const at = (path) => new URL(`../../${path}`, import.meta.url);
const pkg = JSON.parse(readFileSync(at('package.json'), 'utf8'));
const installed = { ...pkg.dependencies, ...pkg.devDependencies };

test('package.json không khai lệnh gọi eslint / prettier khi chưa cài chúng', () => {
  for (const [name, command] of Object.entries(pkg.scripts)) {
    for (const tool of ['eslint', 'prettier']) {
      assert.ok(!new RegExp(`(^|&&|\\s)${tool}(\\s|$)`).test(command) || installed[tool], `lệnh «${name}» gọi ${tool} chưa cài`);
    }
  }
  for (const name of ['lint', 'lint:fix', 'format', 'format:check']) assert.equal(pkg.scripts[name], undefined, `lệnh «${name}» đã bỏ`);
});

test('không còn tệp cấu hình eslint / prettier; .editorconfig giữ nguyên', () => {
  for (const file of ['eslint.config.js', '.prettierrc.json', '.prettierignore']) assert.equal(existsSync(at(file)), false, `${file} đã xoá`);
  assert.ok(existsSync(at('.editorconfig')));
});
