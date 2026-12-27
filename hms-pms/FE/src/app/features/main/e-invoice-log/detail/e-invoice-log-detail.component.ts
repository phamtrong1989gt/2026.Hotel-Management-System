// detail/e-invoice-log-detail.component.ts — M2 «Hộp chi tiết hoá đơn» (screens.yaml EInvoiceLogInvoiceDetail; detail-dialog dialog-fullscreen, CHỈ ĐỌC, KHÔNG footer — R-09-06-13…20, 43). Quyền Detail.
// HOÃN UI/UX (DEV CHỐT 6): khung lõi có sẵn (g-dialog-header + ct-info + g-simple-table), KHÔNG CSS riêng; nợ ở ui-debt.md. Bốn NHÓM xếp dọc (dev 2026-12-24 bỏ tab như chi tiết ở e-invoice): Thông tin chung · Dòng hàng và thuế · Bill và đơn ·
// Lịch sử và quan hệ — mỗi nhóm một tiêu đề + bảng. Ngày ⇒ `type: 'date'`, tiền ⇒ ô `price` của lõi (không tô đỏ — A-237). Tiêu đề hộp KHÔNG hiện Id: lúc nạp «Hoá đơn …». Menu ⋮ «Nhật ký nhà cung cấp của hoá đơn này» ⇒ đóng hộp, trả `{ logsOf: id }` để tab M3 mở đã lọc. Số giấy tờ người mua hiện NGUYÊN văn (D90). KHÔNG nút Xem hoá đơn (M6 hoãn).
// Đổi khách sạn THẬT SỰ khi hộp mở ⇒ đóng (A-145 / A-146).

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { cellDateTime, cellNumber } from '@ui/base/base-main-module.component';
import { LINE_COLUMNS, TAX_COLUMNS } from '../../e-invoice/e-invoice.draft-form.base';
import { trackByBill, trackById, trackByKey, trackByLineNo, trackByTax } from '../../e-invoice/e-invoice.util';
import { EInvoiceBillDTO, EInvoiceRelationDTO } from '../../e-invoice/e-invoice.model';
import { EInvoiceLineSourceDTO, EInvoiceLogDetailDTO, EInvoiceProviderRefDTO, EInvoiceStatusHistoryDTO } from '../e-invoice-log.model';
import { EInvoiceLogService } from '../e-invoice-log.service';
import { hotelReallyChanged, mustStop } from '../e-invoice-log.util';
import { formatDateTime } from '@core/utils/date.util';

const SOURCE_COLUMNS: readonly SimpleTableColumn<EInvoiceLineSourceDTO>[] = [
  { key: 'lineNo', label: 'e-invoice.lineNo', width: '5rem' },
  { key: 'transactionId', label: 'e-invoice-log.transactionId', width: '9rem' },
  { key: 'quantity', label: 'e-invoice.quantity', width: '7rem', cell: cellNumber({ decimals: 3 }) },
  { key: 'amountBeforeTax', label: 'e-invoice.amountBeforeTax', width: '10rem', cell: { type: 'price' } },
  { key: 'taxAmount', label: 'e-invoice.taxAmount', width: '9rem', cell: { type: 'price' } },
];

const BILL_COLUMNS: readonly SimpleTableColumn<EInvoiceBillDTO>[] = [
  { key: 'bookingReference', label: 'e-invoice.bookingReference', width: '10rem' },
  { key: 'folioName', label: 'e-invoice.folioName' },
  { key: 'page', label: 'e-invoice.page', width: '5rem' },
  { key: 'locked', label: 'e-invoice.isLocked', width: '8rem' },
];

const HISTORY_COLUMNS: readonly SimpleTableColumn<EInvoiceStatusHistoryDTO>[] = [
  { key: 'step', label: 'e-invoice-log.historyStep', width: '9rem' },
  { key: 'at', label: 'e-invoice-log.historyAt', width: '11rem', cell: cellDateTime() },
  { key: 'userName', label: 'e-invoice-log.historyUser', width: '12rem' },
  { key: 'note', label: 'e-invoice-log.historyNote' },
];

