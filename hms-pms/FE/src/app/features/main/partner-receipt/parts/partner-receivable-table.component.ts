// parts/partner-receivable-table.component.ts — nhóm «Giao dịch công nợ» của hộp M2: tiêu đề, công tắc «Cả khoản đã trả» + bảng gọn 5 cột (đã thu / đã đảo dấu nằm ở chú thích cạnh «Còn nợ»).
// Thuần hiển thị (Input / Output): nạp dữ liệu và phân trang máy chủ nằm ở hộp chứa (debt/).
import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { PageEvent } from '@angular/material/paginator';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableColumn } from '@ui/simple-table/simple-table.state';
import { formatMoneyVi } from '@core/utils/money.util';
import type { PartnerReceivableLineDTO } from '../partner-receipt.model';
import { formatDate } from '../partner-receipt.util';
import { ReservationCodeComponent } from '../../../shared/reservation-code.component';

@Component({
  selector: 'app-partner-receivable-table',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ReservationCodeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './partner-receivable-table.component.html',
})
export class PartnerReceivableTableComponent {
  private readonly translate = inject(TranslateService);

  readonly rows = input.required<PartnerReceivableLineDTO[]>();
  /** Khoá theo dõi dòng: giao dịch công nợ (ổn định khi đổi trang / nạp lại; dev 2026-12-24, S4). */
  readonly trackRow = (_index: number, row: PartnerReceivableLineDTO): number => row.transactionId;
  readonly total = input(0);
  readonly pageIndex = input(1);
  readonly pageSize = input(10);
  readonly onlyOutstanding = input(true);
  /** Lượt nạp ĐẦU chưa xong (nạp lại thì giữ dòng cũ, không bật). */
  readonly loading = input(false);
  /** Khung xương đã tới lúc hiện (LoadGate) — chưa tới thì giữ chỗ vô hình. */
  readonly skeletonShown = input(false);
  readonly error = input(false);
  /** Có quyền xuất Excel khoản công nợ (nút ẩn khi không). */
  readonly allowExport = input(false);
  readonly exportLines = output<void>();
  readonly onlyOutstandingChange = output<boolean>();
  readonly page = output<PageEvent>();
  readonly retry = output<void>();
  /** Hộp đơn mở từ cột mã vừa đóng ⇒ hộp công nợ nạp lại. */
  readonly orderChanged = output<void>();

  readonly columns: SimpleTableColumn<PartnerReceivableLineDTO>[] = [
    { key: 'stt', type: 'stt' },
    { key: 'dateSystem', label: 'partner-receipt.columns.dateSystem', width: '8rem', format: (v) => formatDate(v as string) },
    { key: 'bookingReference', label: 'partner-receipt.columns.bookingReference' },
    { key: 'ageDays', label: 'partner-receipt.columns.ageDays', width: '7rem' },
    { key: 'amount', label: 'partner-receipt.columns.amount', type: 'number', width: '10rem', format: (v) => this.money(v as number) },
    { key: 'outstanding', label: 'partner-receipt.columns.outstanding', type: 'number', width: '11rem' },
  ];

  /** Số tiền VND nguyên. */
  money(value: number | null | undefined): string { return formatMoneyVi(value ?? 0, { maxDecimals: 0 }); }

  /** Vì sao còn nợ ít hơn số tiền gốc. */
  settledTip(row: PartnerReceivableLineDTO): string {
    return this.translate.instant('partner-receipt.debtView.settledTip', { allocated: this.money(row.allocatedAmount), reversed: this.money(row.reversedAmount) });
  }

  /** Tuổi nợ quá 60 / 90 ngày tô chữ để thấy khoản cần đòi trước (khoản đã hết nợ không tô). */
  ageTone(row: PartnerReceivableLineDTO): string {
    if (row.outstanding <= 0) return 'g-text--muted';
    if (row.ageDays > 90) return 'g-text--error';
    return row.ageDays > 60 ? 'g-text--warn' : '';
  }
}
