// =============================================================================
// housekeeping-batch.test.mjs — THAO TÁC THẬT của hộp đặt buồng phòng hàng loạt ở màn Buồng phòng (component + mẫu .html thật, máy chủ giả phát lại theo `requestId` như BE — `_hk-batch-harness.mjs`):
//   (1) mã yêu cầu gắn theo NỘI DUNG gửi: bấm lại đúng nội dung giữ mã (lessons #22), nội dung khác thì mã khác — Xác nhận · «Thử lại» · «Tiếp tục» (R-05-03-20);
//   (2) mất phản hồi: nói «chưa nhận được kết quả», không nói chưa phòng nào đổi; «Thử lại» / «Tiếp tục» đọc lại bảng (GetBatch);
//   (3) bảng phát lại mà phòng đã đổi tiếp: chỉ BÁO, không tự gửi lại;
//   (4) lần «Thử lại» / «Tiếp tục» trước đã chạy mà còn dòng lỗi: nói rõ, không báo xanh; (5) máy chủ TỪ CHỐI (4xx) thì nói lý do, mất mạng / 5xx mới là chưa rõ kết quả; (6) câu của hộp hiện NGAY, hiện lại sau lượt đọc lại (trừ khi đã có lệnh lô mới), nút còn khoá trong lúc đọc; (7) đóng hộp lúc đang gửi mà lệnh hỏng vẫn phải nghe được.
//   (8) bấm đúp «Tiếp tục»: một hộp M4, một lệnh, huỷ M4 bấm lại được, sau M4 kiểm lại bảng (HKB-22…22d); (9) khách sạn chưa có ngày hệ thống: «Xác nhận» khoá + câu lý do (HKB-23); (10) lô còn «Đang chạy»: nút «Tải lại kết quả» chỉ đọc, hỏng thì giữ bảng cũ, chặn bấm đôi (HKB-24, 25).
//   (11) «làm 4 điểm backlog» 2026-12-09: máy chủ báo mã đã dùng cho NỘI DUNG khác (REQUEST_ID_CONFLICT) ⇒ nói lý do, không gửi lại cùng mã, mã sau là mã mới (HKB-29); hộp HIỆN ngày hệ thống lúc mở và gửi đúng ngày đó (HKB-30);
//       lô kẹt «Đang chạy»: «Gỡ lô kẹt và chạy tiếp» chỉ hiện sau «Tải lại kết quả» mà vẫn Đang chạy, một lệnh Thử lại của chính lô, lô còn chạy thật ⇒ nói còn chạy thật (HKB-28…28d).
//   Đột biến thử trên BẢN SAO: đặt `HOUSEKEEPING_FE_DIR` (thư mục module). Chạy: `npm run check:unit` hoặc `node --test scripts/tests/housekeeping-batch.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { CLEAN, CLEANING, DIR, DIRTY, INSPECTED, fire, openBatch, settle } from './_hk-batch-harness.mjs';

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

// ── Ba lỗi nhỏ của hộp (rà độc lập 2026-12-09): bấm đúp «Tiếp tục» · chưa có ngày hệ thống · lô còn chạy không có nút đọc lại ──

const RELOAD = B('reload');
const UNSTICK = B('unstick');

test('HKB-22 bấm đúp «Tiếp tục» (lúc còn đọc ngày hệ thống): nút khoá ngay, đúng MỘT hộp M4, đúng MỘT lệnh BatchResume, không toast thừa', async () => {
  const w = await dayStopped();
  w.dialog.hold = true;                          // M4 còn mở tới khi người dùng chọn
  w.server.holdContext = true;                   // lượt đọc ngày hệ thống còn treo: khoảng nguy hiểm giữa nhấp và M4
  const first = w.button(RESUME);
  assert.ok(first && !w.inert(first));
  const one = fire(first, 'click');
  assert.ok(w.inert(w.button(RESUME)), 'sau nhấp đầu nút phải khoá (hoặc ẩn) — nhấp thứ hai không tới được');
  const stale = fire(first, 'click');            // một nhấp lọt vào trước khi giao diện vẽ lại: việc gác phải nằm ở hàm, không chỉ ở nút
  await settle();
  while (w.server.heldContext.length) w.server.releaseContext();   // mọi lượt đọc ngày đang treo về cùng lúc
  await settle();
  assert.equal(w.dialog.opened, 1, 'đúng một hộp M4');
  w.dialog.close(true);
  await Promise.all([one, stale]);
  await settle();
  assert.equal(w.server.log.resume.length, 1, 'đúng một lệnh BatchResume');
  assert.deepEqual(w.snacks, [{ kind: 'success', title: B('done') }], 'không có cảnh báo thừa (BATCH_STATE_INVALID)');
  assert.deepEqual([w.comp.running, w.button(RESUME)], [false, undefined]);
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN]);
});

