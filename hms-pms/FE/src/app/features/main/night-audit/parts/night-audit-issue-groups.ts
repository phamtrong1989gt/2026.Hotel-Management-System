// parts/night-audit-issue-groups.ts — HÀM THUẦN gom dòng Vướng của MỘT trang thành nhóm theo (mức · mã kiểm · mã vướng · module) cho thẻ «Vướng» của màn Đóng ngày (F-11-02 M1).
// Vì sao gom: BE đã sắp dòng theo mức nặng → module → mã kiểm (R-11-02-27) nên các dòng cùng nhóm đứng LIỀN nhau; gom chỉ là cách VẼ (dòng đầu nhóm mang Mức · Mã vướng · Mã kiểm · Module · số vướng · «Hiện n trong N»,
// các dòng con chỉ còn Thông điệp · Nhóm · Người thực hiện · Tác vụ) — không đổi, không bớt dữ liệu, không gọi API. Nhóm bị cắt ngang trang ⇒ đầu nhóm ghi «ở trang này».
import type { NightAuditIssueDTO } from '../night-audit.model';
import { moreText } from '../night-audit.util';
import type { NightAuditText } from '../night-audit.util';

/** Dòng đầu nhóm (trải ba cột đầu của bảng). */
export interface NightAuditGroupRow {
  kind: 'group';
  key: string;
  /** Khoá nhóm (mức | mã kiểm | mã vướng | module) — khoá thu / mở. */
  groupId: string;
  /** Dòng đầu của nhóm (mang mức, mã vướng, mã kiểm, module, tổng của kiểm). */
  first: NightAuditIssueDTO;
  /** Số dòng của nhóm Ở TRANG NÀY. */
  count: number;
  /** Nhóm có thể còn tiếp ở trang trước / sau ⇒ câu «ở trang này». */
  partial: boolean;
  collapsed: boolean;
  /** Câu «Hiện n trong N vướng của NA-nn» (R-11-02-8) hoặc null. */
  more: NightAuditText | null;
}

/** Dòng vướng con. */
export interface NightAuditIssueRow {
  kind: 'issue';
  key: string;
  /** Số thứ tự của dòng vướng trong cả danh sách (kể cả nhóm đang thu) — dòng đầu nhóm không đánh số. */
  no: number;
  issue: NightAuditIssueDTO;
}

export type NightAuditListRow = NightAuditGroupRow | NightAuditIssueRow;

/** Khoá nhóm của một dòng vướng. */
export function groupIdOf(i: NightAuditIssueDTO): string {
  return [i.level, i.checkCode, i.issueCode, i.module].join('|');
}

/**
 * Hàm làm gì: dựng danh sách dòng của bảng — mỗi đoạn dòng LIỀN NHAU cùng khoá là một nhóm: một dòng đầu nhóm rồi (nếu chưa thu lại) các dòng con. Tham số: `items` dòng của trang đang xem;
 * `collapsed` khoá các nhóm đang thu; `pageIndex` (từ 1) · `pageSize` · `total` để biết nhóm đầu / cuối trang có thể bị cắt ngang. Trả về: mảng dòng mới (bảng OnPush cần tham chiếu mới). Tác dụng phụ: không.
 */
export function buildListRows(items: readonly NightAuditIssueDTO[], collapsed: ReadonlySet<string>, pageIndex: number, pageSize: number, total: number): NightAuditListRow[] {
  const runs: NightAuditIssueDTO[][] = [];
  for (const it of items) {
    const last = runs[runs.length - 1];
    if (last && groupIdOf(last[0]) === groupIdOf(it)) last.push(it); else runs.push([it]);
  }
  const out: NightAuditListRow[] = [];
  let no = (pageIndex - 1) * pageSize;
  runs.forEach((run, r) => {
    const id = groupIdOf(run[0]);
    const isCollapsed = collapsed.has(id);
    const partial = (r === 0 && pageIndex > 1) || (r === runs.length - 1 && pageIndex * pageSize < total);
    out.push({ kind: 'group', key: `g${r}:${id}`, groupId: id, first: run[0], count: run.length, partial, collapsed: isCollapsed, more: moreText(run[0]) });
    run.forEach((it, n) => {
      no++;
      if (!isCollapsed) out.push({ kind: 'issue', key: `i${r}:${n}`, no, issue: it });
    });
  });
  return out;
}
