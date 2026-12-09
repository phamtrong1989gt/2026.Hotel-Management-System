// =============================================================================
// housekeeping-batch.test.mjs — THAO TÁC THẬT của hộp đặt buồng phòng hàng loạt ở màn Buồng phòng (component + mẫu .html thật, máy chủ giả phát lại theo `requestId` như BE — `_hk-batch-harness.mjs`):
//   (1) mã yêu cầu gắn theo NỘI DUNG gửi: bấm lại đúng nội dung giữ mã (lessons #22), nội dung khác thì mã khác — Xác nhận · «Thử lại» · «Tiếp tục» (R-05-03-20);
//   (2) mất phản hồi: nói «chưa nhận được kết quả», không nói chưa phòng nào đổi; «Thử lại» / «Tiếp tục» đọc lại bảng (GetBatch);
//   (3) bảng phát lại mà phòng đã đổi tiếp: chỉ BÁO, không tự gửi lại;
//   (4) lần «Thử lại» / «Tiếp tục» trước đã chạy mà còn dòng lỗi: nói rõ, không báo xanh; (5) máy chủ TỪ CHỐI (4xx) thì nói lý do, mất mạng / 5xx mới là chưa rõ kết quả; (6) câu của hộp hiện NGAY, hiện lại sau lượt đọc lại (trừ khi đã có lệnh lô mới), nút còn khoá trong lúc đọc; (7) đóng hộp lúc đang gửi mà lệnh hỏng vẫn phải nghe được.
//   Đột biến thử trên BẢN SAO: đặt `HOUSEKEEPING_FE_DIR` (thư mục module). Chạy: `npm run check:unit` hoặc `node --test scripts/tests/housekeeping-batch.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { CLEAN, CLEANING, DIR, DIRTY, INSPECTED, openBatch, settle } from './_hk-batch-harness.mjs';

const B = (key) => `housekeeping.batch.${key}`;
const CONFIRM = B('confirm');
const RETRY = B('retry');
const RESUME = B('resume');
const codes = (list) => list.map((x) => x.requestId);
const titles = (w, kind) => w.snacks.filter((s) => !kind || s.kind === kind).map((s) => s.title.split(' ')[0]);

/** Chọn đích + bấm Xác nhận trong lúc mạng hỏng theo `mode` ('after' = máy chủ đã làm; 'before' = lệnh không tới). */
async function confirmLost(w, target, mode = 'after') {
  w.choose(target);
  w.server.lose = mode;
  await w.press(CONFIRM);
  w.server.lose = null;
}

test('HKB-1 mất phản hồi rồi ĐỔI trạng thái đích và Xác nhận: mã mới, không báo «đã xử lý trước đó», đích mới được ghi', async () => {
  const w = await openBatch();
  await confirmLost(w, CLEAN);
  w.choose(INSPECTED);
  await w.press(CONFIRM);
  const [a, b] = codes(w.server.log.batch);
  assert.notEqual(a, b, 'đích khác là ý định khác');
  assert.ok(!titles(w).includes(B('duplicate')), 'không được báo như thành công của lô cũ');
  assert.equal(w.server.batches.get(b).target, INSPECTED);
  // Lô đầu đã ghi «Sạch» ⇒ giá trị đã thấy (Bẩn) cũ: dòng ERR-STATE, người dùng thấy giá trị mới rồi «Thử lại» (R-05-03-19).
  assert.equal(w.comp.result.errorCount, 2);
  await w.press(RETRY);
  assert.deepEqual(w.server.status(101, 103), [INSPECTED, INSPECTED]);
});

test('HKB-1b lệnh đầu KHÔNG tới máy chủ rồi đổi đích: ghi thẳng đích mới', async () => {
  const w = await openBatch();
  await confirmLost(w, CLEAN, 'before');
  w.choose(INSPECTED);
  await w.press(CONFIRM);
  assert.notEqual(...codes(w.server.log.batch));
  assert.deepEqual(w.server.status(101, 103), [INSPECTED, INSPECTED]);
});

