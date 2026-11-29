// =============================================================================
// room-note-options.test.mjs — canh ô chọn GHI CHÚ NÂNG CAO THEO KHÁCH SẠN ở màn Phòng (A-97; hộp Gắn một ghi chú + hộp Gán hàng loạt):
//   (1) HÀNH VI của hàm thuần (blocks/room-blocks.util.ts): bộ nạp theo SỐ LƯỢT (phản hồi muộn của khách sạn cũ không đè), lỗi thì lượt sau nạp lại, ngữ cảnh `account` bỏ lựa chọn, «Tải lại tất cả» giữ lựa chọn, đổi danh mục ngầm không làm gì;
//   (2) NỐI DÂY (đọc mã nguồn bằng chuỗi — component cần Angular): hai hộp nạp bằng API có phạm vi qua bộ nạp, ghi đè `onContextChanged`, gán Observable MỚI mỗi lượt; không nơi nào đọc categoryData của entity AdvancedNote.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE; hành vi trên trình duyệt CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `ROOM_NOTE_FE_DIR` trỏ tới bản sao thư mục module `room` đã bị phá.
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/room-note-options.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.ROOM_NOTE_FE_DIR || join(APP, 'features', 'main', 'room');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));
/** Thân hàm từ `signature` tới dòng đóng `}` thụt lề hai dấu cách đầu tiên. */
const bodyOf = (text, signature) => new RegExp(`${signature}[\\s\\S]*?\\n  \\}`).exec(text)?.[0] ?? '';

let util;
let cleanup;

before(async () => {
  const loaded = await loadTs(join(DIR, 'blocks', 'room-blocks.util.ts'));
  util = loaded.mod;
  cleanup = loaded.cleanup;
});

after(() => cleanup?.());

/** Giàn của bộ nạp: mỗi lời gọi mạng nằm trong `calls`, ca tự trả lời; `shown` là danh sách đang hiện. */
function harness() {
  const h = { calls: [], shown: [], failed: false };
  h.loader = util.createRoomNoteLoader(
    (done) => h.calls.push(done),
    (options, failed) => { h.shown = options; h.failed = failed; },
  );
  return h;
}

test('bộ nạp ghi chú: nạp MỘT lần; làm mới ⇒ nạp lại, phản hồi MUỘN của lượt trước (khách sạn cũ) bị bỏ dù về sau cùng', () => {
  const h = harness();
  h.loader.load();
  h.loader.load();
  assert.equal(h.calls.length, 1);
  h.loader.reset();
  assert.deepEqual(h.shown, [], 'bỏ ngay danh sách đang hiện');
  h.loader.load();
  assert.equal(h.calls.length, 2);
  h.calls[1]([{ id: 2 }]);
  h.calls[0]([{ id: 1 }]);
  assert.deepEqual(h.shown, [{ id: 2 }]);
});

test('bộ nạp ghi chú: bỏ giữa chừng thì phản hồi đang bay không hiện; lỗi ⇒ cờ lỗi và lượt sau nạp lại; lỗi MUỘN không mở lại khoá của lượt mới', () => {
  const h = harness();
  h.loader.load();
  h.loader.reset();
  h.calls[0]([{ id: 9 }]);
  assert.deepEqual(h.shown, []);
  h.loader.load();
  h.calls[1](null);
  assert.equal(h.failed, true);
  assert.deepEqual(h.shown, []);
  h.loader.load();
  assert.equal(h.calls.length, 3, 'lỗi ⇒ được nạp lại');
  h.loader.reset();
  h.loader.load();
  h.calls[2](null);   // lỗi muộn của lượt đã bỏ
  h.loader.load();
  assert.equal(h.calls.length, 4, 'lỗi muộn không làm lượt đang bay bị coi là chưa nạp');
});

test('ngữ cảnh đổi: account ⇒ BỎ ghi chú đang chọn + bỏ danh sách + báo nạp lại; «Tải lại tất cả» ⇒ giữ lựa chọn, vẫn nạp lại; đổi danh mục ngầm ⇒ không làm gì', () => {
  const run = (change) => {
    const seen = { cleared: 0, reset: 0 };
    const reload = util.applyRoomNoteContext(change, () => { seen.cleared++; }, { reset: () => { seen.reset++; } });
    return { reload, ...seen };
  };
  assert.deepEqual(run({ kind: 'account' }), { reload: true, cleared: 1, reset: 1 });
  assert.deepEqual(run({ kind: 'catalog', manual: true }), { reload: true, cleared: 0, reset: 1 });
  assert.deepEqual(run({ kind: 'catalog' }), { reload: false, cleared: 0, reset: 0 });
  assert.deepEqual(run({ kind: 'catalog', manual: false }), { reload: false, cleared: 0, reset: 0 });
});