const RELATION_COLUMNS: readonly SimpleTableColumn<EInvoiceRelationDTO>[] = [
  { key: 'displayNumber', label: 'e-invoice.displayNumber', width: '9rem' },
  { key: 'relationTypeName', label: 'e-invoice.relationType', width: '9rem' },
  { key: 'status', label: 'e-invoice.status', width: '9rem' },
  { key: 'signedAt', label: 'e-invoice.signedAt', width: '10rem', cell: cellDateTime() },
  { key: 'relationReason', label: 'e-invoice.relationReason' },
];

const REF_COLUMNS: readonly SimpleTableColumn<EInvoiceProviderRefDTO>[] = [
  { key: 'refKey', label: 'e-invoice-log.refKey', width: '12rem' },
  { key: 'refValue', label: 'e-invoice-log.refValue' },
  { key: 'createdDate', label: 'e-invoice-log.refCreatedDate', width: '11rem', cell: cellDateTime() },
];

/** Dữ liệu mở hộp: mã hoá đơn + nhãn «Cần hỗ trợ kỹ thuật» khi mở bằng đường dẫn `support=1` (R-09-06-20). */
export interface EInvoiceLogDetailData { id: number; support?: boolean; }

/** Khoá dòng lịch sử (bước + thời điểm). */
const trackHistory = (_index: number, r: { step: string; at?: string | null }): string => `${r.step}|${r.at ?? ''}`;
/** Khoá dòng nguồn của dòng gộp. */
const trackSource = (_index: number, r: { lineNo: number; transactionId: number }): string => `${r.lineNo}:${r.transactionId}`;

