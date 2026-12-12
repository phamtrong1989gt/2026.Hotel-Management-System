// list/shift-list.component.ts — tab «Tất cả ca» (F-10-05 M14 / M12): lưới một dòng một ca, ghim cột, ô lọc ở tiêu đề cột, hàng chip trạng thái và «Bộ lọc nâng cao» của lõi.
// Ca CHƯA ĐÓNG luôn hiện, đứng đầu, kể cả ngoài khoảng ngày đang lọc (máy chủ lọc và sắp — decisions #32). Đếm mù: ca chưa đóng để «—» ở kỳ vọng / đếm / chênh lệch (R-10-05-9).
// Hành động dòng: «Báo cáo bàn giao» (M15, quyền Detail) · «Đóng cưỡng bức» (M13, chỉ ca đang mở của người KHÁC, quyền ForceClose). KHÔNG Xuất / Nhập Excel, KHÔNG chọn dòng, KHÔNG ô / cột Khách sạn.
// `?shiftId=` (FixLink của Đóng ngày) lọc đúng một ca, bỏ khoảng ngày.
import { ChangeDetectionStrategy, Component, Injector, effect, inject, untracked } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, DefaultTimeWindow, TableColumnConfig, col, colStt, colAction, rowBtn, cellText, cellDateTime, cellUser, findDateRange,
} from '@ui/base/base-main-module.component';
import type { StatusOption } from '@ui/status-chips/status-chips.state';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { SHIFT_CLOSE_KIND, SHIFT_PAGE_SIZE, SHIFT_ROLE_ACTIONS, SHIFT_STATUS, ShiftDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import { HotelSystemDateService } from '../../../shared/system-date/hotel-system-date.service';
import { canForceClose, dateRangeInvalid, defaultDateRange, failClosedRoleKeys, statusKey, systemAt, systemDayToDate } from '../shift.util';
import { ShiftReportComponent } from '../report/shift-report.component';
import { ShiftForceFormComponent } from '../force/shift-force-form.component';

/** Tham số của KHUNG (phân trang, sắp xếp, siêu dữ liệu lọc của lõi, tab) — không phải bộ lọc người dùng đặt. */
const FRAME_ONLY_PARAMS = new Set(['pageIndex', 'pageSize', 'sortby', 'sorttype', 'sortBy', 'sortType', 'filterMeta', 'view']);

/** Thứ tự chip: Đang mở · Chờ duyệt đóng · Đã đóng («Tất cả» do lõi thêm đầu hàng). */
const CHIP_ORDER = [SHIFT_STATUS.Open, SHIFT_STATUS.PendingClose, SHIFT_STATUS.Closed];

@Component({
  selector: 'app-shift-list',
  templateUrl: './shift-list.component.html',
  imports: [SharedModule, GEmptyStateComponent, DatePipe],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftListComponent extends BaseMainModuleComponent<ShiftDTO, ShiftService> {
  override moduleName = 'Shift';
  override tableColumnSettingKey = 'Shift';
  override modulePrefix = 'shift';

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('id', { width: '76px', sticky: true, sortable: false, cell: cellText('strong') }),
    col('userId', { field: 'userId', width: '180px', sticky: true, sortable: false, cell: cellUser('userObject') }),
    // WIDTH-OK: pill tự vẽ kèm chữ «quá giờ» trong ô — lõi không đo được nội dung
    col('status', { width: '170px', sortable: false, cell: cellText(), headerTooltip: 'shift.unclosedAlwaysShown' }),
    col('openedAt', { width: '142px', cell: cellDateTime(), find: { ...findDateRange({ compact: true }), param: 'openedAt' } }),
    col('closedAt', { width: '142px', cell: cellDateTime() }),
    col('difference', { width: '100px', sortable: false, align: 'right', cell: cellText() }),
    col('closeKind', { width: '100px', sortable: false, cell: cellText() }),
    col('openingCash', { width: '130px', sortable: false, hidden: true, align: 'right', cell: cellText() }),
    col('expectedCash', { width: '130px', sortable: false, hidden: true, align: 'right', cell: cellText() }),
    col('countedCash', { width: '130px', sortable: false, hidden: true, align: 'right', cell: cellText() }),
    col('recountCount', { width: '110px', sortable: false, hidden: true, align: 'right', cell: cellText() }),
    col('approvedByUserId', { field: 'approvedByName', width: '170px', sortable: false, hidden: true, cell: cellText() }),
    colAction(),
  ];

  /** Mặc định 6 ngày trước → hôm nay THEO NGÀY HỆ THỐNG (R-10-05-3, decisions #44); mở đúng một ca (`id`) thì không đặt khoảng ngày. */
  override defaultTimeWindow: DefaultTimeWindow = { from: 'openedAtFrom', to: 'openedAtTo', days: 6, skipIfParams: ['id'] };

  /** Ngày HT của thanh trên cùng: «hôm nay» của khoảng lọc mặc định (decisions #44); chưa nạp xong ⇒ ngày máy. */
  private readonly systemDate = inject(HotelSystemDateService, { optional: true });

  /** Ngày hệ thống + giờ trong ngày của giờ mở / đóng ca (decisions #43). */
  readonly at = systemAt;

  rangeInvalid = false;
  statusOptions: StatusOption[] = [];

  /** Gắn service và bật hàng chip trạng thái (đếm qua GET Count, cùng bộ lọc với lưới). */
  constructor(injector: Injector) {
    super(injector, ShiftService);
    this.filterIgnoreKeys = ['view'];
    this.initStatusChips({ param: 'status', order: CHIP_ORDER }, () => this.statusOptions, (p) => this.service.count(this.apiParams(p)));
    // Ngày HT của thanh trên cùng tải xong SAU lượt nạp đầu (nạp lại trang) hoặc đổi (Đóng ngày) ⇒ đặt lại khoảng ngày mặc định theo ngày đó.
    effect(() => {
      if (this.systemDate?.value()?.day) untracked(() => this.realignDefaultWindow());
    });
  }

  /**
   * Đặt lại khoảng ngày mặc định theo Ngày HT vừa nạp rồi tải lại (decisions #44): chỉ khi màn đang ở bộ lọc mặc định — người dùng chưa đổi khoảng ngày / chip / ô lọc / bộ lọc nâng cao nào
   * và không mở sâu một ca (`id`). Khoảng không đổi (ngày HT = ngày máy) thì không tải lại. Tác dụng phụ: `setDefaultFind()` (gọi API danh sách + đếm chip).
   */
  private realignDefaultWindow(): void {
    const applied = this.appliedTimeWindow;
    if (!applied) return;
    const p = this.params as unknown as Record<string, unknown>;
    const userFilter = Object.entries(p).some(([key, value]) => !FRAME_ONLY_PARAMS.has(key) && !(key in applied) && value !== null && value !== undefined && value !== '');
    if (userFilter || Object.entries(applied).some(([key, value]) => p[key] !== value)) return;
    const range = defaultDateRange(systemDayToDate(this.systemDate?.value()?.day) ?? new Date());
    if (range.from === applied['openedAtFrom'] && range.to === applied['openedAtTo']) return;
    this.setDefaultFind();
  }

  /** Cỡ trang mặc định của danh sách (50, máy chủ kẹp tối đa 100). */
  protected override get defaultPageSize(): number { return SHIFT_PAGE_SIZE; }

  /** Nạp khoá quyền rồi áp FAIL-CLOSED cho hành động chưa đăng ký ở SSO (nút ẩn). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, SHIFT_ROLE_ACTIONS);
  }

  /** Dựng nhãn các chip trạng thái rồi khởi tạo danh sách. */
  override ngOnInit() {
    this.statusOptions = CHIP_ORDER.map((id) => ({ id, name: this.translate.instant(`shift.statusValue.${statusKey(id)}`) }));
    super.ngOnInit();
  }

  /** Sau khi đọc địa chỉ trang: bù trang / cỡ trang (địa chỉ `?view=` thay cả bộ tham số); `shiftId` (mở sâu) thành bộ lọc `id`; `view` chỉ để chọn tab; chưa có khoảng ngày thì đặt mặc định. */
  override initParams() {
    const p = this.params as unknown as Record<string, unknown>;
    p['pageIndex'] ??= 1;
    p['pageSize'] ??= this.defaultPageSize;
    delete p['view'];                                          // đặt lại ở searchPage
    if (p['shiftId'] !== undefined) p['id'] = p['shiftId'];    // giữ `shiftId` tới lượt tải đầu: bộ lọc đã lưu mặc định không đè lên mở sâu
    super.initParams();
  }

  /** Cửa sổ mặc định theo NGÀY (máy chủ nhận ngày, không nhận giờ). */
  protected override applyDefaultTimeWindow(): void {
    const range = defaultDateRange(systemDayToDate(this.systemDate?.value()?.day) ?? new Date());
    this.appliedTimeWindow = { openedAtFrom: range.from, openedAtTo: range.to };
    Object.assign(this.params as unknown as Record<string, unknown>, this.appliedTimeWindow);
  }

  /** Ghi tab vào địa chỉ trang, chặn gọi khi khoảng ngày sai (máy chủ cũng từ chối — R-10-05-5) rồi tải. */
  override searchPage(): void {
    const p = this.params as unknown as Record<string, unknown>;
    delete p['shiftId'];
    p['view'] = 'list';
    this.rangeInvalid = dateRangeInvalid(p);
    if (this.rangeInvalid) {
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** Gọi SearchPaged với đúng tham số của máy chủ (bỏ `view`). */
  override searchPageApi(): Observable<any> {
    return this.service.searchPaged(this.apiParams(this.convertArrayParamsToString(this.params)));
  }

  /** Bỏ tham số chỉ dùng cho địa chỉ trang. */
  private apiParams(params: Record<string, unknown>): Record<string, unknown> {
    const { view: _view, ...rest } = params;
    return rest;
  }

  /** Đổi tài khoản: về bộ lọc mặc định rồi tìm lại; đổi khách sạn: tìm lại với bộ lọc hiện có. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.setDefaultFind();
    else this.search();
  }

  /** Mã ca đang xem riêng (mở sâu từ Đóng ngày); null khi xem cả danh sách. */
  get oneShiftId(): string | number | null {
    return ((this.params as unknown as Record<string, unknown>)['id'] as string | number | undefined) ?? null;
  }

  readonly runSearch = (): void => this.search();

  /** Khoá tham số của ô lọc cột (ưu tiên `find.param`). */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }

  /** Ghi giá trị một ô lọc vào `params` (ô khoảng của lõi giữ Từ ≤ Đến; `searchPage` vẫn chặn khoảng sai). */
  setFindValue(column: any, value: unknown): void { (this.params as any)[this.findKey(column)] = value; }

  /** Định dạng số tiền VND nguyên; trống (ca chưa đóng — đếm mù) ⇒ dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Nhãn trạng thái đã dịch của một dòng. */
  statusText(row: ShiftDTO): string { return this.translate.instant(`shift.statusValue.${statusKey(row.status)}`); }

  /** Nhãn loại đóng (Thường / Cưỡng bức) của một dòng; ca chưa đóng ⇒ dấu gạch. */
  closeKindText(row: ShiftDTO): string {
    return row.closeKind === null || row.closeKind === undefined ? '—' : this.translate.instant(row.closeKind === SHIFT_CLOSE_KIND.Forced ? 'shift.closeKindValue.forced' : 'shift.closeKindValue.normal');
  }

  /** Hành động của từng dòng, lọc theo quyền và theo điều kiện của dòng. */
  get rowActions() {
    return [
      rowBtn('description', (el: ShiftDTO) => this.openReport(el), {
        label: this.translate.instant('shift.reportOpen'), tooltip: this.translate.instant('shift.reportOpen'), role: this.roleKey.Detail, out: true,
      }),
      rowBtn('gavel', (el: ShiftDTO) => this.openForceClose(el), {
        label: this.translate.instant('shift.force.open'), tooltip: this.translate.instant('shift.force.open'), role: this.roleKey.ForceClose, out: true,
        show: (el: ShiftDTO) => canForceClose(el, this.roleContext.accountInfo?.id),
      }),
    ];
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
}
