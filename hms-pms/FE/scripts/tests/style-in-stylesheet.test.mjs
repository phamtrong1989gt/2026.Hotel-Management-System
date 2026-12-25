// Dev 2026-12-20: KHÔNG viết style trong mã — style của component nằm ở tệp `.component.scss` cạnh nó, trong thư mục của module.
// `features/sample` (bản mẫu để duyệt) ngoài phạm vi. Ràng buộc tính lúc chạy (`[style.x.px]="…"`) không phải style viết tay.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const FEATURES = join(APP, 'features');
const files = readdirSync(FEATURES, { recursive: true }).map(String).filter((f) => !/^sample[\\/]/.test(f));
const read = (f) => readFileSync(join(FEATURES, f), 'utf8');

test('component .ts không khai styles: ; dùng styleUrl trỏ tệp .scss', () => {
  const bad = files.filter((f) => f.endsWith('.ts') && /^\s*styles\s*:/m.test(read(f)));
  assert.deepEqual(bad, [], 'chuyển CSS sang tệp .component.scss cạnh component');
});

test('template không viết style="…" hay khối <style>', () => {
  const bad = files.filter((f) => f.endsWith('.html') && /\sstyle="|<style[\s>]/.test(read(f).replace(/<!--[\s\S]*?-->/g, '')));
  assert.deepEqual(bad, [], 'chuyển sang lớp trong tệp .scss');
});
