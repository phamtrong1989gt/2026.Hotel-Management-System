// parts/guest-report-print.component.ts — KHUNG IN RIÊNG của sáu báo cáo khách (LF-M15-02): đầu in (logo, CompanyReportTitle1 / 2, tên + địa chỉ khách sạn), tên báo cáo, bộ lọc (chữ máy chủ dựng),
// «Số liệu lúc», người thực hiện; bảng ĐỦ cột (trừ Tác vụ và Ghi chú — OQ-M15-043) với MỌI dòng + hàng Tổng + chú thích; F-15-14 kèm khối tổng hợp; F-15-18 kèm hai bảng tổng.
// Dữ liệu = POST Print (máy chủ đã ghi nhật ký TRƯỚC). Màn gọi `window.print()` sau khi vẽ (bố cục A4 HOÃN — ui-debt.md).

import { ChangeDetectionStrategy, Component, EventEmitter, Input, Output, inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GUEST_REPORT_KIND, GuestReportKind, GuestReportPrintDTO } from '../guest-report.model';
import { userText } from '../guest-report.util';
import {
  GuestReportYesNo, cancelColumns, guestColumns, methodColumns, orderColumns, paymentColumns, shiftColumns, stayColumns, usageColumns, withoutScreenOnly,
} from './guest-report-columns';

@Component({
  selector: 'app-guest-report-print',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './guest-report-print.component.html',
})
export class GuestReportPrintComponent {
  /** Bản in của máy chủ. */
  @Input({ required: true }) data!: GuestReportPrintDTO;
  /** Báo cáo. */
  @Input({ required: true }) kind!: GuestReportKind;
  /** Xem theo của lần Xem (F-15-14, F-15-15). */
  @Input() viewMode = 0;
  /** Bấm «Đóng bản in». */
  @Output() closed = new EventEmitter<void>();

  readonly K = GUEST_REPORT_KIND;
  private readonly translate = inject(TranslateService);

  /** Chữ «Có / Không» của cột cờ. */
  private get yn(): GuestReportYesNo { return { yes: this.translate.instant('guest-report.yes'), no: this.translate.instant('guest-report.no') }; }

  /** Dòng + hàng Tổng + chú thích của báo cáo đang in. */
  get table(): { rows: unknown[]; total: object | null; notes: string[] } | null {
    const d = this.data;
    const page = d.guests ?? d.cancelNoShow ?? d.stayLength ?? d.serviceUsage ?? d.payments ?? d.orders ?? null;
    return page ? { rows: page.rows, total: (page.total as object | null | undefined) ?? null, notes: page.header?.notes ?? [] } : null;
  }

  /** Cột ĐỦ của khung in (bỏ Tác vụ, Ghi chú). */
  get columns(): SimpleTableColumn<any>[] {
    switch (this.kind) {
      case GUEST_REPORT_KIND.GuestsByNationality: return guestColumns(this.viewMode, this.yn);
      case GUEST_REPORT_KIND.CancelNoShow: return cancelColumns(this.viewMode);
      case GUEST_REPORT_KIND.StayLength: return stayColumns();
      case GUEST_REPORT_KIND.ServiceUsage: return withoutScreenOnly(usageColumns(this.yn));
      case GUEST_REPORT_KIND.GuestPayments: return paymentColumns();
      case GUEST_REPORT_KIND.Orders: return withoutScreenOnly(orderColumns());
      default: return [];
    }
  }

  /** Cột bảng theo hình thức (F-15-18). */
  get methodCols(): SimpleTableColumn<any>[] { return methodColumns(this.yn); }

  /** Cột bảng tiền mặt theo ca (F-15-18). */
  get shiftCols(): SimpleTableColumn<any>[] { return shiftColumns(); }

  /** Cột mang nhãn hàng Tổng (cột chữ đầu tiên sau STT). */
  get footerLabelColumn(): string | null { return this.columns.find((c) => c.type !== 'stt')?.key ?? null; }

  /** Tên người thực hiện. */
  get printedBy(): string { return userText(this.data.header.userObject, this.data.header.userId); }
}
