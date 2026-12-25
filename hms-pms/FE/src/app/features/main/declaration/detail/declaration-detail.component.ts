// detail/declaration-detail.component.ts — M2 «Hộp chi tiết hồ sơ» (screens.yaml DeclarationDetail, detail-dialog `dialog-xl`, CHỈ ĐỌC, footer chỉ «Đóng»; F-07-01, quyền Detail).
// Dùng chung cho M1 / M4 / M7 / M12 (UI-07-02-8, UI-07-03-8, UI-07-04-7). Đầu hộp: tên khách (hoặc «Chưa có khách») + nút «Lịch sử» (nhật ký lõi của hồ sơ).
// Thân: ba nhóm ct-info (Khai báo · Trạng thái · Phiên bản; ô rỗng «—», cờ «Có» / «Không») + khối «Lịch sử đổi trạng thái» (SearchHistory, lưới con phân trang — R88; mới nhất trước).
// Số giấy tờ nguyên văn CHỈ hiện ở hộp này và lưới của đặc tả (D90); không ghi vào kho trình duyệt / nhật ký FE. Nạp g-skeleton · «Dữ liệu không tồn tại» · lỗi + «Thử lại».

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { cellDateTime } from '@ui/base/base-main-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { DeclarationDetailDTO, DeclarationHistoryDTO, DeclarationItemDTO } from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import { errorCodeKey, mustStop } from '../declaration.util';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Cỡ trang của lưới lịch sử. */
const HISTORY_PAGE_SIZE = 20;

/** Cột lưới lịch sử (screens.yaml DeclarationDetail child-grid). */
const HISTORY_COLUMNS: readonly SimpleTableColumn<DeclarationHistoryDTO>[] = [
  { key: 'stt', type: 'stt' },
  { key: 'createdDate', label: 'declaration.history.createdDate', cell: cellDateTime(), width: '10rem' },
  { key: 'fromStatus', label: 'declaration.history.fromStatus', width: '9rem' },
  { key: 'toStatus', label: 'declaration.history.toStatus', width: '9rem' },
  { key: 'triggerName', label: 'declaration.history.triggerName' },
  { key: 'createdUser', label: 'declaration.history.createdUser', width: '9rem' },
];

