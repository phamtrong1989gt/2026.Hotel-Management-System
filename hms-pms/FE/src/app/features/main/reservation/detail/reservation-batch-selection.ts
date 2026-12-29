// detail/reservation-batch-selection.ts — CHỌN LÔ của hộp chi tiết đơn (A-137: F-06-11 thao tác lô, F-06-12 xếp phòng tự động, F-06-13 nhập khách): ô chọn phòng / cả trang / cả nhóm, nút thao tác lô và mở hộp lô (A-238, K3-4).
// Trạng thái chọn nằm ở đây; lưới, đơn và quyền đọc qua `host`. Một thể hiện cho mỗi hộp.
import { SelectionModel } from '@angular/cdk/collections';
import type { BulkActionItem } from '@ui/table/g-table-footer/g-table-footer.component';
import { RESERVATION_STATUS, ReservationRoomDTO } from '../reservation.model';
import { BATCH_OP, BATCH_OP_KEYS, BatchOp } from '../reservation.batch.model';
import { batchOpAllowed, eligibleIds, pageSelectionState, selectableRoom, togglePageSelection, toggleSelection } from '../reservation.batch.util';
import { ReservationBatchFormComponent } from '../batch/reservation-batch-form.component';
import { ReservationAutoAssignFormComponent } from '../auto-assign/reservation-auto-assign-form.component';
import { ReservationImportGuestsFormComponent } from '../import-guests/reservation-import-guests-form.component';
import type { ReservationDetailComponent, PriceRowView } from './reservation-detail.component';

/** Phần của hộp mà lớp này đọc / ghi (kiểu lấy từ chính component). */
export interface BatchSelectionHost {
  batchSelectionOps: ReservationDetailComponent['batchSelectionOps'];
  can: ReservationDetailComponent['can'];
  cdr: ReservationDetailComponent['cdr'];
  counts: ReservationDetailComponent['counts'];
  data: ReservationDetailComponent['data'];
  editing: ReservationDetailComponent['editing'];
  hotelChanged: ReservationDetailComponent['hotelChanged'];
  knownRooms: ReservationDetailComponent['knownRooms'];
  maxRooms: ReservationDetailComponent['maxRooms'];
  openWrite: ReservationDetailComponent['openWrite'];
  readOnly: ReservationDetailComponent['readOnly'];
  reservation: ReservationDetailComponent['reservation'];
  rooms: ReservationDetailComponent['rooms'];
  rowViews: ReservationDetailComponent['rowViews'];
  systemDate: ReservationDetailComponent['systemDate'];
  translate: ReservationDetailComponent['translate'];
  writeData: ReservationDetailComponent['writeData'];
}

export class ReservationBatchSelection {
  constructor(private readonly host: BatchSelectionHost) {}

  /** Đọc / ghi `batchSelectionOps` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get batchSelectionOps(): BatchSelectionHost['batchSelectionOps'] { return this.host.batchSelectionOps; }
  /** Gọi hàm `can` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private can(...args: Parameters<BatchSelectionHost['can']>): ReturnType<BatchSelectionHost['can']> { return this.host.can(...args); }
  /** Đọc / ghi `cdr` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get cdr(): BatchSelectionHost['cdr'] { return this.host.cdr; }
  /** Đọc / ghi `counts` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get counts(): BatchSelectionHost['counts'] { return this.host.counts; }
  /** Đọc / ghi `data` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get data(): BatchSelectionHost['data'] { return this.host.data; }
  /** Đọc / ghi `editing` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get editing(): BatchSelectionHost['editing'] { return this.host.editing; }
  /** Đọc / ghi `hotelChanged` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get hotelChanged(): BatchSelectionHost['hotelChanged'] { return this.host.hotelChanged; }
  /** Đọc / ghi `knownRooms` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get knownRooms(): BatchSelectionHost['knownRooms'] { return this.host.knownRooms; }
  /** Đọc / ghi `maxRooms` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get maxRooms(): BatchSelectionHost['maxRooms'] { return this.host.maxRooms; }
  /** Gọi hàm `openWrite` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private openWrite(...args: Parameters<BatchSelectionHost['openWrite']>): ReturnType<BatchSelectionHost['openWrite']> { return this.host.openWrite(...args); }
  /** Đọc / ghi `readOnly` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get readOnly(): BatchSelectionHost['readOnly'] { return this.host.readOnly; }
  /** Đọc / ghi `reservation` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get reservation(): BatchSelectionHost['reservation'] { return this.host.reservation; }
  /** Đọc / ghi `rooms` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get rooms(): BatchSelectionHost['rooms'] { return this.host.rooms; }
  /** Đọc / ghi `rowViews` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get rowViews(): BatchSelectionHost['rowViews'] { return this.host.rowViews; }
  /** Đọc / ghi `systemDate` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get systemDate(): BatchSelectionHost['systemDate'] { return this.host.systemDate; }
  /** Đọc / ghi `translate` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get translate(): BatchSelectionHost['translate'] { return this.host.translate; }
  /** Gọi hàm `writeData` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private writeData(...args: Parameters<BatchSelectionHost['writeData']>): ReturnType<BatchSelectionHost['writeData']> { return this.host.writeData(...args); }
  /** SelectionModel của ô chọn lô — nối vào g-table-footer (Tổng / «Thao tác lô (n)» / ✕ Bỏ chọn) như trang danh sách; nguồn thật vẫn là `batchSelected` (trần CF-10). */
  readonly batchSelection = new SelectionModel<number>(true);

