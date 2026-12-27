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
import { canReverse, formatDate, formatDateTime, originalOfReversal, receiptName, statusKey } from '../partner-receipt.util';
import { ReservationCodeComponent } from '../../../shared/reservation-code.component';

@Component({
  selector: 'app-partner-receipt-table',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ReservationCodeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './partner-receipt-table.component.html',
})
export class PartnerReceiptTableComponent {
  private readonly translate = inject(TranslateService);

  readonly rows = input.required<PartnerReceiptItemDTO[]>();
  /** Khoá theo dõi dòng: Id phiếu (dòng mở rộng đi theo phiếu, không theo chỉ số; dev 2026-12-24, S4). */
  readonly trackRow = (_index: number, row: PartnerReceiptItemDTO): number => row.id;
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
  /** Hộp đơn mở từ mã đặt phòng vừa đóng ⇒ hộp công nợ nạp lại. */
  readonly orderChanged = output<void>();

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

  /** Tên đọc được của một dòng (phiếu thu «Phiếu thu ngày …»; dòng đảo «Đảo phiếu thu ngày …» — không trùng tên phiếu gốc; không Id, dev 2026-12-24, S1f, review R12-C). */
  rowName(row: PartnerReceiptItemDTO): string {
    return receiptName(row, originalOfReversal(row, this.rows()), (key, params) => this.translate.instant(key, params), (v) => this.money(v));
  }

  /** Nhãn đọc màn hình của nút mở / thu gọn dòng: «Xem chi tiết: {tên dòng}». */
  toggleLabel(row: PartnerReceiptItemDTO, open: boolean): string {
    return this.translate.instant(open ? 'partner-receipt.debtView.collapse' : 'partner-receipt.debtView.expand', { name: this.rowName(row) });
  }

  /** Tên đọc được của dòng đang mở rộng (chân phần mở rộng) — cùng tên với nhãn nút và tiêu đề nhật ký. */
  titleText(d: PartnerReceiptDetailDTO): string {
    return this.rowName(d);
  }

  /** «Đã bị đảo ngày 20/12/2026 (500.000)» — phiếu đảo toàn phần nên số tiền bằng phiếu gốc. */
  reversedByText(d: PartnerReceiptDetailDTO): string {
    return this.translate.instant('partner-receipt.detail.reversedBy', { date: this.date(d.reversedByDate), amount: this.money(d.amount) });
  }

  /** «Đảo phiếu thu ngày 12/12/2026 (500.000)» — dòng đầu của phần mở rộng một phiếu ĐẢO (cùng chữ với tên dòng, `receiptName`). */
  reversalOfText(d: PartnerReceiptDetailDTO): string {
    return this.rowName(d);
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
