/**
 * notification-rule.component.ts — M1 «Quy tắc thông báo» (F-14-02, module #43 đợt 1): quy tắc của khách sạn đang mở. Lưới + hàng tìm ở tiêu đề cột (Loại, Kênh chọn nhiều; Mẫu là ô chữ; Trạng thái) + chip trạng thái;
 * hàng loạt Bật (cảnh báo do MÁY CHỦ trả ⇒ MỘT hộp xác nhận rồi gửi lại kèm cờ) · Tắt (ghi ngay) · Xoá (hộp «Tôi hiểu…» + bảng kết quả của lõi). KHÔNG Xuất / Nhập Excel. Máy chủ kiểm lại mọi điều kiện.
 * Dòng đăng ký của module khác chỉ đọc: không nút Sửa, bấm đúp không mở hộp (R-14-02-16).
 */
import { Component, Injector, ChangeDetectionStrategy, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Observable, firstValueFrom, from, of, switchMap } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, editRow, bulkBtn, deleteBulk,
  cellText, cellCategory, cellBoolPillPreset, cellCreatedDate, cellUpdatedDate, findText, findSelect,
} from '@ui/base/base-main-module.component';
import { ConfirmationDialogComponent, type ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { countConfirmDialogConfig } from '@ui/dialogs/count-confirm/count-confirm';
import { createBusyGuard } from '@ui/dialogs/count-confirm/count-confirm';
import type { ContextChange } from '@core/services/role-context.service';
import { StatusOption } from '@ui/status-chips';
import {
  NOTIFICATION_CHANNEL_ICONS, NOTIFICATION_RULE_PAGE_SIZE, NotificationRuleCatalog, NotificationRuleRow,
} from './notification-rule.model';
import { NotificationRuleService } from './notification-rule.service';
import { bulkNeedsConfirm, canSendConfirmedBulk, findTrigger, isEditable, leadText, ruleDisplayName } from './notification-rule-form.util';
import { NotificationRuleEditComponent } from './edit/notification-rule-edit.component';

@Component({
  selector: 'app-notification-rule',
  templateUrl: './notification-rule.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [NotificationRuleService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NotificationRuleComponent extends BaseMainModuleComponent<NotificationRuleRow, NotificationRuleService> {
  override moduleName = 'NotificationRule';          // = id adm.RoleController đăng ký ở SSO (script sso-093) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'notification-rule';

  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Loại: tên + mã nhỏ đứng sau (dòng đăng ký: nhãn «Đăng ký của module khác»). Dữ liệu ô = triggerName (suy từ danh mục) nên ô lọc PHẢI khai `param` (lessons #23).
    col('triggerCode', {
      field: 'triggerName', width: '380px', sticky: true,
      cell: cellText(undefined, { suffixText: { field: 'triggerSuffix', color: 'muted' } }),
      find: { ...findSelect('notificationTriggerCodes', { multi: true }), param: 'triggerCode' },
    }),
    col('isActive', {
      cell: cellBoolPillPreset('inUse', 'success', 'muted'),   // «Sử dụng / Ngừng sử dụng» (dev 2026-12-24 chốt review UX D13) — nhãn dịch qua base.pill.*
      find: { type: 'status', trueLabel: 'base.pill.inUse', falseLabel: 'base.pill.notInUse' },   // ô lọc cờ của lõi, nhãn «Sử dụng / Ngừng sử dụng»; tham số gửi đi như ô bool: isActive = 'true' | 'false'
    }),
    col('channel', { width: '120px', cell: cellCategory('notificationChannels', { pill: true, icons: NOTIFICATION_CHANNEL_ICONS }), find: findSelect('notificationChannels', { multi: true }) }),
    // Mẫu: «Mã — Tên» + nhãn cam «ngừng hoạt động» khi mẫu tắt (R-14-02-6). Ô lọc chữ gửi `templateText` (máy chủ tìm theo Mã / Tên mẫu) — lessons #23.
    col('templateId', {
      field: 'templateText',
      cell: cellText(undefined, { suffixText: { field: 'templateSuffix', color: 'warn' } }),
      find: { ...findText(), param: 'templateText' },
    }),
    col('leadOffset', { hidden: true, field: 'leadText', width: '120px', cell: cellText() }),
    // Giờ gửi HH:mm do máy chủ trả sẵn dạng chữ; hiện bằng ô chữ của cột phụ `sendAtText` (gate UI-07 chưa nhận `cellTime`) — sắp vẫn theo cột thật (handleSortData).
    col('sendAtTime', { hidden: true, field: 'sendAtText', width: '110px', cell: cellText() }),
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),   // D13: Ngày tạo / Ngày sửa ẩn mặc định
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),   // ≤ 8 cột hiện mặc định
    colAction(),
  ];

  private readonly destroyRef = inject(DestroyRef);
  private catalog: NotificationRuleCatalog[] = [];
  /** Trang đã đóng (rời trang): việc chờ hộp cảnh báo không được gửi tiếp (lessons #25). */
  private closed = false;

  /** Đơn vị của vai trò đang dùng ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Số thứ tự lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (hộp cảnh báo, «thử lại» của lô) không được ghi tiếp (lessons #25). */
  private hotelTurn = 0;

  /** Quyền khai ở SSO mà vai trò không giữ ⇒ đặt khoá giả để nút bị gỡ. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Nối hàng chip trạng thái (cờ isActive) và nạp danh mục loại thông báo. */
  constructor(injector: Injector) {
    super(injector, NotificationRuleService);
    this.destroyRef.onDestroy(() => (this.closed = true));
    this.startStatusChips();
    this.loadCatalog();
  }

  /** Bật (hoặc dựng lại từ đầu) hàng chip trạng thái. */
  private startStatusChips(): void {
    this.initStatusChips({ param: 'isActive', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Nạp danh mục loại thông báo một lần để hiện tên + mã dưới cột Loại và đơn vị cột Số nhắc; lỗi thì ô giữ tên theo danh mục dùng chung. */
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
      { id: 1, name: this.translate.instant('notification-rule.chipActive') },
      { id: 0, name: this.translate.instant('notification-rule.chipInactive') },
    ];
  }

  /**
   * Ngữ cảnh đổi tại chỗ (A-83): chỉ `account`. Cùng đơn vị ⇒ tải lại lưới. Đổi đơn vị ⇒ khách sạn khác: tăng lượt, bỏ NGAY dòng + lựa chọn + số đếm của khách sạn cũ, xoá bộ lọc cũ và tải lại.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    const department = this.roleContext.currentDepartment;
    if (department === this.loadedDepartment) {
      this.search();
      return;
    }
    this.loadedDepartment = department;
    this.hotelTurn++;
    this.listData = [];
    this.selection.clear();
    if (this.paginator) this.paginator.length = 0;
    this.startStatusChips();
    this.setDefaultFind();
  }

  /** Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: đã đổi khách sạn ⇒ không gọi gì; còn đúng lượt ⇒ gọi như thường. */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    return turn === this.hotelTurn ? call() : EMPTY;
  }

  /** Mọi hộp xác nhận hàng loạt của lớp nền (Xoá hàng loạt): đồng ý hoặc «thử lại» sau khi đã đổi khách sạn thì KHÔNG gửi Id của khách sạn cũ. */
  protected override confirmBulk(label: string, dialogData: any, apiCall: (ids: any[], note?: string) => Observable<any>): void {
    const turn = this.hotelTurn;
    super.confirmBulk(label, dialogData, (ids, note) => this.sameTurn(turn, () => apiCall(ids, note)));
  }

  /**
   * Sắp theo cột Loại / Số nhắc / Giờ gửi: lớp nền gửi `col.field` (= `triggerName` / `leadText` / `sendAtText`, chỉ có ở giao diện) nên máy chủ sẽ bỏ qua. Đưa tên thuộc tính thật — khác hoa thường với key cột nên lớp nền gửi nguyên.
   */
  override handleSortData(e: any): void {
    const real: Record<string, string> = { triggerCode: 'TriggerCode', leadOffset: 'LeadOffset', sendAtTime: 'SendAtTime' };
    super.handleSortData(real[e?.active] ? { ...e, active: real[e.active] } : e);
  }

  /** Mặc định 50 dòng mỗi trang. */
  protected override get defaultPageSize(): number { return NOTIFICATION_RULE_PAGE_SIZE; }

  /** Sau mỗi lượt tải lưới: gắn chữ dựng ở giao diện cho từng dòng. */
  override afterLoadData(): void {
    this.decorateRows();
  }

  /** Điền triggerName / triggerSuffix / templateText / templateSuffix / leadText / sendAtText của dòng từ danh mục và dữ liệu mẫu đi kèm. */
  private decorateRows(): void {
    const labels = {
      day: this.translate.instant('notification-rule.unitDay'),
      minute: this.translate.instant('notification-rule.unitMinute'),
      none: this.translate.instant('notification-rule.none'),
    };
    for (const row of (this.listData ?? []) as NotificationRuleRow[]) {
      const trigger = findTrigger(this.catalog, row.triggerCode);
      row.triggerName = trigger?.name
        ?? (this.categoryData?.notificationTriggerCodes ?? []).find((x: any) => Number(x.id) === Number(row.triggerCode))?.name
        ?? row.triggerCodeText;
      row.triggerSuffix = row.isRegistered ? this.translate.instant('notification-rule.registered') : (trigger?.code ?? row.triggerCodeText ?? '');
      row.templateText = row.templateCode ? `${row.templateCode} — ${row.templateName ?? ''}` : this.translate.instant('notification-rule.none');
      row.templateSuffix = row.templateIsActive === false ? this.translate.instant('notification-rule.templateInactive') : '';
      row.leadText = row.isRegistered ? labels.none : leadText(trigger?.leadUnit, row.leadOffset, labels);
      row.sendAtText = row.sendAtTime || labels.none;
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

  /** Nút trên dòng: Sửa (không có ở dòng đăng ký), Lịch sử. */
  get rowActions() {
    return [
      { ...editRow((el: NotificationRuleRow) => this.openEditDialogLocal(el), this.roleKey.Edit), show: (el: NotificationRuleRow) => isEditable(el) },
      { ...this.historyRowAction, out: true },
    ];
  }

  /** Menu hàng loạt: Bật, Tắt, Xoá (phá huỷ đặt cuối). */
  get bulkActions() {
    return [
      bulkBtn('toggle_on', this.translate.instant('notification-rule.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }),
      bulkBtn('toggle_off', this.translate.instant('notification-rule.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('notification-rule.bulkDelete') },
    ];
  }

  /** Tên dòng ở bảng kết quả hàng loạt: «Loại — Kênh». */
  protected override bulkItemName(item: any): string {
    const channel = (this.categoryData?.notificationChannels ?? []).find((x: any) => Number(x.id) === Number(item?.channel))?.name;
    return ruleDisplayName({ triggerName: item?.triggerName, triggerCodeText: item?.triggerCodeText, channelName: channel, id: item?.id });
  }

  /** Mở hộp thêm / sửa (dialog-lg); dòng đăng ký của module khác không mở (R-14-02-16). */
  openEditDialogLocal(data: NotificationRuleRow | null) {
    if (data && !isEditable(data)) return;
    super.openEditDialog(NotificationRuleEditComponent, data, 'dialog-lg');
  }

  // ── BẬT hàng loạt (R-14-02-74): gửi không cờ; máy chủ trả cảnh báo (Field = ConfirmWarnings) ⇒ MỘT hộp M6, Xác nhận mới gửi lại kèm cờ, Từ chối ⇒ không bật dòng nào. ──
  private readonly activateBusy = createBusyGuard();

  /** Bật các dòng đã chọn: gửi không cờ, cần thì hỏi cảnh báo rồi gửi lại kèm cờ. Đổi khách sạn giữa chừng ⇒ không gửi tiếp. */
  async bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('notification-rule.bulkActivate');
    const turn = this.hotelTurn;
    await this.activateBusy.run(async () => this.runBulk(label, ids, (rows) => this.sameTurn(turn, () =>
      this.service.batchActivate(rows, false).pipe(
        switchMap((res) => {
          const reply = this.responseAdapter.mutation(res);
          if (!bulkNeedsConfirm({ ok: reply.ok, field: reply.field, message: reply.message })) return of(res);
          // Hỏi trong lúc hộp mở: người dùng đổi khách sạn thì đồng ý cũng KHÔNG gửi (lessons #25); Từ chối ⇒ EMPTY (không ghi, giữ lựa chọn).
          return from(this.askWarnings(reply.message, 'warningsBulk')).pipe(
            switchMap((ok) => (canSendConfirmedBulk(ok, { closed: this.closed, turnMatches: turn === this.hotelTurn }) ? this.service.batchActivate(rows, true) : EMPTY)),
          );
        }),
      ))));
  }

  /** Tắt các dòng đã chọn ngay, không cảnh báo (R-14-02-74). */
  bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const turn = this.hotelTurn;
    this.runBulk(this.translate.instant('notification-rule.bulkDeactivate'), ids, (rows) => this.sameTurn(turn, () => this.service.batchDeactivate(rows)));
  }

  /** M6 «Xác nhận cảnh báo» (Xác nhận / Từ chối): `message` = các câu của máy chủ, mỗi câu một dòng. */
  private async askWarnings(message: string | undefined, titleKey: 'warningsBulk'): Promise<boolean> {
    const t = (key: string) => this.translate.instant(`notification-rule.confirm.${key}`);
    const data: ConfirmationDialogData = { title: t(`${titleKey}.title`), message: message ?? '', variant: 'warn', okLabel: t('ok'), cancelLabel: t('cancel') };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, ...countConfirmDialogConfig() });
    return (await firstValueFrom(ref.afterClosed(), { defaultValue: false })) === true;
  }

  /** Id các dòng đang chọn trong trang. */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: NotificationRuleRow) => x.id);
  }
}
