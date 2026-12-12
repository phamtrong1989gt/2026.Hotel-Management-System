// parts/night-audit-check-table.component.ts — thẻ «Kết quả kiểm» dùng chung của màn Đóng ngày (F-11-02 M1) và Mở lại ngày (F-11-03 M1): `readonly-table` (g-simple-table của lõi), KHÔNG phân trang (≤ 36 dòng),
// cột theo screens.yaml: Điều kiện (tên đọc được của mã kiểm, mã ở chú giải) · Module · Trạng thái (nhãn icon + chữ: Đạt xanh, Cảnh báo vàng, Cần lý do cam, Cảnh báo cao / Chặn / Lỗi / Quá hạn đỏ) · Số vướng · Thời gian (ms).
// Thứ tự dòng = thứ tự máy chủ (nhóm theo module, module có Chặn trước — R-11-02-9); kiểm đạt vẫn hiện. CHỈ VẼ.
// `named` (hộp Mở lại ngày / Sửa ngày hệ thống): vài điều kiện cố định ⇒ bỏ cột Module và thời gian.

import { ChangeDetectionStrategy, Component, Input, booleanAttribute } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { NightAuditNamePipe } from '../night-audit-name.pipe';
import type { SimpleTableColumn } from '@ui/simple-table/simple-table.state';
import { NightAuditCheckRowDTO } from '../night-audit.model';
import { NightAuditTone, checkStatusTone } from '../night-audit.util';

@Component({
  selector: 'app-night-audit-check-table',
  templateUrl: './night-audit-check-table.component.html',
  imports: [SharedModule, NightAuditNamePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditCheckTableComponent {
  /** Các dòng Kết quả kiểm của lượt xem trước đang xem. */
  @Input() rows: NightAuditCheckRowDTO[] = [];
  /** Hiện tên điều kiện thay cho mã kiểm. */
  @Input({ transform: booleanAttribute }) named = false;

  /** Hộp Đóng ngày: «Điều kiện» nhận phần dư; số 0 mờ để mắt dừng ở kiểm có vướng. */
  private readonly closeColumns: SimpleTableColumn<NightAuditCheckRowDTO>[] = [
    { key: 'stt', type: 'stt', label: 'base.order', width: '4rem' },
    { key: 'name', label: 'night-audit.check.condition', fill: true },
    { key: 'module', label: 'night-audit.check.module', width: '170px' },
    { key: 'status', label: 'night-audit.check.status', width: '190px' },
    { key: 'issueCount', label: 'night-audit.check.issueCount', type: 'number', width: '110px', mutedWhenZero: true },
    { key: 'durationMs', label: 'night-audit.check.durationMs', type: 'number', width: '130px', mutedWhenZero: true },
  ];

  /** Bản có tên gọn (Mở lại / Sửa ngày): Điều kiện · Trạng thái · Số vướng. */
  private readonly namedColumns: SimpleTableColumn<NightAuditCheckRowDTO>[] = [
    { key: 'stt', type: 'stt', label: 'base.order', width: '4rem' },
    { key: 'name', label: 'night-audit.check.condition' },
    { key: 'status', label: 'night-audit.check.status', width: '190px' },
    { key: 'issueCount', label: 'night-audit.check.issueCount', type: 'number', width: '110px', mutedWhenZero: true },
  ];

  /** Bộ cột theo chế độ. */
  get columns(): SimpleTableColumn<NightAuditCheckRowDTO>[] { return this.named ? this.namedColumns : this.closeColumns; }

  /** Pill của trạng thái một dòng. */
  tone(status: string): NightAuditTone { return checkStatusTone(status); }
}
