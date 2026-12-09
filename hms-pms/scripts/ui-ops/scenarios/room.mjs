// scripts/ui-ops/scenarios/room.mjs — kiểm HOẠT ĐỘNG hộp Thêm / Sửa Phòng trên màn thật bằng DỮ LIỆU THẬT (không thay phản hồi nào): nút «Lưu» · «Lưu và thêm mới» · «Lưu & đóng», thân lệnh gửi đi, trạng thái hộp sau mỗi nút.
// Lệnh ghi bị chốt chặn (guard.mjs) nên CSDL không đổi; cuối kịch bản đối chiếu tổng số phòng trên lưới thật trước / sau.
import { sleep } from '../browser.mjs';

export default {
  name: 'room',
  entry: ['/room', 'app-room'],
  allowWrites: ['room/create', 'room/edit'],

  async run({ c, h, go, route, check, log, state }) {
    const rows = 'app-room mat-row, app-room tbody tr';
    const total = () => c.fn(() => (document.body.innerText.match(/Tổng:\s*(\d+)/) || [])[1]);

    // ── Sửa (phòng đầu danh sách) ──
    log('Phòng — hộp Sửa (dữ liệu thật)');
    await go(route('/room'), 'app-room', 3000);
    const totalBefore = await total();
    check('Sửa: mở được hộp của phòng đầu danh sách', await h.openRow(rows, null, 0));
    const dto = await h.comp('app-room-edit', `(comp) => ({ id: comp.data?.dto?.id, code: comp.data?.dto?.code, zoneId: comp.data?.dto?.zoneId, floorId: comp.data?.dto?.floorId, roomTypeId: comp.data?.dto?.roomTypeId, createdDate: comp.data?.dto?.createdDate ?? null, updatedDate: comp.data?.dto?.updatedDate ?? null, codeDisabled: comp.form.get('code').disabled })`);
    // Mốc khoá lạc quan kỳ vọng (A-142): updatedDate của bản ghi; CHỈ khi chưa sửa lần nào (null) mới là createdDate; cả hai không phải chuỗi ⇒ null (không so khớp được ⇒ bước kiểm sẽ LỖI).
    const text = (v) => (typeof v === 'string' && v.trim() !== '' ? v : null);
    const stamp = dto.updatedDate == null ? text(dto.createdDate) : text(dto.updatedDate);
    log(`dto thật: ${JSON.stringify(dto)}`);
    check('Sửa: ô Mã khoá', dto.codeDisabled === true);
    await h.capture('app-room-edit');
    await h.comp('app-room-edit', `(comp) => { comp.form.get('order').setValue('777'); comp.form.markAsDirty(); return true; }`);
    await sleep(500);
    const w0 = state.writes.length;
    await h.clickExact('Lưu', 3000);
    const w1 = state.writes.slice(w0);
    check('Sửa: «Lưu» gửi ĐÚNG 1 lệnh PUT edit', w1.length === 1 && w1[0].key === 'room/edit' && w1[0].method === 'PUT', JSON.stringify(w1.map((w) => `${w.method} ${w.path}`)));
    const cap1 = await h.takeCaptured();
    check('Sửa: service.edit được gọi đúng 1 lần', cap1.length === 1 && cap1[0].m === 'edit', `số lần = ${cap1.length}`);
    const b1 = cap1.find((x) => x.m === 'edit')?.p ?? {};
    check('Sửa: mang id + Mã (khoá nhưng vẫn gửi) + khu vực / tầng / loại phòng đúng bản ghi + thứ tự mới 777 + mốc khoá lạc quan = mốc của bản ghi (A-142)',
      b1.id === dto.id && b1.code === dto.code && b1.zoneId === dto.zoneId && b1.floorId === dto.floorId && b1.roomTypeId === dto.roomTypeId && Number(b1.order) === 777 && stamp !== null && b1.expectedUpdatedDate === stamp,
      `${JSON.stringify(b1)} | mốc kỳ vọng = ${stamp}`);
    await h.shot('phong-sua-sau-luu');
    await h.closeAll();

    // ── Thêm ──
    log('Phòng — hộp Thêm (dữ liệu thật)');
    await c.click('app-room button', 'Thêm mới', 0, 3500);
    check('Thêm: bấm «Thêm mới» mở ĐÚNG một hộp', (await h.dialogCount()) === 1);
    // Đối chứng cho bộ đếm ô đỏ: hộp Thêm Phòng KHOÁ nút «Lưu» khi form còn trống (không bấm được) nên ô chỉ đỏ sau khi bị CHẠM — chạm hết các ô trống rồi đếm. Không có bước này, «không ô nào đỏ» bên dưới
    // đúng cả khi bộ đếm hỏng. Xong đóng hộp, mở hộp MỚI để các bước sau không dính trạng thái đã chạm.
    const redBefore = await h.invalidCount();
    await h.comp('app-room-edit', `(comp) => { comp.form.markAllAsTouched(); return true; }`);
    await sleep(400);
    const redTouched = await h.invalidCount();
    check('Thêm: đối chứng bộ đếm ô đỏ — hộp mới mở KHÔNG ô đỏ; chạm hết các ô trống thì CÓ ô đỏ', redBefore === 0 && redTouched >= 1, `trước = ${redBefore}, sau khi chạm = ${redTouched}`);
    await h.closeAll();
    await c.click('app-room button', 'Thêm mới', 0, 3500);
    check('Thêm: mở lại hộp Thêm mới (chưa chạm ô nào)', (await h.dialogCount()) === 1 && (await h.invalidCount()) === 0);
    await h.capture('app-room-edit');
    await h.comp('app-room-edit', `(comp) => { comp.form.get('zoneId').setValue(${dto.zoneId}); return true; }`);
    await sleep(2500);   // chờ nạp tầng của khu vực (ô Tầng phụ thuộc ô Khu vực)
    const fill = (code, order) => h.comp('app-room-edit', `(comp) => { comp.form.patchValue({ floorId: ${dto.floorId}, roomTypeId: ${dto.roomTypeId}, code: '${code}', order: '${order}' }); comp.form.markAsDirty(); return { valid: comp.form.valid, invalid: Object.keys(comp.form.controls).filter((k) => comp.form.get(k).invalid) }; }`);
    const filled = await fill('OPS-A', 901);
    check('Thêm: điền giá trị hợp lệ', filled.valid === true, JSON.stringify(filled));
    await sleep(600);
    const w2 = state.writes.length;
    await h.clickExact('Lưu và thêm mới', 3500);
    const w3 = state.writes.slice(w2);
    check('Thêm: «Lưu và thêm mới» gửi ĐÚNG 1 lệnh POST create', w3.length === 1 && w3[0].key === 'room/create' && w3[0].method === 'POST', JSON.stringify(w3.map((w) => `${w.method} ${w.path}`)));
    const cap2 = await h.takeCaptured();
    check('Thêm: service.create được gọi đúng 1 lần', cap2.length === 1 && cap2[0].m === 'create', `số lần = ${cap2.length}`);
    const b2 = cap2.find((x) => x.m === 'create')?.p ?? {};
    check('Thêm: thân lệnh đúng (khu vực, tầng, loại phòng, mã OPS-A, thứ tự 901) và KHÔNG gửi status (R-02-05-7, decisions #29: phòng mới luôn Sử dụng do máy chủ đặt)',
      cap2.length === 1 && b2.zoneId === dto.zoneId && b2.floorId === dto.floorId && b2.roomTypeId === dto.roomTypeId && b2.code === 'OPS-A' && Number(b2.order) === 901 && !('status' in b2), JSON.stringify(b2));
    const s2 = await h.comp('app-room-edit', `(comp) => { const v = (n) => comp.form.get(n).value; return { zoneId: v('zoneId'), floorId: v('floorId'), roomTypeId: v('roomTypeId'), code: v('code'), order: v('order') }; }`);
    const nextOrder = Number(s2.order);
    check('Thêm: sau «Lưu và thêm mới» hộp còn mở, nhớ Khu vực + Tầng + Loại phòng, Mã để trống, Thứ tự điền sẵn là một SỐ > 0 và KHÁC 901 (không giữ lại giá trị vừa lưu)',
      (await h.dialogCount()) === 1 && s2.zoneId === dto.zoneId && s2.floorId === dto.floorId && s2.roomTypeId === dto.roomTypeId && !s2.code && Number.isFinite(nextOrder) && nextOrder > 0 && nextOrder !== 901, JSON.stringify(s2));
    check('Thêm: ngay sau reset KHÔNG ô nào đỏ', (await h.invalidCount()) === 0);
    await h.shot('phong-them-sau-luu-va-them-moi');
    await fill('OPS-B', 902);
    await sleep(600);
    const w4 = state.writes.length;
    await h.clickExact('Lưu & đóng', 3500);
    const w5 = state.writes.slice(w4);
    check('Thêm: «Lưu & đóng» gửi 1 lệnh create và ĐÓNG hộp', w5.length === 1 && w5[0].key === 'room/create' && (await h.dialogCount()) === 0, `lệnh = ${w5.length}, hộp = ${await h.dialogCount()}`);
    await h.closeAll();

    // ── Đối chiếu ──
    await go(route('/room'), 'app-room', 3000);
    const totalAfter = await total();
    check('Lưới Phòng thật KHÔNG đổi (không ghi vào máy chủ)', totalBefore != null && totalBefore === totalAfter, `tổng trước = ${totalBefore}, sau = ${totalAfter}`);
  },
};
