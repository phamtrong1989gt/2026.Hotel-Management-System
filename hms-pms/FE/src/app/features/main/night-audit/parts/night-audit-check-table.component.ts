// parts/night-audit-check-table.component.ts — thẻ «Kết quả kiểm» dùng chung của màn Đóng ngày (F-11-02 M1) và Mở lại ngày (F-11-03 M1): `readonly-table` (g-simple-table của lõi), KHÔNG phân trang (≤ 36 dòng),
// cột theo screens.yaml: Mã kiểm · Module · Trạng thái (nhãn icon + chữ: Đạt xanh, Cảnh báo vàng, Cần lý do cam, Cảnh báo cao / Chặn / Lỗi / Quá hạn đỏ) · Số vướng · Thời gian (ms).
// Thứ tự dòng = thứ tự máy chủ (nhóm theo module, module có Chặn trước — R-11-02-9); kiểm đạt vẫn hiện. CHỈ VẼ.

import { ChangeDetectionStrategy, Component, Input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table/simple-table.state';
import { NightAuditCheckRowDTO } from '../night-audit.model';
import { NightAuditTone, checkStatusTone } from '../night-audit.util';

@Component({
  selector: 'app-night-audit-check-table',
  templateUrl: './night-audit-check-table.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditCheckTableComponent {
  /** Các dòng Kết quả kiểm của lượt xem trước đang xem. */
  @Input() rows: NightAuditCheckRowDTO[] = [];

  readonly columns: SimpleTableColumn<NightAuditCheckRowDTO>[] = [
    { key: 'checkCode', label: 'night-audit.check.checkCode', width: '110px', mono: true },
    { key: 'module', label: 'night-audit.check.module', width: '110px' },
    { key: 'status', label: 'night-audit.check.status', width: '190px' },
    { key: 'issueCount', label: 'night-audit.check.issueCount', type: 'number', width: '110px' },
    { key: 'durationMs', label: 'night-audit.check.durationMs', type: 'number', width: '130px' },
  ];

  /** Pill của trạng thái một dòng. */
  tone(status: string): NightAuditTone { return checkStatusTone(status); }
}
