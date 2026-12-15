// parts/e-invoice-over-limit-box.component.ts — HỘP «HOÁ ĐƠN VƯỢT TRẦN» (F-09-01 R-09-01-10, SRS M10; MatDialog `dialog-lg` (đủ rộng để ba nút nằm MỘT hàng), hộp tự dựng vì có BA nút): «Bật gộp dòng» (chỉ khi gộp đang tắt) · «Tách thành k hoá đơn nháp» · «Huỷ».
// Mở CHỒNG lên hộp lập nháp. Nút chính = cách xử lý nên làm trước: «Bật gộp dòng» nếu còn bật được, không thì «Tách» [AI-PROPOSED — SRS không nêu nút chính]. Presentational: nhận số liệu, trả lựa chọn qua `dialogRef.close(choice)`.
// Số dòng / số đơn lấy từ dựng thử (PrepareDraft); trần (100 dòng / 20 đơn) lấy từ GetContext của màn danh sách (`maxLines` / `maxOrders`); vắng trần ⇒ câu không nêu số trần.
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';

export type OverLimitChoice = 'merge' | 'split' | 'cancel';
export interface OverLimitData {
  lines: number; orders: number; groups: number;
  /** Trần một hoá đơn (GetContext.MaxLinesPerInvoice / MaxOrdersPerInvoice); null ⇒ không biết. */
  maxLines: number | null; maxOrders: number | null;
  /** Gộp dòng đang tắt ⇒ còn nút «Bật gộp dòng». */
  canMerge: boolean;
}

@Component({
  selector: 'app-e-invoice-over-limit-box',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './e-invoice-over-limit-box.component.html',
})
export class EInvoiceOverLimitBoxComponent {
  private readonly dialogRef = inject<MatDialogRef<EInvoiceOverLimitBoxComponent, OverLimitChoice>>(MatDialogRef);
  readonly data = inject<OverLimitData>(MAT_DIALOG_DATA);
  /** Đóng hộp và trả lựa chọn cho hộp lập. */
  choose(choice: OverLimitChoice): void { this.dialogRef.close(choice); }
}