test('HKB-22b huỷ M4 thì «Tiếp tục» bấm lại được; hai lần xác nhận sau đó chỉ ra MỘT lệnh', async () => {
  const w = await dayStopped();
  w.dialog.hold = true;
  const one = fire(w.button(RESUME), 'click');
  await settle();
  assert.equal(w.dialog.opened, 1);
  assert.ok(w.inert(w.button(RESUME)), 'M4 còn mở: nút khoá');
  w.dialog.close(false);                         // «Huỷ»
  await one;
  await settle();
  assert.equal(w.server.log.resume.length, 0, 'huỷ thì không gửi gì');
  assert.ok(w.button(RESUME) && !w.inert(w.button(RESUME)), 'huỷ xong bấm lại được');
  w.dialog.hold = false;
  await w.press(RESUME);
  assert.equal(w.dialog.opened, 2);
  assert.equal(w.server.log.resume.length, 1);
});

test('HKB-22c sau khi M4 đóng, trạng thái được kiểm lại: bảng không còn lô dừng vì đổi ngày thì KHÔNG gửi lệnh', async () => {
  const w = await dayStopped();
  w.dialog.hold = true;
  const one = fire(w.button(RESUME), 'click');
  await settle();
  w.comp.result = { ...w.comp.result, batches: w.comp.result.batches.map((b) => ({ ...b, status: 2 })) };   // lượt đọc khác vừa cho thấy lô đã xong
  w.dialog.close(true);
  await one;
  await settle();
  assert.equal(w.server.log.resume.length, 0);
  assert.deepEqual([w.comp.running, w.rejections], [false, []]);
});

test('HKB-22d lệnh «Tiếp tục» đi theo bảng đang hiện SAU khi M4 đóng (giá trị mong đợi = cột «Trạng thái hiện tại» lúc đó), không theo bản chụp trước M4', async () => {
  const w = await dayStopped();
  w.dialog.hold = true;
  const one = fire(w.button(RESUME), 'click');
  await settle();
  w.server.set(103, CLEANING);                   // người khác đổi phòng 103 trong lúc M4 mở, lượt đọc lại bảng về trước khi xác nhận
  await w.comp.reloadResult();
  w.dialog.close(true);
  await one;
  await settle();
  assert.equal(w.server.log.resume.length, 1);
  assert.deepEqual(w.server.log.resume[0].items.map((x) => [x.itemNo, x.expectedHousekeepingStatus]), [[2, CLEANING]]);
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN], '103 được chạy với giá trị mong đợi mới, không bị ERR-STATE');
});

test('HKB-23 khách sạn chưa có ngày hệ thống: «Xác nhận» khoá VÀ có câu lý do; có ngày thì không có câu; chưa đọc xong ngữ cảnh thì chưa nói', async () => {
  const w = await openBatch([101, 103], { systemDate: null });
  w.choose(CLEAN);
  const confirm = w.button(CONFIRM);
  assert.ok(w.inert(confirm), 'không có ngày hệ thống thì không gửi được');
  assert.ok(w.words().includes(B('noSystemDate')), 'phải có câu lý do ngay trong hộp');
  await w.comp.confirm();
  assert.equal(w.server.log.batch.length, 0, 'không gửi lệnh nào');
  const ok = await openBatch();
  ok.choose(CLEAN);
  assert.ok(!ok.inert(ok.button(CONFIRM)));
  assert.ok(!ok.words().includes(B('noSystemDate')));
  const loading = await openBatch([101, 103], { systemDate: null, holdContext: true });
  assert.ok(!loading.words().includes(B('noSystemDate')), 'đang đọc ngữ cảnh: chưa biết thì chưa nói «chưa có»');
  loading.server.releaseContext();
  await settle();
  assert.ok(loading.words().includes(B('noSystemDate')));
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8')).housekeeping.batch.noSystemDate, lang);
});

