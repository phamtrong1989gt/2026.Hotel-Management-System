// parts/partner-receipt-table.component.ts — nhóm «Phiếu thu» của hộp M2: bảng gọn, bấm dòng mở rộng TẠI CHỖ (số phiếu · trừ vào đơn nào · người ghi · lý do đảo · lịch sử phiếu), thay cho hộp chi tiết thứ hai.
// Thuần hiển thị (Input / Output): hộp chứa (debt/) gọi GetById khi mở rộng một dòng. Không có quyền Detail ⇒ không có cột mở rộng.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { PageEvent } from '@angular/material/paginator';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableCellTone, SimpleTableColumn } from '@ui/simple-table/simple-table.state';
import { formatMoneyVi } from '@core/utils/money.util';
import { PR_KIND } from '../partner-receipt.model';
import type { PartnerReceiptDetailDTO, PartnerReceiptItemDTO } from '../partner-receipt.model';
import { canReverse, formatDate, formatDateTime, statusKey } from '../partner-receipt.util';

@Component({
  selector: 'app-partner-receipt-table',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './partner-receipt-table.component.html',
})
export class PartnerReceiptTableComponent {
  private readonly translate = inject(TranslateService);

  readonly rows = input.required<PartnerReceiptItemDTO[]>();
  /** Chi tiết đã nạp theo số phiếu (hộp chứa thay ĐỐI TƯỢNG mỗi lần đổi để dòng mở rộng vẽ lại). */
  readonly details = input<Record<number, PartnerReceiptDetailDTO>>({});
  /** Phiếu nạp chi tiết không được: `missing` = máy chủ không trả bản ghi, `error` = lỗi mạng / máy chủ. */
  readonly detailErrors = input<Record<number, 'missing' | 'error'>>({});
  /** Phiếu đang mở rộng (null = không). */
  readonly openedId = input<number | null>(null);
  readonly total = input(0);
  readonly pageIndex = input(1);
  readonly pageSize = input(10);
  readonly allowDetail = input(false);
  readonly allowReverse = input(false);
  /** Có quyền xem nhật ký hành động (ActivityLogs/Index) ⇒ nút «Lịch sử phiếu»; hộp chứa tính bằng `historyRoleKey`. */
  readonly allowHistory = input(false);
  /** Lượt nạp ĐẦU chưa xong (nạp lại thì giữ dòng cũ, không bật). */
  readonly loading = input(false);
  /** Khung xương đã tới lúc hiện (LoadGate) — chưa tới thì giữ chỗ vô hình. */
  readonly skeletonShown = input(false);
  readonly error = input(false);
  readonly toggled = output<PartnerReceiptItemDTO>();
  readonly reverse = output<PartnerReceiptItemDTO>();
  readonly history = output<PartnerReceiptItemDTO>();
  readonly page = output<PageEvent>();
  readonly retry = output<void>();
  readonly retryDetail = output<PartnerReceiptItemDTO>();

  private readonly allColumns: SimpleTableColumn<PartnerReceiptItemDTO>[] = [
    { key: 'toggle', label: 'partner-receipt.debtView.detailColumn', hideLabel: true, width: '3rem' },
    { key: 'dateSystem', label: 'partner-receipt.columns.dateSystem', width: '8rem', format: (v) => formatDate(v as string) },
    { key: 'serviceName', label: 'partner-receipt.columns.serviceName' },
    { key: 'paymentRef', label: 'partner-receipt.columns.paymentRef', format: (v) => (v as string) || null },
    { key: 'amount', label: 'partner-receipt.columns.amount', type: 'number', width: '10rem', format: (v) => this.money(v as number) },
    { key: 'status', label: 'partner-receipt.columns.receiptStatus', width: '8rem' },
    { key: 'action', label: 'partner-receipt.debtView.actionColumn', width: '7rem', align: 'center' },
  ];

  readonly columns = computed(() => (this.allowDetail() ? this.allColumns : this.allColumns.filter((c) => c.key !== 'toggle')));

  /** Đọc input trong hàm ⇒ bảng (OnPush) tự vẽ lại khi đổi dòng mở. */
  readonly isOpen = (row: PartnerReceiptItemDTO): boolean => this.openedId() === row.id;

  /** Phiếu đảo và phiếu đã bị đảo tô mờ: không còn tính vào công nợ. */
  readonly toneOf = (row: PartnerReceiptItemDTO): SimpleTableCellTone | null => (row.kind === PR_KIND.Reversal || row.isReversed ? 'muted' : null);

  /** Số tiền VND nguyên. */
  money(value: number | null | undefined): string { return formatMoneyVi(value ?? 0, { maxDecimals: 0 }); }

  /** Ngày dd/MM/yyyy. */
  date(value: string | null | undefined): string { return formatDate(value); }

  /** Ngày giờ dd/MM/yyyy HH:mm. */
  dateTime(value: string | null | undefined): string { return formatDateTime(value); }

  /** Trạng thái của phiếu thu (`recorded` / `reversed`); null = phiếu đảo (nhãn «Phiếu đảo»). */
  statusOf(row: PartnerReceiptItemDTO): string | null { return statusKey(row); }

  /** Phiếu thu chưa đảo và người dùng có quyền đảo. */
  reversible(row: PartnerReceiptItemDTO): boolean { return this.allowReverse() && canReverse(row); }

  /** Nhãn đọc màn hình của nút mở / thu gọn dòng. */
  toggleLabel(row: PartnerReceiptItemDTO, open: boolean): string {
    return this.translate.instant(open ? 'partner-receipt.debtView.collapse' : 'partner-receipt.debtView.expand', { id: row.id });
  }

  /** Bấm nút mũi tên: chặn nổi lên hàng để không đóng mở hai lần. */
  onToggle(row: PartnerReceiptItemDTO, event: Event): void {
    event.stopPropagation();
    this.toggled.emit(row);
  }

  /** Bấm «Đảo phiếu»: chặn nổi lên hàng (không mở rộng dòng). */
  onReverse(row: PartnerReceiptItemDTO, event: Event): void {
    event.stopPropagation();
    this.reverse.emit(row);
  }
}
