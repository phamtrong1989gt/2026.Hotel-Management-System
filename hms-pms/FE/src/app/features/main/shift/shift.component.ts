// shift.component.ts — màn «Ca làm việc»: DANH SÁCH CA (M14) + CA CHƯA ĐÓNG (M12, ô lọc trạng thái «Chưa đóng» — bỏ lọc ngày ở máy chủ, R-10-05-4). Route `shift` = RouterLink của adm.RoleController Shift (script sso-094).
// Nút trang (thay hàng tab — khung không có mẫu tab nhiều màn, ghi GAPS): «Ca của tôi» (M1/M4/M5, hộp) · «Ca chưa đóng» (lọc nhanh) · «Yêu cầu đóng ca» (route `shift/close-requests`, M8) · «Tham số ca» (M16).
// Hành động dòng: «Báo cáo bàn giao» (M15, quyền Detail) · «Đóng cưỡng bức» (M13, chỉ ca Open của người KHÁC, quyền ForceClose). KHÔNG Xuất / Nhập Excel, KHÔNG chọn dòng / hàng loạt, KHÔNG Sửa / Xoá (ca Closed bất biến).
import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { Router } from '@angular/router';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, pageBtn, rowBtn, cellText, cellDate, cellUser, findDateRange } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { SHIFT_CLOSE_KIND, SHIFT_PAGE_SIZE, SHIFT_ROLE_ACTIONS, ShiftDTO } from './shift.model';
import { ShiftService } from './shift.service';
import { StatusFilter, canForceClose, dateRangeInvalid, defaultDateRange, failClosedRoleKeys, statusFilterOf, statusKey, statusParams } from './shift.util';
import { ShiftMineComponent } from './mine/shift-mine.component';
import { ShiftReportComponent } from './report/shift-report.component';
import { ShiftForceFormComponent } from './force/shift-force-form.component';
import { ShiftSettingFormComponent } from './setting/shift-setting-form.component';

