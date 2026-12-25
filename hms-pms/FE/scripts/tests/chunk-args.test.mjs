// =============================================================================
// chunk-args.test.mjs — HÀNH VI của `chunkByLength` (scripts/tests/_chunk-args.mjs): chia đối số thành lô đủ ngắn để `check-unit.mjs` không dính ENAMETOOLONG.
// Ca chính: danh sách giống thật (439 đường dẫn, ≈35 000 ký tự — vượt 32 767 của Windows) phải được chia thành nhiều lô, mỗi lô ≤ ngân sách, không mất / không đổi
// thứ tự tệp. Giới hạn nói thẳng: đây là hàm thuần; việc `spawnSync` thật với từng lô do `check-unit.mjs` làm và chỉ chứng minh được bằng cách chạy cổng.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { DEFAULT_CHUNK_CHARS, chunkByLength } from './_chunk-args.mjs';

/** Dòng lệnh tối đa Windows nhận (CreateProcess). */
const WINDOWS_MAX = 32767;

/** Đường dẫn giả dài cỡ đường dẫn test thật (≈80 ký tự). */
const fakePaths = (n) => Array.from({ length: n }, (_, i) => `E:/CongViec/Hotel Management System/hms-pms/FE/scripts/tests/ten-test-${String(i).padStart(4, '0')}.test.mjs`);

test('đầu vào rỗng ⇒ không có lô nào', () => {
  assert.deepEqual(chunkByLength([]), []);
});

test('danh sách ngắn ⇒ đúng MỘT lô, giữ nguyên thứ tự', () => {
  const items = ['b.test.mjs', 'a.test.mjs', 'c.test.mjs'];
  assert.deepEqual(chunkByLength(items), [items]);
});

test('439 đường dẫn thật (vượt giới hạn Windows nếu gộp một lệnh) ⇒ nhiều lô, mỗi lô ≤ ngân sách, ghép lại đúng danh sách gốc', () => {
  const items = fakePaths(439);
  const joinedLength = items.join(' ').length;
  assert.ok(joinedLength > WINDOWS_MAX, `ca thử phải mô phỏng đúng sự cố: ${joinedLength} ≤ ${WINDOWS_MAX}`);
  const chunks = chunkByLength(items);
  assert.ok(chunks.length >= 2, 'phải chia thành ít nhất hai lô');
  for (const chunk of chunks) {
    assert.ok(chunk.join(' ').length < WINDOWS_MAX, 'mỗi lô phải đủ ngắn để spawn');
    assert.ok(chunk.join(' ').length <= DEFAULT_CHUNK_CHARS, 'mỗi lô trong ngân sách mặc định');
  }
  assert.deepEqual(chunks.flat(), items, 'ghép các lô phải ra lại đúng danh sách gốc, cùng thứ tự');
});

test('ngân sách nhỏ ⇒ chia theo ngân sách, không lô rỗng', () => {
  const items = ['aaaa', 'bbbb', 'cccc', 'dddd'];
  const chunks = chunkByLength(items, 16);
  assert.ok(chunks.length > 1);
  assert.ok(chunks.every((c) => c.length > 0), 'không có lô rỗng');
  assert.deepEqual(chunks.flat(), items);
});

test('một đối số tự nó dài hơn ngân sách ⇒ vẫn được đưa ra thành lô riêng, không bị bỏ', () => {
  const long = 'x'.repeat(100);
  const chunks = chunkByLength(['a', long, 'b'], 20);
  assert.deepEqual(chunks, [['a'], [long], ['b']]);
});