  private batchSyncing = false;

  private bulkCache: { key: string; items: BulkActionItem[] } | null = null;

  /** Đợt 4 (A-137): phòng-đơn chọn cho lô (≤ CF-10 — R-06-11-4), câu báo vượt trần, CF-10 đọc từ GetFormContext (chưa đọc ⇒ 100), phiên bản tab (tăng sau mỗi lần ghi). */
  batchSelected = new Set<number>();

  batchLimitHit = false;

  /** Ô chọn lô hiện ở dòng Booked / Checkin của đơn không chỉ đọc, khi người dùng có ít nhất một loại lô; đang sửa giá ⇒ ẩn. */
  batchSelectable(room: ReservationRoomDTO | null): boolean {
    return !!room && !this.editing && selectableRoom(room, this.readOnly) && this.batchSelectionOps.some((op) => batchOpAllowed(op, this.readOnly, (a) => this.can(a)));
  }

  /** Bật / tắt chọn một phòng-đơn; vượt CF-10 ⇒ không thêm + câu ERR-LIMIT. */
  toggleBatch(room: ReservationRoomDTO, on: boolean): void {
    if (on === this.batchSelected.has(room.id)) return;
    const next = toggleSelection(this.batchSelected, room.id, this.maxRooms);
    this.batchSelected = next.selected;
    this.batchLimitHit = next.error === 'limit';
    this.syncBatchModel();
    this.cdr.markForCheck();
  }

  /** #121: phòng-đơn CHỌN ĐƯỢC của trang đang xem — cùng điều kiện với ô tick từng dòng (đang Sửa giá / chỉ đọc / thiếu quyền ⇒ rỗng). */
  private get pageSelectableIds(): number[] { return this.rowViews.filter((r) => this.batchSelectable(r.room)).map((r) => r.id); }

  /** Trạng thái ô «chọn tất cả» (ẩn khi trang không có phòng chọn được). */
  get pageSelection(): { shown: boolean; all: boolean; some: boolean } { return pageSelectionState(this.pageSelectableIds, this.batchSelected); }

  /**
   * Bấm ô «chọn tất cả»: chọn / bỏ phòng của trang (giữ trang khác; vượt CF-10 ⇒ chọn tới trần + câu ERR-LIMIT). Chạm trần thì «một phần» trước và sau như nhau ⇒ ghi trạng thái ô vừa bấm một lượt
   * rồi mới ghi lại trạng thái thật, để ô không đứng ở «đã tích» khi chưa chọn đủ.
   */
  togglePage(on: boolean): void {
    const next = togglePageSelection(this.batchSelected, this.pageSelectableIds, on, this.maxRooms);
    this.pageClick = { all: on, some: false };
    this.cdr.detectChanges();
    this.pageClick = null;
    this.batchSelected = next.selected;
    this.batchLimitHit = next.error === 'limit';
    this.syncBatchModel();
    this.cdr.markForCheck();
  }

  /** Trạng thái Material vừa tự đặt khi bấm (chỉ trong lượt vẽ của {@link togglePage}). */
  pageClick: { all: boolean; some: boolean } | null = null;