/** Lô còn chạy ở máy chủ: Xác nhận mất phản hồi (lô chạy dở sau 1 dòng) rồi Xác nhận lại ⇒ BATCH_RUNNING kèm bảng ⇒ hộp sang «Kết quả» với phần lớn dòng «Chưa xử lý». */
async function runningResult() {
  const w = await openBatch();
  w.server.pauseAfter = 1;
  await confirmLost(w, CLEAN);
  await w.press(CONFIRM);
  w.snacks.length = 0;
  assert.deepEqual([w.comp.step, w.comp.result.processedCount, w.comp.result.notProcessedCount], ['result', 1, 1]);
  return w;
}

test('HKB-24 lô còn «Đang chạy»: có nút «Tải lại kết quả»; bấm là chỉ ĐỌC (không lệnh ghi, cùng mã gốc), bảng đổi theo máy chủ, hết chạy thì nút biến mất', async () => {
  const w = await runningResult();
  const root = w.comp.rootRequestId;
  const writes = () => [w.server.log.batch.length, w.server.log.retry.length, w.server.log.resume.length];
  const before = writes();
  assert.ok(w.button(RELOAD), 'lô còn chạy ⇒ có nút đọc lại');
  await w.press(RELOAD);                         // máy chủ còn chạy: bảng chưa đổi, nút còn, có câu nói «vẫn đang chạy»
  assert.ok(w.button(RELOAD));
  assert.deepEqual(w.snacks, [{ kind: 'info', title: B('reloadStillRunning') }]);
  w.server.finishRun();                          // lô xong ở máy chủ
  assert.equal(w.comp.result.notProcessedCount, 1, 'bảng đang hiện vẫn là bảng cũ tới khi bấm đọc lại');
  await w.press(RELOAD);
  assert.deepEqual([w.comp.result.processedCount, w.comp.result.notProcessedCount], [2, 0], 'bảng mới theo máy chủ');
  assert.equal(w.button(RELOAD), undefined, 'hết «Đang chạy» ⇒ ẩn nút');
  assert.deepEqual(w.snacks.at(-1), { kind: 'success', title: B('done') });
  assert.deepEqual(writes(), before, 'không gửi lệnh ghi nào');
  assert.equal(w.comp.rootRequestId, root, 'không đổi mã yêu cầu');
  assert.ok(w.server.log.getBatch.every((id) => id === root), 'đọc đúng lô của hộp');
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN]);
});

test('HKB-24b chỉ lô còn «Đang chạy» mới có nút: lô xong, bước «Chọn» và hộp đóng thì không', async () => {
  const done = await openBatch();
  done.choose(CLEAN);
  assert.equal(done.button(RELOAD), undefined, 'bước Chọn');
  await done.press(CONFIRM);
  assert.equal(done.comp.step, 'result');
  assert.equal(done.button(RELOAD), undefined, 'lô đã xong');
  const w = await runningResult();
  w.comp.closeDialog();
  assert.equal(w.closed.length, 1);
});

