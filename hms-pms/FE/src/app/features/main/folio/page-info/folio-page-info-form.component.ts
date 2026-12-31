// page-info/folio-page-info-form.component.ts — M3 «Hộp Thông tin khách của bill» (form-dialog edit, dialog-lg; F-08-01 R-08-01-21…26, 29). Sáu ô, KHÔNG ô bắt buộc; email / điện thoại sai ⇒ khoá Lưu; mã số thuế không đủ 10 / 13 chữ số chỉ
// cảnh báo MỀM. Folio đã đóng sổ ⇒ chỉ xem (không Lưu). Chặn Lưu tới khi tải xong + nút «Nạp lại» (lessons #27); `ExpectedUpdatedDate` = NGUYÊN CHUỖI `version` lúc mở; ERR-STATE ⇒ báo mở lại, nạp lại chỉ đổi ô CHƯA chạm (lessons #20).
// `requestId` theo ý định (lessons #22), dấu chỉ lưu BĂM (thông tin cá nhân — A-109) và ERR-DUP KHÔNG báo «đã lưu» (máy chủ không giữ bản đầy đủ — Q-62). Dữ liệu cá nhân không vào log / thông báo.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { emailValidator, phoneValidator } from '@core/utils/field-validators.util';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { FolioPageInfoDTO, FolioPageInfoSaveResultDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { PAGE_INFO_MAX, buildPageInfoPayload, fieldKey, fingerprintOf, folioRoomIdOf, mustStop, outcomeKind, pageInfoAllBlank, pageInfoReadOnly, taxCodeWarning } from '../folio.util';
import { dupIsSame, newFolioIntent, sendWithIntent } from '../folio.intent';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

export interface FolioPageInfoData {
  reservationId: number;
  /** Khoá Folio của thẻ (0 = sổ quỹ chung). */
  folioKey: number;
  page: number;
  folioLabel: string;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
}

const FIELDS = ['receiverName', 'receiverAddress', 'receiverTaxCode', 'receiverPhone', 'receiverEmail', 'note'] as const;