  /** #151: phòng-đơn CHỌN ĐƯỢC của một dòng nhóm — cùng điều kiện với ô tick từng dòng. */
  groupIds(row: PriceRowView): number[] { return (row.group?.rooms ?? []).filter((r) => this.batchSelectable(r)).map((r) => r!.id); }

  /** Trạng thái ô chọn của dòng nhóm. */
  groupSelection(ids: number[]): { shown: boolean; all: boolean; some: boolean } { return pageSelectionState(ids, this.batchSelected); }

  /** #151: ô chọn ở dòng nhóm — chọn / bỏ mọi phòng chọn được của nhóm (cùng trần CF-10 và cùng cách vẽ lại như ô «chọn tất cả»). */
  toggleGroup(row: PriceRowView, on: boolean): void {
    const next = togglePageSelection(this.batchSelected, this.groupIds(row), on, this.maxRooms);
    this.groupClick = { id: row.id, all: on, some: false };
    this.cdr.detectChanges();
    this.groupClick = null;
    this.batchSelected = next.selected;
    this.batchLimitHit = next.error === 'limit';
    this.syncBatchModel();
    this.cdr.markForCheck();
  }

  groupClick: { id: number; all: boolean; some: boolean } | null = null;

  /** «Bỏ chọn» (✕ của g-table-footer xoá SelectionModel ⇒ cũng về đây). */
  clearBatch(): void { this.batchSelected = new Set<number>(); this.batchLimitHit = false; this.syncBatchModel(); }

  /** Đồng bộ SelectionModel của footer theo tập chọn lô (không phát vòng lại). */
  syncBatchModel(): void {
    this.batchSyncing = true;
    this.batchSelection.setSelection(...this.batchSelected);
    this.batchSyncing = false;
  }

  /** Footer bấm ✕ (selection.clear()) ⇒ bỏ chọn lô thật. */
  readonly batchModelSub = this.batchSelection.changed.subscribe(() => {
    if (!this.batchSyncing && this.batchSelection.isEmpty() && this.batchSelected.size > 0) { this.batchSelected = new Set<number>(); this.batchLimitHit = false; this.cdr.markForCheck(); }
  });

  /** Menu «Thao tác lô (n)» của g-table-footer: mỗi loại lô một mục (hiện theo quyền, khoá khi 0 phòng-đơn hợp lệ, nhãn kèm số) — mảng giữ nguyên khi không đổi. */
  get batchBulkActions(): BulkActionItem[] {
    const state = this.batchSelectionOps.map((op) => `${this.batchOpVisible(op) ? 1 : 0}:${this.batchOpCount(op)}`).join('|');
    if (this.bulkCache?.key === state) return this.bulkCache.items;
    const items: BulkActionItem[] = this.batchSelectionOps.map((op) => ({
      icon: 'checklist', label: `${this.translate.instant(this.batchOpKey(op))} (${this.batchOpCount(op)})`,
      show: this.batchOpVisible(op), disabled: this.batchOpCount(op) === 0, click: () => this.openBatch(op),
    }));
    this.bulkCache = { key: state, items };
    return items;
  }

  /** Nút lô hiện theo quyền (Xem trước + Chạy + lệnh đơn lẻ gốc) và chỉ bật khi có phòng-đơn chọn hợp lệ cho loại. */
  batchOpVisible(op: BatchOp): boolean { return batchOpAllowed(op, this.readOnly, (a) => this.can(a)); }

  /** Số phòng-đơn đã chọn hợp lệ cho loại (nhãn nút + khoá nút khi 0). */
  batchOpCount(op: BatchOp): number { return eligibleIds(op, [...this.knownRooms.values()], this.batchSelected).length; }

  /** Khoá i18n tên loại lô. */
  batchOpKey(op: BatchOp): string { return `reservation.batch.op.${BATCH_OP_KEYS[op]}`; }

  /** Thêm nhiều phòng / Gợi ý xếp phòng / Nhập danh sách khách theo quyền (fail-closed). */
  get addRoomsAllowed(): boolean { return batchOpAllowed(BATCH_OP.AddRooms, this.readOnly, (a) => this.can(a)); }

  /** Nút Gợi ý xếp phòng: có quyền + đơn có phòng-đơn Booked chưa gán phòng (R-06-12-17). */
  get autoAssignAllowed(): boolean {
    return batchOpAllowed(BATCH_OP.AutoAssign, this.readOnly, (a) => this.can(a))
      && (this.rooms.some((r) => r.status === RESERVATION_STATUS.Booked && !r.roomId) || ((this.counts?.booked ?? 0) > 0 && (this.counts?.unassigned ?? 0) > 0));
  }

