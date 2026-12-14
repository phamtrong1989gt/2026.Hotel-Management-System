// receive/stock-receive-form.component.ts — M4 «Hộp Nhập kho» (screens.yaml StockReceiveForm, form-dialog create, dialog-md, hai nhóm «Hàng nhập» · «Tuỳ chọn khác» (đợt 4: ô Ngày thành dòng chữ); K57; F-12-03).
// RequestId theo Ý ĐỊNH (R-12-03-15; lessons #22): `RequestIntent` dùng chung — giữ mã khi bấm lại / gửi lại / «Dùng ngày mới», mã mới chỉ sau OK / ERR-DUP / ERR-STATE; dấu nội dung KHÔNG gồm ngày hệ thống.
// ERR-DUP KHÔNG báo như vừa nhập: chỉ đóng khi chính hộp này đã gửi mã đó, mọi lần gửi cùng nội dung VÀ dòng máy chủ trả khớp nội dung + ngày; còn lại giữ hộp kèm cảnh báo.
// Lỗi theo ô đúng câu của BE (máy chủ gắn `field` ⇒ footer của lõi đặt lên đúng ô); lỗi không gắn ô (ERR-DAY / ERR-BUSY / ERR-INPUT / NO_SYSTEM_DATE / lỗi ghi) = `g-note` đầu thân, GIỮ giá trị (UI-12-03-6).
// Nút «Nhập kho» khoá tới khi ngữ cảnh nạp xong, có ngày hệ thống và đã đọc được tồn của ĐÚNG cặp đang chọn (lessons #27 — fail-closed). Sau mỗi `await` dừng nếu hộp đóng / khách sạn đổi / hộp bỏ thay đổi mở (lessons #25).
// Ô Số lượng mang `moneyInput` của lõi: chuỗi bị từ chối ⇒ đổi câu sang câu của R-12-03-5, KHÔNG đọc `.value` coi như trống, không đè lỗi (lessons #18). Bản giao diện cơ bản theo ux/kinds (nợ UI/UX — ui-debt.md), KHÔNG CSS riêng.
// «Nhập và nhập tiếp» (UI-12-03-2, dev chốt 2026-12-13) = luồng «lưu và thêm mới» của lõi (`footer.save(1)`): ghi xong giữ hộp + Kho, xoá Sản phẩm / Số lượng / Ghi chú (`afterResetForNext`), mã ý định mới; lưới màn mở tải lại khi đóng.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { requiredWithMessage } from '@core/utils/field-validators.util';
import { Observable, Subscription, firstValueFrom, map, of } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { serverErrorText } from '@core/utils/server-field-error.util';
import { formatMoneyVi } from '@core/utils/money.util';
import { appSessionStorage } from '@core/storage/ns-storage';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { RequestIntent, isSameDuplicate, pendingKey } from '../../../shared/request-intent.util';
import type { RequestAttempt } from '../../../shared/request-intent.util';
import { ReceiveStockPayload, STOCK_DECIMALS, StockMovementDTO, StockProductOptionDTO, StockReceiveResultDTO, StockReceiveStockDTO, StockWarehouseOptionDTO } from '../stock.model';
import { StockService } from '../stock.service';
import {
  ReceiveFormValues, STOCK_INTENT_PREFIX, STOCK_INTENT_SCOPE, WarehouseOption, buildReceivePayload, dateOnlyToDate, defaultReceiveWarehouseId, dropWriteReply, fieldKey, formContextOf, formatDmy,
  idOrNull, movementMatches, mustStop, nextEntryValues, noteOfOutcome, noteTooLong, quantityError, quantityMessageOfRejection, readCommandOutcome, receiveBlocked, receiveFingerprint, receiveStockOf,
  sentenceNumber, stillNegative, stockAfterReceive, warehouseOptions,
} from '../stock.util';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Ghi chú đầu thân sau một lệnh bị từ chối. */
interface TopNote {
  tone: 'warn' | 'error';
  text: string;
  useNewDate: boolean;
}

/** Dữ liệu mở hộp: sản phẩm / kho điền sẵn khi mở từ dòng M1 (UI-12-03-5; R-12-01-20). */
export interface StockReceiveDialogData {
  dto: null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  productId?: number | null;
  productLabel?: string | null;
  warehouseId?: number | null;
}

