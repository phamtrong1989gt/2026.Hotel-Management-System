// reservation-sample.open.ts — mở HỘP VẬN HÀNH PHÒNG của bản mẫu: đúng `panelClass` của màn thật (screens.yaml / reservation-detail.component.ts). Chỉ dùng trong bản mẫu.
import type { ComponentType } from '@angular/cdk/portal';
import type { MatDialog, MatDialogRef } from '@angular/material/dialog';
import type { OpView } from './reservation-sample.nav';
import type { RsvOpData } from './parts/rsv-op.base';
import { RsvAssignBoxComponent } from './parts/rsv-assign-box.component';
import { RsvAutoassignBoxComponent } from './parts/rsv-autoassign-box.component';
import { RsvBatchBoxComponent } from './parts/rsv-batch-box.component';
import { RsvCancelBoxComponent } from './parts/rsv-cancel-box.component';
import { RsvCheckinBoxComponent } from './parts/rsv-checkin-box.component';
import { RsvCheckoutBoxComponent } from './parts/rsv-checkout-box.component';
import { RsvMoveBoxComponent } from './parts/rsv-move-box.component';
import { RsvUndoBoxComponent } from './parts/rsv-undo-box.component';
import { RsvEditBoxComponent } from './parts/rsv-edit-box.component';
import { RsvGuestBoxComponent } from './parts/rsv-guest-box.component';
import { RsvImportBoxComponent } from './parts/rsv-import-box.component';
import { RsvRoomBoxComponent } from './parts/rsv-room-box.component';
import { RsvSensitiveBoxComponent } from './parts/rsv-sensitive-box.component';

const OP_DIALOGS: Record<OpView, { component: ComponentType<unknown>; size: string }> = {
  assign: { component: RsvAssignBoxComponent, size: 'dialog-md' },
  'check-in': { component: RsvCheckinBoxComponent, size: 'dialog-md' },
  'check-out': { component: RsvCheckoutBoxComponent, size: 'dialog-lg' },
  move: { component: RsvMoveBoxComponent, size: 'dialog-lg' },
  cancel: { component: RsvCancelBoxComponent, size: 'dialog-lg' },
  undo: { component: RsvUndoBoxComponent, size: 'dialog-md' },
  batch: { component: RsvBatchBoxComponent, size: 'dialog-xl' },
  'auto-assign': { component: RsvAutoassignBoxComponent, size: 'dialog-xl' },
  edit: { component: RsvEditBoxComponent, size: 'dialog-xl' },
  'add-room': { component: RsvRoomBoxComponent, size: 'dialog-lg' },
  'edit-room': { component: RsvRoomBoxComponent, size: 'dialog-lg' },
  'change-partner': { component: RsvSensitiveBoxComponent, size: 'dialog-md' },
  'change-room-type': { component: RsvSensitiveBoxComponent, size: 'dialog-md' },
  'guest-pick': { component: RsvGuestBoxComponent, size: 'dialog-md' },
  'guest-new': { component: RsvGuestBoxComponent, size: 'dialog-lg' },
  'guest-time': { component: RsvGuestBoxComponent, size: 'dialog-lg' },
  'guest-remove': { component: RsvGuestBoxComponent, size: 'dialog-md' },
  'import-guests': { component: RsvImportBoxComponent, size: 'dialog-2xl' },
};

export function openOp(dialog: MatDialog, view: OpView, data: RsvOpData): MatDialogRef<unknown> {
  const { component, size } = OP_DIALOGS[view];
  return dialog.open(component, { data: { ...data, view }, autoFocus: false, panelClass: [size], disableClose: true });
}
