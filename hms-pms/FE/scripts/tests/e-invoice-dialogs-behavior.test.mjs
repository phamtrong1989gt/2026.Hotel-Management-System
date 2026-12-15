// e-invoice-dialogs-behavior.test.mjs — HÀNH VI màn chi tiết MỘT trang của hoá đơn (lập mới / sửa nháp / xem), chạy mã thật của lớp hộp + lớp nền + FormGroup + validator (xem _e-invoice-harness.mjs).
// Phủ: người mua theo kiểu (NĐ 254/2026 #38), lệnh gửi đi (CreateDraft / EditDraft: ExpectedStamp, cờ gom tiền phòng, manualAdjusted), điều chỉnh tay có chặn tổng lệch (#39),
// «Bỏ điều chỉnh», nháp cũ chưa có kiểu người mua, chỉ đọc (#40), vướng máy chủ không khoá nút Lưu.
// Giới hạn nói thẳng: KHÔNG vẽ HTML thật, không gọi BE; ô tìm đối tác / khách (ct-select-for-api) chỉ kiểm ở mức nối dây trong e-invoice-dialogs-wiring.test.mjs.
// Chạy: node --test scripts/tests/e-invoice-dialogs-behavior.test.mjs · thử đột biến: đặt EINVOICE_FE_DIR = bản sao thư mục module.

import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import { blockIssue, createWorld, detail, line, model, openAdjustment, openForm, preview, rxjs, settle } from './_e-invoice-harness.mjs';

const ok = (data) => rxjs.of({ status: true, data });
const refused = (message, issues) => rxjs.of({ status: false, message, data: { issues } });
const calls = (world, name) => world.log.filter((c) => c[0] === name);
const set = (dialog, name, value) => dialog.form.get(name).setValue(value);
const KIND = { Individual: 0, Organization: 1, Consumer: 2 };
const lastCommand = (world, name) => calls(world, name).at(-1)[1];

/** Nháp đã có kiểu người mua (Đơn vị) — nạp từ GetById. */
const organizationDetail = (over = {}) => detail({ buyer: { sourceType: 0, kind: KIND.Organization, name: 'Công ty A', taxCode: '0101234567', address: 'HN' }, roomNightsGrouped: true, ...over });

