// bills/e-invoice-bill-picker.component.ts — M3 «Chọn bill để lập hoá đơn» (screens.yaml EInvoiceBillPicker; F-09-01 R-09-01-4…8). Route `e-invoice/bills`.
// Mỗi bill kèm kết quả kiểm sẵn GATE-10 (KHAC_KHACH_SAN · BILL_KHONG_CO_DOANH_THU · BILL_DA_HUY · DA_TRONG_HOA_DON · đơn chưa hoàn tất); bill có vướng hiện xám + mã, KHÔNG dùng để lập.
// Công tắc «Hiện bill không đủ điều kiện» (mặc định bật). «Tạo hoá đơn nháp (N)» với bill đủ điều kiện đang chọn · «Chọn tất cả bill đủ điều kiện» (máy chủ tính qua mọi trang, ≤ 1000 — SELECT_OVER_LIMIT).
// Đến từ M2 với bill đã chọn (router state) ⇒ mở ngay hộp lập nháp M4.

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { EInvoiceService } from '../e-invoice.service';
import { GEmptyStateComponent } from '@ui/states';
import { TableColumnConfig, col, pageBtn, bulkBtn, cellText } from '@ui/base/base-main-module.component';
import { EInvoiceBillInput, EInvoiceCreateDialogData } from '../e-invoice.model';
import { EInvoiceTabsComponent } from '../parts/e-invoice-tabs.component';
import { mustStop, toBillInput } from '../e-invoice.util';
import { EInvoiceBillListBase } from './e-invoice-bill-list.base';
import { EInvoiceCreateComponent } from '../create/e-invoice-create.component';

@Component({
  selector: 'app-e-invoice-bill-picker',
  templateUrl: './e-invoice-bill-picker.component.html',
  imports: [SharedModule, GEmptyStateComponent, EInvoiceTabsComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceBillPickerComponent extends EInvoiceBillListBase implements OnInit {
  override tableColumnSettingKey = 'EInvoiceBillPicker';
  override columnConfigs: TableColumnConfig[] = EInvoiceBillListBase.baseColumns([
    col('revenueCount', { width: '90px', sortable: false, cell: cellText() }),
    EInvoiceBillListBase.revenueColumn(),
    EInvoiceBillListBase.guestInfoColumn(),
    col('revenuePageCount', { width: '100px', sortable: false, cell: cellText() }),
    col('eligibilityText', { width: '240px', sortable: false, cell: cellText(undefined, { wrap: true }) }),
  ]);

  /** Hiện bill không đủ điều kiện (R-09-01-6, mặc định bật). */
  showIneligible = true;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Vòng đời lớp nền; đến từ M2 kèm bill ⇒ mở M4 ngay. */
  override ngOnInit(): void {
    super.ngOnInit();
    const carried = (history.state?.eInvoiceBills ?? null) as EInvoiceBillInput[] | null;
    if (Array.isArray(carried) && carried.length) {
      history.replaceState({ ...history.state, eInvoiceBills: null }, '');
      this.openCreate(carried);
    }
  }

  /** Tham số riêng của màn gửi kèm SearchBills. */
  protected extraParams(): Record<string, unknown> { return { showIneligible: this.showIneligible }; }

  /** Đổi công tắc ⇒ tải lại trang 1. */
  toggleIneligible(value: boolean): void {
    this.showIneligible = value;
    this.search();
  }

  /** Nút trên thanh đầu trang. */
  get pageActions() {
    return [
      pageBtn('done_all', this.translate.instant('e-invoice.selectAllEligible'), () => void this.createFromAll(), { role: this.roleKey['CreateDraft'], disabled: this.running }),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** «Tạo hoá đơn nháp (N)». */
  get bulkActions() {
    const n = this.selectedEligible().length;
    return [bulkBtn('post_add', this.translate.instant('e-invoice.createDraftN', { n }), () => this.createFromSelection(), { role: this.roleKey['CreateDraft'], disabled: n === 0 })];
  }

  /** Tác vụ của từng dòng. */
  get rowActions() { return []; }

  /** Bill đủ điều kiện đang chọn trên trang (lessons #19) ⇒ M4. */
  createFromSelection(): void {
    const bills = this.selectedEligible().map(toBillInput);
    if (!bills.length) { this.gSnack.warn({ title: this.translate.instant('e-invoice.noEligibleSelected') }); return; }
    this.openCreate(bills);
  }

  /** «Chọn tất cả bill đủ điều kiện» theo bộ lọc hiện tại (SelectAll — máy chủ tính, ≤ 1000) ⇒ M4. */
  async createFromAll(): Promise<void> {
    if (this.running) return;
    const turn = this.roleContext.currentDepartment;
    this.running = true;
    try {
      const res = await firstValueFrom(this.service.searchBills({ ...this.convertArrayParamsToString(this.params), selectAll: true, showIneligible: false, pageIndex: 1 }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status) { this.gSnack.error({ title: res?.message || this.translate.instant('e-invoice.failed') }); return; }
      const bills = (res.data ?? []).filter((b) => b.isEligible).map(toBillInput);
      if (!bills.length) { this.gSnack.warn({ title: this.translate.instant('e-invoice.noEligible') }); return; }
      this.openCreate(bills);
    } catch {
      this.gSnack.error({ title: this.translate.instant('e-invoice.failed') });
    } finally {
      this.running = false;
      this.cdr.markForCheck();
    }
  }

  /** M4 — hộp lập nháp (dialog-xl). Lưu xong ⇒ bỏ chọn, nạp lại. */
  openCreate(bills: EInvoiceBillInput[]): void {
    if (!this.hasRole(this.roleKey['CreateDraft'])) return;
    const data: EInvoiceCreateDialogData = { bills };
    this.openEditDialogAny(EInvoiceCreateComponent, data, 'dialog-xl', (saved: unknown) => {
      if (!saved) return;
      this.selection.clear();
      this.searchPage();
    }, undefined, { disableClose: true });
  }
}
