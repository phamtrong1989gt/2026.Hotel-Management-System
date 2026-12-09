// housekeeping.component.ts — màn chủ «Buồng phòng» (screens.yaml HousekeepingList, type: list; route FE `housekeeping` = RouterLink của adm.RoleController Housekeeping, script sso-105).
// ĐIỂM VÀO của M1–M4 (decisions #1: Lịch / Bảng phòng F-05-01 / 02 chưa sinh) — KHÔNG thêm tính năng: lưới phòng đang sử dụng (máy chủ áp tập hiển thị R-05-03-6), hàng chip theo trạng thái buồng phòng (chọn nhiều),
// nút dòng «Đổi trạng thái buồng phòng» (M1), hàng loạt «Đặt trạng thái buồng phòng» (M3) + «Chọn tất cả theo bộ lọc» (SelectAll — R-05-03-16), nút trang «Chế độ gọn» (M2: năm nút ct-choice-group mỗi hàng — R-05-03-14).
// Quyền (RD-75, fail-closed): Index (đọc) · Update (K65 — mọi lệnh ghi). Thiếu Update ⇒ M1 chỉ đọc, ẩn hàng loạt / đổi nhanh. Không Thêm / Xoá / Xuất / Nhập (R-05-03-3, A-117 mục 5).

import { Component, Injector, ChangeDetectionStrategy, OnDestroy } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  pageBtn, rowBtn, bulkBtn,
  cellName, cellText, cellCategory, cellDateTime, findText, findSelect,
} from '@ui/base/base-main-module.component';
import {
  HK_QUICK_ORDER, HK_STATUS_ICONS, HOUSEKEEPING_PAGE_SIZE, HousekeepingRoomDTO, HousekeepingSelectAllDTO, HousekeepingSelectionDTO,
} from './housekeeping.model';
import { HousekeepingService } from './housekeeping.service';
import { UpdateOutcomeKind, buildQuickPayload, quickMessageKey, readUpdateOutcome } from './housekeeping.util';
import { HousekeepingEditComponent } from './edit/housekeeping-edit.component';
import { HousekeepingBatchComponent } from './batch/housekeeping-batch.component';

/** Dòng thông báo ngắn dưới một hàng ở chế độ gọn. */
interface QuickNote {
  kind: UpdateOutcomeKind;
  text: string;
}

