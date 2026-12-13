// parts/shift-close-body.component.ts — THÂN hộp «Đóng ca» (form-dialog, dialog-md; F-10-02 M4), vẽ lại 2026-12-12 theo dev CHỐT: MỘT cột — bảng phép tính (`app-shift-calc-ladder`, dòng chân = tiền mặt phải có trong két)
// → ô «Tiền mặt đếm thực tế» → chênh lệch gõ tới đâu thấy tới đó → cảnh báo vượt ngưỡng → lý do khi lệch → ghi chú gấp. Thay dòng «Tiền mặt phải có trong két: X» cũ bằng bảng phép tính.
// THUẦN Input / Output: form + ô + phiếu + chênh lệch do hộp bọc (`ShiftCloseFormComponent`) đưa vào; phần nạp phiếu, luật kiểm, lưu đều ở hộp bọc — thân này không gọi gì.
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type { FormGroup } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import { GSkeletonComponent } from '@ui/states';
import type { ControlOptions } from '@core/models/app.model';
import { formatMoneyVi } from '@core/utils/money.util';
import type { ShiftCloseSheetDTO, ShiftLineKind } from '../shift.model';
import { ShiftCalcLadderComponent } from './shift-calc-ladder.component';

@Component({
  selector: 'app-shift-close-body',
  standalone: true,
  imports: [SharedModule, GSkeletonComponent, ShiftCalcLadderComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './shift-close-body.component.html',
  styleUrl: './shift-close-body.component.scss',
})
export class ShiftCloseBodyComponent {
  readonly form = input.required<FormGroup>();
  readonly options = input.required<Record<string, ControlOptions>>();
  /** Phiếu đóng ca: đang nạp · đã có · nạp lỗi (hiện «Thử lại»). */
  readonly phase = input<'loading' | 'ready' | 'failed'>('ready');
  readonly sheet = input<ShiftCloseSheetDTO | null>(null);
  /** Số khoản chi chờ xác nhận lúc mở hộp (còn thì chưa đóng được ca). */
  readonly pendingPayoutCount = input(0);
  /** Dải thông báo đầu thân (lỗi / cảnh báo của lượt gửi trước). */
  readonly topNote = input<{ tone: 'warn' | 'error'; text: string } | null>(null);
  /** Chênh lệch của số đang gõ so với phiếu; null khi chưa gõ số hợp lệ. */
  readonly difference = input<number | null>(null);
  /** Số đang gõ lệch quá ngưỡng ⇒ đóng ca phải chờ người thứ hai duyệt. */
  readonly overThreshold = input(false);
  /** Ô «Ghi chú đóng ca» đã mở (mặc định gấp, nút «Thêm ghi chú»). */
  readonly noteOpen = input(false);
  /** Đang gửi lệnh: khoá cả thân. */
  readonly saving = input(false);

  readonly retry = output<void>();
  /** Bấm số ở bảng phép tính: hộp bọc mở hộp Chi tiết đúng thẻ. */
  readonly detail = output<ShiftLineKind>();
  readonly addNote = output<void>();

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Số không dấu của chênh lệch (chữ «Thiếu / Thừa» nói chiều). */
  abs(value: number): string { return this.money(Math.abs(value)); }
}
