// parts/e-invoice-lines-edit.component.ts — BẢNG ĐIỀU CHỈNH TAY dòng hoá đơn (decisions #39): sửa mọi ô của dòng, thêm dòng, xoá dòng.
// Sửa Số lượng / Đơn giá ⇒ tính lại Trước thuế và Tiền thuế; sửa Trước thuế / Loại thuế ⇒ tính lại Tiền thuế; Tiền thuế gõ đè được (chênh làm tròn). Ô Mã hàng LUÔN hiện (dưới Mô tả) — nhà cung cấp bắt buộc mã hàng mà dòng chưa có mã thì vẫn có chỗ gõ.
// Giữ `originalLineNo` + giao dịch nguồn của dòng để máy chủ ghi nhật ký «cũ → mới» và giữ liên kết nguồn (dòng mới: null / rỗng). Presentational (Input / Output).
// Ghép từ doc-v3: table/simple-table-row-detail (ô nhập trong bảng).
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, input, output } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormBuilder, Validators } from '@angular/forms';
import type { AbstractControl, FormGroup } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { distinctUntilChanged, skip, startWith } from 'rxjs';
import type { ControlOptions } from '@core/models/app.model';
import { AppCommonService } from '@core/services/app.common.service';
import { notBlank } from '@core/utils/field-validators.util';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { EInvoiceLineDTO } from '../e-invoice.model';

/** Phần trăm theo `taxRateType`: 0% · 5% · 8% · 10% · không chịu thuế · không kê khai. */
const RATE = [0, 5, 8, 10, 0, 0];

interface EditRow {
  key: number;
  base: Partial<EInvoiceLineDTO>;
  form: FormGroup;
  options: Record<string, ControlOptions>;
}

const num = (value: unknown): number => Number(value ?? 0) || 0;