@Component({
  selector: 'app-housekeeping',
  templateUrl: './housekeeping.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [HousekeepingService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class HousekeepingComponent extends BaseMainModuleComponent<HousekeepingRoomDTO, HousekeepingService> implements OnDestroy {
  override moduleName = 'Housekeeping';                  // = id adm.RoleController (script sso-105) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'housekeeping';

  /** Thứ tự + biểu tượng năm nút đổi nhanh (M2). */
  readonly quickOrder = HK_QUICK_ORDER;
  readonly statusIcons = HK_STATUS_ICONS;

  /** Chế độ gọn (M2) đang bật. */
  compact = false;

  /** Hàng đang chờ kết quả đổi nhanh (khoá nhóm nút của hàng đó). */
  readonly busyRows = new Set<number>();

  /** Dòng thông báo ngắn dưới hàng (theo Id phòng). */
  readonly quickNotes = new Map<number, QuickNote>();

  /** Số lần hàng đã nhận kết quả đổi nhanh — đổi khoá `track` để nhóm nút vẽ lại đúng giá trị máy chủ (ERR-BUSY giữ nhãn cũ — R-05-03-14). */
  readonly quickVersion = new Map<number, number>();

  /** Màn đã rời (dừng xử lý kết quả về muộn — lessons #25). */
  private destroyed = false;

  // Cột theo screens.yaml HousekeepingList.columns: ô chọn · STT · Mã (sticky, ô tìm) · Khu vực · Tầng · Loại phòng (chỉ hiện — KHÔNG ô lọc: ô chọn có phạm vi của module Phòng đòi quyền Room/Index mà nhân viên buồng phòng
  // có thể không có, decisions #13) · Buồng phòng (pill + ô lọc chọn nhiều — cột của chip) · Ghi chú · Cập nhật lần cuối.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('code', { codeLength: 10, sticky: true, cell: cellName(), find: findText() }),
    col('zoneName', { width: '160px', sortable: false, cell: cellText() }),
    col('floorName', { width: '140px', sortable: false, cell: cellText() }),
    col('roomTypeName', { width: '160px', sortable: false, cell: cellText() }),
    col('housekeepingStatus', { width: '170px', cell: cellCategory('housekeepingStatuses', { pill: true, icons: HK_STATUS_ICONS }), find: findSelect('housekeepingStatuses', { multi: true }) }),
    col('housekeepingNote', { width: '240px', sortable: false, cell: cellText() }),
    col('housekeepingUpdatedAt', { width: '160px', cell: cellDateTime() }),
    colAction(),
  ];

  /** FAIL-CLOSED quyền (RD-75): quyền spec khai mà SSO chưa có RoleAction nhận khoá giả ⇒ nút ẩn thay vì bấm ra 403. Quyền của màn: Index · Update. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Update']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Dựng màn: hàng chip theo cột ENUM `housekeepingStatus` (statusChips.field), CHỌN NHIỀU, danh mục từ categoryData `housekeepingStatuses`; đếm qua GET /Count. */
  constructor(injector: Injector) {
    super(injector, HousekeepingService);
    this.initStatusChips({ param: 'housekeepingStatus', multi: true }, () => this.categoryData?.['housekeepingStatuses'] ?? [], (p) => this.service.count(p));
  }

  /** Cỡ trang mặc định 50 (DC-14; BE kẹp tối đa 100). */
  protected override get defaultPageSize(): number { return HOUSEKEEPING_PAGE_SIZE; }

  /** Rời màn: không xử lý kết quả đổi nhanh về muộn. */
  ngOnDestroy(): void {
    this.destroyed = true;
  }

  // Nút trang: Chế độ gọn (M2) · Chọn tất cả theo bộ lọc → M3 · Lịch sử (lõi) · nút chuẩn · Trợ giúp.
  get pageActions() {
    return [
      pageBtn(this.compact ? 'table_rows' : 'view_agenda', this.translate.instant(this.compact ? 'housekeeping.action.tableMode' : 'housekeeping.action.compactMode'), () => this.toggleCompact(), { role: this.roleKey.Index }),
      pageBtn('select_all', this.translate.instant('housekeeping.action.selectAllFiltered'), () => this.openBatchForFilter(), { role: this.roleKey.Update }),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: «Đổi trạng thái buồng phòng» (mở M1 — chỉ đọc khi thiếu Update, R-05-03-38) + Lịch sử.
  get rowActions() {
    return [
      rowBtn('edit_note', (el: HousekeepingRoomDTO) => this.openRoom(el), { label: this.translate.instant('housekeeping.action.update'), role: this.roleKey.Index, readSafe: true }),
      this.historyRowAction,
    ];
  }

  // Menu «Hành động (N)»: Đặt trạng thái buồng phòng cho các dòng đã chọn (M3).
  get bulkActions() {
    return [
      bulkBtn('rule', this.translate.instant('housekeeping.action.batch'), () => this.openBatchForSelected(), { role: this.roleKey.Update }),
    ];
  }

  /** Tên dòng ở hộp lô / báo cáo: mã phòng. */
  protected override bulkItemName(item: any): string {
    return item?.code ?? item?.id;
  }

  /** Bật / tắt chế độ gọn (M2) — cùng dữ liệu lưới, chỉ đổi cách vẽ. */
  toggleCompact(): void {
    this.compact = !this.compact;
    this.quickNotes.clear();
  }

  /** Mở hộp M1 cho một phòng (`dialog-md`); hộp tự nạp lại phòng mới nhất (GetById). Đóng sau khi lưu ⇒ tải lại lưới + chip. */
  openRoom(el: HousekeepingRoomDTO | null): void {
    if (!el) return;
    this.openEditDialog(HousekeepingEditComponent, el, 'dialog-md');
  }

  /** Mở hộp lô M3 cho các dòng ĐANG HIỆN đã chọn — giá trị mong đợi = trạng thái đang hiện ở lưới (R-05-03-16; lessons #19). */
  openBatchForSelected(): void {
    const rooms: HousekeepingSelectionDTO[] = this.selection.selected.map((x) => ({ roomId: x.id, code: x.code, housekeepingStatus: x.housekeepingStatus }));
    this.openBatch(rooms);
  }

  /**
   * «Chọn tất cả theo bộ lọc»: máy chủ trả Id + mã + trạng thái đang lưu của phòng khớp bộ lọc đang áp (R-05-03-16), cắt 1000 ở CSDL kèm cờ «bị cắt» ⇒ cảnh báo rằng chỉ 1000 phòng đầu (theo mã) được đặt, rồi mở M3.
   */
  async openBatchForFilter(): Promise<void> {
    const params = { ...this.convertArrayParamsToString(this.params) } as Record<string, unknown>;
    delete params['pageIndex'];
    delete params['pageSize'];
    const res = await firstValueFrom(this.service.selectAll(params));
    if (this.destroyed) return;
    const payload = this.responseAdapter.payload<HousekeepingSelectAllDTO>(res);
    const rows = payload?.rooms ?? [];
    if (!rows.length) {
      this.gSnack.warn({ title: this.translate.instant('housekeeping.batch.nothingSelected') });
      return;
    }
    if (payload?.truncated) this.gSnack.warn({ title: this.translate.instant('housekeeping.batch.truncated', { n: rows.length }) });
    this.openBatch(rows);
  }

  /** Mở M3 (`dialog-xl`); đóng hộp (kể cả khi lô còn chạy) ⇒ tải lại lưới + chip. */
  private openBatch(rooms: HousekeepingSelectionDTO[]): void {
    if (!rooms.length) return;
    this.openEditDialogAny(HousekeepingBatchComponent, { rooms }, 'dialog-xl', () => {
      this.selection.clear();
      this.searchPage();
    });
  }

  /**
   * Đổi nhanh ở chế độ gọn (M2 — R-05-03-14): MỘT lệnh QuickUpdate, giá trị mong đợi = giá trị đang hiện ở hàng, ghi chú giữ nguyên; khoá nhóm nút của hàng trong lúc chờ.
   * Kết quả hiện ngay ở hàng: OK / NO_CHANGE / ERR-STATE đặt lại nhãn theo giá trị máy chủ trả (ERR-STATE = nạp lại hàng); ERR-BUSY giữ nhãn cũ; luôn một dòng thông báo ngắn dưới hàng.
   */
  async quickSet(row: HousekeepingRoomDTO, status: number): Promise<void> {
    if (!row || this.busyRows.has(row.id) || !this.hasRole(this.roleKey.Update)) return;
    this.busyRows.add(row.id);
    try {
      const res = await firstValueFrom(this.service.quickUpdate(buildQuickPayload(row, status)));
      if (this.destroyed) return;
      const outcome = readUpdateOutcome(res);
      const live = this.listData.find((x) => x.id === row.id);   // hàng có thể đã bị tải lại trong lúc chờ
      if (live && outcome.status !== null && outcome.kind !== 'busy') live.housekeepingStatus = outcome.status;
      this.quickNotes.set(row.id, { kind: outcome.kind, text: outcome.message || this.translate.instant(quickMessageKey(outcome.kind)) });
    } catch {
      if (!this.destroyed) this.quickNotes.set(row.id, { kind: 'error', text: this.translate.instant(quickMessageKey('error')) });
    } finally {
      this.busyRows.delete(row.id);
      this.quickVersion.set(row.id, (this.quickVersion.get(row.id) ?? 0) + 1);
      if (!this.destroyed) this.cdr.markForCheck();
    }
  }

  /** Danh mục năm nút đổi nhanh (id + nhãn ngắn từ i18n) theo thứ tự M2. */
  get quickOptions(): { id: number; name: string }[] {
    return this.quickOrder.map((id) => ({ id, name: this.translate.instant(`housekeeping.quickLabel.${id}`) }));
  }
}
