// list/shift-list.component.ts — danh sách «Tra cứu ca» (F-10-05 M14 / M12) TRONG HỘP của trang Ca làm việc (decisions #53): lưới một dòng một ca, ghim cột, ô lọc ở tiêu đề cột, hàng chip trạng thái của lõi.
// Trong hộp: KHÔNG đọc / ghi địa chỉ trang (isChangeUrl / isPathToParrams = false) và lõi KHÔNG dựng «Bộ lọc nâng cao» cho danh sách trong hộp (GAP, decisions #53).
// Ca CHƯA ĐÓNG luôn hiện, đứng đầu, kể cả ngoài khoảng ngày đang lọc (máy chủ lọc và sắp — decisions #32). Đếm mù: ca chưa đóng để «—» ở kỳ vọng / đếm / chênh lệch (R-10-05-9).
// Hàng lọc ở tiêu đề cột do LÕI vẽ theo `col.find` (decisions #54): Mã ca · Người dùng · Trạng thái (cùng tham số với hàng chip) · Giờ mở · Giờ đóng · Loại đóng. KHÔNG lọc theo cột tiền (đếm mù).
// Hành động dòng MỘT nút «Báo cáo bàn giao» (M15, quyền Detail); «Đóng cưỡng bức» nằm ở chân hộp báo cáo (người có ForceClose mà không có Detail thì nút ở dòng là Đóng cưỡng bức). KHÔNG Xuất / Nhập Excel, KHÔNG chọn dòng, KHÔNG ô / cột Khách sạn.
// `?shiftId=` (FixLink của Đóng ngày) do trang đọc rồi truyền vào `initialShiftId`: lọc đúng một ca, bỏ khoảng ngày — hiện ở ô lọc cột «Mã ca» (không còn dòng chữ riêng phía trên bảng).
import { ChangeDetectionStrategy, Component, Injector, effect, inject, input, output, untracked } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, DefaultTimeWindow, TableColumnConfig, col, colStt, colAction, rowBtn, cellText, cellDateTime, cellUser, findDateRange, findNumber,
} from '@ui/base/base-main-module.component';
import type { StatusOption } from '@ui/status-chips/status-chips.state';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { SHIFT_CLOSE_KIND, SHIFT_PAGE_SIZE, SHIFT_ROLE_ACTIONS, SHIFT_STATUS, MinUserRef, ShiftDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import { HotelSystemDateService } from '../../../shared/system-date/hotel-system-date.service';
import { canForceClose, dateRangeInvalid, defaultDateRange, failClosedRoleKeys, lookupFlexWidth, shiftIdOf, statusKey, syncOpenedWindow, systemAt, systemDayToDate, userFilterOptions } from '../shift.util';
import { ShiftReportComponent } from '../report/shift-report.component';
import { ShiftForceFormComponent } from '../force/shift-force-form.component';

/** Tham số của KHUNG (phân trang, sắp xếp, siêu dữ liệu lọc của lõi) — không phải bộ lọc người dùng đặt. */
const FRAME_ONLY_PARAMS = new Set(['pageIndex', 'pageSize', 'sortby', 'sorttype', 'sortBy', 'sortType', 'filterMeta']);

/** Thứ tự chip: Đang mở · Chờ duyệt đóng · Đã đóng («Tất cả» do lõi thêm đầu hàng). */
const CHIP_ORDER = [SHIFT_STATUS.Open, SHIFT_STATUS.PendingClose, SHIFT_STATUS.Closed];

/** Tổng bề rộng các cột hiện sẵn TRỪ «Loại đóng»: STT 50 · Mã ca 160 · Người dùng 160 · Trạng thái 170 · Giờ mở 210 · Giờ đóng 210 · Chênh lệch 100 · cột nút 54. Đổi bề rộng một cột ⇒ sửa số này. */
const OTHER_COLUMNS_PX = 1114;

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
  override isChangeUrl = false;                // trong hộp: không ghi địa chỉ của trang đứng sau
  override isPathToParrams = false;
  override isAutoHeightTable = false;          // §B17 chế độ (B) cao cố định — bảng cuộn trong khung, đầu bảng dính
  override heightTable = 420;

  /** Mã ca của liên kết sâu (`?shiftId=`) do trang truyền vào; null = xem cả danh sách. */
  readonly initialShiftId = input<number | null>(null);
  /** Có ca vừa được đóng cưỡng bức ⇒ trang đọc lại «Ca của tôi» khi đóng hộp. */
  readonly changed = output<void>();

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    // Mã ca = ô số → tham số `id` (máy chủ: đúng một ca, bỏ khoảng ngày — cùng đường với mở sâu từ Đóng ngày). Ô số của lõi chừa chỗ cho mũi tên tăng giảm: hẹp hơn 160px là chữ gợi ý bị cắt.
    col('id', { width: '160px', sticky: true, sortable: false, cell: cellText('strong'), find: findNumber({ placeholder: 'shift.find.id' }) }),
    col('userId', { field: 'userId', width: '160px', sticky: true, sortable: false, cell: cellUser('userObject'), find: { type: 'select', items: () => this.userOptions, param: 'userId' } }),
    // WIDTH-OK: pill tự vẽ kèm chữ «quá giờ» trong ô — lõi không đo được nội dung
    col('status', { width: '170px', sortable: false, cell: cellText(), headerTooltip: 'shift.unclosedAlwaysShown', find: { type: 'select', items: () => this.statusOptions, param: 'status' } }),
    // Ô lọc ngày = bản hai ô «Từ ngày – Đến ngày» của lõi như các danh sách khác (cần ~210px).
    col('openedAt', { width: '210px', cell: cellDateTime(), find: { ...findDateRange(), param: 'openedAt' } }),
    col('closedAt', { width: '210px', cell: cellDateTime(), find: { ...findDateRange(), param: 'closedAt' } }),
    col('difference', { width: '100px', sortable: false, align: 'right', cell: cellText() }),
    // Cột chữ không ghim nhận phần bề ngang dư của hộp (cột nút không bị giãn).
    col('closeKind', { width: lookupFlexWidth(130, OTHER_COLUMNS_PX, window.innerWidth), sortable: false, cell: cellText(), find: { type: 'select', items: () => this.closeKindOptions, param: 'closeKind' } }),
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
  closeKindOptions: StatusOption[] = [];
  userOptions: StatusOption[] = [];
  /** Lượt tìm trước đang lọc đúng một ca (`id`) — để đặt lại khoảng ngày khi người dùng xoá ô Mã ca. */
  private oneShift = false;
  /** Lượt tìm trước đang lọc theo «Giờ đóng» — để bỏ / đặt lại khoảng «Giờ mở» mặc định đúng lúc bộ lọc đó bật / tắt. */
  private closedFiltered = false;

  /** Gắn service và bật hàng chip trạng thái (chọn MỘT; đếm qua GET Count, cùng bộ lọc với lưới). */
  constructor(injector: Injector) {
    super(injector, ShiftService);
    this.initStatusChips({ param: 'status', order: CHIP_ORDER, multi: false }, () => this.statusOptions, (p) => this.service.count(this.apiParams(p)));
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

  /** Dựng nhãn các chip trạng thái, đặt bộ lọc một ca của liên kết sâu (nếu có) rồi khởi tạo danh sách. */
  override ngOnInit() {
    this.statusOptions = CHIP_ORDER.map((id) => ({ id, name: this.translate.instant(`shift.statusValue.${statusKey(id)}`) }));
    this.closeKindOptions = [
      { id: SHIFT_CLOSE_KIND.Normal, name: this.translate.instant('shift.closeKindValue.normal') },
      { id: SHIFT_CLOSE_KIND.Forced, name: this.translate.instant('shift.closeKindValue.forced') },
    ];
    const shiftId = shiftIdOf(this.initialShiftId());
    if (shiftId !== null) (this.params as unknown as Record<string, unknown>)['id'] = shiftId;
    super.ngOnInit();
    this.loadUsers();
  }

  /** Nạp sẵn người có ca cho ô lọc «Người dùng»; lỗi thì ô chọn chỉ còn «Tất cả», lưới vẫn dùng được. */
  private loadUsers(): void {
    this.service.searchUsers().subscribe({
      next: (res) => {
        this.userOptions = userFilterOptions(this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<MinUserRef[]>(res) : null);
        this.cdr.markForCheck();
      },
      error: () => { this.userOptions = []; },
    });
  }

  /** Cửa sổ mặc định theo NGÀY (máy chủ nhận ngày, không nhận giờ); đang xem đúng một ca (`id` hợp lệ) thì không đặt khoảng. */
  protected override applyDefaultTimeWindow(): void {
    if (shiftIdOf((this.params as unknown as Record<string, unknown>)['id']) !== null) {
      this.appliedTimeWindow = null;
      return;
    }
    const range = defaultDateRange(systemDayToDate(this.systemDate?.value()?.day) ?? new Date());
    this.appliedTimeWindow = { openedAtFrom: range.from, openedAtTo: range.to };
    Object.assign(this.params as unknown as Record<string, unknown>, this.appliedTimeWindow);
  }

  /** Chặn gọi khi khoảng ngày sai (máy chủ cũng từ chối — R-10-05-5) rồi tải; lọc theo «Giờ đóng» thì không để khoảng «Giờ mở» mặc định cắt mất ca. */
  override searchPage(): void {
    this.restoreWindowAfterOneShift();
    this.closedFiltered = syncOpenedWindow(this.params as unknown as Record<string, unknown>, this.appliedTimeWindow, this.closedFiltered);
    this.rangeInvalid = dateRangeInvalid(this.params as unknown as Record<string, unknown>);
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

  /** Bỏ ô lọc trống (ô chọn «Tất cả», ô ngày đã xoá); ô «Mã ca» chỉ gửi số nguyên dương trong tầm int — `id` rỗng thì máy chủ hiểu là «một ca». */
  private apiParams(params: Record<string, unknown>): Record<string, unknown> {
    const rest = Object.fromEntries(Object.entries(params).filter(([, value]) => value !== null && value !== undefined && value !== ''));
    if (shiftIdOf(rest['id']) === null) delete rest['id'];
    return rest;
  }

  /** Rời bộ lọc «đúng một ca» (xoá ô Mã ca sau khi mở bằng liên kết sâu) mà chưa có khoảng ngày nào ⇒ đặt lại khoảng mặc định. */
  private restoreWindowAfterOneShift(): void {
    const p = this.params as unknown as Record<string, unknown>;
    const one = shiftIdOf(p['id']) !== null;
    if (this.oneShift && !one && !p['openedAtFrom'] && !p['openedAtTo']) {
      this.applyDefaultTimeWindow();
      this.closedFiltered = false;   // khoảng mặc định vừa đặt lại: đang lọc Giờ đóng thì bỏ ngay ở bước sau
    }
    this.oneShift = one;
  }

  /** Đổi tài khoản: về bộ lọc mặc định rồi tìm lại; đổi khách sạn: tìm lại với bộ lọc hiện có. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.setDefaultFind();
    else this.search();
    this.loadUsers();
  }

  /** Định dạng số tiền VND nguyên; trống (ca chưa đóng — đếm mù) ⇒ dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Nhãn trạng thái đã dịch của một dòng. */
  statusText(row: ShiftDTO): string { return this.translate.instant(`shift.statusValue.${statusKey(row.status)}`); }

  /** Nhãn loại đóng (Thường / Cưỡng bức) của một dòng; ca chưa đóng ⇒ dấu gạch. */
  closeKindText(row: ShiftDTO): string {
    return row.closeKind === null || row.closeKind === undefined ? '—' : this.translate.instant(row.closeKind === SHIFT_CLOSE_KIND.Forced ? 'shift.closeKindValue.forced' : 'shift.closeKindValue.normal');
  }

  /** Hành động của dòng — MỘT nút (cột gọn): Báo cáo bàn giao (trong đó có «Đóng cưỡng bức»); người không có quyền Detail nhưng có ForceClose thì nút dòng là Đóng cưỡng bức để không mất đường làm. */
  get rowActions() {
    if (this.hasRole(this.roleKey.Detail)) {
      return [
        rowBtn('description', (el: ShiftDTO) => this.openReport(el), {
          label: this.translate.instant('shift.reportOpen'), tooltip: this.translate.instant('shift.reportOpen'), role: this.roleKey.Detail, out: true,
        }),
      ];
    }
    return [
      rowBtn('gavel', (el: ShiftDTO) => this.openForceClose(el), {
        label: this.translate.instant('shift.force.open'), tooltip: this.translate.instant('shift.force.open'), role: this.roleKey.ForceClose, out: true,
        show: (el: ShiftDTO) => canForceClose(el, this.roleContext.accountInfo?.id),
      }),
    ];
  }

  /** Mở báo cáo bàn giao của ca (quyền Detail); đóng cưỡng bức từ trong hộp xong thì đọc lại danh sách và báo trang. */
  openReport(row: ShiftDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    this.dialog.open(ShiftReportComponent, {
      data: { dto: row, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, onChanged: () => this.afterShiftClosed() },
      autoFocus: false, panelClass: ['dialog-fullscreen'],
    });
  }

  /** Mở hộp Đóng cưỡng bức — chỉ ca đang mở của người khác (quyền ForceClose). */
  openForceClose(row: ShiftDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.ForceClose) || !canForceClose(row, this.roleContext.accountInfo?.id)) return;
    this.dialog.open(ShiftForceFormComponent, {
      data: { dto: row, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, onChanged: () => this.afterShiftClosed() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-lg'],
    });
  }

  /** Có ca vừa đổi trạng thái: đọc lại danh sách (kèm số trên chip) và báo trang. */
  private afterShiftClosed(): void {
    this.search();
    this.changed.emit();
  }
}
