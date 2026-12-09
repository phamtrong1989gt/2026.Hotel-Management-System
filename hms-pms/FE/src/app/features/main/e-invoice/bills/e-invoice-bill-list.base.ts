// bills/e-invoice-bill-list.base.ts — LỚP NỀN chung của hai lưới bill: M2 «Bill chưa lập hoá đơn» và M3 «Chọn bill để lập hoá đơn» (GET SearchBills — R-09-01-6, 8, 56).
// Dòng bill không có Id ⇒ gắn khoá `id` = đơn:Folio:trang (chọn dòng ổn định). Cột / ô lọc giống nhau: Mã đặt phòng (bookingReferences, ≤ 50 mã) · Ngày hoàn tất (completedFrom / To) · Đối tác (keyword).

import { Directive, Injector } from '@angular/core';
import { Observable, map } from 'rxjs';
import { TableColumnConfig, col, colSelect, colStt, colAction, cellText, cellDate, cellMoney, cellBoolIcon, findText, findDateRange } from '@ui/base/base-main-module.component';
import { EInvoiceBillDTO } from '../e-invoice.model';
import { EInvoiceListBase } from '../e-invoice.list-base';
import { billKey, toDateOnly } from '../e-invoice.util';

/** Bill kèm khoá dòng. */
export type EInvoiceBillRow = EInvoiceBillDTO & { id: string };

@Directive()
export abstract class EInvoiceBillListBase extends EInvoiceListBase<EInvoiceBillRow> {
  /** Cột chung (screens.yaml EInvoiceUninvoicedBillList / EInvoiceBillPicker). */
  protected static baseColumns(extra: TableColumnConfig[]): TableColumnConfig[] {
    return [
      colSelect(),
      colStt(),
      col('bookingReference', { width: '140px', sortable: false, codeLength: 12, cell: cellText(), find: { ...findText(), param: 'bookingReferences' } }),
      col('partnerName', { width: '180px', sortable: false, cell: cellText(), find: { ...findText(), param: 'keyword' } }),
      col('completedDate', { width: '120px', sortable: false, cell: cellDate(), find: { ...findDateRange(), param: 'completed' } }),
      col('folioName', { width: '130px', sortable: false, cell: cellText() }),
      col('page', { width: '70px', sortable: false, cell: cellText() }),
      ...extra,
      colAction(),
    ];
  }

  /** Khoảng ngày hoàn tất mặc định 30 ngày gần nhất khi URL chưa có (R-09-01-56) — M2 và M3; BE bắt buộc khoảng ≤ 31 ngày khi không lọc mã đặt phòng (review vòng 1 mục 10). */
  override initParams(): void {
    super.initParams();
    const p = this.params as Record<string, unknown>;
    this.defaultedTo = null;
    if (!p['completedFrom'] && !p['completedTo'] && !p['bookingReferences']) this.applyDefaultRange();
  }

  /** Khoảng mặc định đang áp (giá trị completedTo) — null khi người dùng / URL đã đặt khoảng. */
  private defaultedTo: string | null = null;

  /** Ghi khoảng 30 ngày kết thúc ở {@link defaultRangeEnd} vào `params`. */
  private applyDefaultRange(): void {
    const p = this.params as Record<string, unknown>;
    const to = this.defaultRangeEnd();
    const from = new Date(to.getTime() - 30 * 86_400_000);
    p['completedFrom'] = toDateOnly(from);
    p['completedTo'] = toDateOnly(to);
    this.defaultedTo = p['completedTo'] as string | null;
  }

  /** Ngữ cảnh về sau lưới đầu: khoảng còn là khoảng mặc định mà ngày hệ thống khác đồng hồ máy ⇒ đặt lại theo ngày hệ thống và tải lại. */
  protected override async loadContext(): Promise<void> {
    await super.loadContext();
    const p = this.params as Record<string, unknown>;
    const before = this.defaultedTo;
    if (!this.ctx?.systemDate || before === null || p['completedTo'] !== before) return;
    this.applyDefaultRange();
    if (this.defaultedTo !== before) this.search();
  }

  /** Mốc cuối khoảng mặc định: ngày hệ thống (VW-01, ctx.systemDate) khi đã có; chưa nạp ngữ cảnh ⇒ đồng hồ máy (review vòng 2 mục 8). */
  private defaultRangeEnd(): Date {
    const system = this.ctx?.systemDate ? new Date(this.ctx.systemDate) : null;
    return system && !Number.isNaN(system.getTime()) ? system : new Date();
  }

  /** Cột «Có thông tin khách» dùng ở M3. */
  protected static guestInfoColumn(): TableColumnConfig {
    return col('hasGuestInfo', { sortable: false, cell: cellBoolIcon('person', 'remove', 'success', 'muted') });
  }

  /** Cột tiền Revenue. */
  protected static revenueColumn(): TableColumnConfig {
    return col('revenueTotal', { width: '140px', sortable: false, cell: cellMoney() });
  }

  protected constructor(injector: Injector) {
    super(injector);
  }

  /** Tham số riêng của màn (OnlyUninvoiced / ShowIneligible). */
  protected abstract extraParams(): Record<string, unknown>;

  /** GET SearchBills; đổi khoảng ngày `completed` của ô lọc thành CompletedFrom / CompletedTo; gắn khoá dòng. */
  override searchPageApi(): Observable<any> {
    const p = { ...this.convertArrayParamsToString(this.params), ...this.extraParams() } as Record<string, unknown>;
    return this.service.searchBills(p).pipe(map((res: any) => ({ ...res, data: (res?.data ?? []).map((b: EInvoiceBillDTO) => ({ ...b, id: billKey(b) })) })));
  }

  /** Bill đủ điều kiện trong các dòng đang chọn (bill không đủ điều kiện không bao giờ được chọn — R-09-01-8). */
  protected selectedEligible(): EInvoiceBillRow[] {
    return this.selection.selected.filter((b) => b.isEligible);
  }
}
