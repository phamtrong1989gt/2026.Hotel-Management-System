// parts/shift-activity-block.component.ts — khối «Trong ca» của «Ca của tôi»: một hàng đầu (số khoản · Nộp quỹ / Chi tiền mặt) và bảng khoản của ca (F-10-08: chủ ca được xem khoản của chính ca).
// Cột trái của trang (cột phải là «Tiền trong ca»). Nhiều khoản ⇒ bảng cuộn trong khung, đầu cột đứng yên. KHÔNG có dòng tổng ở chân bảng. Thuần Input / Output; ca chờ duyệt ⇒ `readOnly` (ẩn mọi nút ghi).
// Chữ trạng thái chỉ hiện khi BẤT THƯỜNG (đã huỷ · chờ xác nhận · đã xác nhận · bị từ chối); khoản đã huỷ / bị từ chối gạch số tiền; bấm dòng ⇒ xem chi tiết (dev chốt 2026-12-13).
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { formatMoneyVi } from '@core/utils/money.util';
import type { ShiftCashMovementItemDTO } from '../../shift-cash-movement/shift-cash-movement.model';
import { canVoid as canVoidRow } from '../../shift-cash-movement/shift-cash-movement.util';
import { systemAt } from '../shift.util';

@Component({
  selector: 'app-shift-activity-block',
  standalone: true,
  imports: [SharedModule, DatePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './shift-activity-block.component.html',
  styleUrl: './shift-activity-block.component.scss',
})
export class ShiftActivityBlockComponent {
  readonly movements = input<ShiftCashMovementItemDTO[]>([]);
  readonly readOnly = input(false);
  /** Quyền ShiftCashMovement/Add. */
  readonly canAdd = input(true);
  /** Quyền ShiftCashMovement/Void. */
  readonly canVoid = input(true);
  /** Quyền ShiftCashMovement/Detail: bấm dòng xem khoản. */
  readonly canView = input(true);
  /** Quyền ShiftCashMovement/Index: không có thì không vẽ bảng khoản (bảng trống sẽ đọc thành «chưa ghi khoản nào»). */
  readonly listShown = input(true);
  /** Lượt nạp khoản lỗi ⇒ câu báo + «Thử lại» thay cho bảng. */
  readonly listFailed = input(false);
  /** Tổng số khoản của ca (máy chủ); lớn hơn số dòng nhận được ⇒ ghi rõ đang hiện bao nhiêu. */
  readonly total = input(0);

  readonly drop = output<void>();
  readonly payout = output<void>();
  readonly voidMovement = output<ShiftCashMovementItemDTO>();
  readonly viewMovement = output<ShiftCashMovementItemDTO>();
  readonly retry = output<void>();

  /** Ngày hệ thống + giờ trong ngày của giờ ghi (decisions #43). */
  readonly at = systemAt;

  readonly count = computed(() => Math.max(this.total(), this.movements().length));
  readonly columns: SimpleTableColumn<ShiftCashMovementItemDTO>[] = [
    { key: 'time', label: 'shift.movement.createdDate', width: '104px' },   // giờ trên, dd/MM/yyyy dưới
    { key: 'reason', label: 'shift.movement.content' },
    { key: 'amount', label: 'shift.movement.amount', align: 'end', width: '104px' },
    { key: 'action', label: 'base.action', width: '96px', align: 'end' },
  ];

  /** Dòng này huỷ được: có quyền, ca đang mở, khoản chưa huỷ và không bị từ chối (cùng luật với máy chủ). */
  voidable(row: ShiftCashMovementItemDTO): boolean { return !this.readOnly() && this.canVoid() && canVoidRow(row); }

  /** Khoản không còn trừ vào tiền trong két (đã huỷ hoặc bị từ chối) ⇒ gạch số tiền. */
  struck(row: ShiftCashMovementItemDTO): boolean { return row.isVoided || row.approvalStatus === 2; }

  /** Bấm «Huỷ» trên dòng: không để lượt bấm nổi lên thành «xem chi tiết». */
  askVoid(event: Event, row: ShiftCashMovementItemDTO): void {
    event.stopPropagation();
    this.voidMovement.emit(row);
  }

  /** Bấm một dòng (hoặc nút mũi tên trong dòng). */
  openRow(row: ShiftCashMovementItemDTO): void {
    if (this.canView()) this.viewMovement.emit(row);
  }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn. */
  money(value: number): string { return formatMoneyVi(value, { maxDecimals: 0 }); }
}
