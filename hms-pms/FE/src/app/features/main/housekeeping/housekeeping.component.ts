// housekeeping.component.ts — màn chủ «Buồng phòng» (screens.yaml HousekeepingList, type: list; route FE `housekeeping` = RouterLink của adm.RoleController Housekeeping, script sso-105).
// ĐIỂM VÀO của M1, M3, M4 (decisions #1) — lưới phòng đang sử dụng (máy chủ áp tập hiển thị R-05-03-6), hàng chip theo trạng thái buồng phòng (chọn nhiều), ô lọc ở MỌI cột + «Bộ lọc» nâng cao của lõi,
// nút dòng «Đổi trạng thái buồng phòng» (M1) + «Lịch sử» hiện THẲNG (không menu ⋮), nút «Đặt trạng thái (N phòng)» ở chân bảng (M3) cho các phòng đã tích. KHÔNG nút đặt trạng thái cho mọi phòng theo bộ lọc (dev 2026-12-11, decisions #25).
// KHÔNG còn «Chế độ gọn» / đổi nhanh ở màn này (dev 2026-12-11, decisions #25) — API QuickUpdate giữ cho Sơ đồ phòng.
// Quyền (RD-75, fail-closed): Index (đọc) · Update (K65 — mọi lệnh ghi). Thiếu Update ⇒ M1 chỉ đọc, ẩn hàng loạt. Không Thêm / Xoá / Xuất / Nhập (R-05-03-3, A-117 mục 5).

import { Component, Injector, ChangeDetectionStrategy, OnDestroy } from '@angular/core';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  rowBtn,
  cellName, cellText, cellCategory, cellDateTime, findText, findSelect, findDateRange,
} from '@ui/base/base-main-module.component';
import {
  HK_STATUS_ICONS, HOUSEKEEPING_PAGE_SIZE, HousekeepingOptionDTO, HousekeepingRoomDTO, HousekeepingSelectionDTO,
} from './housekeeping.model';
import { HousekeepingService } from './housekeeping.service';
import { HousekeepingEditComponent } from './edit/housekeeping-edit.component';
import { HousekeepingBatchComponent } from './batch/housekeeping-batch.component';
import { HkStatusChipComponent } from '../../shared/hk-status-chip.component';