describe('Lập mới: dựng thử rồi gửi CreateDraft', () => {
  it('chưa có người mua gợi ý ⇒ mặc định Người tiêu dùng, gom tiền phòng BẬT; lệnh gửi đủ cờ và KHÔNG có manualAdjusted', async () => {
    const world = createWorld({ prepareDraft: () => ok(preview({ buyer: { sourceType: 0, name: '' } })) });
    const dialog = await openForm(world);
    assert.equal(calls(world, 'prepareDraft').length >= 1, true, 'có dựng thử khi mở');
    assert.equal(dialog.form.get('roomNightsGrouped').value, true, 'gom tiền phòng mặc định bật (#37)');
    await dialog.saveApi();
    const cmd = lastCommand(world, 'createDraft');
    assert.equal(cmd.buyer.kind, KIND.Consumer);
    assert.equal(cmd.roomNightsGrouped, true);
    assert.equal('manualAdjusted' in cmd, false, 'chưa sửa tay ⇒ không gửi cờ');
    assert.equal(cmd.splitWhenOverLimit, false);
    assert.equal(cmd.bills.length, 1);
    assert.ok(cmd.requestId, 'mỗi lệnh ghi có RequestId');
  });

  it('Người tiêu dùng: không đòi tên / địa chỉ / giấy tờ — hợp lệ ngay và hoá đơn gửi người mua rỗng', async () => {
    const world = createWorld();
    const dialog = await openForm(world);
    set(dialog, 'buyerKind', KIND.Consumer);
    assert.equal(dialog.form.valid, true);
    await dialog.saveApi();
    const buyer = lastCommand(world, 'createDraft').buyer;
    assert.equal(buyer.name, '');
    assert.equal(buyer.taxCode ?? null, null);
    assert.equal(buyer.address ?? null, null);
    assert.equal(buyer.idCard ?? null, null);
  });

  it('Đơn vị: thiếu MST và mã đơn vị quan hệ ngân sách ⇒ lỗi ở CẢ HAI ô; có một trong hai ⇒ hết lỗi ở cả hai', async () => {
    const world = createWorld();
    const dialog = await openForm(world);
    set(dialog, 'buyerKind', KIND.Organization);
    set(dialog, 'buyerName', 'Công ty A');
    set(dialog, 'buyerAddress', 'Hà Nội');
    for (const name of ['buyerTaxCode', 'buyerBudgetUnitCode']) dialog.form.get(name).markAsTouched();
    dialog.form.updateValueAndValidity();
    assert.ok(dialog.form.get('buyerTaxCode').errors, 'lỗi ở ô MST');
    assert.ok(dialog.form.get('buyerBudgetUnitCode').errors, 'lỗi ở ô mã đơn vị ngân sách');
    set(dialog, 'buyerBudgetUnitCode', '1234567');
    dialog.form.updateValueAndValidity();
    assert.equal(dialog.form.get('buyerTaxCode').errors, null, 'có mã ngân sách ⇒ MST không còn lỗi');
    assert.equal(dialog.form.get('buyerBudgetUnitCode').errors, null);
  });

  it('Cá nhân: bắt buộc tên + địa chỉ + số định danh; khách nước ngoài: tên + hộ chiếu + quốc tịch, địa chỉ không bắt buộc', async () => {
    const world = createWorld();
    const dialog = await openForm(world);
    set(dialog, 'buyerKind', KIND.Individual);
    for (const name of ['buyerName', 'buyerAddress', 'buyerIdCard']) set(dialog, name, '');
    dialog.form.markAllAsTouched();
    for (const name of ['buyerName', 'buyerAddress', 'buyerIdCard']) assert.ok(dialog.form.get(name).errors, `${name} bắt buộc với người Việt`);
    set(dialog, 'buyerName', 'An');
    set(dialog, 'buyerAddress', 'Hà Nội');
    set(dialog, 'buyerIdCard', '012345678901');
    assert.equal(dialog.form.valid, true);
    // Khách nước ngoài.
    set(dialog, 'foreigner', true);
    set(dialog, 'buyerAddress', '');
    set(dialog, 'passport', '');
    dialog.form.markAllAsTouched();
    assert.equal(dialog.form.get('buyerAddress').errors, null, 'địa chỉ không bắt buộc với khách nước ngoài');
    assert.ok(dialog.form.get('passport').errors, 'cần hộ chiếu');
    assert.ok(dialog.form.get('buyerNationalityId').errors, 'cần quốc tịch');
  });

  it('dựng thử hỏng ⇒ Lưu vẫn tới máy chủ (không «bấm mà không có gì»), máy chủ kiểm lại', async () => {
    const world = createWorld({ prepareDraft: () => rxjs.throwError(() => new Error('mạng')) });
    const dialog = await openForm(world);
    await dialog.saveApi();
    assert.equal(calls(world, 'createDraft').length, 1);
  });

  it('vướng Chặn của dựng thử (dữ liệu đang có trong hộp) ⇒ không gửi, có báo', async () => {
    const world = createWorld({ prepareDraft: () => ok(preview({ issues: [blockIssue] })) });
    const dialog = await openForm(world);
    const result = await dialog.saveApi();
    assert.equal(result, null);
    assert.equal(calls(world, 'createDraft').length, 0);
    assert.ok(world.toasts.some(([kind]) => kind === 'warn'), 'có báo');
  });

  it('Lưu bị từ chối kèm vướng ⇒ bấm Lưu lần nữa vẫn gửi (vướng của máy chủ không khoá nút)', async () => {
    let n = 0;
    const world = createWorld({ createDraft: () => (++n === 1 ? refused('Bill đã đổi', [blockIssue]) : ok({ invoiceIds: [1] })) });
    const dialog = await openForm(world);
    await dialog.saveApi();
    await dialog.saveApi();
    assert.equal(calls(world, 'createDraft').length, 2);
  });
});