test('HKB-2 mất phản hồi: nói «chưa nhận được kết quả», giữ hộp ở bước chọn, không để lỗi lọt ra ngoài', async () => {
  const w = await openBatch();
  await confirmLost(w, CLEAN);
  assert.deepEqual(w.rejections, []);
  assert.deepEqual(titles(w), [B('noResult')]);
  assert.equal(w.comp.step, 'choose');
  assert.equal(w.comp.running, false);
  for (const lang of ['vi', 'en']) {
    const batch = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8')).housekeeping.batch;
    for (const key of ['noResult', 'retryNoResult', 'resumeNoResult']) {
      assert.match(batch[key], lang === 'vi' ? /có thể một số phòng đã đổi/ : /some rooms may have changed/i, `${lang}.${key}`);
    }
  }
});

test('HKB-3 mất phản hồi rồi Xác nhận lại ĐÚNG nội dung: giữ MỘT mã, máy chủ phát lại, không chạy lô thứ hai', async () => {
  const w = await openBatch();
  await confirmLost(w, CLEAN);
  await w.press(CONFIRM);
  const [a, b] = codes(w.server.log.batch);
  assert.equal(a, b, 'lessons #22: chưa rõ kết quả thì giữ mã');
  assert.equal(w.server.batches.size, 1);
  assert.deepEqual(w.snacks.at(-1), { kind: 'success', title: B('duplicate') });
  assert.equal(w.comp.step, 'result');
});

test('HKB-3b đổi đích rồi đổi LẠI: nội dung nào dùng mã của nội dung đó', async () => {
  const w = await openBatch();
  await confirmLost(w, CLEAN, 'before');
  await confirmLost(w, INSPECTED, 'before');
  w.choose(CLEAN);
  await w.press(CONFIRM);
  const [a, b, c] = codes(w.server.log.batch);
  assert.notEqual(a, b);
  assert.equal(c, a);
});

test('HKB-4 bảng phát lại mà phòng đã đổi tiếp: chỉ BÁO (cảnh báo + dòng «Đã đổi sau đó» + trạng thái đang lưu), không tự gửi lại', async () => {
  const w = await openBatch();
  await confirmLost(w, CLEAN);
  w.server.set(101, DIRTY);   // trả phòng sau lô cũ
  await w.press(CONFIRM);
  assert.equal(w.server.log.batch.length, 2, 'không tự gửi lần thứ ba');
  assert.equal(w.server.log.retry.length + w.server.log.resume.length, 0);
  assert.deepEqual(w.server.status(101, 103), [DIRTY, CLEAN], 'không ghi đè phòng vừa trả');
  assert.deepEqual(w.snacks.at(-1), { kind: 'warn', title: `${B('changedSince')} {"n":1}` });
  assert.ok(!titles(w, 'success').length, 'không có thông báo thành công nào');
  const words = w.words();
  assert.equal(words.filter((x) => x === B('result.changed')).length, 1, 'đúng một dòng «Đã đổi sau đó»');
  assert.ok(words.includes(B('changedSince')), 'dải báo trong hộp (thông báo nhanh tự tắt)');
  assert.ok(words.includes('Bẩn'), 'cột «Trạng thái hiện tại» của dòng đã đổi');
  assert.ok(!words.includes('Sạch'), 'dòng không đổi không điền cột đó');
});

test('HKB-4b kết quả bình thường: báo xong, không dải «đã đổi»', async () => {
  const w = await openBatch();
  w.server.set(103, CLEAN);   // đã đúng sẵn ⇒ Bỏ qua «Không có thay đổi», không phải «đã đổi sau đó»
  w.choose(CLEAN);
  await w.press(CONFIRM);
  assert.deepEqual(w.snacks, [{ kind: 'success', title: B('done') }]);
  assert.ok(!w.words().includes(B('changedSince')));
  assert.ok(!w.words().includes(B('result.changed')));
});

/** Hai dòng Lỗi ERR-BUSY sau lô đầu (đích «Sạch»). */
async function twoErrors() {
  const w = await openBatch();
  w.server.busyRows.add(101).add(103);
  w.choose(CLEAN);
  await w.press(CONFIRM);
  w.server.busyRows.clear();
  w.snacks.length = 0;
  return w;
}

