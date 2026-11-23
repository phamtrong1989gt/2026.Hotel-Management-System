// shift-definition.component.ts — S1 «Danh mục ca» (screens.yaml ShiftDefinitionList: type list; F-10-09 M10-F09-VIEW; prep-prompt «DEV CHỐT 2026-11-23» mục 4–5).
// Cột: STT · Tên · Giờ bắt đầu · Giờ kết thúc · Qua nửa đêm (tính ra) · Thứ tự · Trạng thái (pill «Đang dùng» / «Ngừng dùng» — UI-10-09-1, chữ NGUYÊN VĂN của SRS nên dùng cellBoolPill, KHÔNG preset «Sử dụng») · Số ca làm việc đã chọn (tính ra) · Ngày tạo · Ngày sửa (ẩn mặc định).
// Hàng tìm ở TIÊU ĐỀ CỘT chỉ có Tên + Trạng thái (UI-10-09-8). Sắp mặc định do máy chủ (Order, StartTime, Id tăng dần — R-10-09-21). Hàng chip: Tất cả · Đang dùng · Ngừng dùng (cột `isActive`, bool ⇒ chọn đơn).
// Nút trang: Thêm ca (quyền Create) · Xuất Excel (Export) · Nhập Excel (Edit — R67 buộc) · Lịch sử · Làm mới. Nút dòng: Sửa (bấm đúp cũng mở) · Ngừng dùng (CHỈ dòng Đang dùng) · Dùng lại (CHỈ dòng Ngừng dùng) — làm NGAY, KHÔNG hộp xác nhận (UI-10-09-3).
// KHÔNG ô chọn dòng / hàng loạt / Xoá (mỗi lệnh ghi cần ExpectedUpdatedDate + RequestId riêng; R-10-09-3). Mỗi lần bấm Ngừng dùng / Dùng lại = MỘT ý định: RequestId giữ khi bấm lại (lỗi mạng), đổi sau Thành công / ERR-STATE (R-10-09-15);
// mốc ExpectedUpdatedDate là `updatedDate` NGUYÊN CHUỖI của DÒNG người dùng đang thấy (R-10-09-16) — người khác đã đổi ⇒ ERR-STATE ⇒ toast + nạp lại danh sách.

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction,
  pageBtn, exportBtn, importBtn, editRow, rowBtn,
  cellName, cellText, cellBoolText, cellBoolPill, cellCreatedDate, cellUpdatedDate, findText, findBool,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import { SHIFT_DEFINITION_PAGE_SIZE, ShiftDefinitionDTO } from './shift-definition.model';
import { ShiftDefinitionService } from './shift-definition.service';
import { buildActivePayload, canDeactivate, canReactivate, intentRequestId, readSaveOutcome } from './shift-definition.util';
import { ShiftDefinitionEditComponent } from './edit/shift-definition-edit.component';

