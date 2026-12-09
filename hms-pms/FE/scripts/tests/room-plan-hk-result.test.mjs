// =============================================================================
// room-plan-hk-result.test.mjs — HỘP «KẾT QUẢ ĐẶT BUỒNG PHÒNG HÀNG LOẠT» (F-05-03 M3, ui-design mục 13): chạy LỚP THẬT (trang → lô → hộp → khối thân) trên máy chủ giả và vẽ mẫu HTML THẬT.
//   Nút được BẤM qua `(click)` của mẫu, khối thân dựng từ đúng đầu vào mà mẫu hộp truyền xuống — mẫu mất nối ⇒ ca đỏ.
//   Chạy: `node --test scripts/tests/room-plan-hk-result.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { DIR, clipboard, fire, mountResultBody, mountResultDialog, renderTemplate, room, rp, rxjs, world } from './_rp-harness.mjs';
import { realService, settle } from './_hk-batch-harness.mjs';

const DIRTY = 0; const CLEANING = 1; const CLEAN = 2; const INSPECTED = 3;
const R = (key) => `room-plan.hk.result.${key}`;

const resultClass = () => rp('parts/room-plan-hk-result.component').RoomPlanHkResultComponent;
const resultRefs = (w) => w.dialogs.filter((d) => d.component === resultClass());
const confirmRefs = (w) => w.dialogs.filter((d) => d.component !== resultClass() && d.data?.confirmLabel);

/** Tích phòng, bấm trạng thái ở thanh đáy, đồng ý hộp xác nhận. `between` chạy giữa lúc tích và lúc gửi (người khác sửa). */
function runBatch(w, ids, target = CLEAN, between = () => undefined) {
  for (const id of ids) w.picker.onSelectToggle(w.st.roomById(id));
  between();
  w.hk.onBatchTarget(target);
  w.dialogs.at(-1).closed.next({ confirmed: true });
}

/** Lô xong ⇒ dựng hộp kết quả THẬT. `wrap` được đổi dữ liệu mở hộp trước khi dựng. */
function openBox(w, ids, { target = CLEAN, between, wrap } = {}) {
  runBatch(w, ids, target, between);
  const ref = resultRefs(w).at(-1);
  assert.ok(ref, 'lô xong phải mở hộp kết quả');
  wrap?.(ref.data);
  return { ref, ...mountResultDialog(w.host, ref) };
}

/** Các phần tử THẬT SỰ được vẽ: mẫu hộp + mẫu khối thân (dựng từ đầu vào của `<app-hkr-body>`). */
function screen(w, box, opts) {
  const outer = renderTemplate('parts/room-plan-hk-result.component.html', box.comp);
  const slot = outer.find((e) => e.name === 'app-hkr-body');
  if (!slot) return outer;
  box.body = mountResultBody(slot.inputs, w.host, opts);
  return [...outer, ...renderTemplate('parts/hkr-body.component.html', box.body)];
}
const words = (els) => els.flatMap((e) => e.text).join(' | ');
const button = (els, key) => els.find((e) => e.name === 'g-button' && e.text.includes(key));
const press = (w, box, key) => {
  const b = button(screen(w, box), key);
  assert.ok(b, `không thấy nút ${key}`);
  fire(b, 'click');
};
const closeByHeader = (w, box) => screen(w, box).find((e) => e.name === 'g-dialog-header').inputs.close();
const floor = (...ids) => world({ rooms: ids.map((id) => room(id)) }).start();
/** 103 bị người khác đặt «Đã kiểm» sau khi tích ⇒ dòng ERR-STATE. */
const conflict = () => {
  const w = floor(101, 103);
  const box = openBox(w, [101, 103], { between: () => { w.server.byId(103).housekeepingStatus = INSPECTED; } });
  return { w, box };
};
/** Lô dừng vì đổi ngày sau dòng đầu: 101 xong, 102 + 103 chưa xử lý. */
const stopped = (wrap) => {
  const w = floor(101, 102, 103);
  w.server.stopAfter = 1;
  const box = openBox(w, [101, 102, 103], { wrap });
  w.server.stopAfter = null;
  w.server.systemDate = '2026-03-11';
  return { w, box };
};
const answerConfirm = (w, confirmed = true) => confirmRefs(w).at(-1).closed.next({ confirmed });
const spyRows = (kind, into) => (data) => {
  const real = data[kind];
  data[kind] = (...args) => real(...args).pipe(rxjs.tap((rows) => into.push(...(rows ?? []))));
};

// ── Lỗi của hộp cũ (mỗi ca đỏ trên mã trước khi sửa) ─────────────────────────

test('HKR-B1 dòng «người khác vừa đổi» cho thấy phòng ĐANG LÀ gì; «Thử lại» gửi đúng giá trị đã nhìn thấy', () => {
  const { w, box } = conflict();
  assert.match(words(screen(w, box)), /room-plan\.tile\.inspected/, 'phải thấy «Đã kiểm» trước khi bấm Thử lại');
  press(w, box, R('retry'));
  assert.deepEqual(w.server.log.retry[0].items, [{ batchId: 1, itemNo: 2, expectedHousekeepingStatus: INSPECTED }]);
  w.dispose();
});

test('HKR-B2 phòng ngừng sử dụng ghi đúng lý do «đã ngừng sử dụng», không ghi «ngoài tập cho thuê»', () => {
  const w = floor(101, 103);
  w.server.inactive.add(103);
  const shown = words(screen(w, openBox(w, [101, 103])));
  assert.match(shown, /room-plan\.hk\.result\.skip\.inactive/);
  assert.doesNotMatch(shown, /skip\.outOfSet/);
  w.dispose();
});

test('HKR-B3 thử lại được ⇒ «Trước đó» là giá trị VỪA BỊ THAY, không phải giá trị đầu lô', () => {
  const rows = [];
  const w = floor(101, 103);
  const box = openBox(w, [101, 103], { between: () => { w.server.byId(103).housekeepingStatus = INSPECTED; }, wrap: spyRows('retry', rows) });
  press(w, box, R('retry'));
  assert.deepEqual(rows.map((r) => [r.roomId, r.outcome, r.from, r.to]), [[103, 'done', INSPECTED, CLEAN]]);
  w.dispose();
});

test('HKR-B4a đóng hộp khi đang thử lại: lệnh ghi KHÔNG chết theo hộp — sơ đồ nhận kết quả, người dùng được báo', () => {
  const { w, box } = conflict();
  w.server.holdFollow = true;
  press(w, box, R('retry'));
  closeByHeader(w, box);
  assert.equal(box.closed.length, 1, 'đóng được khi đang chạy (UI-05-03-21)');
  assert.equal(w.snacks.at(-1).title, R('stillRunning'));
  const reads = w.server.log.getRooms.length;
  w.server.release();
  assert.equal(w.st.roomById(103).housekeepingStatus, CLEAN);
  assert.match(w.snacks.at(-1).title, /^room-plan\.hk\.result\.head\.done/, 'báo kết quả khi lệnh về');
  assert.ok(w.server.log.getRooms.length > reads, 'đọc lại sơ đồ SAU khi lệnh xong (lượt đọc lúc đóng hộp còn sớm)');
  w.dispose();
});

test('HKR-B4b mất phản hồi «Thử lại»: bấm lại giữ MỘT mã; lô KHÁC không dùng lại mã của lô này (lessons #22)', () => {
  const w = floor(101, 103, 104);
  const box = openBox(w, [101, 103], { between: () => { w.server.byId(103).housekeepingStatus = INSPECTED; } });
  w.server.holdFollow = true;
  press(w, box, R('retry'));
  w.server.lose = true;
  w.server.failGetBatch = true;   // đọc lại bảng cũng hỏng ⇒ bảng giữ nguyên, bấm lại được
  w.server.release();
  press(w, box, R('retry'));
  assert.equal(w.server.log.retry[1].requestId, w.server.log.retry[0].requestId, 'bấm lại sau khi mất phản hồi giữ mã');
  w.server.release();
  closeByHeader(w, box);
  w.server.holdFollow = false;
  w.server.lose = false;
  w.server.failGetBatch = false;
  const second = openBox(w, [104], { between: () => { w.server.byId(104).housekeepingStatus = CLEANING; } });
  press(w, second, R('retry'));
  assert.notEqual(w.server.log.retry.at(-1).requestId, w.server.log.retry[0].requestId);
  assert.equal(w.server.byId(104).housekeepingStatus, CLEAN, 'lô thứ hai phải chạy thật');
  w.dispose();
});

