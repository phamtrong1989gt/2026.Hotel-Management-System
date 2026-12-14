// resolve/stock-count-resolve.component.ts — F-12-06 M3 «Duyệt phiếu» (K63, quyền Approve) / M4 «Từ chối phiếu» (K64, quyền Reject) — hộp có ghi chú, dialog-md (UI-12-06-2: hộp tự dựng ⇒ đúng nhãn SRS).
// Thứ tự: hậu quả đứng đầu (g-note) · đối tượng (ct-info: Số phiếu · Kho · Ngày đếm · Số dòng cần ghi · Số dòng tồn đã đổi) · ô Ghi chú duyệt* / Lý do từ chối* ≤ 500 đếm ký tự.
// RequestId sinh khi mở hộp, giữ khi bấm lại / mất phản hồi (R-12-06-22). Lỗi ERR-STATE / ERR-DAY / ERR-BUSY: g-note đầu hộp, GIỮ ghi chú (không mất). Duyệt mang tồn hiện tại đã hiện (R-12-06-11).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { STOCK_COUNT_RESOLVE_MAX, StockCountDetailDTO, StockCountExpectedStockPayload, StockCountSaveResultDTO } from '../stock-count.model';
import { StockCountService } from '../stock-count.service';
import { StockCountWriteBase } from '../stock-count.write-base';
import { dateOnly, formatDmy, postPayload, resolveNoteIssue, statePayload, summaryParams, trimmed } from '../stock-count.util';

export type StockCountResolveMode = 'approve' | 'reject';

export interface StockCountResolveData {
  detail: StockCountDetailDTO;
  mode: StockCountResolveMode;
  /** Tồn hiện tại ĐÃ HIỆN của các dòng cần ghi (chỉ Duyệt). */
  items: StockCountExpectedStockPayload[];
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
}

@Component({
  selector: 'app-stock-count-resolve',
  templateUrl: './stock-count-resolve.component.html',
  imports: [SharedModule],
  providers: [StockCountService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockCountResolveComponent extends StockCountWriteBase implements OnInit {
  readonly max = STOCK_COUNT_RESOLVE_MAX;
  facts: CtInfoOption[] = [];
  private readonly intent: RequestIntent;

  /** Gắn dịch vụ Kiểm kê, dựng form và bộ giữ RequestId của hộp. */
  constructor(
    dialogRef: MatDialogRef<StockCountResolveComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: StockCountResolveData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent(`${data.mode}:${data.detail.id}`);
    this.form = this.fb.group({ note: ['', [Validators.required, (c: AbstractControl) => this.noteRule(c)]] });
  }

  /** Dựng nhãn / danh mục đã dịch rồi nạp dữ liệu ban đầu. */
  ngOnInit(): void {
    this.initFormWithDto();
    const options = this.controlOptions?.['note'];
    if (options) options.label = `stock-count.${this.data.mode}.note`;   // dấu * do lõi suy ra từ `Validators.required` trên FormControl (FORM-REQ-04)
    const d = this.data.detail;
    const row = (key: string, value: unknown): CtInfoOption => ({ label: this.translate.instant(`stock-count.${key}`), isTranslate: false, value });
    this.facts = [
      row('id', d.id), row('warehouseName', d.warehouseName), row('countDate', formatDmy(d.countDate)),
      row('pendingLineCount', d.pendingLineCount), row('stockChangedLineCount', d.stockChangedLineCount),
    ];
  }

  /** Chế độ hộp: Duyệt hoặc Từ chối. */
  get mode(): StockCountResolveMode { return this.data.mode; }

  /** Tiêu đề hộp «Phiếu kiểm kê [số] · [Kho]» / tiêu đề Duyệt – Từ chối. */
  get titleText(): string { return this.translate.instant(`stock-count.${this.mode}.title`, { id: this.data.detail.id }); }

  /** Hậu quả đứng đầu (R-12-06-12, 18). */
  get consequence(): string { return this.translate.instant(`stock-count.${this.mode}.consequence`, { date: formatDmy(this.data.detail.systemDate) }); }

  /** Số ký tự ghi chú đã nhập (sau cắt khoảng trắng). */
  get length(): number { return trimmed(this.form.get('note')?.value).length; }

  /** Nút xác nhận khoá THEO TRẠNG THÁI (đang gửi lệnh), không theo lỗi ô: ghi chú trống thì vẫn bấm được ⇒ `save()` hiện lỗi + nhảy tới ô. */
  get blocked(): boolean { return this.busy; }

  /** Đủ điều kiện gửi: không đang gửi và form hợp lệ. */
  get canSave(): boolean { return !this.blocked && this.form.valid; }

  /** Ghi chú bắt buộc 1…500 (R-12-06-7, 17) — câu khớp máy chủ. */
  private noteRule(control: AbstractControl): ValidationErrors | null {
    const issue = resolveNoteIssue(control.value);
    return issue ? { [issue]: { messageKey: `stock-count.err.${this.data?.mode ?? 'approve'}.${issue}` } } : null;
  }

  /** Gửi K63 / K64 (mốc của bản đang mở). */
  async save(): Promise<void> {
    if (this.blocked) return;
    if (!this.form.valid) { await this.revealErrors(); return; }
    const d = this.data.detail;
    const note = trimmed(this.form.get('note')!.value);
    if (this.mode === 'approve') {
      const draft = { ...postPayload(d, dateOnly(d.systemDate), this.data.items, ''), note };
      const result = await this.submit<StockCountSaveResultDTO>(this.intent, draft, (requestId) => this.service.approve({ ...draft, requestId }), (saved) => saved?.id === d.id);
      if (!result.done) return;
      const key = result.saved?.status === 2 ? 'stock-count.approve.done' : 'stock-count.approve.partial';
      this.gSnack.success({ title: this.translate.instant(key, { id: d.id, ...summaryParams(result.saved) }) });
      this.close(result.saved ?? true);
    } else {
      const draft = { ...statePayload(d, ''), expectedDate: dateOnly(d.systemDate), note };
      const result = await this.submit<StockCountSaveResultDTO>(this.intent, draft, (requestId) => this.service.reject({ ...draft, requestId }), (saved) => saved?.id === d.id && saved?.status === 3);
      if (!result.done) return;
      this.gSnack.success({ title: this.translate.instant('stock-count.reject.done', { id: d.id }) });
      this.close(result.saved ?? true);
    }
  }
}
