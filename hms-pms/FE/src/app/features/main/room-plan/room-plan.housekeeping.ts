// room-plan.housekeeping.ts — ĐỔI BUỒNG PHÒNG từ «Sơ đồ phòng» bằng API CÓ SẴN của module Housekeeping (CHỈ GỌI, KHÔNG sửa module đó — decisions #24; quyền `Housekeeping/Update`):
//   · một phòng: QuickUpdate (nút ở Lịch / Bảng phòng) — ghi LẠC QUAN, ERR-STATE lấy giá trị người khác vừa đặt, lỗi khác khôi phục; «Hoàn tác» 6 giây = QuickUpdate đảo chiều với giá trị mong đợi = giá trị vừa đặt (R-05-03-40);
//   · một phòng kèm ghi chú: hộp «Cập nhật buồng phòng» mở qua `room-plan.hk-open.ts` → Update (chi tiết đọc bằng RoomPlan/GetRoomDetail);
//   · nhiều phòng (thanh dính đáy): BatchUpdate với MỘT RequestId cho mỗi ý định (`RequestIntent`, lessons #22) → bảng kết quả từng phòng; «Thử lại dòng lỗi» / «Tiếp tục (n)» ở `room-plan.hk-result.ts`.
// MỘT thể hiện cho mỗi trang. Mọi kết quả đổi sang dòng `HkRowResult` bằng `room-plan-hk-api.util.ts` (thuần, có test).

import { Injectable, inject } from '@angular/core';
import { Subscription } from 'rxjs';
import type { BatchConfirmData } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import { RequestIntent } from '../../shared/request-intent.util';
import { HK_STATUS_ICONS } from '../housekeeping/housekeeping.model';
import type { HousekeepingBatchResultDTO, HousekeepingQuickUpdateCommand } from '../housekeeping/housekeeping.model';
import { batchFingerprint, buildQuickPayload, readUpdateOutcome } from '../housekeeping/housekeeping.util';
import type { RoomPlanRoomDTO } from './room-plan.model';
import { changesOf, rowOfUpdate, rowsOfBatch, stoppedDateOf, targetOfBatch, undoCommand, withCodes } from './room-plan-hk-api.util';
import type { RoomPlanPickedHk } from './room-plan-data.util';
import { isoDate } from './room-plan.util';
import { openRoomPlanHkDialog } from './room-plan.hk-open';
import { askBatchConfirm, batchRefusalMessage, hasBatchRows, intentFor, openRoomPlanHkResult, settleBatch } from './room-plan.hk-result';
import { RoomPlanLoader } from './room-plan.loader';
import { RoomPlanPicker } from './room-plan.picker';
import { RoomPlanStore } from './room-plan.store';
import { HK_NAME_KEYS, HK_VALUES, canEditHousekeeping, ownerOf, sameOwner } from './parts/room-plan-hk.util';
import type { HkOwner, HkRowResult, RoomPlanHkPick } from './parts/room-plan-hk.util';

/** Thời gian hiện «Hoàn tác» của thông báo đổi buồng phòng (ms). */
export const UNDO_MS = 6000;

@Injectable()
export class RoomPlanHousekeeping {
  private readonly st = inject(RoomPlanStore);
  private readonly loader = inject(RoomPlanLoader);
  private readonly picker = inject(RoomPlanPicker);
  /** Năm giá trị + icon của các nút ở thanh «n phòng». */
  readonly values = HK_VALUES;
  readonly icons = HK_STATUS_ICONS;
  private readonly batchSubs = new Subscription();
  /** Ý định MỘT lô THEO KHÁCH SẠN: giữ MỘT mã khi bấm lại sau khi mất phản hồi; mã mới chỉ sau khi máy chủ đã lưu kết quả (lessons #22). */
  private readonly intents = new Map<string, RequestIntent>();
  /** Số lô đã gửi ở trang này — câu báo lại muộn của lô trước dựa vào đây để im. */
  private lots = 0;

  /** Rời trang: bỏ nghe lượt gọi lô đang bay (không còn ghi vào trang đã đóng). Tác dụng phụ: unsubscribe. */
  dispose(): void {
    this.batchSubs.unsubscribe();
  }

