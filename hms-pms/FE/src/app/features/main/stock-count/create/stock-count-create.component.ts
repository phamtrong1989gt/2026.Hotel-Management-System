// create/stock-count-create.component.ts — M2 «Hộp lập phiếu» (screens.yaml StockCountCreateForm, form-dialog create, dialog-md; F-12-04 K60, quyền Create).
// Dải chỉ đọc «Ngày đếm [dd/MM/yyyy] (ngày hệ thống)»; Kho* (kho đang Sử dụng, mặc định Kho chính; mở từ màn tồn kho #38 ⇒ kho của bộ lọc + sản phẩm của dòng — R-12-04-8); Lý do* ≤ 400 đếm ký tự.
// RequestId sinh khi mở hộp, giữ khi bấm lại / mất phản hồi (R-12-04-38). Thành công: đóng M2 với phiếu vừa lập ⇒ màn danh sách mở M3. KHÔNG «Lập và thêm mới».
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { STOCK_COUNT_REASON_MAX, StockCountPrefill, StockCountSaveResultDTO, StockCountWarehouseDTO } from '../stock-count.model';
import { StockCountService } from '../stock-count.service';
import { StockCountWriteBase } from '../stock-count.write-base';
import { dateOnly, defaultWarehouseId, formatDmy, idOrNull, reasonIssue, trimmed } from '../stock-count.util';

export interface StockCountCreateData { modulePrefix: string; roleKey: any; moduleName?: string; prefill?: StockCountPrefill | null }

@Component({
  selector: 'app-stock-count-create',
  templateUrl: './stock-count-create.component.html',
  imports: [SharedModule],
  providers: [StockCountService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockCountCreateComponent extends StockCountWriteBase implements OnInit, OnDestroy {
  contextState: 'loading' | 'ready' | 'failed' = 'loading';
  systemDate: string | null = null;
  warehouseOptions: { id: number; name: string }[] = [];
  readonly reasonMax = STOCK_COUNT_REASON_MAX;

  private readonly intent: RequestIntent;
  private contextSubscription?: Subscription;

  /** Gắn dịch vụ Kiểm kê, dựng form và bộ giữ RequestId của hộp. */
  constructor(
    dialogRef: MatDialogRef<StockCountCreateComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: StockCountCreateData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent('create');
    this.form = this.fb.group({
      warehouseId: [null, [Validators.required, (c: AbstractControl) => this.warehouseRule(c)]],
      reason: ['', [Validators.required, (c: AbstractControl) => this.reasonRule(c)]],
    });
  }

  /** Dựng nhãn ô và nạp ngữ cảnh (ngày hệ thống, kho). */
  ngOnInit(): void {
    this.initFormWithDto();
    const warehouse = this.controlOptions?.['warehouseId'];
    if (warehouse) warehouse.label = 'stock-count.form.warehouseId';   // dấu * do lõi suy ra từ `Validators.required` trên FormControl (FORM-REQ-04)
    const reason = this.controlOptions?.['reason'];
    if (reason) reason.label = 'stock-count.form.reason';
    this.loadContext();
  }

  /** Huỷ lượt đọc ngữ cảnh khi đóng hộp. */
  ngOnDestroy(): void {
    this.contextSubscription?.unsubscribe();
  }

  /** Nạp ngày hệ thống + kho; điền sẵn kho (kho của bộ lọc #38 nếu còn dùng, không thì Kho chính). */
  loadContext(): void {
    this.contextSubscription?.unsubscribe();
    this.contextState = 'loading';
    const turn = this.turn;
    this.contextSubscription = this.service.formContext().subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const ok = this.responseAdapter.mutation(res).ok;
        const context = ok ? this.responseAdapter.payload<{ systemDate: string | null; warehouses: StockCountWarehouseDTO[] }>(res) : null;
        if (!context || !Array.isArray(context.warehouses)) {
          this.contextState = 'failed';
        } else {
          this.systemDate = dateOnly(context.systemDate);
          this.warehouseOptions = context.warehouses.filter((w) => w.isActive).map((w) => ({ id: w.id, name: w.name }));
          const control = this.form.get('warehouseId');
          if (control && control.value === null) control.setValue(defaultWarehouseId(context.warehouses, this.data.prefill?.warehouseId ?? null));
          this.contextState = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.contextState = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Dải «Ngày đếm [dd/MM/yyyy] (ngày hệ thống)». */
  get countDateText(): string { return formatDmy(this.systemDate); }

  /** Số ký tự lý do (sau cắt). */
  get reasonLength(): number { return trimmed(this.form.get('reason')?.value).length; }

  /** Lập phiếu khoá THEO TRẠNG THÁI (không theo lỗi ô): chưa nạp xong ngữ cảnh, chưa có ngày hệ thống, đang xử lý, phiếu cần «Tải lại» (R-12-04-3, 9). Ô sai thì nút vẫn bấm được ⇒ `save()` hiện lỗi + nhảy tới ô lỗi đầu. */
  get blocked(): boolean { return this.busy || this.contextState !== 'ready' || !this.systemDate || this.reloadable; }

  /** Đủ điều kiện gửi: không bị khoá theo trạng thái và form hợp lệ (R-12-04-3, 5). */
  get canSave(): boolean { return !this.blocked && this.form.valid; }

  /** Kho bắt buộc (R-12-04-3) — câu khớp máy chủ. */
  private warehouseRule(control: AbstractControl): ValidationErrors | null {
    return idOrNull(control.value) === null ? { required: { messageKey: 'stock-count.err.warehouseRequired' } } : null;
  }

  /** Lý do 1…400 sau cắt (R-12-04-5). */
  private reasonRule(control: AbstractControl): ValidationErrors | null {
    const issue = reasonIssue(control.value);
    return issue ? { [issue]: { messageKey: `stock-count.err.reason.${issue}` } } : null;
  }

  /** Gửi K60. */
  async save(): Promise<void> {
    if (this.blocked) return;
    if (!this.form.valid) { await this.revealErrors(); return; }
    const raw = this.form.getRawValue();
    const draft = { warehouseId: idOrNull(raw.warehouseId), reason: trimmed(raw.reason), productId: this.data.prefill?.productId ?? null, expectedDate: this.systemDate };
    const result = await this.submit<StockCountSaveResultDTO>(this.intent, draft, (requestId) => this.service.createCount({ ...draft, requestId }), (saved) => !!saved?.id);
    if (!result.done) return;
    this.gSnack.success({ title: this.translate.instant('stock-count.created', { id: result.saved?.id ?? '' }) });
    this.close(result.saved ?? true);
  }
}
