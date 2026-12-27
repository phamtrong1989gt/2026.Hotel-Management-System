// locks/e-invoice-log-locks.component.ts — M5 «Tab Bill đã lập hoá đơn» (screens.yaml EInvoiceLogLockList; F-09-06 R-09-06-28, 29; UI-09-06-11). Route `e-invoice-log/locks`.
// Hàng tra cứu phía trên lưới: ô Mã đặt phòng + ô Mã giao dịch (nhập một trong hai) + «Tra cứu» (Enter cũng chạy). Lưới TRỐNG tới khi tra (không gọi máy chủ khi chưa có mã);
// GET SearchLocks (một đơn — không phân trang). Từ chối của máy chủ («Không tìm thấy bill nào» / «Giao dịch đã huỷ…») hiện ở dải thông báo. Bấm số hoá đơn giữ khoá ⇒ M2.

import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { Observable, map, of } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { TableColumnConfig, col, colStt, colAction, rowBtn, cellText, cellDateTime, cellPill } from '@ui/base/base-main-module.component';
import { EINVOICE_STATUS_PILL } from '../../e-invoice/parts/e-invoice-pills';
import { EInvoiceLogService } from '../e-invoice-log.service';
import { EInvoiceLockBillDTO } from '../e-invoice-log.model';
import { EInvoiceLogListBase } from '../e-invoice-log.list-base';
import { lockLookup } from '../e-invoice-log.util';
import { EInvoiceLogTabsComponent } from '../parts/e-invoice-log-tabs.component';

/** Dòng bill kèm khoá dòng ổn định (đơn:Folio:trang). */
export type EInvoiceLockRow = EInvoiceLockBillDTO & { id: string };

@Component({
  selector: 'app-e-invoice-log-locks',
  templateUrl: './e-invoice-log-locks.component.html',
  imports: [SharedModule, GEmptyStateComponent, EInvoiceLogTabsComponent],
  providers: [EInvoiceLogService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceLogLocksComponent extends EInvoiceLogListBase<EInvoiceLockRow> {
  override tableColumnSettingKey = 'EInvoiceLogLocks';

  /** Ô tra cứu (chưa áp). */
  bookingReference = '';
  transactionId = '';
  /** Câu từ chối của lần tra gần nhất (trống = không có). */
  lookupMessage = '';
  /** Đã tra ít nhất một lần (phân biệt «chưa tra» với «không thấy»). */
  searched = false;

  // Cột theo screens.yaml EInvoiceLogLockList.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('bookingReference', { width: '140px', sortable: false, codeLength: 12, cell: cellText() }),
    col('folioName', { width: '130px', sortable: false, cell: cellText() }),
    col('page', { hidden: true, width: '70px', sortable: false, cell: cellText() }),
    col('invoiceDisplayNumber', { width: '150px', sortable: false, codeLength: 12, cell: cellText() }),
    col('invoiceStatus', { sortable: false, cell: cellPill(EINVOICE_STATUS_PILL) }),
    col('lockedAt', { width: '140px', sortable: false, cell: cellDateTime() }),
    col('lockText', { width: '220px', sortable: false, cell: cellText() }),
    colAction(),
  ];

  /** Gắn dịch vụ tra cứu. */
  constructor(injector: Injector) {
    super(injector);
  }

  /** Mã tra cứu trong URL (tải lại trang) ⇒ điền lại ô. */
  override initParams(): void {
    super.initParams();
    const p = this.params as Record<string, unknown>;
    this.bookingReference = String(p['bookingReference'] ?? '');
    this.transactionId = String(p['transactionId'] ?? '');
  }

  /** Nhập được để tra (ít nhất một mã hợp lệ). */
  get canLookup(): boolean { return lockLookup(this.bookingReference, this.transactionId) != null; }

  /** «Tra cứu» / Enter: ghi mã vào bộ lọc rồi tải lại lưới. */
  lookup(): void {
    const q = lockLookup(this.bookingReference, this.transactionId);
    if (!q) return;
    const p = this.params as Record<string, unknown>;
    delete p['bookingReference'];
    delete p['transactionId'];
    if (q.bookingReference) p['bookingReference'] = q.bookingReference;
    if (q.transactionId != null) p['transactionId'] = q.transactionId;
    this.search();
  }

  /** GET SearchLocks khi có mã; chưa có ⇒ lưới trống, không gọi máy chủ. Từ chối ⇒ lưới trống + câu máy chủ. */
  override searchPageApi(): Observable<any> {
    const p = this.params as Record<string, unknown>;
    const q = lockLookup(p['bookingReference'] as string, p['transactionId'] as string);
    this.lookupMessage = '';
    if (!q) {
      this.searched = false;
      return of({ status: true, data: [], total: 0 });
    }
    this.searched = true;
    return this.service.searchLocks(q).pipe(map((res: any) => {
      if (!res?.status) {
        this.lookupMessage = res?.message ?? '';
        return { status: true, data: [], total: 0 };
      }
      const rows = (res.data ?? []).map((b: EInvoiceLockBillDTO) => ({ ...b, id: `${b.reservationId}:${b.folioReservationRoomId ?? 0}:${b.page}` }));
      return { ...res, data: rows, total: rows.length };
    }));
  }

  /** Nút trên thanh đầu trang: nút chung + trợ giúp. */
  get pageActions() {
    return [...this.basePageActions, this.baseHelpAction];
  }

  /** Cột tác vụ: xem hoá đơn đang giữ khoá (M2, quyền Detail). */
  get rowActions() {
    const label = this.translate.instant('e-invoice-log.viewInvoice');
    return [rowBtn('visibility', (el: EInvoiceLockRow) => this.openDetail(el.invoiceId ? { id: el.invoiceId } : null), {
      label, tooltip: label, role: this.roleKey['Detail'], readSafe: true, show: (el: EInvoiceLockRow) => !!el.invoiceId,
    })];
  }
}
