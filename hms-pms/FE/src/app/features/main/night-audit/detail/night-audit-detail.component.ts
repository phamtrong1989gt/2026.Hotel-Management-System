// detail/night-audit-detail.component.ts — M1 «Ngày hệ thống» (screens.yaml NightAuditCurrentDateDetail, detail-dialog `dialog-md`, CHỈ ĐỌC; F-11-01 UI-11-01-1…5).
// ≤ 8 trường ⇒ khuôn hộp xem nhỏ (ux/kinds/detail-dialog.md): đầu hộp nút «Tải lại» (không cần quyền ghi), thân ct-info inline, chân hộp CHỈ «Đóng»; KHÔNG nút «Lịch sử» / «Đóng ngày» (UI-11-01-5).
// Hộp tự nạp (không có dòng danh sách để truyền vào): nạp g-skeleton · lỗi g-error-state + «Thử lại» · chưa có ngày hệ thống g-empty-state thay cả thân (R-11-01-17) · có dữ liệu thì thêm g-note theo mức lệch.
// changeDetection PHẢI tường minh: Eager (Angular 22 mặc định OnPush).

import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { NightAuditCurrentDateDTO } from '../night-audit.model';
import { NightAuditService } from '../night-audit.service';
import {
  NightAuditText, NightAuditViewState, nightAuditHotelLabel, nightAuditLagText, nightAuditLagWarning, nightAuditViewState,
} from '../night-audit.util';

@Component({
  selector: 'app-night-audit-detail',
  templateUrl: './night-audit-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [NightAuditService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditDetailComponent extends BaseDialogModuleComponent<NightAuditCurrentDateDTO, never, NightAuditService> implements OnInit, OnDestroy {
  override moduleName = 'NightAudit';
  override modulePrefix = 'night-audit';

  /** Thân hộp đang hiện. */
  loadState: 'loading' | NightAuditViewState = 'loading';
  /** Câu của máy chủ khi đọc không thành công (rỗng ⇒ hiện câu gợi ý chung). */
  errorMessage = '';
  /** Bốn hàng nhãn — giá trị (đã dịch). */
  infoOptions: CtInfoOption[] = [];
  /** Ghi chú cảnh báo theo mức lệch; null = không hiện. */
  warning: NightAuditText | null = null;

  private loadSubscription?: Subscription;

  /** Dựng hộp: gắn service vào lớp nền hộp thoại; form rỗng (hộp chỉ đọc, không ô nhập). */
  constructor(
    dialogRef: MatDialogRef<NightAuditDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: null; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, NightAuditService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({});
  }

  /** Nạp dữ liệu khi mở hộp. */
  ngOnInit() {
    this.reload();
  }

  /** Huỷ lượt đọc còn đang bay khi đóng hộp. */
  ngOnDestroy() {
    this.loadSubscription?.unsubscribe();
  }

  /** Nút đầu hộp «Tải lại» (đọc lại — thành công không toast); khoá khi đang nạp. */
  get headerActions(): HeaderAction[] {
    return [{ label: this.translate.instant('night-audit.reload'), icon: 'refresh', click: () => this.reload(), disabled: this.loadState === 'loading' }];
  }

  /**
   * Đọc lại ngày hệ thống (huỷ lượt cũ nếu còn). Thành công ⇒ 'ready' hoặc 'empty'; máy chủ từ chối ⇒ 'error' kèm câu của máy chủ; lỗi HTTP ⇒ 'error' (interceptor chung đã báo). Dữ liệu cũ bị xoá để không đọc nhầm.
   */
  reload() {
    this.loadSubscription?.unsubscribe();
    this.loadState = 'loading';
    this.errorMessage = '';
    this.infoOptions = [];
    this.warning = null;
    this.loadSubscription = this.service.currentDate().subscribe({
      next: (res) => {
        const result = this.responseAdapter.mutation(res);
        const dto = this.responseAdapter.payload<NightAuditCurrentDateDTO>(res) ?? null;
        this.loadState = nightAuditViewState(result.ok, dto);
        if (this.loadState === 'error') this.errorMessage = result.message ?? '';
        if (this.loadState === 'ready' && dto) this.show(dto);
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Dựng bốn hàng (Khách sạn · Ngày hệ thống đậm · Ngày đồng hồ · Chênh lệch) và ghi chú cảnh báo. `isTranslate: false` vì nhãn đã dịch sẵn. */
  private show(dto: NightAuditCurrentDateDTO) {
    const lag = nightAuditLagText(dto.lagDays);
    this.infoOptions = [
      { label: this.translate.instant('night-audit.hotelName'), isTranslate: false, value: nightAuditHotelLabel(dto.hotelCode, dto.hotelName) },
      { label: this.translate.instant('night-audit.businessDate'), isTranslate: false, value: dto.businessDate, type: 'date', valueClass: 'g-text--strong' },
      { label: this.translate.instant('night-audit.clockDate'), isTranslate: false, value: dto.clockDate, type: 'date' },
      { label: this.translate.instant('night-audit.lagDays'), isTranslate: false, value: lag ? this.translate.instant(lag.key, lag.params) : null },
    ];
    this.warning = nightAuditLagWarning(dto.lagDays);
  }
}