const HOOK = /if \(applyRoomNoteContext\(change, \(\) => this\.form\.get\('advancedNoteId'\)\?\.setValue\(null\), this\.noteLoader\)\) this\.noteLoader\.load\(\);/;

test('NỐI DÂY hộp Gắn một ghi chú: nạp qua bộ nạp bằng SearchNotes của phòng, phong bì lỗi ⇒ null, gán Observable mới, ghi đè onContextChanged', () => {
  const pick = read('blocks', 'room-note-pick.component.ts');
  assert.match(pick, /createRoomNoteLoader<RoomAdvancedNoteOptionDTO>\(\s*\(done\) => this\.service\.searchNotes\(this\.data\.roomId, ''\)\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(/);
  assert.match(pick, /next: \(res\) => done\(this\.responseAdapter\.mutation\(res\)\.ok \?[^\n]*: null\),\s*error: \(\) => done\(null\),/);
  assert.match(pick, /\(options\) => \{ this\.noteOptions\$ = of\(options\); this\.cdr\.markForCheck\(\); \}/);
  assert.match(bodyOf(pick, '\\n  ngOnInit\\(\\) \\{'), /this\.noteLoader\.load\(\);/);
  assert.match(bodyOf(pick, 'protected override onContextChanged\\(change: ContextChange\\)'), HOOK);
  assert.match(read('blocks', 'room-note-pick.component.html'), /\[filteredOptions\]="noteOptions\$"/);
});

test('NỐI DÂY hộp Gán ghi chú hàng loạt: nạp qua bộ nạp bằng SearchAdvancedNotes; onContextChanged bỏ qua chế độ Đổi loại phòng rồi mới xử lý ghi chú', () => {
  const bulk = read('bulk', 'room-bulk.component.ts');
  assert.match(bulk, /createRoomNoteLoader<RoomNoteOptionDTO>\(\s*\(done\) => this\.service\.searchAdvancedNotes\(''\)\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(/);
  assert.match(bulk, /next: \(res\) => done\(this\.responseAdapter\.mutation\(res\)\.ok \?[^\n]*: null\),\s*error: \(\) => done\(null\),/);
  assert.match(bulk, /\(options\) => \{ this\.noteOptions\$ = of\(options\); this\.cdr\.markForCheck\(\); \}/);
  assert.match(bodyOf(bulk, '\\n  ngOnInit\\(\\) \\{'), /\} else \{\s*this\.noteLoader\.load\(\);\s*\}/);
  const hook = bodyOf(bulk, 'protected override onContextChanged\\(change: ContextChange\\)');
  assert.match(hook, /if \(this\.isChangeType\) return;\s*if \(applyRoomNoteContext/);
  assert.match(hook, HOOK);
});

test('NỐI VỚI LÕI + không đọc danh mục dùng chung: lõi vẫn gọi onContextChanged của hộp; không tệp nào của màn Phòng đọc categoryData của entity AdvancedNote (chỉ enum advancedNoteTypes)', () => {
  const kit = resolve(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit);
  assert.match(readFileSync(join(kit, 'platform', 'ui', 'base', 'base-dialog-module.component.ts'), 'utf8'), /this\.onContextChanged\(change\);/, 'lõi đổi tên móc ngữ cảnh của hộp ⇒ hộp không còn nạp lại');
  const walk = (dir) => readdirSync(dir).flatMap((f) => (statSync(join(dir, f)).isDirectory() ? walk(join(dir, f)) : [join(dir, f)]));
  const files = walk(DIR).filter((f) => /\.(ts|html)$/.test(f));
  assert.ok(files.length >= 15, `quét được quá ít tệp (${files.length})`);
  for (const f of files) assert.doesNotMatch(code(readFileSync(f, 'utf8')), /categoryData\??(\.|\??\.?\[['"])advancedNotes\b/, f);
});
