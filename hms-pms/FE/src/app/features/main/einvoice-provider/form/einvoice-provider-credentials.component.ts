// einvoice-provider-credentials.component.ts — KHỐI «Tài khoản và khoá» của hộp cấu hình nhà cung cấp (EInvoiceProvider M2). HIỂN THỊ THUẦN: chỉ Input / Output, không gọi API.
// Mỗi mục một dòng: tên mục · ô nhập · trạng thái («Đã đặt» · «Chưa đặt» · «Sẽ xoá khi lưu» · «Đã có hoá đơn») cạnh ô · nút «Xoá giá trị» / «Hoàn tác» ngay dòng đó.
// Hộp cha dựng `rows` (tên · ô nhập · trạng thái) từ form + bộ chuyển đổi — MỖI LẦN một mảng MỚI (OnPush + signal input: đổi nhà cung cấp, bấm «Xoá giá trị» / «Hoàn tác» đều dựng lại) — và nối `clear` vào `toggleClear`; bảng `g-simple-table dense fixed` truyền `trackBy` theo tên control (phân trang / dựng lại không ghi nhầm dòng).
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { CredentialStatus } from '../einvoice-provider.util';

export interface CredentialRow {
  /** Tên control trong form (cũng là khoá theo dõi dòng). */
  key: string;
  /** Chữ hiện ở cột «Mục» (tên khoá riêng đúng như nhà cung cấp khai, hoặc «Tên đăng nhập» / «Khoá»). */
  label: string;
  required: boolean;
  /** Ô kiểu mật khẩu (ô «Khoá»); còn lại là ô chữ. */
  secret: boolean;
  options: ControlOptions;
  status: CredentialStatus;
  /** Có nút «Xoá giá trị» (đã đặt và nhà cung cấp không bắt buộc) hoặc «Hoàn tác» (đang chờ xoá). */
  canClear: boolean;
}

@Component({
  selector: 'app-einvoice-provider-credentials',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './einvoice-provider-credentials.component.html',
})
export class EInvoiceProviderCredentialsComponent {
  readonly rows = input.required<readonly CredentialRow[]>();
  /** Bấm «Xoá giá trị» / «Hoàn tác» của một dòng. */
  readonly clear = output<CredentialRow>();

  readonly columns: readonly SimpleTableColumn<CredentialRow>[] = [
    { key: 'label', label: 'einvoice-provider.credItem', width: '10rem' },
    { key: 'value', label: 'einvoice-provider.credValue' },
    { key: 'status', label: 'einvoice-provider.credStatus', width: '15rem' },
  ];
  readonly track = (_index: number, row: CredentialRow): string => row.key;
}