@Component({
  selector: 'app-stock-receive-form',
  templateUrl: './stock-receive-form.component.html',
  imports: [SharedModule, CtSelectForApiComponent],
  providers: [StockService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockReceiveFormComponent extends BaseDialogModuleComponent<StockMovementDTO, ReceiveStockPayload, StockService> implements OnInit {
  override moduleName = 'Stock';
  override modulePrefix = 'stock';

  /** Trạng thái lần nạp ngữ cảnh (ngày hệ thống + kho). */
  contextState: 'loading' | 'ready' | 'failed' = 'loading';

  /** Ngày hệ thống hộp đã đọc (`yyyy-MM-dd`) — gửi làm `expectedDate`; null = chưa có. */
  systemDate: string | null = null;

  warehouses: StockWarehouseOptionDTO[] = [];
  warehouseChoices: WarehouseOption[] = [];

  /** Tồn của lượt đọc gần nhất cho ĐÚNG cặp đang chọn; null = đang đọc / chưa chọn đủ / đọc lỗi. */
  stock: StockReceiveStockDTO | null = null;

  stockFailed = false;

  /** Ghi chú đầu thân sau lệnh bị từ chối; null = không. */
  topNote: TopNote | null = null;

  /** Danh sách BAN ĐẦU của ô sản phẩm (gõ để tìm tiếp ở máy chủ). */
  productOptions$: Observable<StockProductOptionDTO[]> = of([]);

  readonly productApiUrl: string;

  /** Nhãn sản phẩm điền sẵn (khi mở từ dòng M1 mà sản phẩm không nằm trong 20 mục đầu). */
  readonly productLabel: string | null;

  private readonly intent: RequestIntent;
  private contextSubscription?: Subscription;
  private stockSubscription?: Subscription;
  private destroyed = false;
  private readonly destroyRef = inject(DestroyRef);
  /** Kho của lệnh vừa gửi — «Nhập và nhập tiếp» giữ lại cho lượt kế tiếp. */
  private sentWarehouseId: number | null = null;

  /** Dựng form năm ô kèm bộ kiểm mang đúng câu của F-12-03 và bộ kiểm cấp hộp khoá nút Lưu. */
  constructor(
    dialogRef: MatDialogRef<StockReceiveFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: StockReceiveDialogData,
    injector: Injector,
  ) {
    super(injector, StockService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.productApiUrl = this.service.productSearchUrl;
    this.productLabel = data.productLabel ?? null;
    this.intent = new RequestIntent(appSessionStorage, pendingKey(STOCK_INTENT_PREFIX, this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, STOCK_INTENT_SCOPE));
    this.destroyRef.onDestroy(() => {
      this.destroyed = true;
      this.contextSubscription?.unsubscribe();
      this.stockSubscription?.unsubscribe();
    });
    // Ô chọn: lỗi mang khoá `server` (control chọn của lõi chỉ hiện `required` / `server`) để giữ ĐÚNG câu của F-12-03; ô số / ghi chú: lỗi mang `messageKey`.
    this.form = this.fb.group({
      productId: [idOrNull(data.productId), [Validators.required, (c: AbstractControl) => this.productRule(c)]],
      warehouseId: [null, [Validators.required, (c: AbstractControl) => this.warehouseRule(c)]],
      expectedDate: [{ value: null, disabled: true }],
      quantity: [null, [Validators.required, requiredWithMessage('stock.err.quantityPositive'), (c: AbstractControl) => this.quantityRule(c)]],
      note: [null, [(c: AbstractControl) => this.noteRule(c)]],
    }, { validators: [() => this.groupRule()] });   // FORM-REQ-NA: luật cấp hộp (ngữ cảnh đã nạp · ngày hệ thống · tồn đã đọc) chỉ khoá nút Lưu
  }

  /** Dựng nhãn ô, nối đổi sản phẩm / kho ⇒ đọc lại tồn, nạp danh sách sản phẩm ban đầu và ngữ cảnh (ngày hệ thống, kho). */
  ngOnInit() {
    this.initFormWithDto();   // hộp THÊM: chỉ dựng controlOptions (nhãn), không GetById
    this.labelDialogOnlyControls();
    this.form.get('productId')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.loadStock());
    this.form.get('warehouseId')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.loadStock());
    this.form.get('quantity')?.statusChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.relabelQuantityRejection());
    this.productOptions$ = this.service.searchProducts().pipe(map((res) => (this.responseAdapter.payload<StockProductOptionDTO[]>(res) ?? [])));
    this.loadContext();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Nhãn ô (dấu * do LÕI vẽ theo `options.required`, KHÔNG gõ tay trong nhãn). `expectedDate` khoá cứng ⇒ không vẽ ô, chỉ hiện dòng «Ngày ghi sổ». */
  private labelDialogOnlyControls(): void {
    for (const name of ['productId', 'warehouseId', 'quantity', 'note']) {
      const options = this.controlOptions?.[name];
      if (!options) continue;
      options.label = `stock.form.${name}`;   // dấu * do lõi suy ra từ `Validators.required` trên FormControl (FORM-REQ-04), không gán tay
    }
  }

  /** «dd/MM/yyyy» của ngày hệ thống (dòng «Ngày ghi sổ»); chưa có ngày ⇒ rỗng. */
  get postingDateText(): string { return formatDmy(this.systemDate); }

  /** Nạp ngày hệ thống và danh sách kho; mở hộp thì điền sẵn kho của dòng / Kho chính. `keepValues` = đọc lại sau «Dùng ngày mới» (giữ mọi giá trị đã chọn). */
  loadContext(keepValues = false): void {
    this.contextSubscription?.unsubscribe();
    this.contextState = 'loading';
    const turn = this.roleContext.currentDepartment;
    this.contextSubscription = this.service.formContext().subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const context = this.responseAdapter.mutation(res).ok ? formContextOf(this.responseAdapter.payload<unknown>(res)) : null;
        if (!context) {
          this.contextState = 'failed';
        } else {
          this.contextState = 'ready';
          this.systemDate = context.systemDate;
          this.warehouses = context.warehouses;
          this.warehouseChoices = warehouseOptions(context.warehouses, true, this.translate.instant('stock.stoppedSuffix'));
          this.form.get('expectedDate')?.setValue(dateOnlyToDate(context.systemDate));
          const warehouse = this.form.get('warehouseId');
          if (!keepValues && warehouse && !warehouse.value) warehouse.setValue(defaultReceiveWarehouseId(context.warehouses, this.data.warehouseId), { emitEvent: false });
          this.loadStock();
        }
        this.form.updateValueAndValidity();
        this.cdr.markForCheck();
      },
      error: () => { this.contextState = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Đọc tồn của (kho, sản phẩm) đang chọn (huỷ lượt cũ). Chưa chọn sản phẩm ⇒ xoá tồn. Trong lúc đọc `stock` = null nên nút Lưu khoá. */
  loadStock(): void {
    this.stockSubscription?.unsubscribe();
    this.stock = null;
    this.stockFailed = false;
    const productId = idOrNull(this.form.get('productId')?.value);
    if (productId === null) {
      this.afterStockChange();
      return;
    }
    const warehouseId = idOrNull(this.form.get('warehouseId')?.value);
    const turn = this.roleContext.currentDepartment;
    this.afterStockChange();
    this.stockSubscription = this.service.stock(productId, warehouseId).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        this.stock = this.responseAdapter.mutation(res).ok ? receiveStockOf(this.responseAdapter.payload<unknown>(res)) : null;
        this.stockFailed = this.stock === null;
        this.afterStockChange();
      },
      error: () => { this.stockFailed = true; this.afterStockChange(); },
    });
  }

  /** Sau khi tồn đổi: kiểm lại cả form rồi vẽ lại. */
  private afterStockChange(): void {
    this.form.updateValueAndValidity();
    this.cdr.markForCheck();
  }

  /** Đổi khoá câu lỗi thành lỗi `server` (control chọn của lõi hiện chữ); khoá rỗng ⇒ hợp lệ. */
  private serverRule(key: string): ValidationErrors | null {
    return key ? { server: this.translate.instant(key) } : null;
  }

  /** Ô Sản phẩm bắt buộc (R-12-03-3). */
  private productRule(control: AbstractControl): ValidationErrors | null {
    // Ô sản phẩm gắn `[fieldControl]` của lõi ⇒ lỗi «bắt buộc» mang câu qua `messageKey` (hiện SAU khi chạm / khi bấm nút chính); dùng khoá `server` thì lõi hiện ngay lúc mở hộp.
    return idOrNull(control.value) === null ? { required: { messageKey: 'stock.err.productRequired' } } : null;
  }

  /** Ô Kho bắt buộc (R-12-03-4). */
  private warehouseRule(control: AbstractControl): ValidationErrors | null {
    return idOrNull(control.value) === null ? { required: { messageKey: 'stock.err.warehouseRequired' } } : null;
  }

  /** Số lượng (R-12-03-5) — đúng MỘT câu. */
  private quantityRule(control: AbstractControl): ValidationErrors | null {
    const key = quantityError(control.value);
    return key ? { quantity: { messageKey: `stock.err.${key}` } } : null;
  }

  /** Ô số TỪ CHỐI chuỗi gõ (quá 3 chữ số lẻ, quá lớn…): đổi câu chung của lõi sang đúng câu của R-12-03-5 — không làm tròn, không đè lỗi `moneyInput`. */
  private relabelQuantityRejection(): void {
    const rejected = this.form.get('quantity')?.errors?.['moneyInput'] as { messageKey?: string } | undefined;
    const key = quantityMessageOfRejection(rejected?.messageKey);
    if (rejected && key) rejected.messageKey = key;
  }

  /** Ghi chú tối đa 500 ký tự (R-12-03-8). */
  private noteRule(control: AbstractControl): ValidationErrors | null {
    return noteTooLong(control.value) ? { noteLength: { messageKey: 'stock.err.noteTooLong' } } : null;
  }

  /** Khoá nút Lưu khi ngữ cảnh chưa nạp xong, chưa có ngày hệ thống hoặc chưa đọc được tồn của cặp đang chọn (lessons #27). */
  private groupRule(): ValidationErrors | null {
    return receiveBlocked(this.contextState === 'ready', this.systemDate, typeof this.stock?.stock === 'number') ? { blocked: true } : null;
  }

  /** Câu lỗi dưới ô Sản phẩm (`ct-select-for-api` không phải CVA ⇒ truyền `[errorText]`). */
  get productError(): string {
    const control = this.form.get('productId');
    return control?.touched ? serverErrorText(control) ?? '' : '';
  }

  /** Chọn sản phẩm ở ô tìm. */
  onProductPicked(value: unknown): void {
    const control = this.form.get('productId');
    control?.markAsTouched();
    control?.setValue(idOrNull(value));
    this.topNote = null;
  }

  /** Hậu tố ô Số lượng = tên đơn vị tính (rỗng khi chưa chọn sản phẩm). */
  get unitName(): string { return this.stock?.unitName ?? ''; }

  /** Số ký tự ghi chú đang gõ. */
  get noteLength(): number { return (this.form.get('note')?.value ?? '').length; }

  /** Tồn sau nhập vẫn âm ⇒ dải đổi tông cảnh báo (UI-12-03-7, không chặn). */
  get negativeAfter(): boolean { return stillNegative(this.stock?.stock, this.form.get('quantity')?.value); }

  /** Sản phẩm chưa có dòng kho nào ở mọi kho ⇒ gợi ý tồn đầu kỳ (F-12-03 M1). */
  get openingHint(): boolean { return this.stock !== null && !this.stock.hasAnyMovement; }

  /** Dải chỉ đọc «Tồn hiện tại ở [Kho] → Tồn sau nhập» (R-12-03-10); chưa đủ sản phẩm và kho ⇒ «—». */
  get stockInfo(): CtInfoOption[] {
    const id = idOrNull(this.form.get('warehouseId')?.value);
    const name = this.warehouses.find((w) => w.id === id)?.name ?? '';
    const unit = this.unitName;
    const format = (n: number | null | undefined) => (typeof n === 'number' ? `${formatMoneyVi(n, { maxDecimals: STOCK_DECIMALS })} ${unit}`.trim() : '—');
    const current = this.stock?.stock;
    return [
      { label: this.translate.instant('stock.stockCurrent', { warehouse: name || '—' }), isTranslate: false, value: format(current) },
      { label: this.translate.instant('stock.stockAfter'), isTranslate: false, value: format(stockAfterReceive(current, this.form.get('quantity')?.value)), valueClass: this.negativeAfter ? 'g-text--warn' : 'g-text--strong' },
    ];
  }

  /** «Dùng ngày mới» (ERR-DAY): đọc lại ngày hệ thống và tồn; GIỮ mã ý định và mọi giá trị đã nhập (UI-12-03-6). */
  useNewDate(): void {
    this.topNote = null;
    this.loadContext(true);
  }

  /**
   * Lưu CHUẨN của hộp cho `g-dialog-footer`. Thành công ⇒ trả phong bì kèm câu toast có đối tượng; kết quả cũ đúng lần đang làm ⇒ «đã ghi ở lần gửi trước», còn lại giữ hộp kèm cảnh báo;
   * lỗi gắn ô ⇒ trả phong bì để footer đặt lên đúng ô; lỗi khác ⇒ `g-note` đầu thân và trả null. Lỗi mạng / HTTP ném cho footer bắt (lần chờ được GIỮ để bấm lại không ghi trùng).
   */
  override saveApi = (_isEdit: boolean): any => {
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.send();
  };

  /**
   * Lõi gọi sau khi «Nhập và nhập tiếp» ghi xong và đã đưa form về lúc mở (F-12-03 UI-12-03-2): xoá Sản phẩm / Số lượng / Ghi chú — kể cả sản phẩm điền sẵn lúc mở —
   * giữ Kho vừa nhập và ngày ghi sổ đang dùng. Không tự đặt focus.
   */
  afterResetForNext(): void {
    this.topNote = null;
    this.form.patchValue(nextEntryValues(this.sentWarehouseId, this.systemDate));
    this.cdr.markForCheck();
  }

  /** Gửi MỘT lệnh POST Receive rồi đọc kết cục: khép / bỏ lần chờ, đặt ghi chú đầu thân. */
  private async send(): Promise<any> {
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    const raw = this.form.getRawValue() as ReceiveFormValues;
    this.sentWarehouseId = idOrNull(raw.warehouseId);
    const attempt = this.intent.next(receiveFingerprint(raw));   // ghi lần chờ TRƯỚC khi gọi API (mất phản hồi vẫn còn mã)
    const payload = buildReceivePayload(raw, this.systemDate, attempt.requestId);
    const res = await firstValueFrom(this.service.receive(payload));
    const outcome = readCommandOutcome(res);
    if (outcome.settled) this.intent.settle(attempt.requestId);
    else if (outcome.rejected) this.intent.reject(attempt.requestId);
    // Máy chủ VỪA ghi thì vẫn trả phản hồi cho footer (báo thành công + đóng) dù hộp đã đóng bằng × hay hộp «bỏ thay đổi» đang mở.
    if (dropWriteReply(outcome, this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return null;
    const result = this.responseAdapter.payload<StockReceiveResultDTO>(res);
    if (outcome.duplicate) return this.showDuplicate(res, result, payload, attempt);
    if (outcome.ok) return { ...res, message: this.successText(result) };
    if (outcome.field) {
      const key = fieldKey(outcome.field);
      if (this.form.get(key)?.enabled) return { ...res, field: key };
    }
    this.topNote = noteOfOutcome({ code: outcome.code, message: outcome.message || this.translate.instant('stock.saveFailed') });
    this.cdr.markForCheck();
    return null;
  }

  /**
   * Kết quả CŨ (ERR-DUP): câu dựng từ DÒNG máy chủ trả, không từ ô đang nhập. Chắc là chính lần đang làm (`isSameDuplicate`) ⇒ «đã được ghi ở lần gửi trước» rồi đóng như xong;
   * còn lại (mã lấy từ kho, đã đổi nội dung, dòng khác ngày / khác nội dung, không kèm dòng) ⇒ GIỮ hộp, cảnh báo và đọc lại tồn (mã đã khép nên lần bấm sau mang mã mới). Không đóng hộp im lặng.
   */
  private showDuplicate(res: any, result: StockReceiveResultDTO | null | undefined, sent: ReceiveStockPayload, attempt: RequestAttempt): any {
    const movement = result?.movement ?? null;
    const same = isSameDuplicate(attempt, false, movementMatches(movement, sent));
    const params = movement ? { ...this.movementParams(movement, result?.unitName), date: formatDmy(movement.date) } : {};
    const text: string = this.translate.instant(same ? 'stock.duplicate.same' : movement ? 'stock.duplicate.check' : 'stock.duplicate.unknown', params);
    if (same) return { ...res, message: text };
    this.topNote = { tone: 'warn', text, useNewDate: false };
    this.loadStock();
    this.cdr.markForCheck();
    return null;
  }

  /** «Đã nhập 24 chai Bia vào Kho chính». */
  private successText(result: StockReceiveResultDTO | null | undefined): string {
    const movement = result?.movement;
    if (!movement) return this.translate.instant('stock.saved');
    return this.translate.instant('stock.success', this.movementParams(movement, result?.unitName));
  }

  /** Tham số câu nêu một dòng nhập: số lượng, đơn vị, sản phẩm, kho. */
  private movementParams(movement: StockMovementDTO, unitName: string | undefined): Record<string, unknown> {
    return { quantity: sentenceNumber(movement.quantity), unit: unitName ?? '', product: movement.productName, warehouse: movement.warehouseName };
  }
}
