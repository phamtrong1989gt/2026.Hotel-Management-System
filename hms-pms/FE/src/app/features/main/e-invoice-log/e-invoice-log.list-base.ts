// e-invoice-log.list-base.ts — LỚP NỀN chung của ba tab (M1 hoá đơn · M3 nhật ký nhà cung cấp · M5 bill đã lập hoá đơn): quyền fail-closed (RD-75), ô lọc theo `param` của cột (lessons #23),
// dừng sau `await` khi rời màn / đổi khách sạn (lessons #25), mở hộp chi tiết M2 (quyền Detail). CHỈ ĐỌC: không Xuất / Nhập / Lịch sử (UI-09-06-12).

import { DestroyRef, Directive, Injector } from '@angular/core';
import type { ContextChange } from '@core/services/role-context.service';
import { BaseMainModuleComponent } from '@ui/base/base-main-module.component';
import { EINVOICE_LOG_PAGE_SIZE, EINVOICE_LOG_PAGE_SIZES, EINVOICE_LOG_ROLE_ACTIONS } from './e-invoice-log.model';
import { EInvoiceLogService } from './e-invoice-log.service';
import { failClosedRoleKeys } from './e-invoice-log.util';
import { EInvoiceLogDetailComponent } from './detail/e-invoice-log-detail.component';

@Directive()
export abstract class EInvoiceLogListBase<T> extends BaseMainModuleComponent<T, EInvoiceLogService> {
  override moduleName = 'EInvoiceLog';
  override modulePrefix = 'e-invoice-log';
  override pageSizeOptions = EINVOICE_LOG_PAGE_SIZES;

  protected destroyed = false;

  /** Gắn dịch vụ tra cứu và đánh dấu đã huỷ khi rời trang. */
  protected constructor(injector: Injector) {
    super(injector, EInvoiceLogService);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; });
  }

  /** Cỡ trang mặc định 20 (EInvoiceLogRules.DefaultPageSize). */
  protected override get defaultPageSize(): number { return EINVOICE_LOG_PAGE_SIZE; }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey(): void {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, EINVOICE_LOG_ROLE_ACTIONS);
  }

  /** Đổi tài khoản / khách sạn ⇒ nạp lại lưới (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.search();
  }

  readonly runSearch = (): void => this.search();

  /** Quyền xem từng tab cho hàng tab (fail-closed qua khoá giả của initGetRoleKey). */
  get tabAccess(): { index: boolean; logs: boolean; locks: boolean } {
    return { index: this.hasRole(this.roleKey['Index']), logs: this.hasRole(this.roleKey['LogIndex']), locks: this.hasRole(this.roleKey['Locks']) };
  }

  /** Tên tham số lọc của cột (`param` — lessons #23). */
  findKey(col: any): string { return col?.find?.param || this.getParamKey(col); }

  /** Ghi giá trị một ô lọc vào `params`. */
  setFindValue(col: any, value: unknown): void {
    (this.params as Record<string, unknown>)[this.findKey(col)] = value;
  }

  /** M2 — hộp chi tiết hoá đơn (quyền Detail; fullscreen, chỉ đọc). Hộp trả `{ logsOf: id }` khi người dùng chọn «Nhật ký nhà cung cấp của hoá đơn này». */
  openDetail(row: { id: number } | null, support = false): void {
    if (!row?.id || !this.hasRole(this.roleKey['Detail'])) return;
    this.openEditDialogAny(EInvoiceLogDetailComponent, { id: row.id, support }, 'dialog-fullscreen', (result: { logsOf?: number; invoiceNo?: string | null } | null) => {
      // `invoiceNo` = số hoá đơn để dòng «Đang xem nhật ký của hoá đơn …» không hiện Id (dev 2026-12-24).
      if (result?.logsOf) void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'e-invoice-log', 'logs'], { queryParams: { eInvoiceId: result.logsOf, ...(result.invoiceNo ? { invoiceNo: result.invoiceNo } : {}) } });
    });
  }
}
