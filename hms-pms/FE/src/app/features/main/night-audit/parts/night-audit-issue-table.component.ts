// parts/night-audit-issue-table.component.ts — bảng «Vướng» phẳng dùng chung của Mở lại ngày (F-11-03 M1, NightAuditReopenBoard), Sửa ngày và Rà soát (màn Đóng ngày dùng `night-audit-issue-list`): `readonly-table` = g-simple-table
// của lõi + phân trang 50 / 100 (R-11-02-8). CHỈ VẼ: dữ liệu, trang và lối sửa do màn cha giữ; đổi trang phát `pageChange`, bấm «Mở chỗ sửa» / «Xem đầy đủ» phát `openFix` (đích đã lọc qua `resolveFixLink`).
// Cột theo screens.yaml: Rà soát = Ngày · Mức · Mã vướng (mã kiểm ở chữ phụ) · Thông điệp · Module · Nhóm · Người thực hiện (thời điểm ở chữ phụ; trống «Không xác định») · tác vụ;
// Mở lại ngày = Mã vướng · Thông điệp · Module · Người thực hiện · tác vụ. Vướng không có lối sửa trong ứng dụng ⇒ «Cần hỗ trợ kỹ thuật» (R-11-02-16); route chưa có màn ⇒ không gắn liên kết.

import { ChangeDetectionStrategy, Component, EventEmitter, Input, Output } from '@angular/core';
import { DatePipe } from '@angular/common';
import type { PageEvent } from '@angular/material/paginator';
import { SharedModule } from '@ui/shared.module';
import { NightAuditNamePipe } from '../night-audit-name.pipe';
import type { SimpleTableColumn } from '@ui/simple-table/simple-table.state';
import { NightAuditIssueDTO } from '../night-audit.model';
import { NIGHT_AUDIT_PAGE_MAX, NIGHT_AUDIT_PAGE_SIZE, NightAuditFixTarget, NightAuditText, NightAuditTone, levelTone, moreText, needsSupport, resolveFixLink } from '../night-audit.util';

@Component({
  selector: 'app-night-audit-issue-table',
  templateUrl: './night-audit-issue-table.component.html',
  imports: [SharedModule, NightAuditNamePipe, DatePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditIssueTableComponent {
  /** Các dòng của trang đang xem. */
  @Input() items: NightAuditIssueDTO[] = [];
  /** Tổng số dòng chi tiết khớp bộ lọc. */
  @Input() total = 0;
  /** Trang hiện tại (từ 1). */
  @Input() pageIndex = 1;
  /** Cỡ trang (50 / 100). */
  @Input() pageSize = NIGHT_AUDIT_PAGE_SIZE;
  /** Bộ cột: `reopen` (UI-11-03-7) · `scan` (Rà soát — đủ cột Mức / Nhóm, thêm cột Ngày đầu bảng, R-11-06-17). */
  @Input() mode: 'reopen' | 'scan' = 'reopen';
  /** Đang đọc trang mới — bảng mờ, giữ dữ liệu cũ. */
  @Input() busy = false;
  /** Đổi trang / cỡ trang (trang từ 1). */
  @Output() pageChange = new EventEmitter<{ pageIndex: number; pageSize: number }>();
  /** Mở chỗ sửa / danh sách đầy đủ của module sở hữu dữ liệu. */
  @Output() openFix = new EventEmitter<NightAuditFixTarget>();

  readonly pageSizeOptions = [NIGHT_AUDIT_PAGE_SIZE, NIGHT_AUDIT_PAGE_MAX];

  private readonly fullColumns: SimpleTableColumn<NightAuditIssueDTO>[] = [
    { key: 'level', label: 'night-audit.issue.level', width: '150px' },
    { key: 'issueCode', label: 'night-audit.check.condition', width: '180px' },
    { key: 'message', label: 'night-audit.issue.message' },
    { key: 'module', label: 'night-audit.issue.module', width: '120px' },
    { key: 'groupKey', label: 'night-audit.issue.groupKey', width: '140px' },
    { key: 'actorName', label: 'night-audit.issue.actorName', width: '170px' },
    { key: 'fix', label: 'night-audit.issue.fix', width: '120px', align: 'center' },
  ];

  private readonly reopenColumns: SimpleTableColumn<NightAuditIssueDTO>[] = [
    { key: 'stt', type: 'stt', label: 'base.order', width: '4rem' },
    { key: 'issueCode', label: 'night-audit.check.condition', width: '180px' },
    { key: 'message', label: 'night-audit.issue.message' },
    { key: 'module', label: 'night-audit.issue.module', width: '130px' },
    { key: 'actorName', label: 'night-audit.issue.actorName', width: '160px' },
    { key: 'fix', label: 'night-audit.issue.fix', width: '110px', align: 'center' },
  ];

  private readonly scanColumns: SimpleTableColumn<NightAuditIssueDTO>[] = [
    { key: 'stt', type: 'stt', label: 'base.order', width: '4rem' },
    { key: 'date', label: 'night-audit.scan.date', width: '110px' },
    ...this.fullColumns,
  ];

  /** Bộ cột theo màn. */
  get columns(): SimpleTableColumn<NightAuditIssueDTO>[] {
    return this.mode === 'scan' ? this.scanColumns : this.reopenColumns;
  }

  /** Câu khi bảng trống theo màn. */
  get emptyText(): string {
    return this.mode === 'scan' ? 'night-audit.scan.noIssue' : 'night-audit.reopen.noIssue';
  }

  /** Pill của mức. */
  tone(level: string): NightAuditTone { return levelTone(level); }

  /** Câu «Hiện n trong N vướng của NA-nn» (hoặc null). */
  more(row: NightAuditIssueDTO): NightAuditText | null { return moreText(row); }

  /** Đích của lối sửa (null = không gắn liên kết). */
  fixTarget(row: NightAuditIssueDTO): NightAuditFixTarget | null { return resolveFixLink(row.fixLink); }

  /** «Cần hỗ trợ kỹ thuật» khi không có lối sửa mở được (R-11-02-16). */
  support(row: NightAuditIssueDTO): boolean { return needsSupport(row); }

  /** Đích «Xem đầy đủ» = màn danh sách của module (bỏ tham số lọc theo bản ghi). */
  listTarget(row: NightAuditIssueDTO): NightAuditFixTarget | null {
    const t = resolveFixLink(row.fixLink);
    return t ? { path: t.path, queryParams: {} } : null;
  }

  /** Paginator của Material (trang từ 0) → trang từ 1. */
  onPage(e: PageEvent): void {
    this.pageChange.emit({ pageIndex: e.pageIndex + 1, pageSize: e.pageSize });
  }
}