test('HKB-5 «Thử lại» mất phản hồi: nói «chưa nhận được kết quả» và đọc lại bảng; bấm lại cùng nội dung giữ mã', async () => {
  const w = await twoErrors();
  w.server.lose = 'before';
  await w.press(RETRY);
  assert.deepEqual(w.rejections, []);
  assert.deepEqual(titles(w), [B('retryNoResult'), B('retryNoResult')]);
  assert.equal(w.server.log.getBatch.length, 1);
  w.server.failGetBatch = true;              // đọc lại cũng hỏng ⇒ giữ bảng đang hiện
  await w.press(RETRY);
  assert.deepEqual([w.rejections, w.comp.errorCount, w.comp.running], [[], 2, false]);
  w.server.failGetBatch = false;
  w.server.lose = 'after';                   // máy chủ làm xong nhưng mất phản hồi ⇒ bảng đọc lại cho thấy kết quả
  await w.press(RETRY);
  assert.deepEqual([w.comp.result.errorCount, w.button(RETRY)], [0, undefined]);
  assert.equal(new Set(codes(w.server.log.retry)).size, 1);
});

test('HKB-6 «Thử lại» không dùng lại mã còn chờ cho nội dung khác (nếu dùng lại: máy chủ phát lại, dòng lỗi không được chạy)', async () => {
  const w = await twoErrors();
  w.server.busyRows.add(101);
  w.server.pauseAfter = 1;           // máy chủ đã chạy 101 (vẫn bận), còn 103
  w.server.lose = 'after';
  await w.press(RETRY);
  w.server.lose = null;
  assert.equal(w.comp.errorCount, 1, 'bảng giữa chừng: chỉ 101 là Lỗi');
  await w.press(RETRY);              // lô còn chạy ⇒ bị từ chối BATCH_RUNNING (không kèm bảng)
  assert.deepEqual(w.snacks.at(-1), { kind: 'warn', title: 'Lô đang chạy ở yêu cầu khác' });
  assert.equal(w.comp.errorCount, 1, 'bảng đọc lại, không bị xoá bởi lời từ chối');
  w.server.finishRun();
  w.server.busyRows.clear();
  await w.press(RETRY);
  const sent = w.server.log.retry;
  assert.notEqual(sent.at(-1).requestId, sent[0].requestId, 'một dòng là ý định khác hai dòng');
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN], '101 phải được chạy lại thật');
});

/** Lô dừng vì đổi ngày sau dòng đầu (đích «Sạch»), ngày hệ thống đã sang hôm sau. */
async function dayStopped() {
  const w = await openBatch();
  w.server.stopAfter = 1;
  w.choose(CLEAN);
  await w.press(CONFIRM);
  w.server.stopAfter = null;
  w.server.systemDate = '2026-03-11';
  w.snacks.length = 0;
  return w;
}

test('HKB-7 «Tiếp tục» mất phản hồi: nói «chưa nhận được kết quả» và đọc lại bảng', async () => {
  const w = await dayStopped();
  w.server.lose = 'after';
  await w.press(RESUME);
  assert.deepEqual(w.rejections, []);
  assert.deepEqual(titles(w), [B('resumeNoResult'), B('resumeNoResult')]);
  assert.deepEqual([w.comp.result.processedCount, w.button(RESUME)], [2, undefined]);
});

test('HKB-8 «Tiếp tục»: bấm lại cùng ngày giữ mã; ngày khác là ý định khác, mã khác', async () => {
  const w = await dayStopped();
  w.server.lose = 'before';
  await w.press(RESUME);
  await w.press(RESUME);
  w.server.lose = null;
  w.server.systemDate = '2026-03-12';
  await w.press(RESUME);
  const [a, b, c] = codes(w.server.log.resume);
  assert.equal(b, a);
  assert.notEqual(c, a);
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN]);
});

test('HKB-9 «Tiếp tục» không đọc được ngày hệ thống: nói chưa gửi gì', async () => {
  const w = await dayStopped();
  w.server.failContext = true;
  await w.press(RESUME);
  assert.deepEqual(w.rejections, []);
  assert.equal(titles(w).at(-1), B('resumeNotSent'), 'câu của hộp hiện sau cùng');
  assert.equal(w.server.log.resume.length, 0);
});

/** Gửi rồi ĐÓNG hộp lúc lệnh còn trên đường; `outcome` đặt kết cục trước khi lệnh về. */
async function closedWhileSending(w, send, outcome) {
  w.server.holdWrite = true;
  const running = send();
  await settle();
  w.comp.closeDialog();
  outcome(w);
  w.server.releaseWrite();
  await running;
  await settle();
  assert.deepEqual(w.rejections, []);
}

