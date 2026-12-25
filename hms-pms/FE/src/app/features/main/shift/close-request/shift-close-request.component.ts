// close-request/shift-close-request.component.ts — danh sách «Chờ duyệt» (M8; F-10-03, R-10-03-17…20) TRONG HỘP của trang Ca làm việc (cùng controller Shift, quyền Index / Detail / Approve / Reject; decisions #53).
// Trong hộp: KHÔNG đọc / ghi địa chỉ trang. Mặc định lọc «Chờ duyệt», cũ nhất trước (R-10-03-17); lọc `shiftId` (mở từ vướng Đóng ngày NA-08, R-10-03-20) do trang truyền vào `initialShiftId`. Dòng của CHÍNH người xem: máy chủ KHÔNG trả kỳ vọng / chênh lệch (đếm mù) và không có nút Duyệt / Từ chối (R-10-03-4).
// Hành động dòng: Xem (M11); «Từ chối» (M10) · «Duyệt» (M9) là nút CÓ CHỮ ngay trong ô Trạng thái. KHÔNG chọn dòng / hàng loạt / Excel.
// Hàng lọc ở tiêu đề cột do LÕI vẽ theo `col.find` (decisions #54): Chủ ca · Giờ gửi · Trạng thái (· Mã ca khi bật cột). KHÔNG lọc theo cột tiền (đếm mù).
import { ChangeDetectionStrategy, Component, Injector, input, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, rowBtn, cellText, cellDateTime, cellUser, findDateRange, findNumber } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { SHIFT_PAGE_SIZE, SHIFT_REQUEST_STATUS, SHIFT_ROLE_ACTIONS, MinUserRef, ShiftCloseRequestDTO, ShiftDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import { canDecide, failClosedRoleKeys, lookupFlexWidth, requestStatusKey, shiftIdOf, shiftWhoWhen, systemAt, userFilterOptions } from '../shift.util';
import { ShiftNoteDialogComponent, ShiftNoteKind } from '../note/shift-note-dialog.component';
import { ShiftCloseRequestDetailComponent } from './shift-close-request-detail.component';

/** Tổng bề rộng các cột hiện sẵn TRỪ «Lý do chênh lệch»: STT 50 · Chủ ca 180 · Giờ gửi 210 · Kỳ vọng 104 · Đếm được 104 · Chênh lệch 100 · Trạng thái 170 · cột nút 54. Đổi bề rộng một cột ⇒ sửa số này. */
const OTHER_COLUMNS_PX = 972;

/** Các tham số lọc ngoài trạng thái — có một cái khác trống là đang lọc khác mặc định. */
const EXTRA_FILTERS = ['userId', 'createdDateFrom', 'createdDateTo'];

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
  override isChangeUrl = false;                // trong hộp: không ghi địa chỉ của trang đứng sau
  override isPathToParrams = false;
  override isAutoHeightTable = false;          // §B17 chế độ (B) cao cố định — bảng cuộn trong khung, đầu bảng dính
  override heightTable = 420;

  /** Mã ca của liên kết sâu (`?view=requests&shiftId=`) do trang truyền vào; null = mọi ca đang chờ. */
  readonly initialShiftId = input<number | null>(null);

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('shiftId', { label: 'shift.request.shiftId', width: '160px', sticky: true, sortable: false, hidden: true, cell: cellText('strong'), find: findNumber({ placeholder: 'shift.find.id' }) }),
    col('createdUser', { label: 'shift.request.createdUser', width: '180px', sticky: true, sortable: false, cell: cellUser('createdUserObject'), find: { type: 'select', items: () => this.userOptions, param: 'userId' } }),
    col('createdDate', { label: 'shift.request.createdDate', width: '210px', cell: cellDateTime(), find: { ...findDateRange(), param: 'createdDate' } }),
    col('expectedCash', { label: 'shift.request.expectedCash', width: '104px', sortable: false, align: 'right', cell: cellText() }),
    col('countedCash', { label: 'shift.request.countedCash', width: '104px', sortable: false, align: 'right', cell: cellText() }),
    col('difference', { label: 'shift.request.difference', width: '100px', sortable: false, align: 'right', cell: cellText() }),
    // Cột chữ không ghim nhận phần bề ngang dư của hộp (cột nút không bị giãn).
    col('differenceReason', { label: 'shift.request.differenceReason', width: lookupFlexWidth(180, OTHER_COLUMNS_PX, window.innerWidth), sortable: false, cell: cellText() }),
    // WIDTH-OK: ô chứa hai nút chữ «Từ chối» · «Duyệt» (hoặc pill trạng thái)
    col('status', { label: 'shift.request.status', width: '170px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.statusOptions, param: 'status' } }),
    col('openedAt', { label: 'shift.request.openedAt', width: '142px', sortable: false, hidden: true, cell: cellDateTime() }),
    col('openingCash', { label: 'shift.request.openingCash', width: '130px', sortable: false, hidden: true, align: 'right', cell: cellText() }),
    col('thresholdAtRequest', { label: 'shift.request.thresholdAtRequest', width: '130px', sortable: false, hidden: true, align: 'right', cell: cellText() }),
    colAction(),
  ];

  statusOptions: { id: number; name: string }[] = [];
  userOptions: { id: number; name: string }[] = [];

  /** «Ngày hệ thống + giờ trong ngày» của một mốc (ngày hệ thống trống ⇒ giờ thật) — cùng quy tắc mọi màn Ca. */
  readonly at = systemAt;

  /** Có yêu cầu vừa được duyệt / từ chối ⇒ trang cập nhật số trên nút và đọc lại «Ca của tôi» khi đóng hộp. */
  readonly changed = output<void>();

  /** Gắn service và hàng chip trạng thái (số chip = cùng bộ lọc với danh sách, bỏ lọc trạng thái). */
  constructor(injector: Injector) {
    super(injector, ShiftService);
    this.initStatusChips({ param: 'status', order: Object.values(SHIFT_REQUEST_STATUS), multi: false }, () => this.statusOptions, (p) => this.service.countCloseRequests(this.apiParams(p)));
  }

  /** Cỡ trang mặc định của danh sách (50, máy chủ kẹp tối đa 100). */
  protected override get defaultPageSize(): number { return SHIFT_PAGE_SIZE; }

  /** Nạp khoá quyền rồi áp FAIL-CLOSED cho hành động chưa đăng ký ở SSO (nút ẩn). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, SHIFT_ROLE_ACTIONS);
  }

  /** Dựng các lựa chọn của ô lọc trạng thái (mã của máy chủ 0…3), đặt bộ lọc mở đầu (một ca của liên kết sâu, không thì «Chờ duyệt» — R-10-03-17) rồi khởi tạo danh sách. */
  override ngOnInit() {
    this.statusOptions = Object.values(SHIFT_REQUEST_STATUS).map((id) => ({ id, name: this.translate.instant(`shift.requestStatus.${requestStatusKey(id)}`) }));
    const p = this.params as unknown as Record<string, unknown>;
    const shiftId = shiftIdOf(this.initialShiftId());
    if (shiftId !== null) p['shiftId'] = shiftId;
    else p['status'] = SHIFT_REQUEST_STATUS.Pending.toString();
    super.ngOnInit();
    this.loadUsers();
  }

  /** Nạp sẵn người có ca cho ô lọc «Chủ ca»; lỗi thì ô chọn chỉ còn «Tất cả», lưới vẫn dùng được. */
  private loadUsers(): void {
    this.service.searchUsers().subscribe({
      next: (res) => {
        this.userOptions = userFilterOptions(this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<MinUserRef[]>(res) : null);
        this.cdr.markForCheck();
      },
      error: () => { this.userOptions = []; },
    });
  }

  /** Danh sách yêu cầu dùng endpoint SearchCloseRequests. */
  override searchPageApi(): Observable<any> {
    return this.service.searchCloseRequests(this.apiParams(this.convertArrayParamsToString(this.params)));
  }

  /** Bỏ ô lọc trống (ô chọn «Tất cả», ô ngày đã xoá); ô «Mã ca» chỉ gửi số nguyên dương trong tầm int. */
  private apiParams(params: Record<string, unknown>): Record<string, unknown> {
    const rest = Object.fromEntries(Object.entries(params).filter(([, value]) => value !== null && value !== undefined && value !== ''));
    if (shiftIdOf(rest['shiftId']) === null) delete rest['shiftId'];
    return rest;
  }

  /** Xoá bộ lọc: về trang 1, cỡ trang mặc định và trạng thái Chờ duyệt rồi tìm lại. */
  override setDefaultFind(): void {
    this.params = { pageIndex: 1, pageSize: this.defaultPageSize, status: SHIFT_REQUEST_STATUS.Pending.toString() };
    this.searchPage();
  }

  /** Đang lọc khác mặc định (một ca, một trạng thái khác «Chờ duyệt», chủ ca hoặc ngày gửi); chip «Tất cả» không phải bộ lọc. */
  override get hasActiveFilter(): boolean {
    const p = this.params as unknown as Record<string, unknown>;
    const filled = (key: string) => p[key] !== null && p[key] !== undefined && p[key] !== '';
    return this.oneShiftId !== null || (filled('status') && String(p['status']) !== SHIFT_REQUEST_STATUS.Pending.toString()) || EXTRA_FILTERS.some(filled);
  }

  /** Đổi tài khoản: về bộ lọc mặc định (Chờ duyệt) rồi tìm lại; đổi khách sạn: tìm lại với bộ lọc hiện có. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.setDefaultFind();
    else this.search();
    this.loadUsers();
  }

  /** Mã ca đang xem riêng (mở từ Đóng ngày); null khi xem cả danh sách. */
  get oneShiftId(): number | null {
    return shiftIdOf((this.params as unknown as Record<string, unknown>)['shiftId']);
  }

  /** Dòng «Đang xem riêng ca của <tên>, mở <giờ ngày>» (dev 2026-12-24 S1d: không hiện mã ca); danh sách chưa có dòng nào để lấy tên / giờ thì «Đang xem riêng một ca». */
  get oneShiftLabel(): string {
    const first = ((this.listData ?? []) as unknown as ShiftCloseRequestDTO[])[0];
    const who = shiftWhoWhen(first ? { userObject: first.createdUserObject, businessDate: first.openedBusinessDate, openedAt: first.openedAt } : null);
    return who.ok ? this.translate.instant('shift.oneShift', { user: who.user, at: who.at }) : this.translate.instant('shift.oneShiftPlain');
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
