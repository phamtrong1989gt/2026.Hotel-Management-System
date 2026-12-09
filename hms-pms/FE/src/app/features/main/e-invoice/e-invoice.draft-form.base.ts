// e-invoice.draft-form.base.ts — LỚP NỀN chung của hộp lập nháp (M4) và hộp sửa nháp (M5): form người mua + thiết lập (R-09-01-19…30), tìm người mua (VW-09 — cột cố định R-09-01-37),
// Lấy số giấy tờ của khách (VW-18 — chỉ khi bấm, R-09-01-23), dựng thử dòng / tổng / tổng hợp thuế (PrepareDraft — chỉ đọc), gửi lệnh theo ý định (lessons #22), dừng sau await (lessons #25).
// Đổi nguồn người mua ⇒ xoá toàn bộ cột người mua cũ (R-09-01-28). Gửi ĐỦ trường (lessons #13). UI/UX HOÃN (DEV CHỐT 9): control có sẵn, KHÔNG CSS riêng.

import { DestroyRef, Directive, Injector } from '@angular/core';
import { Validators } from '@angular/forms';
import { MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { SimpleTableColumn } from '@ui/simple-table';
import { cellMoney, cellNumber } from '@ui/base/base-main-module.component';
import { RequestIntent } from '../../shared/request-intent.util';
import {
  BUYER_SOURCE, EInvoiceBillInput, EInvoiceBuyer, EInvoiceBuyerOptionDTO, EInvoiceDraftPreviewDTO, EInvoiceIssueDTO, EInvoiceLineDTO, EInvoiceTaxSummaryDTO,
} from './e-invoice.model';
import { EInvoiceService } from './e-invoice.service';
import { blocking, mustStop, normalizeBuyer, taxCodeFormatOk, warnings } from './e-invoice.util';
import { newEInvoiceIntent } from './e-invoice.command';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';

/** Cột bảng dòng (chỉ xem — readonly-table, screens.yaml). Số lượng là số thập phân không phải tiền ⇒ cellNumber; tiền ⇒ cellMoney. */
export const LINE_COLUMNS: readonly SimpleTableColumn<EInvoiceLineDTO>[] = [
  { key: 'lineNo', label: 'e-invoice.lineNo', width: '4rem' },
  { key: 'description', label: 'e-invoice.description' },
  { key: 'itemCode', label: 'e-invoice.itemCode', width: '8rem' },
  { key: 'unit', label: 'e-invoice.unit', width: '6rem' },
  { key: 'quantity', label: 'e-invoice.quantity', width: '6rem', cell: cellNumber({ decimals: 3 }) },
  { key: 'unitPrice', label: 'e-invoice.unitPrice', width: '8rem', cell: cellMoney() },
  { key: 'amountBeforeTax', label: 'e-invoice.amountBeforeTax', width: '9rem', cell: cellMoney() },
  { key: 'taxRateType', label: 'e-invoice.taxRateType', width: '9rem' },
  { key: 'taxAmount', label: 'e-invoice.taxAmount', width: '8rem', cell: cellMoney() },
];

/** Cột bảng tổng hợp thuế. */
export const TAX_COLUMNS: readonly SimpleTableColumn<EInvoiceTaxSummaryDTO>[] = [
  { key: 'taxRateType', label: 'e-invoice.taxRateType' },
  { key: 'totalAmountBeforeTax', label: 'e-invoice.amountBeforeTax', width: '10rem', cell: cellMoney() },
  { key: 'totalTaxAmount', label: 'e-invoice.taxAmount', width: '10rem', cell: cellMoney() },
];

@Directive()
export abstract class EInvoiceDraftFormBase<TData> extends BaseDialogModuleComponent<TData, never, EInvoiceService> {
  override moduleName = 'EInvoice';
  override modulePrefix = 'e-invoice';

  readonly lineColumns = LINE_COLUMNS;
  readonly taxColumns = TAX_COLUMNS;

  /** Danh mục ô chọn (đã dịch). */
  buyerSources: { id: number; name: string }[] = [];
  idTypes: { id: number; name: string }[] = [];
  invoiceTypes: { id: number; name: string }[] = [];
  paymentMethods: { id: number; name: string }[] = [];
  /** Kết quả tìm người mua (đối tác / khách). */
  buyerOptions: EInvoiceBuyerOptionDTO[] = [];
  /** Dựng thử gần nhất. */
  preview: EInvoiceDraftPreviewDTO | null = null;
  /** Thông báo của Lấy số giấy tờ. */
  idCardNote = '';
  busy = false;
  errorText = '';
  serverIssues: EInvoiceIssueDTO[] = [];

  protected destroyed = false;
  protected readonly intent: RequestIntent;
  private applyingSource = false;

  /** Gắn dịch vụ hoá đơn (và hộp) vào lớp nền; dựng form / ý định gửi của nơi này. */
  protected constructor(injector: Injector, dialogRef: MatDialogRef<any>, scope: string) {
    super(injector, EInvoiceService, dialogRef);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; });
    this.intent = newEInvoiceIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, scope);
    this.form = this.fb.group({
      buyerSourceType: [BUYER_SOURCE.Manual, [Validators.required]],
      buyerKeyword: [''],
      buyerSourceId: [null],
      buyerName: ['', [Validators.required, Validators.maxLength(200)]],
      buyerTaxCode: ['', [Validators.maxLength(20)]],
      buyerAddress: ['', [Validators.maxLength(500)]],
      buyerIdCard: ['', [Validators.maxLength(20)]],
      buyerIdType: [null],
      buyerBudgetUnitCode: ['', [Validators.maxLength(7), Validators.pattern(/^[A-Za-z0-9]*$/)]],
      buyerEmail: ['', [Validators.maxLength(100), Validators.email]],
      invoiceType: [0, [Validators.required]],
      hasTaxAuthorityCode: [true],
      paymentMethod: [null, [Validators.required]],
      linesMerged: [false],
    });
    this.form.get('buyerSourceType')!.valueChanges.subscribe(() => this.onSourceChanged());
    this.form.get('buyerSourceId')!.valueChanges.subscribe((id) => this.onBuyerPicked(id));
  }

  /** Danh mục đã dịch + controlOptions. */
  protected initOptions(): void {
    const t = (k: string) => this.translate.instant(k);
    this.buyerSources = [0, 1, 2].map((id) => ({ id, name: t(`e-invoice.buyerSources.${id}`) }));
    this.idTypes = [1, 2].map((id) => ({ id, name: t(`e-invoice.idTypes.${id}`) }));
    this.invoiceTypes = [0, 1].map((id) => ({ id, name: t(`e-invoice.invoiceTypes.${id}`) }));
    this.paymentMethods = [0, 1].map((id) => ({ id, name: t(`e-invoice.paymentMethods.${id}`) }));
    this.initFormWithDto();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind === 'account' && !this.destroyed && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close(null);
  }

  /** Nguồn người mua đang chọn. */
  get sourceType(): number { return Number(this.form.get('buyerSourceType')?.value ?? 0); }

  /** Có MST mà sai định dạng (chỉ cảnh báo — R-09-01-25). */
  get taxCodeWarn(): boolean { return !taxCodeFormatOk(this.form.get('buyerTaxCode')?.value); }

  /** Vướng Chặn / Cảnh báo của dựng thử + máy chủ. */
  get blockIssues(): EInvoiceIssueDTO[] { return [...blocking(this.preview?.issues), ...blocking(this.serverIssues)]; }
  /** Vướng mức Cảnh báo (dựng thử + máy chủ). */
  get warnIssues(): EInvoiceIssueDTO[] { return [...warnings(this.preview?.issues), ...warnings(this.serverIssues)]; }

  /** Nhãn loại thuế suất. */
  taxTypeText(value: number): string { return this.translate.instant(`e-invoice.taxRateTypes.${value}`); }

  /** Dòng bảng (đổi loại thuế suất sang chữ). */
  get lineRows(): any[] {
    return (this.preview?.lines ?? []).map((l) => ({ ...l, taxRateType: this.taxTypeText(l.taxRateType) }));
  }
  /** Dòng tổng hợp thuế để vẽ (loại thuế suất đổi sang chữ). */
  get taxRows(): any[] { return (this.preview?.taxSummaries ?? []).map((x) => ({ ...x, taxRateType: this.taxTypeText(x.taxRateType) })); }

  /** Đổi nguồn ⇒ xoá toàn bộ cột người mua (R-09-01-28). */
  private onSourceChanged(): void {
    if (this.applyingSource) return;
    this.buyerOptions = [];
    this.idCardNote = '';
    this.form.patchValue({ buyerSourceId: null, buyerKeyword: '', buyerName: '', buyerTaxCode: '', buyerAddress: '', buyerIdCard: '', buyerIdType: null, buyerBudgetUnitCode: '', buyerEmail: '' }, { emitEvent: false });
  }

  /** Chọn một đối tác / khách ⇒ chép giá trị điền sẵn (sửa được — R-09-01-19, 22). */
  private onBuyerPicked(id: unknown): void {
    const picked = this.buyerOptions.find((o) => o.id === Number(id));
    if (!picked) return;
    this.form.patchValue({ buyerName: picked.name, buyerTaxCode: picked.taxCode ?? '', buyerAddress: picked.address ?? '', buyerEmail: picked.email ?? '', buyerIdCard: '', buyerIdType: null }, { emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Tìm người mua theo nguồn (VW-09). */
  async searchBuyers(reservationIds: number[]): Promise<void> {
    if (this.sourceType === BUYER_SOURCE.Manual) return;
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.searchBuyers({ kind: this.sourceType, keyword: String(this.form.get('buyerKeyword')?.value ?? ''), reservationIds: reservationIds.join(',') }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      this.buyerOptions = res?.status ? (res.data ?? []) : [];
      if (!this.buyerOptions.length) this.gSnack.warn({ title: this.translate.instant('e-invoice.buyerNotFound') });
    } catch {
      this.gSnack.error({ title: this.translate.instant('e-invoice.failed') });
    }
    this.cdr.markForCheck();
  }

  /** «Lấy số giấy tờ của khách» (R-09-01-23): chỉ khi người dùng bấm; không lưu đâu khác ngoài ô. */
  async loadIdCard(): Promise<void> {
    const customerId = Number(this.form.get('buyerSourceId')?.value);
    if (this.sourceType !== BUYER_SOURCE.Customer || !customerId) return;
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.loadIdCard(customerId));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status || !res.data) { this.idCardNote = res?.message ?? this.translate.instant('e-invoice.failed'); return; }
      this.form.patchValue({ buyerIdCard: res.data.idCard ?? '', buyerIdType: res.data.idType ?? null });
      this.idCardNote = res.data.message ?? '';
    } catch {
      this.idCardNote = this.translate.instant('e-invoice.failed');
    }
    this.cdr.markForCheck();
  }

  /** Điền form từ người mua có sẵn (dựng thử điền sẵn / chi tiết nháp) — không xoá theo đổi nguồn. */
  protected applyBuyer(buyer: EInvoiceBuyer | null | undefined): void {
    if (!buyer) return;
    this.applyingSource = true;
    if (buyer.sourceId != null) this.buyerOptions = [{ id: buyer.sourceId, name: buyer.name, taxCode: buyer.taxCode, address: buyer.address, email: buyer.email, isDefault: false, isAssigned: false }];
    this.form.patchValue({
      buyerSourceType: buyer.sourceType, buyerSourceId: buyer.sourceId ?? null, buyerName: buyer.name ?? '', buyerTaxCode: buyer.taxCode ?? '', buyerAddress: buyer.address ?? '',
      buyerIdCard: buyer.idCard ?? '', buyerIdType: buyer.idType ?? null, buyerBudgetUnitCode: buyer.budgetUnitCode ?? '', buyerEmail: buyer.email ?? '',
    }, { emitEvent: false });
    this.applyingSource = false;
  }

  /** Khối người mua gửi đi (đã cắt, đủ trường). */
  protected buyerValue(): EInvoiceBuyer {
    const v = this.form.getRawValue();
    return normalizeBuyer({
      sourceType: v.buyerSourceType, sourceId: v.buyerSourceId, name: v.buyerName, taxCode: v.buyerTaxCode, address: v.buyerAddress,
      idCard: v.buyerIdCard, idType: v.buyerIdType, budgetUnitCode: v.buyerBudgetUnitCode, email: v.buyerEmail,
    });
  }

  /** Dựng thử nháp (PrepareDraft) với bill + gộp dòng hiện tại. */
  protected async refreshPreview(bills: EInvoiceBillInput[], editingInvoiceId: number | null): Promise<EInvoiceDraftPreviewDTO | null> {
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.prepareDraft(bills, !!this.form.get('linesMerged')?.value, editingInvoiceId));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return null;
      if (!res?.status) { this.errorText = res?.message ?? this.translate.instant('e-invoice.failed'); return null; }
      this.preview = res.data ?? null;
      return this.preview;
    } catch {
      this.errorText = this.translate.instant('e-invoice.failed');
      return null;
    } finally {
      this.cdr.markForCheck();
    }
  }
}
