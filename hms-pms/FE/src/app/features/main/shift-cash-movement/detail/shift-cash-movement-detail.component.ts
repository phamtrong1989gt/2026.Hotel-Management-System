// detail/shift-cash-movement-detail.component.ts — M5 «Xem khoản» (detail-dialog, dialog-xl, CHỈ ĐỌC, footer chỉ «Đóng», nút «Lịch sử» ở đầu hộp — nhật ký lõi của khoản; UI-10-08-5).
// Đọc lại bản mới nhất (GetById); bốn nhóm ct-info: Khoản · Trạng thái · Quyết định (chỉ khi đã xác nhận / từ chối) · Huỷ (chỉ khi đã huỷ). Khách sạn khác ⇒ máy chủ 403; không còn ⇒ «Dữ liệu không tồn tại».
// Đổi khách sạn / tài khoản giữa chừng ⇒ đóng hộp (lessons #25). ĐẾM MÙ: chỉ số tiền của chính khoản.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { formatMoneyVi } from '@core/utils/money.util';
import { SCM_APPROVAL, SCM_TYPE, ShiftCashMovementItemDTO } from '../shift-cash-movement.model';
import { ShiftCashMovementService } from '../shift-cash-movement.service';
import { approvalKey, typeKey } from '../shift-cash-movement.util';
import { systemAt } from '../../shift/shift.util';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

@Component({
  selector: 'app-shift-cash-movement-detail',
  templateUrl: './shift-cash-movement-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [ShiftCashMovementService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftCashMovementDetailComponent extends BaseDialogModuleComponent<ShiftCashMovementItemDTO, never, ShiftCashMovementService> implements OnInit, OnDestroy {
  override moduleName = 'ShiftCashMovement';
  override modulePrefix = 'shift-cash-movement';

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  movement: ShiftCashMovementItemDTO | null = null;
  movementInfo: CtInfoOption[] = [];
  statusInfo: CtInfoOption[] = [];
  decisionInfo: CtInfoOption[] = [];
  voidInfo: CtInfoOption[] = [];

  private loadSubscription?: Subscription;

  /** Giữ dòng khoản được chọn và dựng form rỗng (hộp chỉ đọc). */
  constructor(
    dialogRef: MatDialogRef<ShiftCashMovementDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: ShiftCashMovementItemDTO; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, ShiftCashMovementService, dialogRef);
    this.form = this.fb.group({});
  }

  /** Nạp bản ghi khoản khi hộp mở. */
  ngOnInit(): void {
    this.reload();
  }

  /** Huỷ lượt nạp đang chờ. */
  ngOnDestroy(): void {
    this.loadSubscription?.unsubscribe();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề «Khoản [loại] [số tiền] đ» (không hiện mã khoản — dev 2026-12-24 S1d). */
  get titleText(): string {
    const dto = this.movement ?? this.data.dto;
    const type = this.translate.instant(`shift-cash-movement.typeInline.${typeKey(dto?.type ?? -1)}`);
    return this.translate.instant('shift-cash-movement.detail.title', { type, amount: formatMoneyVi(dto?.amount ?? 0, { maxDecimals: 0 }) });
  }

  /** Nạp lại dữ liệu của hộp, thay lượt nạp đang chờ. */
  reload(): void {
    this.loadSubscription?.unsubscribe();
    this.loadState = 'loading';
    this.loadSubscription = this.service.movement(this.data.dto.id).subscribe({
      next: (res) => {
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<ShiftCashMovementItemDTO>(res) : null;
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

  /** Dựng bốn nhóm ct-info từ bản ghi vừa đọc (ô rỗng «—»). */
  private show(dto: ShiftCashMovementItemDTO): void {
    this.movement = dto;
    const row = (key: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption =>
      ({ label: this.translate.instant(`shift-cash-movement.columns.${key}`), isTranslate: false, value: value === '' || value === undefined ? null : value, ...extra });
    const approval = approvalKey(dto.approvalStatus);
    // Không hiện «Mã khoản» (id nội bộ, dev 2026-12-24 chốt review UX): đầu hàng là Loại, số tiền in đậm.
    this.movementInfo = [
      row('type', this.translate.instant(`shift-cash-movement.typeValue.${typeKey(dto.type)}`)),
      row('amount', formatMoneyVi(dto.amount, { maxDecimals: 0 }), { valueClass: 'g-text--strong' }),
      row('reason', dto.reason),
      ...(dto.type === SCM_TYPE.NopKet ? [row('recipient', dto.recipient ?? null)] : []),
      row('createdDate', systemAt(dto.businessDate, dto.createdDate), { type: 'datetime' }),
      row('createdUser', dto.createdUserObject?.displayName ?? dto.createdUser),
    ];
    this.statusInfo = [
      row('isVoided', this.translate.instant(dto.isVoided ? 'shift-cash-movement.voided' : 'shift-cash-movement.active')),
      row('approvalStatus', approval === null ? null : this.translate.instant(`shift-cash-movement.approvalValue.${approval}`)),
      ...(dto.writtenAfterFirstCount ? [row('marks', this.translate.instant('shift-cash-movement.writtenAfterFirstCount'))] : []),
    ];
    const decided = dto.approvalStatus === SCM_APPROVAL.Confirmed || dto.approvalStatus === SCM_APPROVAL.Rejected;
    this.decisionInfo = decided
      ? [row('decidedByName', dto.decidedByName), row('decidedAt', systemAt(dto.decidedBusinessDate, dto.decidedAt), { type: 'datetime' }), row('decisionNote', dto.decisionNote)]
      : [];
    this.voidInfo = dto.isVoided
      ? [
        row('voidReason', dto.voidReason), row('voidedByName', dto.voidedByName), row('updatedDate', systemAt(dto.voidedBusinessDate, dto.updatedDate), { type: 'datetime' }),
        ...(dto.voidedAfterFirstCount ? [row('marks', this.translate.instant('shift-cash-movement.voidedAfterFirstCount'))] : []),
      ]
      : [];
  }
}