describe('Sửa nháp: nạp GetById, gửi EditDraft với dấu ExpectedStamp', () => {
  it('nạp nháp ⇒ form đổ đúng; Lưu gửi expectedStamp của lần nạp, lines rỗng và KHÔNG manualAdjusted khi chưa sửa tay', async () => {
    const world = createWorld({ detail: () => ok(organizationDetail()) });
    const dialog = await openForm(world, { id: 12 });
    assert.equal(calls(world, 'detail').length, 1);
    assert.equal(dialog.form.get('buyerName').value, 'Công ty A');
    assert.equal(dialog.form.get('roomNightsGrouped').value, true, 'cờ gom nạp từ hoá đơn, không từ mặc định');
    await dialog.saveApi();
    const cmd = lastCommand(world, 'editDraft');
    assert.equal(cmd.id, 12);
    assert.equal(cmd.expectedStamp, 's1');
    assert.deepEqual(cmd.lines, []);
    assert.equal('manualAdjusted' in cmd, false);
    assert.equal(cmd.buyer.kind, KIND.Organization);
    assert.equal(cmd.roomNightsGrouped, true);
  });

  it('nháp cũ chưa có kiểu người mua vẫn mở được (đoán kiểu để hiển thị), không vỡ', async () => {
    const world = createWorld({ detail: () => ok(detail()) });
    const dialog = await openForm(world, { id: 12 });
    assert.equal(dialog.legacyKind, true);
    assert.equal(dialog.form.get('buyerName').value, 'Khách A');
    assert.ok([KIND.Individual, KIND.Organization, KIND.Consumer].includes(dialog.form.get('buyerKind').value));
  });

  it('đổi cờ gom tiền phòng ⇒ dựng thử lại với cờ mới (độc lập với «Gộp dòng»)', async () => {
    const world = createWorld({ detail: () => ok(organizationDetail()) });
    const dialog = await openForm(world, { id: 12 });
    const before = calls(world, 'prepareDraft').length;
    set(dialog, 'roomNightsGrouped', false);
    await settle(10);
    const after = calls(world, 'prepareDraft');
    assert.equal(after.length, before + 1);
    const args = after.at(-1);
    assert.ok(args.includes(false), 'cờ gom tắt được truyền xuống dựng thử');
    assert.equal(dialog.form.get('linesMerged').value, false, 'Gộp dòng không bị đổi theo');
  });
});

describe('Điều chỉnh tay (#39): tổng phải bằng tổng giao dịch nguồn', () => {
  const adjusted = (lines, over = {}) => ({ lines: lines.map((l) => ({ ...l })), over });

  it('sửa dòng mà tổng KHỚP ⇒ gửi manualAdjusted=true kèm ĐỦ mọi dòng và giao dịch nguồn', async () => {
    const world = createWorld({ detail: () => ok(organizationDetail({ items: [line(1, { sourceTransactionIds: [11] }), line(2, { sourceTransactionIds: [12] })], sourceTotalAmount: 220 })) });
    const dialog = await openForm(world, { id: 12 });
    dialog.startEdit();
    // Đổi loại thuế của một dòng, tổng vẫn 220 ⇒ KHÔNG chặn (#39).
    dialog.manualLines = [{ ...dialog.lines[0], description: 'Phòng 101 (sửa)', taxRateType: 2 }, { ...dialog.lines[1] }];
    assert.equal(dialog.mismatch, null);
    assert.equal(dialog.finishEdit(), true);
    await dialog.saveApi();
    const cmd = lastCommand(world, 'editDraft');
    assert.equal(cmd.manualAdjusted, true);
    assert.equal(cmd.lines.length, 2, 'gửi đủ mọi dòng');
    assert.equal(cmd.lines[0].description, 'Phòng 101 (sửa)');
    assert.deepEqual(cmd.lines[0].sourceTransactionIds, [11]);
    assert.equal(cmd.lines[0].taxRateType, 2);
  });

  it('tổng LỆCH ⇒ báo ba số, Lưu không gửi gì (FE báo sớm; máy chủ vẫn chặn)', async () => {
    const world = createWorld({ detail: () => ok(organizationDetail({ sourceTotalAmount: 220 })) });
    const dialog = await openForm(world, { id: 12 });
    dialog.startEdit();
    dialog.manualLines = [{ ...dialog.lines[0], amountBeforeTax: 150, taxAmount: 15 }, { ...dialog.lines[1] }];
    assert.ok(dialog.mismatch, 'có lệch');
    assert.match(dialog.mismatch.diff, /^\+/);
    const result = await dialog.saveApi();
    assert.equal(result, null);
    assert.equal(calls(world, 'editDraft').length, 0);
    assert.ok(world.toasts.some(([kind, text]) => kind === 'error' && text === 'e-invoice.detail.mismatchSave'));
  });

  it('đã sửa tay thì khoá công tắc gom / gộp dòng; «Bỏ điều chỉnh» mở lại và gửi manualAdjusted=false khi hoá đơn đang lưu ở trạng thái đã điều chỉnh', async () => {
    const world = createWorld({ detail: () => ok(organizationDetail({ linesAdjusted: true, sourceTotalAmount: 220 })) });
    const dialog = await openForm(world, { id: 12 });
    assert.equal(dialog.form.get('linesMerged').disabled, true, 'đã sửa tay ⇒ khoá');
    assert.equal(dialog.form.get('roomNightsGrouped').disabled, true);
    dialog.resetEdit();
    await settle(10);
    assert.equal(dialog.form.get('linesMerged').disabled, false, 'bỏ điều chỉnh ⇒ mở lại');
    await dialog.saveApi();
    assert.equal(lastCommand(world, 'editDraft').manualAdjusted, false);
  });

  it('sửa rồi trả về như cũ ⇒ coi như chưa điều chỉnh (không gửi manualAdjusted)', async () => {
    const world = createWorld({ detail: () => ok(organizationDetail()) });
    const dialog = await openForm(world, { id: 12 });
    dialog.startEdit();
    dialog.manualLines = dialog.lines.map((l) => ({ ...l }));
    assert.equal(dialog.finishEdit(), true);
    assert.equal(dialog.manualLines, null);
    await dialog.saveApi();
    assert.equal('manualAdjusted' in lastCommand(world, 'editDraft'), false);
  });
});

