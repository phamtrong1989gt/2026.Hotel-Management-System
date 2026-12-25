// parts/night-audit-issue-list.component.ts — thẻ «Vướng» của màn Đóng ngày (F-11-02 M1): bảng gọn có viền theo NHÓM (g-simple-table dense fixed, đầu bảng + cột Tác vụ dính, cuộn TRONG khung) + phân trang 50 / 100.
// KHỐI HIỂN THỊ THUẦN (Input / Output, không gọi API). Cột (UI-11-02-4 đã gộp): Thông điệp · Nhóm · Người thực hiện · Tác vụ; Mức · Mã vướng · Mã kiểm · Module
// đứng ở DÒNG ĐẦU NHÓM (trải ba cột đầu), nút «Xem đầy đủ» của kiểm nằm ở ô Tác vụ của dòng đầu nhóm. Dòng con: «Mở chỗ sửa» (lối sửa trong ứng dụng; THIEU_TIEN_PHONG sang Folio của đơn) · «Cần hỗ trợ kỹ thuật».
// Rỗng: không có vướng nào ⇒ «Mọi kiểm đều đạt, không có vướng»; có bộ lọc mà không dòng nào khớp ⇒ «Không có vướng nào khớp bộ lọc» + «Xóa lọc».
import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import type { PageEvent } from '@angular/material/paginator';
import { SharedModule } from '@ui/shared.module';
import { NightAuditCountPipe } from '../night-audit-count.pipe';
import { NightAuditNamePipe } from '../night-audit-name.pipe';
import { GEmptyStateComponent } from '@ui/states';
import type { SimpleTableColumn, SimpleTableColumnView } from '@ui/simple-table/simple-table.state';
import type { NightAuditIssueDTO } from '../night-audit.model';
import { NIGHT_AUDIT_PAGE_MAX, NIGHT_AUDIT_PAGE_SIZE, levelTone, needsSupport, resolveFixLink } from '../night-audit.util';
import type { NightAuditFixTarget, NightAuditTone } from '../night-audit.util';
import { buildListRows } from './night-audit-issue-groups';
import type { NightAuditListRow } from './night-audit-issue-groups';

@Component({
  selector: 'app-night-audit-issue-list',
  standalone: true,
  imports: [SharedModule, NightAuditCountPipe, DatePipe, GEmptyStateComponent, NightAuditNamePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './night-audit-issue-list.component.html',
  styleUrl: './night-audit-issue-list.component.scss',
})
export class NightAuditIssueListComponent {
  /** Dòng của trang đang xem. */
  readonly items = input<NightAuditIssueDTO[]>([]);
  /** Tổng số dòng chi tiết khớp bộ lọc. */
  readonly total = input(0);
  /** Trang hiện tại (từ 1) · cỡ trang (50 / 100). */
  readonly pageIndex = input(1);
  readonly pageSize = input(NIGHT_AUDIT_PAGE_SIZE);
  /** Đang đọc trang mới — bảng mờ, giữ dữ liệu cũ. */
  readonly busy = input(false);
  /** Đang lọc Module / Mức (rỗng mà có lọc ⇒ câu «không khớp» + «Xóa lọc»). */
  readonly filtered = input(false);

  readonly pageChange = output<{ pageIndex: number; pageSize: number }>();
  readonly openFix = output<NightAuditFixTarget>();
  readonly clearFilters = output<void>();

  readonly pageSizeOptions = [NIGHT_AUDIT_PAGE_SIZE, NIGHT_AUDIT_PAGE_MAX];

  /** Khoá các nhóm đang thu lại (chỉ nhớ trong khối; đổi trang / lọc giữ nguyên lựa chọn). */
  readonly collapsed = signal<ReadonlySet<string>>(new Set());

  readonly rows = computed<NightAuditListRow[]>(() => buildListRows(this.items(), this.collapsed(), this.pageIndex(), this.pageSize(), this.total()));

  /** Cột «Thông điệp» nhận phần dư (≥ 320px); bốn cột còn lại cố định ⇒ thông điệp ≤ 2 dòng ở 1366. */
  readonly columns: SimpleTableColumn<NightAuditListRow>[] = [
    { key: 'no', label: 'base.order', width: '4rem', align: 'end' },
    { key: 'message', label: 'night-audit.issue.message', width: '320px', fill: true },
    { key: 'groupKey', label: 'night-audit.issue.groupKey', width: '170px' },
    { key: 'actorName', label: 'night-audit.issue.actorName', width: '170px' },
    { key: 'fix', label: 'night-audit.issue.fix', width: '110px', align: 'center' },
  ];

  /** Dòng đầu nhóm tô nền trung tính (mức đã có nhãn icon + chữ — màu không là kênh duy nhất). */
  readonly rowTone = (row: NightAuditListRow): 'muted' | null => (row.kind === 'group' ? 'muted' : null);

  /** Dòng đầu nhóm: ô «Thông điệp» trải ba cột đầu (cột Tác vụ dính ở cuối không bị phủ). */
  readonly cellSpan = (row: NightAuditListRow, column: SimpleTableColumnView<NightAuditListRow>): number => (row.kind === 'group' && column.key === 'message' ? 3 : 1);

  /** Pill của mức. */
  tone(level: string): NightAuditTone { return levelTone(level); }

  /** Đích «Mở chỗ sửa» (null = không gắn liên kết). */
  fixTarget(i: NightAuditIssueDTO): NightAuditFixTarget | null { return resolveFixLink(i.fixLink); }

  /** Đích «Xem đầy đủ» = màn danh sách của module (bỏ tham số lọc theo bản ghi). */
  listTarget(i: NightAuditIssueDTO): NightAuditFixTarget | null {
    const t = resolveFixLink(i.fixLink);
    return t ? { path: t.path, queryParams: {} } : null;
  }

  /** «Cần hỗ trợ kỹ thuật» khi không có lối sửa mở được (R-11-02-16). */
  support(i: NightAuditIssueDTO): boolean { return needsSupport(i); }

  /** Thu / mở một nhóm. */
  toggle(groupId: string): void {
    this.collapsed.update((set) => {
      const next = new Set(set);
      if (!next.delete(groupId)) next.add(groupId);
      return next;
    });
  }

  /** Paginator của Material (trang từ 0) → trang từ 1. */
  onPage(e: PageEvent): void {
    this.pageChange.emit({ pageIndex: e.pageIndex + 1, pageSize: e.pageSize });
  }
}
