/**
 * notification-template.component.ts — M1 «Mẫu thông báo» (F-14-01, module #42): mẫu của khách sạn đang mở. Lưới + hàng tìm ở tiêu đề cột (Mã, Tên, Tiêu đề; Loại, Kênh chọn nhiều; Trạng thái) + chip trạng thái;
 * hàng loạt Bật (ghi ngay) · Tắt (hộp M7 khi còn quy tắc hoạt động dùng) · Xoá (hộp «Tôi hiểu…» + bảng kết quả của lõi). KHÔNG Xuất / Nhập Excel. Máy chủ kiểm lại mọi điều kiện.
 */
import { Component, Injector, ChangeDetectionStrategy, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { tap } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, editRow, bulkBtn, deleteBulk,
  cellName, cellText, cellCategory, cellBoolPill, cellCreatedDate, cellUpdatedDate, findText, findSelect,
} from '@ui/base/base-main-module.component';
import { createGuardedBulkConfirm, trackBusy } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { createBusyGuard } from '@ui/dialogs/count-confirm/count-confirm';
import { StatusOption } from '@ui/status-chips';
import {
  NOTIFICATION_CHANNEL_ICONS, NOTIFICATION_TEMPLATE_PAGE_SIZE, NotificationTemplateRow, NotificationTriggerCatalog,
} from './notification-template.model';
import { NotificationTemplateService } from './notification-template.service';
import { findTrigger, needsDeactivateConfirm } from './notification-template-form.util';
import { NotificationTemplateEditComponent } from './edit/notification-template-edit.component';

