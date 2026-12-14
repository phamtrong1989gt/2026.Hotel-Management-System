// ticket-price-early-late.component.ts — trang «Phụ phí đến sớm và về muộn» (screens.yaml TicketPriceEarlyLateBoard; ui-design.md — dev chốt 2026-12-14): MỘT màn hai cột thay danh sách tiêu đề + các hộp.
// Trái: ô «Nhóm đối tác» + loại phòng. Phải: MỘT lưới mốc giờ × bảy thứ chia hai phần «Đến sớm» / «Về muộn», lưu CẢ BẢNG một lần (SaveTable), xoá bảng (DeleteTable).
// Route `ticket-price-early-late` = RouterLink SSO (script sso-085); rời trang khi còn sửa dở thì hỏi.
// NẠP: giữ bản đang hiện trong lúc đọc lại (mở lại màn vẽ bản chụp đã lưu trước); bảng không đổi giữ nguyên đối tượng nên ô đang gõ không mất.
// ĐỔI KHÁCH SẠN (lessons #25): bỏ toàn bộ dữ liệu của khách sạn cũ, câu trả lời của lượt cũ bị bỏ qua.
// Kế thừa BaseMainModuleComponent để có g-header / roleKey / lịch sử — KHÔNG lưới (isStaticData).

import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Injector, OnDestroy, OnInit, inject, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { Observable, Subscription, finalize, firstValueFrom } from 'rxjs';
import { ApiResponseData } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig } from '@ui/base/base-main-module.component';
import { historyRoleKey } from '@ui/base/object-history';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import type { ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import type { HasUnsavedChanges } from '@ui/dialogs/unsaved-changes/unsaved-changes';
import { confirmDiscard, warnBeforeUnload } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { editStamp, isStaleReply, sameHotel } from '../../shared/catalog-edit-stamp.util';
import type { SaveTicketPriceEALTableCommand, TicketPriceEALBoardDTO, TicketPriceEALTableDTO } from './ticket-price-early-late.model';
import { TicketPriceEarlyLateService } from './ticket-price-early-late.service';
import { TicketPriceEarlyLateSnapshot } from './ticket-price-early-late.snapshot';
import { activeRival, draftTable, groupChoices, keepUnchanged, roomViews, sameTiers, savePayload, tableOf, viewOf, withSaved } from './ticket-price-early-late.util';
import type { TpelView } from './ticket-price-early-late.util';
import type { TpelBoardSave, TpelRoomView, TpelSetting, TpelTable } from './parts/tpel-board.model';
import { TpelPriceBoardComponent } from './parts/tpel-price-board.component';
import { TpelRoomListComponent } from './parts/tpel-room-list.component';

@Component({
  selector: 'app-ticket-price-early-late',
  templateUrl: './ticket-price-early-late.component.html',
  styleUrl: './ticket-price-early-late.component.scss',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, TpelRoomListComponent, TpelPriceBoardComponent],
  providers: [TicketPriceEarlyLateService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class TicketPriceEarlyLateComponent
  extends BaseMainModuleComponent<TicketPriceEALTableDTO, TicketPriceEarlyLateService>
  implements OnInit, OnDestroy, HasUnsavedChanges {

  override moduleName = 'TicketPriceEarlyLate';            // = id adm.RoleController đăng ký ở SSO (script sso-085) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'ticket-price-early-late';
  override isChangeUrl = false;
  override isPathToParrams = false;
  override isStaticData = true;
  override columnConfigs: TableColumnConfig[] = [];

  private readonly pageDestroyRef = inject(DestroyRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly snapshot = inject(TicketPriceEarlyLateSnapshot);
  private readonly board = viewChild(TpelPriceBoardComponent);
  /** Đóng / tải lại tab khi còn giá chưa lưu ⇒ trình duyệt hỏi. */
  private readonly stopUnloadWarning = warnBeforeUnload(this);

  /** Dữ liệu đang hiện; null = chưa có gì để vẽ (đang nạp lần đầu / lỗi). */
  boardData: TicketPriceEALBoardDTO | null = null;
  loadFailed = false;
  errorMessage = '';
  /** Đang đọc từ máy chủ. */
  updating = false;
  /** Đang hiện dữ liệu cũ (bản chụp / nhóm trước) trong lúc chờ ⇒ khoá thao tác. */
  frozen = false;
  saving = false;

  /** Lượt đọc: câu trả lời của lượt cũ bị bỏ qua. */
  private turn = 0;
  /** Đơn vị của vai trò ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị (A-83). */
  private department = this.roleContext.currentDepartment;
  private groupId: number | null = null;
  roomId: number | null = null;
  private tableId: number | null = null;
  /** Bảng mới chưa lưu (id = 0). */
  private draft: TpelView | null = null;
  /** Bảng của nhóm đang xem ở dạng hai phần; đối tượng đứng yên khi bản máy chủ không đổi (lưới không dựng lại). */
  private tables: TpelView[] = [];
  private loadSubscription?: Subscription;

  // Phần suy ra — dựng ở `sync()` để tham chiếu đứng yên giữa hai lần đổi.
  roomViews: TpelRoomView[] = [];
  roomTables: TpelView[] = [];
  current: TpelView | null = null;
  roomName = '';
  groupName = '';
  /** Loại phòng và nhóm đang xem còn Sử dụng ⇒ được tạo bảng mới (R-04-03-2). */
  canCreate = false;
  choices: { id: number; name: string }[] = [];
  setting: TpelSetting = { hourTierMode: 0, graceMinutes: 0, checkInTime: '', checkOutTime: '' };

  /** Bắt buộc ⇒ ô chọn của lõi không chèn mục trống. */
  readonly filterForm = new FormGroup({ partnerGroupId: new FormControl<number | null>(null, Validators.required) });
  /** Dựng qua hàm của lõi để cờ bắt buộc đọc từ validator. */
  readonly groupOptions = Object.assign(this.appCommon.getControlOptionsByName(this.filterForm, 'partnerGroupId')!, { label: 'ticket-price-early-late.board.group' });

  /** Dựng trang: gắn service vào lớp nền (quyền, hộp thoại, lịch sử). */
  constructor(injector: Injector) {
    super(injector, TicketPriceEarlyLateService);
  }

  /** FAIL-CLOSED quyền (RD-75): quyền spec khai mà DB chưa có RoleAction nhận khoá giả để nút không hiện cho mọi người. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Lớp nền lo quyền; CHỈ khi có quyền xem mới đọc dữ liệu. */
  override ngOnInit() {
    super.ngOnInit();
    this.filterForm.controls.partnerGroupId.valueChanges.pipe(takeUntilDestroyed(this.pageDestroyRef)).subscribe((id) => void this.pickGroup(id));
    if (this.canView) void this.load(null);
  }

  /** Huỷ lượt đọc còn đang bay khi rời trang. */
  ngOnDestroy() {
    this.turn++;
    this.loadSubscription?.unsubscribe();
  }

  /** Quyền xem (Index). */
  get canView(): boolean { return this.hasRole(this.roleKey.Index); }
  /** Quyền sửa (Edit). */
  get canEdit(): boolean { return this.hasRole(this.roleKey.Edit); }
  /** Quyền xoá (Delete): bỏ mốc đang có, xoá bảng. */
  get canDelete(): boolean { return this.hasRole(this.roleKey.Delete); }
  /** Quyền xem nhật ký hành động. */
  get canHistory(): boolean { return this.hasRole(historyRoleKey(this.roleContext)); }

  /** Đầu trang: Lịch sử · Trợ giúp. */
  get pageActions() {
    return [
      { ...this.historyPageAction, out: true },
      this.baseHelpAction,
    ];
  }

  /** Rời trang khi còn giá đã gõ chưa lưu ⇒ route hỏi (`unsavedChangesGuard`). */
  hasUnsavedChanges(): boolean {
    return this.canEdit && !!this.board()?.hasTypedChanges;
  }

  /**
   * Đọc dữ liệu của nhóm `groupId` (null = máy chủ chọn). Đang có bản hiện thì giữ nguyên trong lúc đọc; lần đầu vẽ bản chụp đã lưu nếu có.
   * Tác dụng phụ: GET GetBoard; ghi bản chụp.
   */
  async load(groupId: number | null = this.groupId): Promise<void> {
    const turn = ++this.turn;
    this.loadSubscription?.unsubscribe();
    if (!this.boardData) {
      const saved = this.snapshot.read(this.owner);
      if (saved && (groupId === null || saved.partnerGroupId === groupId)) {
        this.apply(saved);
        this.frozen = true;
      }
    }
    this.loadFailed = false;
    this.updating = true;
    this.cdr.markForCheck();
    const res = await new Promise<unknown>((resolve) => {
      // `finalize` chạy cả khi bị lượt sau huỷ ⇒ lời hứa của lượt cũ vẫn xong (nơi đang chờ không treo).
      this.loadSubscription = this.service.getBoard(groupId ?? this.groupId).pipe(   // bản chụp vừa vẽ đã đặt nhóm ⇒ đọc lại đúng nhóm đó
        takeUntilDestroyed(this.pageDestroyRef), finalize(() => resolve(null))).subscribe({
        next: (value) => resolve(value),
        error: () => undefined,   // lỗi mạng / HTTP: interceptor chung đã báo
      });
    });
    if (turn !== this.turn) return;
    const outcome = res ? this.responseAdapter.mutation(res) : null;
    const dto = outcome?.ok ? this.responseAdapter.payload<TicketPriceEALBoardDTO>(res) : null;
    this.updating = false;
    this.frozen = false;
    if (dto) {
      this.snapshot.save(this.owner, dto);
      this.apply(dto);
    } else {
      this.fail(outcome?.message ?? '');
    }
    this.cdr.markForCheck();
  }

  /** Chọn loại phòng ở cột trái (còn sửa dở thì hỏi trước). */
  async selectRoom(id: number): Promise<void> {
    if (id === this.roomId || !(await this.canLeave())) return;
    this.roomId = id;
    this.tableId = null;
    this.draft = null;
    this.sync();
  }

  /** Chọn bảng khác của cùng loại phòng. */
  async pickTable(id: number): Promise<void> {
    if (id === this.current?.id || !(await this.canLeave())) return;
    this.tableId = id;
    this.draft = null;
    this.sync();
  }

  /** Mở bảng mới (chưa ghi gì) cho loại phòng đang chọn và đưa con trỏ vào ô giá đầu. */
  createTable(): void {
    const groupId = this.boardData?.partnerGroupId;
    if (!this.canEdit || !this.canCreate || !groupId || this.roomId === null) return;
    this.draft = draftTable(this.roomId, groupId, this.roomName, this.groupName, this.tables);
    this.sync();
    this.cdr.detectChanges();
    this.host.nativeElement.querySelector<HTMLInputElement>('app-tpel-price-board ct-money input')?.focus();
  }

  /** «Thêm bảng khác» khi loại phòng đã có bảng. */
  async addTable(): Promise<void> {
    if (await this.canLeave()) this.createTable();
  }

  /** Bảng mới chưa lưu ⇒ bỏ; bảng đã lưu ⇒ hỏi một lần rồi xoá cả bảng lẫn mốc. */
  async removeTable(): Promise<void> {
    const table = this.current;
    if (!table || this.saving) return;
    if (!table.id) {
      if (!(await this.canLeave())) return;
      this.draft = null;
      this.sync();
      return;
    }
    if (!this.canDelete) return;
    const department = this.department;
    const tiers = table.early.length + table.late.length;
    const data: ConfirmationDialogData = {
      title: this.translate.instant('ticket-price-early-late.board.confirm.remove.title', { name: table.name }),
      message: tiers ? this.translate.instant('ticket-price-early-late.board.confirm.remove.message', { n: tiers }) : this.translate.instant('ticket-price-early-late.board.confirm.remove.messageEmpty'),
      okLabel: this.translate.instant('ticket-price-early-late.board.removeTable'),
      cancelLabel: this.translate.instant('ticket-price-early-late.confirm.cancel'),
      variant: 'warn',
    };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    if (!(await firstValueFrom(ref.afterClosed())) || department !== this.department) return;
    await this.send(
      this.service.deleteTable({ id: table.id, expectedUpdatedDate: editStamp(table) }),
      'ticket-price-early-late.board.removed',
      () => this.dropTable(table.id),
    );
  }

  /**
   * Đọc lại ngay trước khi hỏi «bật bảng này thì tắt bảng kia»: người khác có thể vừa bật bảng khác sau lúc mở màn.
   * Trả bảng khác đang áp dụng, null = không có, undefined = không đọc được (không lưu). Không áp bản vừa đọc lên màn — bảng đang sửa giữ mốc khoá cũ.
   * Tác dụng phụ: GET GetBoard.
   */
  readonly readRival = async (shown: TpelTable): Promise<TpelTable | null | undefined> => {
    const department = this.department;
    try {
      const res = await firstValueFrom(this.service.getBoard(shown.partnerGroupId));
      if (department !== this.department || this.pageDestroyRef.destroyed) return undefined;
      const outcome = this.responseAdapter.mutation(res);
      const dto = outcome.ok ? this.responseAdapter.payload<TicketPriceEALBoardDTO>(res) : null;
      if (dto) return activeRival(dto.tables.map(viewOf), shown);
      this.gSnack.warn({ title: outcome.message || this.translate.instant('ticket-price-early-late.board.saveFailed') });
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo
    }
    return undefined;
  };

  /** «Lưu bảng phụ phí»: gửi cả bảng một lần. */
  async saveTable(value: TpelBoardSave): Promise<void> {
    const table = this.current;
    if (!table || this.saving || !this.canEdit) return;
    const command = savePayload(table, value);
    await this.send(
      this.service.saveTable(command),
      'ticket-price-early-late.board.saved',
      (saved) => this.putTable(saved),
      table.id ? undefined : () => this.adoptLanded(command),
    );
  }

  /** Lịch sử của bảng đang xem. */
  history(): void {
    if (this.current?.id) this.openHistory(this.current);
  }

  /** Ngữ cảnh đổi: chỉ phản ứng khi khách sạn THẬT SỰ đổi — bỏ dữ liệu cũ rồi đọc theo khách sạn mới. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account' || sameHotel(this.department, this.roleContext.currentDepartment)) return;
    this.department = this.roleContext.currentDepartment;
    this.turn++;
    this.boardData = null;
    this.tables = [];
    this.current = null;
    this.draft = null;
    this.groupId = null;
    this.roomId = null;
    this.tableId = null;
    this.frozen = false;
    this.updating = false;
    this.saving = false;
    this.filterForm.setValue({ partnerGroupId: null }, { emitEvent: false });
    if (this.canView) void this.load(null);
    this.cdr.markForCheck();
  }

  /** Chủ của bản chụp: tài khoản + khách sạn + vai trò. */
  private get owner(): string {
    return `${this.roleContext.accountInfo?.id}|${this.roleContext.currentDepartment}|${this.roleContext.currentRoleCodePath}`;
  }

  /** Đang ghi ⇒ không rời (câu trả lời phải rơi đúng bảng đã gửi); còn giá đã gõ chưa lưu ⇒ hỏi «Bỏ thay đổi?». */
  private async canLeave(): Promise<boolean> {
    if (this.saving) return false;
    return !this.hasUnsavedChanges() || firstValueFrom(confirmDiscard(this.dialog, this.translate));
  }

  /** Đổi nhóm đối tác ở ô chọn. */
  private async pickGroup(id: number | null): Promise<void> {
    if (!id || id === this.groupId) return;
    if (!(await this.canLeave())) {
      this.filterForm.setValue({ partnerGroupId: this.groupId }, { emitEvent: false });
      this.cdr.markForCheck();
      return;
    }
    this.groupId = id;
    this.frozen = true;
    await this.load(id);
  }

  /**
   * Một lệnh ghi bảng (lưu / xoá): khoá nút, gửi, áp kết quả lên màn rồi đọc lại cả nhóm. Người khác vừa đổi (ERR-STATE) ⇒ báo + đọc lại; lỗi khác ⇒ báo câu của máy chủ, giữ ô đang gõ.
   * Khách sạn đổi trong lúc chờ ⇒ bỏ kết quả. Tham số: lời gọi, khoá câu báo thành công, việc áp kết quả, việc làm khi mất phản hồi.
   */
  private async send(
    call: Observable<ApiResponseData<TicketPriceEALTableDTO>>, successKey: string, done: (saved: TicketPriceEALTableDTO | null) => void,
    lost?: () => Promise<void>,
  ): Promise<void> {
    const department = this.department;
    this.saving = true;
    this.cdr.markForCheck();
    let badName = false;
    try {
      const res = await firstValueFrom(call);
      if (department !== this.department || this.pageDestroyRef.destroyed) return;
      const outcome = this.responseAdapter.mutation(res);
      if (outcome.ok) {
        done(this.responseAdapter.payload<TicketPriceEALTableDTO>(res) ?? null);
        this.gSnack.success({ title: this.translate.instant(successKey) });
        await this.load();
        return;
      }
      this.gSnack.warn({ title: outcome.message || this.translate.instant('ticket-price-early-late.board.saveFailed') });
      if (isStaleReply(outcome)) {
        this.draft = null;
        await this.load();
        return;
      }
      badName = (outcome.field ?? '').toLowerCase() === 'name';
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo; giữ ô đang gõ
      if (department === this.department && !this.pageDestroyRef.destroyed) await lost?.();
    } finally {
      this.saving = false;
      if (!this.pageDestroyRef.destroyed) this.afterSend(badName);
    }
  }

  /** Gỡ khoá `inert` ngay rồi trả bàn phím: tên bị máy chủ từ chối ⇒ mở ô tên; còn lại ⇒ về loại phòng đang chọn (`inert` làm rơi tiêu điểm). */
  private afterSend(badName: boolean): void {
    if (badName) this.board()?.startRename();
    this.cdr.detectChanges();
    const doc = this.host.nativeElement.ownerDocument;
    if (!badName && doc.activeElement === doc.body) this.host.nativeElement.querySelector<HTMLElement>('app-tpel-room-list [role="tab"][aria-selected="true"]')?.focus({ preventScroll: true });
  }

  /** Lệnh TẠO mất phản hồi: đọc lại; có bảng mới ĐÚNG các mốc vừa gửi (đã kịp ghi) thì chọn nó và bỏ bảng nháp — bấm Lưu lần nữa không sinh bản thứ hai. */
  private async adoptLanded(command: SaveTicketPriceEALTableCommand): Promise<void> {
    const known = new Set(this.tables.map((t) => t.id));
    await this.load();
    const landed = this.tables.find((t) => t.roomTypeId === command.roomTypeId && !known.has(t.id) && sameTiers(t, command.items));
    if (!landed) return;
    this.draft = null;
    this.tableId = landed.id;
    this.sync();
  }

  /** Đặt bản máy chủ vừa lưu vào dữ liệu đang hiện (bảng đang áp dụng khác của cùng loại phòng tắt theo). */
  private putTable(saved: TicketPriceEALTableDTO | null): void {
    if (!saved || !this.boardData || saved.partnerGroupId !== this.boardData.partnerGroupId) return;
    this.tables = withSaved(this.tables, viewOf(saved));
    this.tableId = saved.id;
    this.draft = null;
    this.sync();
  }

  /** Bỏ bảng vừa xoá khỏi dữ liệu đang hiện. */
  private dropTable(id: number): void {
    this.tables = this.tables.filter((t) => t.id !== id);
    this.tableId = null;
    this.draft = null;
    this.sync();
  }

  /** Áp bản vừa đọc: giữ loại phòng đang chọn nếu còn; bảng không đổi giữ nguyên đối tượng. */
  private apply(dto: TicketPriceEALBoardDTO): void {
    const next = dto.tables.map(viewOf);
    this.tables = this.boardData?.partnerGroupId === dto.partnerGroupId ? keepUnchanged(this.tables, next) : next;
    this.boardData = dto;
    this.groupId = dto.partnerGroupId;
    this.filterForm.setValue({ partnerGroupId: dto.partnerGroupId }, { emitEvent: false });
    if (!dto.roomTypes.some((r) => r.id === this.roomId)) {
      this.roomId = dto.roomTypes[0]?.id ?? null;
      this.tableId = null;
      this.draft = null;
    }
    if (this.draft && this.draft.partnerGroupId !== dto.partnerGroupId) this.draft = null;
    const { hourTierMode, graceMinutes, checkInTime, checkOutTime } = dto;
    if (hourTierMode !== this.setting.hourTierMode || graceMinutes !== this.setting.graceMinutes
      || checkInTime !== this.setting.checkInTime || checkOutTime !== this.setting.checkOutTime) {
      this.setting = { hourTierMode, graceMinutes, checkInTime, checkOutTime };
    }
    this.sync();
  }

  /** Đọc không thành công: đang có bản hiện ⇒ giữ (trả ô chọn về nhóm đang hiện) và báo; chưa có ⇒ khối lỗi có «Thử lại». */
  private fail(message: string): void {
    if (!this.boardData) {
      this.loadFailed = true;
      this.errorMessage = message;
      return;
    }
    this.groupId = this.boardData.partnerGroupId;
    this.filterForm.setValue({ partnerGroupId: this.groupId }, { emitEvent: false });
    if (message) this.gSnack.warn({ title: message });
  }

  /** Dựng lại phần suy ra (cột loại phòng, bảng đang xem, ô chọn nhóm) từ dữ liệu đang hiện. */
  private sync(): void {
    const data = this.boardData;
    if (!data) return;
    this.roomViews = roomViews(data.roomTypes, this.tables, this.setting.hourTierMode);
    const saved = this.tables.filter((t) => t.roomTypeId === this.roomId);
    const draft = this.draft && this.draft.roomTypeId === this.roomId ? this.draft : null;
    this.roomTables = draft ? [...saved, draft] : saved;
    this.current = draft ?? tableOf(saved, this.roomId, this.tableId);
    const room = data.roomTypes.find((r) => r.id === this.roomId);
    const group = data.partnerGroups.find((g) => g.id === data.partnerGroupId);
    this.roomName = room?.name ?? '';
    this.groupName = group?.name ?? '';
    this.canCreate = !!room?.status && !!group?.status;
    this.choices = groupChoices(data.partnerGroups, {
      noPrice: this.translate.instant('ticket-price-early-late.board.noPriceSuffix'),
      stopped: this.translate.instant('ticket-price-early-late.board.stopped'),
    });
    this.cdr.markForCheck();
  }
}
