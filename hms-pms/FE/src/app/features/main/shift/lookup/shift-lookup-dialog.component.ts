// lookup/shift-lookup-dialog.component.ts — hộp «Tra cứu ca» / «Chờ duyệt» của trang Ca làm việc (decisions #53; fe-patterns §B17 list-in-dialog, dialog-3xl — đủ chỗ cho ô lọc ngày hai ô): đầu hộp + đúng danh sách sẵn có + «Đóng».
// Hộp không tự đọc API; hộp con (báo cáo, đóng cưỡng bức, duyệt / từ chối, chi tiết yêu cầu) do danh sách mở chồng lên, đóng thì về hộp này.
import { ChangeDetectionStrategy, Component, Inject, Injector } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { ShiftDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import { ShiftListComponent } from '../list/shift-list.component';
import { ShiftCloseRequestComponent } from '../close-request/shift-close-request.component';

export interface ShiftLookupData {
  dto: null;
  modulePrefix: string;
  moduleName?: string;
  roleKey: any;
  /** Danh sách hiện trong hộp. */
  view: 'list' | 'requests';
  /** Mã ca của liên kết sâu; null = xem cả danh sách. */
  shiftId: number | null;
  /** Gọi sau mỗi thao tác ghi trong hộp (đóng cưỡng bức, duyệt / từ chối). */
  onChanged: () => void;
}

@Component({
  selector: 'app-shift-lookup-dialog',
  templateUrl: './shift-lookup-dialog.component.html',
  imports: [SharedModule, ShiftListComponent, ShiftCloseRequestComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftLookupDialogComponent extends BaseDialogModuleComponent<ShiftDTO, never, ShiftService> {
  override moduleName = 'Shift';
  override modulePrefix = 'shift';

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Giữ danh sách cần hiện và dựng form rỗng (hộp không nhập liệu). */
  constructor(
    dialogRef: MatDialogRef<ShiftLookupDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ShiftLookupData,
    injector: Injector,
  ) {
    super(injector, ShiftService, dialogRef);
    this.form = this.fb.group({});
  }

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp để không còn dữ liệu của khách sạn cũ (lessons #25); làm mới tài khoản CÙNG khách sạn thì giữ hộp. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }
}
