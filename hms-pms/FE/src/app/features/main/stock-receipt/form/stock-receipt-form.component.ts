// form/stock-receipt-form.component.ts — M2 «Hộp Phiếu nhập kho» (screens.yaml StockReceiptForm, form-dialog create, dialog-xl; F-12-03 «Giao diện»; dev duyệt bản mẫu 2026-12-15: gõ từng dòng · lưu là vào kho · nhà cung cấp gõ tay).
// Ba nhóm: «Thông tin phiếu» (Kho · Nhà cung cấp) → «Hàng nhập» (tìm sản phẩm · SL · Enter thêm một dòng, bảng dòng có «Tồn hiện tại» / «Sau nhập») → «Tuỳ chọn khác» (Ghi chú).
// Ngữ cảnh MỘT lần (GetFormContext: ngày hệ thống + kho + sản phẩm kèm tồn từng kho) nạp TRƯỚC khi mở (`ready`); gõ chữ chỉ lọc CỤC BỘ trên danh sách đó, không gọi máy chủ thêm.
// Mở từ dòng Tồn kho / Sổ biến động: `data.productId` đã là một dòng của bảng (số lượng để trống), `data.warehouseId` điền sẵn ô Kho.
// Validate = CHỈ lõi: bộ kiểm nằm trên từng ô (hàm thuần ở stock-receipt.util), ô «SL nhập» của mọi dòng nằm TRONG form (FormRecord `lines`) nên «Nhập kho» còn ô sai thì lõi đánh dấu và nhảy tới ô đó (`jumpToInvalid`).
// Không tự đưa con trỏ vào ô nào khi mở hộp (chỉ trong xử lý sự kiện Enter / chọn / Thêm dòng).
// RequestId (`RequestIntent` dùng chung): GIỮ NGUYÊN khi bấm lại / gửi lại kể cả đổi nội dung, chừng nào mã còn đang chờ; khép sau Thành công / ERR-DUP / ERR-STATE; bị từ chối RÕ mà chưa lần nào mất kết quả ⇒ bỏ khỏi danh sách chờ.
// Lỗi không gắn ô (ERR-DAY / ERR-BUSY / ERR-INPUT / lỗi theo dòng / lỗi ghi) hiện `g-note` đầu thân kèm đúng câu của máy chủ, GIỮ mọi dòng đã gõ.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Inject, Injector, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormRecord, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable, Subscription, firstValueFrom } from 'rxjs';
import { ControlOptions } from '@core/models/app.model';
import type { ApiResponseData } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { appSessionStorage } from '@core/storage/ns-storage';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { CtAutocompleteComponent } from '@ui/forms/ct-autocomplete/ct-autocomplete.component';
import { SharedModule } from '@ui/shared.module';
import { RequestIntent, pendingKey, readCommandOutcome } from '../../../shared/request-intent.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { takeReady } from '../../../shared/stable-load.util';
import {
  CreateStockReceiptPayload, STOCK_RECEIPT_LINES_MAX, STOCK_RECEIPT_NOTE_MAX, STOCK_RECEIPT_SUPPLIER_MAX, StockReceiptDTO, StockReceiptFormContextDTO, StockReceiptSaveResultDTO,
} from '../stock-receipt.model';
import { StockReceiptService } from '../stock-receipt.service';
import {
  ProductSuggestion, ReceiptLineRow, STOCK_RECEIPT_PENDING_PREFIX, WarehouseOption, buildReceiptPayload, duplicateView, formContextOf, formatDmy, formatDmyHm, idOrNull, initialWarehouseId,
  lineQuantityRule, noteOfOutcome, pickPairError, productSuggestions, quantityMessageOfRejection, receiptFingerprint, receiptWarehouseOptions, sentenceNumber, stockAt, suggestProducts, sumQuantity,
} from '../stock-receipt.util';
import { StockReceiptLinesComponent } from '../parts/stock-receipt-lines.component';

/** Ghi chú đầu thân sau một lệnh bị từ chối / khi sản phẩm điền sẵn không nhập được. */
interface TopNote {
  tone: 'warn' | 'error';
  text: string;
}

