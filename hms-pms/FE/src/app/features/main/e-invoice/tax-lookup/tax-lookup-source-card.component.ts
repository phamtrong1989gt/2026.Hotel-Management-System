// tax-lookup/tax-lookup-source-card.component.ts — thẻ «Nguồn tra cứu mã số thuế» trên trang «Cấu hình hoá đơn điện tử» (decisions #41; bản mẫu đã chốt 2026-12-15).
// DÙNG CHUNG mọi khách sạn: bảng nguồn theo thứ tự gọi + Thêm / Sửa (hộp) / Xoá (hỏi lại). Quyền là quyền RIÊNG của controller EInvoiceTaxLookup (cấp cho vai QUAN_TRI):
// FAIL-CLOSED — controller chưa khai trong danh mục quyền, hoặc người xem không có `Index` ⇒ KHÔNG hiện thẻ; hành động nào chưa có RoleAction thì coi là chưa được cấp (khoá giả).
// [Bảo mật] Danh sách và hộp sửa chỉ nhận TÊN khoá, không bao giờ nhận giá trị khoá (máy chủ không trả).

import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { CheckRolesDirective } from '@core/services/app.check-role';
import { RoleContextService } from '@core/services/role-context.service';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { TAX_LOOKUP_ROLE_ACTIONS, EInvoiceTaxLookupSourceDTO, TaxLookupDialogData, TaxLookupRoleAction } from './tax-lookup.model';
import { EInvoiceTaxLookupSourceDialogComponent } from './tax-lookup-source.dialog.component';
import { EInvoiceTaxLookupService } from './tax-lookup.service';
import { testTimeText } from './tax-lookup.util';

/** Id RoleController của nguồn tra cứu (script sso-126). */
const MODULE_NAME = 'EInvoiceTaxLookup';
const PREFIX = 'e-invoice.lookupSource';

@Component({
  selector: 'app-e-invoice-tax-lookup-source-card',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [EInvoiceTaxLookupService],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './tax-lookup-source-card.component.html',
})
export class EInvoiceTaxLookupSourceCardComponent implements OnInit {
  private readonly service = inject(EInvoiceTaxLookupService);
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(GSnackbarService);
  private readonly translate = inject(TranslateService);
  private readonly roleContext = inject(RoleContextService);
  private readonly destroyRef = inject(DestroyRef);
  private destroyed = false;

  readonly sources = signal<EInvoiceTaxLookupSourceDTO[]>([]);
  readonly loading = signal(false);
  readonly failed = signal(false);
  readonly busy = signal(false);

  readonly columns: readonly SimpleTableColumn<EInvoiceTaxLookupSourceDTO>[] = [
    { key: 'sortOrder', label: `${PREFIX}.orderShort`, width: '4rem', type: 'number', decimals: 0 },
    { key: 'name', label: `${PREFIX}.name`, width: '16rem', ellipsis: true },
    { key: 'url', label: `${PREFIX}.url`, ellipsis: true },
    { key: 'lastTest', label: `${PREFIX}.lastTest`, width: '13rem' },
    { key: 'isActive', label: 'e-invoice.status', width: '7rem' },
    { key: 'action', label: 'e-invoice.actions', width: '6rem', align: 'center' },
  ];
  readonly trackSource = (_index: number, row: EInvoiceTaxLookupSourceDTO): number => row.id;

  /** Đánh dấu thẻ đã huỷ khi rời trang để lệnh gọi muộn không ghi vào trạng thái. */
  constructor() {
    this.destroyRef.onDestroy(() => { this.destroyed = true; });
  }

  /** Nạp danh sách nguồn khi người xem có quyền Index. */
  ngOnInit(): void {
    if (this.canIndex) void this.load();
  }

  // ── Quyền (fail-closed) ───────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Controller đã khai trong danh mục quyền chưa. */
  private get controller(): { roleActions?: { actionName?: string; hashRole?: string | number }[] } | undefined {
    const controllers = this.roleContext.categoryData?.roleControllers;
    return Array.isArray(controllers) ? controllers.find((m: { id?: string }) => m?.id === MODULE_NAME) : undefined;
  }

  /** Mã quyền của một hành động; chưa có RoleAction ⇒ khoá giả (không ai có) — không bao giờ rỗng (rỗng = «không ràng buộc»). */
  private roleOf(action: TaxLookupRoleAction): string {
    const hash = this.controller?.roleActions?.find((a) => a?.actionName === action)?.hashRole;
    return hash ? String(hash) : `__no-role-${action}__`;
  }

  /** Có quyền hành động không; controller chưa khai trong danh mục quyền ⇒ không ai có (fail-closed). */
  private can(action: TaxLookupRoleAction): boolean {
    return !!this.controller && CheckRolesDirective.allowed(this.roleOf(action), this.roleContext.allowActions);
  }

