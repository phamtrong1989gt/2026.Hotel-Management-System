// integrity/stock-integrity.component.ts — M7 «Kiểm toàn vẹn kho» (screens.yaml StockIntegrityList, type: list, CHỈ ĐỌC; F-12-05 R-12-05-38, 39). Route phẳng `stock-integrity` = RouterLink của adm.RoleController StockIntegrity (script sso-130; A-200 tách từ Stock) — mục menu «Kiểm toàn vẹn kho» đứng riêng.
// Hàng công cụ: ô Ngày kiểm (mặc định ngày hệ thống, không chọn quá ngày hệ thống; khoá + ghi chú «Kiểm này theo trạng thái hiện tại» khi lọc NA-27 / NA-28 — UI-12-05-6). KHÔNG nút «Làm mới» riêng: biểu tượng làm mới của lưới (và ⋮ «Tải lại») đọc lại ngày hệ thống rồi kiểm lại.
// Lọc ở tiêu đề cột: Kiểm (chọn một trong bốn, hiện TÊN — không hiện mã kỹ thuật). Mức khi Đóng ngày là pill (Cảnh báo cần lý do cam · Cảnh báo vàng). Thông điệp xuống dòng, hiện đủ (cellText wrap). Người thực hiện trống ⇒ «Không xác định».
// Cột tác vụ «Mở chỗ sửa» (chỉ khi `FixLink` trỏ màn CÓ THẬT) + «Xem» (M8 — dữ liệu dòng đã tải, không endpoint riêng); bấm đúp ⇒ M8. Chưa có ngày hệ thống ⇒ g-note, ô ngày khoá, KHÔNG gọi kiểm.

