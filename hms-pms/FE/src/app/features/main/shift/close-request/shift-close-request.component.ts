// close-request/shift-close-request.component.ts — tab «Chờ duyệt» (M8; F-10-03, R-10-03-17…20) của trang Ca làm việc (cùng controller Shift, quyền Index / Detail / Approve / Reject).
// Mặc định lọc «Chờ duyệt», cũ nhất trước (R-10-03-17); lọc `shiftId` (mở từ vướng Đóng ngày NA-08, R-10-03-20). Dòng của CHÍNH người xem: máy chủ KHÔNG trả kỳ vọng / chênh lệch (đếm mù) và không có nút Duyệt / Từ chối (R-10-03-4).
// Hành động dòng: Xem (M11); «Từ chối» (M10) · «Duyệt» (M9) là nút CÓ CHỮ ngay trong ô Trạng thái. KHÔNG chọn dòng / hàng loạt / Excel.
import { ChangeDetectionStrategy, Component, Injector, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, rowBtn, cellText, cellDateTime, cellUser, findNumber } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { SHIFT_PAGE_SIZE, SHIFT_REQUEST_STATUS, SHIFT_ROLE_ACTIONS, ShiftCloseRequestDTO, ShiftDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import { canDecide, failClosedRoleKeys, requestStatusKey, systemAt } from '../shift.util';
import { ShiftNoteDialogComponent, ShiftNoteKind } from '../note/shift-note-dialog.component';
import { ShiftCloseRequestDetailComponent } from './shift-close-request-detail.component';

/** Mục «Tất cả» của ô lọc trạng thái (chỉ ở FE: không gửi `status` lên máy chủ). */
const ALL_STATUSES = 'all';

@Component({
  selector: 'app-shift-close-request',
  templateUrl: './shift-close-request.component.html',
  imports: [SharedModule, GEmptyStateComponent, DatePipe],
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
    col('shiftId', { label: 'shift.request.shiftId', width: '76px', sticky: true, sortable: false, hidden: true, cell: cellText('strong'), find: findNumber() }),
    col('createdUser', { label: 'shift.request.createdUser', width: '150px', sticky: true, sortable: false, cell: cellUser('createdUserObject') }),
    col('createdDate', { label: 'shift.request.createdDate', width: '142px', cell: cellDateTime() }),
    col('expectedCash', { label: 'shift.request.expectedCash', width: '104px', sortable: false, align: 'right', cell: cellText() }),
    col('countedCash', { label: 'shift.request.countedCash', width: '104px', sortable: false, align: 'right', cell: cellText() }),
    col('difference', { label: 'shift.request.difference', width: '100px', sortable: false, align: 'right', cell: cellText() }),
    col('differenceReason', { label: 'shift.request.differenceReason', width: '180px', sortable: false, cell: cellText() }),
    // WIDTH-OK: ô chứa hai nút chữ «Từ chối» · «Duyệt» (hoặc pill trạng thái)
    col('status', { label: 'shift.request.status', width: '170px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.statusOptions, isNumber: false, param: 'status' } }),
    col('openedAt', { label: 'shift.request.openedAt', width: '142px', sortable: false, hidden: true, cell: cellDateTime() }),
    col('openingCash', { label: 'shift.request.openingCash', width: '130px', sortable: false, hidden: true, align: 'right', cell: cellText() }),
    col('thresholdAtRequest', { label: 'shift.request.thresholdAtRequest', width: '130px', sortable: false, hidden: true, align: 'right', cell: cellText() }),
    colAction(),
  ];

  statusOptions: { id: string; name: string }[] = [];

  /** «Ngày hệ thống + giờ trong ngày» của một mốc (ngày hệ thống trống ⇒ giờ thật) — cùng quy tắc mọi màn Ca. */
  readonly at = systemAt;

  /** Có yêu cầu vừa được duyệt / từ chối ⇒ trang cập nhật số trên tab. */
  readonly changed = output<void>();

  /** Gắn service; `view` chỉ để chọn tab nên không tính là bộ lọc. */
  constructor(injector: Injector) {
    super(injector, ShiftService);
    this.filterIgnoreKeys = ['view'];
  }

  /** Cỡ trang mặc định của danh sách (50, máy chủ kẹp tối đa 100). */
  protected override get defaultPageSize(): number { return SHIFT_PAGE_SIZE; }

  /** Nạp khoá quyền rồi áp FAIL-CLOSED cho hành động chưa đăng ký ở SSO (nút ẩn). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, SHIFT_ROLE_ACTIONS);
  }

  /** Dựng các lựa chọn của ô lọc trạng thái (mã của máy chủ 0…3) rồi khởi tạo danh sách. */
  override ngOnInit() {
    this.statusOptions = [
      { id: ALL_STATUSES, name: this.translate.instant('shift.filter.all') },
      ...Object.values(SHIFT_REQUEST_STATUS).map((id) => ({ id: String(id), name: this.translate.instant(`shift.requestStatus.${requestStatusKey(id)}`) })),
    ];
    super.ngOnInit();
  }

  /** Sau khi đọc địa chỉ trang: bù trang / cỡ trang (địa chỉ `?view=` thay cả bộ tham số); chưa chọn trạng thái và không lọc theo ca ⇒ «Chờ duyệt» (R-10-03-17). */
  override initParams() {
    const p = this.params as unknown as Record<string, unknown>;
    p['pageIndex'] ??= 1;
    p['pageSize'] ??= this.defaultPageSize;
    delete p['view'];   // đặt lại ở searchPage
    if (p['status'] === undefined && p['shiftId'] === undefined) p['status'] = SHIFT_REQUEST_STATUS.Pending.toString();
  }

  /** Ghi tab vào địa chỉ trang rồi tải. */
  override searchPage(): void {
    (this.params as unknown as Record<string, unknown>)['view'] = 'requests';
    super.searchPage();
  }

  /** Danh sách yêu cầu dùng endpoint SearchCloseRequests; bỏ tham số chỉ dùng ở FE. */
  override searchPageApi(): Observable<any> {
    const { view: _view, ...params } = this.convertArrayParamsToString(this.params) as Record<string, unknown>;
    if (params['status'] === ALL_STATUSES) delete params['status'];
    return this.service.searchCloseRequests(params);
  }

  /** Xoá bộ lọc: về trang 1, cỡ trang mặc định và trạng thái Chờ duyệt rồi tìm lại. */
  override setDefaultFind(): void {
    this.params = { pageIndex: 1, pageSize: this.defaultPageSize, status: SHIFT_REQUEST_STATUS.Pending.toString() };
    this.searchPage();
  }

  /** Đang lọc khác mặc định (một ca, hoặc trạng thái khác «Chờ duyệt»). */
  override get hasActiveFilter(): boolean {
    const p = this.params as unknown as Record<string, unknown>;
    return p['shiftId'] !== undefined || (p['status'] !== undefined && String(p['status']) !== SHIFT_REQUEST_STATUS.Pending.toString());
  }

  /** Đổi tài khoản: về bộ lọc mặc định (Chờ duyệt) rồi tìm lại; đổi khách sạn: tìm lại với bộ lọc hiện có. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.setDefaultFind();
    else this.search();
  }

  /** Mã ca đang xem riêng (mở từ Đóng ngày); null khi xem cả danh sách. */
  get oneShiftId(): string | number | null {
    return ((this.params as unknown as Record<string, unknown>)['shiftId'] as string | number | undefined) ?? null;
  }

  readonly runSearch = (): void => this.search();

  /** Khoá tham số của ô lọc cột (ưu tiên `find.param`). */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }

  /** Ghi giá trị ô lọc vào tham số tìm kiếm (bỏ trống ⇒ gỡ tham số). */
  setFindValue(column: any, value: unknown): void {
    const p = this.params as unknown as Record<string, unknown>;
    const key = this.findKey(column);
    if (value === null || value === undefined || value === '') delete p[key]; else p[key] = value;
  }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn; trống ⇒ dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Khoá nhãn trạng thái của một dòng. */
  statusKeyOf(row: ShiftCloseRequestDTO): string { return requestStatusKey(row.status); }

  /** Dòng này hiện nút «Duyệt»: yêu cầu đang chờ của người khác và có quyền Approve. */
  mayApprove(row: ShiftCloseRequestDTO): boolean { return canDecide(row) && this.hasRole(this.roleKey.Approve); }

  /** Dòng này hiện nút «Từ chối»: yêu cầu đang chờ của người khác và có quyền Reject. */
  mayReject(row: ShiftCloseRequestDTO): boolean { return canDecide(row) && this.hasRole(this.roleKey.Reject); }

  /** Hành động của từng dòng, lọc theo quyền. */
  get rowActions() {
    return [
      rowBtn('visibility', (el: ShiftCloseRequestDTO) => this.openDetail(el), {
        label: this.translate.instant('shift.request.view'), tooltip: this.translate.instant('shift.request.view'), role: this.roleKey.Detail, out: true,
      }),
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
    if (!row || !(kind === 'approve' ? this.mayApprove(row) : this.mayReject(row))) return;
    this.dialog.open(ShiftNoteDialogComponent, {
      data: {
        dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, kind, closeRequestId: row.id,
        onChanged: () => { this.search(); this.changed.emit(); },
      },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }
}
