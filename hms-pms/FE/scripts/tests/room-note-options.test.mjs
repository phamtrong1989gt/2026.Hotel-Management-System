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
import { mkdtempSync, readFileSync, readdirSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';
import { pickWiringProblems } from './_room-pick-wiring.mjs';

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
  h.loader = util.createTurnLoader(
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
    const reload = util.applyPickContext(change, () => { seen.cleared++; }, { reset: () => { seen.reset++; } });
    return { reload, ...seen };
  };
  assert.deepEqual(run({ kind: 'account' }), { reload: true, cleared: 1, reset: 1 });
  assert.deepEqual(run({ kind: 'catalog', manual: true }), { reload: true, cleared: 0, reset: 1 });
  assert.deepEqual(run({ kind: 'catalog' }), { reload: false, cleared: 0, reset: 0 });
  assert.deepEqual(run({ kind: 'catalog', manual: false }), { reload: false, cleared: 0, reset: 0 });
});

const HOOK = /if \(applyPickContext\(change, \(\) => this\.form\.get\('advancedNoteId'\)\?\.setValue\(null\), this\.noteLoader\)\) this\.noteLoader\.load\(\);/;

/** Hàm làm gì: các lỗi HÀNH VI của `pickContextEffect` trên một bản util đã nạp. Trả về: danh sách lỗi (rỗng = đúng). */
function pickEffectProblems(u) {
  const problems = [];
  const expect = (change, same, want) => { const got = u.pickContextEffect(change, same); if (got !== want) problems.push(`${JSON.stringify(change)} sameHotel=${same}: ${got} ≠ ${want}`); };
  expect({ kind: 'account' }, false, 'lock');
  expect({ kind: 'account' }, true, 'none');
  expect({ kind: 'catalog', manual: true }, true, 'reload');
  expect({ kind: 'catalog', manual: true }, false, 'reload');
  expect({ kind: 'catalog' }, true, 'none');
  expect({ kind: 'catalog', manual: false }, true, 'none');
  return problems;
}

test('pickContextEffect (hai hộp chọn gắn MỘT phòng): đổi khách sạn ⇒ lock; làm mới tài khoản CÙNG khách sạn ⇒ none (giữ lựa chọn); «Tải lại tất cả» ⇒ reload; đổi danh mục ngầm ⇒ none', () => {
  assert.deepEqual(pickEffectProblems(util), []);
});

test('ĐỘT BIẾN pickContextEffect (bản sao đã phá, nạp thật): bỏ nhánh sameHotel / không khoá khi đổi khách sạn / bỏ lựa chọn khi làm mới cùng khách sạn ⇒ ca hành vi phải đỏ', async () => {
  const src = readFileSync(join(DIR, 'blocks', 'room-blocks.util.ts'), 'utf8');
  const good = "if (change.kind === 'account') return sameHotel ? 'none' : 'lock';";
  assert.ok(src.includes(good), 'mã gốc đổi — cập nhật ca đột biến');
  const mutants = [
    "if (change.kind === 'account') return 'lock';",
    "if (change.kind === 'account') return sameHotel ? 'none' : 'reload';",
    "if (change.kind === 'account') return sameHotel ? 'reload' : 'lock';",
  ];
  const dir = mkdtempSync(join(tmpdir(), 'room-pick-mutant-'));
  try {
    for (const [i, m] of mutants.entries()) {
      const file = join(dir, `util-${i}.ts`);
      writeFileSync(file, src.replace(good, m).replace(/from '\.\/room-blocks\.model'/, `from '${join(DIR, 'blocks', 'room-blocks.model').replace(/\\\\/g, '/')}'`), 'utf8');
      const loaded = await loadTs(file);
      try { assert.notDeepEqual(pickEffectProblems(loaded.mod), [], `đột biến #${i} phải đỏ: ${m}`); } finally { loaded.cleanup(); }
    }
  } finally { rmSync(dir, { recursive: true, force: true }); }
});