@Component({
  selector: 'app-folio-page-info-form',
  templateUrl: './folio-page-info-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioPageInfoFormComponent extends BaseDialogModuleComponent<FolioPageInfoDTO, unknown, FolioService> implements OnInit {
  override moduleName = 'Folio';
  override modulePrefix = 'folio';

  state: 'loading' | 'ready' | 'failed' = 'loading';
  saving = false;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  info: FolioPageInfoDTO | null = null;
  /** Bản đọc gần nhất: `version` làm `ExpectedUpdatedDate` của lệnh Lưu. */
  private version: string | null = null;

  private readonly intent: RequestIntent;
  private destroyed = false;
  private loadSubscription?: Subscription;
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form sáu ô (không bắt buộc) và bộ giữ mã RequestIntent riêng cho (đơn, Folio, trang). */
  constructor(
    dialogRef: MatDialogRef<FolioPageInfoFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioPageInfoData,
    injector: Injector,
  ) {
    super(injector, FolioService, dialogRef);
    this.intent = newFolioIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `info:${data.reservationId}:${data.folioKey}:${data.page}`);
    this.form = this.fb.group({
      receiverName: [null, [Validators.maxLength(PAGE_INFO_MAX.receiverName)]],
      receiverAddress: [null, [Validators.maxLength(PAGE_INFO_MAX.receiverAddress)]],
      receiverTaxCode: [null, [Validators.maxLength(PAGE_INFO_MAX.receiverTaxCode)]],
      receiverPhone: [null, [Validators.maxLength(PAGE_INFO_MAX.receiverPhone), phoneValidator]],
      receiverEmail: [null, [Validators.maxLength(PAGE_INFO_MAX.receiverEmail), emailValidator]],
      note: [null, [Validators.maxLength(PAGE_INFO_MAX.note)]],
    });
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; this.loadSubscription?.unsubscribe(); });
  }

  /** Gắn nhãn, nạp thông tin khách hiện có của bill. */
  ngOnInit(): void {
    this.initFormWithDto();
    this.load(false);
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Dựng tiêu đề hộp từ khoá dịch của chức năng. */
  get titleText(): string {
    // Sổ quỹ chung gọi bằng tên, không «Folio MAIN» (dev 2026-12-24, 2026-12-31).
    const folio = this.data.folioKey === 0 ? this.translate.instant('folio.card.main') : this.translate.instant('folio.main.folio', { code: this.data.folioLabel });
    return this.translate.instant('folio.pageInfo.title', { folio, page: this.data.page });
  }

  /** Chỉ xem: Folio đã đóng sổ hoặc thiếu quyền Lưu (R-08-01-24). */
  get readOnly(): boolean { return pageInfoReadOnly(this.info, this.hasRole(this.data.roleKey.SavePageInfo)); }

  /** Cảnh báo MỀM mã số thuế (không khoá nút). */
  get taxWarn(): boolean { return taxCodeWarning(this.form?.get('receiverTaxCode')?.value); }

  /** Cả sáu ô trống ⇒ lưu = xoá dòng đã có. */
  get allBlank(): boolean { return pageInfoAllBlank(this.form.getRawValue()); }

  /** Nạp bản đọc. `keepDirty` (nạp lại sau ERR-STATE): ô người dùng ĐÃ sửa giữ nguyên, ô chưa chạm lấy giá trị mới (lessons #20). */
  load(keepDirty: boolean): void {
    this.loadSubscription?.unsubscribe();
    const turn = this.roleContext.currentDepartment;
    this.state = 'loading';
    this.loadSubscription = this.service.pageInfo(this.data.reservationId, this.data.folioKey, this.data.page).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<FolioPageInfoDTO>(res) : null;
        if (!dto) {
          this.state = 'failed';
        } else {
          this.apply(dto, keepDirty);
          this.state = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.state = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Áp bản đọc mới nhất vào màn / form theo quy tắc gộp của hộp (ô người dùng đã sửa được giữ khi nạp lại — lessons #20). */
  private apply(dto: FolioPageInfoDTO, keepDirty: boolean): void {
    this.info = dto;
    this.version = dto.version ?? null;
    for (const name of FIELDS) {
      const control = this.form.get(name)!;
      if (keepDirty && control.dirty) continue;
      control.setValue((dto as unknown as Record<string, string | null | undefined>)[name] ?? null, { emitEvent: false });
      control.markAsPristine();
    }
    if (dto.isReadOnly || !this.hasRole(this.data.roleKey.SavePageInfo)) this.form.disable({ emitEvent: false });
    else this.form.enable({ emitEvent: false });
  }

  /** Nút «Nạp lại» sau ERR-STATE: giữ ô đã sửa, lấy giá trị mới cho ô chưa chạm và mã so sánh mới. */
  reload(): void {
    this.topNote = null;
    this.load(true);
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.state !== 'ready' || this.readOnly || this.saving || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Gửi lệnh Lưu thông tin khách theo ý định; OK ⇒ M1 nạp lại thẻ Trang; ERR-STATE ⇒ báo mở lại; ERR-DUP ⇒ báo kiểm lại (không «đã lưu»). */
  private async save(): Promise<any> {
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildPageInfoPayload(this.form.getRawValue(), this.data.reservationId, folioRoomIdOf(this.data.folioKey), this.data.page, this.version, '');
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.savePageInfo({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return null;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const result = this.responseAdapter.payload<FolioPageInfoSaveResultDTO>(sent.res);
      if (kind === 'ok') {
        this.data.onChanged?.();
        return { ...(sent.res as object), message: this.translate.instant(result?.deleted ? 'folio.pageInfo.deleted' : result?.changed === false ? 'folio.pageInfo.unchanged' : 'folio.pageInfo.saved') };
      }
      if (kind === 'dup') {
        // Máy chủ trả bản lưu mỏng (không có thông tin khách) nên KHÔNG so được nội dung ⇒ không báo «đã lưu».
        this.data.onChanged?.();
        if (dupIsSame(sent, true)) return { ...(sent.res as object), message: this.translate.instant('folio.pageInfo.saved') };
        this.topNote = { tone: 'warn', text: this.translate.instant('folio.duplicateCheck') };
        return null;
      }
      if (kind === 'field') {
        const key = fieldKey(sent.outcome.field);
        if (this.form.get(key)?.enabled) return { ...(sent.res as object), field: key };
      }
      if (kind === 'state') this.data.onChanged?.();
      this.topNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('folio.saveFailed') };
      return null;
    } catch {
      return null;   // lỗi mạng / HTTP: giữ giá trị + mã chờ để bấm lại
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }
}
