// integrity-detail/stock-integrity-detail.component.ts — M8 «Chi tiết vướng» (screens.yaml StockIntegrityDetail, detail-dialog `dialog-md`, CHỈ ĐỌC, chân hộp «Đóng»; F-12-05 M4).
// Dữ liệu là DÒNG M7 đã tải (vướng tính khi xem, không lưu ⇒ không endpoint riêng — decisions / screens.yaml). ct-info + khối Thông điệp đầy đủ (xuống dòng). Nút đầu hộp «Mở chỗ sửa» khi FixLink trỏ màn có thật.

import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { pageBtn } from '@ui/base/base-main-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { StockIntegrityIssueDTO } from '../stock.model';
import { StockIntegrityService } from '../integrity/stock-integrity.service';
import { checkNameKey, resolveStockFixLink } from '../stock.util';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

@Component({
  selector: 'app-stock-integrity-detail',
  templateUrl: './stock-integrity-detail.component.html',
  imports: [SharedModule],
  providers: [StockIntegrityService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockIntegrityDetailComponent extends BaseDialogModuleComponent<StockIntegrityIssueDTO, never, StockIntegrityService> implements OnInit {
  override moduleName = 'StockIntegrity';   // = id adm.RoleController (script sso-130)
  override modulePrefix = 'stock';

  /** Các hàng chỉ đọc của vướng. */
  info: CtInfoOption[] = [];

  /** Gắn service và dialogRef vào lớp nền; form rỗng vì hộp chỉ đọc. */
  constructor(
    dialogRef: MatDialogRef<StockIntegrityDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: StockIntegrityIssueDTO; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, StockIntegrityService, dialogRef);
    this.form = this.fb.group({});
  }

  /** Dựng các hàng từ dòng đã tải (không gọi máy chủ). */
  ngOnInit() {
    const dto = this.data.dto;
    const row = (key: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption =>
      ({ label: this.translate.instant(`stock.integrity.${key}`), isTranslate: false, value: value === '' || value === undefined ? null : value, ...extra });
    this.info = [
      row('checkCode', this.translate.instant(checkNameKey(dto.checkCode))),
      row('level', this.translate.instant(`stock.issueLevels.${dto.level}`)),
      row('date', dto.date ?? null, { type: 'date' }),
      row('productName', dto.productName ?? ''),
      row('objectId', dto.objectId ?? null),
      row('userId', dto.userId ? dto.userObject?.displayName || dto.userObject?.userName || String(dto.userId) : this.translate.instant('stock.unknownUser')),
      row('actedAt', dto.actedAt ?? null, { type: 'datetime' }),
    ];
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tên kiểm đọc được (không hiện mã). */
  get titleText(): string {
    return this.translate.instant(checkNameKey(this.data.dto.checkCode));
  }

  /** Nút đầu hộp «Mở chỗ sửa» (khi có đích thật). */
  get headerActions(): HeaderAction[] {
    const target = resolveStockFixLink(this.data.dto.fixLink, this.data.dto.productName);
    if (!target) return [];
    return [pageBtn('build', this.translate.instant('stock.openFix'), () => {
      this.close();
      void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, ...target.path], { queryParams: target.queryParams });
    }, { out: true, readSafe: true })];
  }
}
