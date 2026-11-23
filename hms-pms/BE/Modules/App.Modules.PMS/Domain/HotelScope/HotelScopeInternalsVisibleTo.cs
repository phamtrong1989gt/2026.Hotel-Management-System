using System.Runtime.CompilerServices;

// H1b: hàm đổi trạng thái của NewHotelWriteLedger là internal (chỉ hạ tầng H1 gọi); dự án test cần gọi trực tiếp để chứng minh từng lớp phòng thủ (điểm chặn trung tâm / repository) bắt được mà không nhờ lớp kia che.
[assembly: InternalsVisibleTo("App.Tests.PMS")]
