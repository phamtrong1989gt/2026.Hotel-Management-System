// report-role-picker.component.ts — khối HIỂN THỊ: chọn vai trò được xem. Cùng luật máy chủ: chọn ở báo cáo là THAY danh sách của loại (nhãn phía trên chỉ để đối chiếu); không chọn ai = theo loại.
import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { FormControl } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import type { ReportRole } from '../../report-view/parts/report.model';

/** Từ số vai trò chọn được này trở lên mới hiện ô tìm. */
const SEARCH_FROM = 8;

const fold = (text: string): string => text.normalize('NFD').replace(/\p{M}/gu, '').replace(/đ/gi, 'd').toLowerCase();

@Component({
  selector: 'app-report-role-picker',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-role-picker.component.html',
  styleUrl: './report-role-picker.component.scss',
})
export class ReportRolePickerComponent {
  readonly roles = input.required<readonly ReportRole[]>();
  /** Mã vai trò mà loại đang giới hạn. */
  readonly inherited = input<readonly string[]>([]);
  readonly categoryName = input('');
  /** Giá trị = danh sách riêng của đích. */
  readonly control = input.required<FormControl<string[] | null>>();

  readonly inheritedRoles = computed(() => this.roles().filter((r) => this.inherited().includes(r.code)));
  readonly searchable = computed(() => this.roles().length >= SEARCH_FROM);
  readonly keyword = signal('');

  matches(role: ReportRole): boolean {
    const term = fold(this.keyword().trim());
    return !term || fold(`${role.name} ${role.code}`).includes(term);
  }
}
