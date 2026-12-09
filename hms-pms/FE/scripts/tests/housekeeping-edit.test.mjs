// =============================================================================
// housekeeping-edit.test.mjs — THAO TÁC THẬT trên hộp sửa một phòng của màn Buồng phòng (M1): ghi chú buồng phòng không bị đè mất.
// Bộ chạy: `_hk-edit-harness.mjs` (mã thật của hộp + lõi, máy chủ giả theo BE — chỉ so TRẠNG THÁI, không so ghi chú).
// Chạy: node --test scripts/tests/housekeeping-edit.test.mjs
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { CLEAN, CLEANING, DIRTY, INSPECTED, openDialog, settle } from './_hk-edit-harness.mjs';

const SAVE = 'Lưu';
const SAVE_CLOSE = 'Lưu & đóng';
const old = { housekeepingNote: 'ghi chú cũ' };

// ── Nạp chi tiết lỗi / chưa xong ─────────────────────────────────────────────

test('chi tiết chưa về ⇒ hai nút lưu khoá', async () => {
  const h = await openDialog({ room: old, before: (s) => { s.holdGet = true; } });
  const saves = h.buttons().filter((b) => b.label.startsWith('Lưu'));
  assert.equal(saves.length, 2);
  assert.ok(saves.every((b) => b.disabled), 'nút lưu phải khoá khi chi tiết chưa về');
});

test('nạp chi tiết lỗi ⇒ bấm Lưu cũng không ghi gì (ghi chú cũ của dòng lưới không đè lên)', async () => {
  const h = await openDialog({ room: { housekeepingNote: 'ghi chú MỚI ở máy chủ' }, row: old, before: (s) => { s.failGet = true; } });
  h.pick(CLEAN);
  await h.press(SAVE_CLOSE);
  await settle();
  assert.deepEqual(h.server.stored, [DIRTY, 'ghi chú MỚI ở máy chủ']);
  assert.equal(h.ref.closed.length, 0, 'hộp ở lại');
});

test('phòng không còn lúc mở ⇒ đóng hộp, không ghi', async () => {
  const h = await openDialog({ before: (s) => { s.room.status = false; } });
  assert.equal(h.ref.closed.length, 1);
  assert.equal(h.server.writes.length, 0);
});

// ── Người khác đổi ghi chú trong lúc hộp mở ──────────────────────────────────

test('người khác đổi riêng ghi chú, mình chỉ đổi trạng thái ⇒ ghi chú của họ còn nguyên', async () => {
  const h = await openDialog({ room: old });
  h.server.other({ housekeepingNote: 'khách xin thêm gối' });
  h.pick(CLEAN);
  await h.press(SAVE_CLOSE);
  assert.deepEqual(h.server.stored, [CLEAN, 'khách xin thêm gối']);
  assert.equal(h.ref.closed.length, 1);
});

test('người khác đổi ghi chú, mình cũng đã sửa ⇒ chưa ghi, thấy ghi chú của họ; bấm Lưu lần nữa mới ghi', async () => {
  const h = await openDialog({ room: old });
  h.type('chữ của tôi');
  h.server.other({ housekeepingNote: 'khách xin thêm gối' });
  await h.press(SAVE_CLOSE);
  assert.equal(h.server.writes.length, 0, 'lần đầu không gửi lệnh ghi');
  assert.deepEqual(h.server.stored, [DIRTY, 'khách xin thêm gối']);
  assert.equal(h.ref.closed.length, 0);
  assert.equal(h.note, 'chữ của tôi', 'chữ đang gõ còn nguyên');
  assert.match(h.notice(), /housekeeping\.noteConflict[\s\S]*khách xin thêm gối/);
  await h.press(SAVE_CLOSE);
  assert.deepEqual(h.server.stored, [DIRTY, 'chữ của tôi']);
  assert.equal(h.ref.closed.length, 1);
});

test('người khác XOÁ ghi chú, mình đã sửa ⇒ nói rõ là đã bị xoá, chưa ghi', async () => {
  const h = await openDialog({ room: old });
  h.type('chữ của tôi');
  h.server.other({ housekeepingNote: null });
  await h.press(SAVE_CLOSE);
  assert.equal(h.server.writes.length, 0);
  assert.match(h.notice(), /housekeeping\.theirNoteEmpty/);
});