test('ĐỘT BIẾN nối dây hộp chọn (trên chuỗi mã): bỏ khoá footer / bỏ chặn Lưu / tự bỏ lựa chọn khi làm mới / bỏ sameHotel ⇒ pickWiringProblems phải báo', () => {
  const ts = read('blocks', 'room-note-pick.component.ts');
  const html = read('blocks', 'room-note-pick.component.html');
  const opts = { loader: 'noteLoader', ctrl: 'advancedNoteId' };
  assert.deepEqual(pickWiringProblems(ts, html, opts), []);
  const mutants = [
    [ts, html.replace(' [readonly]="hotelChanged"', '')],
    [ts, html.replace(' [disabled]="hotelChanged"', '')],
    [ts.replace('if (this.hotelChanged || !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) return', 'if (false) return'), html],
    [ts.replace("if (effect === 'lock') this.lockForHotelChange();", "if (effect === 'lock') { this.form.get('advancedNoteId')?.setValue(null); }"), html],
    [ts.replace('const effect = pickContextEffect(change, sameHotel(this.openedDepartment, this.roleContext.currentDepartment));', "const effect = pickContextEffect(change, false);"), html],
    [ts.replace("else if (effect === 'reload'", "else if (effect === 'none' || effect === 'reload'").replace("{ this.noteLoader.reset(); this.noteLoader.load(); }", "{ this.form.get('advancedNoteId')?.setValue(null); this.noteLoader.reset(); this.noteLoader.load(); }"), html],
  ];
  for (const [i, [t, h]] of mutants.entries()) {
    assert.notEqual(t + h, ts + html, `đột biến #${i} không áp được — cập nhật ca`);
    assert.notDeepEqual(pickWiringProblems(t, h, opts), [], `đột biến #${i} phải bị bắt`);
  }
});