const lostLater = (w) => { w.server.lose = 'after'; };
const refusedLater = (w) => { w.server.reject = { status: 403, error: { message: 'Bạn không có quyền.' } }; };
const busyLater = (w) => { w.server.answer = { status: false, message: 'Hệ thống đang đóng ngày.', data: { resultCode: 'ERR-BUSY' } }; };
const okLater = () => undefined;
const movedHotel = (outcome) => (w) => { w.roleContext.currentDepartment = 8; outcome(w); };

test('HKB-10 đóng hộp lúc lô còn gửi rồi lệnh HỎNG: vẫn báo (mất phản hồi / câu từ chối); thành công hoặc đã đổi khách sạn thì im', async () => {
  const cases = [
    [lostLater, [B('stillRunning'), B('noResultClosed')]],
    [refusedLater, [B('stillRunning'), 'Bạn không có quyền.']],
    [busyLater, [B('stillRunning'), 'Hệ thống đang đóng ngày.']],
    [okLater, [B('stillRunning')]],
    [movedHotel(lostLater), [B('stillRunning')]],
    [movedHotel(refusedLater), [B('stillRunning')]],
  ];
  for (const [outcome, expected] of cases) {
    const w = await openBatch();
    w.choose(CLEANING);
    await closedWhileSending(w, () => w.comp.confirm(), outcome);
    assert.deepEqual(w.snacks.map((s) => s.title), expected);
  }
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8')).housekeeping.batch.noResultClosed);
});

test('HKB-10b cùng luật cho «Thử lại» và «Tiếp tục»', async () => {
  for (const [open, send, noResult] of [[twoErrors, 'retry', 'retryNoResult'], [dayStopped, 'resume', 'resumeNoResult']]) {
    for (const [outcome, expected] of [[lostLater, [B(noResult)]], [refusedLater, ['Bạn không có quyền.']], [okLater, []], [movedHotel(lostLater), []]]) {
      const w = await open();
      await closedWhileSending(w, () => w.comp[send](), outcome);
      assert.deepEqual(w.snacks.map((s) => s.title), [B('stillRunning'), ...expected], `${send}`);
    }
  }
});

const at = (w) => w.snacks.at(-1);

test('HKB-11 lần «Thử lại» trước đã chạy mà vẫn lỗi y nguyên (mất phản hồi): cảnh báo còn n dòng lỗi, không báo xanh, không tự gửi; bấm nữa là mã mới và chạy thật', async () => {
  const w = await twoErrors();
  w.server.busyRows.add(101).add(103);
  w.server.lose = 'after';
  await w.press(RETRY);
  w.server.lose = null;
  w.server.busyRows.clear();
  w.snacks.length = 0;
  await w.press(RETRY);
  assert.deepEqual(w.snacks, [{ kind: 'warn', title: `${B('retryRanBefore')} {"n":2}` }]);
  assert.equal(w.server.log.retry.length, 2, 'không tự gửi lại');
  assert.deepEqual(w.server.status(101, 103), [DIRTY, DIRTY]);
  await w.press(RETRY);
  const [a, b, c] = codes(w.server.log.retry);
  assert.equal(b, a);
  assert.notEqual(c, a);
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN]);
});

test('HKB-12 lần «Tiếp tục» trước đã chạy mà còn dòng lỗi: cảnh báo, không báo xanh; «Thử lại» chạy các dòng đó', async () => {
  const w = await dayStopped();
  w.server.busyRows.add(103);
  w.server.lose = 'after';
  w.server.failGetBatch = true;      // đọc lại cũng hỏng ⇒ nút «Tiếp tục» còn đó
  await w.press(RESUME);
  w.server.lose = null;
  w.server.failGetBatch = false;
  w.server.busyRows.clear();
  w.snacks.length = 0;
  await w.press(RESUME);
  assert.deepEqual(w.snacks, [{ kind: 'warn', title: `${B('resumeRanBefore')} {"n":1}` }]);
  await w.press(RETRY);
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN]);
});