test('HKB-25 tải lại hỏng: giữ bảng cũ + báo MỘT câu (không toast chung chồng lên); máy chủ từ chối thì nói lý do; sau đó bấm lại được', async () => {
  const w = await runningResult();
  const table = w.comp.result;
  w.server.failGetBatch = true;                  // mất mạng
  await w.press(RELOAD);
  assert.equal(w.comp.result, table, 'giữ bảng cũ');
  assert.deepEqual(w.snacks, [{ kind: 'error', title: B('reloadFailed') }]);
  w.snacks.length = 0;
  w.server.failGetBatch = false;
  w.server.rejectGetBatch = { status: 403, error: { message: 'Bạn không có quyền.' } };
  await w.press(RELOAD);
  assert.equal(w.comp.result, table);
  assert.deepEqual(w.snacks, [{ kind: 'error', title: 'Bạn không có quyền.' }]);
  w.server.rejectGetBatch = null;
  w.server.finishRun();
  await w.press(RELOAD);
  assert.equal(w.comp.result.notProcessedCount, 0);
  assert.deepEqual([w.rejections, w.comp.step, w.button(RELOAD)], [[], 'result', undefined]);
  for (const lang of ['vi', 'en']) {
    const batch = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8')).housekeeping.batch;
    for (const key of ['reload', 'reloadFailed', 'reloadStillRunning']) assert.ok(batch[key], `${lang}.${key}`);
  }
});

test('HKB-25b bấm đúp «Tải lại kết quả»: đúng MỘT lượt đọc, trong lúc đọc nút khoá (nút khác không xen vào: HKB-27)', async () => {
  const w = await runningResult();
  const reads = w.server.log.getBatch.length;
  w.server.holdGetBatch = true;
  const first = w.button(RELOAD);
  const one = fire(first, 'click');
  assert.ok(w.inert(w.button(RELOAD)), 'sau nhấp đầu nút khoá');
  const stale = fire(first, 'click');
  await settle();
  assert.equal(w.server.log.getBatch.length, reads + 1, 'đúng một lượt đọc');
  w.server.releaseGetBatch();
  await Promise.all([one, stale]);
  assert.deepEqual([w.server.held.length, w.server.log.getBatch.length], [0, reads + 1]);
  assert.ok(w.button(RELOAD) && !w.inert(w.button(RELOAD)), 'đọc xong: bấm lại được');
});

test('HKB-25c đóng hộp trong lúc đang đọc lại: kết quả về muộn không gây lỗi và không báo gì thêm', async () => {
  const w = await runningResult();
  w.server.holdGetBatch = true;
  const one = fire(w.button(RELOAD), 'click');
  await settle();
  w.comp.closeDialog();
  w.snacks.length = 0;
  w.server.finishRun();
  w.server.releaseGetBatch();
  await one;
  assert.deepEqual(w.snacks, []);
});

test('HKB-26 tải lại thấy lô DỪNG vì đổi ngày (không phải xong): cảnh báo ERR-DAY, KHÔNG toast xanh «đã chạy xong», hiện «Tiếp tục», ẩn «Tải lại»', async () => {
  const w = await runningResult();
  w.server.stopAfter = 1;                        // sang ngày mới: lô dừng ở dòng thứ hai khi máy chủ chạy nốt
  w.server.systemDate = '2026-03-11';
  w.server.finishRun();
  await w.press(RELOAD);
  assert.equal(w.comp.result.batches[0].status, 4, 'bảng đọc lại: lô Dừng do đổi ngày');
  assert.deepEqual(w.snacks, [{ kind: 'warn', title: 'housekeeping.resultCode.ERR-DAY' }], 'chỉ một cảnh báo, không có toast xanh');
  assert.equal(w.button(RELOAD), undefined, 'hết «Đang chạy» ⇒ ẩn «Tải lại»');
  assert.ok(w.button(RESUME) && !w.inert(w.button(RESUME)), 'hiện «Tiếp tục»');
  await w.press(RESUME);                         // phần còn lại chạy tiếp được
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN]);
});

/** Bảng NHIỀU LÔ: lô 1 có dòng Lỗi (ERR-STATE), lô 2 còn «Đang chạy». */
async function errorsAndRunning() {
  const w = await openBatch();
  w.server.set(101, CLEANING);                   // phòng 101 đổi sau khi hộp đọc ⇒ dòng Lỗi ERR-STATE
  w.server.twin = { status: 1 };
  w.choose(CLEAN);
  await w.press(CONFIRM);
  w.snacks.length = 0;
  assert.deepEqual([w.comp.step, w.comp.errorCount, w.comp.result.batches.map((b) => b.status)], ['result', 1, [2, 1]]);
  return w;
}