  /** Tên buồng phòng đã dịch (Bẩn · Đang dọn · Sạch · Đã kiểm · Không làm phiền). @param hk 0–4. */
  name(hk: number): string {
    return this.st.host.translate.instant(`room-plan.tile.${HK_NAME_KEYS[hk] ?? 'dirty'}`);
  }

  /** Câu đã dịch theo khoá + tham số (rút gọn gọi `translate.instant`). */
  private t(key: string, params?: Record<string, unknown>): string {
    return this.st.host.translate.instant(key, params);
  }

  // ── Một phòng, đổi nhanh ─────────────────────────────────────────────────────

  /**
   * Hàm làm gì: MỘT bộ xử lý đổi buồng phòng cho Lịch, Bảng phòng, bảng gọn — kiểm quyền / ngoài tập; đúng giá trị ⇒ «Không có thay đổi» (không ghi); mong đợi = giá trị đang hiện;
   * xong ⇒ «Phòng 101: Bẩn → Đang dọn» + «Hoàn tác»; lỗi mạng / ERR-BUSY ⇒ khôi phục + báo lỗi; ERR-STATE ⇒ ô lấy giá trị người khác vừa đặt + báo.
   * @param e phòng + giá trị mới. Tác dụng phụ: POST QuickUpdate; đổi dữ liệu trang; thông báo.
   */
  onPick(e: RoomPlanHkPick): void {
    const st = this.st;
    const h = st.host;
    const room = st.roomById(e.room.id) ?? e.room;
    const lock = canEditHousekeeping(room, h.hkAllowed);
    if (!lock.ok) { h.gSnack.warn({ title: this.t(`room-plan.hk.lock.${lock.reason}`) }); return; }
    if (st.hkPending.has(room.id)) return;
    const from = room.housekeepingStatus;
    if (from === e.value) { h.gSnack.info({ title: this.t('room-plan.hk.noChange') }); return; }
    this.send(room, buildQuickPayload({ id: room.id, housekeepingStatus: from }, e.value), from, false);
  }

  /**
   * «Hoàn tác» = QuickUpdate đảo chiều với giá trị GIỮ TỪ LÚC ĐỔI (R-05-03-40): mong đợi = giá trị VỪA ĐẶT, đích = giá trị trước đó. KHÔNG đọc lại lưới — phòng có thể đã rời lưới đang lọc,
   * hoặc đang mang giá trị người khác đặt (máy chủ trả ERR-STATE, không ghi đè). Đã rời màn / đổi khách sạn ⇒ bỏ.
   */
  private undo(room: RoomPlanRoomDTO, justSet: number, original: number, dept: unknown): void {
    const st = this.st;
    const h = st.host;
    if (h.destroyed || h.roleContext.currentDepartment !== dept || st.hkPending.has(room.id)) return;
    const shown = st.roomById(room.id);
    const lock = canEditHousekeeping(shown ?? room, h.hkAllowed);
    if (!lock.ok) { h.gSnack.warn({ title: this.t(`room-plan.hk.lock.${lock.reason}`) }); return; }
    this.send(room, undoCommand(room.id, justSet, original), shown?.housekeepingStatus ?? justSet, true);
  }

  /** Ghi LẠC QUAN một lệnh đổi nhanh (ô đổi ngay, icon xoay). `restore` = giá trị đang hiện trước khi ghi (khôi phục khi lỗi). */
  private send(room: RoomPlanRoomDTO, body: HousekeepingQuickUpdateCommand, restore: number, isUndo: boolean): void {
    const st = this.st;
    const h = st.host;
    const value = body.housekeepingStatus;
    const from = body.expectedHousekeepingStatus;
    const dept = h.roleContext.currentDepartment;
    st.hkPending.set(room.id, value);
    st.syncPending();
    st.hkApply(room.id, value);
    this.picker.pruneDays();
    h.housekeeping.quickUpdate(body).subscribe({
      next: (res) => {
        this.end(room.id);
        const row = rowOfUpdate({ id: room.id, code: room.code, housekeepingStatus: from }, value, readUpdateOutcome(res));
        this.written(room, from, value, restore, row, isUndo ? null : () => this.undo(room, value, from, dept));
      },
      error: () => { this.end(room.id); this.written(room, from, value, restore, null, null); },
    });
  }

