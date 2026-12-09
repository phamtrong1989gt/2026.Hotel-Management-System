// integrity/stock-integrity.component.ts — M7 «Kiểm toàn vẹn kho» (screens.yaml StockIntegrityList, type: list, CHỈ ĐỌC; F-12-05 R-12-05-38, 39). Route `stock/integrity` — trang «Đối soát kho», tab con «Kiểm toàn vẹn kho».
// Hàng công cụ: ô Ngày kiểm (mặc định ngày hệ thống, không chọn quá ngày hệ thống; khoá + ghi chú «Kiểm này theo trạng thái hiện tại» khi lọc NA-27 / NA-28 — UI-12-05-6) + nút «Làm mới» (sm — UL9).
// Lọc ở tiêu đề cột: Mã kiểm (chọn một trong bốn). Mức khi Đóng ngày là pill (Cảnh báo cần lý do cam · Cảnh báo vàng). Thông điệp cắt một dòng có `title`. Người thực hiện trống ⇒ «Không xác định».
// Cột tác vụ «Mở chỗ sửa» (chỉ khi `FixLink` trỏ màn CÓ THẬT) + «Xem» (M8 — dữ liệu dòng đã tải, không endpoint riêng); bấm đúp ⇒ M8. Chưa có ngày hệ thống ⇒ g-note, ô ngày khoá, KHÔNG gọi kiểm.

import { Component, Injector, DestroyRef, ChangeDetectionStrategy, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, rowBtn, cellText, cellDate, cellDateTime, cellUser, cellPill, findText,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { STOCK_INTEGRITY_CHECKS, STOCK_ISSUE_LEVEL, STOCK_PAGE_SIZE, STOCK_ROLE_ACTIONS, StockIntegrityIssueDTO } from '../stock.model';
import { StockService } from '../stock.service';
import {
  StockFixTarget, failClosedRoleKeys, formContextOf, formatDmy, integrityDateInvalid, integrityDateLocked, resolveStockFixLink, toDateOnlyString,
} from '../stock.util';
import { StockTabsComponent } from '../parts/stock-tabs.component';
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
  imports: [SharedModule, GEmptyStateComponent, StockTabsComponent],
  providers: [StockService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockIntegrityComponent extends BaseMainModuleComponent<StockIntegrityIssueDTO, StockService> implements OnInit {
  override moduleName = 'Stock';                        // = id adm.RoleController (script sso-106) — quyền Index (decisions #7)
  override tableColumnSettingKey = 'StockIntegrity';    // khoá lưu cấu hình cột riêng của M7
  override modulePrefix = 'stock';

  // Cột theo screens.yaml StockIntegrityList.columns. Máy chủ sắp cố định Mã kiểm tăng dần rồi Thời điểm ghi giảm dần (R-12-05-38) ⇒ mọi cột `sortable: false`.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('checkCode', { label: 'stock.integrity.checkCode', width: '130px', codeLength: 5, sortable: false, cell: cellText('strong'), find: { ...findText(), param: 'checkCode' } }),
    col('issueCode', { label: 'stock.integrity.issueCode', width: '200px', sortable: false, cell: cellText() }),
    col('level', { label: 'stock.integrity.level', width: '170px', sortable: false, cell: cellPill(STOCK_ISSUE_LEVEL_PILL) }),
    col('message', { label: 'stock.integrity.message', width: '360px', sortable: false, cell: cellText() }),
    col('date', { label: 'stock.integrity.date', width: '130px', sortable: false, cell: cellDate() }),
    col('productName', { label: 'stock.integrity.productName', width: '200px', sortable: false, cell: cellText() }),
    col('userId', { label: 'stock.integrity.userId', width: '170px', sortable: false, cell: cellUser('userObject') }),
    col('objectId', { label: 'stock.integrity.objectId', width: '130px', hidden: true, sortable: false, cell: cellText() }),
    col('actedAt', { label: 'stock.integrity.actedAt', width: '170px', hidden: true, sortable: false, cell: cellDateTime() }),
    colAction(),
  ];

  /** Ngày hệ thống (`yyyy-MM-dd`); null = khách sạn chưa có hoặc chưa nạp. */
  systemDate: string | null = null;

  /** Đã nạp ngữ cảnh cho vai trò hiện tại. */
  contextLoaded = false;

  /** Bốn mã kiểm cho ô lọc Mã kiểm. */
  readonly checkOptions = STOCK_INTEGRITY_CHECKS.map((code) => ({ id: code, name: code }));

  private contextSubscription?: Subscription;

  constructor(injector: Injector) {
    super(injector, StockService);
  }

  /** Cỡ trang mặc định 50 (R-12-05-38). */
  protected override get defaultPageSize(): number { return STOCK_PAGE_SIZE; }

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

  /** Lưới đọc SearchIntegrity (không phải SearchPaged). */
  override searchPageApi(): Observable<any> {
    return this.service.searchIntegrity(this.convertArrayParamsToString(this.params));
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

  /** Nút «Làm mới»: chạy lại kiểm cho ngày đang chọn. */
  refresh(): void { this.search(); }

  /** Đích «Mở chỗ sửa» của một vướng (null = màn chưa có ⇒ không hiện nút). */
  fixTarget(row: StockIntegrityIssueDTO): StockFixTarget | null { return resolveStockFixLink(row.fixLink, row.productName); }

  /** Ô lọc đóng danh sách / Enter ⇒ tìm. */
  readonly runSearch = (): void => this.search();

  /** Tên tham số lọc của một cột ở hàng lọc. */
  findKey(col: any): string {
    return col?.find?.param || this.getParamKey(col);
  }

  /** Ghi giá trị ô lọc Mã kiểm rồi tìm lại. */
  setCheckCode(value: unknown): void {
    const params = this.params as unknown as Record<string, unknown>;
    if (typeof value === 'string' && value !== '') params['checkCode'] = value;
    else delete params['checkCode'];
    this.search();
  }

  /** Ghi giá trị một ô lọc vào `params`. */
  setFindValue(col: any, value: unknown): void {
    (this.params as any)[this.findKey(col)] = value;
  }

  /** Nút trang: nút chung của lõi + trợ giúp (không Thêm / Xuất — UI-12-05-7). */
  get pageActions() {
    return [...this.basePageActions, this.baseHelpAction];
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