test('HKB-13 mất mạng: câu của hộp hiện SAU lượt đọc lại nên không bị thông báo của lượt đọc đè mất', async () => {
  for (const [open, key, own] of [[twoErrors, RETRY, 'retryNoResult'], [dayStopped, RESUME, 'resumeNoResult']]) {
    const w = await open();
    w.server.lose = 'before';
    w.server.failGetBatch = true;
    await w.press(key);
    assert.equal(at(w).title, B(own), `${key}: câu cuối cùng là của hộp`);
  }
  const w = await twoErrors();
  w.server.answer = { status: false, message: 'Lô đang chạy ở yêu cầu khác', data: { resultCode: 'BATCH_RUNNING' } };
  w.server.failGetBatch = true;
  await w.press(RETRY);
  assert.equal(at(w).title, 'Lô đang chạy ở yêu cầu khác');
});

test('HKB-14 máy chủ TỪ CHỐI rõ (4xx): nói lý do, không nói «có thể một số phòng đã đổi»', async () => {
  const cases = [
    [{ status: 429, error: { message: 'Bạn thao tác quá nhiều lần.' } }, 'Bạn thao tác quá nhiều lần.'],
    [{ status: 400, error: { errors: { items: ['Tối đa 1000 phòng.'] } } }, 'Tối đa 1000 phòng.'],
    [{ status: 403, error: null }, `${B('refused')} {"status":403}`],
  ];
  for (const [reject, expected] of cases) {
    const w = await openBatch();
    w.server.reject = reject;
    w.choose(CLEAN);
    await w.press(CONFIRM);
    assert.deepEqual(w.snacks, [{ kind: 'error', title: expected }], `${reject.status}`);
    assert.deepEqual([w.comp.step, w.comp.running, w.rejections], ['choose', false, []]);
  }
  for (const [open, key] of [[twoErrors, RETRY], [dayStopped, RESUME]]) {
    const w = await open();
    w.server.reject = { status: 403, error: { message: 'Bạn không có quyền.' } };
    await w.press(key);
    assert.deepEqual(w.snacks, Array(2).fill({ kind: 'error', title: 'Bạn không có quyền.' }), key);
    assert.equal(w.server.log.getBatch.length, 1);
  }
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8')).housekeeping.batch.refused);
});

test('HKB-14b 5xx / quá hạn / mất mạng vẫn là CHƯA RÕ kết quả', async () => {
  for (const status of [0, 408, 500, 502, 503, 504]) {
    const w = await openBatch();
    w.server.reject = { status, error: status === 503 ? { message: 'Chức năng chưa khả dụng.' } : null };
    w.choose(CLEAN);
    await w.press(CONFIRM);
    assert.deepEqual(w.snacks, [{ kind: 'error', title: B('noResult') }], `${status}`);
  }
});

test('HKB-15 lượt đọc lại chậm / treo: câu báo đã hiện NGAY, nút còn khoá; đọc xong báo lại (mất phản hồi · lỗi chung của máy chủ)', async () => {
  const lostWrite = (w) => { w.server.lose = 'before'; };
  const generic = (w) => { w.server.answer = { status: false, message: 'Có lỗi xảy ra.', data: null }; };
  for (const [fail, title] of [[lostWrite, B('retryNoResult')], [generic, 'Có lỗi xảy ra.']]) {
    const w = await twoErrors();
    fail(w);
    w.server.holdGetBatch = true;
    const running = w.comp.retry();
    await settle();
    assert.equal(w.server.log.getBatch.length, 1, 'phải đọc lại bảng');
    assert.deepEqual([w.comp.running, w.button(RETRY), w.snacks], [true, undefined, [{ kind: 'error', title }]]);
    w.server.releaseGetBatch();
    await running;
    assert.equal(w.comp.running, false);
    assert.deepEqual(w.snacks, Array(2).fill({ kind: 'error', title }));
  }
});

test('HKB-15b đóng hộp trong lúc đang đọc lại: câu chưa nhận được kết quả vẫn được báo; đã đổi khách sạn thì không', async () => {
  for (const [moved, expected] of [[false, [B('retryNoResult'), B('stillRunning'), B('retryNoResult')]], [true, [B('retryNoResult'), B('stillRunning')]]]) {
    const w = await twoErrors();
    w.server.lose = 'before';
    w.server.holdGetBatch = true;
    const running = w.comp.retry();
    await settle();
    w.comp.closeDialog();
    if (moved) w.roleContext.currentDepartment = 8;
    w.server.releaseGetBatch();
    await running;
    assert.deepEqual(titles(w), expected);
  }
});

