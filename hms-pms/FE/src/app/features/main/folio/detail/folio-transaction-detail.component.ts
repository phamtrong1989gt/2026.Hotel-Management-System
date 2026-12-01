// detail/folio-transaction-detail.component.ts — M2 «Hộp chi tiết giao dịch» (detail-dialog, dialog-xl, CHỈ ĐỌC — không Lưu, không Xoá; F-08-01 R-08-01-20). Ba nhóm ct-info (Phát sinh · Tiền · Liên kết) + bảng dòng sản phẩm;
// giao dịch đối ứng mở lại chính hộp này. Mọi lượt nạp dừng khi hộp đóng / khách sạn đổi (lessons #25). UI/UX: ct-info + g-table có sẵn, KHÔNG SCSS riêng.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { formatMoneyVi } from '@core/utils/money.util';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_CANCELLED_PAGE, FolioTransactionDetailDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { mustStop } from '../folio.util';

export interface FolioTransactionDetailData {
  id: number;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
}

@Component({
  selector: 'app-folio-transaction-detail',
  templateUrl: './folio-transaction-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioTransactionDetailComponent extends BaseDialogModuleComponent<FolioTransactionDetailDTO, never, FolioService> implements OnInit {
  override moduleName = 'Folio';
  override modulePrefix = 'folio';

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  tx: FolioTransactionDetailDTO | null = null;
  groups: { icon: string; titleKey: string; info: CtInfoOption[] }[] = [];

  private destroyed = false;
  private subscription?: Subscription;

  /** Gắn dịch vụ Folio cho hộp; hộp chỉ đọc nên form rỗng. */
  constructor(
    dialogRef: MatDialogRef<FolioTransactionDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioTransactionDetailData,
    injector: Injector,
  ) {
    super(injector, FolioService, dialogRef);
    this.form = this.fb.group({});
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; this.subscription?.unsubscribe(); });
  }

  /** Dựng nhãn ô và nạp dữ liệu đầu tiên của hộp. */
  ngOnInit(): void {
    this.reload();
  }

  /** Đổi khách sạn / tài khoản giữa chừng ⇒ đóng hộp (lessons #25). */
  protected override onContextChanged(): void {
    this.close();
  }

  /** Dựng tiêu đề hộp từ khoá dịch của chức năng. */
  get titleText(): string {
    return this.translate.instant('folio.detail.title', { id: this.data.id, service: this.tx?.serviceName ?? '' });
  }

  /** Nhãn trang: «HỦY» cho trang 100. */
  pageText(page: number): string { return page === FOLIO_CANCELLED_PAGE ? this.translate.instant('folio.pageTab.cancelled') : String(page); }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn; trống thì hiện dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Nạp giao dịch mới nhất theo Id (không có / khách sạn khác ⇒ «Dữ liệu không tồn tại»). */
  reload(): void {
    this.subscription?.unsubscribe();
    const turn = this.roleContext.currentDepartment;
    this.loadState = 'loading';
    this.subscription = this.service.transaction(this.data.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<FolioTransactionDetailDTO>(res) : null;
        if (!dto) {
          this.loadState = 'missing';
          this.errorMessage = outcome.message ?? '';
        } else {
          this.tx = dto;
          this.buildGroups(dto);
          this.loadState = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Mở chính hộp này cho một giao dịch liên kết (đối ứng / thay thế). */
  openOther(id: number): void {
    if (id === this.data.id) return;
    this.dialog.open(FolioTransactionDetailComponent, { data: { ...this.data, id }, autoFocus: false, panelClass: ['dialog-xl'] });
  }

  /** Ba nhóm thông tin chỉ đọc theo R-08-01-20. */
  private buildGroups(d: FolioTransactionDetailDTO): void {
    const t = (key: string) => this.translate.instant(key);
    const yes = (v: boolean) => t(v ? 'folio.yes' : 'folio.no');
    const dt = (v: string | null | undefined) => (v ? new Date(v).toLocaleString('vi-VN') : '—');
    this.groups = [
      {
        icon: 'event', titleKey: 'folio.detail.groupOrigin',
        info: [
          { label: t('folio.col.id'), value: d.id }, { label: t('folio.col.service'), value: d.serviceName }, { label: t('folio.col.room'), value: d.roomCode ?? '—' },
          { label: t('folio.detail.folio'), value: d.folioName }, { label: t('folio.col.page'), value: this.pageText(d.page) }, { label: t('folio.col.dateSystem'), value: dt(d.dateSystem).split(',')[0] },
          { label: t('folio.detail.shift'), value: d.shiftId ?? '—' }, { label: t('folio.col.createdUser'), value: d.createdUserName ?? '—' }, { label: t('folio.detail.createdDate'), value: dt(d.createdDate) },
        ] as CtInfoOption[],
      },
      {
        icon: 'payments', titleKey: 'folio.detail.groupMoney',
        info: [
          { label: t('folio.col.quantity'), value: d.quantity }, { label: t('folio.col.price'), value: this.money(d.price) }, { label: t('folio.col.totalDiscount'), value: this.money(d.totalDiscount) },
          { label: t('folio.col.totalFirstTax'), value: this.money(d.totalFirstTax) }, { label: t('folio.col.totalService'), value: this.money(d.totalService) }, { label: t('folio.col.totalTax'), value: this.money(d.totalTax) },
          { label: t('folio.col.total'), value: this.money(d.total) },
        ] as CtInfoOption[],
      },
      {
        icon: 'link', titleKey: 'folio.detail.groupLink',
        info: [
          { label: t('folio.detail.referentType'), value: d.referentType ?? '—' }, { label: t('folio.detail.postMode'), value: d.postMode ?? '—' }, { label: t('folio.detail.hasRealCash'), value: yes(d.hasRealCash) },
          { label: t('folio.detail.paymentRef'), value: d.paymentRef ?? '—' }, { label: t('folio.col.note'), value: d.note ?? '—' },
        ] as CtInfoOption[],
      },
    ];
  }
}