test('người khác đổi ghi chú LẦN NỮA sau khi đã báo ⇒ lại chưa ghi, thấy bản mới nhất', async () => {
  const h = await openDialog({ room: old });
  h.type('chữ của tôi');
  h.server.other({ housekeepingNote: 'bản hai' });
  await h.press(SAVE_CLOSE);
  h.server.other({ housekeepingNote: 'bản ba' });
  await h.press(SAVE_CLOSE);
  assert.equal(h.server.writes.length, 0);
  assert.match(h.notice(), /bản ba/);
  assert.doesNotMatch(h.notice(), /bản hai/);
});

test('đọc lại trước khi ghi bị lỗi ⇒ không ghi, giữ hộp và chữ đã gõ', async () => {
  const h = await openDialog({ room: old });
  h.type('chữ của tôi');
  h.server.failGet = true;
  await h.press(SAVE_CLOSE);
  assert.equal(h.server.writes.length, 0);
  assert.equal(h.ref.closed.length, 0);
  assert.equal(h.note, 'chữ của tôi');
});

test('đọc lại trước khi ghi thấy phòng không còn ⇒ không ghi, nói lý do, giữ hộp', async () => {
  const h = await openDialog({ room: old });
  h.type('chữ của tôi');
  h.server.other({ status: false });
  await h.press(SAVE_CLOSE);
  assert.equal(h.server.writes.length, 0);
  assert.equal(h.ref.closed.length, 0);
  assert.match(h.notice(), /Dữ liệu không tồn tại/);
});

test('không ai đổi gì ⇒ một lần bấm là ghi, đóng hộp', async () => {
  const h = await openDialog({ room: old });
  h.type('  chữ của tôi  ');
  h.pick(CLEANING);
  await h.press(SAVE_CLOSE);
  assert.deepEqual(h.server.stored, [CLEANING, 'chữ của tôi']);
  assert.equal(h.ref.closed.length, 1);
});

test('người khác đổi trạng thái ⇒ máy chủ trả ERR-STATE như cũ (mốc là trạng thái mình đã thấy)', async () => {
  const h = await openDialog({ room: old });
  h.server.other({ housekeepingStatus: INSPECTED });
  h.pick(CLEAN);
  await h.press(SAVE_CLOSE);
  assert.deepEqual(h.server.stored, [INSPECTED, 'ghi chú cũ']);
  assert.match(h.notice(), /ERR-STATE/);
  assert.equal(h.ref.closed.length, 0);
});

// ── Nút «Lưu» giữ hộp mở ─────────────────────────────────────────────────────

test('hộp CHỈ SỬA ⇒ chân hộp là «Lưu» + «Lưu & đóng» (không «Lưu và thêm mới»)', async () => {
  const h = await openDialog({ room: old });
  assert.deepEqual(h.buttons().map((b) => b.label), ['Đóng', SAVE, SAVE_CLOSE]);
});

/** Nút giữ hộp dù đang mang nhãn nào. */
const keepOpen = (h) => h.press(h.buttons()[1].label);

test('bấm nút giữ hộp ⇒ form giữ đúng thứ vừa lưu; bấm «Lưu & đóng» sau đó KHÔNG ghi đè lại giá trị lúc mở', async () => {
  const h = await openDialog({ room: old });
  h.type('ghi chú mới');
  h.pick(CLEAN);
  await keepOpen(h);
  assert.deepEqual([h.status, h.note], [CLEAN, 'ghi chú mới']);
  await h.press(SAVE_CLOSE);
  assert.deepEqual(h.server.stored, [CLEAN, 'ghi chú mới']);
});

test('lần lưu thứ hai dùng mốc của lần ghi trước (đổi tiếp được, không ERR-STATE)', async () => {
  const h = await openDialog({ room: old });
  h.pick(CLEANING);
  await keepOpen(h);
  h.pick(CLEAN);
  await h.press(SAVE_CLOSE);
  assert.equal(h.server.writes.at(-1).expectedHousekeepingStatus, CLEANING);
  assert.equal(h.server.stored[0], CLEAN);
});

test('sau «Lưu», người khác đổi ghi chú ⇒ lần lưu sau (chỉ đổi trạng thái) không đè', async () => {
  const h = await openDialog({ room: old });
  h.type('ghi chú của tôi');
  await keepOpen(h);
  h.server.other({ housekeepingNote: 'người khác ghi sau' });
  h.pick(CLEAN);
  await h.press(SAVE_CLOSE);
  assert.deepEqual(h.server.stored, [CLEAN, 'người khác ghi sau']);
});

