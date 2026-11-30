// close-request/shift-close-request.component.ts — M8 «Danh sách yêu cầu đóng ca» (list; F-10-03, R-10-03-17…20). Route `shift/close-requests` (cùng controller Shift, quyền Index / Detail / Approve / Reject).
// Mặc định lọc «Chờ duyệt», cũ nhất trước (R-10-03-17); lọc `shiftId` (mở từ vướng Đóng ngày NA-08, R-10-03-20). Dòng của CHÍNH người xem: máy chủ KHÔNG trả kỳ vọng / chênh lệch (đếm mù) và nút Duyệt / Từ chối khoá (R-10-03-4).
// Hành động dòng: Xem (M11) · Duyệt (M9) · Từ chối (M10). KHÔNG chọn dòng / hàng loạt / Excel.
import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, pageBtn, rowBtn, cellText, cellDate, cellUser, findNumber } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { SHIFT_PAGE_SIZE, SHIFT_REQUEST_STATUS, SHIFT_ROLE_ACTIONS, ShiftCloseRequestDTO, ShiftDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import { canDecide, failClosedRoleKeys, requestStatusKey } from '../shift.util';
import { ShiftNoteDialogComponent, ShiftNoteKind } from '../note/shift-note-dialog.component';
import { ShiftCloseRequestDetailComponent } from './shift-close-request-detail.component';

@Component({
  selector: 'app-shift-close-request',
  templateUrl: './shift-close-request.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftCloseRequestComponent extends BaseMainModuleComponent<ShiftDTO, ShiftService> {
  override moduleName = 'Shift';
  override tableColumnSettingKey = 'ShiftCloseRequest';
  override modulePrefix = 'shift';

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('shiftId', { width: '100px', sortable: false, cell: cellText('strong'), find: findNumber() }),
    col('createdUser', { width: '180px', sortable: false, cell: cellUser('createdUserObject') }),
    col('createdDate', { width: '170px', cell: cellDate() }),
    col('openedAt', { width: '170px', sortable: false, cell: cellDate() }),
    col('openingCash', { width: '140px', sortable: false, cell: cellText() }),
    col('expectedCash', { width: '140px', sortable: false, cell: cellText() }),
    col('countedCash', { width: '140px', sortable: false, cell: cellText() }),
    col('difference', { width: '140px', sortable: false, cell: cellText() }),
    col('thresholdAtRequest', { width: '140px', sortable: false, cell: cellText() }),
    col('status', { width: '150px', sortable: false, cell: cellText() }),
    colAction(),
  ];

  readonly statusOptions: { id: string; name: string }[] = [];

  /** Đặt bộ lọc trạng thái mặc định là Chờ duyệt (R-10-03-17). */
  constructor(injector: Injector) {
    super(injector, ShiftService);
    (this.params as Record<string, unknown>)['status'] = SHIFT_REQUEST_STATUS.Pending;   // mặc định Chờ duyệt (R-10-03-17)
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
    this.statusOptions.push({ id: '', name: this.translate.instant('shift.filter.all') });
    for (const key of ['pending', 'approved', 'rejected', 'withdrawn']) this.statusOptions.push({ id: String(this.statusOptions.length - 1), name: this.translate.instant(`shift.requestStatus.${key}`) });
    super.ngOnInit();
  }

  /** Danh sách yêu cầu dùng endpoint SearchCloseRequests thay cho SearchPaged mặc định. */
  override searchPageApi(): Observable<any> {
    return this.service.searchCloseRequests(this.convertArrayParamsToString(this.params));
  }

  /** Xoá bộ lọc: về trang 1, cỡ trang mặc định và trạng thái Chờ duyệt rồi tìm lại. */
  override setDefaultFind(): void {
    this.params = { pageIndex: 1, pageSize: this.defaultPageSize, status: SHIFT_REQUEST_STATUS.Pending };
    this.searchPage();
  }

  /** Đổi tài khoản: về bộ lọc mặc định (Chờ duyệt) rồi tìm lại; đổi khách sạn: tìm lại với bộ lọc hiện có. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.setDefaultFind();
    else this.search();
  }

  readonly runSearch = (): void => this.search();

  /** Giá trị ô lọc trạng thái suy ngược từ tham số tìm kiếm hiện có. */
  get statusFilter(): string { const s = (this.params as any)['status']; return s === undefined || s === null || s === '' ? '' : String(s); }

  /** Đặt ô lọc trạng thái yêu cầu (trống = tất cả; còn lại là mã trạng thái của máy chủ) rồi tìm lại. */
  setStatusFilter(value: string | null): void {
    const params = this.params as unknown as Record<string, unknown>;
    if (value === null || value === '') delete params['status']; else params['status'] = Number(value);
    this.search();
  }

  /** Khoá tham số của ô lọc cột (ưu tiên `find.param`). */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }

  /** Ghi giá trị ô lọc (Mã ca) vào tham số tìm kiếm. */
  setFindValue(column: any, value: unknown): void { (this.params as any)[this.findKey(column)] = value; }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn; trống ⇒ dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Nhãn trạng thái đã dịch của một dòng. */
  statusText(row: ShiftCloseRequestDTO): string { return this.translate.instant(`shift.requestStatus.${requestStatusKey(row.status)}`); }

  /** Nút trên đầu trang, lọc theo quyền. */
  get pageActions() {
    return [
      pageBtn('schedule', this.translate.instant('shift.backToList'), () => this.backToList(), { role: this.roleKey.Index, primary: true, out: true }),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Hành động của từng dòng, lọc theo quyền và theo điều kiện của dòng. */
  get rowActions() {
    return [
      rowBtn('visibility', (el: ShiftCloseRequestDTO) => this.openDetail(el), {
        label: this.translate.instant('shift.request.view'), tooltip: this.translate.instant('shift.request.view'), role: this.roleKey.Detail, out: true,
      }),
      rowBtn('task_alt', (el: ShiftCloseRequestDTO) => this.decide(el, 'approve'), {
        label: this.translate.instant('shift.request.approve'), tooltip: this.translate.instant('shift.request.approve'), role: this.roleKey.Approve, out: true,
        visible: (el: ShiftCloseRequestDTO) => canDecide(el),
      } as any),
      rowBtn('block', (el: ShiftCloseRequestDTO) => this.decide(el, 'reject'), {
        label: this.translate.instant('shift.request.reject'), tooltip: this.translate.instant('shift.request.reject'), role: this.roleKey.Reject, out: true,
        visible: (el: ShiftCloseRequestDTO) => canDecide(el),
      } as any),
    ];
  }

  /** Mở hộp xem một yêu cầu đóng ca. */
  openDetail(row: ShiftCloseRequestDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    this.dialog.open(ShiftCloseRequestDetailComponent, {
      data: { dto: row, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey }, autoFocus: false, panelClass: ['dialog-lg'],
    });
  }

  /** Mở hộp Duyệt / Từ chối cho một yêu cầu (không phải của chính mình). */
  decide(row: ShiftCloseRequestDTO | null, kind: ShiftNoteKind): void {
    if (!row || !canDecide(row)) return;
    if (!this.hasRole(kind === 'approve' ? this.roleKey.Approve : this.roleKey.Reject)) return;
    this.dialog.open(ShiftNoteDialogComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, kind, closeRequestId: row.id, onChanged: () => this.search() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }

  /** Quay về màn danh sách ca. */
  backToList(): void {
    void this.injector.get(Router).navigate(['/manage', this.roleContext.currentRoleCodePath, 'shift']);
  }
}