@Component({
  selector: 'app-notification-template',
  templateUrl: './notification-template.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [NotificationTemplateService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NotificationTemplateComponent extends BaseMainModuleComponent<NotificationTemplateRow, NotificationTemplateService> {
  override moduleName = 'NotificationTemplate';          // = id adm.RoleController đăng ký ở SSO (script sso-091) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'notification-template';

  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('code', { codeLength: 40, sticky: true, cell: cellName(), find: findText() }),   // mã mặc định dài tới 39 ký tự — không «…»
    col('name', { cell: cellText('strong'), find: findText() }),
    // Loại: tên + mã nhỏ đứng sau (UI-14-01-7). Dữ liệu ô = triggerName (suy từ danh mục) nên ô lọc PHẢI khai `param` (lessons #23).
    col('triggerCode', {
      field: 'triggerName', width: '260px',
      cell: cellText(undefined, { suffixText: { field: 'triggerCodeText', color: 'muted' } }),
      find: { ...findSelect('notificationTriggerCodes', { multi: true }), param: 'triggerCode' },
    }),
    col('channel', { width: '130px', cell: cellCategory('notificationChannels', { pill: true, icons: NOTIFICATION_CHANNEL_ICONS }), find: findSelect('notificationChannels', { multi: true }) }),
    col('subject', { cell: cellText(), find: findText() }),
    col('isActive', {
      width: '170px',
      cell: cellBoolPill('Hoạt động', 'Ngừng hoạt động', 'success', 'muted'),   // chữ trong ô vẽ nguyên văn (UI-14-01-3)
      find: { type: 'status' },   // ô lọc cờ của lõi với nhãn «Sử dụng / Không sử dụng»; tham số gửi đi như ô bool: isActive = 'true' | 'false'
    }),
    col('updatedDate', { width: '150px', cell: cellUpdatedDate() }),
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),   // UI-14-01-4: ≤ 8 cột hiện mặc định
    colAction(),
  ];

  private readonly destroyRef = inject(DestroyRef);
  private catalog: NotificationTriggerCatalog[] = [];

  /** Quyền khai ở SSO mà vai trò không giữ ⇒ đặt khoá giả để nút bị gỡ. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Nối hàng chip trạng thái (cờ isActive) và nạp danh mục loại thông báo. */
  constructor(injector: Injector) {
    super(injector, NotificationTemplateService);
    this.initStatusChips({ param: 'isActive', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
    this.loadCatalog();
  }

  /** Nạp danh mục loại thông báo một lần để hiện tên + mã dưới cột Loại; lỗi thì ô giữ tên theo danh mục dùng chung. */
  private loadCatalog(): void {
    this.service.catalog().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        this.catalog = res?.status ? res.data ?? [] : [];
        this.decorateRows();
      },
      error: () => { /* interceptor chung đã báo */ },
    });
  }

  /** Hai chip Hoạt động / Ngừng hoạt động. */
  private flagOptions(): StatusOption[] {
    return [
      { id: 1, name: this.translate.instant('notification-template.chipActive') },
      { id: 0, name: this.translate.instant('notification-template.chipInactive') },
    ];
  }

  /**
   * Sắp theo cột Loại: lớp nền gửi `col.field` (= `triggerName`, chỉ có ở giao diện) nên máy chủ sẽ bỏ qua. Đưa tên thuộc tính thật `TriggerCode` — khác hoa thường với key cột nên lớp nền gửi nguyên.
   */
  override handleSortData(e: any): void {
    super.handleSortData(e?.active === 'triggerCode' ? { ...e, active: 'TriggerCode' } : e);
  }

  /** Mặc định 50 dòng mỗi trang. */
  protected override get defaultPageSize(): number { return NOTIFICATION_TEMPLATE_PAGE_SIZE; }

  /** Sau mỗi lượt tải lưới: gắn tên và mã loại cho từng dòng. */
  override afterLoadData(): void {
    this.decorateRows();
  }

  /** Điền triggerName / triggerCodeText của dòng từ danh mục (thiếu thì lấy tên ở danh mục dùng chung). */
  private decorateRows(): void {
    for (const row of (this.listData ?? []) as NotificationTemplateRow[]) {
      const trigger = findTrigger(this.catalog, row.triggerCode);
      row.triggerName = trigger?.name
        ?? (this.categoryData?.notificationTriggerCodes ?? []).find((x: any) => Number(x.id) === Number(row.triggerCode))?.name
        ?? String(row.triggerCode);
      row.triggerCodeText = trigger?.code ?? '';
    }
  }

  /** Nút đầu trang: Thêm mới, Lịch sử, nút chung, trợ giúp. */
  get pageActions() {
    return [
      addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Nút trên dòng: Sửa, Lịch sử. */
  get rowActions() {
    return [
      editRow((el: NotificationTemplateRow) => this.openEditDialogLocal(el), this.roleKey.Edit),
      this.historyRowAction,
    ];
  }

  /** Menu hàng loạt: Bật, Tắt, Xoá (phá huỷ đặt cuối). */
  get bulkActions() {
    return [
      bulkBtn('toggle_on', this.translate.instant('notification-template.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }),
      bulkBtn('toggle_off', this.translate.instant('notification-template.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('notification-template.bulkDelete') },
    ];
  }

  /** Tên dòng ở bảng kết quả hàng loạt: «Mã – Tên». */
  protected override bulkItemName(item: any): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : (item?.name ?? item?.code ?? item?.id);
  }

  /** Mở hộp thêm / sửa (dialog-lg). */
  openEditDialogLocal(data: NotificationTemplateRow | null) {
    super.openEditDialog(NotificationTemplateEditComponent, data, 'dialog-lg');
  }

  // ── BẬT hàng loạt: ghi ngay, không hộp (R-14-01-36). ──
  private readonly activateBusy = createBusyGuard();

  /** Bật các dòng đã chọn ngay, không hộp xác nhận (gọi BatchActivate). */
  async bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('notification-template.bulkActivate');
    await this.activateBusy.run(() => this.runBulk(label, ids, (rows) => trackBusy(this.activateBusy, this.service.batchActivate(rows))));
  }

  // ── TẮT hàng loạt (R-14-01-37): đếm quy tắc hoạt động TRƯỚC; danh sách khác rỗng ⇒ MỘT hộp M7, xác nhận mới gửi confirmInUse; rỗng ⇒ tắt thẳng. ──
  private readonly deactivateGate = createGuardedBulkConfirm();

  /** Tắt các dòng đã chọn: đếm quy tắc đang dùng, cần thì hỏi M7 rồi mới gọi BatchDeactivate. */
  async bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('notification-template.bulkDeactivate');
    let needsConfirm = false;   // có mẫu cần cảnh báo ⇒ chỉ chạy `proceed` khi người dùng đã bấm Xác nhận
    await this.deactivateGate.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows).pipe(tap((res) => { needsConfirm = needsDeactivateConfirm(res); })),
      i18nPrefix: 'notification-template.confirm.deactivateBulk',
      titleParams: { n: ids.length },
      lineParams: (row) => ({ code: row.code, n: row.count }),
      proceed: (track) => this.runBulk(label, ids, (rows) => track(this.service.batchDeactivate(rows, needsConfirm))),
    });
  }

  /** Id các dòng đang chọn trong trang. */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: NotificationTemplateRow) => x.id);
  }
}