@Component({
  selector: 'app-shift-definition',
  templateUrl: './shift-definition.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [ShiftDefinitionService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftDefinitionComponent extends BaseMainModuleComponent<ShiftDefinitionDTO, ShiftDefinitionService> {
  override moduleName = 'ShiftDefinition';              // = id adm.RoleController đăng ký ở SSO (script sso-077) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;     // khoá lưu cấu hình cột
  override modulePrefix = 'shift-definition';           // kebab = khoá i18n gốc = tên thư mục

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('name', { sticky: true, cell: cellName(), find: findText() }),
    // Hai cột giờ THUẦN «HH:mm» (chuỗi, KHÔNG phải ngày ISO): máy canh UI-07 đoán theo TÊN cột (…Time) nên khai khoá cột `startTimeText` / `endTimeText` + `field` = trường thật (GAP, decisions #21); không sắp được ở cột này (thứ tự mặc định đã theo giờ bắt đầu).
    col('startTimeText', { field: 'startTime', label: 'shift-definition.startTime', width: '130px', sortable: false, cell: cellText() }),
    col('endTimeText', { field: 'endTime', label: 'shift-definition.endTime', width: '130px', sortable: false, cell: cellText() }),
    col('isOvernight', { width: '140px', sortable: false, cell: cellBoolText() }),
    col('order', { width: '110px', cell: cellText() }),
    col('isActive', { width: '150px', cell: cellBoolPill('Đang dùng', 'Ngừng dùng', 'success', 'muted'), find: findBool() }),   // chữ NGUYÊN VĂN của SRS (UI-10-09-1; PILL-01 cấm KHOÁ i18n, không cấm chữ thật)
    col('usedCount', { width: '190px', sortable: false, cell: cellText() }),
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /** Bổ sung khoá «không có vai trò» khi controller đã đăng ký ở SSO mà vai trò hiện tại thiếu quyền ⇒ nút ẩn thay vì hiện rồi bị 403. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Create', 'Edit', 'Deactivate', 'Reactivate', 'Export']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Mã ý định theo (dòng, hướng) của nút Ngừng dùng / Dùng lại — giữ khi bấm lại, xoá sau Thành công / ERR-STATE. */
  private readonly intents = new Map<string, string>();

  /** Id các dòng đang gọi API — chặn bấm đúp. */
  private readonly busyIds = new Set<number>();

  /** Dựng màn: gắn dịch vụ + nối hàng chip trạng thái (cột `isActive`, bool chọn đơn) với GET Count. */
  constructor(injector: Injector) {
    super(injector, ShiftDefinitionService);
    this.initStatusChips({ param: 'isActive', boolParam: true, multi: false }, () => this.chipOptions(), (p) => this.service.count(p));
  }

  /** Hai chip trạng thái bool (id 1 = Đang dùng, 0 = Ngừng dùng) — nhãn qua i18n của module (UI-10-09-1, KHÁC nhãn chuẩn «Sử dụng / Ngừng sử dụng»). */
  private chipOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('shift-definition.chipOn') }, { id: 0, name: this.translate.instant('shift-definition.chipOff') }];
  }

  /** Cỡ trang mặc định 50 (R-10-09-21; máy chủ kẹp tối đa 100). */
  protected override get defaultPageSize(): number { return SHIFT_DEFINITION_PAGE_SIZE; }

  /** Nút trang: «Thêm ca» (UI-10-09-2) · Xuất Excel · Nhập Excel (quyền Edit — bảng R67 buộc) · Lịch sử · Làm mới / trợ giúp của lớp nền. */
  get pageActions() {
    return [
      pageBtn('add', this.translate.instant('shift-definition.add'), () => this.openEditDialogLocal(null), { role: this.roleKey.Create, primary: true }),
      exportBtn(() => this.exportExcel(), this.roleKey.Export),
      importBtn(() => this.openImportDialog(), this.roleKey.Edit),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Nút dòng: Sửa · Ngừng dùng (dòng Đang dùng) · Dùng lại (dòng Ngừng dùng) · Lịch sử. KHÔNG Xoá (R-10-09-3). */
  get rowActions() {
    return [
      editRow((el: ShiftDefinitionDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      rowBtn('toggle_off', (el: ShiftDefinitionDTO) => void this.toggleActive(el, false), {
        label: this.translate.instant('shift-definition.deactivate'), tooltip: this.translate.instant('shift-definition.deactivate'),
        role: this.roleKey.Deactivate, out: true, show: (el: ShiftDefinitionDTO) => canDeactivate(el),
      }),
      rowBtn('toggle_on', (el: ShiftDefinitionDTO) => void this.toggleActive(el, true), {
        label: this.translate.instant('shift-definition.reactivate'), tooltip: this.translate.instant('shift-definition.reactivate'),
        role: this.roleKey.Reactivate, out: true, show: (el: ShiftDefinitionDTO) => canReactivate(el),
      }),
      this.historyRowAction,
    ];
  }

  /** Mở hộp thêm / sửa (dialog-md); `null` = Thêm. */
  openEditDialogLocal(data: ShiftDefinitionDTO | null) {
    super.openEditDialog(ShiftDefinitionEditComponent, data, 'dialog-md');
  }

  /**
   * Ngừng dùng / Dùng lại MỘT ca NGAY, không hộp xác nhận (UI-10-09-3). Tham số: `row` — dòng đang thấy (mốc `updatedDate` nguyên chuỗi); `activate` — true = Dùng lại.
   * Tác dụng phụ: POST DeactivateShiftDefinition / ReactivateShiftDefinition với RequestId theo ý định; toast; LUÔN nạp lại danh sách (ERR-STATE ⇒ thấy trạng thái thật). Lỗi mạng / HTTP: interceptor chung báo, RequestId được GIỮ để bấm lại không ghi trùng.
   */
  async toggleActive(row: ShiftDefinitionDTO, activate: boolean): Promise<void> {
    if (this.busyIds.has(row.id)) return;
    this.busyIds.add(row.id);
    const key = `${row.id}:${activate ? 'on' : 'off'}`;
    try {
      const payload = buildActivePayload(row, intentRequestId(this.intents, key));
      const res = await firstValueFrom(activate ? this.service.reactivateShiftDefinition(payload) : this.service.deactivateShiftDefinition(payload));
      const outcome = readSaveOutcome(res);
      if (outcome.renewRequestId) this.intents.delete(key);
      if (outcome.ok) this.gSnack.success({ title: this.translate.instant(activate ? 'shift-definition.reactivated' : 'shift-definition.deactivated', { name: row.name }) });
      else this.gSnack.warn({ title: outcome.message || this.translate.instant('shift-definition.toggleFailed') });
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo; giữ RequestId trong `intents`
    } finally {
      this.busyIds.delete(row.id);
    }
    this.searchPage();
  }
}