describe('Đã ký trở đi: không sửa được (#40)', () => {
  const signed = () => organizationDetail({ status: model().EINVOICE_STATUS.Signed });

  it('người có quyền lập: mọi ô khoá, không có nút Lưu, có câu giải thích', async () => {
    const world = createWorld({ detail: () => ok(signed()) });
    const dialog = await openForm(world, { id: 12 });
    assert.equal(dialog.readOnly, true);
    assert.equal(dialog.canEdit, false);
    assert.equal(dialog.showSignedNote, true);
    assert.equal(dialog.form.disabled, true);
    assert.equal(await dialog.saveApi(), null, 'hộp chỉ đọc không gửi gì');
    assert.equal(calls(world, 'editDraft').length, 0);
  });

  it('người chỉ xem (không quyền lập): không thấy nút sửa, không có câu giải thích dành cho người sửa', async () => {
    const world = createWorld({ detail: () => ok(signed()) });
    const dialog = await openForm(world, { id: 12 }, { DeleteDraft: 'delete' });
    dialog.hasRole = (role) => role !== 'create' && role !== undefined && role !== null;
    assert.equal(dialog.viewer, true);
    assert.equal(dialog.showSignedNote, false);
    assert.equal(dialog.readOnly, true);
  });

  it('nháp thì sửa được: không chỉ đọc', async () => {
    const world = createWorld({ detail: () => ok(organizationDetail()) });
    const dialog = await openForm(world, { id: 12 });
    assert.equal(dialog.readOnly, false);
    assert.equal(dialog.canEdit, true);
  });
});

describe('Nạp, đóng', () => {
  it('nạp chi tiết hỏng ⇒ hiện câu lỗi, không vẽ form rỗng', async () => {
    const world = createWorld({ detail: () => rxjs.of({ status: false, message: 'Không có hoá đơn' }) });
    const dialog = await openForm(world, { id: 12 });
    assert.equal(dialog.loadFailed, true);
    assert.equal(dialog.phase, 'error');
  });
});

describe('Nháp điều chỉnh (M10): giữ nguyên hộp riêng', () => {
  it('mở nháp điều chỉnh ⇒ nạp GetById theo id của nháp và mở được (không đi qua màn chi tiết thường)', async () => {
    const world = createWorld({ detail: () => ok(detail({ id: 20, relationType: 0, relatedInvoiceId: 5 })) });
    const dialog = await openAdjustment(world);
    assert.deepEqual(world.log.filter((c) => c[0] === 'detail').map((c) => c[1]), [20]);
    assert.ok(dialog);
  });
});

