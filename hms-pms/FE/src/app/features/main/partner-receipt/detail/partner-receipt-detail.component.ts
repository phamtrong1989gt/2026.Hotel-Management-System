// detail/partner-receipt-detail.component.ts — M6 «Chi tiết phiếu» (detail-dialog, dialog-xl, CHỈ ĐỌC, footer chỉ «Đóng»; F-08-11 UI-08-11-11). Nút «Lịch sử» ở đầu hộp (dialogHeaderActions).
// ct-info nhiều cột + dòng liên kết đảo («Đã bị đảo bởi phiếu [số] ngày [ngày]» / «Đảo của phiếu [số]») + bảng «Phân bổ» (phân trang máy khách 50) + Tổng phân bổ, Dư chưa phân bổ của phiếu. KHÔNG nút ghi.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { formatMoneyVi } from '@core/utils/money.util';
import { PR_KIND, PR_PAGE_SIZE, PartnerReceiptAllocationLineDTO, PartnerReceiptDetailDTO, PartnerReceiptItemDTO } from '../partner-receipt.model';
import { PartnerReceiptService } from '../partner-receipt.service';
import { formatDate, formatDateTime, kindKey, sameHotelTurn, statusKey } from '../partner-receipt.util';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

@Component({
  selector: 'app-partner-receipt-detail',
  templateUrl: './partner-receipt-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [PartnerReceiptService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class PartnerReceiptDetailComponent extends BaseDialogModuleComponent<PartnerReceiptItemDTO, never, PartnerReceiptService> implements OnInit, OnDestroy {
  override moduleName = 'PartnerReceipt';
  override modulePrefix = 'partner-receipt';

  readonly pageSize = PR_PAGE_SIZE;
  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  receipt: PartnerReceiptDetailDTO | null = null;
  info: CtInfoOption[] = [];
  page = 1;

  private loadSubscription?: Subscription;

  /** Giữ dòng phiếu được chọn; hộp chỉ đọc (form rỗng). */
  constructor(
    dialogRef: MatDialogRef<PartnerReceiptDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: PartnerReceiptItemDTO; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, PartnerReceiptService, dialogRef);
    this.form = this.fb.group({});
  }

  /** Nạp phiếu khi hộp mở. */
  ngOnInit(): void {
    this.reload();
  }

  /** Huỷ lượt nạp đang chờ. */
  ngOnDestroy(): void {
    this.loadSubscription?.unsubscribe();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề «Phiếu [số]». */
  get titleText(): string { return this.translate.instant('partner-receipt.detail.title', { id: this.data.dto?.id ?? '' }); }

  /** Dòng liên kết đảo. */
  get linkText(): string {
    const r = this.receipt;
    if (!r) return '';
    if (r.kind === PR_KIND.Reversal && r.reversesReceiptId) return this.translate.instant('partner-receipt.detail.reversalOf', { id: r.reversesReceiptId });
    if (r.reversedById) return this.translate.instant('partner-receipt.detail.reversedBy', { id: r.reversedById, date: formatDate(r.reversedByDate) });
    return '';
  }

  /** Trang dòng phân bổ đang hiện. */
  get pagedAllocations(): PartnerReceiptAllocationLineDTO[] { return (this.receipt?.allocations ?? []).slice((this.page - 1) * this.pageSize, this.page * this.pageSize); }

  /** Số trang bảng phân bổ. */
  get pages(): number { return Math.max(1, Math.ceil((this.receipt?.allocations.length ?? 0) / this.pageSize)); }

  /** Số tiền VND nguyên. */
  money(value: number | null | undefined): string { return formatMoneyVi(value ?? 0, { maxDecimals: 0 }); }

  /** Ngày dd/MM/yyyy. */
  date(value: string | null | undefined): string { return formatDate(value); }

  /** Nạp lại phiếu; bản đọc về chỉ gộp khi còn cùng khách sạn (lessons #25). */
  reload(): void {
    this.loadSubscription?.unsubscribe();
    this.loadState = 'loading';
    const turn = this.roleContext.currentDepartment;
    this.loadSubscription = this.service.receipt(this.data.dto.id).subscribe({
      next: (res) => {
        if (!sameHotelTurn(turn, this.roleContext.currentDepartment)) return;
        const ok = this.responseAdapter.mutation(res).ok;
        this.receipt = ok ? this.responseAdapter.payload<PartnerReceiptDetailDTO>(res) : null;
        this.loadState = this.receipt ? 'ready' : 'missing';
        this.info = this.receipt ? this.buildInfo(this.receipt) : [];
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Dựng khung ct-info của phiếu (M6): số, loại, trạng thái, ngày, người ghi, đối tác, dịch vụ, mã tham chiếu, số tiền, ghi chú / lý do đảo. */
  private buildInfo(r: PartnerReceiptDetailDTO): CtInfoOption[] {
    const row = (label: string, value: string) => ({ label: this.translate.instant(label), value, isTranslate: false }) as CtInfoOption;
    const status = statusKey(r);
    return [
      row('partner-receipt.columns.id', String(r.id)),
      row('partner-receipt.columns.kind', this.translate.instant(`partner-receipt.kindValue.${kindKey(r.kind)}`)),
      row('partner-receipt.columns.receiptStatus', status ? this.translate.instant(`partner-receipt.receiptStatus.${status}`) : '—'),
      row('partner-receipt.columns.dateSystem', formatDate(r.dateSystem)),
      row('partner-receipt.columns.createdDate', formatDateTime(r.createdDate)),
      row('partner-receipt.columns.createdUser', r.createdUserObject?.displayName || String(r.createdUser)),
      row('partner-receipt.columns.partner', `${r.partnerCode} ${r.partnerName}`.trim()),
      row('partner-receipt.columns.serviceName', r.serviceName),
      row('partner-receipt.columns.paymentRef', r.paymentRef || '—'),
      row('partner-receipt.columns.amount', this.money(r.amount)),
      row(r.kind === PR_KIND.Reversal ? 'partner-receipt.columns.reason' : 'partner-receipt.columns.note', r.note || '—'),
    ];
  }
}
