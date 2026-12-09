// =============================================================================
// reservation-create-121.test.mjs — HÀNH VI hộp «Tạo đơn» sau rà độc lập đợt #120 (decisions #121 phần A), chạy trên COMPONENT THẬT (`_rsv-create-harness.mjs`):
//   A1 khung xương cả hộp chỉ nhả khi bảng loại phòng đã về — và MỌI đường đều nhả (tồn lỗi · không nhóm mặc định · thiếu ngày hệ thống · đổi khách sạn · phản hồi cũ bị bỏ ·
//      lỗi / bỏ lượt ngữ cảnh · mở từ danh sách (nạp trước) và từ Sơ đồ phòng (không nạp trước)); A4 vượt trần CF-10 ⇒ cuộn tới CHÍNH hộp lỗi; A5 khoảng ngày qua năm ghi đủ năm.
//   Giới hạn nói thẳng: không vẽ DOM — «hộp không đổi chiều cao» đo bằng ui-snap `--probe-form` mục d.
//   Chạy: `node --test scripts/tests/reservation-create-121.test.mjs` (`RESERVATION_FE_DIR` = bản sao để thử đột biến).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';
import { CONTEXT, STOCKS, ok, openReservationCreate, rxjs } from './_rsv-create-harness.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
/** Máy chủ giả giữ phản hồi: mỗi lượt gọi một Subject, test tự phát. */
const held = () => {
  const turns = [];
  return { turns, next: () => { const s = new rxjs.Subject(); turns.push(s); return s; } };
};
const answer = (subject, data = STOCKS) => { subject.next({ status: true, data }); subject.complete(); };

let u;
let cleanup;
before(async () => {
  const create = await loadTs(join(DIR, 'reservation.create.util.ts'));
  u = create.mod;
  cleanup = create.cleanup;
});
after(() => cleanup?.());

test('A1: còn đang tải tồn ⇒ thân hộp CHƯA vẽ (loading); tồn về ⇒ nhả, bảng đã có dòng trong CÙNG lượt — mở từ danh sách (nạp trước) và từ Sơ đồ phòng (không nạp trước)', () => {
  for (const ready of [undefined, rxjs.of({ res: { status: true, data: { ...CONTEXT } }, groups: { status: true, data: [{ id: 2, name: 'Lẻ' }] } })]) {
    const server = held();
    const { comp, w } = openReservationCreate((x) => { x.stock = () => server.next(); x.ready = ready; });
    assert.equal(w.stockCalls, 1, 'tồn đã gọi');
    assert.equal(comp.loading, true, 'còn chờ tồn ⇒ giữ khung xương cả hộp');
    assert.equal(comp.rows.length, 0);
    answer(server.turns[0]);
    assert.equal(comp.loading, false, 'tồn về ⇒ vẽ thân hộp');
    assert.equal(comp.rows.length, 2, 'bảng đã có dòng khi thân hộp hiện');
    comp.ngOnDestroy();
  }
});

test('A1: máy chủ trả ngay (đồng bộ) ⇒ không kẹt khung xương', () => {
  const { comp } = openReservationCreate();
  assert.equal(comp.loading, false);
  assert.equal(comp.rows.length, 2);
  comp.ngOnDestroy();
});

test('A1: mọi đường lỗi / bỏ kết quả của lượt tồn đều NHẢ khung xương', () => {
  const cases = [
    ['tồn nạp lỗi', (comp, w, server) => server.turns[0].error(new Error('net')), (comp) => assert.equal(comp.stockFailed, true)],
    ['tồn trả không có dữ liệu', (comp, w, server) => answer(server.turns[0], null), (comp) => assert.equal(comp.stockFailed, true)],
    ['đổi khách sạn lúc đang tải tồn', (comp, w, server) => { w.roleContext.currentDepartment = 9; comp.hotelChanged = true; answer(server.turns[0]); }, (comp) => assert.equal(comp.rows.length, 0)],
    ['phản hồi cũ bị bỏ vì khác khách sạn', (comp, w, server) => { w.roleContext.currentDepartment = 9; answer(server.turns[0]); }, (comp) => assert.equal(comp.rows.length, 0)],
    ['lượt sau thay lượt đang bay', (comp, w, server) => {
      comp.refreshStock();
      answer(server.turns[0]);
      assert.equal(comp.loading, true, 'lượt cũ đã bị huỷ (switchMap) — phát cũng không nhả');
      answer(server.turns[1]);
    }, (comp) => assert.equal(comp.rows.length, 2)],
  ];
  for (const [name, act, check] of cases) {
    const server = held();
    const { comp, w } = openReservationCreate((x) => { x.stock = () => server.next(); });
    assert.equal(comp.loading, true, `${name}: đang chờ`);
    act(comp, w, server);
    assert.equal(comp.loading, false, `${name}: phải nhả khung xương`);
    check(comp);
    comp.ngOnDestroy();
  }
});

test('A1: không có nhóm mặc định ⇒ tồn vẫn tải, thân hộp vẽ (yêu cầu chọn nhóm); thiếu ngày hệ thống ⇒ không tải tồn, vẽ ngay', () => {
  const server = held();
  const noGroup = openReservationCreate((x) => { x.stock = () => server.next(); x.contextAnswer = ok({ ...CONTEXT, defaultPartner: null }); });
  assert.equal(noGroup.comp.loading, true);
  answer(server.turns[0]);
  assert.equal(noGroup.comp.loading, false);
  assert.equal(noGroup.comp.hasGroup, false);
  noGroup.comp.ngOnDestroy();

  const noDate = openReservationCreate((x) => { x.contextAnswer = ok({ ...CONTEXT, systemDate: null }); });
  assert.equal(noDate.w.stockCalls, 0);
  assert.equal(noDate.comp.loading, false);
  assert.equal(noDate.comp.contextFailed, false);
  noDate.comp.ngOnDestroy();
});

