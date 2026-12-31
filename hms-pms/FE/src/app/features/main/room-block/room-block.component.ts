// room-block.component.ts — M1 «Danh sách khoá của MỘT phòng» (screens.yaml RoomBlockList, type: list — TRONG HỘP `dialog-xl`; fe-patterns §B17 `list-in-dialog` + hàng chip trạng thái). KHÔNG route / menu riêng (decisions #1 / #12): màn Room (#11) mở hộp này từ menu ⋮ «Khoá phòng» của dòng phòng
// và truyền sang `room` (Mã · Loại phòng · Tầng · Khu vực — đầu hộp «Khoá phòng [Mã] · …», không gọi API riêng). THEO KHÁCH SẠN (H1): khách sạn suy từ VAI TRÒ; `RoomId` đi kèm MỌI lần gọi (SearchPaged · Count · Export) — cố định theo hộp, KHÔNG là ô lọc người dùng nhập.
// Cột: STT · Loại (pill, lọc chọn MỘT) · Lý do (xuống dòng) · Ngày bắt đầu · Ngày cuối dự kiến · Ngày đóng · Trạng thái (pill: Đang hiệu lực / Quá hạn dự kiến khi `isOverdue` / Đã đóng) · Người tạo (Ngày tạo ẩn mặc định); sắp mặc định `StartDate` giảm dần rồi `Id` giảm dần do máy chủ (R-02-06-28).
// Ba cột `effectiveFrom` / `effectiveTo` / `isOverdue` do máy chủ tính — FE chỉ hiện (R-02-06-22 / 23). Hàng chip Tất cả · Đang hiệu lực · Đã đóng (mặc định Tất cả) qua MỘT dòng `initStatusChips` của lớp nền (cột `state` là enum ⇒ bản SELECT, chọn đơn — model.yaml `multiValue: false`).
// Nút trang: Khoá phòng (M2, quyền RoomBlock/Create) · Xuất Excel (quyền Export; KHÔNG Nhập Excel — decisions #5) · Đóng. Nút DÒNG: «Gia hạn» (M3 — CHỈ OutOfOrder chưa đóng, quyền Extend) · «Mở khoá» (M4 — CHỈ chưa đóng, quyền Close). KHÔNG ô chọn dòng / hàng loạt (R-02-05-43), KHÔNG nút Sửa / Xoá (R-02-06-6).
// Sau khi GHI có cảnh báo của cổng đặt phòng ⇒ M5 liệt kê từng đơn (khoá vẫn hiệu lực — UI-02-06-3). Mọi màn đơn giản ⇒ theo ux/kinds, KHÔNG nợ UI/UX, KHÔNG CSS riêng (chế độ B «cao cố định» của §B17: không tệp .scss).
// QUYỀN FAIL-CLOSED (RD-75): hành động spec khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn. GAP khung (báo `_pending`): hộp `list-in-dialog` chưa có khuôn hàng chip — ghép `g-status-chips` của lõi theo recipe B22 vào hộp.