test('HKB-16 bảng đọc lại cho thấy dòng lỗi đã đổi giá trị: «Thử lại» là nội dung KHÁC (giá trị mong đợi nằm trong dấu nội dung), mã mới và ghi được', async () => {
  const w = await twoErrors();
  w.server.busyRows.add(101).add(103);
  w.server.lose = 'after';
  w.server.beforeGetBatch = () => w.server.set(101, CLEANING);
  await w.press(RETRY);
  w.server.lose = null;
  w.server.busyRows.clear();
  await w.press(RETRY);
  assert.notEqual(...codes(w.server.log.retry));
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN]);
});

test('HKB-17 bảng ĐỌC LẠI cũng tính các dòng đã đổi sau đó', async () => {
  const w = await twoErrors();
  w.server.lose = 'after';
  w.server.beforeGetBatch = () => w.server.set(101, DIRTY);
  await w.press(RETRY);
  assert.equal(w.words().filter((x) => x === B('result.changed')).length, 1);
  assert.ok(w.words().includes(B('changedSince')));
});

test('HKB-18 «Thử lại» CÓ phản hồi mà vẫn lỗi: bấm lại ra mã mới và chạy thật', async () => {
  const w = await twoErrors();
  w.server.busyRows.add(101).add(103);
  await w.press(RETRY);
  w.server.busyRows.clear();
  await w.press(RETRY);
  assert.notEqual(...codes(w.server.log.retry));
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN]);
});

test('HKB-19 mã bị báo đã dùng cho việc khác (REQUEST_ID_CONFLICT): lần sau sinh mã mới — Xác nhận · «Thử lại»', async () => {
  const conflict = { status: false, message: 'Mã đã dùng.', data: { resultCode: 'REQUEST_ID_CONFLICT' } };
  const w = await openBatch();
  w.server.answer = conflict;
  w.choose(CLEAN);
  await w.press(CONFIRM);
  w.server.answer = null;
  await w.press(CONFIRM);
  assert.notEqual(...codes(w.server.log.batch));
  const e = await twoErrors();
  e.server.answer = conflict;
  await e.press(RETRY);
  e.server.answer = null;
  await e.press(RETRY);
  assert.notEqual(...codes(e.server.log.retry));
});

test('HKB-15c Xác nhận gặp «lô đang chạy»: báo ngay, nút còn khoá tới khi đọc lại xong rồi báo lại', async () => {
  const w = await openBatch();
  w.server.pauseAfter = 1;
  await confirmLost(w, CLEAN);       // lô còn chạy ở máy chủ
  w.snacks.length = 0;
  w.server.holdGetBatch = true;
  const running = w.comp.confirm();
  await settle();
  const busy = { kind: 'warn', title: 'Lô đang chạy ở yêu cầu khác' };
  assert.deepEqual([w.comp.running, w.button(RETRY), w.snacks], [true, undefined, [busy]]);
  w.server.releaseGetBatch();
  await running;
  assert.deepEqual([w.comp.running, w.snacks], [false, [busy, busy]]);
});

test('HKB-20 lượt đọc cũ về SAU khi đã gửi một lệnh lô mới: không báo lại câu cũ đè lên kết quả mới', async () => {
  const old = await twoErrors();
  old.server.lose = 'before';
  old.server.holdGetBatch = true;
  const running = old.comp.retry();
  await settle();
  old.comp.closeDialog();
  const next = await openBatch();
  next.choose(CLEAN);
  await next.press(CONFIRM);
  old.server.releaseGetBatch();
  await running;
  assert.deepEqual(titles(old), [B('retryNoResult'), B('stillRunning')]);
});

test('HKB-21 403 theo phạm vi khách sạn không kèm thân: nói câu lõi đã đăng ký, không nói «mã 403»', async () => {
  const header = { get: (name) => (name === 'X-Error-Code' ? 'HOTEL_ACCESS_DENIED' : null) };
  for (const reject of [{ status: 403, error: null, headers: header }, { status: 403, error: { errorCode: 'HOTEL_ACCESS_DENIED' } }]) {
    const w = await openBatch();
    w.server.reject = reject;
    w.choose(CLEAN);
    await w.press(CONFIRM);
    assert.equal(w.snacks.length, 1);
    assert.match(w.snacks[0].title, /^Bạn không có quyền với bản ghi của khách sạn khác\. .*tải lại\.$/);
  }
});