@Component({
  selector: 'app-e-invoice-lines-edit',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './e-invoice-lines-edit.component.html',
  styleUrl: './e-invoice-lines-edit.component.scss',
})
export class EInvoiceLinesEditComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly common = inject(AppCommonService);
  private readonly translate = inject(TranslateService);
  private readonly snack = inject(GSnackbarService);
  private readonly destroyRef = inject(DestroyRef);

  /** Dòng lúc bắt đầu điều chỉnh (chỉ đọc một lần). */
  readonly initial = input.required<readonly EInvoiceLineDTO[]>();
  /** Mỗi lần gõ / thêm / xoá: cả danh sách dòng mới. */
  readonly linesChange = output<EInvoiceLineDTO[]>();

  private readonly array = new FormArray<FormGroup>([]);
  rows: EditRow[] = [];
  private seq = 0;

  readonly taxTypes = RATE.map((_, id) => ({ id, name: this.translate.instant(`e-invoice.taxShort.${id}`) }));
  readonly columns: readonly SimpleTableColumn<EditRow>[] = [
    { key: 'lineNo', label: 'e-invoice.lineNo', width: '3rem', muted: true, align: 'end' },
    { key: 'description', label: 'e-invoice.description' },
    { key: 'unit', label: 'e-invoice.colShort.unit', width: '5.5rem' },
    { key: 'quantity', label: 'e-invoice.quantity', width: '6rem' },
    { key: 'unitPrice', label: 'e-invoice.unitPrice', width: '8.5rem' },
    { key: 'amountBeforeTax', label: 'e-invoice.colShort.beforeTax', width: '8.5rem' },
    { key: 'taxRateType', label: 'e-invoice.colShort.taxType', width: '6.5rem' },
    { key: 'taxAmount', label: 'e-invoice.taxAmount', width: '7.5rem' },
    { key: 'remove', label: 'e-invoice.actions', width: '3rem', align: 'center', hideLabel: true },
  ];
  readonly trackRow = (_index: number, row: EditRow): number => row.key;

  /** Dựng một form nhỏ cho mỗi dòng ban đầu và nối ô tính lại tiền. */
  ngOnInit(): void {
    this.rows = this.initial().map((line) => this.buildRow(line));
    for (const row of this.rows) this.array.push(row.form);
    this.array.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.emit());
  }

  /** Dựng form một dòng (mô tả, ĐVT, số lượng, đơn giá, trước thuế, loại thuế, thuế) kèm validator trên ô. */
  private buildRow(line?: EInvoiceLineDTO): EditRow {
    const form = this.fb.group({
      description: [line?.description ?? '', [Validators.required, notBlank, Validators.maxLength(500)]],
      itemCode: [line?.itemCode ?? '', [Validators.maxLength(50)]],
      unit: [line?.unit ?? '', [Validators.required, notBlank, Validators.maxLength(50)]],
      quantity: [line?.quantity ?? 1, [Validators.required]],
      unitPrice: [line?.unitPrice ?? null, [Validators.required]],
      amountBeforeTax: [line?.amountBeforeTax ?? 0, [Validators.required]],
      taxRateType: [line?.taxRateType ?? 2, [Validators.required]],
      taxAmount: [line?.taxAmount ?? 0, [Validators.required]],
    });
    const c = form.controls;
    // Chỉ tính lại khi giá trị THẬT SỰ đổi — ô tiền ghi lại chính giá trị đang có thì số đã ghi ở Folio phải giữ nguyên.
    const onChange = (control: AbstractControl, run: () => void): void => {
      control.valueChanges.pipe(startWith(control.value), distinctUntilChanged(), skip(1)).subscribe(run);
    };
    const retax = (): void => c.taxAmount.setValue(Math.round(num(c.amountBeforeTax.value) * RATE[num(c.taxRateType.value)]! / 100), { emitEvent: false });
    const reprice = (): void => {
      c.amountBeforeTax.setValue(Math.round(num(c.quantity.value) * num(c.unitPrice.value)), { emitEvent: false });
      retax();
    };
    onChange(c.quantity, reprice);
    onChange(c.unitPrice, reprice);
    onChange(c.amountBeforeTax, retax);
    onChange(c.taxRateType, retax);
    const options = this.common.getAllControlOptions(form, 'e-invoice') as Record<string, ControlOptions>;
    for (const option of Object.values(options)) option.label = ''; // tên đã ở tiêu đề cột
    return { key: ++this.seq, base: line ?? { isDiscountLine: false, sourceCount: 0, originalLineNo: null, sourceTransactionIds: [] }, form, options };
  }

  /** Báo dòng hiện tại ra ngoài khi người dùng sửa. */
  private emit(): void {
    this.linesChange.emit(this.rows.map((row, i) => {
      const v = row.form.getRawValue();
      return {
        ...(row.base as EInvoiceLineDTO), originalLineNo: row.base.originalLineNo !== undefined ? row.base.originalLineNo : row.base.lineNo ?? null,
        lineNo: i + 1, description: v.description, itemCode: v.itemCode || null, unit: v.unit, quantity: num(v.quantity), unitPrice: num(v.unitPrice),
        amountBeforeTax: num(v.amountBeforeTax), taxRateType: num(v.taxRateType), taxAmount: num(v.taxAmount),
      };
    }));
  }

  /** Số thứ tự hiển thị của dòng (tính theo vị trí). */
  lineNo(row: EditRow): number { return this.rows.indexOf(row) + 1; }

  /** Thêm một dòng trống (dòng mới không có giao dịch nguồn riêng). */
  add(): void {
    const row = this.buildRow();
    this.rows = [...this.rows, row];
    this.array.push(row.form);
  }

  /** Xoá một dòng, luôn giữ ít nhất một dòng. */
  remove(row: EditRow): void {
    if (this.rows.length === 1) { this.snack.warn({ title: this.translate.instant('e-invoice.detail.lastLine') }); return; }
    const index = this.rows.indexOf(row);
    this.rows = this.rows.filter((r) => r !== row);
    this.array.removeAt(index);
  }

  /** Số dòng còn lỗi (đã chạm) — câu lỗi để dưới bảng vì ô hẹp. */
  get invalidLines(): string { return this.rows.filter((r) => r.form.invalid && r.form.touched).map((r) => this.lineNo(r)).join(', '); }

  /** Hộp cha gọi khi bấm «Xong» / «Lưu nháp». */
  validate(): boolean {
    this.array.markAllAsTouched();
    return this.array.valid;
  }
}
