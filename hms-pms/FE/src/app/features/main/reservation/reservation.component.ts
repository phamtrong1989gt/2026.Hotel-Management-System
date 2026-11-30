// reservation.component.ts — M1 «Danh sách đơn đặt phòng» (list; F-06-01 R-06-01-3…10, ĐỢT 1 — A-104). Route `reservation`. Lọc: Trạng thái (chọn một) · Tìm kiếm (≥ 2 ký tự) · khoảng Ngày nhận · khoảng Ngày trả · Đối tác.
// Dải «Có [n] đơn tạm giữ quá hạn giữ phòng» (bấm ⇒ lọc đơn đó; chỉ hiển thị). Mở hộp đơn bằng nút Xem / nhấp đúp. «Thêm mới», sửa đơn, huỷ, hàng loạt… thuộc đợt sau: KHÔNG hiện (ui-debt.md). UI/UX HOÃN: control có sẵn, không SCSS riêng.
import { ChangeDetectionStrategy, Component, Injector, OnDestroy } from '@angular/core';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, pageBtn, rowBtn, cellText, cellDate, cellUser } from '@ui/base/base-main-module.component';
import { findDateRange, findSelectApi, findText } from '@ui/table/g-cell-find/find.model';
import type { ContextChange } from '@core/services/role-context.service';
import { RESERVATION_PAGE_SIZE, RESERVATION_ROLE_ACTIONS, RESERVATION_STATUS_KEYS, ReservationDTO } from './reservation.model';
import { ReservationService } from './reservation.service';
import { checkKeyword, checkRange, statusKey } from './reservation.util';
import { ReservationDetailComponent } from './detail/reservation-detail.component';
import { ReservationCreateFormComponent } from './create/reservation-create-form.component';

