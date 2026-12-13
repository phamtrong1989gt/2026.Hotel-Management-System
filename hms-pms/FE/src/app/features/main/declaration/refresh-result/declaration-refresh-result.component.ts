// refresh-result/declaration-refresh-result.component.ts — M3 «Kết quả làm mới» (screens.yaml DeclarationRefreshResult, confirm thông báo `dialog-md`, chỉ nút «Đóng»; F-07-01 UI-07-01-7).
// Bốn số (hồ sơ mới · cập nhật · hết hiệu lực · phòng-đơn lỗi) + câu «Hãy bấm Làm mới dữ liệu lại sau ít phút» khi có phòng-đơn lỗi. DTO chỉ có SỐ phòng-đơn lỗi (không có danh sách mã đặt phòng — GAP ui-debt.md).
// Đóng ⇒ M1 nạp lại lưới và thẻ đếm (nơi mở lo).

import { ChangeDetectionStrategy, Component, Inject, Injector } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { DeclarationRefreshResultDTO } from '../declaration.model';
import { DeclarationService } from '../declaration.service';

@Component({
  selector: 'app-declaration-refresh-result',
  templateUrl: './declaration-refresh-result.component.html',
  imports: [SharedModule],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationRefreshResultComponent extends BaseDialogModuleComponent<DeclarationRefreshResultDTO, never, DeclarationService> {
  override moduleName = 'Declaration';
  override modulePrefix = 'declaration';

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Bốn số của kết quả. */
  readonly info: CtInfoOption[];

  /** Gắn service và dialogRef vào lớp nền; dựng bốn dòng chỉ đọc. */
  constructor(
    dialogRef: MatDialogRef<DeclarationRefreshResultComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: DeclarationRefreshResultDTO },
    injector: Injector,
  ) {
    super(injector, DeclarationService, dialogRef);
    this.form = this.fb.group({});
    const r = data.dto;
    const row = (key: string, value: number): CtInfoOption => ({ label: this.translate.instant(`declaration.refresh.${key}`), isTranslate: false, value });
    this.info = [row('created', r.created), row('updated', r.updated), row('obsoleted', r.obsoleted), row('failedRooms', r.failedRooms)];
  }

  /** Có phòng-đơn lỗi. */
  get hasFailed(): boolean { return (this.data.dto.failedRooms ?? 0) > 0; }

  /** Đổi khách sạn khi hộp đang mở ⇒ đóng: hộp đang hiện hồ sơ của khách sạn trước (lessons #14). */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close(null);
  }
}