// ── Nút ở đầu hộp nháp (decisions #52: «Xoá nháp» hiện thẳng, không nằm trong menu ⋮) ─────────────────────────────────────────────────────────────
// Đọc `dialog.headerActions` của mã THẬT (màn chi tiết + hộp điều chỉnh). Bộ quyền: hộp giả mặc định cho mọi quyền; ca nào cần thiếu quyền thì đè `hasRole`.
const DELETE_LABEL = 'e-invoice.deleteDraft';
const VALIDATE_LABEL = 'e-invoice.validate';
const only = (dialog, ...codes) => { dialog.hasRole = (code) => codes.includes(code); return dialog; };
const deleteAction = (dialog) => dialog.headerActions.find((a) => a.label === DELETE_LABEL);
/** Nút đang HIỆN (có và không bị `show: false`). */
const visible = (action) => !!action && action.show !== false;
const draftWith = (over = {}) => createWorld({ detail: () => ok(detail({ id: 12, ...over })) });
/** Hộp điều chỉnh nạp thêm bill khả dụng (searchBills) và hoá đơn gốc (detail theo id gốc) — thiếu một trong hai là hộp báo lỗi nạp. */
const adjustmentWorld = (over = {}) => createWorld({ detail: () => ok(detail({ id: 20, relationType: 0, relatedInvoiceId: 5, ...over })), searchBills: () => ok([]) });

describe('Nút ở đầu hộp nháp (màn chi tiết): «Xoá nháp» hiện thẳng', () => {
  it('đủ quyền ⇒ «Kiểm tra» rồi «Xoá nháp», cả hai là nút đứng riêng (out: true); «Xoá nháp» viền đỏ, hiện, không khoá', async () => {
    const world = draftWith();
    const dialog = await openForm(world, { id: 12 });
    const actions = dialog.headerActions;
    assert.ok(actions.length >= 2);
    const labels = actions.map((a) => a.label);
    assert.ok(labels.indexOf(VALIDATE_LABEL) >= 0 && labels.indexOf(VALIDATE_LABEL) < labels.indexOf(DELETE_LABEL), 'Kiểm tra đứng trước Xoá nháp');
    const del = deleteAction(dialog);
    assert.equal(del.out, true, '«Xoá nháp» hiện thẳng ở đầu hộp, không chui vào menu ⋮');
    assert.equal(del.color, 'danger');
    assert.equal(visible(del), true);
    assert.equal(del.disabled, false);
    assert.equal(actions.find((a) => a.label === VALIDATE_LABEL).out, true);
    assert.equal(typeof del.click, 'function');
  });

  it('Lịch sử vẫn nằm trong menu ⋮ (out: false) và đứng TRƯỚC «Xoá nháp»; «Xoá nháp» vẫn hiện thẳng', async () => {
    const world = draftWith();
    const dialog = await openForm(world, { id: 12 });
    dialog.dialogHeaderActions = [{ role: 'history', label: 'x', icon: 'history' }];
    const actions = dialog.headerActions;
    const history = actions.find((a) => a.label === 'e-invoice.history');
    assert.equal(history.out, false);
    const del = actions.find((x) => x.label === DELETE_LABEL);
    assert.ok(actions.indexOf(history) < actions.indexOf(del), 'Lịch sử đứng trước Xoá nháp');
    assert.equal(del.out, true);
  });

  it('thiếu quyền «Xoá nháp» (vẫn có quyền lập) ⇒ nút ẩn; «Kiểm tra» vẫn còn', async () => {
    const world = draftWith();
    const dialog = only(await openForm(world, { id: 12 }), 'create');
    assert.equal(visible(deleteAction(dialog)), false);
    assert.equal(visible(dialog.headerActions.find((a) => a.label === VALIDATE_LABEL)), true);
  });

  it('người chỉ xem (không có quyền lập, dù có quyền xoá) ⇒ KHÔNG có nút «Xoá nháp» hiện ra', async () => {
    const world = draftWith();
    const dialog = only(await openForm(world, { id: 12 }), 'delete');
    assert.equal(dialog.viewer, true);
    assert.equal(visible(deleteAction(dialog)), false);
  });

  it('hoá đơn đã ký ⇒ không còn «Xoá nháp»', async () => {
    const world = draftWith({ status: model().EINVOICE_STATUS.Signed });
    const dialog = await openForm(world, { id: 12 });
    assert.equal(deleteAction(dialog), undefined);
  });

  it('đang gửi lệnh (busy) ⇒ «Xoá nháp» và «Kiểm tra» bị khoá', async () => {
    const world = draftWith();
    const dialog = await openForm(world, { id: 12 });
    dialog.busy = true;
    assert.equal(deleteAction(dialog).disabled, true);
    assert.equal(dialog.headerActions.find((a) => a.label === VALIDATE_LABEL).disabled, true);
  });

  it('lập mới (chưa có nháp để xoá) ⇒ không có nút nào ở đầu hộp', async () => {
    const world = createWorld();
    const dialog = await openForm(world);
    assert.deepEqual(dialog.headerActions, []);
  });

  it('bấm «Xoá nháp» ⇒ hỏi xác nhận; trả lời Huỷ ⇒ KHÔNG gọi lệnh xoá', async () => {
    const world = draftWith();
    world.confirm = false;
    const dialog = await openForm(world, { id: 12 });
    deleteAction(dialog).click();
    await settle(10);
    assert.equal(world.asked.length, 1, 'có hộp xác nhận');
    assert.equal(calls(world, 'deleteDraft').length, 0);
  });
});

