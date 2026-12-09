// =============================================================================
// room-plan-board.util.test.mjs — chữ của ô phòng (ui-review R-12 / R-20 / R-23, lượt 5): tooltip + aria dùng MỘT bộ tên buồng phòng, KHÔNG «Bẩn · Bẩn» ở phòng trống, aria có buồng phòng của
//   phòng Đang ở / Đã đặt / Sắp trả, phòng Hỏng thay buồng phòng bằng loại khoá + lý do + «Quá hạn dự kiến».
//   Chạy: `node --test scripts/tests/room-plan-board.util.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const HERE = join(APP, 'features', 'main', 'room-plan', 'parts');
const { mod, cleanup } = await loadTs(join(HERE, 'room-plan-board.util.ts'));
after(cleanup);

// Hàm dịch giả: trả về khoá + tham số để thấy rõ ghép chữ.
const T = {
  'room-plan.blockType.outOfOrder': 'Hỏng tạm thời', 'room-plan.blockType.outOfService': 'Ngừng phục vụ', 'room-plan.blockOverdue': 'Quá hạn dự kiến', 'room-plan.noteMark': 'Có ghi chú',
};
const t = (key, p) => (key === 'room-plan.board.cardAria' ? `Phòng ${p.room}, ${p.status}` : (T[key] ?? key));
const room = (extra = {}) => ({ id: 1, code: '203', roomTypeName: 'Standard đôi', blockType: null, blockReason: null, blockOverdue: false, ...extra });
const base = { hk: 'Bẩn', notes: '', flagTexts: [], t, line: '', noteLine: false };

test('Phòng TRỐNG: trạng thái đã là buồng phòng ⇒ tooltip + aria KHÔNG lặp «Bẩn · Bẩn»', () => {
  const r = mod.tileTexts({ ...base, room: room({ code: '102' }), status: 'Bẩn', vacant: true, out: false });
  assert.equal(r.tip, '102 · Standard đôi\nBẩn');
  assert.equal(r.aria, 'Phòng 102, Bẩn');
  assert.ok(!r.tip.includes('Bẩn · Bẩn') && !r.aria.includes('Bẩn, Bẩn'));
});

test('Phòng Đang ở: tooltip «Đang ở · Sạch» và aria CÓ buồng phòng (đúng chữ ô hiện)', () => {
  const r = mod.tileTexts({ ...base, hk: 'Sạch', room: room({ code: '201' }), status: 'Đang ở', vacant: false, out: false, line: 'Phạm Văn Trọng' });
  assert.equal(r.tip, '201 · Standard đôi\nĐang ở · Sạch\nPhạm Văn Trọng');
  assert.equal(r.aria, 'Phòng 201, Đang ở, Sạch, Phạm Văn Trọng');
});

test('Phòng Hỏng: loại khoá + lý do + «Quá hạn dự kiến» (không buồng phòng); cờ trùng không lặp ở aria', () => {
  const r = mod.tileTexts({
    ...base, room: room({ blockType: 0, blockReason: 'Hỏng điều hoà', blockOverdue: true }), status: 'Hỏng', vacant: false, out: true,
    flagTexts: ['Hỏng tạm thời', 'Quá hạn dự kiến'],
  });
  assert.equal(r.tip, '203 · Standard đôi\nHỏng\nHỏng tạm thời\nHỏng điều hoà\nQuá hạn dự kiến');
  assert.equal(r.aria, 'Phòng 203, Hỏng, Hỏng tạm thời, Hỏng điều hoà, Quá hạn dự kiến');
  assert.ok(!r.tip.includes('Bẩn'));
});

test('blockLines: không khoá ⇒ rỗng; ngừng phục vụ không quá hạn ⇒ chỉ loại + lý do', () => {
  assert.deepEqual(mod.blockLines(room(), t), []);
  assert.deepEqual(mod.blockLines(room({ blockType: 1, blockReason: 'Sơn lại' }), t), ['Ngừng phục vụ', 'Sơn lại']);
});

test('Dòng là GHI CHÚ không lặp ở tooltip (đã ở chú thích ghi chú); aria có «Có ghi chú»', () => {
  const r = mod.tileTexts({ ...base, hk: 'Sạch', room: room(), status: 'Trống sạch', vacant: true, out: false, line: 'Dọn kỹ', noteLine: true, notes: 'Ghi chú: Dọn kỹ' });
  assert.equal(r.tip, '203 · Standard đôi\nTrống sạch\nGhi chú: Dọn kỹ');
  assert.ok(r.aria.endsWith('Có ghi chú'));
});
