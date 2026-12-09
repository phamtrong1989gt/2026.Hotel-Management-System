// replace/folio-replace-form.component.ts — M14 «Hộp Huỷ và ghi lại» (form-dialog create-only, dialog-xl, tông warn; F-08-04 K18, R-08-04-31…41, lệnh `ReplaceTransaction`; hành động NHẠY CẢM). Sửa một giao dịch ghi sai CÙNG NGÀY bằng cách huỷ (đảo dấu) và ghi giao dịch mới.
// Hộp chỉ mở khi `GetTransaction.ReplaceBlockCode` rỗng (M1 kiểm; không đủ điều kiện ⇒ hộp thông báo «Không sửa được»). MỌI ô mở bằng GIÁ TRỊ CŨ; ô đổi hiện «Đã đổi» + «Cũ: …» + nút Khôi phục; khung «Thay đổi tức thời» liệt kê thay đổi
// (số dư bill cho giao dịch thanh toán; KHÔNG tính thuế phí ở FE — DEV CHỐT 5). Lệnh mang GIÁ TRỊ CUỐI của mọi ô (A-111 · 33); chiết khấu cũ đọc từ `GetTransaction.DiscountRate / DiscountPrice` và LUÔN gửi đủ cả hai (thiếu ⇒ BE `ERR-INPUT` — decisions #36). Lý do bắt buộc 1–500; Lưu khoá khi chưa có thay đổi, dịch vụ cũ đã ngừng mà chưa đổi, thiếu mã tham chiếu bắt buộc.
// Có hộp xác nhận «Sẽ huỷ giao dịch [mã cũ]; sẽ ghi giao dịch mới». KHÔNG đổi loại giao dịch. UI/UX HOÃN (ui-debt.md UI-08-04-2): khung Thay đổi xếp TRÊN form (chưa có khung hai cột), không CSS riêng.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_PAYMENT_KIND, FOLIO_TEXT_MAX, FolioAmountQuery, FolioPaymentKind, FolioPostResultDTO, FolioServiceOptionDTO, FolioTransactionDetailDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { amountQueryFromReplace } from '../folio.amount.util';
import { FolioAmountSummaryComponent } from '../amount-summary/folio-amount-summary.component';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import {
  billBalance, cleanText, discountLock, folioDate, folioNumber, folioOptionName, folioRoomName, moneyValueOf, isPositiveWithin, isProductService, isWholeMoney, mergeItemsByProduct, numOrNull,
  paymentCapIssue, productsIssue, readMoney, roomIdOf, scaleOf, signedAmount,
} from '../folio.util';
import { ReplaceDraft, buildReplacePayload, productLinesChanged, replaceBalanceChanges, replaceBase, replaceChangedFields, replaceContextOf } from '../folio.dot2.util';

export interface FolioReplaceData extends FolioWriteData {
  /** Giao dịch cần sửa (đã nạp bằng GetTransaction và ĐÃ qua kiểm điều kiện mở hộp). */
  tx: FolioTransactionDetailDTO;
}

/** Một dòng của bảng sản phẩm (dịch vụ BillType 1) của hộp Huỷ và ghi lại. */
export interface ReplaceProductVm { productId: number; name: string; defaultPrice: number; quantity: number | null; price: number | null }

