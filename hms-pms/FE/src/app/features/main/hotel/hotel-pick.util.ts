// hotel-pick.util.ts — chọn khách sạn mà trang hồ sơ hiện sau mỗi lần nạp. Hàm thuần (kiểm bằng node: scripts/tests/hotel-profile-page.test.mjs).

/** Phần của một khách sạn mà việc chọn cần đọc. */
export interface HotelPickRow {
  id: number;
  status?: boolean | null;
  departmentMappingId?: number | null;
}

/**
 * Chọn khách sạn để hiện, lấy cái ĐẦU TIÊN tìm thấy theo thứ tự: `wantedIds` (vừa tạo, rồi đang xem) → khách sạn của vai trò đang dùng → khách sạn đang sử dụng → dòng đầu.
 * Tham số: `hotels` danh sách vừa nạp; `wantedIds` các mã muốn hiện, ưu tiên trước đứng trước, bỏ trống được; `departmentId` đơn vị của vai trò đang dùng. Trả về: khách sạn được chọn; `null` khi danh sách rỗng.
 */
export function pickHotel<T extends HotelPickRow>(hotels: readonly T[], wantedIds: readonly (number | null | undefined)[], departmentId: number | null | undefined): T | null {
  for (const id of wantedIds) {
    const wanted = id ? hotels.find((h) => h.id === id) : undefined;
    if (wanted) return wanted;
  }
  const ofRole = departmentId ? hotels.find((h) => h.departmentMappingId === departmentId) : undefined;
  return ofRole ?? hotels.find((h) => h.status) ?? hotels[0] ?? null;
}