import { Component, Injector, DestroyRef, ChangeDetectionStrategy, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, rowBtn, cellText, cellDate, cellDateTime, cellUser, cellPill,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { STOCK_INTEGRITY_CHECKS, STOCK_ISSUE_LEVEL, STOCK_PAGE_SIZE, STOCK_ROLE_ACTIONS, StockIntegrityIssueDTO } from '../stock.model';
import { StockIntegrityService } from './stock-integrity.service';
import {
  StockFixTarget, checkNameKey, failClosedRoleKeys, formContextOf, formatDmy, integrityDateInvalid, integrityDateLocked, resolveStockFixLink, toDateOnlyString,
} from '../stock.util';
import { StockIntegrityDetailComponent } from '../integrity-detail/stock-integrity-detail.component';
import { stableDayDate } from '../../../shared/stable-day-date.util';

/** Pill Mức khi Đóng ngày (`NightAuditIssueLevel`; F-12-05 M3). Chữ Việt nguyên văn + khoá dịch (PILL-01). */
export const STOCK_ISSUE_LEVEL_PILL = {
  [STOCK_ISSUE_LEVEL.Block]: { text: 'Chặn', textKey: 'stock.issueLevels.0', icon: 'block', color: 'error' as const },
  [STOCK_ISSUE_LEVEL.HighWarning]: { text: 'Cảnh báo cao', textKey: 'stock.issueLevels.1', icon: 'priority_high', color: 'error' as const },
  [STOCK_ISSUE_LEVEL.ReasonWarning]: { text: 'Cảnh báo cần lý do', textKey: 'stock.issueLevels.2', icon: 'edit_note', color: 'warn' as const },
  [STOCK_ISSUE_LEVEL.Warning]: { text: 'Cảnh báo', textKey: 'stock.issueLevels.3', icon: 'warning', color: 'warning' as const },
};

@Component({
  selector: 'app-stock-integrity',
  templateUrl: './stock-integrity.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [StockIntegrityService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockIntegrityComponent extends BaseMainModuleComponent<StockIntegrityIssueDTO, StockIntegrityService> implements OnInit {
  override moduleName = 'StockIntegrity';                // = id adm.RoleController (script sso-130) — quyền Index (decisions #34 đảo #7)
  override tableColumnSettingKey = 'StockIntegrityV2';  // khoá lưu cấu hình cột riêng của M7 (khoá mới: bản cũ còn cột «Mã vướng»)
  override modulePrefix = 'stock';

  // Cột theo screens.yaml StockIntegrityList.columns. Máy chủ sắp cố định Mã kiểm tăng dần rồi Thời điểm ghi giảm dần (R-12-05-38) ⇒ mọi cột `sortable: false`.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('checkCode', { label: 'stock.integrity.checkCode', width: '190px', sortable: false, cell: cellText('strong'), find: { type: 'select', param: 'checkCode', isNumber: false, items: () => this.checkOptions } }),
    // WIDTH-OK: giữ bề rộng đang dùng cho tiêu đề «Mức khi Đóng ngày» và nhãn «Cảnh báo cần lý do».
    col('level', { label: 'stock.integrity.level', width: '150px', sortable: false, cell: cellPill(STOCK_ISSUE_LEVEL_PILL) }),
    col('message', { label: 'stock.integrity.message', width: '260px', sortable: false, cell: cellText(undefined, { wrap: true }) }),   // câu vướng dài (tên phiếu + trạng thái + ngày): hiện đủ, xuống dòng — không cắt «…» khi không có tooltip
    col('date', { label: 'stock.integrity.date', width: '130px', sortable: false, cell: cellDate() }),
    col('productName', { label: 'stock.integrity.productName', width: '200px', sortable: false, cell: cellText() }),
    col('userId', { hidden: true, label: 'stock.integrity.userId', width: '170px', sortable: false, cell: cellUser('userObject') }),
    col('objectId', { label: 'stock.integrity.objectId', width: '130px', hidden: true, sortable: false, cell: cellText() }),
    col('actedAt', { label: 'stock.integrity.actedAt', width: '170px', hidden: true, sortable: false, cell: cellDateTime() }),
    colAction(),
  ];

  /** Ngày hệ thống (`yyyy-MM-dd`); null = khách sạn chưa có hoặc chưa nạp. */
  systemDate: string | null = null;

  /** Đã nạp ngữ cảnh cho vai trò hiện tại. */
  contextLoaded = false;

  /** Bốn kiểm cho ô lọc Kiểm: giá trị là mã (máy chủ lọc theo mã), chữ là tên đọc được. */
  checkOptions: { id: string; name: string }[] = [];

  /** Biểu tượng làm mới ở đầu cột thao tác: đọc lại ngày hệ thống rồi kiểm lại. */
  override headerActions = this.buildHeaderActions();

  private contextSubscription?: Subscription;

  /** Gọi lớp nền với service Kiểm toàn vẹn; dựng lại biểu tượng làm mới (tooltip) mỗi khi đổi ngôn ngữ. */
  constructor(injector: Injector) {
    super(injector, StockIntegrityService);
    this.translate.onLangChange.pipe(takeUntilDestroyed(injector.get(DestroyRef))).subscribe(() => { this.headerActions = this.buildHeaderActions(); });
  }

  /** Dựng lại biểu tượng làm mới (tooltip theo ngôn ngữ đang chọn; dựng lại khi đổi ngôn ngữ). */
  private buildHeaderActions() {
    return { action: [{ icon: 'refresh', tooltip: this.translate.instant('stock.reload'), click: () => this.refresh() }] };
  }

  /** Cỡ trang mặc định 50 (R-12-05-38). */
  protected override get defaultPageSize(): number { return STOCK_PAGE_SIZE; }

  /** Dựng tên bốn kiểm đã dịch rồi chạy vòng đời lớp nền. */
  override ngOnInit() {
    this.checkOptions = STOCK_INTEGRITY_CHECKS.map((code) => ({ id: code, name: this.translate.instant(checkNameKey(code)) }));
    super.ngOnInit();
  }

  /** Tên đọc được của kiểm (không hiện mã). */
  checkName(row: StockIntegrityIssueDTO): string { return this.translate.instant(checkNameKey(row.checkCode)); }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, STOCK_ROLE_ACTIONS);
  }

  /** Chỉ gọi kiểm khi đã biết ngày hệ thống (chưa nạp ⇒ nạp rồi tự tìm), khách sạn ĐÃ có ngày hệ thống và Ngày kiểm không quá ngày hệ thống. */
  override initCheckParrams(): boolean {
    if (!this.contextLoaded) {
      this.loadContext();
      return false;
    }
    return this.systemDate !== null && !integrityDateInvalid((this.params as any)['date'], this.systemDate);
  }

  /** Nạp ngày hệ thống (GET GetFormContext) một lần mỗi vai trò rồi tìm; thiếu quyền Index thì không gọi. */
  private loadContext(): void {
    if ((this.contextSubscription && !this.contextSubscription.closed) || !this.hasRole(this.roleKey.Index)) return;
    this.contextSubscription = this.service.formContext().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const context = this.responseAdapter.mutation(res).ok ? formContextOf(this.responseAdapter.payload<unknown>(res)) : null;
        if (!context) { this.loadError = true; this.cdr.markForCheck(); return; }
        this.contextLoaded = true;
        this.systemDate = context.systemDate;
        if (this.systemDate) this.search();
        this.cdr.markForCheck();
      },
      error: () => { this.loadError = true; this.cdr.markForCheck(); },
    });
  }

  /** Đổi VAI TRÒ / «Tải lại tất cả» ⇒ nạp lại ngày hệ thống rồi kiểm lại. */
  protected override onContextChanged(_change: ContextChange): void {
    this.contextSubscription?.unsubscribe();
    this.contextLoaded = false;
    this.systemDate = null;
    this.listData = [];
    this.loadContext();
  }

  /** Ô Ngày kiểm khoá (chưa có ngày hệ thống, hoặc đang lọc NA-27 / NA-28 — UI-12-05-6). */
  get dateLocked(): boolean { return !this.systemDate || integrityDateLocked((this.params as any)['checkCode']); }

  /** Đang lọc một kiểm theo trạng thái hiện tại ⇒ ghi chú dưới ô ngày. */
  get currentStateNote(): boolean { return integrityDateLocked((this.params as any)['checkCode']); }

  /** Giá trị ô Ngày kiểm: ngày đã chọn, không thì ngày hệ thống. */
  get dateValue(): Date | null { return stableDayDate((this.params as any)['date'] ?? this.systemDate); }

  /** Ngày lớn nhất chọn được = ngày hệ thống. */
  get maxDate(): Date | null { return stableDayDate(this.systemDate); }

  /** Ngày đang kiểm «dd/MM/yyyy» (câu rỗng của lưới). */
  get dayText(): string { return formatDmy((this.params as any)['date'] ?? this.systemDate); }

  /** Đổi Ngày kiểm: bằng ngày hệ thống / trống ⇒ bỏ tham số (máy chủ mặc định ngày hệ thống). Tải lại. */
  setDate(value: unknown): void {
    const day = toDateOnlyString(value);
    const params = this.params as unknown as Record<string, unknown>;
    if (day === null || day === this.systemDate) delete params['date'];
    else params['date'] = day;
    this.search();
  }

  /** Làm mới: đọc lại ngày hệ thống (vừa Đóng ngày thì khác) rồi kiểm lại cho ngày đang chọn. */
  refresh(): void {
    this.contextSubscription?.unsubscribe();
    this.contextLoaded = false;
    this.loadContext();
  }

  /** Đích «Mở chỗ sửa» của một vướng (null = màn chưa có ⇒ không hiện nút). */
  fixTarget(row: StockIntegrityIssueDTO): StockFixTarget | null { return resolveStockFixLink(row.fixLink, row.productName); }

  /** Nút trang: nút chung của lõi («Tải lại» đi qua {@link refresh}) + trợ giúp (không Thêm / Xuất — UI-12-05-7). */
  get pageActions() {
    return [...this.basePageActions.map((a) => (a.icon === 'refresh' ? { ...a, click: () => this.refresh() } : a)), this.baseHelpAction];
  }

  /** Cột tác vụ: «Mở chỗ sửa» (khi có đích thật) · «Xem» (M8). */
  get rowActions() {
    return [
      rowBtn('build', (el: StockIntegrityIssueDTO) => this.openFix(el), {
        label: this.translate.instant('stock.openFix'), tooltip: this.translate.instant('stock.openFix'), out: true, readSafe: true, show: (el: StockIntegrityIssueDTO) => this.fixTarget(el) !== null,
      }),
      rowBtn('visibility', (el: StockIntegrityIssueDTO) => this.openDetail(el), {
        label: this.translate.instant('stock.view'), tooltip: this.translate.instant('stock.view'), role: this.roleKey.Index, out: true, readSafe: true,
      }),
    ];
  }

  /** M8 «Chi tiết vướng» (`dialog-md`, chỉ đọc) từ dòng đã tải; đóng KHÔNG tải lại lưới. */
  openDetail(row: StockIntegrityIssueDTO | null): void {
    if (!row) return;
    super.openEditDialog(StockIntegrityDetailComponent, row, 'dialog-md', () => undefined);
  }

  /** Mở chỗ sửa của module sở hữu dữ liệu (đích đã lọc qua `resolveStockFixLink`). */
  openFix(row: StockIntegrityIssueDTO): void {
    const target = this.fixTarget(row);
    if (target) void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, ...target.path], { queryParams: target.queryParams });
  }
}
