// parts/operations-report-print.component.ts — KHỐI IN của các báo cáo có In (F-15-05, 06, 07, 09 «Bản in»): đầu in (logo, CompanyReportTitle1 / 2, tên + địa chỉ khách sạn), tên báo cáo,
// bộ lọc (chữ máy chủ dựng), «Số liệu lúc», người thực hiện; bảng ĐỦ cột (trừ cột Tác vụ) với MỌI dòng của bộ lọc đã Xem + hàng Tổng + chú thích; Báo cáo nhanh = khối số (một trang dọc).
// Dashboard và Kiểm soát nội bộ KHÔNG có In (R-15-10-23, R-15-12-34). Dữ liệu = POST Print (máy chủ đã ghi nhật ký TRƯỚC). Màn gọi `window.print()` sau khi vẽ (bố cục A4 HOÃN, ui-debt.md).

import { ChangeDetectionStrategy, Component, EventEmitter, Input, Output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { OPERATIONS_REPORT_KIND, OperationsReportKind, OperationsReportPrintDTO } from '../operations-report.model';
import { userText } from '../operations-report.util';
import { arrivalColumns, arrivalGroupColumns, cityLedgerColumns, depositColumns, guestLedgerColumns, stockColumns, withoutActions } from './operations-report-columns';
import { OperationsReportFlashBlocksComponent } from './operations-report-flash-blocks.component';

@Component({
  selector: 'app-operations-report-print',
  standalone: true,
  imports: [SharedModule, OperationsReportFlashBlocksComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './operations-report-print.component.html',
})
export class OperationsReportPrintComponent {
  /** Bản in của máy chủ. */
  @Input({ required: true }) data!: OperationsReportPrintDTO;
  /** Báo cáo. */
  @Input({ required: true }) kind!: OperationsReportKind;
  /** Thẻ Khách đến (0) / Khách đi (1) của lần Xem. */
  @Input() tab = 0;
  /** Gom theo đơn của lần Xem. */
  @Input() groupByReservation = false;
  /** Ô Kho của lần Xem có chọn (thêm cột Kho). */
  @Input() byWarehouse = false;
  /** Bấm «Đóng bản in». */
  @Output() closed = new EventEmitter<void>();

  readonly K = OPERATIONS_REPORT_KIND;

  /** Dòng + hàng Tổng + chú thích của báo cáo dạng bảng đang in (null với Báo cáo nhanh). */
  get table(): { rows: unknown[]; total: object | null; notes: string[] } | null {
    const d = this.data;
    switch (this.kind) {
      case OPERATIONS_REPORT_KIND.GuestLedger: return d.guestLedger ? { rows: d.guestLedger.rows, total: d.guestLedger.total ?? null, notes: d.guestLedger.notes ?? [] } : null;
      case OPERATIONS_REPORT_KIND.Deposit: return d.deposits ? { rows: d.deposits.rows, total: d.deposits.total ?? null, notes: d.deposits.notes ?? [] } : null;
      case OPERATIONS_REPORT_KIND.CityLedger: return d.cityLedger ? { rows: d.cityLedger.rows, total: d.cityLedger.total ?? null, notes: d.cityLedger.notes ?? [] } : null;
      case OPERATIONS_REPORT_KIND.ArrivalDeparture: {
        const a = d.arrivalDeparture;
        return a ? { rows: this.groupByReservation ? a.groups : a.rows, total: null, notes: [] } : null;
      }
      case OPERATIONS_REPORT_KIND.Stock: return d.stock ? { rows: d.stock.rows, total: null, notes: d.stock.notes ?? [] } : null;
      default: return null;
    }
  }

  /** Cột ĐỦ của bản in (bỏ cột Tác vụ). */
  get columns(): SimpleTableColumn<any>[] {
    switch (this.kind) {
      case OPERATIONS_REPORT_KIND.GuestLedger: return withoutActions(guestLedgerColumns());
      case OPERATIONS_REPORT_KIND.Deposit: return withoutActions(depositColumns());
      case OPERATIONS_REPORT_KIND.CityLedger: return cityLedgerColumns();
      case OPERATIONS_REPORT_KIND.ArrivalDeparture:
        return this.groupByReservation ? withoutActions(arrivalGroupColumns(this.tab)) : arrivalColumns(this.tab, !!this.data.arrivalDeparture?.showHousekeeping, false);
      case OPERATIONS_REPORT_KIND.Stock: return stockColumns(this.byWarehouse);
      default: return [];
    }
  }

  /** Cột mang nhãn hàng Tổng (cột chữ đầu tiên sau STT). */
  get footerLabelColumn(): string | null { return this.columns.find((c) => c.type !== 'stt')?.key ?? null; }

  /** Tên người thực hiện. */
  get printedBy(): string { return userText(this.data.header.userObject, this.data.header.userId); }
}