test('«Lưu» khi mình không sửa ghi chú mà người khác đã đổi ⇒ ô hiện đúng bản đang lưu, lần sau không báo nhầm', async () => {
  const h = await openDialog({ room: old });
  h.server.other({ housekeepingNote: 'bản của họ' });
  h.pick(CLEANING);
  await keepOpen(h);
  assert.equal(h.note, 'bản của họ');
  h.type('bản của họ, thêm ý tôi');
  await h.press(SAVE_CLOSE);
  assert.deepEqual(h.server.stored, [CLEANING, 'bản của họ, thêm ý tôi']);
});

test('ghi xong sau khi đã báo xung đột bằng «Lưu» ⇒ hộp báo biến mất', async () => {
  const h = await openDialog({ room: old });
  h.type('chữ của tôi');
  h.server.other({ housekeepingNote: 'bản của họ' });
  await keepOpen(h);
  await keepOpen(h);
  assert.deepEqual(h.server.stored, [DIRTY, 'chữ của tôi']);
  assert.equal(h.notice(), '');
});

// ── Làm mới / đồng bộ trong lúc đang gõ ──────────────────────────────────────

test('«Tải lại» sau ERR-STATE ⇒ giữ ghi chú đã gõ (UI-05-03-5), đặt lại trạng thái và mốc', async () => {
  const h = await openDialog({ room: old });
  h.type('chữ của tôi');
  h.pick(CLEAN);
  h.server.other({ housekeepingStatus: INSPECTED });
  await h.press(SAVE_CLOSE);
  await h.reload();
  assert.deepEqual([h.status, h.note], [INSPECTED, 'chữ của tôi']);
  assert.equal(h.notice(), '');
  await h.press(SAVE_CLOSE);
  assert.deepEqual(h.server.stored, [INSPECTED, 'chữ của tôi']);
});

test('«Tải lại» thấy người khác đã đổi cả ghi chú ⇒ giữ chữ mình VÀ cho thấy ghi chú của họ', async () => {
  const h = await openDialog({ room: old });
  h.pick(CLEAN);
  h.server.other({ housekeepingStatus: INSPECTED });
  await h.press(SAVE_CLOSE);
  assert.match(h.notice(), /ERR-STATE/);
  h.type('chữ của tôi');
  h.server.other({ housekeepingNote: 'bản của họ' });
  await h.reload();
  assert.equal(h.note, 'chữ của tôi');
  assert.match(h.notice(), /bản của họ/);
});

test('«Tải lại» khi mình chưa sửa ghi chú ⇒ lấy ghi chú đang lưu', async () => {
  const h = await openDialog({ room: old });
  h.pick(CLEAN);
  h.server.other({ housekeepingStatus: INSPECTED, housekeepingNote: 'bản của họ' });
  await h.press(SAVE_CLOSE);
  await h.reload();
  assert.equal(h.note, 'bản của họ');
  assert.equal(h.notice(), '');
});

test('đồng bộ quyền / danh mục cùng khách sạn trong lúc đang gõ ⇒ giữ hộp và chữ', async () => {
  const h = await openDialog({ room: old });
  h.type('đang gõ dở');
  h.context('account');
  h.context('category');
  assert.equal(h.note, 'đang gõ dở');
  assert.equal(h.ref.closed.length, 0);
});

test('đổi khách sạn lúc đang đọc lại để ghi ⇒ đóng hộp, không gửi lệnh ghi', async () => {
  const h = await openDialog({ room: old });
  h.type('chữ của tôi');
  h.server.holdGet = true;
  const saving = h.press(SAVE_CLOSE);
  h.context('account', 2);
  if (h.server.held.length) h.server.releaseGet();
  await saving;
  assert.equal(h.ref.closed.length, 1);
  assert.equal(h.server.writes.length, 0);
});

// ── Việc đang bay: tải lại, đóng hộp, gõ thêm (bản rà độc lập 2026-12-09) ────

const saveButtons = (h) => h.buttons().filter((b) => b.label.startsWith('Lưu'));

/** Mở hộp rồi đi tới ERR-STATE: mình chọn «Sạch», người khác vừa đặt «Đã kiểm». */
async function staleStatus() {
  const h = await openDialog({ room: old });
  h.pick(CLEAN);
  h.server.other({ housekeepingStatus: INSPECTED });
  await h.press(SAVE_CLOSE);
  h.server.writes.length = 0;
  return h;
}

test('đang «Tải lại» ⇒ hai nút lưu khoá, đọc xong mở lại', async () => {
  const h = await staleStatus();
  h.server.holdGet = true;
  const reloading = h.reload();
  assert.ok(saveButtons(h).every((b) => b.disabled), 'nút lưu phải khoá khi đang tải lại');
  h.server.releaseGet();
  await reloading;
  assert.ok(saveButtons(h).every((b) => !b.disabled));
});

