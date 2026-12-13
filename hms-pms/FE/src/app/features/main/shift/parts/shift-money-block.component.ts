// parts/shift-money-block.component.ts — khối «Tiền trong ca» của «Ca của tôi» (dev 2026-12-11: LUÔN hiện, cột bên phải): phép tính tiền mặt phải có trong két của ca đang mở và nút Sửa tiền đầu ca (F-10-01 M5).
// Bảng phép tính là `app-shift-calc-ladder` — DÙNG CHUNG với hộp «Đóng ca» (decisions #52): bấm dòng thu / hoàn / nộp két / chi để xem các dòng cấu thành (`detail`); tiền đầu ca và số phải có trong két không có chi tiết; số 0 không có gì để xem.
// Số đến từ phiếu máy chủ (`sheet`, quyền Close). Không được đọc phiếu (thiếu quyền Đóng, ca chờ duyệt) ⇒ chỉ dòng Tiền đầu ca. Thuần Input / Output.
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GSkeletonComponent } from '@ui/states';
import type { ShiftCloseSheetDTO, ShiftLineKind } from '../shift.model';
import { ShiftCalcLadderComponent } from './shift-calc-ladder.component';

@Component({
  selector: 'app-shift-money-block',
  standalone: true,
  imports: [SharedModule, GSkeletonComponent, ShiftCalcLadderComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './shift-money-block.component.html',
})
export class ShiftMoneyBlockComponent {
  readonly openingCash = input.required<number>();
  /** Phiếu đọc từ máy chủ; null = chưa có (đang nạp, nạp lỗi hoặc không được đọc). */
  readonly sheet = input<ShiftCloseSheetDTO | null>(null);
  /** Được đọc phiếu (quyền Close, ca đang mở) ⇒ lúc chờ vẽ khung chờ thay cho bảng một dòng. */
  readonly sheetExpected = input(false);
  readonly sheetFailed = input(false);
  /** Quyền Shift/Open và ca đang mở. */
  readonly canEditOpening = input(false);

  readonly editOpening = output<void>();
  readonly retry = output<void>();
  /** Bấm một khoản của bảng phép tính: xem các dòng cấu thành. */
  readonly detail = output<ShiftLineKind>();
}