@Component({
  selector: 'app-declaration-detail',
  templateUrl: './declaration-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationDetailComponent extends BaseDialogModuleComponent<DeclarationItemDTO, never, DeclarationService> implements OnInit {
  override moduleName = 'Declaration';
  override modulePrefix = 'declaration';

  readonly historyColumns = HISTORY_COLUMNS;
  /** Khoá dòng lịch sử: Id dòng (không theo số thứ tự — đổi trang thì không vẽ nhầm). */
  readonly trackHistory = (_index: number, row: DeclarationHistoryDTO): number => row.id;

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  detail: DeclarationDetailDTO | null = null;
  declareInfo: CtInfoOption[] = [];
  stateInfo: CtInfoOption[] = [];
  versionInfo: CtInfoOption[] = [];

  /** Lịch sử: trang hiện tại (1-based), tổng dòng, trạng thái nạp. */
  history: DeclarationHistoryDTO[] = [];
  historyPage = 1;
  historyTotal = 0;
  historyState: 'loading' | 'ready' | 'error' = 'loading';

  private loadSub?: Subscription;
  private historySub?: Subscription;
  private destroyed = false;

  /** Gắn service và dialogRef vào lớp nền; form rỗng vì hộp chỉ đọc. */
  constructor(
    dialogRef: MatDialogRef<DeclarationDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: DeclarationItemDTO; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, DeclarationService, dialogRef);
    this.form = this.fb.group({});
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; this.loadSub?.unsubscribe(); this.historySub?.unsubscribe(); });
  }

  /** Mở hộp thì nạp hồ sơ (GetById) và trang đầu lịch sử (SearchHistory). */
  ngOnInit() {
    this.reload();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề: tên khách hoặc «Chưa có khách». */
  get titleText(): string {
    const row = this.detail ?? this.data.dto;
    return row?.fullName || this.translate.instant('declaration.noGuest');
  }

  /** Số trang lịch sử (tối thiểu 1). */
  get historyPages(): number { return Math.max(1, Math.ceil(this.historyTotal / HISTORY_PAGE_SIZE)); }

  /** Nạp lại hồ sơ + lịch sử trang 1. */
  reload(): void {
    this.loadSub?.unsubscribe();
    this.loadState = 'loading';
    this.errorMessage = '';
    const turn = this.roleContext.currentDepartment;
    this.loadSub = this.service.detail(this.data.dto.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<DeclarationDetailDTO>(res) : null;
        if (!dto) {
          this.loadState = 'missing';
          this.errorMessage = outcome.message ?? '';
        } else {
          this.show(dto);
          this.loadState = 'ready';
          this.loadHistory(1);
        }
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Nạp một trang lịch sử. */
  loadHistory(page: number): void {
    this.historySub?.unsubscribe();
    this.historyState = 'loading';
    const turn = this.roleContext.currentDepartment;
    this.historySub = this.service.searchHistory({ stayDeclarationId: this.data.dto.id, pageIndex: page, pageSize: HISTORY_PAGE_SIZE }).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const paged = this.responseAdapter.paged<DeclarationHistoryDTO>(res);
        this.history = paged.rows;
        this.historyTotal = paged.total;
        this.historyPage = page;
        this.historyState = 'ready';
        this.cdr.markForCheck();
      },
      error: () => { this.historyState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Nhãn trạng thái (trống ⇒ «—»). */
  statusText(status: number | null | undefined): string {
    return status === null || status === undefined ? '—' : this.translate.instant(`declaration.statuses.${status}`);
  }

  /** Người làm = TÊN máy chủ trả; chỉ mã 0 là «Hệ thống», người khác không tra được tên là «Không rõ» (không hiện mã tài khoản). */
  userText(userId: number | null | undefined, name: string | null | undefined): string {
    if (name) return name;
    return this.translate.instant(userId === 0 ? 'declaration.systemUser' : 'declaration.unknownUser');
  }

  /** Dựng ba nhóm chỉ đọc (nhãn đã dịch sẵn ⇒ `isTranslate: false`). */
  private show(dto: DeclarationDetailDTO): void {
    this.detail = dto;
    const yes = (v: boolean) => this.translate.instant(v ? 'declaration.yes' : 'declaration.no');
    const row = (key: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption =>
      ({ label: this.translate.instant(`declaration.${key}`), isTranslate: false, value: value === '' || value === undefined ? null : value, ...extra });
    const missing = [(dto.missingLabels ?? []).join(' · '), dto.birthdayHint ?? ''].filter(Boolean).join(' — ');
    const lastExportId = dto.lastExport?.id ?? dto.lastExportId;
    const lastExport = lastExportId ? this.translate.instant('declaration.detail.lastExportText', { id: lastExportId }) : null;
    const errorKey = errorCodeKey(dto.errorCode);
    this.declareInfo = [
      row('fullName', dto.fullName),
      row('nationalityName', dto.nationalityName),
      row('guestKind', dto.guestKind === null ? null : this.translate.instant(`declaration.guestKinds.${dto.guestKind}`)),
      row('identificationTypeName', dto.identificationTypeName),
      row('identificationCard', dto.identificationCard),
      row('arrivedAt', dto.arrivedAt, { type: 'datetime' }),
      row('departedOn', dto.departedOn, { type: 'date' }),
      row('roomCode', dto.roomCode),
      row('bookingReference', dto.bookingReference),
    ];
    this.stateInfo = [
      row('status', this.statusText(dto.status)),
      row('missingLabels', missing),
      row('deadline', dto.deadline, { type: 'datetime' }),
      row('lastExport', lastExport),
      row('lastExportedAt', dto.lastExportedAt, { type: 'datetime' }),
      row('errorCode', errorKey ? this.translate.instant(errorKey) : null),
      row('errorMessage', dto.errorMessage),
      row('declaredAt', dto.declaredAt, { type: 'datetime' }),
      row('declaredBy', dto.declaredBy === null || dto.declaredBy === undefined ? null : this.userText(dto.declaredBy, dto.declaredByName)),
      row('note', dto.note),
      row('checkinRevertedAt', dto.checkinRevertedAt, { type: 'datetime' }),
      row('isObsolete', yes(dto.isObsolete)),
      row('isPersonalDataCleared', yes(dto.isPersonalDataCleared)),
    ];
    this.versionInfo = [
      row('contentVersion', dto.contentVersion),
      row('exportedContentVersion', dto.exportedContentVersion),
      row('declaredContentVersion', dto.declaredContentVersion),
    ];
  }
}
