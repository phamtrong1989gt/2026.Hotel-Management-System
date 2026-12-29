// hotel-channel-sync.util.ts — luật THUẦN của công tắc «Kết nối kênh bán» trong hộp Sửa khách sạn (M6 → ChannelSync; R-02-01-38, 40, 41; PRD 5.6; A-143 decisions #22 / #26; A-145).
// Tách khỏi `hotel-edit.component.ts` để test HÀNH VI bằng node (component kéo Angular): quyết định một cú gạt (đang Lưu ⇒ bỏ qua; khách sạn Ngừng sử dụng mà BẬT ⇒ chặn;
// form bẩn ⇒ hỏi «Bỏ thay đổi chưa lưu?» trước; còn lại ⇒ mở M6) và khi nào công tắc KHOÁ (Thêm mới · thiếu quyền ChannelSync · kênh đang Tắt mà chiều Bật bị cấm: khách sạn Ngừng sử dụng — A-145, hoặc phần mềm chưa nối được với kênh — A-251).
// Không import gì (tệp thuần).

/** Trạng thái lúc người dùng gạt công tắc. */
export interface ChannelToggleState {
  /** Giá trị người dùng muốn (true = Bật). */
  desired: boolean;
  /** Hộp đang Lưu (saveApi chưa xong). */
  saving: boolean;
  /** Form Lưu có sửa chưa lưu. */
  dirty: boolean;
  /** Khách sạn ĐANG LƯU là Sử dụng (`data.dto.status !== false`). */
  hotelActive: boolean;
}

/** Bước kế tiếp của một cú gạt: `ignore` bỏ qua · `blockedInactive` chặn chiều Bật khi khách sạn Ngừng · `confirmDiscard` hỏi bỏ thay đổi rồi mới mở M6 · `open` mở M6 ngay. */
export type ChannelToggleStep = 'ignore' | 'blockedInactive' | 'confirmDiscard' | 'open';

/**
 * Hàm làm gì: quyết định bước kế tiếp của một cú gạt công tắc kênh bán. Thứ tự: đang Lưu ⇒ `ignore` (lưu xong người dùng gạt lại — decisions #26) → Bật khi khách sạn Ngừng sử dụng ⇒ `blockedInactive`
 * (PRD 5.6 «dùng được khi Ngừng — để tắt», A-145; máy chủ cũng chặn) → form bẩn ⇒ `confirmDiscard` (ChannelSync thành công đổ lại form — A-143 decisions #22) → `open`.
 * Tham số: `s` trạng thái lúc gạt. Trả về: bước kế tiếp. Không tác dụng phụ.
 */
export function channelToggleStep(s: ChannelToggleState): ChannelToggleStep {
  if (s.saving) return 'ignore';
  if (s.desired && !s.hotelActive) return 'blockedInactive';
  return s.dirty ? 'confirmDiscard' : 'open';
}

/** Việc component cung cấp cho `runChannelToggle` (để test thay bằng bản giả). */
export interface ChannelToggleDeps {
  /** Hỏi «Bỏ thay đổi chưa lưu?» — true = đồng ý bỏ. */
  confirmDiscard: () => Promise<boolean>;
  /** Bỏ thật thay đổi chưa lưu (đổ lại form từ bản đang lưu). */
  discard: () => void;
  /** Báo «khách sạn đang Ngừng sử dụng — chỉ được tắt». */
  warnInactive: () => void;
  /** Mở M6 hỏi lý do với giá trị mới. */
  open: (desired: boolean) => void;
}

/**
 * Hàm làm gì: chạy MỘT cú gạt theo `channelToggleStep`: bỏ qua / báo chặn / (hỏi bỏ thay đổi ⇒ «Quay lại» thì dừng, đồng ý thì bỏ thật NGAY rồi) mở M6.
 * Tham số: `s` trạng thái lúc gạt; `deps` việc của component. Trả về: bước đã chạy (`cancelled` khi người dùng giữ thay đổi). Tác dụng phụ: chỉ qua `deps`.
 */
export async function runChannelToggle(s: ChannelToggleState, deps: ChannelToggleDeps): Promise<ChannelToggleStep | 'cancelled'> {
  const step = channelToggleStep(s);
  if (step === 'ignore') return step;
  if (step === 'blockedInactive') { deps.warnInactive(); return step; }
  if (step === 'confirmDiscard') {
    if (!(await deps.confirmDiscard())) return 'cancelled';
    deps.discard();
  }
  deps.open(s.desired);
  return step;
}

/**
 * Hàm làm gì: công tắc kênh bán có phải KHOÁ không — hộp Thêm (kênh luôn Tắt khi tạo, R-02-01-40) · thiếu quyền `ChannelSync` · kênh đang Tắt mà khách sạn Ngừng sử dụng (A-145) hoặc phần mềm chưa nối được
 * với kênh (A-251): chiều duy nhất còn lại là Bật, bị cấm. Kênh còn Bật (dữ liệu cũ) ⇒ KHÔNG khoá, để tắt được.
 * Tham số: `s` các cờ. Trả về: true = khoá. Không tác dụng phụ.
 */
export function channelToggleLocked(s: { isCreate: boolean; canChannelSync: boolean; hotelActive: boolean; channelOn: boolean; channelAvailable: boolean }): boolean {
  return s.isCreate || !s.canChannelSync || (!s.channelOn && (!s.hotelActive || !s.channelAvailable));
}
