# Dữ liệu của CleanHub

Chế độ mô phỏng dùng dữ liệu giả và không gửi lệnh qua mạng. Khi kết nối tài khoản, CleanHub dùng công cụ bên thứ ba xiaomi-home-cli của xeodou, phiên bản 0.2.0. Ứng dụng tải công cụ từ GitHub sau khi bạn đồng ý. Tệp CLI được tải riêng. CleanHub có nhúng trình đọc D9 biên dịch từ mã nguồn trong kho này và phần thư viện miot của xiaomi-home-cli.

Đăng nhập diễn ra tại account.xiaomi.com. Công cụ xử lý mã xác thực và kết nối dịch vụ Xiaomi theo máy chủ đã chọn. Phạm vi có thể gồm danh sách nhà, thiết bị, mã kết nối và quyền điều khiển rộng hơn robot được hiển thị. Chỉ đồng ý nếu tin tưởng ứng dụng và hiểu quyền yêu cầu. Không chia sẻ URL chuyển hướng, tệp phiên hoặc nhật ký chứa thông tin cá nhân. Ứng dụng xóa nội dung clipboard hiện tại nếu trùng chính xác URL bạn dán.

Dữ liệu cục bộ nằm tại `%LOCALAPPDATA%\CleanHub`. Phiên lưu lâu dài dùng Windows DPAPI theo người dùng. Công cụ cần đọc và ghi tệp active.json dạng rõ khi chạy. Tệp này có thể chứa thông tin xác thực và danh sách thiết bị. CleanHub xóa tệp sau tác vụ và dọn lại khi khởi động sau sự cố. Tệp yêu cầu phòng hoặc bản đồ cũng có thể còn nếu chương trình dừng đột ngột. Không dùng trên tài khoản Windows dùng chung. Ảnh bản đồ và nhật ký thông báo của giao diện chỉ ở trong bộ nhớ. Windows có thể giữ thông báo.

Khi có dữ liệu kết nối cục bộ, ứng dụng ưu tiên LAN cho trạng thái và điều khiển cơ bản. Nếu đọc LAN thất bại, ứng dụng có thể dùng Xiaomi Cloud. Đồng bộ danh sách, yêu cầu bản đồ và chọn phòng dùng dịch vụ đám mây. Không tự thử lại lệnh di chuyển khi mất phản hồi.

Đăng xuất xóa phiên đã lưu trên máy. Muốn thu hồi quyền trên dịch vụ, dùng quản lý ủy quyền của tài khoản Xiaomi. Muốn gỡ hoàn toàn, thoát ứng dụng rồi xóa thư mục giải nén và thư mục dữ liệu CleanHub nêu trên.

## D9 nâng cao

Phiên tài khoản, phiên bản đồ, ghép phòng và bản nháp được lưu riêng tại `%LOCALAPPDATA%\CleanHub D9`. Các tệp này được bảo vệ bằng Windows DPAPI theo tài khoản Windows. Khi gọi CLI, ứng dụng ghi cấu hình tạm dạng rõ và cố gắng xóa sau khi hoàn tất. Không chia sẻ tệp trong thư mục này. Đăng xuất riêng ở mỗi giao diện nếu đã dùng cả hai.

Quét QR đăng nhập dịch vụ Xiaomi Home (xiaomiio). Phiên có thể có quyền rộng hơn chức năng đọc bản đồ. Ứng dụng dùng phiên này để yêu cầu URL tải tệp từ máy chủ Singapore của Xiaomi và nhận sơ đồ, đường đi, vị trí, trạm và giới hạn. Không chuyển bản đồ về máy chủ của dự án. **Ngắt bản đồ** xóa phiên bản đồ trên máy. Đăng xuất không xóa ghép phòng, bản nháp và các bản sao lưu. Để xóa toàn bộ dữ liệu, đóng ứng dụng và xóa cả hai thư mục dữ liệu.

Khi xác nhận lệnh trong trình chỉnh sửa, ứng dụng có thể thay đổi bản đồ trên D9, ảnh hưởng tới đường đi và lịch dọn. Đọc lại kết quả trong Xiaomi Home. Không sử dụng đường vẽ trên bản nháp để bảo vệ khu vực nguy hiểm.