  /** Được xem thẻ. */
  get canIndex(): boolean { return this.can('Index'); }
  /** Được thêm nguồn. */
  get canCreate(): boolean { return this.can('Create'); }
  /** Được sửa nguồn. */
  get canEdit(): boolean { return this.can('Edit'); }
  /** Được xoá nguồn. */
  get canDelete(): boolean { return this.can('Delete'); }

  /** Bộ mã quyền của controller truyền cho hộp (thiếu hành động ⇒ khoá giả). */
  private roleKey(): Record<string, string> {
    return Object.fromEntries(TAX_LOOKUP_ROLE_ACTIONS.map((a) => [a, this.roleOf(a)]));
  }

  // ── Nạp / thêm / sửa / xoá ────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Nạp danh sách nguồn theo thứ tự gọi; hỏng thì hiện khung lỗi có «Thử lại». */
  async load(): Promise<void> {
    if (this.loading()) return;
    this.loading.set(true);
    this.failed.set(false);
    try {
      const res = await firstValueFrom(this.service.list());
      if (this.destroyed) return;
      if (res?.status && Array.isArray(res.data)) this.sources.set(res.data);
      else this.failed.set(true);
    } catch {
      if (!this.destroyed) this.failed.set(true);
    } finally {
      if (!this.destroyed) this.loading.set(false);
    }
  }

  /** Chữ kết quả lần thử gần nhất kèm giờ. */
  testText(row: EInvoiceTaxLookupSourceDTO): string {
    return this.translate.instant(`${PREFIX}.${row.lastTestOk ? 'testOk' : 'testBad'}`, { at: testTimeText(row.lastTestAt) });
  }

  /** Mở hộp thêm (không tham số) hoặc sửa — sửa nạp lại một nguồn để có tên khoá đã lưu và bản mới nhất (`expectedUpdatedDate`). */
  async open(source?: EInvoiceTaxLookupSourceDTO): Promise<void> {
    if (this.busy() || (source ? !this.canEdit : !this.canCreate)) return;
    let current: EInvoiceTaxLookupSourceDTO | null = null;
    if (source) {
      this.busy.set(true);
      try {
        const res = await firstValueFrom(this.service.detail(source.id));
        current = res?.status && res.data ? res.data : null;
      } catch {
        current = null;
      } finally {
        if (!this.destroyed) this.busy.set(false);
      }
      if (this.destroyed) return;
      if (!current) { this.snack.error({ title: this.translate.instant(`${PREFIX}.loadFailed`) }); return; }
    }
    const dto: TaxLookupDialogData = { source: current, nextOrder: Math.max(0, ...this.sources().map((s) => s.sortOrder)) + 1 };
    const ref = this.dialog.open<EInvoiceTaxLookupSourceDialogComponent, { dto: TaxLookupDialogData; roleKey: Record<string, string> }, boolean | null>(
      EInvoiceTaxLookupSourceDialogComponent,
      { data: { dto, roleKey: this.roleKey() }, disableClose: true, autoFocus: false, panelClass: ['dialog-xl', 'pms-dialog-tall'] },
    );
    ref.afterClosed().subscribe((saved) => { if (saved && !this.destroyed) void this.load(); });
  }

  /** Hỏi xác nhận rồi xoá một nguồn. */
  remove(source: EInvoiceTaxLookupSourceDTO): void {
    if (this.busy() || !this.canDelete) return;
    this.dialog
      .open(ConfirmationDialogComponent, {
        data: this.translate.instant(`${PREFIX}.deleteConfirm`, { name: source.name }), disableClose: true, autoFocus: false, panelClass: 'dialog-confirmation',
      })
      .afterClosed()
      .subscribe((ok: unknown) => { if (ok) void this.doDelete(source); });
  }

  /** Gửi lệnh xoá, báo kết quả và nạp lại danh sách. */
  private async doDelete(source: EInvoiceTaxLookupSourceDTO): Promise<void> {
    this.busy.set(true);
    try {
      const res = await firstValueFrom(this.service.deleteSource(source.id));
      if (this.destroyed) return;
      if (res?.status) {
        this.snack.success({ title: this.translate.instant(`${PREFIX}.deleted`) });
        await this.load();
      } else {
        this.snack.error({ title: res?.message || this.translate.instant(`${PREFIX}.deleteFailed`) });
      }
    } catch {
      if (!this.destroyed) this.snack.error({ title: this.translate.instant(`${PREFIX}.deleteFailed`) });
    } finally {
      if (!this.destroyed) this.busy.set(false);
    }
  }
}