@Component({
  selector: 'app-housekeeping',
  templateUrl: './housekeeping.component.html',
  imports: [SharedModule, GEmptyStateComponent, HkStatusChipComponent],
  providers: [HousekeepingService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class HousekeepingComponent extends BaseMainModuleComponent<HousekeepingRoomDTO, HousekeepingService> implements OnDestroy {
  override moduleName = 'Housekeeping';                  // = id adm.RoleController (script sso-105) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'housekeeping';

  /** Biểu tượng trạng thái buồng cho ô `#cellTpl`. */
  readonly hkIcons = HK_STATUS_ICONS;

  /** Màn đã rời (bỏ kết quả về muộn — lessons #25). */
  private destroyed = false;

  // Cột theo screens.yaml HousekeepingList.columns: ô chọn · STT · Mã (sticky) · Khu vực · Tầng · Loại phòng · Buồng phòng (pill + chọn nhiều — cột của chip) · Ghi chú · Cập nhật lần cuối (khoảng ngày).
  // Ba ô chọn vị trí đọc danh sách màn NẠP SẴN từ API tra của CHÍNH module (quyền Housekeeping/Index — người không có quyền module Phòng vẫn lọc được, decisions #25): mở ô là thấy đủ, «Bộ lọc nâng cao» cũng đọc được; Tầng thu hẹp theo Khu vực đang lọc.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('code', { codeLength: 10, sticky: true, cell: cellName(), find: findText() }),
    col('housekeepingStatus', { width: '140px', cell: cellCategory('housekeepingStatuses', { pill: true, icons: HK_STATUS_ICONS }), find: findSelect('housekeepingStatuses', { multi: true }) }),
    col('zoneName', { width: '110px', sortable: false, cell: cellText(), find: { type: 'select', param: 'zoneId', label: 'displayName', items: () => this.zoneOptions } }),
    col('floorName', { width: '100px', sortable: false, cell: cellText(), find: { type: 'select', param: 'floorId', label: 'displayName', items: () => this.floorOptions, dependsOn: 'zoneId', dependsFk: 'zoneId' } }),
    col('roomTypeName', { width: '120px', sortable: false, cell: cellText(), find: { type: 'select', param: 'roomTypeId', label: 'displayName', items: () => this.roomTypeOptions } }),
    col('housekeepingNote', { width: '140px', sortable: false, cell: cellText(), find: findText() }),
    col('housekeepingUpdatedAt', { width: '150px', cell: cellDateTime(), find: findDateRange({ compact: true }) }),
    colAction(),
  ];

  /** Danh sách của ba ô lọc vị trí (rỗng tới khi {@link loadOptions} về). */
  zoneOptions: HousekeepingOptionDTO[] = [];
  floorOptions: HousekeepingOptionDTO[] = [];
  roomTypeOptions: HousekeepingOptionDTO[] = [];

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

  /** Dựng màn: vòng đời lớp nền rồi nạp danh sách của ba ô lọc vị trí. */
  override ngOnInit() {
    super.ngOnInit();
    this.loadOptions();
  }

  /** Đổi khách sạn / vai trò / tài khoản (lessons #25): bỏ danh sách của khách sạn cũ rồi nạp lại. */
  protected override onContextChanged(change: ContextChange): void {
    this.zoneOptions = [];
    this.floorOptions = [];
    this.roomTypeOptions = [];
    this.loadOptions();
  }

  /** Nạp ba danh sách (GET SearchZones · SearchFloors · SearchRoomTypes); đáp ứng của vai trò cũ hoặc về sau khi rời màn thì bỏ. */
  private loadOptions(): void {
    if (!this.hasRole(this.roleKey['Index'])) return;
    const turn = this.roleContext.currentDepartment;
    const load = (action: 'SearchZones' | 'SearchFloors' | 'SearchRoomTypes', apply: (list: HousekeepingOptionDTO[]) => void): void => {
      this.service.searchOptions(action).subscribe({
        next: (res) => {
          if (this.destroyed || turn !== this.roleContext.currentDepartment) return;
          apply(this.responseAdapter.payload<HousekeepingOptionDTO[]>(res) ?? []);
          this.cdr.markForCheck();
        },
      });
    };
    load('SearchZones', (list) => { this.zoneOptions = list; });
    load('SearchFloors', (list) => { this.floorOptions = list; });
    load('SearchRoomTypes', (list) => { this.roomTypeOptions = list; });
  }

  /** Rời màn: kết quả về muộn không được áp. */
  ngOnDestroy(): void {
    this.destroyed = true;
  }

  /** Cỡ trang mặc định 50 (DC-14; BE kẹp tối đa 100). */
  protected override get defaultPageSize(): number { return HOUSEKEEPING_PAGE_SIZE; }

  // Nút trang: Lịch sử (lõi) · nút chuẩn · Trợ giúp.
  get pageActions() {
    return [this.historyPageAction, ...this.basePageActions, this.baseHelpAction];
  }

  // Nút dòng: HIỆN THẲNG (out) — «Đổi trạng thái buồng phòng» (mở M1 — chỉ đọc khi thiếu Update, R-05-03-38) + Lịch sử; không còn menu ⋮.
  get rowActions() {
    return [
      rowBtn('edit_note', (el: HousekeepingRoomDTO) => this.openRoom(el), { tooltip: this.translate.instant('housekeeping.action.update'), role: this.roleKey.Index, readSafe: true, out: true }),
      { ...this.historyRowAction, out: true },
    ];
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

  /** Mở M3 (`dialog-md`; hộp tự nới `dialog-xl` khi sang bảng kết quả); đóng hộp (kể cả khi lô còn chạy) ⇒ tải lại lưới + chip. */
  private openBatch(rooms: HousekeepingSelectionDTO[]): void {
    if (!rooms.length) return;
    this.openEditDialogAny(HousekeepingBatchComponent, { rooms }, 'dialog-md', () => {
      this.selection.clear();
      this.searchPage();
    });
  }
}
