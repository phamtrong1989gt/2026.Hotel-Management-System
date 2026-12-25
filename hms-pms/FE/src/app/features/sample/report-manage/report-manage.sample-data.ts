// report-manage.sample-data.ts — DỮ LIỆU GIẢ của bản mẫu «Quản lý báo cáo» (dùng lại dữ liệu của bản mẫu «Báo cáo»).
import type { ReportCategory, ReportItem } from '../report-view/parts/report.model';
import { manyReports, sampleReports } from '../report-view/report-view.sample-data';

export const MANAGE_CASES = ['default', 'empty', 'many', 'loading', 'error', 'locked', 'edit', 'edit-copy', 'copy', 'copy-invalid', 'permission', 'permission-category', 'categories', 'create', 'create-new', 'create-unused'] as const;
export type ManageCase = (typeof MANAGE_CASES)[number];

/** Nguồn / trạng thái dạng số để lọc và vẽ nhãn ở cột. */
export const SOURCE_ID = { system: 1, copy: 2 } as const;
export const STATUS_ID = { active: 1, stopped: 0 } as const;

export interface ReportRow extends ReportItem {
  categoryName: string;
  sourceId: number;
  statusValue: number;
}

export const toRow = (report: ReportItem, categories: readonly ReportCategory[]): ReportRow => ({
  ...report,
  categoryName: categories.find((c) => c.id === report.categoryId)?.name ?? '',
  sourceId: SOURCE_ID[report.source],
  statusValue: report.active ? STATUS_ID.active : STATUS_ID.stopped,
});

export const manageReports = (many: boolean): ReportItem[] => [...sampleReports(), ...(many ? manyReports().filter((r) => r.id >= 100) : [])];