test('A1: lượt ngữ cảnh lỗi / trả thất bại / bị bỏ vì đổi khách sạn ⇒ nhả khung xương, hiện lỗi + Thử lại; Thử lại chạy lại đủ', () => {
  const failed = openReservationCreate((x) => { x.contextAnswer = rxjs.throwError(() => new Error('net')); });
  assert.equal(failed.comp.loading, false);
  assert.equal(failed.comp.contextFailed, true);
  failed.w.contextAnswer = null;
  failed.comp.loadContext();
  assert.equal(failed.comp.contextFailed, false);
  assert.equal(failed.comp.loading, false);
  assert.equal(failed.comp.rows.length, 2);
  failed.comp.ngOnDestroy();

  const rejected = openReservationCreate((x) => { x.contextAnswer = rxjs.of({ status: false }); });
  assert.equal(rejected.comp.loading, false);
  assert.equal(rejected.comp.contextFailed, true);
  rejected.comp.ngOnDestroy();

  const slow = new rxjs.Subject();
  const moved = openReservationCreate((x) => { x.contextAnswer = slow; });
  assert.equal(moved.comp.loading, true);
  moved.w.roleContext.currentDepartment = 9;
  slow.next({ status: true, data: { ...CONTEXT } });
  slow.complete();
  assert.equal(moved.comp.loading, false, 'ngữ cảnh của khách sạn cũ bị bỏ — không được kẹt khung xương');
  assert.equal(moved.comp.contextFailed, true);
  assert.equal(moved.comp.context, null, 'không áp ngữ cảnh khách sạn cũ');
  moved.comp.ngOnDestroy();
});

test('A1: tồn chậm quá ngưỡng hiện khung xương ⇒ giữ đủ thời gian tối thiểu rồi vẫn nhả (đồng hồ thật)', async () => {
  const server = held();
  const { comp } = openReservationCreate((x) => { x.stock = () => server.next(); });
  await sleep(320);
  assert.equal(comp.loadGate.shown, true, 'khung xương đã hiện');
  answer(server.turns[0]);
  await sleep(400);
  assert.equal(comp.loading, false);
  assert.equal(comp.rows.length, 2);
  comp.ngOnDestroy();
});

test('A4: vượt trần phòng (CF-10) rồi bấm Đặt phòng ⇒ cuộn tới CHÍNH hộp lỗi vượt trần (không đặt con trỏ, không cuộn tới đầu khối)', async () => {
  const { comp, focused } = openReservationCreate();
  comp.form.patchValue({ ordererFullName: 'Nguyễn Văn A', ordererPhone: '0903111222' });
  // Gõ tay thì ô bị KẸP theo CF-10 ngay ⇒ trạng thái vượt trần chỉ tới được khi giá trị vào không qua sự kiện (trần đổi sau khi đã chọn) — dựng đúng trạng thái đó.
  comp.rows[0].form.get('count').setValue(3, { emitEvent: false });
  comp.rows[1].form.get('count').setValue(1, { emitEvent: false });
  assert.equal(comp.overLimit, true, '4 phòng > trần 3');
  assert.equal(await comp.validateAll(), false);
  assert.deepEqual(focused, [['[data-note="limit"]', false]]);
  const html = readFileSync(join(DIR, 'create', 'reservation-create-form.component.html'), 'utf8');
  assert.match(html, /@if \(roomsLimitKey; as key\) \{\s*<div class="g-note g-note--error" role="alert" data-note="limit">/, 'đích cuộn là hộp vượt trần');
  comp.ngOnDestroy();
});

test('A5: «Lưu trú» của Tóm tắt — cùng năm «dd/MM → dd/MM», KHÁC NĂM cả hai ghi đủ năm; thiếu mốc ⇒ rỗng', () => {
  assert.equal(u.shortRange('2026-12-01T14:00', '2026-12-05T12:00', ' → '), '01/12 → 05/12');
  assert.equal(u.shortRange('2026-12-31T14:00', '2027-01-02T12:00', ' → '), '31/12/2026 → 02/01/2027');
  assert.equal(u.shortRange('2026-12-31T22:00', '2027-01-01T02:00'), '31/12/2026 – 01/01/2027', 'thuê giờ vắt qua giao thừa');
  assert.equal(u.shortRange('2026-12-31T14:00', null), '');
  assert.equal(u.shortRange('sai', '2027-01-02T12:00'), '');
  const { comp } = openReservationCreate((x) => { x.contextAnswer = ok({ ...CONTEXT, systemDate: '2026-12-31T00:00:00' }); });
  assert.match(comp.summaryStay, /^31\/12\/2026 → 01\/01\/2027 · /, 'thẻ Tóm tắt dùng đúng hàm');
  comp.ngOnDestroy();
});

test('A1 (ảnh «d. Nháy khi mở»): khung xương cả hộp và thân hộp thật CÙNG chiều cao tối thiểu ⇒ hộp không co giãn khi bảng loại phòng về', () => {
  const view = readFileSync(join(DIR, 'create', 'reservation-create-form.component.html'), 'utf8');
  const bodies = [...view.matchAll(/<div class="g-sidebar([^"]*)"/g)].map((m) => m[1].trim());
  assert.deepEqual(bodies, ['pms-create-body', 'pms-create-body'], 'cả hai lưới hai cột (khung xương + thật)');
  const styles = readFileSync(join(APP, '..', 'styles.scss'), 'utf8');
  assert.match(styles, /^\.pms-create-body \{ min-block-size: min\(39\.25rem, calc\(100vh - var\(--g-dialog-top, 8vh\) - 202px\)\); \}/m, 'màn thấp: kẹp theo chỗ còn lại của thân hộp');
});
