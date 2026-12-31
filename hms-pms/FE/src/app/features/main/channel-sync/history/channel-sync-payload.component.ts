// history/channel-sync-payload.component.ts — «Dữ liệu gửi nhận» của một dòng nhật ký (screens.yaml ChannelSyncPayloadDialog; quyền Detail), chỉ đọc + chép cả hai. Máy chủ đã che khoá và thông tin khách.
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { copyText } from '@core/utils/clipboard.util';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { LoadGate } from '../../../shared/stable-load.util';
import { ChannelSyncService } from '../channel-sync.service';
import { prettyPayload } from '../channel-sync.util';

@Component({
  selector: 'app-channel-sync-payload',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [ChannelSyncService],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <g-dialog-header [data]="data" [title]="'channel-sync.payload' | translate" icon="code" [close]="closeFn" />
    <mat-dialog-content>
      <div class="body-modal g-w-100 g-stack g-stack--sm">
        @if (gate.pending) {
          <g-skeleton [rows]="8" [class.is-invisible]="!gate.shown" />
        } @else if (failed) {
          <g-error-state title="channel-sync.payloadLoadError" [description]="message" (retry)="load()" />
        } @else {
          <p class="g-text--sm g-text--muted mb-0">{{ 'channel-sync.payloadMasked' | translate }}</p>
          <div class="g-text--sm g-text--strong">{{ 'channel-sync.payloadSent' | translate }}</div>
          <pre class="csp__data">{{ request || ('channel-sync.payloadNone' | translate) }}</pre>
          <div class="g-text--sm g-text--strong">{{ 'channel-sync.payloadGot' | translate }}</div>
          <pre class="csp__data">{{ response || ('channel-sync.payloadNone' | translate) }}</pre>
        }
      </div>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <g-button type="text" color="neutral" shape="pill" icon="content_copy" [disabled]="!request && !response" (click)="copy()">{{ 'channel-sync.payloadCopy' | translate }}</g-button>
      <g-button type="text" color="neutral" shape="pill" icon="close" (click)="closeFn()">{{ 'channel-sync.close' | translate }}</g-button>
    </mat-dialog-actions>
  `,
  styleUrl: './channel-sync-payload.component.scss',
})
export class ChannelSyncPayloadComponent implements OnInit {
  readonly data = inject<{ id: number }>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<ChannelSyncPayloadComponent>);
  private readonly service = inject(ChannelSyncService);
  private readonly snack = inject(GSnackbarService);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly gate = new LoadGate(() => this.cdr.markForCheck());
  failed = false;
  message = '';
  request = '';
  response = '';

  /** Nạp dữ liệu của dòng; đóng hộp thì dừng hẹn giờ khung xương. */
  ngOnInit(): void {
    this.destroyRef.onDestroy(() => this.gate.dispose());
    this.load();
  }

  /** Đọc dòng nhật ký (cũng là «Thử lại»). */
  load(): void {
    this.failed = false;
    this.message = '';
    this.gate.start();
    this.service.getLog(this.data.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        if (res?.status && res.data) {
          this.request = prettyPayload(res.data.requestPayload);
          this.response = prettyPayload(res.data.responsePayload);
        } else {
          this.failed = true;
          this.message = res?.message ?? '';
        }
        this.done();
      },
      error: () => { this.failed = true; this.done(); },
    });
  }

  /** Chép cả dữ liệu gửi và nhận. */
  async copy(): Promise<void> {
    if (await copyText(`${this.request}\n\n${this.response}`)) this.snack.success({ title: this.translate.instant('channel-sync.payloadCopied') });
    else this.snack.warn({ title: this.translate.instant('channel-sync.payloadCopyFailed') });
  }

  readonly closeFn = (): void => this.ref.close();

  /** Kết thúc một lượt nạp. */
  private done(): void {
    this.gate.stop();
    this.cdr.markForCheck();
  }
}
