// form/stock-transfer-form.component.ts — M2 «Hộp Chuyển kho» (screens.yaml StockTransferForm, form-dialog create, dialog-lg, hai nhóm «Hàng chuyển» · «Tuỳ chọn khác» (đợt 4: bỏ nhóm «Kho», ô Ngày thành dòng chữ); K58; F-12-07 M12-F07-ADD).
// Mở từ dòng Tồn kho / Sổ biến động (R-12-07-31): sản phẩm + kho nguồn điền sẵn qua `StockTransferDialogData`; quyền nút Lưu = StockTransfer/Create do nơi mở đưa vào `roleKey`. Ngữ cảnh được nạp TRƯỚC khi mở (`ready`).
// Đổi sản phẩm / kho: tồn cũ giữ lại (mờ) tới khi số mới về — CHỈ để hiển thị; kiểm thiếu hàng, `expectedStock` và khoá nút luôn đọc `stock` của ĐÚNG cặp đang chọn.
// RequestId (R-12-07-19, `RequestIntent` dùng chung): trong một hộp GIỮ NGUYÊN khi bấm lại / gửi lại / «Dùng ngày mới», kể cả đổi nội dung, chừng nào mã còn đang chờ (nội dung mới trùng một lần gửi còn chờ dưới mã khác ⇒ chưa gửi, nhắc kiểm Sổ biến động; bấm lần nữa mới dùng mã đó); đóng mở lại hộp / tải lại trang dùng lại khi nội dung trùng một lần đã gửi; khép sau Thành công / ERR-DUP / ERR-STATE; từ chối rõ mà chưa lần nào mất kết quả ⇒ bỏ khỏi danh sách chờ.
// ERR-DUP KHÔNG báo như vừa chuyển: nêu phiếu đã ghi (nội dung thật); chỉ đóng khi chính hộp này đã gửi mã đó, phiếu mang ngày hệ thống hiện tại và trùng nội dung, còn lại giữ hộp kèm cảnh báo. ExpectedDate = ngày hệ thống hộp đã đọc (VW-01); ExpectedStock = tồn kho nguồn ĐANG HIỆN.
// Lỗi theo ô đúng câu R-12-07-4…13 (máy chủ gắn `field` ⇒ footer của lõi đặt lên đúng ô); lỗi không gắn ô (ERR-STATE / ERR-DAY / ERR-BUSY / ERR-INPUT / lỗi ghi) hiện `g-note` đầu thân, GIỮ giá trị.
// Nút «Chuyển kho» khoá khi form chưa hợp lệ, chưa có ngày hệ thống, chưa đủ hai kho hoặc chưa biết tồn kho nguồn (fail-closed). Bản giao diện cơ bản theo ux/kinds (nợ UI/UX — ui-debt.md), KHÔNG CSS riêng.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, OnDestroy, Inject, Injector, ChangeDetectionStrategy, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, FormGroup, Validators } from '@angular/forms';
import { requiredWithMessage } from '@core/utils/field-validators.util';
import { Observable, Subscription, firstValueFrom, map, of } from 'rxjs';
import type { ApiResponseData } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { serverErrorText } from '@core/utils/server-field-error.util';
import { formatMoneyVi } from '@core/utils/money.util';
import { appSessionStorage } from '@core/storage/ns-storage';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { RequestIntent } from '../../../shared/request-intent.util';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { takeReady } from '../../../shared/stable-load.util';
import {
  CreateStockTransferPayload, STOCK_TRANSFER_DECIMALS, StockTransferDTO, StockTransferFormContextDTO, StockTransferProductOptionDTO, StockTransferSaveResultDTO, StockTransferStockDTO,
  StockTransferWarehouseDTO,
} from '../stock-transfer.model';
import { StockTransferService } from '../stock-transfer.service';
import {
  TransferFormValues, WarehouseOption, autoTargetId, buildTransferPayload, dateOnlyToDate, duplicateView, enoughWarehouses, formContextOf, formatDmy, formatDmyHm, idOrNull, initialSourceId,
  isInsufficient, noteOfOutcome, noteTooLong, pendingKey, quantityError, quantityMessageOfRejection, readTransferOutcome, sentenceNumber, stockAfter, stockOf, targetErrorKey, transferBlocked,
  transferFingerprint, warehouseOptions,
} from '../stock-transfer.util';

