// shared/hold-height.directive.ts — GIỮ NGUYÊN CHIỀU CAO một khối trong lúc chờ lượt đọc mới (dev 2026-12-28: bấm «Xem» ở màn báo cáo thì thẻ co lại rồi nở ra).
//
// VÌ SAO: bấm «Xem» thì số cũ phải biến mất ngay (không để đọc nhầm số của bộ lọc trước), khung xương thế vào lại thấp / cao hơn bảng thật ⇒ cả màn giật hai lần.
// CÁCH DÙNG: đặt trên khối bọc nội dung đổi theo lượt đọc, điều kiện GIỐNG điều kiện vẽ khung xương bên trong:
//   <div class="g-card__body g-stack g-stack--sm" [pmsHoldHeight]="waiting"> … </div>
// Đo ở `ngOnChanges` là đúng lúc: Angular chạy nó TRƯỚC khi vẽ lại các khối @if bên trong, nên chiều cao đo được là của nội dung cũ.
// Kiểu dáng lúc giữ (khung xương cắt theo khối, phân trang nằm đáy) ở `styles.scss` — `.pms-hold-height`.

import { Directive, ElementRef, Input, OnChanges, SimpleChanges, inject } from '@angular/core';

@Directive({
  selector: '[pmsHoldHeight]',
  standalone: true,
  host: { '[style.height.px]': 'height', '[class.pms-hold-height]': 'height !== null' },
})
export class HoldHeightDirective implements OnChanges {
  /** Đang chờ lượt đọc mới ⇒ giữ chiều cao đang có; hết chờ ⇒ trả về chiều cao tự nhiên. */
  @Input({ required: true }) pmsHoldHeight = false;

  /** Chiều cao đang giữ (px); `null` = không giữ. */
  protected height: number | null = null;

  private readonly box = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  /** Đo và giữ khi bắt đầu chờ. Khối vừa dựng đã ở trạng thái chờ thì chưa có gì để giữ. */
  ngOnChanges(changes: SimpleChanges): void {
    const first = changes['pmsHoldHeight']?.firstChange ?? false;
    this.height = this.pmsHoldHeight && !first ? this.box.getBoundingClientRect().height || null : null;
  }
}