  /** Nút Nhập danh sách khách: có quyền + đơn có phòng-đơn Booked / Checkin (R-06-13-3). */
  get importAllowed(): boolean {
    return batchOpAllowed(BATCH_OP.ImportGuests, this.readOnly, (a) => this.can(a))
      && (this.rooms.some((r) => r.status === RESERVATION_STATUS.Booked || r.status === RESERVATION_STATUS.Checkin) || (this.counts?.booked ?? 0) + (this.counts?.checkin ?? 0) > 0);
  }

  /** Mục Hàng loạt ở tab Lịch sử mở được kết quả lô khi có quyền BatchLog (R-06-11-39), kể cả đơn chỉ xem; đổi khách sạn ⇒ không. */
  get batchLogAllowed(): boolean { return !this.hotelChanged && this.can('BatchLog'); }

  /** Dữ liệu chung mở hộp lô. */
  batchData(): Record<string, unknown> {
    return { ...this.writeData(), reservationId: this.data.id, bookingReference: this.reservation?.bookingReference ?? '', systemDate: this.systemDate,
      ordererFullName: this.reservation?.ordererFullName ?? null, ordererAnonymized: this.reservation?.ordererAnonymized };   // người đặt: dải đầu hộp Nhập khách (đợt 3 UI)
  }

  /** Mở hộp lô cho loại trên các phòng-đơn đã chọn (đã lọc theo trạng thái đầu vào). */
  openBatch(op: BatchOp): void { this.openBatchFor(op, [...this.batchSelected]); }

  /** Mở hộp lô cho các phòng-đơn chỉ định (nút lô · «Việc hôm nay») — cùng quyền và cùng bộ lọc trạng thái đầu vào, không đổi ô chọn trên lưới. */
  openBatchFor(op: BatchOp, ids: readonly number[]): void {
    const known = [...this.knownRooms.values()];
    const roomIds = eligibleIds(op, known, new Set(ids));
    if (!this.batchOpVisible(op) || roomIds.length === 0) return;
    this.openWrite(ReservationBatchFormComponent, { ...this.batchData(), op, roomIds, rooms: known, rentalType: this.reservation?.rentalType ?? 0 }, 'dialog-xl');
  }

  /** Thêm nhiều phòng (bảng dòng — không cần chọn phòng-đơn). */
  openAddRooms(): void {
    if (this.addRoomsAllowed) this.openWrite(ReservationBatchFormComponent, { ...this.batchData(), op: BATCH_OP.AddRooms, roomIds: [], rooms: [...this.knownRooms.values()], rentalType: this.reservation?.rentalType ?? 0 }, 'dialog-xl');
  }

  /** Gợi ý xếp phòng (F-06-12). */
  openAutoAssign(): void { if (this.autoAssignAllowed) this.openWrite(ReservationAutoAssignFormComponent, { ...this.batchData(), rooms: [...this.knownRooms.values()], rentalType: this.reservation?.rentalType ?? 0 }, 'dialog-xl'); }   // dev chốt 2026-12-03 #3: xl; G6 tên loại phòng

  /** Nhập danh sách khách (F-06-13). */
  openImport(): void { if (this.importAllowed) this.openWrite(ReservationImportGuestsFormComponent, { ...this.batchData(), roomCount: (this.counts?.booked ?? 0) + (this.counts?.checkin ?? 0) }, 'dialog-2xl'); }   // nhóm B dev 2026-12-03 I2 / I3

  /** Tab Lịch sử: mở bảng kết quả của một lô (Thử lại / Tiếp tục theo quyền trong hộp). */
  openBatchResult(entry: { batchId: number; op: number }): void {
    if (!this.batchLogAllowed) return;
    const component = entry.op === BATCH_OP.AutoAssign ? ReservationAutoAssignFormComponent : entry.op === BATCH_OP.ImportGuests ? ReservationImportGuestsFormComponent : ReservationBatchFormComponent;
    this.openWrite(component, { ...this.batchData(), batchId: entry.batchId, op: entry.op, roomIds: [], rooms: [...this.knownRooms.values()], rentalType: this.reservation?.rentalType ?? 0 }, 'dialog-xl');
  }
}
