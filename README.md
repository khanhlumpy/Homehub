# CleanHub · Windows 0.2.0-preview.1

Bảng điều khiển tiếng Việt dành cho Dreame D9 và Dreame W10 đã liên kết với Xiaomi Home. Dự án độc lập, chưa được Xiaomi hoặc Dreame chứng nhận. Chỉ dùng thử nghiệm. Giao diện, sơ đồ và số liệu dưới đây là mô phỏng.

![Chế độ dùng thử W10](preview.png)

## D9 nâng cao · Mới trong 0.2

[Tải bản Windows x64](https://github.com/khanhlumpy/Homehub/releases/tag/v0.2.0-preview.1) · [Nhật ký thay đổi](CHANGELOG.md) · [Dữ liệu và quyền truy cập](PRIVACY.md)

1. Giải nén ZIP, chạy **CleanHub.exe** rồi chọn **Mở D9 nâng cao**. Chế độ này mở cửa sổ riêng cho Dreame D9 (p2009) ở khu vực Singapore, thường dùng cho tài khoản Việt Nam. W10 và các khu vực khác tiếp tục dùng bảng điều khiển tiêu chuẩn.
2. Đăng nhập Xiaomi tại cửa sổ D9. Máy tính và robot cần ở cùng mạng nội bộ để dùng bản đồ và điều khiển theo phòng. Để xem bản đồ đám mây, chọn **Kết nối bản đồ** rồi quét mã QR bằng Xiaomi Home. Đây là phiên đăng nhập bổ sung và có thể cấp quyền rộng hơn quyền xem bản đồ.
3. Mở **Chọn phòng**. Đối chiếu lịch một phòng trong Xiaomi Home với các ô A–D, đặt tên và lưu ghép. Có thể dùng lịch đang tắt. Sơ đồ minh họa chỉ giúp chọn ô. Kiểm tra đúng tầng, phòng và thứ tự trước khi gửi lệnh.
4. Vào **Chỉnh sửa**, kiểm tra nguồn ghi **Bản đồ D9**, vẽ giới hạn rồi gửi khi robot sẵn sàng hoặc đang sạc. Kiểm tra kết quả đọc lại và Xiaomi Home. Bản nháp không chặn robot. Sau khi chia hoặc gộp phòng, kiểm tra lại lịch và ghép lại mã phòng.
5. Đường trắng thể hiện lộ trình do robot báo. Ứng dụng kiểm tra trạng thái LAN mỗi giây và yêu cầu bản đồ khi lượt tải trước đã kết thúc. Dữ liệu có thể trễ vài giây. Xem thời gian ngay dưới bản đồ.

## Chạy thử

1. Giải nén gói Windows x64 vào thư mục riêng trên Windows 10 hoặc 11 với .NET Framework 4.8. Mở CleanHub.exe. Bản thử nghiệm chưa ký số.
2. Chọn **Dùng thử với hai robot mô phỏng**. Dùng danh sách phía trên các số liệu để đổi giữa D9 và W10. Các lệnh trong chế độ này chỉ thay đổi dữ liệu trong bộ nhớ.
3. Muốn kết nối thiết bị thật, thoát mô phỏng và chọn máy chủ phù hợp với Xiaomi Home. Tài khoản Việt Nam thường dùng Singapore. Ứng dụng hỗ trợ một phiên Xiaomi cho mỗi tài khoản Windows. Đăng xuất trước khi đổi tài khoản.
4. Chọn **Đăng nhập Xiaomi**. Nếu đồng ý, ứng dụng tải [xiaomi-home-cli v0.2.0](https://github.com/xeodou/xiaomi-home-cli/releases/tag/v0.2.0) từ GitHub và kiểm tra SHA-256 trước khi chạy. Đọc [quyền truy cập](PRIVACY.md) và kiểm tra tên ứng dụng, phạm vi cấp quyền trên trang Xiaomi.
5. Sau khi đăng nhập, sao chép đầy đủ địa chỉ chuyển hướng bắt đầu bằng `https://127.0.0.1:8000/login_redirect` từ thanh địa chỉ vào ô bảo mật của CleanHub. Trang nội bộ có thể không tải được. Không chia sẻ URL, không tắt bảo mật trình duyệt.
6. Nếu có nhiều máy, chọn robot cần điều khiển. **Tìm lại** đồng bộ danh sách. Thu nhỏ cửa sổ để chạy dưới khay hệ thống. Nút X thoát ứng dụng.

## Bảng điều khiển tiêu chuẩn

| Tính năng | D9 · p2009 | W10 · p2027 |
|---|---|---|
| Pin, trạng thái, diện tích, thời gian | Có | Thử nghiệm |
| Bắt đầu, tạm dừng, về trạm, lực hút | Có | Thử nghiệm |
| Trạng thái giặt, sấy và độ ẩm giẻ | Không | Thử nghiệm |
| Chọn phòng theo lịch một phòng | Thử nghiệm | Chưa mở |
| Khung bản đồ trực tiếp | Tùy firmware | Chưa xác minh |

Chỉ hai mã model trên được nhận diện. W10 Pro là model khác. Điều khiển khởi động giặt và sấy chưa được triển khai. Để tải tệp bản đồ đám mây của D9, dùng D9 nâng cao. Nếu robot trả khung I nén zlib tương thích, nút **Tải bản đồ** có thể hiển thị sơ đồ. Không có ảnh nhà mặc định. Sau khi yêu cầu bản đồ, ứng dụng thử làm mới khi robot hoạt động. Trạng thái được kiểm tra mỗi phút với máy đang chọn khi cửa sổ chọn phòng đóng.

D9 dùng mục **Theo phòng** để đọc lịch có đúng một phòng. Đối chiếu giờ của lịch đã tắt với Xiaomi Home. Chọn tối đa bốn phòng cùng bản đồ và xác nhận tầng, thứ tự, lực hút, nước lau trước khi chạy. Không tự tạo hoặc sửa lịch. Kiểm tra thực địa trước khi tin vào chức năng này. Bản dùng chung không mang theo vùng bấm từ ảnh của bản cá nhân.

## Build

Cài Go 1.26 trở lên và bật kết nối Internet để tải mã nguồn xiaomi-home-cli v0.2.0 đã ghim theo commit và SHA-256. Chạy `./build.ps1` từ PowerShell trên Windows x64. Script dùng trình biên dịch C# của .NET Framework và chạy kiểm thử ngoại tuyến cho cả hai giao diện. Kết quả ở `dist/CleanHub.exe`. Chạy `dist/CleanHub.exe --test --preview` để tạo ảnh mô phỏng. GitHub Actions thực hiện build và tải bản thử nghiệm lên mục Artifacts của workflow, không tự xuất bản Release.

Thông số tham chiếu [D9](https://miot-spec.org/miot-spec-v2/instance?type=urn:miot-spec-v2:device:vacuum:0000A006:dreame-p2009:1), [W10](https://miot-spec.org/miot-spec-v2/instance?type=urn:miot-spec-v2:device:vacuum:0000A006:dreame-p2027:1), [Dreame Vacuum](https://github.com/Tasshack/dreame-vacuum) và [thảo luận hỗ trợ D9](https://github.com/rytilahti/python-miio/issues/870).

## Trước khi phát hành công khai

Kiểm thử đăng nhập và lệnh trên thiết bị thật, đặc biệt là W10. Rà soát quyền sử dụng OAuth, điều khoản API, cách xử lý tệp phiên tạm và giấy phép của các thành phần liên quan. Chọn giấy phép dự án và ký tệp phát hành. Chưa cấp giấy phép phân phối lại trong bản này.