  /** Xử lý kết quả máy chủ của MỘT lần đổi nhanh (row null = lỗi chung ⇒ khôi phục + báo). `undo` null ⇒ không hiện «Hoàn tác». */
  private written(room: RoomPlanRoomDTO, from: number, value: number, restore: number, row: HkRowResult | null, undo: (() => void) | null): void {
    const st = this.st;
    const h = st.host;
    if (h.destroyed) return;
    if (row && row.outcome !== 'error') st.parked.delete(room.id);   // ghi xong / không cần ghi ⇒ phòng rời tập là rời hẳn; chỉ LỖI mới được tích lại
    if (row?.outcome === 'done') {
      st.rememberWrite(room.id, value);
      const ref = h.gSnack.success({
        title: this.t('room-plan.hk.done', { room: room.code, from: this.name(from), to: this.name(value) }),
        ...(undo ? { action: this.t('room-plan.hk.undo'), duration: UNDO_MS } : {}),
      });
      if (undo) ref.onAction().subscribe(undo);
    } else if (row?.outcome === 'skipped' && row.skipReason === 'noChange') {
      st.rememberWrite(room.id, row.to);
      h.gSnack.info({ title: this.t('room-plan.hk.noChange') });
    } else if (row?.errorCode === 'ERR-STATE') {
      st.hkApply(room.id, row.to);
      h.gSnack.warn({ title: this.t('room-plan.hk.err.state', { room: room.code }) });
    } else if (row?.errorCode === 'ERR-BUSY') {
      st.hkApply(room.id, restore);
      h.gSnack.error({ title: this.t('room-plan.hk.err.busyRoom', { room: room.code }) });
    } else if (row?.outcome === 'skipped') {
      st.hkApply(room.id, restore);
      h.gSnack.warn({ title: this.t('room-plan.hk.lock.outOfSet') });
    } else {
      st.hkApply(room.id, restore);
      h.gSnack.error({ title: this.t('room-plan.hk.failed', { room: room.code, status: this.name(restore) }) });
    }
    this.picker.pruneDays();
    if (st.hkFilterActive() && row?.outcome !== 'skipped') this.loader.refreshSilently();
    h.notify();
  }

  /** Bỏ phòng khỏi danh sách «đang chờ ghi» (xong hoặc lỗi). */
  private end(id: number): void {
    this.st.hkPending.delete(id);
    this.st.syncPending();
    this.st.host.notify();
  }

  // ── Một phòng, hộp kèm ghi chú ───────────────────────────────────────────────

  /**
   * Hàm làm gì: nhấp đúp số phòng / thẻ ⇒ hộp «Cập nhật buồng phòng» (trạng thái + ghi chú — mở qua `room-plan.hk-open.ts`, chung với hộp Chi tiết phòng); đóng xong làm mới ngầm (cờ ghi chú + chip theo máy chủ).
   * Lối từ sơ đồ khoá cả phòng Hỏng (R-05-02-43). @param room phòng. Tác dụng phụ: mở hộp; có thể ghi + hiện thông báo.
   */
  openDialog(room: RoomPlanRoomDTO): void {
    const st = this.st;
    const h = st.host;
    const cur = st.roomById(room.id) ?? room;
    const nameOf = (id: number | null, list: { id: number; name: string }[]) => list.find((x) => x.id === id)?.name ?? '';
    const placeText = [cur.roomTypeName ?? '', nameOf(cur.zoneId, st.context?.zones ?? []), nameOf(cur.floorId, st.context?.floors ?? [])].filter((x) => !!x).join(' · ');
    openRoomPlanHkDialog(h, { room: cur, placeText, lockOf: (r) => canEditHousekeeping(r, h.hkAllowed), onWritten: (row) => this.applyDialogRow(row) }, () => this.loader.refreshSilently());
  }

  /**
   * Kết quả một lệnh ghi của hộp «kèm ghi chú» (mở từ sơ đồ hoặc từ hộp Chi tiết phòng): ghi xong ⇒ giá trị mong đợi của ô đã tích theo lần ghi này; ghi xong / ERR-STATE ⇒ ô đổi ngay.
   * @param row dòng kết quả. Tác dụng phụ: đổi dữ liệu trang.
   */
  applyDialogRow(row: HkRowResult): void {
    const st = this.st;
    if (row.outcome === 'done') st.rememberWrite(row.roomId, row.to);
    if (row.outcome === 'done' || row.errorCode === 'ERR-STATE') { st.hkApply(row.roomId, row.to); this.picker.pruneDays(); }
  }

