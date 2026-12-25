// close-request/shift-close-request-detail.component.ts — M11 «Xem yêu cầu đóng ca» (detail-dialog, dialog-lg, CHỈ ĐỌC, footer chỉ «Đóng»; R-10-03-19). Đọc lại bản mới nhất (GetCloseRequestById); dòng của chính người xem: máy chủ không trả kỳ vọng / chênh lệch ⇒ «—».
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { formatMoneyVi } from '@core/utils/money.util';
import { ShiftCloseRequestDTO, ShiftDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import { requestStatusKey, shiftWhoWhen, systemAt } from '../shift.util';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

@Component({
  selector: 'app-shift-close-request-detail',
  templateUrl: './shift-close-request-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftCloseRequestDetailComponent extends BaseDialogModuleComponent<ShiftDTO, never, ShiftService> implements OnInit, OnDestroy {
  override moduleName = 'Shift';
  override modulePrefix = 'shift';

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  info: CtInfoOption[] = [];
  noteInfo: CtInfoOption[] = [];

  private loadSubscription?: Subscription;

  /** Giữ dòng yêu cầu được chọn và dựng form rỗng (hộp chỉ đọc). */
  constructor(
    dialogRef: MatDialogRef<ShiftCloseRequestDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: ShiftCloseRequestDTO; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, ShiftService, dialogRef);
    this.form = this.fb.group({});
  }

  /** Nạp bản ghi yêu cầu lần đầu khi hộp mở. */
  ngOnInit(): void {
    this.reload();
  }

  /** Huỷ lượt nạp yêu cầu đang chờ. */
  ngOnDestroy(): void {
    this.loadSubscription?.unsubscribe();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề hộp «Yêu cầu đóng ca của <tên>, mở <giờ ngày>» (dev 2026-12-24 S1d: không hiện mã yêu cầu / mã ca); thiếu tên / giờ thì tiêu đề không tên. */
  get titleText(): string {
    const dto = this.data.dto;
    const who = shiftWhoWhen(dto ? { userObject: dto.createdUserObject, businessDate: dto.openedBusinessDate, openedAt: dto.openedAt } : null);
    return who.ok ? this.translate.instant('shift.request.title', { user: who.user, at: who.at }) : this.translate.instant('shift.request.titlePlain');
  }

  /** Nạp lại dữ liệu của hộp, thay lượt nạp đang chờ. */
  reload(): void {
    this.loadSubscription?.unsubscribe();
    this.loadState = 'loading';
    this.loadSubscription = this.service.closeRequest(this.data.dto.id).subscribe({
      next: (res) => {
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<ShiftCloseRequestDTO>(res) : null;
        if (!dto) {
          this.loadState = 'missing';
          this.errorMessage = outcome.message ?? '';
        } else {
          this.show(dto);
          this.loadState = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Dựng các hàng ct-info của hộp từ bản ghi vừa đọc. */
  private show(dto: ShiftCloseRequestDTO): void {
    const money = (n: number | null | undefined) => (n === null || n === undefined ? '' : formatMoneyVi(n, { maxDecimals: 0 }));
    const row = (key: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption =>
      ({ label: this.translate.instant(`shift.request.${key}`), isTranslate: false, value: value === '' ? null : value, ...extra });
    this.info = [
      row('shiftId', dto.shiftId, { valueClass: 'g-text--strong' }),
      row('status', this.translate.instant(`shift.requestStatus.${requestStatusKey(dto.status)}`)),
      row('createdUser', dto.createdUserObject?.displayName ?? dto.createdUser),
      row('createdDate', systemAt(dto.businessDate, dto.createdDate), { type: 'datetime' }),
      row('openedAt', systemAt(dto.openedBusinessDate, dto.openedAt), { type: 'datetime' }),
      row('openingCash', money(dto.openingCash)),
      row('expectedCash', money(dto.expectedCash)),
      row('countedCash', money(dto.countedCash)),
      row('difference', money(dto.difference), { valueClass: 'g-text--strong' }),
      row('thresholdAtRequest', money(dto.thresholdAtRequest)),
      row('updatedUser', dto.updatedUserObject?.displayName ?? dto.updatedUser ?? ''),
      row('updatedDate', systemAt(dto.decidedBusinessDate, dto.updatedDate) ?? '', { type: 'datetime' }),
    ];
    this.noteInfo = [row('differenceReason', dto.differenceReason), row('closeNote', dto.closeNote ?? ''), row('decisionNote', dto.decisionNote ?? '')];
  }
}