/** Bảng NHIỀU LÔ: lô 1 Dừng do đổi ngày (còn «Chưa xử lý (ERR-DAY)»), lô 2 còn «Đang chạy». */
async function dayStoppedAndRunning() {
  const w = await openBatch();
  w.server.twin = { status: 1 };
  w.server.stopAfter = 1;
  w.choose(CLEAN);
  await w.press(CONFIRM);
  w.server.stopAfter = null;
  w.server.systemDate = '2026-03-11';
  w.snacks.length = 0;
  assert.deepEqual([w.comp.step, w.comp.result.batches.map((b) => b.status)], ['result', [4, 1]]);
  return w;
}

test('HKB-27 nút chéo: trong lúc «Tải lại» đang đọc, «Thử lại» và «Tiếp tục» ẩn và không gửi được; không đọc thì «Thử lại» vẫn HIỆN (đường gỡ lô kẹt, decisions #14)', async () => {
  const a = await errorsAndRunning();
  assert.ok(a.button(RETRY) && !a.inert(a.button(RETRY)), 'không đọc: «Thử lại» vẫn hiện khi bảng có lô Đang chạy kèm dòng Lỗi');
  assert.ok(a.button(RELOAD) && !a.inert(a.button(RELOAD)));
  a.server.holdGetBatch = true;
  const reading = fire(a.button(RELOAD), 'click');
  await settle();
  assert.deepEqual([a.button(RETRY), a.inert(a.button(RELOAD))], [undefined, true], 'đang đọc: «Thử lại» ẩn, «Tải lại» khoá');
  await a.comp.retry();                          // nhấp lọt vào trước khi giao diện vẽ lại
  assert.equal(a.server.log.retry.length, 0, 'không có lệnh Thử lại xen vào lượt đọc');
  a.server.releaseGetBatch();
  await reading;
  assert.equal(a.button(RETRY), undefined, 'đọc xong mà lô VẪN Đang chạy: «Gỡ lô kẹt và chạy tiếp» thay «Thử lại» (làm luôn việc đó, HKB-28d)');
  assert.ok(a.button(UNSTICK) && !a.inert(a.button(UNSTICK)), 'đọc xong: hiện «Gỡ lô kẹt và chạy tiếp»');

  const b = await dayStoppedAndRunning();
  assert.ok(b.button(RESUME) && !b.inert(b.button(RESUME)) && b.button(RELOAD), 'không đọc: «Tiếp tục» hiện cùng «Tải lại»');
  b.server.holdGetBatch = true;
  const reading2 = fire(b.button(RELOAD), 'click');
  await settle();
  assert.equal(b.button(RESUME), undefined, 'đang đọc: «Tiếp tục» ẩn');
  await b.comp.resume();
  assert.deepEqual([b.dialog.opened, b.server.log.resume.length], [0, 0], 'không mở M4, không gửi lệnh trong lúc đọc');
  b.server.releaseGetBatch();
  await reading2;
  assert.ok(b.button(RESUME), 'đọc xong: «Tiếp tục» hiện lại');
});

test('HKB-27b trong lúc «Tiếp tục» đang chạy (đọc ngày · M4 mở) nút «Tải lại» ẩn và không đọc được; huỷ M4 thì hiện lại', async () => {
  const w = await dayStoppedAndRunning();
  assert.ok(w.button(RELOAD));
  w.dialog.hold = true;
  const resuming = fire(w.button(RESUME), 'click');
  await settle();
  assert.equal(w.dialog.opened, 1);
  assert.equal(w.button(RELOAD), undefined, 'đang «Tiếp tục»: «Tải lại» ẩn');
  await w.comp.reload();
  assert.equal(w.server.log.getBatch.length, 0, 'không có lượt đọc xen vào');
  w.dialog.close(false);
  await resuming;
  assert.ok(w.button(RELOAD) && !w.inert(w.button(RELOAD)), 'huỷ M4: «Tải lại» hiện lại');
});