  // ── Nhiều phòng ──────────────────────────────────────────────────────────────

  /**
   * Hàm làm gì: bấm một trạng thái ở thanh «n phòng» ⇒ hộp xác nhận «Đặt n phòng sang X?» (liệt kê mã phòng, phòng đã đúng giá trị ghi «bỏ qua»); xác nhận ⇒ BatchUpdate.
   * Đang có lô (kể cả lệnh gửi lại của hộp đã đóng) ⇒ không mở lô chồng. @param value buồng phòng đích. Tác dụng phụ: mở hộp; có thể chạy lô.
   */
  onBatchTarget(value: number): void {
    const st = this.st;
    const h = st.host;
    if (st.batch || st.resending || !st.selected.size || !h.hkAllowed) return;
    const picked = st.pickedRooms();
    if (!picked.length) return;
    const skip = picked.filter((r) => r.housekeepingStatus === value).length;
    const status = this.name(value);
    const owner = ownerOf(h.roleContext);
    const data: BatchConfirmData = {
      title: this.t('room-plan.hk.confirm.title', { n: picked.length, status }),
      message: this.t('room-plan.hk.confirm.message', { apply: picked.length - skip, skip, status }),
      itemNames: picked.slice(0, 40).map((r) => (r.housekeepingStatus === value ? this.t('room-plan.hk.confirm.skipItem', { room: r.code }) : r.code)),
      confirmLabel: this.t('room-plan.hk.confirm.ok', { status }), confirmColor: 'primary', cancelLabel: this.t('room-plan.hk.confirm.cancel'),
    };
    askBatchConfirm(h, data, () => !sameOwner(owner, ownerOf(h.roleContext))).subscribe((ok) => { if (ok) this.runBatch(picked, value, owner); });
  }

  /**
   * Hàm làm gì: gửi lô: MỘT RequestId cho ý định (giữ khi bấm lại), ExpectedDate = ngày hệ thống, mỗi phòng kèm giá trị mong đợi đang hiện (R-05-03-16); xong ⇒ bảng kết quả từng phòng.
   * Lỗi chung ⇒ cả lô chưa chạy (toast). Đã rời màn / đổi khách sạn / đổi tài khoản ⇒ phản hồi chỉ khép mã (lessons #25).
   * @param picked phòng đã chọn; @param value buồng phòng đích; @param owner khách sạn + tài khoản lúc bấm. Tác dụng phụ: POST BatchUpdate; đổi dữ liệu; mở hộp kết quả.
   */
  private runBatch(picked: RoomPlanPickedHk[], value: number, owner: HkOwner): void {
    const st = this.st;
    const h = st.host;
    const items = picked.map((r) => ({ roomId: r.id, expectedHousekeepingStatus: r.housekeepingStatus }));
    const expectedDate = isoDate(st.context?.systemDate);
    // MỘT ý định = một nội dung (đích · ngày · phòng + giá trị mong đợi) của một khách sạn + tài khoản; thứ tự tích không tính.
    const content = batchFingerprint(value, expectedDate, [...items].sort((a, b) => a.roomId - b.roomId));
    const intent = intentFor(this.intents, `${owner.department}|${owner.account}|${content}`);
    const attempt = intent.next(content);
    const before = new Map(picked.map((r) => [r.id, r]));
    const shownSig = st.loadedSig;
    const mark = { total: picked.length };
    /** true ⇒ phản hồi không còn chỗ để vẽ (rời màn; đổi khách sạn đã xoá dữ liệu và `batch`; tài khoản khác). */
    const dropped = (): boolean => {
      if (st.batch === mark && !h.destroyed && sameOwner(owner, ownerOf(h.roleContext))) return false;
      if (st.batch === mark) { st.batch = null; h.notify(); }
      return true;
    };
    /**
     * Cả lô chưa chạy: giữ lựa chọn để bấm lại. Lưới đổi trong lúc lô chạy (khi đó không được đụng lựa chọn) ⇒ khớp lại để lần gửi sau chỉ gồm phòng đang hiển thị.
     * `reread` false khi máy chủ đã nói RÕ chưa ghi gì (REQUEST_ID_CONFLICT) ⇒ chỉ báo, không đọc lại lưới.
     */
    const failed = (message: string, reread = true): void => {
      st.batch = null;
      if (st.loadedSig === shownSig) this.picker.reconcile(false); else this.picker.dropRooms();
      // Báo NGAY (lượt đọc có thể chậm / treo); không chắc máy chủ chưa ghi gì ⇒ đọc lại lưới, về thì báo LẠI vì thông báo chung của lượt đọc hỏng có thể đã đè.
      const say = (): void => { if (sameOwner(owner, ownerOf(h.roleContext))) h.gSnack.error({ title: message }); };
      say();
      if (reread) this.rereadGrid(say);
      h.notify();
    };
    this.lots++;
    st.batch = mark;
    h.notify();
    this.batchSubs.add(h.housekeeping.batchUpdate({ requestId: attempt.requestId, targetStatus: value, expectedDate, items }).subscribe({
      next: (res) => {
        const kind = settleBatch(intent, attempt.requestId, res);   // khép mã khi đã nhận bảng HOẶC mã đã dùng cho nội dung khác (REQUEST_ID_CONFLICT) ⇒ lần bấm sau là mã MỚI
        if (dropped()) return;
        const result = h.adapter.payload<HousekeepingBatchResultDTO>(res);
        if (!hasBatchRows(kind) || !result) {
          failed(batchRefusalMessage(kind, h.adapter.mutation(res).message ?? '', (key) => this.t(key)) || this.t('room-plan.hk.batchFailed'), kind !== 'conflict');
          return;
        }
        const target = targetOfBatch(result, value);
        const rows = withCodes(rowsOfBatch(result, target, (id) => before.get(id)?.housekeepingStatus), (id) => before.get(id)?.code);
        this.apply(rows);
        this.finish({ owner, target, rows, root: result.requestId || attempt.requestId, stoppedDate: stoppedDateOf(result) ?? expectedDate });
        if (kind === 'stoppedByDay') this.loader.refreshContext();
      },
      error: () => { if (!dropped()) failed(this.t('room-plan.hk.batchNoResult')); },
    }));
  }

