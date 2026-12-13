// parts/shift-activity-block.component.ts — khối «Trong ca» của «Ca của tôi» (bản mẫu dev duyệt 2026-12-11): một hàng đầu (số khoản · Nộp két / Chi tiền mặt) và bảng khoản của ca (F-10-08: chủ ca được xem khoản của chính ca).
// Cột trái của trang (cột phải là «Tiền trong ca»). Nhiều khoản ⇒ bảng cuộn trong khung, đầu cột đứng yên. KHÔNG có dòng tổng ở chân bảng. Thuần Input / Output; ca chờ duyệt ⇒ `readOnly` (ẩn mọi nút).
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { formatMoneyVi } from '@core/utils/money.util';
import type { ShiftCashMovementDTO } from '../../shift-cash-movement/shift-cash-movement.model';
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
  readonly movements = input<ShiftCashMovementDTO[]>([]);
  readonly readOnly = input(false);
  /** Quyền ShiftCashMovement/Add. */
  readonly canAdd = input(true);
  /** Quyền ShiftCashMovement/Void. */
  readonly canVoid = input(true);
  /** Quyền ShiftCashMovement/Index: không có thì không vẽ bảng khoản (bảng trống sẽ đọc thành «chưa ghi khoản nào»). */
  readonly listShown = input(true);
  /** Lượt nạp khoản lỗi ⇒ câu báo + «Thử lại» thay cho bảng. */
  readonly listFailed = input(false);
  /** Tổng số khoản của ca (máy chủ); lớn hơn số dòng nhận được ⇒ ghi rõ đang hiện bao nhiêu. */
  readonly total = input(0);

  readonly drop = output<void>();
  readonly payout = output<void>();
  readonly voidMovement = output<ShiftCashMovementDTO>();
  readonly retry = output<void>();

  /** Ngày hệ thống + giờ trong ngày của giờ ghi (decisions #43). */
  readonly at = systemAt;

  readonly count = computed(() => Math.max(this.total(), this.movements().length));
  /** Có khoản ghi / huỷ sau lần đếm đầu ⇒ cột giờ rộng thêm cho dấu cảnh báo. */
  private readonly timeWidth = computed(() => {
    const marked = this.movements().some((m) => m.writtenAfterFirstCount || m.voidedAfterFirstCount);
    return `${150 + (marked ? 24 : 0)}px`;   // dd/MM/yyyy HH:mm
  });
  readonly columns = computed<SimpleTableColumn<ShiftCashMovementDTO>[]>(() => [
    { key: 'time', label: 'shift.movement.createdDate', width: this.timeWidth() },
    { key: 'type', label: 'shift.movement.type', width: '90px' },
    { key: 'reason', label: 'shift.movement.content' },
    { key: 'amount', label: 'shift.movement.amount', align: 'end', width: '110px' },
    { key: 'approvalStatus', label: 'shift.movement.state', hideLabel: true, width: '44px' },
    { key: 'action', label: 'base.action', hideLabel: true, width: '44px' },
  ]);

  /** Dòng này huỷ được: có quyền, ca đang mở, khoản chưa huỷ và không bị từ chối (luật dùng chung với màn Nộp két / chi). */
  voidable(row: ShiftCashMovementDTO): boolean { return !this.readOnly() && this.canVoid() && canVoidRow(row); }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn. */
  money(value: number): string { return formatMoneyVi(value, { maxDecimals: 0 }); }
}