import { Component, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef, MatDialogState } from '@angular/material/dialog';
import { Observable, firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, pageBtn, exportBtn, rowBtn,
  cellText, cellDate, cellCategory, cellPill, cellUser, cellCreatedDate, findSelect,
} from '@ui/base/base-main-module.component';
import { createBusyGuard } from '@ui/dialogs/count-confirm/count-confirm';
import { ConfirmationDialogComponent, type ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { ROOM_BLOCK_PAGE_SIZE, ROOM_BLOCK_STATE_KIND, RoomBlockDTO, RoomBlockListData, RoomBlockWarningDTO } from './room-block.model';
import { RoomBlockService } from './room-block.service';
import { ROOM_BLOCK_ROLE_ACTIONS, canClose, canExtend, closeDateOf, formatDmy, headerTitleOf, overlapCount, readSaveOutcome, systemDateOf, warningLines, withStateKind } from './room-block.util';
import { RoomBlockFormComponent } from './form/room-block-form.component';
import { RoomBlockExtendComponent } from './extend/room-block-extend.component';

@Component({
  selector: 'app-room-block',
  templateUrl: './room-block.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [RoomBlockService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomBlockComponent extends BaseMainModuleComponent<RoomBlockDTO, RoomBlockService> {
  override moduleName = 'RoomBlock';                          // = id adm.RoleController đăng ký ở SSO (script sso-074) — quyền Index · Create · Extend · Close · BatchCreate · Export
  override tableColumnSettingKey = this.moduleName;           // khoá lưu cấu hình cột
  override modulePrefix = 'room-block';                        // kebab = khoá i18n gốc = tên thư mục
  override isChangeUrl = false;                                // không đọc / ghi URL của trang Room đứng sau hộp
  override isPathToParrams = false;
  override isAutoHeightTable = false;                          // §B17 chế độ (B) cao cố định — không tệp .scss, KHÔNG CSS riêng
  override heightTable = 360;

  // Cột theo screens.yaml RoomBlockList.columns. Cột «Trạng thái» có khoá `stateKind` (nhãn DẪN RA từ `state` + `isOverdue` — xem `afterLoadData`) nhưng ô lọc gửi tham số `state` (ERoomBlockState: 0 Đang hiệu lực · 1 Đã đóng) — cùng khuôn `zoneName` → `zoneId` của Room.
  // Khoá SẮP chỉ cho cột mà máy chủ cho sắp (model.yaml search.sortableFields: Id · Type · StartDate · PlannedEndDate · ActualEndDate · CreatedDate): Lý do / Trạng thái / Người tạo `sortable: false`.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('type', { cell: cellCategory('roomBlockTypes', { pill: true, icons: { '0': 'build', '1': 'event_busy' } }), find: findSelect('roomBlockTypes', { multi: false }) }),
    col('stateKind', {
      sortable: false,
      // GAP khung (báo `_pending`): `cellCategory` chỉ tra nhãn theo GIÁ TRỊ ô nên không vẽ được «Quá hạn dự kiến» (nhãn dẫn ra từ `isOverdue` của dòng, R-02-06-23) ⇒ `cellPill` trên trường dẫn ra `stateKind`.
      // Luật PILL-01 (check:cells): chữ trong cellPill vẽ NGUYÊN VĂN, KHÔNG được là khoá i18n ⇒ chữ Việt nguyên văn (cùng nhãn do BE trả cho Loại / Trạng thái qua [CategoryEnum] — cũng chỉ có tiếng Việt).
      cell: cellPill({
        [ROOM_BLOCK_STATE_KIND.Open]: { text: 'Đang hiệu lực', icon: 'check_circle', color: 'success' },
        [ROOM_BLOCK_STATE_KIND.Closed]: { text: 'Đã đóng', icon: 'lock', color: 'muted' },
        [ROOM_BLOCK_STATE_KIND.Overdue]: { text: 'Quá hạn dự kiến', icon: 'schedule', color: 'warn' },
      }),
      find: { ...findSelect('roomBlockStates', { multi: false }), param: 'state' },
    }),
    col('reason', { width: '220px', sortable: false, cell: cellText(undefined, { wrap: true }) }),
    col('startDate', { width: '120px', cell: cellDate() }),
    col('plannedEndDate', { width: '130px', cell: cellDate() }),
    col('actualEndDate', { width: '120px', cell: cellDate() }),
    col('createdUser', { hidden: true, width: '130px', sortable: false, cell: cellUser('createdUserObject') }),
    col('createdDate', { width: '140px', hidden: true, cell: cellCreatedDate() }),   // Ngày tạo ẨN mặc định (SRS M1)
    colAction(),
  ];

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của hộp (api.yaml permission:): Index (SearchPaged · Count · GetSystemDate) · Create (CreateRoomBlock) · Extend (ExtendRoomBlock) · Close (CloseRoomBlock) · BatchCreate (khoá hàng loạt — mở từ màn Room) · Export.
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ROOM_BLOCK_ROLE_ACTIONS) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Cờ bận của bước «Mở khoá» (đọc ngày hệ thống → hộp xác nhận → CloseRoomBlock): chặn bấm lần hai khi chưa xong. */
  private readonly closeBusy = createBusyGuard();

  /**
   * Dựng hộp danh sách: gắn service + dialogRef + dữ liệu phòng vào lớp nền rồi bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`). Cột `state` là enum ⇒ bản SELECT, chọn ĐƠN (model.yaml `multiValue: false`),
   * danh mục chip đọc LƯỜI từ `categoryData.roomBlockStates`. Lời gọi `Count` gắn `roomId` (cố định theo hộp). Lớp nền tự nối cả vòng đời chip (đếm lại sau mỗi lần tải lưới trừ đổi trang / sắp xếp).
   */
  constructor(
    injector: Injector,
    private readonly dialogRef: MatDialogRef<RoomBlockComponent>,
    @Inject(MAT_DIALOG_DATA) public data: RoomBlockListData,
  ) {
    super(injector, RoomBlockService);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.initStatusChips({ param: 'state', multi: false }, () => this.categoryData?.roomBlockStates ?? [], (p) => this.service.count({ ...p, roomId: this.roomId }));
  }

  /** Cỡ trang MẶC ĐỊNH của hộp = 50 (R-02-06-28; model.yaml listStandard.pageSize.default): ghi đè accessor của lớp nền — dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. Máy chủ kẹp tối đa 100. */
  protected override get defaultPageSize(): number { return ROOM_BLOCK_PAGE_SIZE; }

  /** Id phòng đang mở hộp (cố định theo hộp). */
  get roomId(): number {
    return this.data.room.id;
  }

  /** Đầu hộp: «Khoá phòng [Mã] · [Loại phòng] · [Tầng] · [Khu vực]» (bỏ phần trống). */
  get titleText(): string {
    return headerTitleOf(this.translate.instant('room-block.title', { code: this.data.room.code }), this.data.room);
  }

  /** Lưới nạp từ SearchPaged KÈM `roomId` (bắt buộc, cố định theo hộp — máy chủ trả «Dữ liệu không tồn tại» nếu thiếu / phòng khách sạn khác). Mảng lọc → chuỗi phân cách dấu phẩy (BE binder). */
  override searchPageApi(): Observable<any> {
    return this.service.searchPaged({ ...this.convertArrayParamsToString(this.params), roomId: this.roomId });
  }

  /** Xuất Excel danh sách khoá của phòng đang mở theo bộ lọc / chip đang áp (POST /Export { search }, quyền Export): ghi đè để `search` luôn mang `roomId` (máy chủ đòi RoomId trong Search). */
  override exportExcel(): void {
    this.runExport({ search: { ...this.params, roomId: this.roomId } }, this.defaultExportFileName());
  }

  /** Sau MỖI lần tải lưới thành công: gắn nhãn Trạng thái dẫn ra (`stateKind`: Đang hiệu lực / Quá hạn dự kiến / Đã đóng) vào từng dòng — thay bằng mảng MỚI trước khi lưới vẽ. */
  override afterLoadData(): void {
    super.afterLoadData();
    this.listData = withStateKind(this.listData);
  }

  // Nút trang theo screens.yaml: Khoá phòng (M2, chính; quyền Create) · Xuất Excel (POST /Export, quyền Export, gửi bộ lọc đang áp). KHÔNG Nhập Excel, KHÔNG Lịch sử cả module ở đây (hộp con của dòng phòng). Đóng = nút chân hộp / ×.
  get pageActions() {
    return [
      pageBtn('lock', this.translate.instant('room-block.lockRoom'), () => this.openLock(), { role: this.roleKey.Create, primary: true, out: true }),
      exportBtn(() => this.exportExcel(), this.roleKey.Export),
    ];
  }

  // Nút DÒNG: «Gia hạn» (CHỈ OutOfOrder chưa đóng — `canExtend`; quyền Extend) · «Mở khoá» (CHỈ chưa đóng — `canClose`; quyền Close; nhãn «Mở khoá», UI-02-06-2). KHÔNG Sửa / Xoá (R-02-06-6).
  get rowActions() {
    return [
      rowBtn('event_repeat', (el: RoomBlockDTO) => this.openExtend(el), { label: this.translate.instant('room-block.extend'), tooltip: this.translate.instant('room-block.extend'), role: this.roleKey.Extend, out: true, show: (el: RoomBlockDTO) => canExtend(el) }),
      rowBtn('lock_open', (el: RoomBlockDTO) => void this.closeRow(el), { label: this.translate.instant('room-block.unlock'), tooltip: this.translate.instant('room-block.unlock'), role: this.roleKey.Close, out: true, show: (el: RoomBlockDTO) => canClose(el) }),
    ];
  }

  /** Không có hành động hàng loạt: hộp KHÔNG có ô chọn dòng (R-02-05-43; batchActions.presets rỗng — DEVIATION D2 của spec). Khoá HÀNG LOẠT mở từ thanh hàng loạt của màn Room, không phải ở đây. */
  get bulkActions() { return []; }

  /** Đóng hộp danh sách, không trả kết quả. */
  close(): void { this.dialogRef.close(); }

  // ── KHOÁ / GIA HẠN / MỞ KHOÁ ─────────────────────────────────────────────────

  /** Mở M2 «Hộp khoá phòng» (`dialog-md`) cho phòng của hộp. Hộp đóng kèm phong bì thành công ⇒ tải lại danh sách (chip đếm lại) và — khi có cảnh báo — mở M5. Đóng không lưu ⇒ không làm gì; hộp thấy danh sách đã cũ ⇒ gọi `refreshFromDialog`. */
  openLock(): void {
    this.openEditDialogAny(RoomBlockFormComponent, null, 'dialog-md', (res: unknown) => this.afterWrite(res), { room: this.data.room, refreshList: this.refreshFromDialog });
  }

  /** Mở M3 «Hộp gia hạn» (`dialog-md`) cho khoá `row` (khoá cũ đi cùng `data.dto`). Hộp đóng kèm phong bì ⇒ như `openLock`. Tham số: `row` dòng khoá OutOfOrder chưa đóng. */
  openExtend(row: RoomBlockDTO): void {
    this.openEditDialogAny(RoomBlockExtendComponent, row, 'dialog-md', (res: unknown) => this.afterWrite(res), { room: this.data.room, refreshList: this.refreshFromDialog });
  }

  /**
   * Hộp M2 / M3 báo danh sách đã cũ (ERR-STATE · đóng hộp khi lần bấm chưa rõ kết quả): nạp lại. Tham số: `saved` phong bì thành công về SAU khi hộp đã đóng ⇒ làm như hộp đóng có lưu (kể cả mở M5).
   * Danh sách này cũng đã đóng ⇒ bỏ qua. Hàm mũi tên để truyền thẳng vào dữ liệu hộp.
   */
  private readonly refreshFromDialog = (saved?: unknown): void => {
    if (this.dialogRef.getState() !== MatDialogState.OPEN) return;
    if (saved) this.afterWrite(saved);
    else this.searchPage();
  };

  /**
   * Sau khi M2 / M3 đóng: có phong bì (đã ghi) ⇒ tải lại danh sách + đếm lại chip, rồi nếu `Data.Warnings` không rỗng ⇒ mở M5 (khoá VẪN hiệu lực). Đóng không lưu (không phong bì) ⇒ không làm gì. Tham số: `res` phong bì hoặc undefined.
   */
  private afterWrite(res: unknown): void {
    if (!res) return;
    this.searchPage();
    const outcome = readSaveOutcome(res);
    if (outcome.ok && outcome.warnings.length > 0) void this.showWarnings(outcome.warnings);
  }

  /**
   * Mở M5 «Hộp cảnh báo sau khi khoá» (SAU khi ghi — UI-02-06-3): liệt kê từng dòng `Data.Warnings`; CHỈ nút Đóng; khoá vẫn hiệu lực. Có đơn đặt trước trùng thời gian khoá ⇒ tiêu đề nêu SỐ đơn trùng + lời nhắc xếp lại phòng;
   * chỉ có khách sắp trả phòng hoặc ghi chú thiếu phòng ⇒ tiêu đề «có điều cần lưu ý», không nhắc xếp lại phòng (không có gì trùng).
   * Tham số: `warnings` cảnh báo đã làm sạch (khác rỗng). Tác dụng phụ: mở hộp xác nhận chỉ-đóng và chờ người dùng đóng.
   */
  private async showWarnings(warnings: RoomBlockWarningDTO[]): Promise<void> {
    const more = (n: number) => this.translate.instant('room-block.warn.more', { n });
    const lines = warningLines(warnings, 10, this.translate.instant('room-block.warn.noCode'), more);
    const overlaps = overlapCount(warnings);
    const data: ConfirmationDialogData = {
      title: overlaps > 0 ? this.translate.instant('room-block.warn.title', { n: overlaps }) : this.translate.instant('room-block.warn.titleNote'),
      message: [...lines, this.translate.instant(overlaps > 0 ? 'room-block.warn.footer' : 'room-block.warn.footerNote')].join('\n'),
      variant: 'warn',
      hideCancel: true,
      okLabel: this.translate.instant('room-block.warn.ok'),
    };
    await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] }).afterClosed(), { defaultValue: false });
  }

  /**
   * «Mở khoá» một khoá (M4; K80 CloseRoomBlock; R-02-06-15 / 16): đọc ngày hệ thống (để hộp nêu NGÀY đóng — lỗi đọc ⇒ câu chung không kèm ngày), mở hộp xác nhận (`warn`: tiêu đề + MỘT câu «Phòng nhận khách lại từ …» — dev 2026-12-24; nút chính KHÔNG nguy hiểm; «Huỷ» ⇒ không đóng), rồi gọi CloseRoomBlock.
   * Thành công ⇒ toast + tải lại; lỗi chặn (vd ERR-STATE «Khoá này đã được đóng») ⇒ toast cảnh báo câu của máy chủ + TẢI LẠI danh sách. Có cờ bận chặn bấm lần hai. Tham số: `row` dòng khoá chưa đóng.
   * Tác dụng phụ: GET /GetSystemDate, mở hộp xác nhận, POST /CloseRoomBlock, tải lại lưới.
   */
  async closeRow(row: RoomBlockDTO): Promise<void> {
    await this.closeBusy.run(async () => {
      const systemDate = await this.readSystemDate();
      const closeDate = closeDateOf(row.startDate, systemDate);
      const typeName = (this.categoryData?.roomBlockTypes ?? []).find((t: { id: number }) => t.id === row.type)?.name ?? '';
      const params = { type: typeName, code: this.data.room.code, start: formatDmy(row.startDate), reason: row.reason, date: formatDmy(closeDate) };
      const data: ConfirmationDialogData = {
        title: this.translate.instant('room-block.close.title', params),
        message: this.translate.instant(closeDate ? 'room-block.close.effectDate' : 'room-block.close.effectNoDate', params),
        variant: 'warn',
        icon: 'lock_open',
        okLabel: this.translate.instant('room-block.unlock'),
        okColor: 'primary',
        cancelLabel: this.translate.instant('room-block.cancel'),
      };
      const ok = (await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] }).afterClosed(), { defaultValue: false })) === true;
      if (!ok) return;
      try {
        const res = await firstValueFrom(this.service.closeRoomBlock(row.id));
        const m = this.responseAdapter.mutation(res);
        if (m.ok) this.gSnack.success({ title: this.translate.instant('room-block.close.done') });
        else this.gSnack.warn({ title: m.message || this.translate.instant('room-block.close.failed') });
      } catch {
        // lỗi mạng / HTTP: interceptor chung đã báo
      }
      this.searchPage();   // luôn tải lại — «Khoá này đã được đóng» (ERR-STATE) ⇒ danh sách phản ánh trạng thái thật (R-02-06-16)
    });
  }

  /** Đọc ngày hệ thống một lần cho hộp xác nhận «Mở khoá» (GET /GetSystemDate): phong bì lỗi / lỗi mạng ⇒ null (hộp dùng câu chung không kèm ngày; máy chủ vẫn tự tính ngày đóng). Trả về: `yyyy-MM-dd` hoặc null. */
  private async readSystemDate(): Promise<string | null> {
    try {
      const res = await firstValueFrom(this.service.getSystemDate());
      return this.responseAdapter.mutation(res).ok ? systemDateOf(this.responseAdapter.payload<unknown>(res)) : null;
    } catch {
      return null;
    }
  }
}