@Component({
  selector: 'app-shift',
  templateUrl: './shift.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftComponent extends BaseMainModuleComponent<ShiftDTO, ShiftService> {
  override moduleName = 'Shift';                    // = id adm.RoleController đăng ký ở SSO (script sso-094)
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'shift';                  // kebab = khoá i18n gốc = tên thư mục

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('id', { width: '100px', cell: cellText('strong') }),
    col('userId', { field: 'userId', width: '180px', sortable: false, cell: cellUser('userObject') }),
    col('openedAt', { width: '170px', cell: cellDate(), find: { ...findDateRange(), param: 'openedAt' } }),
    col('closedAt', { width: '170px', cell: cellDate() }),
    col('status', { width: '160px', sortable: true, cell: cellText() }),
    col('openingCash', { width: '140px', cell: cellText() }),
    col('expectedCash', { width: '140px', sortable: false, cell: cellText() }),
    col('countedCash', { width: '140px', sortable: false, cell: cellText() }),
    col('difference', { width: '140px', sortable: false, cell: cellText() }),
    col('recountCount', { width: '110px', sortable: false, cell: cellText() }),
    col('closeKind', { width: '130px', sortable: false, cell: cellText() }),
    col('approvedByUserId', { field: 'approvedByName', width: '160px', sortable: false, cell: cellText() }),
    colAction(),
  ];

  rangeInvalid = false;

  readonly statusOptions: { id: StatusFilter; name: string }[] = [];

  /** Đặt ngày lọc mặc định của danh sách (6 ngày trước → hôm nay). */
  constructor(injector: Injector) {
    super(injector, ShiftService);
    this.applyDefaultDates();
  }

  /** Cỡ trang mặc định của danh sách (50, máy chủ kẹp tối đa 100). */
  protected override get defaultPageSize(): number { return SHIFT_PAGE_SIZE; }

  /** Nạp khoá quyền rồi áp FAIL-CLOSED cho hành động chưa đăng ký ở SSO (nút ẩn). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, SHIFT_ROLE_ACTIONS);
  }

  /** Dựng các lựa chọn của ô lọc trạng thái rồi khởi tạo danh sách. */
  override ngOnInit() {
    const labels: Record<StatusFilter, string> = { all: 'filter.all', unclosed: 'filter.unclosed', open: 'statusValue.open', pending: 'statusValue.pending', closed: 'statusValue.closed' };
    for (const id of Object.keys(labels) as StatusFilter[]) this.statusOptions.push({ id, name: this.translate.instant(`shift.${labels[id]}`) });
    super.ngOnInit();
  }

  /** Ngày lọc mặc định: 6 ngày trước → hôm nay (R-10-05-3). */
  private applyDefaultDates(): void {
    const range = defaultDateRange(new Date());
    Object.assign(this.params as Record<string, unknown>, { openedAtFrom: range.from, openedAtTo: range.to });
  }

  /** Xoá bộ lọc: về trang 1, cỡ trang mặc định và khoảng ngày mặc định (6 ngày trước → hôm nay) rồi tìm lại. */
  override setDefaultFind(): void {
    this.params = { pageIndex: 1, pageSize: this.defaultPageSize };
    this.applyDefaultDates();
    this.rangeInvalid = false;
    this.searchPage();
  }

  /** Chặn gọi khi khoảng ngày sai (máy chủ cũng từ chối) rồi tìm. */
  override searchPage(): void {
    this.rangeInvalid = dateRangeInvalid(this.params as unknown as Record<string, unknown>);
    if (this.rangeInvalid) {   // máy chủ cũng từ chối (R-10-05-5): không gọi khi khoảng ngày sai
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** Đổi tài khoản: về bộ lọc ngày mặc định rồi tìm lại; đổi khách sạn: tìm lại với bộ lọc hiện có. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.setDefaultFind();
    else this.search();
  }

  readonly runSearch = (): void => this.search();

  /** Khoá tham số của ô lọc cột (ưu tiên `find.param`). */
  findKey(column: any): string {
    return column?.find?.param || this.getParamKey(column);
  }

  /** Ghi giá trị ô lọc vào tham số tìm kiếm và kiểm khoảng ngày. */
  setFindValue(column: any, value: unknown): void {
    (this.params as any)[this.findKey(column)] = value;
    this.rangeInvalid = dateRangeInvalid(this.params as unknown as Record<string, unknown>);
  }

  /** Giá trị ô lọc trạng thái suy ngược từ tham số tìm kiếm hiện có. */
  get statusFilter(): StatusFilter { return statusFilterOf(this.params as unknown as Record<string, unknown>); }

  /** Đặt ô lọc trạng thái: đổi sang tham số status / unclosed của máy chủ rồi tìm lại. */
  setStatusFilter(value: StatusFilter | null): void {
    const mapped = statusParams(value ?? 'all');
    const params = this.params as unknown as Record<string, unknown>;
    if (mapped.status === null) delete params['status']; else params['status'] = mapped.status;
    if (mapped.unclosed === null) delete params['unclosed']; else params['unclosed'] = mapped.unclosed;
    this.search();
  }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn; trống ⇒ dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Nhãn trạng thái đã dịch của một dòng. */
  statusText(row: ShiftDTO): string { return this.translate.instant(`shift.statusValue.${statusKey(row.status)}`); }

  /** Nhãn loại đóng (Thường / Cưỡng bức) của một dòng. */
  closeKindText(row: ShiftDTO): string {
    return row.closeKind === null ? '' : this.translate.instant(row.closeKind === SHIFT_CLOSE_KIND.Forced ? 'shift.closeKindValue.forced' : 'shift.closeKindValue.normal');
  }

  /** Nút trên đầu trang, lọc theo quyền. */
  get pageActions() {
    return [
      pageBtn('schedule', this.translate.instant('shift.mine'), () => this.openMine(), { role: this.roleKey.Index, primary: true, out: true }),
      pageBtn('hourglass_top', this.translate.instant('shift.showUnclosed'), () => this.setStatusFilter('unclosed'), { role: this.roleKey.Index, out: true }),
      pageBtn('fact_check', this.translate.instant('shift.closeRequests'), () => this.openCloseRequests(), { role: this.roleKey.Index, out: true }),
      pageBtn('tune', this.translate.instant('shift.settingButton'), () => this.openSetting(), { role: this.roleKey.Index, out: true }),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Hành động của từng dòng, lọc theo quyền và theo điều kiện của dòng. */
  get rowActions() {
    return [
      rowBtn('description', (el: ShiftDTO) => this.openReport(el), {
        label: this.translate.instant('shift.reportOpen'), tooltip: this.translate.instant('shift.reportOpen'), role: this.roleKey.Detail, out: true,
      }),
      rowBtn('gavel', (el: ShiftDTO) => this.openForceClose(el), {
        label: this.translate.instant('shift.force.open'), tooltip: this.translate.instant('shift.force.open'), role: this.roleKey.ForceClose, out: true,
        visible: (el: ShiftDTO) => canForceClose(el, this.roleContext.accountInfo?.id),
      } as any),
    ];
  }

  /** Mở hộp «Ca của tôi» (mở / đóng ca của người dùng hiện tại). */
  openMine(): void {
    this.dialog.open(ShiftMineComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, onChanged: () => this.search() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-lg'],
    });
  }

  /** Mở báo cáo bàn giao của ca (quyền Detail). */
  openReport(row: ShiftDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    this.dialog.open(ShiftReportComponent, {
      data: { dto: row, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey }, autoFocus: false, panelClass: ['dialog-fullscreen'],
    });
  }

  /** Mở hộp Đóng cưỡng bức — chỉ ca đang mở của người khác (quyền ForceClose). */
  openForceClose(row: ShiftDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.ForceClose) || !canForceClose(row, this.roleContext.accountInfo?.id)) return;
    this.dialog.open(ShiftForceFormComponent, {
      data: { dto: row, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, onChanged: () => this.search() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-lg'],
    });
  }

  /** Mở hộp tham số kiểm soát ca. */
  openSetting(): void {
    this.dialog.open(ShiftSettingFormComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey }, autoFocus: false, disableClose: true, panelClass: ['dialog-lg'],
    });
  }

  /** Chuyển sang màn «Yêu cầu đóng ca» (route shift/close-requests). */
  openCloseRequests(): void {
    void this.injector.get(Router).navigate(['/manage', this.roleContext.currentRoleCodePath, 'shift', 'close-requests']);
  }
}
