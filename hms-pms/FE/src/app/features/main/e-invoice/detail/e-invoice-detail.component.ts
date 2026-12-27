// detail/e-invoice-detail.component.ts — M11 «Hộp chuỗi quan hệ» + chi tiết hoá đơn (screens.yaml EInvoiceRelationChain; detail-dialog dialog-xl, chân «Đóng» — R-09-03-19). Quyền Detail.
// Chỉ đọc: thông tin hoá đơn / người bán / người mua (số giấy tờ hiện đầy đủ — D90), chuỗi quan hệ hai chiều, dòng, tổng hợp thuế, bill, cảnh báo (không trả mã CQT), lỗi gần nhất.

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { SimpleTableColumn } from '@ui/simple-table';
import { cellDateTime } from '@ui/base/base-main-module.component';
import { EInvoiceBillDTO, EInvoiceDetailDTO, EInvoiceRelationDTO } from '../e-invoice.model';
import { EInvoiceService } from '../e-invoice.service';
import { ReservationCodeComponent } from '../../../shared/reservation-code.component';
import { mustStop, trackByBill, trackById, trackByLineNo, trackByTax } from '../e-invoice.util';
import { LINE_COLUMNS, TAX_COLUMNS } from '../e-invoice.draft-form.base';

const RELATION_COLUMNS: readonly SimpleTableColumn<EInvoiceRelationDTO>[] = [
  { key: 'displayNumber', label: 'e-invoice.displayNumber', width: '9rem' },
  { key: 'relationTypeName', label: 'e-invoice.relationType', width: '9rem' },
  { key: 'status', label: 'e-invoice.status', width: '9rem' },
  { key: 'signedAt', label: 'e-invoice.signedAt', width: '10rem', cell: cellDateTime() },
  { key: 'relationReason', label: 'e-invoice.relationReason' },
];

const BILL_COLUMNS: readonly SimpleTableColumn<EInvoiceBillDTO>[] = [
  { key: 'bookingReference', label: 'e-invoice.bookingReference', width: '9rem' },
  { key: 'folioName', label: 'e-invoice.folioName' },
  { key: 'page', label: 'e-invoice.page', width: '5rem' },
  { key: 'locked', label: 'e-invoice.isLocked', width: '7rem' },
];

