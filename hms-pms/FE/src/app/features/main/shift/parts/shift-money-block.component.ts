// parts/shift-money-block.component.ts — khối «Tiền trong ca» của «Ca của tôi» (dev 2026-12-11: LUÔN hiện, cột bên phải): phép tính tiền mặt phải có trong két của ca đang mở và nút Sửa tiền đầu ca (F-10-01 M5).
// Dev 2026-12-12: bấm vào số tiền của thu / hoàn / nộp két / chi để xem các dòng cấu thành (`detail`); tiền đầu ca và số phải có trong két không có chi tiết; số 0 không có gì để xem.
// Số đến từ phiếu máy chủ (`sheet`, quyền Close). Không được đọc phiếu (thiếu quyền Đóng, ca chờ duyệt) ⇒ chỉ dòng Tiền đầu ca. Thuần Input / Output.
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GSkeletonComponent } from '@ui/states';
import type { SimpleTableColumn } from '@ui/simple-table';
import { formatMoneyVi } from '@core/utils/money.util';
import { SHIFT_LINE_KIND, ShiftCloseSheetDTO, ShiftLineKind } from '../shift.model';

export interface ShiftCalcRow {
  label: string;
  sign: '' | '+' | '−';
  amount: number;
  /** Loại khoản có chi tiết (thu / hoàn / nộp két / chi); vắng ⇒ dòng không bấm được. */
  kind?: ShiftLineKind;
}

@Component({
  selector: 'app-shift-money-block',
  standalone: true,
  imports: [SharedModule, GSkeletonComponent],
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
  /** Bấm số tiền của một khoản: xem các dòng cấu thành. */
  readonly detail = output<ShiftLineKind>();

  readonly columns: SimpleTableColumn[] = [
    { key: 'label', label: 'shift.calc.title' },
    { key: 'amount', label: 'shift.movement.amount', align: 'end', width: '120px' },
  ];

  readonly rows = computed<ShiftCalcRow[]>(() => {
    const s = this.sheet();
    if (!s) return [{ label: 'shift.diff.openingCash', sign: '', amount: this.openingCash() }];
    return [
      { label: 'shift.diff.openingCash', sign: '', amount: s.openingCash },
      { label: 'shift.calc.cashIn', sign: '+', amount: s.totalCashIn, kind: SHIFT_LINE_KIND.Receipt },
      { label: 'shift.calc.cashOut', sign: '−', amount: s.totalCashOut, kind: SHIFT_LINE_KIND.Refund },
      { label: 'shift.diff.totalDrop', sign: '−', amount: s.totalDrop, kind: SHIFT_LINE_KIND.Drop },
      { label: 'shift.diff.totalPayout', sign: '−', amount: s.totalPayout, kind: SHIFT_LINE_KIND.Payout },
    ];
  });

  /** Dòng «Tiền mặt phải có trong két» chỉ có khi đã có phiếu. */
  readonly footer = computed(() => {
    const s = this.sheet();
    return s ? { label: '', amount: this.money(s.expectedCash) } : null;
  });

  /** Dòng này xem được chi tiết: thuộc nhóm có chi tiết và số khác 0. */
  hasDetail(row: ShiftCalcRow): boolean { return row.kind !== undefined && row.amount > 0; }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn. */
  money(value: number): string { return formatMoneyVi(value, { maxDecimals: 0 }); }
}