@Component({
  selector: 'app-folio-replace-form',
  templateUrl: './folio-replace-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, FolioAmountSummaryComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioReplaceFormComponent extends FolioWriteBase implements OnInit {
  serviceOptions: { id: number; name: string }[] = [];
  useRoomOptions: { id: number; name: string }[] = [];
  folioOptions: { id: number; name: string }[] = [];
  productRows: ReplaceProductVm[] = [];
  selectedService: FolioServiceOptionDTO | null = null;
  /** Dịch vụ cũ không còn trong danh sách chọn được (đã ngừng sử dụng) — phải đổi sang dịch vụ khác mới lưu được. */
  oldInactive = false;
  readonly base: ReplaceDraft;
  private baseLines: { productId: number; quantity: number | null; price: number | null }[] = [];
  private initialRows: ReplaceProductVm[] = [];
  private rowsReady = false;
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form (mười hai ô) mở bằng GIÁ TRỊ CŨ và bộ giữ mã RequestIntent riêng cho (giao dịch, đơn). */
  constructor(
    dialogRef: MatDialogRef<FolioReplaceFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioReplaceData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `replace:${data.reservationId}:${data.tx.id}`);
    this.base = replaceBase(data.tx);
    this.baseLines = mergeItemsByProduct(data.tx.items ?? []).map((i) => ({ productId: i.productId, quantity: i.original, price: i.price }));
    this.form = this.fb.group({
      serviceId: [this.base.serviceId, [(c: AbstractControl) => (c.value === null || c.value === '' ? { required: true } : null)]],
      useReservationRoomId: [this.base.useReservationRoomId, [(c: AbstractControl) => this.useRoomRule(c)]],
      folioReservationRoomId: [this.base.folioReservationRoomId],
      page: [this.base.page, [Validators.required, (c: AbstractControl) => rangeWithMessage(1, this.context?.maxPage ?? 99, 'folio.err.page')(c)]],
      quantity: [this.base.quantity, [(c: AbstractControl) => this.quantityRule(c)]],
      price: [this.base.price, [(c: AbstractControl) => this.priceRule(c)]],
      discountRate: [this.base.discountRate, [(c: AbstractControl) => this.rateRule(c)]],
      discountPrice: [this.base.discountPrice, [(c: AbstractControl) => this.discountPriceRule(c)]],
      amount: [this.base.amount, [(c: AbstractControl) => this.amountRule(c)]],
      paymentRef: [this.base.paymentRef, [(c: AbstractControl) => (this.refRequired && !String(c.value ?? '').trim() ? { required: true } : null), Validators.maxLength(50)]],
      note: [this.base.note, [Validators.maxLength(FOLIO_TEXT_MAX)]],
      reason: [null, [(c: AbstractControl) => (cleanText(c.value) === null ? { required: true } : null), Validators.maxLength(FOLIO_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn, khoá ô không thuộc loại giao dịch, đăng ký các ô phụ thuộc và nạp ngữ cảnh (dịch vụ chọn được theo loại). */
  ngOnInit(): void {
    this.initFormWithDto();
    const off = (names: string[]) => names.forEach((n) => this.form.get(n)!.disable({ emitEvent: false }));
    if (this.revenue) { off(['amount', 'paymentRef']); this.syncDiscountLock(); } else off(['useReservationRoomId', 'quantity', 'price', 'discountRate', 'discountPrice']);   // chiết khấu cũ khoá ô còn lại ngay khi mở
    this.form.get('serviceId')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((id) => this.onServiceChanged(numOrNull(id)));
    for (const name of ['discountRate', 'discountPrice']) this.form.get(name)!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.syncDiscountLock());
    for (const name of ['folioReservationRoomId', 'page']) this.form.get(name)!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('amount')!.updateValueAndValidity({ emitEvent: false }));
    this.load();
  }

  /** Giao dịch đang sửa. */
  get tx(): FolioTransactionDetailDTO { return this.data.tx; }

  /** Giao dịch doanh thu (Nature 0) hay thanh toán / đặt cọc / hoàn tiền. */
  get revenue(): boolean { return this.data.tx.nature === 0; }

  /** Loại giao dịch thanh toán (không đổi — R-08-04-32). */
  get paymentKind(): FolioPaymentKind | null { return this.revenue ? null : ((this.tx.paymentKind ?? 0) as FolioPaymentKind); }

  /** Tiêu đề hộp. */
  get titleText(): string { return this.translate.instant('folio.replace.title', { id: this.tx.id }); }

  /** Khối tóm tắt tiền (dev 2026-12-03; chỉ giao dịch doanh thu): tham số từ ĐÚNG thân lệnh ReplaceTransaction + Id giao dịch cũ (máy chủ giữ snapshot thuế phí khi cùng dịch vụ — R-08-04-33). */
  get amountQuery(): FolioAmountQuery | null {
    return amountQueryFromReplace(buildReplacePayload(this.form.getRawValue(), this.tx, this.reservationId, this.selectedService, this.productRows, this.expectedDate, ''), this.revenue);
  }

  /** Dải chỉ đọc đầu hộp: Folio · Trang · Dịch vụ · Ngày hệ thống. */
  get headLine(): string {
    return this.translate.instant('folio.replace.headLine', { folio: this.tx.folioName, page: this.tx.page, service: this.tx.serviceName, date: folioDate(this.tx.dateSystem) });
  }

  /** Dịch vụ theo sản phẩm (BillType 1): ẩn số lượng / giá, hiện bảng sản phẩm. Dịch vụ cũ đã ngừng ⇒ theo loại bill của giao dịch cũ. */
  get productMode(): boolean { return this.revenue && (this.selectedService ? isProductService(this.selectedService) : this.tx.billType === 1); }

  /** Mã tham chiếu bắt buộc khi ĐỔI dịch vụ hoặc ĐỔI mã so với giao dịch cũ mà dịch vụ có cờ `RequirePaymentRef` (R-08-04-41). */
  get refRequired(): boolean {
    if (this.revenue || !this.selectedService?.requirePaymentRef) return false;
    const draft = this.nowDraft();
    return draft.serviceId !== this.base.serviceId || (draft.paymentRef ?? null) !== (this.base.paymentRef ?? null);
  }

  /** Lỗi bảng sản phẩm. */
  get productsError(): string | null {
    if (!this.productMode) return null;
    const issue = productsIssue(this.productRows, this.context?.maxQuantity ?? 0);
    return issue === null ? null : `folio.err.products.${issue}`;
  }

  /** Giá trị HIỆN TẠI của các ô (cùng kiểu với giá trị cũ để so sánh). */
  nowDraft(): ReplaceDraft {
    const raw = this.form?.getRawValue() ?? {};
    const nonZero = (v: unknown) => numOrNull(v) || null;
    return {
      serviceId: numOrNull(raw['serviceId']) ?? 0, useReservationRoomId: roomIdOf(raw['useReservationRoomId']) ?? 0, folioReservationRoomId: roomIdOf(raw['folioReservationRoomId']) ?? 0,
      page: numOrNull(raw['page']) ?? 0, quantity: numOrNull(raw['quantity']), price: numOrNull(raw['price']), discountRate: nonZero(raw['discountRate']), discountPrice: nonZero(raw['discountPrice']),
      amount: numOrNull(raw['amount']), paymentRef: cleanText(raw['paymentRef']), note: cleanText(raw['note']),
    };
  }

  /** Các ô đã đổi so với giá trị cũ. */
  get changedKeys(): (keyof ReplaceDraft)[] {
    const keys = replaceChangedFields(this.base, this.nowDraft());
    // Dịch vụ theo sản phẩm: số lượng / giá không có ô (bảng sản phẩm thay thế).
    return this.productMode ? keys.filter((k) => k !== 'quantity' && k !== 'price') : keys;
  }

  /** Ô `key` đã đổi chưa. */
  changed(key: keyof ReplaceDraft): boolean { return this.changedKeys.includes(key); }

  /** Có thay đổi nào (ô hoặc bảng sản phẩm) so với giao dịch cũ không — không có ⇒ khoá Lưu (NO_CHANGE). */
  get hasChange(): boolean {
    return this.changedKeys.length > 0 || (this.productMode && productLinesChanged(this.baseLines, this.productRows));
  }

  /** Chữ «Cũ: …» của một ô. */
  oldText(key: keyof ReplaceDraft): string {
    const v = this.base[key];
    if (key === 'serviceId') return this.tx.serviceName;
    if (key === 'useReservationRoomId') return this.useRoomOptions.find((o) => o.id === v)?.name ?? (v === 0 ? this.translate.instant('folio.post.service.wholeOrder') : String(v));
    if (key === 'folioReservationRoomId') return this.folioOptions.find((o) => o.id === v)?.name ?? (v === 0 ? 'MAIN' : String(v));
    return v === null || v === undefined || v === '' ? '—' : typeof v === 'number' ? folioNumber(v) : String(v);
  }

  /** Khôi phục một ô về giá trị cũ. */
  restore(key: keyof ReplaceDraft): void {
    this.form.get(key)!.setValue(this.base[key]);
    this.form.get(key)!.markAsDirty();
    this.cdr.markForCheck();
  }

  /** Khôi phục bảng sản phẩm về dòng cũ. */
  restoreProducts(): void {
    this.productRows = this.initialRows.map((r) => ({ ...r }));
    this.cdr.markForCheck();
  }

  /** Thay đổi tức thời (khung bên phải trong thiết kế): mỗi thay đổi một dòng; số dư bill chỉ với giao dịch thanh toán. */
  get changeLines(): string[] {
    const now = this.nowDraft();
    const num = (n: number | null) => folioNumber(n);
    const delta = (a: number | null, b: number | null) => { const d = (b ?? 0) - (a ?? 0); return `${d >= 0 ? '+' : ''}${folioNumber(d)}`; };
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(`folio.replace.chg.${key}`, params);
    const lines: string[] = [];
    const keys = this.changedKeys;
    if (keys.includes('serviceId')) lines.push(t('service', { from: this.tx.serviceName, to: this.serviceOptions.find((o) => o.id === now.serviceId)?.name ?? '—' }));
    if (keys.includes('useReservationRoomId')) lines.push(t('room', { from: this.oldText('useReservationRoomId'), to: this.useRoomOptions.find((o) => o.id === now.useReservationRoomId)?.name ?? '—' }));
    if (keys.includes('folioReservationRoomId') || keys.includes('page')) {
      lines.push(t('bill', { from: this.oldText('folioReservationRoomId'), fromPage: this.base.page, to: this.folioOptions.find((o) => o.id === now.folioReservationRoomId)?.name ?? '—', toPage: now.page }));
    }
    if (keys.includes('quantity')) lines.push(t('quantity', { from: num(this.base.quantity), to: num(now.quantity), delta: delta(this.base.quantity, now.quantity) }));
    if (keys.includes('price')) lines.push(t('price', { from: num(this.base.price), to: num(now.price) }));
    if (keys.includes('discountRate') || keys.includes('discountPrice')) lines.push(t('discount', { rate: num(now.discountRate ?? 0), price: num(now.discountPrice ?? 0) }));
    if (this.productMode && productLinesChanged(this.baseLines, this.productRows)) lines.push(t('products'));
    if (keys.includes('amount')) lines.push(t('amount', { from: num(this.base.amount), to: num(now.amount), delta: delta(this.base.amount, now.amount) }));
    if (keys.includes('paymentRef')) lines.push(t('paymentRef'));
    if (keys.includes('note')) lines.push(t('note'));
    for (const b of this.balanceChanges) lines.push(t('balance', { folio: b.folioRoomId === null ? 'MAIN' : (this.folioOptions.find((o) => o.id === b.folioRoomId)?.name ?? b.folioRoomId), page: b.page, from: num(b.before), to: num(b.after) }));
    return lines;
  }

  /** Số dư bill đổi khi sửa giao dịch thanh toán (bỏ giao dịch cũ khỏi bill cũ, cộng giao dịch mới có dấu vào bill đích). */
  get balanceChanges(): { folioRoomId: number | null; page: number; before: number; after: number }[] {
    const kind = this.paymentKind;
    const read = readMoney(this.form?.get('amount')?.value, this.form?.get('amount')?.errors);
    if (kind === null || read.kind !== 'ok' || read.value <= 0 || !this.context) return [];
    return replaceBalanceChanges(
      this.context.bills, { folioRoomId: this.tx.folioReservationRoomId ?? null, page: this.tx.page }, this.tx.total,
      { folioRoomId: roomIdOf(this.form.get('folioReservationRoomId')?.value), page: numOrNull(this.form.get('page')?.value) ?? 0 }, signedAmount(kind, read.value),
    );
  }

  /** Lỗi trần Hoàn tiền theo BILL đích tính NHƯ THỂ giao dịch cũ đã huỷ (R-08-04-38); loại khác không có trần. */
  get capIssue(): string | null {
    if (this.paymentKind !== FOLIO_PAYMENT_KIND.Refund || !this.context) return null;
    const value = moneyValueOf(this.form?.get('amount')?.value);   // chạy cả TRONG luật ô tiền nên không đọc `errors` (lỗi lượt trước)
    if (value === null || value <= 0) return null;
    const folio = roomIdOf(this.form.get('folioReservationRoomId')?.value);
    const page = numOrNull(this.form.get('page')?.value);
    const sameBill = (this.tx.folioReservationRoomId ?? null) === folio && this.tx.page === page;
    const balance = billBalance(this.context.bills, folio, page) - (sameBill ? this.tx.total : 0);
    return paymentCapIssue(FOLIO_PAYMENT_KIND.Refund, balance, value) === null ? null : 'folio.err.refundCap';
  }

  /** Nạp ngữ cảnh (kind theo loại giao dịch), dựng danh sách dịch vụ / phòng / Folio và bảng sản phẩm (một lần). */
  load(): void {
    const where = replaceContextOf(this.tx);
    this.loadContext(where.kind, where.paymentKind, (ctx) => {
      this.serviceOptions = ctx.services.map((s) => ({ id: s.id, name: this.revenue ? `${s.serviceTypeName} › ${s.name}` : s.isCash ? `${s.name} (${this.translate.instant('folio.post.payment.cash')})` : s.name }));
      this.oldInactive = !ctx.services.some((s) => s.id === this.tx.serviceId);
      if (this.oldInactive) this.serviceOptions = [{ id: this.tx.serviceId, name: `${this.tx.serviceName} (${this.translate.instant('folio.replace.inactive')})` }, ...this.serviceOptions];
      this.folioOptions = ctx.rooms.map((r) => ({ id: r.folioKey, name: folioOptionName(r, this.translate.instant('folio.card.noRoom')) }));
      this.selectedService = ctx.services.find((s) => s.id === numOrNull(this.form.get('serviceId')!.value)) ?? null;
      this.rebuildUseRooms();
      if (!this.rowsReady) this.initProductRows();
      this.applyPriceLock();
      for (const name of ['useReservationRoomId', 'page', 'quantity', 'price', 'amount', 'paymentRef']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
      this.cdr.markForCheck();
    });
  }

  /** Bảng sản phẩm mở bằng số lượng CŨ (sản phẩm của dịch vụ không có ở giao dịch cũ: 0). */
  private initProductRows(): void {
    this.rowsReady = true;
    if (!this.productMode || !this.selectedService) return;
    const old = new Map(this.baseLines.map((l) => [l.productId, l]));
    this.initialRows = this.selectedService.products.map((p) => ({ productId: p.productId, name: p.name, defaultPrice: p.price, quantity: old.get(p.productId)?.quantity ?? 0, price: old.get(p.productId)?.price ?? p.price }));
    this.productRows = this.initialRows.map((r) => ({ ...r }));
  }

  /** Chọn dịch vụ: đổi sang dịch vụ khác ⇒ giá niêm yết của dịch vụ mới, bảng sản phẩm 0; chọn lại dịch vụ cũ ⇒ khôi phục giá / sản phẩm cũ. */
  private onServiceChanged(id: number | null): void {
    this.selectedService = this.context?.services.find((s) => s.id === id) ?? null;
    const price = this.form.get('price')!;
    if (this.revenue) {
      if (id === this.base.serviceId) {
        price.setValue(this.base.price, { emitEvent: false });
        this.restoreProducts();
      } else if (this.selectedService) {
        price.setValue(this.selectedService.price, { emitEvent: false });
        this.productRows = this.selectedService.products.map((p) => ({ productId: p.productId, name: p.name, defaultPrice: p.price, quantity: 0, price: p.price }));
      }
    }
    this.applyPriceLock();
    this.rebuildUseRooms();
    for (const name of ['useReservationRoomId', 'quantity', 'price', 'paymentRef']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Ô giá chỉ mở khi dịch vụ cho sửa giá và không bán theo sản phẩm (dịch vụ cũ đã ngừng ⇒ khoá). */
  private applyPriceLock(): void {
    if (!this.revenue) return;
    const price = this.form.get('price')!;
    const editable = !!this.selectedService?.isAllowEditPrice && !this.productMode;
    if (editable) price.enable({ emitEvent: false }); else price.disable({ emitEvent: false });
    const quantity = this.form.get('quantity')!;
    if (this.productMode) quantity.disable({ emitEvent: false }); else quantity.enable({ emitEvent: false });
  }

  /** Phòng phát sinh: chỉ phòng-đơn (không MAIN); dịch vụ không bắt buộc phòng thì có thêm «Cấp cả đơn» (id 0). */
  private rebuildUseRooms(): void {
    const rooms = (this.context?.rooms ?? []).filter((r) => r.folioKey !== 0).map((r) => ({ id: r.folioKey, name: folioRoomName(r, this.translate.instant('folio.card.noRoom')) }));
    this.useRoomOptions = this.selectedService && !this.selectedService.requireRoom ? [{ id: 0, name: this.translate.instant('folio.post.service.wholeOrder') }, ...rooms] : rooms;
  }

  /** Chiết khấu % và tiền loại trừ nhau: một ô khác 0 thì ô kia khoá. */
  private syncDiscountLock(): void {
    const lock = discountLock(numOrNull(this.form.get('discountRate')!.value), numOrNull(this.form.get('discountPrice')!.value));
    const rate = this.form.get('discountRate')!;
    const price = this.form.get('discountPrice')!;
    if (lock.rateLocked) rate.disable({ emitEvent: false }); else rate.enable({ emitEvent: false });
    if (lock.priceLocked) price.disable({ emitEvent: false }); else price.enable({ emitEvent: false });
  }

  /** Cập nhật số lượng / giá của một dòng sản phẩm (ô nhập thuần của bảng). */
  setRow(row: ReplaceProductVm, key: 'quantity' | 'price', value: unknown): void {
    const n = typeof value === 'number' ? value : value === '' || value === null || value === undefined ? null : Number(value);
    row[key] = n === null || Number.isNaN(n) ? null : n;
    this.cdr.markForCheck();
  }

  /** Kiểm ô phòng phát sinh: bắt buộc khi dịch vụ đòi phòng. */
  private useRoomRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled) return null;
    return !!this.selectedService?.requireRoom && roomIdOf(control.value) === null ? { required: true } : null;
  }

  /** Kiểm ô số lượng (dương, tối đa 3 chữ số lẻ, trong giới hạn). */
  private quantityRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled || this.productMode) return null;
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    return isPositiveWithin(value, 3, this.context?.maxQuantity ?? 9999.999) ? null : { quantity: { messageKey: 'folio.err.quantity' } };
  }

  /** Kiểm ô giá: số nguyên đồng không âm; bỏ qua khi ô khoá. */
  private priceRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled || this.productMode) return null;
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    return isWholeMoney(value) ? null : { wholeMoney: { messageKey: 'folio.err.wholeMoney' } };
  }

  /** Kiểm ô chiết khấu %: từ 0 đến 100, tối đa 3 chữ số lẻ. */
  private rateRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled) return null;
    const value = moneyValueOf(control.value);
    if (value === null) return null;
    return value >= 0 && value <= 100 && scaleOf(value) <= 3 ? null : { rate: { messageKey: 'folio.err.rate' } };
  }

  /** Kiểm ô chiết khấu tiền: số nguyên đồng không âm. */
  private discountPriceRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled) return null;
    const value = moneyValueOf(control.value);
    if (value === null) return null;
    return isWholeMoney(value) ? null : { wholeMoney: { messageKey: 'folio.err.wholeMoney' } };
  }

  /** Kiểm ô số tiền (giao dịch thanh toán): bắt buộc, số nguyên đồng dương; trần Hoàn tiền theo bill đích. */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled) return null;
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    if (!isWholeMoney(value) || value <= 0) return { amount: { messageKey: 'folio.err.amount' } };
    return this.capIssue === null ? null : { cap: { messageKey: 'folio.err.refundCap' } };
  }

  /** Dịch vụ cũ đã ngừng mà chưa đổi dịch vụ ⇒ không lưu được (SERVICE_INACTIVE). */
  get inactiveBlocked(): boolean { return this.oldInactive && numOrNull(this.form?.get('serviceId')?.value) === this.base.serviceId; }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (!this.canSend || !this.form.valid || !this.hasChange || this.productsError || this.inactiveBlocked) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Hỏi xác nhận (nêu các thay đổi) rồi gửi lệnh Huỷ và ghi lại theo ý định; thành công ⇒ M1 nạp lại, hộp đóng. */
  private async save(): Promise<any> {
    const ok = await this.askConfirm({
      title: this.translate.instant('folio.replace.confirmTitle', { id: this.tx.id }),
      message: `${this.translate.instant('folio.replace.confirmMessage')}\n${this.changeLines.join('\n')}`,
      icon: 'warning', variant: 'warn', okLabel: this.translate.instant('folio.replace.confirmOk'), cancelLabel: this.translate.instant('folio.back'),
    });
    if (!ok || this.destroyed) return null;
    const draft = buildReplacePayload(this.form.getRawValue(), this.tx, this.reservationId, this.selectedService, this.productRows, this.expectedDate, '');
    const where = replaceContextOf(this.tx);
    return this.submit(draft, (requestId) => this.service.replaceTransaction({ ...draft, requestId }), { kind: where.kind, paymentKind: where.paymentKind });
  }

  /** Câu thành công: «Đã sửa: giao dịch [mã cũ] đã huỷ; giao dịch mới [mã mới]». */
  protected override successMessage(result: FolioPostResultDTO | null, repeated: boolean): string {
    return this.translate.instant(repeated ? 'folio.replace.doneAgain' : 'folio.replace.done', { old: this.tx.id, new: result?.replacementId ?? '—' });
  }
}