// ── «Làm 4 điểm backlog» (2026-12-09) ─────────────────────────────────────────

test('HKB-28 lô kẹt «Đang chạy»: «Gỡ lô kẹt và chạy tiếp» chỉ hiện SAU «Tải lại kết quả» mà vẫn Đang chạy; bấm gửi MỘT lệnh Thử lại của chính lô (mã gốc; chỉ dòng chưa chạy kèm giá trị đang hiện, KHÔNG dòng đã xong)', async () => {
  const w = await runningResult();
  const root = w.comp.rootRequestId;
  assert.equal(w.button(UNSTICK), undefined, 'chưa tải lại: chưa mời gỡ (lần đầu có thể là lô đang chạy thật)');
  assert.equal(w.button(RETRY), undefined, 'bảng không có dòng Lỗi');
  await w.press(RELOAD);                         // máy chủ vẫn Đang chạy
  assert.ok(w.button(UNSTICK) && !w.inert(w.button(UNSTICK)), 'tải lại mà vẫn Đang chạy ⇒ hiện nút gỡ');
  assert.ok(w.words().includes(B('unstickHint')), 'có câu hướng dẫn');
  w.server.stale = true;                         // tiến trình chạy lô đã chết
  await w.press(UNSTICK);
  assert.equal(w.server.log.retry.length, 1, 'đúng MỘT lệnh Thử lại');
  const sent = w.server.log.retry[0];
  assert.equal(sent.batchRequestId, root, 'mã gốc của lô, không đổi');
  assert.deepEqual(sent.items.map((x) => [x.itemNo, x.expectedHousekeepingStatus]), [[2, DIRTY]], 'chỉ dòng chưa chạy (kèm giá trị đang hiện); dòng 1 đã xong không gửi');
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN]);
  assert.deepEqual([w.comp.result.processedCount, w.comp.result.notProcessedCount, w.comp.result.errorCount], [2, 0, 0]);
  assert.deepEqual([w.button(UNSTICK), w.button(RELOAD), w.comp.rootRequestId], [undefined, undefined, root], 'xong: nút ẩn, mã gốc không đổi');
  assert.deepEqual(w.snacks.at(-1), { kind: 'success', title: B('done') });
  assert.deepEqual(w.rejections, []);
});

test('HKB-28b lô còn chạy THẬT: «Gỡ lô kẹt» nhận BATCH_RUNNING — nói còn chạy thật, không đổi gì (lô vẫn chạy tiếp được), nút gỡ ẩn tới lần «Tải lại» sau', async () => {
  const w = await runningResult();
  await w.press(RELOAD);
  w.snacks.length = 0;
  await w.press(UNSTICK);                        // máy chủ không `stale`: lô còn chạy thật
  assert.equal(w.server.log.retry.length, 1);
  assert.deepEqual(titles(w), [B('unstickStillRunning'), B('unstickStillRunning')], 'báo ngay, đọc lại bảng rồi báo lại (cùng luật các lệnh lô)');
  assert.deepEqual(w.server.status(101, 103), [CLEAN, DIRTY], 'không đổi gì');
  assert.equal(w.server.batches.get(w.comp.rootRequestId).running, true, 'lô vẫn đang chạy ở máy chủ');
  assert.equal(w.button(UNSTICK), undefined, 'chưa tải lại lần nữa: không mời gỡ tiếp');
  assert.ok(w.button(RELOAD));
  w.server.finishRun();                          // lô thật sự chạy nốt
  await w.press(RELOAD);
  assert.deepEqual([w.comp.result.notProcessedCount, w.button(UNSTICK), w.button(RELOAD)], [0, undefined, undefined]);
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN]);
});