test('HKR-B5 «Tiếp tục» hỏng: hiện câu máy chủ trước; mất kết nối thì báo «Không tiếp tục được», không báo «Không thử lại được»', () => {
  const { w, box } = stopped();
  w.server.refuse = { code: 'BATCH_RUNNING', message: 'Lô đang được xử lý ở một yêu cầu khác.' };
  press(w, box, R('resume'));
  answerConfirm(w);
  assert.equal(w.snacks.at(-1).title, 'Lô đang được xử lý ở một yêu cầu khác.');
  w.server.refuse = null;
  w.server.lose = true;
  press(w, box, R('resume'));
  answerConfirm(w);
  assert.equal(w.snacks.at(-1).title, R('resumeFailed'), 'câu kỹ thuật của HTTP không được hiện');
  w.dispose();
});

test('HKR-B6a hộp xác nhận «Tiếp tục» nêu ngày CŨ → MỚI và số phòng (R-05-03-21); gửi đúng ngày mới', () => {
  const { w, box } = stopped();
  press(w, box, R('resume'));
  const { message } = confirmRefs(w).at(-1).data;
  assert.match(message, /"from":"10\/03\/2026"/);
  assert.match(message, /"to":"11\/03\/2026"/);
  assert.match(message, /"n":2/);
  answerConfirm(w);
  assert.equal(w.server.log.resume[0].expectedDate, '2026-03-11');
  w.dispose();
});

test('HKR-B6b «đang chạy tiếp» chỉ bật SAU khi người dùng đồng ý; huỷ thì không gửi', () => {
  const { w, box } = stopped();
  w.server.holdFollow = true;
  press(w, box, R('resume'));
  assert.ok(!button(screen(w, box), R('resume')).inputs.loading, 'đang hỏi thì chưa chạy');
  assert.ok(!screen(w, box).some((e) => e.name === 'mat-progress-bar'));
  answerConfirm(w, false);
  assert.equal(w.server.log.resume.length, 0);
  press(w, box, R('resume'));
  answerConfirm(w);
  const running = screen(w, box);
  assert.equal(button(running, R('resume')).inputs.loading, true);
  assert.equal(running.find((e) => e.name === 'mat-progress-bar')?.attrs.mode, 'indeterminate');
  w.dispose();
});