/** Ghi chú đầu thân sau một lệnh bị từ chối. */
interface TopNote {
  tone: 'warn' | 'error';
  text: string;
  useNewDate: boolean;
}

/** Dữ liệu mở hộp: sản phẩm / kho nguồn điền sẵn khi mở từ dòng Tồn kho; `ready` = lượt nạp ngữ cảnh đã gọi trước khi mở. */
export interface StockTransferDialogData {
  dto: StockTransferDTO | null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  productId?: number | null;
  productLabel?: string | null;
  warehouseId?: number | null;
  ready?: Observable<ApiResponseData<StockTransferFormContextDTO>> | null;
}

@Component({
  selector: 'app-stock-transfer-form',
  templateUrl: './stock-transfer-form.component.html',
  imports: [SharedModule, CtSelectForApiComponent],
  providers: [StockTransferService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockTransferFormComponent extends BaseDialogModuleComponent<StockTransferDTO, CreateStockTransferPayload, StockTransferService> implements OnInit, OnDestroy {
  override moduleName = 'StockTransfer';
  override modulePrefix = 'stock-transfer';

  /** Trạng thái lần nạp ngữ cảnh (ngày hệ thống + kho). */
  contextState: 'loading' | 'ready' | 'failed' = 'loading';

  /** Ngày hệ thống hộp đã đọc (`yyyy-MM-dd`) — gửi lại làm `expectedDate`; null = chưa có. */
  systemDate: string | null = null;

  warehouses: StockTransferWarehouseDTO[] = [];
  sourceOptions: WarehouseOption[] = [];
  targetOptions: WarehouseOption[] = [];

  /** Đủ kho để chuyển (R-12-07-30). */
  enough = true;

  /** Tồn của lượt đọc gần nhất cho ĐÚNG cặp đang chọn; null = đang đọc / chưa chọn đủ / đọc lỗi. */
  stock: StockTransferStockDTO | null = null;

  stockFailed = false;

  /** Số đọc được gần nhất, giữ lại trong lúc đọc cặp mới — CHỈ để hiển thị (mờ); mọi luật dùng `stock`. */
  private previousStock: StockTransferStockDTO | null = null;

  /** Ghi chú đầu thân sau lệnh bị từ chối; null = không. */
  topNote: TopNote | null = null;

  /** Danh sách BAN ĐẦU của ô sản phẩm (gõ ≥ 2 ký tự để tìm tiếp ở máy chủ). */
  productOptions$: Observable<StockTransferProductOptionDTO[]> = of([]);

  readonly productApiUrl: string;

  /** Nhãn sản phẩm điền sẵn (mở từ dòng Tồn kho mà sản phẩm không nằm trong danh sách ban đầu). */
  readonly productLabel: string | null;

  /** Mã ý định + các lần chờ của người dùng ở khách sạn đang mở (R-12-07-19). */
  private readonly intent: RequestIntent;
  /** Hai kho của lần gửi gần nhất — «Lưu và thêm mới» giữ lại để chuyển tiếp (D5a); null = chưa gửi lần nào. */
  private lastWarehouses: { from: unknown; to: unknown } | null = null;
  private contextSubscription?: Subscription;
  private stockSubscription?: Subscription;
  private readonly destroyRef = inject(DestroyRef);

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp: kho, tồn và mã chờ đang giữ là của khách sạn cũ. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Dựng form sáu ô kèm bộ kiểm mang đúng câu của F-12-07 và bộ kiểm cấp hộp khoá nút Lưu. */
  constructor(
    dialogRef: MatDialogRef<StockTransferFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: StockTransferDialogData,
    injector: Injector,
  ) {
    super(injector, StockTransferService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.productApiUrl = this.service.productSearchUrl;
    this.productLabel = data.productLabel ?? null;
    this.intent = new RequestIntent(appSessionStorage, pendingKey(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment));
    // Ô chọn: lỗi mang khoá `server` (control chọn của lõi chỉ hiện `required` / `server`) để giữ ĐÚNG câu của F-12-07; ô số / ghi chú: lỗi mang `messageKey`.
    this.form = this.fb.group({
      productId: [idOrNull(data.productId), [Validators.required, (c: AbstractControl) => this.productRule(c)]],
      quantity: [null, [Validators.required, requiredWithMessage('stock-transfer.err.quantityPositive'), (c: AbstractControl) => this.quantityRule(c)]],
      expectedDate: [{ value: null, disabled: true }],
      fromWarehouseId: [null, [Validators.required, (c: AbstractControl) => this.sourceRule(c)]],
      toWarehouseId: [null, [Validators.required, (c: AbstractControl) => this.targetRule(c)]],
      note: [null, [(c: AbstractControl) => this.noteRule(c)]],
    }, { validators: [() => this.groupRule()] });   // FORM-REQ-NA: luật cấp hộp (ngày hệ thống · đủ kho · tồn đã đọc) chỉ khoá nút Lưu
  }

  /** Dựng nhãn ô, nối đổi sản phẩm / kho ⇒ đọc lại tồn, nạp danh sách sản phẩm ban đầu và ngữ cảnh (ngày hệ thống, kho). */
  ngOnInit() {
    this.initFormWithDto();   // hộp THÊM: chỉ dựng controlOptions (nhãn), không GetById
    this.labelDialogOnlyControls();
    this.form.get('productId')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.loadStock());
    this.form.get('fromWarehouseId')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.fillOnlyTarget();
      this.topNote = null;
      this.revalidate('toWarehouseId');
      this.loadStock();
    });
    this.form.get('toWarehouseId')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => { this.topNote = null; this.loadStock(); });
    const quantity = this.form.get('quantity');
    quantity?.statusChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.relabelQuantityRejection());
    this.productOptions$ = this.service.searchProducts().pipe(map((res) => (this.responseAdapter.payload<StockTransferProductOptionDTO[]>(res) ?? [])));
    this.loadContext();
  }

  /** Huỷ lượt đọc ngữ cảnh / tồn còn đang bay khi đóng hộp. */
  ngOnDestroy() {
    this.contextSubscription?.unsubscribe();
    this.stockSubscription?.unsubscribe();
  }

  /** Nhãn ô (dấu * do LÕI vẽ theo `options.required`, KHÔNG gõ tay trong nhãn). `expectedDate` khoá cứng ⇒ không vẽ ô, chỉ hiện dòng «Ngày ghi sổ». */
  private labelDialogOnlyControls(): void {
    for (const name of ['productId', 'quantity', 'fromWarehouseId', 'toWarehouseId']) {
      const options = this.controlOptions?.[name];
      if (!options) continue;
      options.label = `stock-transfer.form.${name}`;   // dấu * do lõi suy ra từ `Validators.required` trên FormControl (FORM-REQ-04), không gán tay
    }
  }

  /** Có quyền StockTransfer/Create; không thì nút «Chuyển kho» ẩn và hộp nói rõ lý do (R-12-07-31). */
  get canTransfer(): boolean { return this.hasRole(this.data.roleKey?.Create); }

  /** «dd/MM/yyyy» của ngày hệ thống (dòng «Ngày ghi sổ»); chưa có ngày ⇒ rỗng. */
  get postingDateText(): string { return formatDmy(this.systemDate); }

  /** Nạp ngày hệ thống và danh sách kho; mở hộp thì điền sẵn kho nguồn (kho nơi gọi đưa vào, không thì Kho chính) và kho đích khi chỉ có một. `keepSource` = đọc lại sau «Dùng ngày mới» (giữ mọi giá trị đã chọn). */
  loadContext(keepSource = false): void {
    this.contextSubscription?.unsubscribe();
    this.contextState = 'loading';
    this.contextSubscription = takeReady(this.data, () => this.service.formContext()).subscribe({
      next: (res) => {
        const context = this.responseAdapter.mutation(res).ok ? formContextOf(this.responseAdapter.payload<unknown>(res)) : null;
        if (!context) {
          this.contextState = 'failed';
        } else {
          this.contextState = 'ready';
          this.systemDate = context.systemDate;
          this.warehouses = context.warehouses;
          this.enough = enoughWarehouses(context.warehouses);
          const suffix = this.translate.instant('stock-transfer.stoppedSuffix');
          this.sourceOptions = warehouseOptions(context.warehouses, false, suffix);
          this.targetOptions = warehouseOptions(context.warehouses, true, suffix);
          this.form.get('expectedDate')?.setValue(dateOnlyToDate(context.systemDate));
          const target = this.form.get('toWarehouseId');
          if (this.enough) target?.enable({ emitEvent: false });
          else target?.disable({ emitEvent: false });
          this.updateControlOptionsValueByName('toWarehouseId');   // ô chụp `disabled` lúc dựng — dựng lại tuỳ chọn rồi gắn lại nhãn có dấu *
          this.labelDialogOnlyControls();
          const source = this.form.get('fromWarehouseId');
          if (!keepSource && source && !source.value) source.setValue(initialSourceId(context.warehouses, this.data.warehouseId), { emitEvent: false });
          this.fillOnlyTarget();
          this.revalidate('toWarehouseId');
          this.loadStock();
        }
        this.form.updateValueAndValidity();
        this.cdr.markForCheck();
      },
      error: () => { this.contextState = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Chỉ có MỘT kho đích hợp lệ mà ô đang trống / trùng nguồn ⇒ điền sẵn (không đè lựa chọn hợp lệ — R-12-07-6). */
  private fillOnlyTarget(): void {
    const target = this.form.get('toWarehouseId');
    if (!target || target.disabled) return;
    const id = autoTargetId(this.warehouses, this.form.get('fromWarehouseId')?.value, target.value);
    if (id !== null) target.setValue(id, { emitEvent: false });
  }

  /** Đọc tồn hai kho cho cặp đang chọn (huỷ lượt cũ). Chưa chọn sản phẩm ⇒ xoá tồn. Trong lúc đọc, `stock` = null nên nút Lưu khoá; số cũ chỉ còn để hiển thị. */
  loadStock(): void {
    this.stockSubscription?.unsubscribe();
    this.previousStock = this.shownStock;
    this.stock = null;
    this.stockFailed = false;
    const productId = idOrNull(this.form.get('productId')?.value);
    if (productId === null) {
      this.previousStock = null;
      this.afterStockChange();
      return;
    }
    const fromId = idOrNull(this.form.get('fromWarehouseId')?.value);
    const toId = idOrNull(this.form.get('toWarehouseId')?.value);
    this.afterStockChange();
    this.stockSubscription = this.service.stock(productId, fromId, toId).subscribe({
      next: (res) => {
        this.stock = this.responseAdapter.mutation(res).ok ? stockOf(this.responseAdapter.payload<unknown>(res)) : null;
        this.previousStock = null;
        this.stockFailed = this.stock === null;
        this.afterStockChange();
      },
      error: () => { this.previousStock = null; this.stockFailed = true; this.afterStockChange(); },
    });
  }

  /** Sau khi tồn đổi: kiểm lại ô Số lượng (thiếu hàng hiện ngay dưới ô) và cả form rồi vẽ lại. */
  private afterStockChange(): void {
    const quantity = this.form.get('quantity');
    if (quantity && isInsufficient(quantity.value, this.stock?.fromStock)) quantity.markAsTouched();
    this.revalidate('quantity');
    this.form.updateValueAndValidity();
    this.cdr.markForCheck();
  }

  /** Chạy lại bộ kiểm của một ô sau khi dữ liệu ngoài ô đổi (tồn, kho nguồn). */
  private revalidate(name: string): void {
    this.form.get(name)?.updateValueAndValidity({ emitEvent: false });
    if (name === 'quantity') this.relabelQuantityRejection();
  }

  /** Đổi khoá câu lỗi thành lỗi `server` (control chọn của lõi hiện chữ); khoá rỗng ⇒ hợp lệ. */
  private serverRule(key: string): ValidationErrors | null {
    return key ? { server: this.translate.instant(key) } : null;
  }

  /** Ô Sản phẩm bắt buộc (R-12-07-4). */
  private productRule(control: AbstractControl): ValidationErrors | null {
    // Ô sản phẩm gắn `[fieldControl]` của lõi ⇒ lỗi «bắt buộc» mang câu qua `messageKey` (hiện SAU khi chạm / khi bấm nút chính); dùng khoá `server` thì lõi hiện ngay lúc mở hộp.
    return idOrNull(control.value) === null ? { required: { messageKey: 'stock-transfer.err.productRequired' } } : null;
  }

  /** Ô Kho nguồn bắt buộc (R-12-07-5). */
  private sourceRule(control: AbstractControl): ValidationErrors | null {
    return idOrNull(control.value) === null ? { required: { messageKey: 'stock-transfer.err.sourceRequired' } } : null;
  }

  /** Ô Kho đích bắt buộc và khác kho nguồn (R-12-07-6, -7). */
  private targetRule(control: AbstractControl): ValidationErrors | null {
    const fromId = (control.parent as FormGroup | null)?.get('fromWarehouseId')?.value;
    const key = targetErrorKey(fromId, control.value);
    if (key === 'stock-transfer.err.sameWarehouse') control.markAsTouched();   // trùng kho: báo ngay dưới ô (R-12-07-7)
    return key === 'stock-transfer.err.targetRequired' ? { required: { messageKey: key } } : this.serverRule(key);
  }

  /** Số lượng (R-12-07-8) rồi thiếu hàng (R-12-07-10) — đúng MỘT câu. */
  private quantityRule(control: AbstractControl): ValidationErrors | null {
    const key = quantityError(control.value);
    if (key) return { quantity: { messageKey: `stock-transfer.err.${key}` } };
    if (!isInsufficient(control.value, this.stock?.fromStock)) return null;
    return {
      stock: {
        messageKey: 'stock-transfer.err.insufficient',
        params: { stock: sentenceNumber(this.stock?.fromStock), unit: this.stock?.unitName ?? '', quantity: sentenceNumber(control.value) },
      },
    };
  }

  /** Ô số TỪ CHỐI chuỗi gõ (quá 3 chữ số lẻ, quá lớn…): đổi câu chung của lõi sang đúng câu của R-12-07-8 — không làm tròn, không đè lỗi `moneyInput`. */
  private relabelQuantityRejection(): void {
    const rejected = this.form.get('quantity')?.errors?.['moneyInput'] as { messageKey?: string } | undefined;
    const key = quantityMessageOfRejection(rejected?.messageKey);
    if (rejected && key) rejected.messageKey = key;
  }

  /** Ghi chú tối đa 500 ký tự (R-12-07-13). */
  private noteRule(control: AbstractControl): ValidationErrors | null {
    return noteTooLong(control.value) ? { noteLength: { messageKey: 'stock-transfer.err.noteTooLong' } } : null;
  }

  /** Khoá nút Lưu khi chưa có ngày hệ thống, chưa đủ kho hoặc chưa biết tồn kho nguồn. */
  private groupRule(): ValidationErrors | null {
    return transferBlocked(this.systemDate, this.enough, this.stock?.fromStock ?? null) ? { blocked: true } : null;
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

  /** Số để VẼ: của cặp đang chọn, đang đọc thì số trước đó. KHÔNG dùng cho luật. */
  get shownStock(): StockTransferStockDTO | null { return this.stock ?? this.previousStock; }

  /** Hậu tố ô Số lượng = tên đơn vị tính (rỗng khi chưa biết). */
  get unitName(): string { return this.shownStock?.unitName ?? ''; }

  /** Số ký tự ghi chú đang gõ. */
  get noteLength(): number { return (this.form.get('note')?.value ?? '').length; }

  /** Dải chỉ đọc hai cột «Tồn hiện tại → Tồn sau chuyển» của kho nguồn và kho đích (R-12-07-23). */
  get stockInfo(): CtInfoOption[] {
    const quantity = this.form.get('quantity')?.value;
    const shown = this.shownStock;
    const rows = [
      this.stockOption('fromWarehouseId', 'stock-transfer.fromWarehouseName', shown?.fromStock, quantity, -1),
      this.stockOption('toWarehouseId', 'stock-transfer.toWarehouseName', shown?.toStock, quantity, 1),
    ];
    return this.stock === null && shown !== null ? rows.map((r) => ({ ...r, valueClass: 'g-text--muted' })) : rows;
  }

  /** Một cột của dải tồn: tên kho đang chọn + tồn hiện tại → tồn sau chuyển. */
  private stockOption(controlName: string, fallbackLabel: string, current: number | null | undefined, quantity: unknown, sign: 1 | -1): CtInfoOption {
    const id = idOrNull(this.form.get(controlName)?.value);
    const name = this.warehouses.find((w) => w.id === id)?.name ?? this.translate.instant(fallbackLabel);
    const format = (n: number | null | undefined) => (typeof n === 'number' ? formatMoneyVi(n, { maxDecimals: STOCK_TRANSFER_DECIMALS }) : '—');
    return { label: name, isTranslate: false, value: this.translate.instant('stock-transfer.stockLine', { current: format(current), after: format(stockAfter(current, quantity, sign)) }) };
  }

  /**
   * Sau «Lưu và thêm mới» (footer lõi đã đưa form về giá trị lúc mở): GIỮ Kho nguồn · Kho đích vừa dùng, XOÁ Sản phẩm (kể cả sản phẩm điền sẵn từ Tồn kho) · Số lượng · Ghi chú,
   * bỏ ghi chú đầu thân, đặt lại ngày ghi sổ = ngày hệ thống và đọc lại tồn (chưa chọn sản phẩm ⇒ xoá dải tồn). Mã ý định đã khép sau Thành công nên phiếu kế tiếp mang mã mới (R-12-07-19).
   * Không để lại ô nào ở trạng thái đã chạm: footer đã `form.reset`, ở đây chỉ `setValue` không phát sự kiện.
   */
  afterResetForNext(): void {
    this.topNote = null;
    const keep = this.lastWarehouses;
    const options = { emitEvent: false };
    this.form.get('productId')?.setValue(null, options);
    this.form.get('quantity')?.setValue(null, options);
    this.form.get('note')?.setValue(null, options);
    if (keep) {
      this.form.get('fromWarehouseId')?.setValue(keep.from, options);
      this.form.get('toWarehouseId')?.setValue(keep.to, options);
    }
    this.form.get('expectedDate')?.setValue(dateOnlyToDate(this.systemDate), options);
    this.revalidate('toWarehouseId');
    this.loadStock();
  }

  /** «Dùng ngày mới» (ERR-DAY): đọc lại ngày hệ thống và tồn; GIỮ mã ý định và mọi giá trị đã nhập. */
  useNewDate(): void {
    this.topNote = null;
    this.loadContext(true);
  }

  /**
   * Lưu CHUẨN của hộp cho `g-dialog-footer`. Thành công ⇒ trả phong bì kèm câu toast có đối tượng; kết quả cũ trùng nội dung ⇒ câu «đã ghi ở lần gửi trước», khác nội dung ⇒ giữ hộp kèm cảnh báo;
   * lỗi gắn ô ⇒ trả phong bì để footer đặt lên đúng ô; lỗi khác ⇒ `g-note` đầu thân và trả null. Lỗi mạng / HTTP: đặt ghi chú «chưa nhận được kết quả» rồi ném tiếp cho footer bắt (lần chờ được GIỮ để bấm lại không ghi trùng).
   */
  override saveApi = (_isEdit: boolean): any => {
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.send();
  };

  /** Gửi MỘT lệnh POST CreateStockTransfer rồi đọc kết cục: ghi / khép / bỏ lần chờ, đặt ghi chú đầu thân, cập nhật tồn khi ERR-STATE. */
  private async send(): Promise<any> {
    this.topNote = null;
    const raw = this.form.getRawValue() as TransferFormValues;
    this.lastWarehouses = { from: raw.fromWarehouseId, to: raw.toWarehouseId };
    const content = transferFingerprint(raw);
    if (this.intent.needsCheck(content)) {
      this.topNote = { tone: 'warn', text: this.translate.instant('stock-transfer.checkLedger'), useNewDate: false };
      this.cdr.markForCheck();
      return null;
    }
    const { requestId, ownRepeat } = this.intent.next(content);
    const payload = buildTransferPayload(raw, this.systemDate, this.stock?.fromStock ?? null, requestId);
    let res: ApiResponseData<StockTransferSaveResultDTO>;
    try {
      res = await firstValueFrom(this.service.createTransfer(payload));
    } catch (error) {
      // Thông báo góc màn tự tắt; dòng này ở lại trong hộp để biết bấm lại không ghi trùng (mã của lần chờ còn giữ).
      this.topNote = { tone: 'warn', text: this.translate.instant('stock-transfer.resultUnknown'), useNewDate: false };
      this.cdr.markForCheck();
      throw error;
    }
    const outcome = readTransferOutcome(res);
    if (outcome.settled) this.intent.settle(requestId);
    else if (outcome.rejected) this.intent.reject(requestId);
    if (outcome.duplicate) return this.showDuplicate(res, payload, ownRepeat);
    if (outcome.ok) return { ...res, message: this.successText(this.responseAdapter.payload<StockTransferSaveResultDTO>(res)) };
    if (outcome.field) return res;
    this.topNote = noteOfOutcome({ code: outcome.code, message: outcome.message || this.translate.instant('stock-transfer.saveFailed') });
    if (outcome.settled) this.applyChangedStock(outcome.currentSourceStock, payload);
    this.cdr.markForCheck();
    return null;
  }

  /**
   * Kết quả CŨ (ERR-DUP): câu dựng từ PHIẾU máy chủ trả, không từ ô đang nhập. Chắc là chính lần đang làm (`same`) ⇒ báo «đã được ghi ở lần gửi trước» rồi đóng như xong;
   * còn lại (mã lấy từ kho, phiếu ngày khác, khác nội dung, không kèm phiếu) ⇒ GIỮ hộp, cảnh báo và đọc lại tồn (mã đã khép nên lần bấm sau mang mã mới). Không đóng hộp im lặng.
   */
  private showDuplicate(res: any, sent: CreateStockTransferPayload, ownRepeat: boolean): any {
    const result = this.responseAdapter.payload<StockTransferSaveResultDTO>(res);
    const slip = result?.transfer;
    const view = duplicateView(slip, sent, ownRepeat);
    const text: string = this.translate.instant(`stock-transfer.duplicate.${view}`, slip ? {
      ...this.slipParams(slip, result?.unitName),
      created: formatDmyHm(slip.createdDate) || '—',
      note: slip.note ? this.translate.instant('stock-transfer.duplicate.note', { text: slip.note }) : '',
    } : {});
    if (view === 'same') return { ...res, message: text };
    this.topNote = { tone: 'warn', text, useNewDate: false };
    this.loadStock();
    this.cdr.markForCheck();
    return null;
  }

  /** ERR-STATE: hiện tồn kho nguồn mới (giữ số lượng đã nhập); máy chủ không kèm số, hoặc đã đổi sản phẩm / kho nguồn trong lúc chờ ⇒ đọc lại cặp đang chọn. */
  private applyChangedStock(current: number | null, sent: CreateStockTransferPayload): void {
    const samePair = sent.productId === idOrNull(this.form.get('productId')?.value) && sent.fromWarehouseId === idOrNull(this.form.get('fromWarehouseId')?.value);
    if (current === null || !this.stock || !samePair) {
      this.loadStock();
      return;
    }
    this.stock = { ...this.stock, fromStock: current };
    this.afterStockChange();
  }

  /** «Đã chuyển 10 chai Bia từ Kho chính sang Quầy bar (phiếu 12)». */
  private successText(result: StockTransferSaveResultDTO | null | undefined): string {
    const t = result?.transfer;
    if (!t) return this.translate.instant('stock-transfer.saved');
    return this.translate.instant('stock-transfer.success', this.slipParams(t, result?.unitName));
  }

  /** Tham số câu nêu một phiếu: số lượng, đơn vị, sản phẩm, hai kho, số phiếu. */
  private slipParams(slip: StockTransferDTO, unitName: string | undefined): Record<string, unknown> {
    return { quantity: sentenceNumber(slip.quantity), unit: unitName ?? '', product: slip.productName, from: slip.fromWarehouseName, to: slip.toWarehouseName, id: slip.id };
  }
}
