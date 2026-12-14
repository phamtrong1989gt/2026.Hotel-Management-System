// parts/partner-receive-body.component.ts — THÂN hộp «Thu công nợ» (M3): còn nợ + «Thu đủ» · lưới 4 phần (Số tiền, Dịch vụ / Mã tham chiếu, Ghi chú) · một dòng tóm tắt phân bổ,
// bảng phân bổ chỉ mở khi «Sửa phân bổ» (hoặc có ô sai). Luật tự phân bổ (tính lại khi đổi số tiền) nằm ở hộp chứa, không ở đây. Thuần hiển thị (Input / Output); phân trang dòng ở máy khách.
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type { FormGroup } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import type { ControlOptions } from '@core/models/app.model';
import type { SimpleTableColumn } from '@ui/simple-table/simple-table.state';
import { formatMoneyVi } from '@core/utils/money.util';
import { PR_PAGE_SIZE } from '../partner-receipt.model';
import type { PartnerReceiptServiceOptionDTO, PartnerReceivableLineDTO } from '../partner-receipt.model';
import { formatDate } from '../partner-receipt.util';
import type { AllocationSummary } from '../partner-receipt.util';

@Component({
  selector: 'app-partner-receive-body',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './partner-receive-body.component.html',
})
export class PartnerReceiveBodyComponent {
  readonly form = input.required<FormGroup>();
  readonly options = input.required<Record<string, ControlOptions>>();
  readonly allocOptions = input.required<Record<string, ControlOptions>>();
  readonly services = input<PartnerReceiptServiceOptionDTO[]>([]);
  /** Khoản còn nợ, cũ nhất trước. */
  readonly lines = input<PartnerReceivableLineDTO[]>([]);
  /** Tổng số khoản còn nợ trên máy chủ (lớn hơn `lines` khi máy chủ chỉ trả phần cũ nhất). */
  readonly lineTotal = input(0);
  readonly debt = input(0);
  readonly systemDate = input<string | null>(null);
  readonly amount = input<number | null>(null);
  readonly summary = input.required<AllocationSummary>();
  /** Người dùng đã tự sửa số phân bổ (hệ thống thôi tính lại). */
  readonly manual = input(false);
  /** Bảng phân bổ đang mở. */
  readonly editing = input(false);
  readonly payAll = output<void>();
  readonly editingChange = output<boolean>();
  readonly autoAgain = output<void>();

  readonly pageSize = PR_PAGE_SIZE;
  page = 1;

  readonly columns: SimpleTableColumn<PartnerReceivableLineDTO>[] = [
    { key: 'bookingReference', label: 'partner-receipt.columns.bookingReference' },
    { key: 'dateSystem', label: 'partner-receipt.columns.dateSystem', width: '7.5rem', format: (v) => formatDate(v as string) },
    { key: 'ageDays', label: 'partner-receipt.columns.ageDays', width: '6.5rem' },
    { key: 'outstanding', label: 'partner-receipt.columns.outstanding', type: 'number', width: '8.5rem', format: (v) => this.money(v as number) },
    { key: 'allocation', label: 'partner-receipt.columns.allocation', width: '11rem' },
  ];

  /** Khoá hàng của bảng ô nhập = mã giao dịch: theo số thứ tự (mặc định của lõi) thì sang trang ô cũ được dùng lại và vẫn ghi vào control của khoản trang trước. */
  readonly trackLine = (_: number, row: PartnerReceivableLineDTO): number => row.transactionId;

  /** Trang dòng đang hiện. Giữ CÙNG mảng khi không đổi trang / dữ liệu để bảng không dựng lại ô nhập. */
  private cache: { source: PartnerReceivableLineDTO[]; page: number; rows: PartnerReceivableLineDTO[] } = { source: [], page: 0, rows: [] };
  /** Cắt các khoản nợ của trang đang xem. */
  get pagedLines(): PartnerReceivableLineDTO[] {
    const source = this.lines();
    const page = this.currentPage;
    if (this.cache.source !== source || this.cache.page !== page) {
      this.cache = { source, page, rows: source.slice((page - 1) * this.pageSize, page * this.pageSize) };
    }
    return this.cache.rows;
  }

  /** Số trang bảng phân bổ. */
  get pages(): number { return Math.max(1, Math.ceil(this.lines().length / this.pageSize)); }

  /** Trang đang xem, không vượt số trang (danh sách ngắn lại sau khi nạp lại). */
  get currentPage(): number { return Math.min(this.page, this.pages); }

  /** Đổi trang bảng phân bổ. */
  setPage(page: number): void { this.page = page; }

  /** Số tiền VND nguyên. */
  money(value: number | null | undefined): string { return formatMoneyVi(value ?? 0, { maxDecimals: 0 }); }
}
