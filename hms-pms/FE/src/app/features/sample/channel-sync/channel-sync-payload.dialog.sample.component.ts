// channel-sync-payload.dialog.sample.component.ts — BẢN MẪU «Dữ liệu gửi nhận» của một lần gọi Hotel Link, chỉ đọc + chép (decisions A-207).
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import { payloadOf } from './channel-sync.sample-data';
import type { SampleSyncLog } from './channel-sync.sample-data';

@Component({
  selector: 'app-channel-sync-payload-dialog-sample',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <g-dialog-header [data]="data" [title]="title" icon="code" [close]="closeFn" />
    <mat-dialog-content>
      <div class="body-modal g-w-100 g-stack g-stack--sm">
        <p class="g-text--sm g-text--muted mb-0">{{ 'channel-sync.payloadNote' | translate }}</p>
        <div class="g-text--sm g-text--strong">{{ 'channel-sync.payloadSent' | translate }}</div>
        <pre class="csp__data">{{ payload.request }}</pre>
        <div class="g-text--sm g-text--strong">{{ 'channel-sync.payloadGot' | translate }}</div>
        <pre class="csp__data">{{ payload.response }}</pre>
      </div>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <g-button type="text" color="neutral" shape="pill" icon="content_copy" (click)="copy()">{{ 'channel-sync.payloadCopy' | translate }}</g-button>
      <g-button type="text" color="neutral" shape="pill" icon="close" (click)="closeFn()">{{ 'channel-sync.close' | translate }}</g-button>
    </mat-dialog-actions>
  `,
  styles: `.csp__data { margin: 0; padding: var(--g-space-2); border: 1px solid var(--g-color-outline-variant); border-radius: var(--g-radius-sm); font-size: 0.8125rem; white-space: pre-wrap; overflow-wrap: anywhere; }`,
})
export class ChannelSyncPayloadDialogSampleComponent {
  readonly data = inject<{ row: SampleSyncLog }>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<ChannelSyncPayloadDialogSampleComponent>);
  private readonly snack = inject(GSnackbarService);
  private readonly translate = inject(TranslateService);

  readonly title: string = this.translate.instant('channel-sync.payload');
  readonly payload = payloadOf(this.data.row);

  copy(): void {
    void navigator.clipboard?.writeText(`${this.payload.request}\n\n${this.payload.response}`);
    this.snack.success({ title: this.translate.instant('channel-sync.payloadCopied') });
  }

  readonly closeFn = (): void => this.ref.close();
}
