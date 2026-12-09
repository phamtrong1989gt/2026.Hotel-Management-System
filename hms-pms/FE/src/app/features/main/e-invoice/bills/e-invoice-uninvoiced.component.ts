// bills/e-invoice-uninvoiced.component.ts — M2 «Bill chưa lập hoá đơn» (screens.yaml EInvoiceUninvoicedBillList; F-09-01 R-09-01-56). Route `e-invoice/uninvoiced`. Màn CHỈ ĐỌC.
// Bill của đơn hoàn tất có doanh thu chưa nằm trong hoá đơn còn hiệu lực (OnlyUninvoiced); nhãn «Có trong nháp số …». Mặc định Từ ngày hoàn tất = hôm nay − 30, Đến = hôm nay [AI-PROPOSED: ngày đồng hồ — ngày hệ thống đọc sau].
// Chọn dòng ⇒ «Chuyển sang Lập hoá đơn»: mang bill đã chọn sang M3 (router state) — M3 mở ngay hộp lập nháp M4.

import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { EInvoiceService } from '../e-invoice.service';
import { GEmptyStateComponent } from '@ui/states';
import { TableColumnConfig, col, bulkBtn, cellText } from '@ui/base/base-main-module.component';
import { EInvoiceTabsComponent } from '../parts/e-invoice-tabs.component';
import { toBillInput } from '../e-invoice.util';
import { EInvoiceBillListBase } from './e-invoice-bill-list.base';

@Component({
  selector: 'app-e-invoice-uninvoiced',
  templateUrl: './e-invoice-uninvoiced.component.html',
  imports: [SharedModule, GEmptyStateComponent, EInvoiceTabsComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceUninvoicedComponent extends EInvoiceBillListBase {
  override tableColumnSettingKey = 'EInvoiceUninvoiced';
  override columnConfigs: TableColumnConfig[] = EInvoiceBillListBase.baseColumns([
    EInvoiceBillListBase.revenueColumn(),
    col('inDraftText', { width: '160px', sortable: false, cell: cellText('warn') }),
  ]);

  constructor(injector: Injector) {
    super(injector);
  }

  /** Chỉ bill chưa nằm trong hoá đơn còn hiệu lực. */
  protected extraParams(): Record<string, unknown> { return { onlyUninvoiced: true }; }

  /** Nút trên thanh đầu trang: Lịch sử · nút chung · trợ giúp. */
  get pageActions() { return [this.historyPageAction, ...this.basePageActions, this.baseHelpAction]; }

  /** «Chuyển sang Lập hoá đơn (N)». */
  get bulkActions() {
    const n = this.selectedEligible().length;
    return [bulkBtn('post_add', this.translate.instant('e-invoice.moveToCreate', { n }), () => this.moveToCreate(), { role: this.roleKey['CreateDraft'], disabled: n === 0 })];
  }

  /** Tác vụ của từng dòng. */
  get rowActions() { return []; }

  /** Mang bill đủ điều kiện đang chọn sang M3 (router state; không qua URL). */
  moveToCreate(): void {
    const bills = this.selectedEligible().map(toBillInput);
    if (!bills.length) return;
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'e-invoice', 'bills'], { state: { eInvoiceBills: bills } });
  }
}
