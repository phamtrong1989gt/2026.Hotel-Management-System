// history/channel-sync-log.component.ts — «Nhật ký Hotel Link» (screens.yaml ChannelSyncLogDialog; F-16-08): danh sách chỉ đọc TRONG HỘP `dialog-2xl`, lọc ở tiêu đề cột và phân trang ở máy chủ (POST SearchLogs, 20 / 50 / 100).
// Nút dòng «Dữ liệu gửi nhận» (quyền Detail) vì hỗ trợ của Hotel Link đòi đúng dữ liệu đó khi lỗi.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import {
  BaseMainModuleComponent, TableColumnConfig, cellDateTime, cellNumber, cellPill, cellText, col, colAction, colStt, rowBtn,
} from '@ui/base/base-main-module.component';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { findDateRange, findText } from '@ui/table/g-cell-find/find.model';
import { SYNC_OP, SYNC_RESULT, SYNC_RESULT_PILL } from '../channel-sync.model';
import type { ChannelSyncLogDTO, ChannelSyncLogUserDTO } from '../channel-sync.model';
import { ChannelSyncService } from '../channel-sync.service';
import { ChannelSyncPayloadComponent } from './channel-sync-payload.component';

const PAGE_SIZES = [20, 50, 100];

@Component({
  selector: 'app-channel-sync-log',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent],
  providers: [ChannelSyncService],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-sync-log.component.html',
})
export class ChannelSyncLogComponent extends BaseMainModuleComponent<ChannelSyncLogDTO, ChannelSyncService> implements OnInit {
  override moduleName = 'ChannelSync';
  override modulePrefix = 'channel-sync';
  override tableColumnSettingKey = 'ChannelSyncLog';
  override pageSizeOptions = PAGE_SIZES;
  override isChangeUrl = false;   // không đọc / ghi URL của trang đứng sau hộp
  override isPathToParrams = false;
  override isAutoHeightTable = false;
  override heightTable = 420;

  private opItems: { id: number; name: string }[] = [];
  private resultItems: { id: number; name: string }[] = [];
  private userItems: ChannelSyncLogUserDTO[] = [];
  private readonly destroyRef = inject(DestroyRef);

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('at', { label: 'channel-sync.logAt', width: '150px', sortable: false, cell: cellDateTime(), find: { ...findDateRange({ compact: true }), param: 'at' } }),
    col('opText', { label: 'channel-sync.logOp', width: '185px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.opItems, isNumber: true, param: 'op' } }),
    col('user', { label: 'channel-sync.logUser', width: '170px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.userItems, isNumber: true, param: 'user' } }),
    col('range', { label: 'channel-sync.logRange', width: '170px', sortable: false, cell: cellText(), find: { ...findText({ maxLength: 100 }), param: 'range' } }),
    col('cells', { label: 'channel-sync.logCells', width: '80px', sortable: false, cell: cellNumber({ decimals: 0 }) }),
    col('result', { label: 'channel-sync.logResult', sortable: false, cell: cellPill(SYNC_RESULT_PILL), find: { type: 'select', items: () => this.resultItems, isNumber: true, param: 'result' } }),
    col('message', { label: 'channel-sync.logMessage', width: '180px', sortable: false, cell: cellText(), find: { ...findText({ maxLength: 200 }), param: 'message' } }),
    colAction(),
  ];

  constructor(
    injector: Injector,
    private readonly dialogRef: MatDialogRef<ChannelSyncLogComponent>,
    @Inject(MAT_DIALOG_DATA) public data: { roleKey: any },
  ) {
    super(injector, ChannelSyncService);
  }

  /** Cỡ trang mặc định 20 (máy chủ nhận tối đa 100). */
  protected override get defaultPageSize(): number { return PAGE_SIZES[0]; }

  /** FAIL-CLOSED quyền (RD-75) cho Index · Detail. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Detail']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Dựng nhãn ô chọn (dựng lại khi đổi ngôn ngữ), khởi tạo danh sách rồi nạp người chạy. */
  override ngOnInit() {
    this.buildTexts();
    super.ngOnInit();
    this.translate.onLangChange.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.buildTexts();
      this.cdr.markForCheck();
    });
    void this.loadUsers();
  }

  /** Đóng hộp. */
  close(): void { this.dialogRef.close(); }
  readonly runSearch = (): void => this.search();
  /** Khoá tham số của ô lọc cột. */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }
  /** Ghi giá trị ô lọc cột vào tham số tìm. */
  setFindValue(column: any, value: unknown): void { this.params[this.findKey(column)] = value; }

  /** Nút đầu hộp: Xoá bộ lọc. */
  get pageActions() {
    return [{ label: this.translate.instant('channel-sync.clearFilter'), icon: 'filter_alt_off', readSafe: true, click: () => this.setDefaultFind() }];
  }

  /** Hành động dòng: «Dữ liệu gửi nhận» (quyền Detail). */
  get rowActions() {
    const label = this.translate.instant('channel-sync.payload');
    return [rowBtn('code', (row: ChannelSyncLogDTO) => this.openPayload(row), { label, tooltip: label, role: this.roleKey.Detail, out: true })];
  }

  /** Mở hộp «Dữ liệu gửi nhận» của một dòng. */
  openPayload(row: ChannelSyncLogDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    this.dialog.open(ChannelSyncPayloadComponent, { data: { id: row.id }, autoFocus: 'dialog', panelClass: ['dialog-lg'] });
  }

  /** Người đã chạy có trong nhật ký, gồm «Tự động» (id 0). */
  private async loadUsers(): Promise<void> {
    try {
      const res = await firstValueFrom(this.service.logUsers());
      if (res?.status && res.data) this.userItems = res.data;
    } catch {
      return;   // interceptor chung đã báo; ô lọc để trống
    }
    this.cdr.markForCheck();
  }

  /** Chữ dựng bằng `instant` cho ô lọc chọn. */
  private buildTexts(): void {
    const t = (key: string): string => this.translate.instant(`channel-sync.${key}`);
    this.opItems = Object.values(SYNC_OP).map((id) => ({ id, name: t(`ops.${id}`) }));
    this.resultItems = Object.values(SYNC_RESULT).map((id) => ({ id, name: t(`results.${id}`) }));
  }
}