describe('Nút ở đầu hộp nháp điều chỉnh (M10): «Xoá nháp» hiện thẳng', () => {
  it('đủ quyền ⇒ «Kiểm tra» rồi «Xoá nháp», cả hai nút đứng riêng; «Xoá nháp» viền đỏ', async () => {
    const dialog = await openAdjustment(adjustmentWorld());
    const actions = dialog.headerActions;
    const labels = actions.map((a) => a.label);
    assert.ok(labels.indexOf(VALIDATE_LABEL) >= 0 && labels.indexOf(VALIDATE_LABEL) < labels.indexOf(DELETE_LABEL));
    assert.equal(actions.find((a) => a.label === VALIDATE_LABEL).out, true);
    const del = deleteAction(dialog);
    assert.equal(del.out, true);
    assert.equal(del.color, 'danger');
    assert.equal(visible(del), true);
    assert.equal(del.disabled, false);
  });

  it('Lịch sử vẫn nằm trong menu ⋮ và đứng trước «Xoá nháp»', async () => {
    const dialog = await openAdjustment(adjustmentWorld());
    dialog.dialogHeaderActions = [{ role: 'history', label: 'x', icon: 'history' }];
    const actions = dialog.headerActions;
    const history = actions.find((a) => a.label === 'e-invoice.history');
    assert.equal(history.out, false);
    const del = actions.find((x) => x.label === DELETE_LABEL);
    assert.ok(actions.indexOf(history) < actions.indexOf(del), 'Lịch sử đứng trước Xoá nháp');
    assert.equal(del.out, true);
  });

  it('thiếu quyền xoá ⇒ «Xoá nháp» ẩn, «Kiểm tra» còn; thiếu quyền lập ⇒ «Kiểm tra» ẩn, «Xoá nháp» còn', async () => {
    const noDelete = only(await openAdjustment(adjustmentWorld()), 'create');
    assert.equal(visible(deleteAction(noDelete)), false);
    assert.equal(visible(noDelete.headerActions.find((a) => a.label === VALIDATE_LABEL)), true);
    const noCreate = only(await openAdjustment(adjustmentWorld()), 'delete');
    assert.equal(visible(deleteAction(noCreate)), true);
    assert.equal(visible(noCreate.headerActions.find((a) => a.label === VALIDATE_LABEL)), false);
  });

  it('hoá đơn không còn là nháp ⇒ cả «Kiểm tra» lẫn «Xoá nháp» ẩn', async () => {
    const dialog = await openAdjustment(adjustmentWorld({ status: model().EINVOICE_STATUS.Signed }));
    assert.equal(visible(deleteAction(dialog)), false);
    assert.equal(visible(dialog.headerActions.find((a) => a.label === VALIDATE_LABEL)), false);
  });

  it('đang gửi lệnh (busy) ⇒ «Xoá nháp» bị khoá', async () => {
    const dialog = await openAdjustment(adjustmentWorld());
    dialog.busy = true;
    assert.equal(deleteAction(dialog).disabled, true);
  });
});
