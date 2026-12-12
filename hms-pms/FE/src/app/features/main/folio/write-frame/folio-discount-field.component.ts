// write-frame/folio-discount-field.component.ts — ô «Chiết khấu» dùng chung mọi hộp ghi có chiết khấu (đợt 1, dev 2026-12-10 «nó là chuẩn chung»; áp màn thật 2026-12-11).
// Form của hộp giữ ba ô: `discountKind` ('percent' | 'amount') · `discountRate` · `discountPrice` (hai ô sau đúng tên gửi máy chủ — máy chủ cấm dùng cả hai, R-08-02-11; đổi kiểu thì xoá số của kiểu kia).
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, booleanAttribute, inject, input, linkedSignal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { ControlOptions } from '@core/models/app.model';

export type DiscountKind = 'percent' | 'amount';

@Component({
  selector: 'app-folio-discount-field',
  templateUrl: './folio-discount-field.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioDiscountFieldComponent implements OnInit {
  /** Ô của form hộp; cần đủ `discountKind` · `discountRate` · `discountPrice`. */
  readonly options = input.required<Record<string, ControlOptions>>();
  /** Cột rộng: nút · kiểu · ô cùng một hàng. */
  readonly inline = input(false, { transform: booleanAttribute });
  /** Đổi giá trị này (đổi dịch vụ, vừa ghi xong) ⇒ thu ô lại, trừ khi đang có số. */
  readonly resetKey = input<string>('');

  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly opened = linkedSignal<string, boolean>({ source: () => this.resetKey(), computation: () => false });
  readonly kinds: { id: DiscountKind; name: string }[] = [
    { id: 'percent', name: this.translate.instant('folio.write.discountField.byPercent') },
    { id: 'amount', name: this.translate.instant('folio.write.discountField.byAmount') },
  ];

  /** Form chứa các ô chiết khấu, lấy qua options của ô «kiểu». */
  private get form() { return this.options()['discountKind'].form; }
  /** Đang giảm theo phần trăm; không thì theo số tiền. */
  get isPercent(): boolean { return this.form.get('discountKind')!.value !== 'amount'; }

  /** Mở khi người ghi bấm, khi đã có số (giao dịch cũ đã giảm) hoặc khi ô đang lỗi. */
  get shown(): boolean {
    return this.opened() || ['discountRate', 'discountPrice'].some((key) => { const c = this.form.get(key)!; return !!Number(c.value) || (c.invalid && c.dirty); });
  }

  /** Người ghi bấm «Thêm chiết khấu»: mở hàng ô nhập. */
  open(): void { this.opened.set(true); }

  /** «Bỏ chiết khấu»: xoá số rồi thu lại. */
  remove(): void {
    this.opened.set(false);
    for (const key of ['discountRate', 'discountPrice']) { const c = this.form.get(key)!; c.setValue(null); c.markAsDirty(); }
  }

  /** Bỏ nhãn ô kiểu và nối luật: đổi kiểu thì xoá số của kiểu kia. */
  ngOnInit(): void {
    this.options()['discountKind'].label = '';
    // Người ghi đổi kiểu thì bỏ số của kiểu kia: chỉ MỘT cách giảm được gửi đi. (Đưa form về giá trị lúc mở không phải người ghi đổi.)
    const kind = this.form.get('discountKind')!;
    kind.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((value) => {
      if (kind.pristine) return;
      this.opened.set(true);
      this.form.get(value === 'amount' ? 'discountRate' : 'discountPrice')!.setValue(null);
    });
  }
}