@Component({
  selector: 'app-reservation',
  templateUrl: './reservation.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationComponent extends BaseMainModuleComponent<ReservationDTO, ReservationService> implements OnDestroy {
  override moduleName = 'Reservation';
  override tableColumnSettingKey = 'Reservation';
  override modulePrefix = 'reservation';

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('bookingReference', { width: '150px', cell: cellText('strong'), find: { ...findText(), param: 'keyword' } }),
    col('partnerName', { width: '200px', sortable: false, cell: cellText(), find: { ...findSelectApi('api/main/Reservation/SearchPartners', { value: 'id', label: 'name', param: 'partnerId' }) } }),
    col('ordererFullName', { width: '190px', sortable: false, cell: cellText() }),
    col('bookingName', { width: '170px', sortable: false, cell: cellText() }),
    col('arrival', { width: '150px', sortable: false, cell: cellDate(), find: findDateRange() }),
    col('departure', { width: '150px', sortable: false, cell: cellDate(), find: findDateRange() }),
    col('rentalType', { width: '110px', sortable: false, cell: cellText() }),
    col('status', { width: '150px', sortable: false, cell: cellText() }),
    col('isVisitors', { width: '90px', sortable: false, cell: cellText(), hidden: true }),
    col('note', { width: '220px', sortable: false, cell: cellText(), hidden: true }),
    col('createdUser', { width: '170px', sortable: false, cell: cellUser('createdUserObject') }),
    col('createdDate', { width: '170px', cell: cellDate() }),
    col('updatedDate', { width: '170px', cell: cellDate(), hidden: true }),
    colAction(),
  ];

  readonly statusOptions: { id: string; name: string }[] = [];
  /** Số đơn tạm giữ quá hạn (dải cảnh báo; chỉ hiển thị, R-06-01-10). */
  holdOverdue = 0;
  /** Lỗi ô lọc hiện dưới hàng lọc; khoá nút tìm khi có (R-06-01-7). */
  filterError: string | null = null;
  private destroyed = false;

  constructor(injector: Injector) {
    super(injector, ReservationService);
  }

  /** Cỡ trang mặc định 50 (chỉ nhận 20 / 50 / 100 — máy chủ từ chối giá trị khác). */
  protected override get defaultPageSize(): number { return RESERVATION_PAGE_SIZE; }

  /** Nạp khoá quyền; hành động khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn (fail-closed). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    const keys = this.roleKey as Record<string, string | number>;
    if (declared) for (const a of RESERVATION_ROLE_ACTIONS) keys[a] ??= `__no-role-${a}__`;
  }

  /** Khởi tạo màn: nạp dữ liệu đầu tiên của hộp / danh sách. */
  override ngOnInit() {
    this.statusOptions.push({ id: '', name: this.translate.instant('reservation.filter.all') });
    for (const value of [0, 1, 2, 3, 4]) this.statusOptions.push({ id: String(value), name: this.translate.instant(`reservation.statusName.${RESERVATION_STATUS_KEYS[value]}`) });
    super.ngOnInit();
    this.loadHoldAlert();
  }

  /** Đánh dấu màn đã huỷ và huỷ các lượt nạp đang bay để không ghi đè màn đã đóng (lessons #25). */
  ngOnDestroy(): void {
    this.destroyed = true;
  }

  /** Kiểm ô lọc TRƯỚC khi gọi: từ khoá < 2 ký tự không gửi, hai khoảng ngày phải đủ hai đầu / không đảo / ≤ 366 ngày (R-06-01-5, -7). */
  override searchPageApi(): Observable<any> {
    const p = this.params as Record<string, any>;
    this.filterError = null;
    const word = checkKeyword(p['keyword']);
    if (word.error) this.filterError = 'reservation.err.keywordLong';
    if (!word.keyword) delete p['keyword'];
    for (const key of ['arrival', 'departure']) {
      const error = checkRange(p[key + 'From'], p[key + 'To']);
      if (error) { this.filterError = `reservation.err.range.${error}`; delete p[key + 'From']; delete p[key + 'To']; }
    }
    return this.service.searchPaged(this.convertArrayParamsToString(this.params));
  }

  /** Xoá bộ lọc: về trang 1, cỡ trang mặc định rồi tìm lại. */
  override setDefaultFind(): void {
    this.params = { pageIndex: 1, pageSize: this.defaultPageSize };
    this.searchPage();
  }

  /** Đổi khách sạn / tài khoản: dữ liệu ngữ cảnh cũ không còn đúng ⇒ về bộ lọc mặc định (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.setDefaultFind(); else this.search();
    this.loadHoldAlert();
  }

  readonly runSearch = (): void => this.search();

  /** Giá trị ô lọc Trạng thái suy ngược từ tham số tìm kiếm hiện có. */
  get statusFilter(): string { const s = (this.params as any)['status']; return s === undefined || s === null || s === '' ? '' : String(s); }

  /** Đặt ô lọc Trạng thái vào tham số status rồi tìm lại. */
  setStatusFilter(value: string | null): void {
    const params = this.params as unknown as Record<string, unknown>;
    if (value === null || value === '') delete params['status']; else params['status'] = Number(value);
    this.search();
  }

  /** Khoá tham số của ô lọc cột (ưu tiên find.param). */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }
  /** Ghi giá trị ô lọc vào tham số tìm kiếm. */
  setFindValue(column: any, value: unknown): void { (this.params as any)[this.findKey(column)] = value; }

  /** Nhãn trạng thái đã dịch của đơn / phòng-đơn. */
  statusText(row: ReservationDTO): string { return this.translate.instant(`reservation.statusName.${statusKey(row.status)}`); }
  /** Nhãn hình thức thuê đã dịch (ngày / giờ). */
  rentalText(row: ReservationDTO): string { return this.translate.instant(row.rentalType === 1 ? 'reservation.rental.hour' : 'reservation.rental.day'); }

  /** Dải tạm giữ quá hạn: MỘT lần gọi đếm ở máy chủ, KHÔNG gọi từng đơn (R-06-01-10). */
  private loadHoldAlert(): void {
    const turn = this.roleContext.currentDepartment;
    this.service.holdAlert().subscribe({
      next: (res) => {
        if (this.destroyed || turn !== this.roleContext.currentDepartment) return;
        this.holdOverdue = this.responseAdapter.payload<{ count: number }>(res)?.count ?? 0;
        this.cdr.markForCheck();
      },
      error: () => { this.holdOverdue = 0; },
    });
  }

  /** Bấm dải cảnh báo ⇒ lọc chỉ còn đơn tạm giữ quá hạn. */
  filterOverdueHold(): void {
    (this.params as any)['onlyOverdueHold'] = true;
    this.search();
  }

  /** Bỏ lọc đơn tạm giữ quá hạn rồi tìm lại. */
  clearOverdueHold(): void {
    delete (this.params as any)['onlyOverdueHold'];
    this.search();
  }

  /** Đang lọc chỉ đơn tạm giữ quá hạn hay không. */
  get overdueFiltered(): boolean { return !!(this.params as any)['onlyOverdueHold']; }

  /** Nút trên đầu trang: Thêm mới (K01, quyền Create) + nút nền; sửa đơn / huỷ / hàng loạt thuộc đợt sau nên KHÔNG hiện. */
  get pageActions() {
    return [
      pageBtn('add', this.translate.instant('reservation.add'), () => this.openCreate(), { role: this.roleKey.Create, primary: true }),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Mở form Tạo đơn (K01, quyền Create); sau khi tạo xong nạp lại danh sách, nút «& cập nhật» mở luôn hộp đơn vừa tạo (R-06-02-29). */
  openCreate(): void {
    if (!this.hasRole(this.roleKey.Create)) return;
    this.dialog.open(ReservationCreateFormComponent, {
      data: {
        modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey,
        onCreated: (id: number, open: boolean) => { this.search(); this.loadHoldAlert(); if (open && id > 0) this.openDetail({ id } as ReservationDTO); },
      },
      autoFocus: false, panelClass: ['dialog-xl'], disableClose: true,
    });
  }

  /** Hành động của từng dòng: Xem đơn, lọc theo quyền Detail. */
  get rowActions() {
    return [
      rowBtn('visibility', (el: ReservationDTO) => this.openDetail(el), {
        label: this.translate.instant('reservation.row.view'), tooltip: this.translate.instant('reservation.row.view'), role: this.roleKey.Detail, out: true,
      }),
    ];
  }

  /** Mở hộp thoại đơn (nạp lại đơn mới nhất theo Id ở hộp — R-06-01-11). */
  openDetail(row: ReservationDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    this.dialog.open(ReservationDetailComponent, {
      data: { id: row.id, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, onChanged: () => this.search() },
      autoFocus: false, panelClass: ['dialog-xl'],
    });
  }
}
