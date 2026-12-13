// parts/tpfd-price-grid.component.ts — LƯỚI loại phòng × ngày (F-04-01): hai cột trái đứng yên «Loại phòng» | «Giá mới» (ô nhập giá riêng), mỗi ngày một cột; đầu bảng gộp theo tháng / năm («Tháng 12/2026»), dưới là thứ / ngày-tháng (giữ tháng ở từng cột vì tiêu đề tháng canh giữa có thể nằm ngoài khung khi cuộn);
// đầu bảng dính, cuộn TRONG khung cả hai chiều, có vạch mảnh giữa các cột. Gõ giá là ô ngày đổi ngay: TÔ NỀN cả ô (đã đổi = xanh, bất thường = cam, cuối tuần = xám). KHỐI HIỂN THỊ THUẦN (Input).
import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, input } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import type { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableCellTone, SimpleTableColumn } from '@ui/simple-table';
import { weekdayOf } from '../ticket-price-for-day.util';
import type { DayPriceRowView } from '../ticket-price-for-day.util';

/** Tiêu đề một cột ngày. */
interface TpfdDay { key: string; weekday: number; short: string; month: number; year: string; full: string; }

/** Nền một ô giá: bất thường > đã đổi > cuối tuần. */
function toneOf(cell: DayPriceRowView['cells'][number] | undefined): SimpleTableCellTone | null {
  if (cell?.changed) return cell.abnormal ? 'warn' : 'info';
  return cell?.weekend ? 'muted' : null;
}

@Component({
  selector: 'app-tpfd-price-grid',
  standalone: true,
  imports: [SharedModule, NgTemplateOutlet],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './tpfd-price-grid.component.html',
  styleUrl: './tpfd-price-grid.component.scss',
  host: { class: 'g-fill' },
})
export class TpfdPriceGridComponent {
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Các ngày của lưới (yyyy-MM-dd). */
  readonly dates = input<readonly string[]>([]);
  /** Hàng đã dựng (ô đã đổi mang giá mới). */
  readonly rows = input<DayPriceRowView[]>([]);
  /** Khoá bản dịch của dòng rỗng. */
  readonly emptyText = input('ticket-price-for-day.err.noData');
  /** Ô «Giá mới»: một bộ `r<roomTypeId>` cho mỗi loại phòng (form + tên control). */
  readonly roomPriceOptions = input.required<Record<string, ControlOptions>>();
  readonly days = computed<TpfdDay[]>(() => this.dates().map((date, i) => {
    const [year, month, day] = date.split('-');
    return { key: `d${i}`, weekday: weekdayOf(date), short: `${day}/${month}`, month: Number(month), year, full: `${day}/${month}/${year}` };
  }));

  readonly columns = computed<SimpleTableColumn<DayPriceRowView>[]>(() => [
    // Hai cột đứng yên có nền riêng để tách khỏi các cột ngày.
    { key: 'room', label: 'ticket-price-for-day.roomType', width: '170px', cellTone: () => 'muted', headerClass: 'g-simple-table__tone--muted' },
    { key: 'newPrice', label: 'ticket-price-for-day.newPriceCol', width: '140px', cellTone: () => 'muted', headerClass: 'g-simple-table__tone--muted' },
    ...this.days().map((day, i): SimpleTableColumn<DayPriceRowView> => ({
      key: day.key,
      label: { key: 'ticket-price-for-day.dayHead', params: { weekday: '', date: day.full } },
      // Các cột liền nhau cùng tháng / năm được bảng lõi gộp dưới một tiêu đề.
      group: { key: 'ticket-price-for-day.monthHead', params: { month: day.month, year: day.year } },
      width: '92px',
      align: 'end',
      value: (row) => row.cells[i],
      cellTone: (_, row) => toneOf(row.cells[i]),
      headerClass: day.weekday === 0 || day.weekday === 6 ? 'g-simple-table__tone--muted' : undefined,
    })),
  ]);

  readonly trackRow = (_: number, row: DayPriceRowView): number => row.roomTypeId;

  /** Enter ở ô «Giá mới»: sang ô của loại phòng kế tiếp. */
  focusNext(event: Event): void {
    event.preventDefault();
    const inputs = Array.from(this.element.nativeElement.querySelectorAll<HTMLInputElement>('ct-money input'));
    const next = inputs[inputs.indexOf(event.target as HTMLInputElement) + 1];
    next?.focus();
    next?.select();
  }
}