test('HKB-28c bấm đúp «Gỡ lô kẹt và chạy tiếp»: nút khoá ngay, đúng MỘT lệnh', async () => {
  const w = await runningResult();
  await w.press(RELOAD);
  w.server.stale = true;
  w.server.holdWrite = true;
  const first = w.button(UNSTICK);
  const one = fire(first, 'click');
  assert.equal(w.button(UNSTICK), undefined, 'sau nhấp đầu nút không còn bấm được');
  const stale = fire(first, 'click');            // nhấp lọt vào trước khi giao diện vẽ lại: việc gác nằm ở hàm
  await settle();
  try {
    // Đếm lệnh ĐANG Ở TRÊN ĐƯỜNG truyền TRƯỚC khi nhả: thiếu việc gác thì có hai lệnh và chờ cả hai sẽ treo bộ test (đột biến phải đỏ sạch, không treo).
    assert.equal(w.server.heldWrites.length, 1, 'đúng MỘT lệnh trên đường truyền');
  } finally {
    while (w.server.heldWrites.length) w.server.releaseWrite();
  }
  await Promise.all([one, stale]);
  await settle();
  assert.equal(w.server.log.retry.length, 1, 'đúng một lệnh');
  assert.deepEqual([w.comp.running, w.rejections], [false, []]);
});

test('HKB-28d «Gỡ lô kẹt» ẩn ở bước Chọn / lô đã xong / khi chưa tải lại; khi đã mời thì thay «Thử lại» (làm luôn việc đó, gửi cả dòng Lỗi lẫn dòng chưa chạy); lô hết Đang chạy thì «Thử lại» hiện lại', async () => {
  const choose = await openBatch();
  assert.equal(choose.button(UNSTICK), undefined, 'bước Chọn');
  choose.choose(CLEAN);
  await choose.press(CONFIRM);
  assert.equal(choose.button(UNSTICK), undefined, 'lô đã xong');

  const w = await errorsAndRunning();
  assert.ok(w.button(RETRY) && !w.button(UNSTICK), 'chưa tải lại: chỉ «Thử lại» (đường gỡ cũ, decisions #21)');
  await w.press(RELOAD);                         // twin vẫn Đang chạy
  assert.ok(w.button(UNSTICK) && !w.button(RETRY), 'tải lại mà vẫn Đang chạy: nút gỡ thay «Thử lại»');
  const kept = w.comp.result;
  w.server.twin = { status: 2 };                 // lô 2 xong ở máy chủ
  await w.press(RELOAD);
  assert.deepEqual([w.button(UNSTICK), !!w.button(RETRY)], [undefined, true], 'hết Đang chạy: nút gỡ ẩn, «Thử lại» hiện lại');
  assert.notEqual(w.comp.result, kept);

  const v = await errorsAndRunning();            // bảng nhiều lô: lô 1 có dòng Lỗi, lô 2 «Đang chạy» với một dòng chưa chạy
  await v.press(RELOAD);
  await v.press(UNSTICK);
  assert.deepEqual(v.server.log.retry[0].items.map((x) => x.batchId).sort((x, y) => x - y), [1, 101], 'gửi cả dòng Lỗi (lô 1) lẫn dòng chưa chạy (lô 2) — máy chủ gỡ lô sẽ đòi giá trị đang hiện của cả hai');
  assert.deepEqual(codes(v.server.log.retry).length, 1);
});