test('NỐI DÂY hộp Gắn một ghi chú: nạp qua bộ nạp bằng SearchNotes của phòng, phong bì lỗi ⇒ null, gán Observable mới, ghi đè onContextChanged', () => {
  const pick = read('blocks', 'room-note-pick.component.ts');
  assert.match(pick, /createTurnLoader<RoomAdvancedNoteOptionDTO>\(\s*\(done\) => this\.service\.searchNotes\(this\.data\.roomId, ''\)\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(/);
  assert.match(pick, /next: \(res\) => done\(this\.responseAdapter\.mutation\(res\)\.ok \?[^\n]*: null\),\s*error: \(\) => done\(null\),/);
  assert.match(pick, /\(options\) => \{ this\.noteOptions\$ = of\(options\); this\.cdr\.markForCheck\(\); \}/);
  assert.match(bodyOf(pick, '\\n  ngOnInit\\(\\) \\{'), /this\.noteLoader\.load\(\);/);
  assert.deepEqual(pickWiringProblems(pick, read('blocks', 'room-note-pick.component.html'), { loader: 'noteLoader', ctrl: 'advancedNoteId' }), [], 'đổi khách sạn ⇒ khoá hộp; cùng khách sạn ⇒ giữ lựa chọn');
  assert.match(read('blocks', 'room-note-pick.component.html'), /\[filteredOptions\]="noteOptions\$"/);
});

test('NỐI DÂY hộp Gán ghi chú hàng loạt: nạp qua bộ nạp bằng SearchAdvancedNotes; onContextChanged bỏ qua chế độ Đổi loại phòng rồi mới xử lý ghi chú', () => {
  const bulk = read('bulk', 'room-bulk.component.ts');
  assert.match(bulk, /createTurnLoader<RoomNoteOptionDTO>\(\s*\(done\) => this\.service\.searchAdvancedNotes\(''\)\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(/);
  assert.match(bulk, /next: \(res\) => done\(this\.responseAdapter\.mutation\(res\)\.ok \?[^\n]*: null\),\s*error: \(\) => done\(null\),/);
  assert.match(bulk, /\(options\) => \{ this\.noteOptions\$ = of\(options\); this\.cdr\.markForCheck\(\); \}/);
  assert.match(bodyOf(bulk, '\\n  ngOnInit\\(\\) \\{'), /\} else \{\s*this\.noteLoader\.load\(\);\s*\}/);
  const hook = bodyOf(bulk, 'protected override onContextChanged\\(change: ContextChange\\)');
  assert.match(hook, /if \(this\.isChangeType\) \{[\s\S]*?return;\s*\}\s*if \(applyPickContext/);   // chế độ Đổi loại: nạp lại loại phòng rồi return; chỉ chế độ Gán ghi chú mới tới bộ nạp ghi chú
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

// ── A-145: khối con kiểm lại SAU MỖI await, không tải lại khi khối đã khoá (helper chung room-blocks.util.ts) ──

/** Giàn của lượt Gỡ: ghi mọi việc có tác dụng phụ; `afterConfirm` / `afterSend` đổi trạng thái khối giữa chừng (mô phỏng đổi khách sạn khi hộp xác nhận mở / khi đang gửi). */
async function runRemove(mod, { answer = true, afterConfirm, afterSend, fail = false } = {}) {
  const log = [];
  let state = { canView: true, disabled: false, roomId: 7 };
  const outcome = await mod.removeFromBlock({
    confirm: async () => { log.push('confirm'); if (afterConfirm) state = { ...state, ...afterConfirm }; return answer; },
    state: () => state,
    send: async () => { log.push('send'); if (afterSend) state = { ...state, ...afterSend }; if (fail) throw new Error('mạng'); return 'res'; },
    report: (r) => log.push('report:' + r),
    locked: () => log.push('locked'),
    setBusy: (b) => log.push('busy:' + b),
    reload: () => log.push('reload'),
  });
  return { outcome, log };
}

test('blockActive: chỉ gọi mạng khi có quyền xem, KHÔNG khoá và có Id phòng', () => {
  assert.equal(util.blockActive({ canView: true, disabled: false, roomId: 1 }), true);
  assert.equal(util.blockActive({ canView: false, disabled: false, roomId: 1 }), false);
  assert.equal(util.blockActive({ canView: true, disabled: true, roomId: 1 }), false);
  assert.equal(util.blockActive({ canView: true, disabled: false, roomId: null }), false);
});

test('removeFromBlock: xác nhận ⇒ gửi, báo, tải lại; Từ chối ⇒ không gửi; khối KHOÁ trong lúc hộp xác nhận mở ⇒ báo khoá, KHÔNG gửi, KHÔNG tải lại; khoá trong lúc gửi ⇒ không tải lại', async () => {
  const ok = await runRemove(util);
  assert.equal(ok.outcome, 'sent');
  assert.deepEqual(ok.log, ['confirm', 'busy:true', 'send', 'report:res', 'busy:false', 'reload']);

  const no = await runRemove(util, { answer: false });
  assert.equal(no.outcome, 'cancelled');
  assert.deepEqual(no.log, ['confirm']);

  const lockedWhileAsking = await runRemove(util, { afterConfirm: { disabled: true } });
  assert.equal(lockedWhileAsking.outcome, 'locked');
  assert.deepEqual(lockedWhileAsking.log, ['confirm', 'locked']);

  const lockedWhileSending = await runRemove(util, { afterSend: { disabled: true } });
  assert.equal(lockedWhileSending.outcome, 'sent');
  assert.deepEqual(lockedWhileSending.log, ['confirm', 'busy:true', 'send', 'report:res', 'busy:false'], 'khối đã khoá ⇒ không tải lại lưới');

  const failed = await runRemove(util, { fail: true });
  assert.equal(failed.outcome, 'failed');
  assert.deepEqual(failed.log, ['confirm', 'busy:true', 'send', 'busy:false', 'reload'], 'lỗi mạng ⇒ vẫn nhả cờ bận và tải lại khi khối còn mở');
});

test('đột biến removeFromBlock (bản sao ngoài cây git): bỏ kiểm lại sau xác nhận / bỏ kiểm trước khi tải lại ⇒ ca trên đỏ (test không mù)', async () => {
  const src = readFileSync(join(DIR, 'blocks', 'room-blocks.util.ts'), 'utf8');
  const cases = [
    ["if (!blockActive(deps.state())) { deps.locked(); return 'locked'; }", '', async (mod) => (await runRemove(mod, { afterConfirm: { disabled: true } })).log.includes('send')],
    ['if (blockActive(deps.state())) deps.reload();', 'deps.reload();', async (mod) => (await runRemove(mod, { afterSend: { disabled: true } })).log.includes('reload')],
  ];
  for (const [find, replace, broken] of cases) {
    assert.ok(src.includes(find), 'chuỗi đột biến phải có trong mã: ' + find);
    const dir = mkdtempSync(join(tmpdir(), 'room-blocks-mut-'));
    try {
      writeFileSync(join(dir, 'room-blocks.model.ts'), readFileSync(join(DIR, 'blocks', 'room-blocks.model.ts'), 'utf8'));
      writeFileSync(join(dir, 'room-blocks.util.ts'), src.replace(find, replace));
      const mutated = await loadTs(join(dir, 'room-blocks.util.ts'));
      try {
        assert.equal(await broken(mutated.mod), true, 'bản đột biến phải lộ hành vi sai: ' + find);
      } finally {
        mutated.cleanup?.();
      }
    } finally {
      rmSync(dir, { recursive: true, force: true });
    }
  }
});
