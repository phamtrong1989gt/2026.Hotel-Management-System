// parts/night-audit-close-work.component.ts — KHỐI LÀM VIỆC của hộp Đóng ngày (F-11-02 M1): hai nhóm, mỗi nhóm một bảng — «Vướng» (chip mức + lọc Module; phân trang ở chân) và «Kết quả kiểm». Dev 2026-12-13: không chia tab.
// KHỐI HIỂN THỊ THUẦN (Input / Output). Lần đầu chạy kiểm: khung xương ở nhóm Vướng.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GSkeletonComponent } from '@ui/states';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import type { NightAuditClosePreviewDTO, NightAuditIssueDTO } from '../night-audit.model';
import type { NightAuditFixTarget } from '../night-audit.util';
import { NIGHT_AUDIT_LEVELS, NIGHT_AUDIT_PAGE_SIZE } from '../night-audit.util';
import { NightAuditCheckTableComponent } from './night-audit-check-table.component';
import { NightAuditIssueListComponent } from './night-audit-issue-list.component';

/** Một lựa chọn của ô lọc. */
export interface NightAuditChoice { id: string; name: string; }

@Component({
  selector: 'app-night-audit-close-work',
  standalone: true,
  imports: [SharedModule, GSkeletonComponent, NightAuditCheckTableComponent, NightAuditIssueListComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './night-audit-close-work.component.html',
  styleUrl: './night-audit-close-work.component.scss',
  host: { class: 'g-stack g-stack--lg' },
})
export class NightAuditCloseWorkComponent {
  private readonly translate = inject(TranslateService);

  readonly preview = input<NightAuditClosePreviewDTO | null>(null);
  /** Lần đầu chạy kiểm: khung xương trong thân. */
  readonly loading = input(false);
  /** Đang chạy lượt MỚI mà giữ dữ liệu cũ: vạch tiến trình trên bảng Vướng. */
  readonly refreshing = input(false);
  /** Trang Vướng đang xem + tổng khớp bộ lọc. */
  readonly items = input<NightAuditIssueDTO[]>([]);
  readonly total = input(0);
  readonly pageIndex = input(1);
  readonly pageSize = input(NIGHT_AUDIT_PAGE_SIZE);
  /** Đang đọc một trang Vướng. */
  readonly busy = input(false);
  readonly moduleFilter = input('');
  readonly levelFilter = input('');
  readonly moduleChoices = input<NightAuditChoice[]>([]);

  readonly moduleChange = output<string>();
  readonly levelChange = output<string>();
  readonly clearFilters = output<void>();
  readonly pageChange = output<{ pageIndex: number; pageSize: number }>();
  readonly openFix = output<NightAuditFixTarget>();

  readonly filtered = computed(() => !!this.moduleFilter() || !!this.levelFilter());

  /** Hàng lọc chỉ có ý nghĩa khi có vướng (hoặc đang lọc / đang chạy kiểm giữ chỗ): sạch hết vướng ⇒ ẩn, người dùng không thấy ô thừa. */
  readonly showFilter = computed(() => this.loading() || this.filtered() || (this.preview()?.totalIssueCount ?? 0) > 0);

  /** Hàng chip mức (thay năm ô số + ô chọn «Mức»): «Tất cả» + bốn mức, số đếm của CẢ lượt xem trước. */
  readonly levelChips = computed<StatusChip[]>(() => {
    const p = this.preview();
    const counts: Record<(typeof NIGHT_AUDIT_LEVELS)[number], number | undefined> = { BLOCK: p?.blockCount, HIGH: p?.highWarningCount, REASON: p?.reasonWarningCount, WARN: p?.warningCount };
    return [
      { key: 'all', id: null, name: '', count: p?.totalIssueCount ?? null },
      ...NIGHT_AUDIT_LEVELS.map((level, index) => ({ key: level, id: index, name: this.translate.instant(`night-audit.level.${level}`), count: counts[level] ?? null })),
    ];
  });

  /** Chip đang chọn = đúng mức đang lọc («Tất cả» khi không lọc mức). */
  readonly isLevelActive = (chip: StatusChip): boolean => (chip.id === null ? '' : NIGHT_AUDIT_LEVELS[chip.id]) === this.levelFilter();

  /** Bấm một chip ⇒ báo mức cho màn cha lọc bảng Vướng. */
  pickLevel(chip: StatusChip): void {
    this.levelChange.emit(chip.id === null ? '' : NIGHT_AUDIT_LEVELS[chip.id]);
  }
}
