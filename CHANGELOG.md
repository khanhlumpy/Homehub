# 0.3.0-preview.1 · IMILAB V1

- Nhận diện chuangmi.vacuum.hmi707 trên bảng điều khiển tiêu chuẩn. Thêm robot mô phỏng thứ ba.
- Đọc pin, trạng thái, lỗi, chế độ dọn, lực hút, mức nước, âm lượng và tuổi thọ bộ lọc qua Xiaomi Cloud.
- Tách lệnh dọn, tạm dừng, tiếp tục, về trạm và bốn mức hút khỏi cấu hình Dreame. Kiểm tra lại trạng thái sau lệnh và không tự gửi lại.
- Chưa kiểm thử V1 thật. Chưa hỗ trợ bản đồ, dọn phòng hoặc gói giọng cho V1. Không kèm thay đổi giọng nói của bản D9 cài riêng.

# CleanHub 0.2.0-preview.1

Bản thử nghiệm Windows x64 bổ sung D9 nâng cao cho Dreame D9 p2009 tại Việt Nam qua máy chủ Singapore. Bảng điều khiển D9/W10 và chế độ mô phỏng vẫn có trong cùng CleanHub.exe.

### Theo dõi và bản đồ

- Cập nhật pin, trạng thái, diện tích và thời gian qua LAN theo chu kỳ một giây. Có thể dùng Xiaomi Cloud khi mất LAN, với tần suất thấp hơn.
- Liên kết bản đồ bằng QR. Xoay đúng hướng bản đồ, hiển thị robot, dock sạc, dấu Z khi sạc xong và vị trí cuối khi dữ liệu chậm.
- Vẽ lộ trình trắng theo dữ liệu D9. Nếu thiếu lộ trình, hiển thị tối đa 30 vị trí đã nhận. Tốc độ thực phụ thuộc mạng, robot và Xiaomi.
- Sửa lỗi ảnh trắng khi chuyển ảnh giữa luồng nền và giao diện. Chia sẻ lượt tải giữa hai màn, giữ ảnh cuối trong phiên và thử lại khi D9 chưa trả tên tệp.

### Điều khiển và chỉnh sửa

- Chọn phòng và quay lại trong cùng cửa sổ. Ghép tối đa bốn phòng từ lịch, tùy chỉnh thứ tự, lượt dọn, lực hút và nước lau.
- Kiểm tra trạng thái sau lệnh dọn phòng và về trạm. Không tự gửi lại khi kết quả chưa rõ.
- Gộp, tách, đổi tên, vẽ tường ảo và vùng cấm. Hỗ trợ hoàn tác và lưu bản nháp riêng theo thiết bị. Đọc lại giới hạn sau khi gửi lên D9.
- Tách sơ đồ minh họa khỏi bản đồ thật. Không kèm bản đồ, mã thiết bị, lịch hoặc thông tin đăng nhập của người phát triển.

### Giao diện và phụ kiện

- Giao diện sáng/tối, minh họa 3D, thông báo Windows và lịch sử trong phiên.
- Theo dõi phần trăm, số giờ còn lại và cách bảo dưỡng bộ lọc, chổi bên, chổi chính.

### Phạm vi kiểm thử

Kiểm thử ngoại tuyến cho hai chế độ. Các chức năng D9 được phát triển từ bản đã thử trên một máy p2009. Chưa kiểm chứng mọi firmware, tài khoản và thao tác ghi bản đồ trên bản phát hành. W10 vẫn ở mức thử nghiệm trong giao diện tiêu chuẩn. Ứng dụng chưa ký số và không phải sản phẩm chính thức của Xiaomi hoặc Dreame.