@Component({
  selector: 'app-e-invoice-log-detail',
  templateUrl: './e-invoice-log-detail.component.html',
  imports: [SharedModule, GSkeletonComponent, GErrorStateComponent, GEmptyStateComponent],
  providers: [EInvoiceLogService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceLogDetailComponent extends BaseDialogModuleComponent<EInvoiceLogDetailData, never, EInvoiceLogService> implements OnInit {
  override moduleName = 'EInvoiceLog';
  override modulePrefix = 'e-invoice-log';

  readonly lineColumns = LINE_COLUMNS;
  readonly taxColumns = TAX_COLUMNS;
  readonly sourceColumns = SOURCE_COLUMNS;
  readonly billColumns = BILL_COLUMNS;
  readonly historyColumns = HISTORY_COLUMNS;
  readonly relationColumns = RELATION_COLUMNS;
  readonly refColumns = REF_COLUMNS;
  // trackBy theo khoá dòng (UL: bảng trong hộp phải `dense` + `[trackBy]`).
  readonly trackLine = trackByLineNo;
  readonly trackTax = trackByTax;
  readonly trackBill = trackByBill;
  readonly trackSource = trackSource;
  readonly trackHistory = trackHistory;
  readonly trackRelation = trackById;
  readonly trackRef = trackByKey('refKey');

  loadState: 'loading' | 'ready' | 'failed' | 'missing' = 'loading';
  detail: EInvoiceLogDetailDTO | null = null;
  general: CtInfoOption[] = [];
  buyer: CtInfoOption[] = [];

  private closed = false;
  private readonly openedDepartment: number;

  /** Gắn dịch vụ tra cứu và hộp. */
  constructor(dialogRef: MatDialogRef<EInvoiceLogDetailComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: EInvoiceLogDetailData; roleKey: any }, injector: Injector) {
    super(injector, EInvoiceLogService, dialogRef);
    injector.get(DestroyRef).onDestroy(() => { this.closed = true; });
    this.openedDepartment = this.roleContext.currentDepartment;
  }

  /** Khởi tạo: nạp chi tiết. */
  ngOnInit(): void { void this.load(); }

  /** Nạp chi tiết (GetById — quyền Detail). «Dữ liệu không tồn tại» ⇒ trạng thái rỗng (R-09-06-1). */
  async load(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    this.loadState = 'loading';
    try {
      const res = await firstValueFrom(this.service.detail(this.data.dto.id));
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status || !res.data) { this.loadState = res && !res.status ? 'missing' : 'failed'; return; }
      this.detail = res.data;
      this.general = this.buildGeneral(res.data);
      this.buyer = this.buildBuyer(res.data);
      this.loadState = 'ready';
    } catch {
      this.loadState = 'failed';
    } finally {
      this.cdr.markForCheck();
    }
  }

  /** Tiêu đề «Hoá đơn [Số hoặc Nháp số N] · [Người mua]» — KHÔNG hiện Id nội bộ: lúc nạp «Hoá đơn …», nạp lỗi / không có «Hoá đơn». */
  get titleText(): string {
    const inv = this.detail?.invoice;
    if (!inv) return this.translate.instant(this.loadState === 'loading' ? 'e-invoice-log.detailDialog.loading' : 'e-invoice-log.detailDialog.untitled');
    const title = this.translate.instant('e-invoice-log.detailDialog.title', { no: inv.displayNumber, buyer: inv.buyer?.name ?? '' });
    return inv.buyer?.name ? title : title.replace(/\s*·\s*$/, '');
  }

  /** Menu ⋮: «Nhật ký nhà cung cấp của hoá đơn này» (quyền LogIndex). */
  get headerActions(): HeaderAction[] {
    if (this.loadState !== 'ready') return [];
    return [{ icon: 'history_edu', label: this.translate.instant('e-invoice-log.logsOfInvoice'), role: this.data.roleKey?.['LogIndex'], out: false, click: () => this.close({ logsOf: this.data.dto.id, invoiceNo: this.detail?.invoice?.displayNumber ?? null }) }];
  }

  /** Cảnh báo đầu hộp: «Cần hỗ trợ kỹ thuật» (Đã điều chỉnh mở bằng đường dẫn `support=1` — R-09-06-20) + cảnh báo của máy chủ (FAST thiếu mã tra cứu — R-09-06-18) + cảnh báo của #34. */
  get notices(): string[] {
    const d = this.detail;
    if (!d) return [];
    // Máy chủ đặt câu «Cần hỗ trợ kỹ thuật» ĐẦU danh sách khi hoá đơn Đã điều chỉnh; chỉ hiện khi mở bằng đường dẫn `support=1` (R-09-06-20).
    const list = d.needsTechnicalSupport && !this.data.dto.support ? d.notices.slice(1) : [...d.notices];
    return [...list, ...(d.invoice.warnings ?? []).map((w) => w.message)];
  }

  /** Hoá đơn mang cấu hình Thử (dải đỏ). */
  get isTest(): boolean { return this.detail?.invoice?.providerEnvironment === 0; }

  /** Dịch một khoá i18n. */
  private t(key: string): string { return this.translate.instant(key); }
  /** Dòng hoá đơn (loại thuế suất ⇒ chữ). */
  get lineRows(): any[] { return (this.detail?.invoice.items ?? []).map((l) => ({ ...l, taxRateType: this.t(`e-invoice.taxRateTypes.${l.taxRateType}`) })); }
  /** Tổng hợp thuế (loại thuế suất ⇒ chữ). */
  get taxRows(): any[] { return (this.detail?.invoice.taxSummaries ?? []).map((x) => ({ ...x, taxRateType: this.t(`e-invoice.taxRateTypes.${x.taxRateType}`) })); }
  /** Bill (cờ khoá ⇒ chữ). */
  get billRows(): any[] { return (this.detail?.invoice.bills ?? []).map((b) => ({ ...b, locked: this.t(b.isLocked ? 'e-invoice-log.locked' : 'e-invoice-log.notLocked') })); }
  /** Lịch sử (mã bước ⇒ chữ; lý do + văn bản thoả thuận ghép bằng i18n). */
  get historyRows(): any[] {
    return (this.detail?.history ?? []).map((h) => {
      const agreement = h.agreementRef ? this.translate.instant('e-invoice-log.agreement', { ref: h.agreementRef, date: formatDateTime(h.agreementDate, 'dd/MM/yyyy') || '—' }) : '';
      return { ...h, step: this.t(`e-invoice-log.historySteps.${h.step}`), note: [h.note, agreement].filter((x) => !!x).join(' · ') };
    });
  }

  /** Chuỗi quan hệ (trạng thái ⇒ chữ). */
  get relationRows(): any[] { return (this.detail?.invoice.relations ?? []).map((r) => ({ ...r, status: this.t(`e-invoice.statuses.${r.status}`) })); }

  /** Nhóm «Hoá đơn» + «Người bán» (ct-info bảng). */
  private buildGeneral(d: EInvoiceLogDetailDTO): CtInfoOption[] {
    const i = d.invoice;
    const row = (label: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption => ({ label, isTranslate: true, value: value == null || value === '' ? '—' : value, ...extra });
    // Ngày ⇒ kiểu `date` (dd/MM/yyyy), tiền ⇒ ô `price` của lõi (không tô đỏ — A-237); giá trị trống giữ «—» (không đi qua ô định dạng).
    const dated = (label: string, value: string | null | undefined): CtInfoOption => row(label, value, value ? { type: 'date' } : {});
    const money = (label: string, value: number | null | undefined): CtInfoOption => row(label, value, value == null ? {} : { cell: { type: 'price' } });
    return [
      row('e-invoice.status', this.t(`e-invoice.statuses.${i.status}`)),
      row('e-invoice.invoiceType', this.t(`e-invoice.invoiceTypes.${i.invoiceType}`)),
      row('e-invoice.invoiceNumber', i.invoiceNumber),
      row('e-invoice-log.templateNo', i.templateNo),
      row('e-invoice.seriesSymbol', i.seriesSymbol),
      dated('e-invoice.invoiceDate', i.invoiceDate),
      dated('e-invoice.legalInvoiceDate', i.legalInvoiceDate),
      row('e-invoice.providerCode', i.providerCode),
      row('e-invoice.providerEnvironment', i.providerEnvironment == null ? null : this.t(`e-invoice.environments.${i.providerEnvironment}`)),
      row('e-invoice.paymentMethod', this.t(`e-invoice.paymentMethods.${i.paymentMethod}`)),
      row('e-invoice.lookupCode', i.lookupCode),
      row('e-invoice.taxAuthorityCode', i.taxAuthorityCode),
      row('e-invoice-log.providerInvoiceId', i.providerInvoiceId),
      money('e-invoice.totalAmount', i.totalAmount),
      row('e-invoice.amountInWords', i.amountInWords),
      row('e-invoice.sellerName', i.sellerName),
      row('e-invoice-log.sellerTaxCode', i.sellerTaxCode),
      row('e-invoice-log.sellerAddress', i.sellerAddress),
    ];
  }

  /** Nhóm «Người mua» (số giấy tờ NGUYÊN văn — D90; bản chụp trên hoá đơn — R-09-06-14, 43). */
  private buildBuyer(d: EInvoiceLogDetailDTO): CtInfoOption[] {
    const b = d.invoice.buyer;
    const row = (label: string, value: unknown): CtInfoOption => ({ label, isTranslate: true, value: value == null || value === '' ? '—' : value });
    return [
      row('e-invoice.buyerName', b?.name),
      row('e-invoice.buyerTaxCode', b?.taxCode),
      row('e-invoice.buyerAddress', b?.address),
      row('e-invoice.buyerIdCard', b?.idCard),
      row('e-invoice.buyerIdType', b?.idType == null ? null : this.t(`e-invoice.idTypes.${b.idType}`)),
      row('e-invoice.buyerEmail', b?.email),
      row('e-invoice.buyerBudgetUnitCode', b?.budgetUnitCode),
      row('e-invoice.buyerSourceType', b?.sourceType == null ? null : this.t(`e-invoice.buyerSources.${b.sourceType}`)),
    ];
  }

  /** Khách sạn THẬT SỰ đổi khi hộp đang mở ⇒ đóng (A-145 / A-146). */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (!hotelReallyChanged(change.kind, this.closed, this.openedDepartment, this.roleContext.currentDepartment)) return;
    this.closed = true;
    this.close(null);
  }
}