  /** Phản ánh kết quả lên dữ liệu đang hiện (phòng đổi được ⇒ giá trị đích; ERR-STATE ⇒ giá trị người khác vừa đặt); phòng đã tích lại thì giá trị mong đợi theo lần ghi của mình. */
  private apply(rows: readonly HkRowResult[]): void {
    for (const r of rows) if (r.outcome === 'done') this.st.rememberWrite(r.roomId, r.to);
    for (const c of changesOf(rows)) this.st.hkApply(c.roomId, c.value);
  }

  /** Đọc lại lưới ngầm; `again` chạy khi lượt đó về VÀ chưa có lô mới kể từ lúc gọi (câu cũ không đè kết quả lô sau). */
  private rereadGrid(again?: () => void): void {
    const lot = this.lots;
    this.loader.refreshSilently(again && (() => { if (lot === this.lots) again(); }));
  }

  /** Khoá thanh lô trong lúc một lệnh gửi lại của hộp kết quả đang bay (đóng hộp rồi cũng không mở được lô chồng). @returns hàm mở khoá. */
  private lock(total: number): () => void {
    const st = this.st;
    const mark = { total };
    st.resending = mark;
    st.host.notify();
    return () => {
      if (st.resending !== mark) return;
      st.resending = null;
      st.host.notify();
    };
  }

  /** Lô xong (hoặc dừng vì ERR-DAY) ⇒ gỡ trạng thái chạy, bỏ chọn, làm mới ngầm, mở hộp kết quả. */
  private finish(run: Parameters<typeof openRoomPlanHkResult>[1]): void {
    const st = this.st;
    st.batch = null;
    st.clearPicks();
    this.loader.refreshSilently();
    openRoomPlanHkResult({
      host: st.host, name: (hk) => this.name(hk), apply: (rows) => this.apply(rows), lock: (total) => this.lock(total), reload: (after) => this.rereadGrid(after),
      dayChanged: () => this.loader.refreshContext(),
    }, run);
    st.host.notify();
  }
}