test('HKR-B7 thanh đáy khi lô đang chạy không ghi số kiểu «0/n» (một yêu cầu, không có tiến độ)', () => {
  for (const lang of ['vi', 'en']) {
    const text = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['room-plan'].hk.running;
    assert.doesNotMatch(text, /\{\{\s*done\s*\}\}|\//, `${lang}: ${text}`);
  }
});

test('HKR-B8 đổi khách sạn / tài khoản ⇒ hộp đóng; làm mới cùng khách sạn thì giữ (lessons #25, A-145)', () => {
  const same = conflict();
  same.w.host.roleContext.changed$.next({ kind: 'account' });
  assert.equal(same.box.closed.length, 0);
  same.w.dispose();
  for (const change of [(r) => { r.currentDepartment = 8; }, (r) => { r.accountInfo = { id: 2 }; }]) {
    const { w, box } = conflict();
    change(w.host.roleContext);
    w.host.roleContext.changed$.next({ kind: 'account' });
    assert.equal(box.closed.length, 1);
    w.dispose();
  }
});

test('HKR-B9 lô đang chạy thì đổi khách sạn: kết quả về muộn KHÔNG mở hộp, không đụng lựa chọn / dữ liệu của khách sạn mới', () => {
  const w = floor(101, 102);
  w.server.holdBatch = new rxjs.Subject();
  runBatch(w, [101]);
  const sent = w.server.log.batch[0];
  w.host.roleContext.currentDepartment = 8;
  w.loader.reset();
  w.st.context = { systemDate: '2026-03-10', zones: [], floors: [], pageSize: 50, maxRoomsPerReservation: 5 };
  w.loader.load(true, false, false);
  w.picker.onSelectToggle(w.st.roomById(102));
  w.server.holdBatch.next({
    status: true,
    data: { requestId: sent.requestId, resultCode: 'OK', batches: [], items: [{ roomId: 101, roomCode: '101', batchId: 1, itemNo: 1, result: 1, resultCode: 'OK', currentStatus: CLEAN }] },
  });
  assert.equal(resultRefs(w).length, 0);
  assert.equal(w.st.roomById(101).housekeepingStatus, DIRTY);
  assert.deepEqual(w.st.pickedRooms().map((r) => r.id), [102]);
  w.dispose();
});

test('HKR-B10 hộp «Đặt n phòng sang X?» còn mở mà đổi khách sạn ⇒ đồng ý cũng không gửi lô', () => {
  const w = floor(101);
  w.picker.onSelectToggle(w.st.roomById(101));
  w.hk.onBatchTarget(CLEAN);
  w.host.roleContext.currentDepartment = 8;
  w.dialogs.at(-1).closed.next({ confirmed: true });
  assert.equal(w.server.log.batch.length, 0);
  w.dispose();
});

test('HKR-B11 phòng không còn (máy chủ: Bỏ qua + NOT_FOUND) không được ghi «Không có thay đổi»; vẫn có mã phòng, cột «Đang là» trống', () => {
  const w = floor(101, 103);
  const box = openBox(w, [101, 103], { between: () => { w.server.gone.add(103); } });
  const shown = screen(w, box);
  assert.doesNotMatch(words(shown), /skip\.noChange/);
  assert.match(words(shown), /room-plan\.hk\.result\.err\.NOT_FOUND/);
  assert.match(words(shown), /(^|\| )103( \||$)/);
  assert.match(words(shown), /(^|\| )—( \||$)/);
  w.dispose();
});

// ── Hộp theo bản đã duyệt (UI-05-03-17…23) ───────────────────────────────────

/** Một lô lẫn: 101 xong, 102 đã đúng sẵn, 103 người khác đổi, 104 ngừng sử dụng. */
const mixed = () => {
  const w = world({ rooms: [room(101), room(102, { housekeepingStatus: CLEAN, displayStatus: 6 }), room(103), room(104)] }).start();
  w.server.inactive.add(104);
  const box = openBox(w, [101, 102, 103, 104], { between: () => { w.server.byId(103).housekeepingStatus = INSPECTED; } });
  return { w, box };
};
const codes = (els) => els.filter((e) => e.cls.includes('hkr__code')).map((e) => e.text[0]);

test('HKR-D1 phòng chưa đổi lên đầu (lỗi → chưa xử lý → ngừng sử dụng → đã đúng → đã xử lý); kết luận đỏ, báo «Thử lại» sẽ đè', () => {
  const { w, box } = mixed();
  const els = screen(w, box);
  assert.deepEqual(codes(els), ['103', '104', '102', '101']);
  const slot = els.find((e) => e.name === 'app-hkr-body');
  assert.deepEqual([slot.inputs.target, slot.inputs.busy, slot.inputs.rows.length], [CLEAN, '', 4], 'mẫu hộp truyền đủ ba đầu vào cho thân');
  assert.equal(els.find((e) => String(e.inputs.class).includes('hkr__verdict')).inputs.class, 'g-note hkr__verdict g-note--error');
  assert.match(words(els), /room-plan\.hk\.result\.head\.notChanged \| room-plan\.hk\.result\.hint\.overwrite/);
  w.dispose();
});

test('HKR-D2 còn việc thì «Thử lại» là nút chính, «Đóng» phụ, có «Sao chép danh sách lỗi»; xong hết thì chỉ còn «Đóng» chính', () => {
  const { w, box } = mixed();
  let els = screen(w, box);
  const footer = () => els.filter((e) => e.name === 'g-button' && e.attrs.size !== 'sm').map((e) => [e.text[0], 'raised' in e.attrs, e.attrs.type ?? 'filled']);
  assert.deepEqual(footer(), [[R('copy'), false, 'text'], ['room-plan.close', false, 'text'], [R('retry'), true, 'filled']]);
  press(w, box, R('retry'));
  els = screen(w, box);
  assert.deepEqual(footer(), [['room-plan.close', true, 'filled']]);
  assert.match(words(els), /room-plan\.hk\.result\.head\.notChanged/, 'phòng ngừng sử dụng vẫn là chưa đổi');
  fire(button(els, 'room-plan.close'), 'click');
  assert.equal(box.closed.length, 1);
  assert.ok(!w.snacks.some((s) => s.title === R('stillRunning')), 'không đang chạy thì đóng không báo gì');
  w.dispose();
});

test('HKR-D3 đang thử lại: giữ bảng, dòng lỗi ghi «Đang gửi lại…», thanh chờ không số, nút chính quay, «Đóng» vẫn bấm được', () => {
  const { w, box } = mixed();
  w.server.holdFollow = true;
  press(w, box, R('retry'));
  const els = screen(w, box);
  assert.deepEqual(codes(els), ['103', '104', '102', '101']);
  assert.match(words(els), /room-plan\.hk\.result\.sending/);
  assert.match(words(els), /room-plan\.hk\.result\.head\.retrying \| room-plan\.hk\.result\.hint\.keepRunning/);
  assert.equal(els.find((e) => e.name === 'mat-progress-bar').attrs.mode, 'indeterminate');
  assert.equal(button(els, R('retry')).inputs.loading, true);
  assert.equal(button(els, R('retry')).inputs.disabled, true);
  assert.ok(!button(els, 'room-plan.close').inputs.disabled);
  press(w, box, R('retry'));
  assert.equal(w.server.log.retry.length, 1, 'bấm đúp không gửi lần hai');
  w.server.release();
  assert.doesNotMatch(words(screen(w, box)), /room-plan\.hk\.result\.sending/);
  assert.equal(box.closed.length, 0);
  w.dispose();
});

test('HKR-D4 đóng khi đang chạy: thanh đáy khoá năm nút (không mở lô chồng), vẫn tích phòng được; lệnh xong thì mở khoá và kể phòng chưa đổi', () => {
  const w = floor(101, 103, 104);
  const box = openBox(w, [101, 103], { between: () => { w.server.byId(103).housekeepingStatus = INSPECTED; } });
  w.server.holdFollow = true;
  press(w, box, R('retry'));
  closeByHeader(w, box);
  w.picker.onSelectToggle(w.st.roomById(104));
  w.st.pageState = 'ready';
  const bar = () => renderTemplate('room-plan.component.html', { st: w.st, hk: w.hk, hkAllowed: true, picker: w.picker, roleKey: {}, hasRole: () => true });
  const targets = (els) => els.filter((e) => e.name === 'g-button' && e.outputs.click === 'hk.onBatchTarget(v)');
  let els = bar();
  assert.equal(targets(els).length, 5);
  assert.ok(targets(els).every((b) => b.inputs.disabled === true));
  assert.match(words(els), /room-plan\.hk\.running/);
  fire(targets(els)[0], 'click');
  assert.equal(w.server.log.batch.length, 1);
  assert.equal(w.dialogs.filter((d) => d.data?.confirmLabel).length, 1, 'không hỏi lô mới khi lệnh cũ còn chạy');
  w.server.byId(103).housekeepingStatus = DIRTY;
  w.server.release();
  assert.match(w.snacks.at(-1).title, /^room-plan\.hk\.result\.head\.notChanged/);
  assert.equal(w.snacks.at(-1).kind, 'error');
  assert.match(w.snacks.at(-1).description, /^room-plan\.hk\.result\.leftRooms \{"rooms":"103"\}/);
  els = bar();
  assert.ok(targets(els).every((b) => b.inputs.disabled === false));
  assert.doesNotMatch(words(els), /room-plan\.hk\.running/);
  w.dispose();
});

test('HKR-D5 đóng khi đang chạy rồi lệnh hỏng: báo câu máy chủ, không có thì báo chung; thanh đáy mở khoá', () => {
  for (const [setup, expected] of [[(s) => { s.refuse = { code: 'BATCH_RUNNING', message: 'Lô đang chạy ở yêu cầu khác.' }; }, 'Lô đang chạy ở yêu cầu khác.'], [(s) => { s.lose = true; }, R('retryFailed')]]) {
    const { w, box } = conflict();
    w.server.holdFollow = true;
    press(w, box, R('retry'));
    closeByHeader(w, box);
    setup(w.server);
    w.server.release();
    assert.equal(w.snacks.at(-1).title, expected);
    assert.equal(w.st.resending, null);
    w.dispose();
  }
});

test('HKR-D6 lệnh gửi lại về SAU khi đổi khách sạn: hộp đã đóng, không đụng dữ liệu, không báo; mã đã khép', () => {
  const { w, box } = conflict();
  w.server.holdFollow = true;
  press(w, box, R('retry'));
  w.host.roleContext.currentDepartment = 8;
  w.loader.reset();
  w.host.roleContext.changed$.next({ kind: 'account' });
  assert.equal(box.closed.length, 1);
  const applied = [];
  w.st.hkApply = (...args) => applied.push(args);
  const said = w.snacks.length;
  w.server.release();
  assert.deepEqual([applied.length, w.snacks.length, w.st.resending, resultRefs(w).length], [0, said, null, 1]);
  w.dispose();
});

test('HKR-D7 mất phản hồi «Thử lại» rồi bấm lại ⇒ máy chủ trả kết quả cũ (ERR-DUP), không ghi lần hai; phòng đã đổi sau đó không được ghi «Đã xử lý»', () => {
  const { w, box } = conflict();
  w.server.lose = true;
  w.server.failGetBatch = true;
  press(w, box, R('retry'));
  assert.equal(w.snacks.at(-1).title, R('retryFailed'));
  w.server.lose = false;
  w.server.byId(103).housekeepingStatus = DIRTY;
  press(w, box, R('retry'));
  assert.equal(w.server.byId(103).housekeepingStatus, DIRTY, 'phát lại không ghi thêm');
  assert.equal(w.server.log.retry[1].requestId, w.server.log.retry[0].requestId);
  assert.deepEqual([boxRows(box), w.st.roomById(103).housekeepingStatus], [[['101', 'done'], ['103', 'changed']], DIRTY]);
  const said = words(screen(w, box));
  assert.ok(said.includes(R('hint.changedSince')) && !said.includes(R('head.done')), 'phòng đã đổi sau đó thì không được nói đã đổi xong');
  w.dispose();
});

test('HKR-D8 «Tiếp tục»: chạy đúng phòng chưa xử lý với giá trị đang hiện; xong thì bảng đổi đúng dòng, sơ đồ nhận kết quả', () => {
  const { w, box } = stopped();
  let els = screen(w, box);
  assert.equal(button(els, R('retry')), undefined, 'còn phòng chưa xử lý thì chỉ «Tiếp tục»');
  assert.match(words(els), /room-plan\.hk\.result\.head\.dayStopped/);
  press(w, box, R('resume'));
  press(w, box, R('resume'));
  assert.equal(confirmRefs(w).length, 2, 'một hộp lúc đầu + MỘT hộp tiếp tục (bấm đúp không hỏi hai lần)');
  answerConfirm(w);
  assert.deepEqual(w.server.log.resume[0].items, [{ batchId: 1, itemNo: 2, expectedHousekeepingStatus: DIRTY }, { batchId: 1, itemNo: 3, expectedHousekeepingStatus: DIRTY }]);
  assert.deepEqual([102, 103].map((id) => w.st.roomById(id).housekeepingStatus), [CLEAN, CLEAN]);
  els = screen(w, box);
  assert.match(words(els), /room-plan\.hk\.result\.head\.done/);
  assert.equal(button(els, R('resume')), undefined);
  w.dispose();
});

test('HKR-D9 đổi khách sạn khi hộp xác nhận «Tiếp tục» đang mở ⇒ đóng cả hai hộp, không gửi', () => {
  const { w, box } = stopped();
  press(w, box, R('resume'));
  const ask = confirmRefs(w).at(-1);
  let askClosed = 0;
  ask.closed.subscribe(() => { askClosed++; });
  w.host.roleContext.currentDepartment = 8;
  w.host.roleContext.changed$.next({ kind: 'account' });
  assert.deepEqual([askClosed, box.closed.length, w.server.log.resume.length], [1, 1, 0]);
  w.dispose();
});

test('HKR-D10 «Sao chép danh sách lỗi»: mỗi phòng lỗi / chưa xử lý một dòng; trình duyệt chặn thì báo', async () => {
  const { w, box } = stopped();
  clipboard.texts.length = 0;
  press(w, box, R('copy'));
  await Promise.resolve(); await Promise.resolve();
  assert.equal(clipboard.texts[0].split('\n').length, 2);
  assert.match(clipboard.texts[0], /^room-plan\.hk\.result\.copyLine \{"room":"102","reason":"room-plan\.hk\.result\.err\.ERR-DAY","code":"ERR-DAY"\}/);
  assert.match(w.snacks.at(-1).title, /^room-plan\.hk\.result\.copied \{"n":2\}/);
  clipboard.ok = false;
  press(w, box, R('copy'));
  await Promise.resolve(); await Promise.resolve();
  clipboard.ok = true;
  assert.equal(w.snacks.at(-1).title, R('copyFailed'));
  w.dispose();
});

test('HKR-D11 quá 100 phòng thì phân trang bằng nút «Trước / Sau» của mẫu; ≤ 100 không có thanh trang', () => {
  const ids = Array.from({ length: 130 }, (_, i) => 1000 + i);
  // Lưới nạp tối đa 50 phòng mỗi tầng ⇒ trải 130 phòng ra ba tầng.
  const w = world({ rooms: ids.map((id, i) => room(id, { floorId: 1 + Math.floor(i / 44) })) }).start();
  const box = openBox(w, ids);
  const first = screen(w, box);
  const body = box.body;
  const again = () => renderTemplate('parts/hkr-body.component.html', body);
  assert.equal(codes(first).length, 100);
  assert.equal(button(first, R('prev')).inputs.disabled, true);
  fire(button(first, R('next')), 'click');
  assert.equal(codes(again()).length, 30);
  assert.equal(button(again(), R('next')).inputs.disabled, true);
  fire(button(again(), R('prev')), 'click');
  assert.equal(codes(again()).length, 100);
  w.dispose();
  const small = mixed();
  assert.equal(button(screen(small.w, small.box), R('next')), undefined);
  small.w.dispose();
});

test('HKR-D12 màn hẹp: gộp «Đang là» vào cột «Kết quả»', () => {
  const { w, box } = conflict();
  screen(w, box, { narrow: true });
  assert.deepEqual(box.body.columns().map((c) => c.key), ['code', 'result']);
  screen(w, box);
  assert.deepEqual(box.body.columns().map((c) => c.key), ['code', 'now', 'result']);
  w.dispose();
});

test('HKR-D13 câu kết luận: không phòng nào cần đổi · chỉ còn phòng ngừng sử dụng / không còn · đã đổi xong', () => {
  const { hkrCounts, hkrLeft, hkrVerdict } = rp('parts/hkr-view.util');
  const row = (outcome, skipReason = '', errorCode = '') => ({ roomId: 1, code: '1', outcome, skipReason, errorCode, from: 0, to: 0 });
  const of = (...rows) => hkrVerdict(hkrCounts(rows), '', 'Sạch');
  assert.deepEqual([of(row('skipped', 'noChange')).title.key, of(row('skipped', 'noChange')).tone], [R('head.nothing'), 'success']);
  const locked = of(row('done'), row('skipped', 'outOfSet'), row('skipped', 'notFound'));
  assert.deepEqual([locked.title.key, locked.title.params.n, locked.hints.map((h) => h.key)], [R('head.notChanged'), 2, [R('hint.inactive'), R('hint.missing')]]);
  const done = of(row('done'), row('skipped', 'noChange'));
  assert.deepEqual([done.title.key, done.title.params.n, done.hints[0].params.n], [R('head.done'), 1, 1]);
  assert.deepEqual(hkrLeft([row('done'), row('skipped', 'noChange'), { ...row('skipped', 'notFound'), code: '9' }]), ['9']);
});

test('HKR-D14 i18n: mọi khoá của hộp kết quả có ở vi + en', () => {
  const sources = ['parts/hkr-body.component.ts', 'parts/hkr-body.component.html', 'parts/hkr-view.util.ts', 'parts/room-plan-hk-result.component.ts', 'parts/room-plan-hk-result.component.html', 'room-plan.hk-result.ts']
    .map((f) => readFileSync(join(DIR, ...f.split('/')), 'utf8')).join('\n');
  const full = [...sources.matchAll(/'(room-plan\.[A-Za-z0-9.\-]+[A-Za-z0-9])'/g)].map((m) => m[1]);
  const short = [...sources.matchAll(/\bk\('([A-Za-z0-9.]+[A-Za-z0-9])'/g)].map((m) => `room-plan.hk.result.${m[1]}`);
  const dynamic = ['done', 'skipped', 'error', 'pending', 'skip.inactive', 'skip.noChange', 'head.retrying', 'head.resuming', 'err.ERR-BUSY', 'err.ERR-ROW', 'err.ERR-STATE', 'err.ERR-DAY', 'err.NOT_FOUND'].map((k) => `room-plan.hk.result.${k}`);
  for (const lang of ['vi', 'en']) {
    const json = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
    const missing = [...new Set([...full, ...short, ...dynamic])].filter((k) => typeof k.split('.').reduce((o, p) => o?.[p], json) !== 'string');
    assert.deepEqual(missing, [], `${lang}: khoá thiếu`);
    for (const gone of ['colDetail', 'skip.outOfSet']) assert.equal(gone.split('.').reduce((o, p) => o?.[p], json['room-plan'].hk.result), undefined, `${lang}: khoá hết dùng ${gone}`);
  }
});

// ── RequestId của lô (rà độc lập) ────────────────────────────────────────────

const confirmAgain = (w, target = CLEAN) => { w.hk.onBatchTarget(target); answerConfirm(w); };
const codesSent = (w) => w.server.log.batch.map((b) => b.requestId);
const statusOf = (w, ...ids) => ids.map((id) => w.server.byId(id).housekeepingStatus);
const boxRows = (box) => box.comp.rows.map((r) => [r.code, r.outcome]);
const lastBox = (w) => { const ref = resultRefs(w).at(-1); return { ref, ...mountResultDialog(w.host, ref) }; };
const lostBatch = (w, ids, target = CLEAN) => { w.server.lose = true; runBatch(w, ids, target); w.server.lose = false; };

test('HKR-R1 lô dừng vì đổi ngày rồi làm lô KHÁC: mã mới, phòng mới được ghi đúng đích mới, hộp không kể phòng cũ', () => {
  const w = floor(101, 102, 103, 104);
  w.server.stopAfter = 1;
  closeByHeader(w, openBox(w, [101, 102]));
  w.server.stopAfter = null;
  w.server.systemDate = '2026-03-11';
  w.loader.refreshContext?.();
  const box = openBox(w, [103, 104], { target: INSPECTED });
  const [a, b] = codesSent(w);
  assert.notEqual(a, b, 'lô đã nhận bảng kết quả thì mã phải khép');
  assert.deepEqual(boxRows(box), [['103', 'done'], ['104', 'done']]);
  assert.equal(box.ref.data.target, INSPECTED);
  assert.deepEqual(statusOf(w, 102, 103, 104), [DIRTY, INSPECTED, INSPECTED]);
  w.dispose();
});

test('HKR-R1b lô dừng giữa chừng đã khép mã: gửi lại ĐÚNG nội dung cũ là lô mới, phòng đã bẩn lại được ghi thật', () => {
  const w = floor(101, 103);
  w.server.stopAfter = 1;
  closeByHeader(w, openBox(w, [101, 103]));
  w.server.stopAfter = null;
  w.server.byId(101).housekeepingStatus = DIRTY;
  w.loader.refreshSilently();
  const box = openBox(w, [101, 103]);
  const [a, b] = codesSent(w);
  assert.notEqual(a, b);
  assert.deepEqual([statusOf(w, 101, 103), boxRows(box)], [[CLEAN, CLEAN], [['101', 'done'], ['103', 'done']]]);
  w.dispose();
});

test('HKR-R7 «Thử lại» mất phản hồi, bảng đọc lại đã khác ⇒ lần bấm sau là mã MỚI, phòng được ghi thật', () => {
  const { w, box } = conflict();
  w.server.byId(103).housekeepingStatus = DIRTY;   // đổi tiếp sau khi bảng đã hiện
  w.server.lose = true;
  press(w, box, R('retry'));                       // máy chủ từ chối dòng (khác giá trị đã thấy), phản hồi mất
  w.server.lose = false;
  press(w, box, R('retry'));
  const [a, b] = w.server.log.retry.map((x) => x.requestId);
  assert.notEqual(a, b, 'giá trị đã thấy khác là ý định khác');
  assert.deepEqual([statusOf(w, 103), boxRows(box)], [[CLEAN], [['101', 'done'], ['103', 'done']]]);
  w.dispose();
});

test('HKR-R2 mất phản hồi rồi đổi lựa chọn và đích: mã KHÁC, phòng mới được ghi thật, bảng chỉ nói phòng vừa gửi', () => {
  const w = floor(101, 103);
  lostBatch(w, [101]);
  w.picker.onSelectToggle(w.st.roomById(101));   // bỏ tích 101
  const box = openBox(w, [103], { target: INSPECTED });
  const [a, b] = codesSent(w);
  assert.notEqual(a, b, 'nội dung khác là ý định khác');
  assert.deepEqual(statusOf(w, 101, 103), [CLEAN, INSPECTED]);
  assert.deepEqual(boxRows(box), [['103', 'done']]);
  w.dispose();
});

test('HKR-R3 hai lô liên tiếp cùng phòng cùng đích dùng hai mã, lô sau ghi thật', () => {
  const w = floor(101);
  closeByHeader(w, openBox(w, [101]));
  w.server.byId(101).housekeepingStatus = DIRTY;
  w.loader.refreshSilently();
  const box = openBox(w, [101]);
  const [a, b] = codesSent(w);
  assert.notEqual(a, b);
  assert.deepEqual([statusOf(w, 101), boxRows(box)], [[CLEAN], [['101', 'done']]]);
  w.dispose();
});

test('HKR-R4 mất phản hồi rồi bấm lại ĐÚNG lựa chọn đó: giữ MỘT mã, máy chủ phát lại, không chạy lô thứ hai', () => {
  const w = floor(101, 103);
  lostBatch(w, [101, 103]);
  confirmAgain(w);
  const [a, b] = codesSent(w);
  assert.equal(a, b, 'lessons #22: chưa rõ kết quả thì giữ mã');
  assert.equal(w.server.batches.size, 1);
  assert.deepEqual(boxRows(lastBox(w)), [['101', 'done'], ['103', 'done']]);
  w.dispose();
});

test('HKR-R5 bảng phát lại (ERR-DUP) đã cũ: KHÔNG tự gửi, không ghi đè phòng vừa trả; hộp nói phòng đã đổi sau đó; mã khép, bỏ chọn, lần bấm sau là mã mới', () => {
  const w = floor(101, 102);
  lostBatch(w, [101, 102]);
  w.server.byId(101).housekeepingStatus = DIRTY;   // trả phòng sau lô cũ, lưới chưa đọc lại
  const reads = w.server.log.getRooms.length;
  confirmAgain(w);
  assert.equal(w.server.log.batch.length, 2, 'không tự gửi lần thứ ba');
  const [a, b] = codesSent(w);
  assert.equal(a, b);
  assert.deepEqual(statusOf(w, 101, 102), [DIRTY, CLEAN]);
  const box = lastBox(w);
  assert.deepEqual(boxRows(box), [['101', 'changed'], ['102', 'done']]);
  assert.equal(box.comp.rows[0].to, DIRTY, '«Đang là» theo giá trị máy chủ');
  const { hkrCounts, hkrVerdict } = rp('parts/hkr-view.util');
  const verdict = hkrVerdict(hkrCounts(box.comp.rows), '', 'x');
  assert.deepEqual([verdict.tone, verdict.title.params.n, verdict.hints.map((h) => [h.key, h.params?.n])], ['warn', 1, [[R('hint.changedSince'), 1]]]);
  const shown = screen(w, box);
  assert.match(words(shown), /room-plan\.hk\.result\.hint\.changedSince/);
  assert.match(words(shown), /room-plan\.hk\.result\.changed/);
  assert.match(words(shown), /room-plan.hk.result.totalChanged/);
  assert.equal(button(shown, R('retry')), undefined);
  assert.deepEqual([w.st.roomById(101).housekeepingStatus, w.st.selected.size], [DIRTY, 0]);
  assert.ok(w.server.log.getRooms.length > reads, 'phải đọc lại lưới');
  closeByHeader(w, box);
  openBox(w, [101]);
  const last = w.server.log.batch.at(-1);
  assert.notEqual(last.requestId, a);
  assert.equal(last.items[0].expectedHousekeepingStatus, DIRTY);
  assert.deepEqual(statusOf(w, 101), [CLEAN]);
  w.dispose();
});

test('HKR-R5b lô dừng giữa chừng mất phản hồi, bấm lại dùng lại lô cũ: phòng đã đổi sau đó không được ghi «Đã xử lý»', () => {
  const w = floor(101, 103);
  w.server.stopAfter = 1;
  lostBatch(w, [101, 103]);
  w.server.stopAfter = null;
  w.server.byId(101).housekeepingStatus = DIRTY;
  confirmAgain(w);
  assert.deepEqual([boxRows(lastBox(w)), statusOf(w, 101)], [[['101', 'changed'], ['103', 'pending']], [DIRTY]]);
  const { hkrCounts, hkrVerdict } = rp('parts/hkr-view.util');
  const verdict = hkrVerdict(hkrCounts(lastBox(w).comp.rows), '', 'x');
  assert.deepEqual([verdict.title.params.n, verdict.hints.at(-1).key], [2, R('hint.changedSince')]);
  w.dispose();
});

test('HKR-R6 đích hiện ở hộp lấy từ bảng máy chủ trả (batches[].targetStatus), không từ nút vừa bấm', () => {
  const w = floor(101);
  const real = w.server.housekeeping.batchUpdate;
  w.server.housekeeping.batchUpdate = (b) => real(b).pipe(rxjs.map((res) => ({ ...res, data: { ...res.data, batches: [{ ...res.data.batches[0], targetStatus: INSPECTED }] } })));
  assert.equal(openBox(w, [101]).ref.data.target, INSPECTED);
  w.dispose();
});

test('HKR-M3 lô mất phản hồi: nói «chưa nhận được kết quả» (không khẳng định chưa phòng nào đổi) và đọc lại lưới', () => {
  const w = floor(101);
  const reads = w.server.log.getRooms.length;
  lostBatch(w, [101]);
  assert.equal(w.snacks.at(-1).title, 'room-plan.hk.batchNoResult');
  assert.ok(w.server.log.getRooms.length > reads, 'phải đọc lại lưới');
  assert.equal(w.st.roomById(101).housekeepingStatus, CLEAN);
  assert.equal(w.st.batch, null);
  for (const lang of ['vi', 'en']) {
    const hk = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['room-plan'].hk;
    for (const key of ['batchFailed', 'batchNoResult']) assert.doesNotMatch(hk[key] ?? 'chưa phòng nào đổi', /chưa phòng nào đổi|no room changed/i, `${lang} ${key}`);
  }
  w.dispose();
});

test('HKR-M3b «Thử lại» mất phản hồi: đọc lại bảng bằng GetBatch, nói chưa nhận được kết quả; bảng và sơ đồ theo máy chủ', () => {
  const { w, box } = conflict();
  w.server.lose = true;
  press(w, box, R('retry'));
  assert.equal(w.server.log.getBatch.length, 1);
  assert.equal(w.snacks.at(-1).title, R('retryFailed'));
  assert.deepEqual(boxRows(box), [['101', 'done'], ['103', 'done']]);
  assert.equal(w.st.roomById(103).housekeepingStatus, CLEAN);
  w.dispose();
});

test('HKR-M5 dòng «Đã xử lý» cho thấy phòng ĐANG LÀ gì lúc đọc, không phải đích của lô', () => {
  const w = floor(101);
  const real = w.server.housekeeping.batchUpdate;
  w.server.housekeeping.batchUpdate = (b) => real(b).pipe(rxjs.map((res) => ({ ...res, data: { ...res.data, items: res.data.items.map((x) => ({ ...x, currentStatus: INSPECTED })) } })));
  const box = openBox(w, [101]);
  assert.equal(box.comp.rows[0].to, INSPECTED);
  assert.match(words(screen(w, box)), /room-plan\.tile\.inspected/);
  w.dispose();
});

test('HKR-M6 phản hồi về trong lúc hộp đang đóng (chưa hết hiệu ứng) vẫn phải báo kết quả', () => {
  const { w, box } = conflict();
  w.server.holdFollow = true;
  press(w, box, R('retry'));
  box.ref.holdClose = true;
  closeByHeader(w, box);
  w.server.release();
  assert.match(w.snacks.at(-1).title, /^room-plan\.hk\.result\.head\./);
  box.ref.finishClose();
  w.dispose();
});

/** Dòng 103 của lô đã được xử lý ở NƠI KHÁC. */
const doneElsewhere = (w) => {
  const row = [...w.server.batches.values()][0].rows[1];
  Object.assign(row, { result: 1, resultCode: 'OK' });
  w.server.byId(103).housekeepingStatus = CLEAN;
};

for (const code of ['BATCH_STATE_INVALID', 'BATCH_RUNNING', 'ITEMS_INCOMPLETE']) {
  test(`HKR-M7 máy chủ từ chối ${code} ⇒ đọc lại bảng bằng GetBatch, giữ câu máy chủ`, () => {
    const { w, box } = conflict();
    doneElsewhere(w);
    w.server.refuse = { code, message: `câu của máy chủ ${code}` };
    press(w, box, R('retry'));
    assert.equal(w.server.log.getBatch.length, 1);
    assert.equal(w.snacks.at(-1).title, `câu của máy chủ ${code}`);
    assert.deepEqual(boxRows(box), [['101', 'done'], ['103', 'done']]);
    assert.equal(button(screen(w, box), R('retry')), undefined);
    assert.equal(w.st.roomById(103).housekeepingStatus, CLEAN);
    w.dispose();
  });
}

test('HKR-M7b lô đang chạy ở yêu cầu khác: dòng chưa có kết quả giữ như đang hiện, không bị ghi «Chưa xử lý (ERR-DAY)»', () => {
  const { w, box } = conflict();
  Object.assign([...w.server.batches.values()][0].rows[1], { result: 0, resultCode: null });
  w.server.refuse = { code: 'BATCH_RUNNING', message: 'Lô đang chạy ở yêu cầu khác.' };
  press(w, box, R('retry'));
  assert.deepEqual(box.comp.rows.map((r) => [r.outcome, r.errorCode]), [['done', ''], ['error', 'ERR-STATE']]);
  w.dispose();
});

test('HKR-M8 lô dừng ERR-DAY ⇒ đọc lại ngữ cảnh: lô sau gửi đúng ngày hệ thống mới (R-05-03-16)', () => {
  const w = floor(101, 103);
  w.server.systemDate = '2026-03-11';   // ngày đổi sau khi trang đã nạp
  closeByHeader(w, openBox(w, [101]));
  const box = openBox(w, [103]);
  assert.equal(w.server.log.batch[1].expectedDate, '2026-03-11');
  assert.deepEqual(boxRows(box), [['103', 'done']]);
  w.dispose();
});

test('HKR-M8b «Thử lại» dừng vì đổi ngày, hoặc «Tiếp tục» bị từ chối ERR-DAY ⇒ cũng đọc lại ngữ cảnh', () => {
  const retry = conflict();
  retry.w.server.stopAfter = 0;
  let before = retry.w.server.log.planContext;
  press(retry.w, retry.box, R('retry'));
  assert.equal(retry.w.server.log.planContext, before + 1);
  retry.w.dispose();
  const { w, box } = stopped();
  press(w, box, R('resume'));
  w.server.systemDate = '2026-03-12';   // ngày lại đổi khi hộp xác nhận đang mở
  before = w.server.log.planContext;
  answerConfirm(w);
  assert.equal(w.server.log.planContext, before + 1);
  assert.equal(w.snacks.at(-1).title, 'Ngày hệ thống đã đổi.');
  w.dispose();
});

// ── Đột biến mà rà độc lập thấy còn sống ─────────────────────────────────────

test('HKR-N1 «còn n phòng chưa đổi» đếm cả phòng chưa xử lý', () => {
  const { hkrCounts, hkrVerdict } = rp('parts/hkr-view.util');
  const { w, box } = stopped();
  assert.equal(hkrVerdict(hkrCounts(box.comp.rows), '', 'x').title.params.n, 2);
  w.dispose();
});

test('HKR-N2 bảng đổi (thử lại xong) ⇒ về trang đầu, nơi có phòng chưa đổi', () => {
  const ids = Array.from({ length: 130 }, (_, i) => 1000 + i);
  const w = world({ rooms: ids.map((id, i) => room(id, { floorId: 1 + Math.floor(i / 44) })) }).start();
  const box = openBox(w, ids, { between: () => { w.server.byId(1000).housekeepingStatus = INSPECTED; } });
  screen(w, box);
  const body = box.body;
  fire(button(renderTemplate('parts/hkr-body.component.html', body), R('next')), 'click');
  assert.equal(body.page(), 1);
  press(w, box, R('retry'));
  body.rows.set(box.comp.rows);   // Angular đưa đầu vào mới xuống đúng khối đang vẽ
  assert.equal(body.page(), 0);
  w.dispose();
});

test('HKR-N3 hộp còn mở thì kết quả hiện ở bảng, không bật thêm thông báo', () => {
  const { w, box } = conflict();
  const before = w.snacks.length;
  press(w, box, R('retry'));
  assert.equal(w.snacks.length, before);
  w.dispose();
});

test('HKR-N4 khách sạn đổi trong lúc đọc ngày hệ thống của «Tiếp tục» ⇒ không hỏi, không gửi', () => {
  const { w, box } = stopped();
  w.server.holdContext = new rxjs.Subject();
  const got = [];
  box.ref.data.resume([102, 103], () => got.push('start')).subscribe((rows) => got.push(rows));
  w.host.roleContext.currentDepartment = 8;   // chưa phát changed$: chốt phải nằm ở chính cổng gửi
  const asked = confirmRefs(w).length;
  w.server.holdContext.next(true);
  assert.deepEqual([confirmRefs(w).length, got, w.server.log.resume.length], [asked, [null], 0]);
  w.dispose();
});

test('HKR-N5 mã còn chờ của khách sạn / tài khoản này không dùng cho khách sạn / tài khoản khác', () => {
  for (const change of [(c) => { c.currentDepartment = 8; }, (c) => { c.accountInfo = { id: 2 }; }]) {
    const w = floor(101);
    lostBatch(w, [101]);
    change(w.host.roleContext);
    w.server.byId(101).housekeepingStatus = DIRTY;
    confirmAgain(w);
    const [a, b] = codesSent(w);
    assert.notEqual(a, b);
    w.dispose();
  }
});

test('HKR-M3c «Tiếp tục» không đọc được ngày hệ thống: nói CHƯA GỬI GÌ, không hỏi, không đọc lại bảng', () => {
  const { w, box } = stopped();
  w.server.holdContext = rxjs.throwError(() => new Error('net'));
  const asked = confirmRefs(w).length;
  press(w, box, R('resume'));
  assert.equal(w.snacks.at(-1).title, R('resumeNotSent'));
  assert.deepEqual([confirmRefs(w).length, w.server.log.resume.length, w.server.log.getBatch.length], [asked, 0, 0]);
  w.dispose();
});

test('HKR-N6 chỉ đổi TÀI KHOẢN (cùng khách sạn) lúc lô đang chạy ⇒ phản hồi (kể cả lỗi) không đụng lưới, không mở hộp, không báo', () => {
  for (const lose of [false, true]) {
    const w = floor(101);
    const gate = new rxjs.Subject();
    const real = w.server.housekeeping.batchUpdate;
    w.server.housekeeping.batchUpdate = (b) => {
      let res;
      real(b).subscribe((r) => { res = r; });
      return gate.pipe(rxjs.map(() => { if (lose) throw new Error('net'); return res; }));
    };
    runBatch(w, [101]);
    w.host.roleContext.accountInfo = { id: 2 };
    const seen = () => [w.snacks.length, resultRefs(w).length, w.st.roomById(101).housekeepingStatus, w.server.log.getRooms.length];
    const before = seen();
    gate.next(true);
    assert.deepEqual([seen(), w.st.batch], [before, null]);
    w.dispose();
  }
});

// ── Cùng luật với hộp lô của màn Buồng phòng (rà độc lập F-05-03 M3) ─────────

/** Mất mạng: lượt đọc lại lưới hỏng MUỘN và interceptor của lõi toast câu chung. Trả về hàm cho lỗi nổ ra. */
const netDownOnReload = (w) => {
  const pending = [];
  w.server.service.getSummary = () => new rxjs.Observable((s) => {
    pending.push(() => { w.snacks.push({ kind: 'error', title: 'core.toast.0' }); s.error(new Error('net')); });
  });
  return () => { assert.ok(pending.length, 'phải đọc lại lưới'); while (pending.length) pending.shift()(); };
};

test('HKR-P1 lần «Thử lại» trước đã chạy mà vẫn lỗi y nguyên: cảnh báo còn n phòng lỗi, không tự gửi; bấm nữa là mã mới và chạy thật', () => {
  const w = floor(101, 103);
  w.server.busy.add(103);
  const box = openBox(w, [101, 103]);
  w.server.lose = true;
  press(w, box, R('retry'));
  w.server.lose = false;
  w.server.busy.clear();
  press(w, box, R('retry'));
  assert.deepEqual([w.snacks.at(-1).kind, w.snacks.at(-1).title], ['warn', `${R('retryRanBefore')} {"n":1}`]);
  assert.equal(w.server.log.retry.length, 2, 'không tự gửi lại');
  assert.equal(w.st.roomById(103).housekeepingStatus, DIRTY);
  press(w, box, R('retry'));
  assert.notEqual(w.server.log.retry[2].requestId, w.server.log.retry[0].requestId);
  assert.equal(w.st.roomById(103).housekeepingStatus, CLEAN);
  w.dispose();
});

test('HKR-P2 lần «Tiếp tục» trước đã chạy mà còn phòng lỗi: cảnh báo; «Thử lại» chạy phòng đó', () => {
  const { w, box } = stopped();
  w.server.busy.add(103);
  w.server.lose = true;
  w.server.failGetBatch = true;
  press(w, box, R('resume'));
  answerConfirm(w);
  w.server.lose = false;
  w.server.failGetBatch = false;
  w.server.busy.clear();
  press(w, box, R('resume'));
  answerConfirm(w);
  assert.deepEqual([w.snacks.at(-1).kind, w.snacks.at(-1).title], ['warn', `${R('resumeRanBefore')} {"n":1}`]);
  press(w, box, R('retry'));
  assert.equal(w.st.roomById(103).housekeepingStatus, CLEAN);
  w.dispose();
});

test('HKR-P1b gửi lại bình thường không có câu «lần trước đã chạy»', () => {
  const { w, box } = conflict();
  const seen = w.snacks.length;
  press(w, box, R('retry'));
  assert.deepEqual(w.snacks.slice(seen).filter((s) => /RanBefore/.test(s.title)), []);
  w.dispose();
});

test('HKR-P3 lô mất phản hồi, lượt đọc lại lưới cũng hỏng: câu «chưa nhận được kết quả» hiện SAU, không bị đè', () => {
  const w = floor(101);
  const down = netDownOnReload(w);
  lostBatch(w, [101]);
  down();
  assert.equal(w.snacks.at(-1).title, 'room-plan.hk.batchNoResult');
  assert.equal(w.st.batch, null);
  w.dispose();
});

test('HKR-P4 đã đóng hộp, «Thử lại» mất phản hồi, đọc lại lưới hỏng: câu của hộp vẫn hiện sau cùng', () => {
  const { w, box } = conflict();
  w.server.holdFollow = true;
  press(w, box, R('retry'));
  closeByHeader(w, box);
  const down = netDownOnReload(w);
  w.server.lose = true;
  w.server.release();
  down();
  assert.equal(w.snacks.at(-1).title, R('retryFailed'));
  w.dispose();
});

test('HKR-P5 máy chủ TỪ CHỐI (4xx) lệnh lô / thử lại (qua service THẬT): nói lý do, không nói «có thể một số phòng đã đổi»', async () => {
  const reject = (status, message) => () => rxjs.throwError(() => ({ status, error: { message } }));
  const real = realService({ batchUpdate: reject(429, 'Bạn thao tác quá nhiều lần.'), batchRetry: reject(403, 'Bạn không có quyền.') }, () => undefined, { instant: (k) => k });
  const first = floor(101);
  first.server.housekeeping.batchUpdate = (b) => real.batchUpdate(b);
  runBatch(first, [101]);
  await settle();
  assert.equal(first.snacks.at(-1).title, 'Bạn thao tác quá nhiều lần.');
  first.dispose();
  const { w, box } = conflict();
  w.server.housekeeping.batchRetry = (b) => real.batchRetry(b);
  press(w, box, R('retry'));
  await settle();
  assert.equal(w.snacks.at(-1).title, 'Bạn không có quyền.');
  w.dispose();
});

test('HKR-P3b tab đang ẩn (không đọc lại lưới): câu «chưa nhận được kết quả» vẫn được báo ngay', () => {
  const w = floor(101);
  const reads = w.server.log.getRooms.length;
  globalThis.document = { hidden: true };
  try {
    lostBatch(w, [101]);
  } finally {
    delete globalThis.document;
  }
  assert.equal(w.snacks.at(-1).title, 'room-plan.hk.batchNoResult');
  assert.equal(w.server.log.getRooms.length, reads);
  w.dispose();
});

// ── Rà lại: câu báo không chờ lượt đọc; câu báo lại không đè lô mới, không lạc chủ ──

const titlesSince = (w, from) => w.snacks.slice(from).map((s) => s.title);
/** Đã đóng hộp rồi «Thử lại» mất phản hồi, lượt đọc lại lưới còn treo. */
const closedRetryLost = () => {
  const { w, box } = conflict();
  w.server.holdFollow = true;
  press(w, box, R('retry'));
  closeByHeader(w, box);
  const down = netDownOnReload(w);
  const from = w.snacks.length;
  w.server.lose = true;
  w.server.release();
  return { w, down, from };
};
/** Lô mất phản hồi, lượt đọc lại lưới còn treo. */
const lotLost = () => {
  const w = floor(101);
  const down = netDownOnReload(w);
  const from = w.snacks.length;
  lostBatch(w, [101]);
  return { w, down, from };
};

test('HKR-P6 lượt đọc lại lưới chậm / treo: câu báo của lô và của lệnh gửi lại sau khi đóng hộp đã hiện NGAY', () => {
  for (const [start, key] of [[lotLost, 'room-plan.hk.batchNoResult'], [closedRetryLost, R('retryFailed')]]) {
    const { w, from } = start();
    assert.ok(titlesSince(w, from).includes(key), key);
    w.dispose();
  }
});

test('HKR-P6b đọc lại BẢNG chậm / treo (hộp còn mở): câu đã hiện ngay — mất phản hồi · từ chối vì trạng thái lô', () => {
  const refused = (s) => { s.refuse = { code: 'BATCH_RUNNING', message: 'Lô đang chạy ở yêu cầu khác.' }; };
  for (const [setup, expected] of [[(s) => { s.lose = true; }, R('retryFailed')], [refused, 'Lô đang chạy ở yêu cầu khác.']]) {
    const { w, box } = conflict();
    w.server.housekeeping.getBatch = () => rxjs.NEVER;
    setup(w.server);
    press(w, box, R('retry'));
    assert.deepEqual([w.snacks.at(-1).kind, w.snacks.at(-1).title], ['error', expected]);
    w.dispose();
  }
});

test('HKR-P7 đã có lô MỚI: lượt đọc cũ về thì không báo lại câu của lô trước', () => {
  const lot = lotLost();
  lot.w.server.holdBatch = new rxjs.Subject();
  lot.w.hk.onBatchTarget(INSPECTED);
  lot.w.dialogs.at(-1).closed.next({ confirmed: true });
  assert.ok(lot.w.st.batch, 'lô thứ hai đang chạy');
  const closed = closedRetryLost();
  closed.w.server.holdBatch = new rxjs.Subject();
  runBatch(closed.w, [101], INSPECTED);
  assert.ok(closed.w.st.batch, 'lô thứ hai đang chạy');
  for (const { w, down } of [lot, closed]) {
    const from = w.snacks.length;
    down();
    assert.deepEqual(titlesSince(w, from).filter((t) => t !== 'core.toast.0'), []);
    w.dispose();
  }
});

test('HKR-P8 đổi khách sạn / tài khoản trong lúc đọc lại: không hiện câu của chủ cũ', () => {
  const moves = [(r) => { r.currentDepartment = 8; }, (r) => { r.accountInfo = { id: 2 }; }];
  for (const move of moves) {
    for (const start of [lotLost, closedRetryLost]) {
      const { w, down } = start();
      const from = w.snacks.length;
      move(w.host.roleContext);
      down();
      assert.deepEqual(titlesSince(w, from).filter((t) => t !== 'core.toast.0'), []);
      w.dispose();
    }
  }
});

test('HKR-P6c đã đóng hộp, máy chủ từ chối KHÔNG cần đọc bảng (bận), lưới đọc lại treo: câu máy chủ hiện ngay', () => {
  const { w, box } = conflict();
  w.server.holdFollow = true;
  press(w, box, R('retry'));
  closeByHeader(w, box);
  netDownOnReload(w);
  w.server.refuse = { code: 'ERR-BUSY', message: 'Hệ thống đang đóng ngày.' };
  w.server.release();
  assert.equal(w.snacks.at(-1).title, 'Hệ thống đang đóng ngày.');
  w.dispose();
});

// ── Mã yêu cầu đã dùng cho nội dung khác (REQUEST_ID_CONFLICT; R-05-03-20; Housekeeping decisions #19 — cùng luật hộp lô màn Buồng phòng) ──
// Máy chủ giả (`conflictNext` / `poisoned`): lệnh bị từ chối rồi mã đó gắn với nội dung khác — gửi LẠI đúng mã thì lần nào cũng bị từ chối, chỉ mã MỚI mới chạy ⇒ «mã mới» được chứng minh bằng việc phòng ĐỔI THẬT.

const CONFLICT = 'room-plan.hk.requestIdConflict';
const CONFLICT_REPLY = { status: false, message: 'Mã yêu cầu này đã dùng cho nội dung khác nên chưa ghi gì. Hãy đóng hộp rồi thử lại.', data: { resultCode: 'REQUEST_ID_CONFLICT' } };
const lastSnack = (w) => [w.snacks.at(-1).kind, w.snacks.at(-1).title];
/** Mọi thông báo từ `from` mà KHÔNG được có: xanh · «chưa nhận được kết quả» · câu chung «không gửi được». */
const wrongSnacks = (w, from) => w.snacks.slice(from).filter((s) => s.kind === 'success' || /batchNoResult|batchFailed|retryFailed|resumeFailed/.test(s.title));

test('HKR-C1 lô ĐẦU bị REQUEST_ID_CONFLICT: lỗi rõ (không xanh, không «chưa nhận được kết quả»), thanh lô không kẹt, bấm lại là mã MỚI và chạy thật', () => {
  const w = floor(101, 103);
  w.server.conflictNext = 'batch';
  const reads = w.server.log.getRooms.length;
  runBatch(w, [101, 103]);
  assert.deepEqual(lastSnack(w), ['error', CONFLICT]);
  assert.deepEqual(wrongSnacks(w, 0), []);
  assert.equal(w.st.batch, null, 'thanh lô không kẹt');
  assert.equal(resultRefs(w).length, 0, 'chưa có bảng kết quả để mở');
  assert.deepEqual(w.st.pickedRooms().map((r) => r.id), [101, 103], 'giữ lựa chọn để bấm lại');
  assert.deepEqual(statusOf(w, 101, 103), [DIRTY, DIRTY]);
  assert.equal(w.server.log.getRooms.length, reads, 'máy chủ nói RÕ chưa ghi gì ⇒ không đọc lại lưới');
  confirmAgain(w);
  const [first, second] = codesSent(w);
  assert.equal(codesSent(w).length, 2);
  assert.notEqual(second, first, 'mã đã khép ⇒ lần bấm sau là mã MỚI');
  assert.deepEqual(statusOf(w, 101, 103), [CLEAN, CLEAN], 'mã mới ⇒ phòng được ghi thật');
  assert.equal(w.server.log.conflict, 1);
  assert.equal(resultRefs(w).length, 1);
  assert.equal(wrongSnacks(w, 0).length, 0);
  w.dispose();
});

test('HKR-C1b lô ĐẦU bị REQUEST_ID_CONFLICT về SAU khi đổi khách sạn / tài khoản: không báo, không đụng màn; mã vẫn khép', () => {
  for (const [move, back] of [
    [(r) => { r.currentDepartment = 8; }, (r) => { r.currentDepartment = 7; }],
    [(r) => { r.accountInfo = { id: 2 }; }, (r) => { r.accountInfo = { id: 1 }; }],
  ]) {
    const w = floor(101);
    w.server.holdBatch = new rxjs.Subject();
    runBatch(w, [101]);
    const seen = w.snacks.length;
    move(w.host.roleContext);
    w.server.holdBatch.next(CONFLICT_REPLY);
    assert.deepEqual([w.snacks.length, w.st.batch, resultRefs(w).length], [seen, null, 0], 'chủ cũ: không báo, không mở hộp');
    back(w.host.roleContext);
    w.server.holdBatch = null;
    confirmAgain(w);
    const [first, second] = codesSent(w);
    assert.notEqual(second, first, 'mã đã khép dù phản hồi không còn chỗ để vẽ');
    assert.deepEqual(statusOf(w, 101), [CLEAN]);
    w.dispose();
  }
});

test('HKR-C2 «Thử lại» bị REQUEST_ID_CONFLICT: lỗi rõ, bảng giữ nguyên, không đọc lại bảng, nút bấm lại được và gửi mã MỚI', () => {
  const { w, box } = conflict();
  w.server.conflictNext = 'retry';
  const seen = w.snacks.length;
  press(w, box, R('retry'));
  assert.deepEqual(lastSnack(w), ['error', CONFLICT]);
  assert.deepEqual(wrongSnacks(w, seen), []);
  assert.equal(w.server.log.getBatch.length, 0, 'máy chủ chưa ghi gì ⇒ không đọc lại bảng');
  assert.deepEqual([box.comp.busy, w.st.resending], ['', null], 'hộp không kẹt «đang gửi», thanh đáy mở khoá');
  assert.deepEqual(boxRows(box), [['101', 'done'], ['103', 'error']]);
  assert.equal(w.st.roomById(103).housekeepingStatus, INSPECTED);
  const afterConflict = w.snacks.length;
  press(w, box, R('retry'));
  assert.equal(w.server.log.retry.length, 2);
  assert.notEqual(w.server.log.retry[1].requestId, w.server.log.retry[0].requestId, 'mã đã khép ⇒ lần bấm sau là mã MỚI');
  assert.equal(w.st.roomById(103).housekeepingStatus, CLEAN, 'mã mới ⇒ phòng được ghi thật');
  assert.deepEqual(boxRows(box), [['101', 'done'], ['103', 'done']]);
  assert.deepEqual(w.snacks.slice(afterConflict).filter((s) => s.kind === 'error'), []);
  w.dispose();
});

test('HKR-C3 «Tiếp tục» bị REQUEST_ID_CONFLICT: lỗi rõ, bảng giữ nguyên, không đọc lại bảng, bấm lại gửi mã MỚI', () => {
  const { w, box } = stopped();
  w.server.conflictNext = 'resume';
  const seen = w.snacks.length;
  press(w, box, R('resume'));
  answerConfirm(w);
  assert.deepEqual(lastSnack(w), ['error', CONFLICT]);
  assert.deepEqual(wrongSnacks(w, seen), []);
  assert.equal(w.server.log.getBatch.length, 0, 'máy chủ chưa ghi gì ⇒ không đọc lại bảng');
  assert.deepEqual([box.comp.busy, box.comp.asking, w.st.resending], ['', false, null], 'hộp không kẹt, thanh đáy mở khoá');
  assert.deepEqual(boxRows(box), [['101', 'done'], ['102', 'pending'], ['103', 'pending']]);
  assert.deepEqual([102, 103].map((id) => w.st.roomById(id).housekeepingStatus), [DIRTY, DIRTY]);
  const afterConflict = w.snacks.length;
  press(w, box, R('resume'));
  answerConfirm(w);
  assert.equal(w.server.log.resume.length, 2);
  assert.notEqual(w.server.log.resume[1].requestId, w.server.log.resume[0].requestId, 'mã đã khép ⇒ lần bấm sau là mã MỚI');
  assert.deepEqual([102, 103].map((id) => w.st.roomById(id).housekeepingStatus), [CLEAN, CLEAN], 'mã mới ⇒ phòng được ghi thật');
  assert.deepEqual(w.snacks.slice(afterConflict).filter((s) => s.kind === 'error'), [], 'lần gửi với mã mới không báo lỗi');
  w.dispose();
});

/** Đã đóng hộp rồi «Thử lại» bị REQUEST_ID_CONFLICT, lượt đọc lại lưới còn treo. */
const closedRetryConflict = () => {
  const { w, box } = conflict();
  w.server.holdFollow = true;
  press(w, box, R('retry'));
  closeByHeader(w, box);
  const down = netDownOnReload(w);
  const from = w.snacks.length;
  w.server.conflictNext = 'retry';
  w.server.release();
  return { w, down, from };
};

test('HKR-C4 đã đóng hộp, «Thử lại» bị REQUEST_ID_CONFLICT: câu lỗi rõ hiện NGAY; lượt đọc lại lưới hỏng đè câu chung thì báo LẠI (không «chưa rõ kết quả»)', () => {
  const { w, down, from } = closedRetryConflict();
  assert.deepEqual(titlesSince(w, from), [CONFLICT], 'báo ngay khi lệnh về, không chờ lượt đọc');
  assert.equal(w.snacks.at(-1).kind, 'error');
  assert.equal(w.st.resending, null, 'thanh đáy mở khoá');
  down();
  assert.deepEqual(lastSnack(w), ['error', CONFLICT], 'câu chung của lượt đọc hỏng không được là câu cuối');
  assert.deepEqual(wrongSnacks(w, from), []);
  w.dispose();
});

test('HKR-C5 đã đóng hộp, «Thử lại» bị REQUEST_ID_CONFLICT rồi đổi khách sạn / tài khoản trong lúc đọc lại: không báo lại câu của chủ cũ', () => {
  for (const move of [(r) => { r.currentDepartment = 8; }, (r) => { r.accountInfo = { id: 2 }; }]) {
    const { w, down } = closedRetryConflict();
    const from = w.snacks.length;
    move(w.host.roleContext);
    down();
    assert.deepEqual(titlesSince(w, from).filter((t) => t !== 'core.toast.0'), []);
    w.dispose();
  }
});

test('HKR-C6 settleBatch: REQUEST_ID_CONFLICT khép mã (lần sau mã mới); từ chối khác chưa ghi gì thì giữ mã', () => {
  const { RequestIntent } = rp('../../shared/request-intent.util');
  const { settleBatch, closesIntent, batchRefusalMessage } = rp('room-plan.hk-result');
  const refused = (resultCode) => ({ status: false, message: 'x', data: { resultCode } });
  const attemptsAfter = (res) => {
    const intent = new RequestIntent({ getItem: () => null, setItem: () => undefined, removeItem: () => undefined }, null);
    const first = intent.next('c').requestId;
    const kind = settleBatch(intent, first, res);
    return { kind, same: intent.next('c').requestId === first };
  };
  assert.deepEqual(attemptsAfter(refused('REQUEST_ID_CONFLICT')), { kind: 'conflict', same: false });
  assert.deepEqual(attemptsAfter(refused('ERR-BUSY')), { kind: 'busy', same: true }, 'bận: chưa ghi gì dưới mã đó, giữ mã');
  assert.deepEqual(attemptsAfter({ status: true, data: { resultCode: 'OK' } }), { kind: 'ok', same: false });
  assert.deepEqual(['ok', 'duplicate', 'stoppedByDay', 'conflict'].map(closesIntent), [true, true, true, true]);
  assert.deepEqual(['dayChanged', 'stateInvalid', 'running', 'incomplete', 'busy', 'error'].map(closesIntent), [false, false, false, false, false, false]);
  assert.equal(batchRefusalMessage('conflict', 'câu máy chủ', (key) => `t:${key}`), `t:${CONFLICT}`);
  assert.equal(batchRefusalMessage('busy', 'câu máy chủ', (key) => `t:${key}`), 'câu máy chủ');
});

test('HKR-C7 câu báo của sơ đồ có ở vi + en và không bảo «đóng hộp» (đóng hộp kết quả là mất nút Thử lại / Tiếp tục)', () => {
  for (const lang of ['vi', 'en']) {
    const text = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['room-plan'].hk.requestIdConflict;
    assert.equal(typeof text, 'string', lang);
    assert.doesNotMatch(text, /đóng hộp|close (the )?(box|dialog)/i, lang);
  }
});
