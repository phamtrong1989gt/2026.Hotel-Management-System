// parts/folio-discount-field.component.ts — «CHIẾT KHẤU» chuẩn chung (dev 2026-12-10, dòng 55): THU GỌN thành một nút «Thêm chiết khấu»; mở ra là một hàng «Theo % · Số tiền» + MỘT ô nhập; CHÍNH nút đó đổi thành «Bỏ chiết khấu» để bỏ và thu lại (dòng 58).
// Form của hộp giữ ba ô: `discountKind` ('percent' | 'amount') · `discountRate` · `discountPrice` (hai ô sau đúng tên gửi máy chủ; máy chủ vốn cấm dùng cả hai — R-08-02-11).
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, booleanAttribute, inject, input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { ControlOptions } from '@core/models/app.model';

export type DiscountKind = 'percent' | 'amount';

@Component({
  selector: 'app-folio-discount-field',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-discount-field.component.html',
})
export class FolioDiscountFieldComponent implements OnInit {
  /** Ô của form hộp; cần đủ `discountKind` · `discountRate` · `discountPrice`. */
  readonly options = input.required<Record<string, ControlOptions>>();
  /** Cột rộng: nút · kiểu · ô cùng một hàng (dòng 59). */
  readonly inline = input(false, { transform: booleanAttribute });

  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  private opened = false;
  readonly kinds: { id: DiscountKind; name: string }[] = [
    { id: 'percent', name: this.translate.instant('folio.write.discountField.byPercent') },
    { id: 'amount', name: this.translate.instant('folio.write.discountField.byAmount') },
  ];

  private get form() { return this.options()['discountKind'].form; }
  get isPercent(): boolean { return this.form.get('discountKind')!.value !== 'amount'; }

  /** Mở khi người ghi bấm, khi đã có số hoặc khi ô đang lỗi. */
  get shown(): boolean {
    return this.opened || ['discountRate', 'discountPrice'].some((key) => { const c = this.form.get(key)!; return !!Number(c.value) || (c.invalid && c.dirty); });
  }

  open(): void { this.opened = true; }

  /** «Bỏ chiết khấu»: xoá số rồi thu lại. */
  remove(): void {
    this.opened = false;
    for (const key of ['discountRate', 'discountPrice']) { const c = this.form.get(key)!; c.setValue(null); c.markAsDirty(); }
  }

  ngOnInit(): void {
    this.options()['discountKind'].label = '';
    // Đổi kiểu thì bỏ số của kiểu kia: chỉ MỘT cách giảm được gửi đi.
    this.form.get('discountKind')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((kind) => { this.opened = true; this.form.get(kind === 'amount' ? 'discountRate' : 'discountPrice')!.setValue(null); });
  }
}