/** Dữ liệu mở hộp: sản phẩm / kho điền sẵn khi mở từ dòng Tồn kho; `ready` = lượt nạp ngữ cảnh đã gọi trước khi mở. */
export interface StockReceiptDialogData {
  dto: null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  productId?: number | null;
  warehouseId?: number | null;
  ready?: Observable<ApiResponseData<StockReceiptFormContextDTO>> | null;
}

/** Ô máy chủ gắn `field` mà hộp có ô để đặt lỗi lên (còn lại ⇒ `g-note` đầu thân). */
const PLACEABLE_FIELDS: readonly string[] = ['warehouseid', 'suppliername', 'note'];

@Component({
  selector: 'app-stock-receipt-form',
  templateUrl: './stock-receipt-form.component.html',
  imports: [SharedModule, CtAutocompleteComponent, StockReceiptLinesComponent],
  providers: [StockReceiptService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockReceiptFormComponent extends BaseDialogModuleComponent<StockReceiptDTO, CreateStockReceiptPayload, StockReceiptService> implements OnInit, OnDestroy {
  override moduleName = 'StockReceipt';
  override modulePrefix = 'stock-receipt';

  /** Trạng thái lần nạp ngữ cảnh (ngày hệ thống + kho + sản phẩm). */
  contextState: 'loading' | 'ready' | 'failed' = 'loading';

  /** Ngày hệ thống hộp đã đọc (`yyyy-MM-dd`) — gửi lại làm `expectedDate`; null = chưa có. */
  systemDate: string | null = null;

  warehouseOptions: WarehouseOption[] = [];
  private products: ProductSuggestion[] = [];

  /** Gợi ý chỉ có khi ô tìm đang có chữ — đưa con trỏ vào ô không bung danh sách che bảng. */
  suggestions: ProductSuggestion[] = [];

  /** Các dòng của phiếu (theo thứ tự gõ; dòng mới thêm Ở CUỐI) và ô «SL nhập» của từng dòng, nằm trong form qua `linesForm`. */
  lines: ReceiptLineRow[] = [];
  options: Record<number, ControlOptions> = {};
  readonly linesForm = new FormRecord<FormControl<number | null>>({});

  /** Dòng vừa được cộng thêm số lượng (tô nền) + câu «đã cộng thêm vào dòng sẵn có». */
  highlight: number | null = null;
  notice = '';

  /** Ghi chú đầu thân sau lệnh bị từ chối; null = không. */
  topNote: TopNote | null = null;

  @ViewChild(CtAutocompleteComponent) private picker?: CtAutocompleteComponent;

  /** Mã ý định + các lần chờ của người dùng ở khách sạn đang mở. */
  private readonly intent: RequestIntent;
  private contextSubscription?: Subscription;
  private readonly destroyRef = inject(DestroyRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp: kho, tồn và mã chờ đang giữ là của khách sạn cũ. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Dựng form: Kho (bắt buộc) · Nhà cung cấp · Ghi chú · hai ô của hàng thêm dòng · các ô «SL nhập» của dòng. */
  constructor(
    dialogRef: MatDialogRef<StockReceiptFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: StockReceiptDialogData,
    injector: Injector,
  ) {
    super(injector, StockReceiptService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    dialogRef.addPanelClass('pms-dialog-tall');       // hộp cao hơn mặc định để bảng dòng có chỗ (lớp có sẵn của PMS; nơi mở chỉ truyền cỡ `dialog-xl`)
    this.intent = new RequestIntent(appSessionStorage, pendingKey(STOCK_RECEIPT_PENDING_PREFIX, this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'create'));
    this.form = this.fb.group({
      warehouseId: [null, [Validators.required]],
      supplierName: ['', [Validators.maxLength(STOCK_RECEIPT_SUPPLIER_MAX)]],
      note: ['', [Validators.maxLength(STOCK_RECEIPT_NOTE_MAX)]],
      // Hàng thêm dòng: cả hai trống = không làm gì; có một ô thì ô còn lại bắt buộc (lỗi hiện ở ô «SL nhập» — ô tìm của lõi không vẽ lỗi).
      pickId: [null, [(c: AbstractControl) => this.pickRule('pickId', c)]],
      pickQuantity: [null, [(c: AbstractControl) => this.pickRule('pickQuantity', c)]],
      lines: this.linesForm,
    }, { validators: [() => this.groupRule()] });   // FORM-REQ-NA: luật cấp hộp (đã có ngày hệ thống · đã nạp ngữ cảnh) chỉ khoá nút Lưu
  }

  /** Dựng nhãn ô, nối đổi kho ⇒ tính lại «Tồn hiện tại» và nạp ngữ cảnh. */
  ngOnInit() {
    this.initFormWithDto();   // hộp THÊM: chỉ dựng controlOptions (nhãn), không GetById
    this.form.get('warehouseId')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.refreshStocks());
    this.form.get('pickId')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('pickQuantity')?.updateValueAndValidity({ emitEvent: false }));
    this.form.get('pickQuantity')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('pickId')?.updateValueAndValidity({ emitEvent: false }));
    this.form.get('pickQuantity')?.statusChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.relabelRejection(this.form.get('pickQuantity')));
    this.loadContext();
  }

  /** Huỷ lượt đọc ngữ cảnh còn đang bay khi đóng hộp. */
  ngOnDestroy() {
    this.contextSubscription?.unsubscribe();
  }

  /** Có quyền StockReceipt/Create; không thì nút «Nhập kho» ẩn và hộp nói rõ lý do. */
  get canReceive(): boolean { return this.hasRole(this.data.roleKey?.Create); }

  /** «dd/MM/yyyy» của ngày hệ thống (dòng «Ngày ghi sổ»); chưa có ngày ⇒ rỗng. */
  get postingDateText(): string { return formatDmy(this.systemDate); }

  /** Đơn vị tính của sản phẩm đang chọn ở ô tìm (hậu tố ô «SL nhập» của hàng thêm dòng). */
  get pickedUnit(): string { return this.productOf(idOrNull(this.form.get('pickId')?.value))?.unitName ?? ''; }

  /** Số ký tự ghi chú đang gõ. */
  get noteLength(): number { return (this.form.get('note')?.value ?? '').length; }

  /** Chân trái hộp: «N sản phẩm» / «Chưa có sản phẩm nào». */
  get summary(): string {
    return this.lines.length ? this.translate.instant('stock-receipt.lineSummary', { n: this.lines.length }) : this.translate.instant('stock-receipt.noLines');
  }

  /** Nạp ngữ cảnh (ngày hệ thống, kho, sản phẩm kèm tồn): lần đầu dùng lượt nạp trước của nơi mở hộp, «Thử lại» gọi mới. */
  loadContext(): void {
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
          this.warehouseOptions = receiptWarehouseOptions(context.warehouses);
          this.products = productSuggestions(context.products);
          const warehouse = this.form.get('warehouseId');
          if (warehouse && !warehouse.value) warehouse.setValue(initialWarehouseId(context.warehouses, this.data.warehouseId), { emitEvent: false });
          this.prefillProduct();
          this.refreshStocks();
        }
        this.form.updateValueAndValidity();
        this.cdr.markForCheck();
      },
      error: () => { this.contextState = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Mở từ một dòng Tồn kho / Sổ biến động: sản phẩm đó đã là một dòng của bảng, số lượng để trống (chỉ làm một lần). */
  private prefillProduct(): void {
    const id = idOrNull(this.data.productId);
    if (id === null || this.lines.some((l) => l.productId === id)) return;
    const product = this.productOf(id);
    if (!product) {
      this.topNote = { tone: 'warn', text: this.translate.instant('stock-receipt.prefillMissing') };
      return;
    }
    this.push(this.lineOf(product, null));
  }

  /** Sản phẩm của ngữ cảnh theo số. */
  private productOf(id: number | null): ProductSuggestion | undefined {
    return id === null ? undefined : this.products.find((p) => p.id === id);
  }

  /** Một dòng bảng của sản phẩm ở kho đang chọn. */
  private lineOf(product: ProductSuggestion, quantity: number | null): ReceiptLineRow {
    return {
      productId: product.id, productCode: product.code, productName: product.name, unitName: product.unitName,
      stock: stockAt(product, this.form.get('warehouseId')?.value), quantity,
    };
  }

  /** Đổi kho (hoặc ngữ cảnh về) ⇒ «Tồn hiện tại» của mọi dòng đọc lại theo kho đang chọn. Mảng dòng đổi tham chiếu, ô số lượng giữ nguyên. */
  private refreshStocks(): void {
    const warehouseId = this.form.get('warehouseId')?.value;
    this.lines = this.lines.map((l) => {
      const product = this.productOf(l.productId);
      return product ? { ...l, stock: stockAt(product, warehouseId) } : l;
    });
    this.cdr.markForCheck();
  }

  /** Bộ kiểm của hai ô hàng thêm dòng (`pickPairError`): lỗi mang `messageKey` để ô hiện đúng câu. */
  private pickRule(field: 'pickId' | 'pickQuantity', control: AbstractControl): ValidationErrors | null {
    const parent = control.parent;
    const key = pickPairError(field, parent?.get('pickId')?.value, parent?.get('pickQuantity')?.value);
    return key ? { pick: { messageKey: key } } : null;
  }

  /** Khoá nút Lưu khi chưa nạp xong ngữ cảnh hoặc khách sạn chưa có ngày hệ thống. */
  private groupRule(): ValidationErrors | null {
    return this.contextState === 'ready' && this.systemDate ? null : { blocked: true };
  }

  /** Ô số TỪ CHỐI chuỗi gõ (quá 3 chữ số lẻ, quá lớn…): đổi câu chung của lõi sang đúng câu của số lượng nhập — không làm tròn, không đè lỗi `moneyInput`. */
  private relabelRejection(control: AbstractControl | null): void {
    const rejected = control?.errors?.['moneyInput'] as { messageKey?: string } | undefined;
    const key = quantityMessageOfRejection(rejected?.messageKey);
    if (rejected && key) rejected.messageKey = key;
  }

  // ─── Gõ sản phẩm → số lượng → Enter thêm một dòng ───

  /** Gõ ở ô tìm: gợi ý lọc CỤC BỘ trên danh sách đã nạp (không gọi máy chủ), chưa gõ gì ⇒ rỗng. */
  onSearchTyped(event: Event): void {
    this.suggestions = suggestProducts(this.products, (event.target as HTMLInputElement).value);
  }

  /** Enter ở ô tìm khi chưa trỏ mục nào ⇒ lấy kết quả đầu (gõ «hein» ↵ là chọn được). */
  pickFirst(event: Event): void {
    if (event.defaultPrevented) return;
    const typed = this.picker?.searchText?.trim();
    const first = typed ? this.picker?.filtered[0] : null;
    if (!first) return;
    event.preventDefault();
    this.picker!.onSelected(first.id);
  }

  /** Đã chọn một sản phẩm ở ô tìm ⇒ con trỏ sang ô «SL nhập» (chỉ khi người dùng chọn, không phải lúc mở hộp). */
  onPicked(id: unknown): void {
    if (idOrNull(id) === null) return;
    this.topNote = null;
    setTimeout(() => this.focus('[data-qty] input'));
  }

  /** Enter ở ô «SL nhập» của hàng thêm dòng. */
  addFromEnter(event: Event): void {
    event.preventDefault();
    this.addLine();
  }

  /**
   * Thêm sản phẩm + số lượng đang gõ thành MỘT dòng ở CUỐI bảng; sản phẩm đã có thì CỘNG số lượng vào dòng đó (tô nền + câu «đã cộng thêm»). Hàng trống ⇒ chỉ đưa con trỏ về ô tìm.
   * Thiếu một ô ⇒ lõi hiện lỗi ở ô còn thiếu rồi con trỏ tới ô đó. Trả về true khi đã thêm.
   */
  addLine(): boolean {
    const { pickId, pickQuantity } = this.form.controls;
    this.notice = '';
    this.topNote = null;
    const id = idOrNull(pickId.value);
    const empty = pickQuantity.value === null || pickQuantity.value === undefined || pickQuantity.value === '';
    if (id === null && empty) {
      this.focus('[data-pick] input');
      return false;
    }
    pickId.markAsTouched();
    pickQuantity.markAsTouched();
    if (pickId.invalid || pickQuantity.invalid || id === null) {
      this.focus(pickQuantity.invalid ? '[data-qty] input' : '[data-pick] input');
      this.cdr.markForCheck();
      return false;
    }
    const product = this.productOf(id);
    if (!product) return false;
    const quantity = Number(pickQuantity.value);
    const current = this.linesForm.controls['q' + product.id];
    if (current) {
      current.setValue(sumQuantity(current.value, quantity));
      this.highlight = product.id;
      this.notice = this.translate.instant('stock-receipt.merged', { name: product.name });
    } else if (this.lines.length >= STOCK_RECEIPT_LINES_MAX) {
      this.topNote = { tone: 'warn', text: this.translate.instant('stock-receipt.tooManyLines', { max: STOCK_RECEIPT_LINES_MAX }) };
      return false;
    } else {
      this.push(this.lineOf(product, quantity));
      this.highlight = null;
    }
    this.picker?.clear();
    pickQuantity.setValue(null);
    pickId.markAsUntouched();
    pickQuantity.markAsUntouched();
    this.suggestions = [];
    this.cdr.detectChanges();
    this.focus('[data-pick] input');
    return true;
  }

  /** Bỏ một dòng khỏi phiếu (control số lượng của dòng đi cùng). */
  removeLine(line: ReceiptLineRow): void {
    this.lines = this.lines.filter((l) => l.productId !== line.productId);
    this.linesForm.removeControl('q' + line.productId);
    const rest = { ...this.options };
    delete rest[line.productId];
    this.options = rest;
    this.highlight = null;
    this.notice = '';
    this.topNote = null;
  }

  /** Đưa con trỏ về ô tìm sản phẩm (sau Enter ở ô «SL nhập» của một dòng). */
  focusPicker(): void { this.focus('[data-pick] input'); }

  /** Thêm dòng vào bảng: control «SL nhập» nằm trong `linesForm` (đủ trong form ⇒ lõi kiểm và nhảy tới ô sai). Dòng mới ở CUỐI. */
  private push(line: ReceiptLineRow): void {
    const key = 'q' + line.productId;
    const control = new FormControl<number | null>(line.quantity, lineQuantityRule);
    control.statusChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.relabelRejection(control));
    this.linesForm.addControl(key, control);
    this.options = { ...this.options, [line.productId]: new ControlOptions({ form: this.linesForm, key }) };
    this.lines = [...this.lines, line];
    this.cdr.markForCheck();
  }

  /** Đưa con trỏ vào một ô của hộp — CHỈ gọi từ xử lý sự kiện (Enter / chọn / Thêm dòng), không bao giờ lúc mở hộp. */
  private focus(selector: string): void {
    const input = this.host.nativeElement.querySelector<HTMLInputElement>(selector);
    input?.focus();
    input?.select();
  }

  // ─── Lưu ───

  /**
   * Lưu CHUẨN của hộp cho `g-dialog-footer`. Thành công ⇒ trả phong bì kèm câu toast có đối tượng; kết quả cũ trùng nội dung ⇒ câu «đã ghi ở lần gửi trước», khác nội dung ⇒ giữ hộp kèm cảnh báo;
   * lỗi gắn ô ⇒ trả phong bì để footer đặt lên đúng ô; lỗi khác ⇒ `g-note` đầu thân và trả null (giữ mọi dòng). Lỗi mạng / HTTP: đặt ghi chú «chưa nhận được kết quả» rồi ném tiếp cho footer bắt
   * (lần chờ được GIỮ để bấm lại không ghi trùng).
   */
  override saveApi = (_isEdit: boolean): any => {
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.send();
  };

  /** Gửi MỘT lệnh POST Create rồi đọc kết cục: ghi / khép / bỏ lần chờ, đặt ghi chú đầu thân. */
  private async send(): Promise<any> {
    this.topNote = null;
    // Còn một dòng đang gõ dở (hàng thêm dòng đủ cả hai ô) ⇒ thêm vào trước, không lặng lẽ bỏ.
    if (idOrNull(this.form.get('pickId')?.value) !== null && !this.addLine()) return null;
    if (!this.lines.length) {
      this.topNote = { tone: 'error', text: this.translate.instant('stock-receipt.noLinesError') };
      this.cdr.markForCheck();
      return null;
    }
    const draft = buildReceiptPayload(
      this.form.getRawValue(),
      this.lines.map((l) => ({ productId: l.productId, quantity: this.linesForm.controls['q' + l.productId]?.value })),
      this.systemDate,
      '',
    );
    const content = receiptFingerprint(draft);
    if (this.intent.needsCheck(content)) {
      this.topNote = { tone: 'warn', text: this.translate.instant('stock-receipt.checkLedger') };
      this.cdr.markForCheck();
      return null;
    }
    const { requestId, ownRepeat, sameContent } = this.intent.next(content);
    const payload: CreateStockReceiptPayload = { ...draft, requestId };
    let res: ApiResponseData<StockReceiptSaveResultDTO>;
    try {
      res = await firstValueFrom(this.service.createReceipt(payload));
    } catch (error) {
      // Thông báo góc màn tự tắt; dòng này ở lại trong hộp để biết bấm lại không ghi trùng (mã của lần chờ còn giữ).
      this.topNote = { tone: 'warn', text: this.translate.instant('stock-receipt.resultUnknown') };
      this.cdr.markForCheck();
      throw error;
    }
    const outcome = readCommandOutcome(res);
    if (outcome.settled) this.intent.settle(requestId);
    else if (outcome.rejected) this.intent.reject(requestId);
    // «Đúng lần đang làm» CHỈ khi hộp này đã gửi mã đó VÀ mọi lần gửi dưới mã đó cùng một nội dung (lessons #22): sửa số lượng rồi bấm lại dưới mã cũ ⇒ phiếu đã ghi mang số lượng cũ, KHÔNG đóng im lặng.
    if (outcome.duplicate) return this.showDuplicate(res, payload, ownRepeat && sameContent);
    if (outcome.ok) return { ...res, message: this.successText(this.responseAdapter.payload<StockReceiptSaveResultDTO>(res)) };
    if (outcome.field && PLACEABLE_FIELDS.includes(outcome.field.toLowerCase())) return res;
    this.topNote = noteOfOutcome({ code: outcome.code, message: outcome.message || this.translate.instant('stock-receipt.saveFailed') });
    this.cdr.markForCheck();
    return null;
  }

  /**
   * Kết quả CŨ (ERR-DUP): câu dựng từ PHIẾU máy chủ trả, không từ ô đang nhập. Chắc là chính lần đang làm (`same`) ⇒ báo «đã được ghi ở lần gửi trước» rồi đóng như xong;
   * còn lại ⇒ GIỮ hộp, cảnh báo (mã đã khép nên lần bấm sau mang mã mới). Không đóng hộp im lặng.
   */
  private showDuplicate(res: any, sent: CreateStockReceiptPayload, ownRepeat: boolean): any {
    const receipt = this.responseAdapter.payload<StockReceiptSaveResultDTO>(res)?.receipt;
    const view = duplicateView(receipt, sent, ownRepeat);
    const text: string = this.translate.instant(`stock-receipt.duplicate.${view}`, receipt ? { ...this.receiptParams(receipt), created: formatDmyHm(receipt.createdDate) || '—' } : {});
    if (view === 'same') return { ...res, message: text };
    this.topNote = { tone: 'warn', text };
    this.cdr.markForCheck();
    return null;
  }

  /** «Đã nhập phiếu số 12: 3 sản phẩm vào Kho chính». */
  private successText(result: StockReceiptSaveResultDTO | null | undefined): string {
    const receipt = result?.receipt;
    return receipt ? this.translate.instant('stock-receipt.saved', this.receiptParams(receipt)) : this.translate.instant('stock-receipt.savedShort');
  }

  /** Tham số câu nêu một phiếu: số phiếu, số sản phẩm (kiểu Việt), kho. */
  private receiptParams(receipt: StockReceiptDTO): Record<string, unknown> {
    return { no: sentenceNumber(receipt.id), n: sentenceNumber(receipt.lineCount), warehouse: receipt.warehouseName };
  }
}