@Component({
  selector: 'app-e-invoice-detail',
  templateUrl: './e-invoice-detail.component.html',
  imports: [SharedModule, GSkeletonComponent, GErrorStateComponent, ReservationCodeComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceDetailComponent extends BaseDialogModuleComponent<{ id: number }, never, EInvoiceService> implements OnInit {
  override moduleName = 'EInvoice';
  override modulePrefix = 'e-invoice';

  readonly relationColumns = RELATION_COLUMNS;
  readonly lineColumns = LINE_COLUMNS;
  readonly taxColumns = TAX_COLUMNS;
  readonly billColumns = BILL_COLUMNS;
  // trackBy theo khoá dòng (bảng trong hộp: `dense` + `[trackBy]`).
  readonly trackRelation = trackById;
  readonly trackLine = trackByLineNo;
  readonly trackTax = trackByTax;
  readonly trackBill = trackByBill;
  loadState: 'loading' | 'ready' | 'failed' = 'loading';
  detail: EInvoiceDetailDTO | null = null;
  info: CtInfoOption[] = [];

  private closed = false;

  /** Gắn dịch vụ hoá đơn (và hộp) vào lớp nền; dựng form / ý định gửi của nơi này. */
  constructor(dialogRef: MatDialogRef<EInvoiceDetailComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: { id: number }; roleKey: any }, injector: Injector) {
    super(injector, EInvoiceService, dialogRef);
    injector.get(DestroyRef).onDestroy(() => { this.closed = true; });
  }

  /** Khởi tạo: dựng controlOptions rồi nạp dữ liệu của hộp. */
  ngOnInit(): void { void this.load(); }

  /** Nạp chi tiết hoá đơn (GetById — quyền Detail). */
  async load(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    this.loadState = 'loading';
    try {
      const res = await firstValueFrom(this.service.detail(this.data.dto.id));
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status || !res.data) { this.loadState = 'failed'; return; }
      this.detail = res.data;
      this.info = this.buildInfo(res.data);
      this.loadState = 'ready';
    } catch {
      this.loadState = 'failed';
    } finally {
      this.cdr.markForCheck();
    }
  }

  /** Tiêu đề hộp (kèm SỐ nháp / hoá đơn — không hiện Id nội bộ): lúc nạp «Hoá đơn …», nạp lỗi «Hoá đơn». */
  get titleText(): string {
    if (this.detail) return this.translate.instant('e-invoice.detailDialog.title', { no: this.detail.displayNumber });
    return this.translate.instant(this.loadState === 'loading' ? 'e-invoice.detailDialog.loading' : 'e-invoice.detailDialog.untitled');
  }
  /** Dịch một khoá i18n. */
  private t(key: string): string { return this.translate.instant(key); }
  /** Chuỗi quan hệ để vẽ (trạng thái đổi sang chữ). */
  get relationRows(): any[] { return (this.detail?.relations ?? []).map((r) => ({ ...r, status: this.t(`e-invoice.statuses.${r.status}`) })); }
  /** Dòng hoá đơn để vẽ (loại thuế suất đổi sang chữ). */
  get lineRows(): any[] { return (this.detail?.items ?? []).map((l) => ({ ...l, taxRateType: this.t(`e-invoice.taxRateTypes.${l.taxRateType}`) })); }
  /** Dòng tổng hợp thuế để vẽ (loại thuế suất đổi sang chữ). */
  get taxRows(): any[] { return (this.detail?.taxSummaries ?? []).map((x) => ({ ...x, taxRateType: this.t(`e-invoice.taxRateTypes.${x.taxRateType}`) })); }
  /** Dòng bill để vẽ (cờ đổi sang chữ). */
  get billRows(): any[] { return (this.detail?.bills ?? []).map((b) => ({ ...b, locked: this.t(b.isLocked ? 'e-invoice.yes' : 'e-invoice.no') })); }

  /** Khung thông tin (nhãn — giá trị). */
  private buildInfo(d: EInvoiceDetailDTO): CtInfoOption[] {
    const row = (label: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption => ({ label, isTranslate: true, value: value == null || value === '' ? '—' : value, ...extra });
    // Ngày ⇒ kiểu `date` (dd/MM/yyyy), tiền ⇒ ô `price` của lõi (không tô đỏ — A-237) (dev 2026-12-24, S2); giá trị trống giữ «—».
    const dated = (label: string, value: string | null | undefined): CtInfoOption => row(label, value, value ? { type: 'date' } : {});
    const money = (label: string, value: number | null | undefined): CtInfoOption => row(label, value, value == null ? {} : { cell: { type: 'price' } });
    return [
      row('e-invoice.status', this.t(`e-invoice.statuses.${d.status}`)),
      row('e-invoice.invoiceType', this.t(`e-invoice.invoiceTypes.${d.invoiceType}`)),
      row('e-invoice.invoiceNumber', d.invoiceNumber),
      row('e-invoice.seriesSymbol', d.templateNo ? `${d.templateNo} / ${d.seriesSymbol}` : null),
      dated('e-invoice.invoiceDate', d.invoiceDate),
      dated('e-invoice.legalInvoiceDate', d.legalInvoiceDate),
      row('e-invoice.lookupCode', d.lookupCode),
      row('e-invoice.taxAuthorityCode', d.taxAuthorityCode),
      row('e-invoice.providerCode', d.providerCode),
      row('e-invoice.sellerName', d.sellerName),
      row('e-invoice.buyerName', d.buyer?.name),
      row('e-invoice.buyerTaxCode', d.buyer?.taxCode),
      row('e-invoice.buyerAddress', d.buyer?.address),
      row('e-invoice.buyerIdCard', d.buyer?.idCard),
      row('e-invoice.buyerEmail', d.buyer?.email),
      row('e-invoice.paymentMethod', this.t(`e-invoice.paymentMethods.${d.paymentMethod}`)),
      money('e-invoice.totalAmount', d.totalAmount),
      row('e-invoice.amountInWords', d.amountInWords),
      row('e-invoice.issueAttemptCount', d.issueAttemptCount),
      row('e-invoice.lastError', d.lastError),
      row('e-invoice.cancelReason', d.cancelReason),
    ];
  }
}