test('HKB-29 máy chủ báo mã đã dùng cho NỘI DUNG khác (REQUEST_ID_CONFLICT): nói lý do (không «chưa rõ kết quả», không toast xanh, không đọc lại bảng), không gửi lại cùng mã; lần Xác nhận sau là mã MỚI và ghi được', async () => {
  const w = await openBatch();
  w.choose(CLEAN);
  w.server.lose = 'before';
  await w.press(CONFIRM);                        // lệnh không tới máy chủ: mã còn chờ, FE giữ nó cho cùng nội dung
  w.server.lose = null;
  const [x] = codes(w.server.log.batch);
  // Ở máy chủ mã x đã thuộc về một lô KHÁC (đích khác) — như mã bị dùng lại cho việc khác.
  w.server.batches.set(x, { root: x, batchId: 99, target: INSPECTED, expectedDate: w.server.systemDate, stopped: false, running: false, rows: [{ roomId: 101, itemNo: 1, result: 1, resultCode: null }] });
  w.snacks.length = 0;
  await w.press(CONFIRM);
  assert.deepEqual(codes(w.server.log.batch), [x, x], 'cùng nội dung ⇒ FE giữ mã đang chờ (lessons #22); máy chủ so thấy nội dung khác');
  assert.deepEqual(w.snacks, [{ kind: 'error', title: B('requestIdConflict') }], 'một câu lý do, không câu «chưa nhận được kết quả»');
  assert.deepEqual([w.comp.step, w.server.log.getBatch.length, w.rejections], ['choose', 0, []], 'giữ bước Chọn, không đọc lại bảng');
  assert.deepEqual(w.server.status(101, 103), [DIRTY, DIRTY], 'máy chủ không ghi gì');
  await w.press(CONFIRM);                        // mã đã khép ⇒ lần này là mã MỚI
  const [, , next] = codes(w.server.log.batch);
  assert.notEqual(next, x);
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN]);
  assert.deepEqual(w.snacks.at(-1), { kind: 'success', title: B('done') });
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8')).housekeeping.batch.requestIdConflict, lang);
});

test('HKB-29b mã Thử lại đã lưu cho lô gốc KHÁC ⇒ conflict cho «Thử lại»: nói lý do, mã sau là mã mới', async () => {
  const w = await twoErrors();
  const [x] = codes(w.server.log.retry);
  assert.equal(x, undefined);
  w.server.lose = 'before';
  await w.press(RETRY);                          // mã Thử lại còn chờ
  w.server.lose = null;
  const [held] = codes(w.server.log.retry);
  w.server.saved.set(held, 'lo-khac');           // ở máy chủ mã đó đã lưu cho lô gốc khác
  w.snacks.length = 0;
  await w.press(RETRY);
  assert.deepEqual(codes(w.server.log.retry), [held, held]);
  assert.deepEqual(w.snacks, [{ kind: 'error', title: B('requestIdConflict') }]);
  assert.deepEqual(w.server.status(101, 103), [DIRTY, DIRTY], 'dòng lỗi không chạy');
  await w.press(RETRY);
  assert.notEqual(codes(w.server.log.retry)[2], held, 'mã sau là mã mới');
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN]);
});

test('HKB-30 ExpectedDate = ngày hệ thống lúc MỞ hộp: bước Chọn HIỆN «Ngày hệ thống», lệnh gửi đúng ngày đó; đóng ngày giữa chừng ⇒ máy chủ chặn ERR-DAY (lô dừng, «Tiếp tục»), không ghi theo ngày mới', async () => {
  const w = await openBatch();
  assert.ok(w.words().includes(B('systemDate')), 'hộp phải có dòng «Ngày hệ thống» ở bước Chọn');   // bộ vẽ giả bỏ tham số của pipe translate, nên ngày đọc ở getter
  assert.equal(w.comp.systemDateText, '10/03/2026', 'dd/MM/yyyy, đúng ngày máy chủ trả lúc mở');
  w.server.systemDate = '2026-03-11';            // đóng ngày sau khi hộp mở
  w.choose(CLEAN);
  await w.press(CONFIRM);
  assert.equal(w.server.log.batch[0].expectedDate, '2026-03-10', 'gửi đúng ngày đang hiện trên hộp');
  assert.deepEqual(w.server.status(101, 103), [DIRTY, DIRTY], 'ngày đã đổi ⇒ máy chủ chặn ERR-DAY, không ghi');
  assert.equal(w.comp.result.batches[0].status, 4);
  assert.ok(w.button(RESUME), '«Tiếp tục» với ngày mới');
  await w.press(RESUME);
  assert.deepEqual(w.server.status(101, 103), [CLEAN, CLEAN]);
  const none = await openBatch([101, 103], { systemDate: null });
  assert.deepEqual([none.words().includes(B('systemDate')), none.comp.systemDateText], [false, ''], 'chưa có ngày hệ thống: không có dòng ngày (đã có câu «chưa có ngày hệ thống»)');
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8')).housekeeping.batch.systemDate, lang);
});