test('bấm lưu rồi mới «Tải lại», phản hồi tải lại về trước ⇒ lựa chọn cũ không đi kèm mốc mới, người khác không bị đè', async () => {
  const h = await staleStatus();
  h.server.holdGet = true;
  const saving = h.press(SAVE_CLOSE);
  const reloading = h.reload();
  h.server.releaseGet(1);
  await reloading;
  h.server.releaseGet();
  await saving;
  assert.deepEqual(h.server.stored, [INSPECTED, 'ghi chú cũ']);
  assert.equal(h.server.writes[0].expectedHousekeepingStatus, DIRTY, 'mốc chụp cùng lúc với giá trị');
});

test('hộp được đóng lúc đang đọc để ghi (component chưa bị huỷ) ⇒ không gửi lệnh', async () => {
  const h = await openDialog({ room: old });
  h.pick(CLEAN);
  h.server.holdGet = true;
  const saving = h.press(SAVE_CLOSE);
  h.dialog.close();
  h.server.releaseGet();
  await saving;
  assert.equal(h.server.writes.length, 0);
});

test('✕ lúc đang lưu ⇒ giữ hộp, kết quả không bị bỏ', async () => {
  const h = await openDialog({ room: old });
  h.pick(CLEAN);
  h.server.holdGet = true;
  const saving = h.press(SAVE_CLOSE);
  await h.pressX();
  assert.equal(h.ref.closed.length, 0, 'đang lưu thì ✕ không đóng');
  h.server.releaseGet();
  await saving;
  assert.equal(h.server.stored[0], CLEAN);
  assert.equal(h.ref.closed.length, 1);
});

test('✕ khi không lưu gì (kể cả sau một lượt lưu hỏng) ⇒ đóng', async () => {
  const idle = await openDialog({ room: old });
  await idle.pressX();
  assert.equal(idle.ref.closed.length, 1);
  const failed = await openDialog({ room: old });
  failed.type('chữ của tôi');
  failed.server.failGet = true;
  await failed.press(SAVE_CLOSE);
  await failed.pressX();
  assert.equal(failed.ref.closed.length, 1);
});

test('«Lưu» trả «Không có thay đổi» (người khác đã đặt đúng giá trị mình chọn) ⇒ lần sau mong đợi giá trị máy chủ, không ERR-STATE oan', async () => {
  const h = await openDialog({ room: old });
  h.server.other({ housekeepingStatus: CLEAN });
  h.pick(CLEAN);
  await h.press(SAVE);
  h.pick(INSPECTED);
  await h.press(SAVE_CLOSE);
  assert.deepEqual(h.server.stored, [INSPECTED, 'ghi chú cũ']);
  assert.equal(h.ref.closed.length, 1);
});

test('gõ ghi chú TRONG lúc đọc lại mà người khác vừa đổi ghi chú ⇒ chưa ghi, cho xem; bấm lần nữa mới ghi', async () => {
  const h = await openDialog({ room: old });
  h.server.other({ housekeepingNote: 'bản của họ' });
  h.pick(CLEANING);
  h.server.holdGet = true;
  const saving = h.press(SAVE);
  h.type('ghi chú cũ + thêm');
  h.server.releaseGet();
  await saving;
  assert.equal(h.server.writes.length, 0);
  assert.match(h.notice(), /bản của họ/);
  assert.equal(h.note, 'ghi chú cũ + thêm');
  h.server.holdGet = false;
  await h.press(SAVE);
  assert.deepEqual(h.server.stored, [CLEANING, 'ghi chú cũ + thêm']);
});

test('gõ ghi chú trong lúc đọc lại mà không ai đổi gì ⇒ không báo nhầm, chữ gõ thêm còn nguyên cho lần lưu sau', async () => {
  const h = await openDialog({ room: old });
  h.pick(CLEANING);
  h.server.holdGet = true;
  const saving = h.press(SAVE);
  h.type('gõ thêm');
  h.server.releaseGet();
  await saving;
  assert.deepEqual(h.server.stored, [CLEANING, 'ghi chú cũ']);
  assert.equal(h.notice(), '');
  assert.equal(h.note, 'gõ thêm');
  h.server.holdGet = false;
  await h.press(SAVE_CLOSE);
  assert.deepEqual(h.server.stored, [CLEANING, 'gõ thêm']);
});
