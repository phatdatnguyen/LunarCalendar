Lunar Calendar
=====

### *Tác giả:* Đạt Nguyễn

### Giới thiệu
Ứng dụng chuyển đổi ngày âm và ngày dương theo lịch Việt Nam hoặc Trung Quốc, hiển thị lịch ngày, lịch tháng và quản lý sự kiện cá nhân.

![Main window](/Images/MainWindow.png)

Tải về tại [trang release](https://github.com/phatdatnguyen/LunarCalendar/releases/).

Khi nhập năm, nhấn **Enter** để áp dụng hoặc **Esc** để khôi phục năm đang chọn. Bạn có thể quay về ngày hoặc tháng hiện tại ngay cả khi chưa nhập xong năm. Nếu mở lịch tháng qua đêm, màu đánh dấu ngày hôm nay sẽ tự cập nhật mà không đổi tháng đang xem.

### Cài đặt lịch

Chọn **Lịch → Cài đặt...** rồi chọn **Lịch Việt Nam (UTC+7)** hoặc **Lịch Trung Quốc (UTC+8)**. Lịch Việt Nam là mặc định. Khi đổi lịch, ứng dụng giữ ngày dương đang xem và tính lại ngày âm, tháng nhuận, các sự kiện lặp âm lịch và phần xem trước. Các sự kiện một lần và mốc bắt đầu, kết thúc đã lưu vẫn giữ nguyên ngày dương. Nút **Hôm nay** dùng ngày hiện tại trên máy.

- Trong **Lịch ngày**, chọn nhóm chữ muốn chỉnh, chẳng hạn ngày dương, thứ trong tuần, ngày tháng năm âm lịch, tên can chi hoặc chữ “nhuận”. Có thể đổi phông, kiểu chữ, cỡ chữ và màu. Cỡ chữ được giới hạn theo từng vùng để nội dung vừa khung.
- Trong **Lịch tháng**, có thể chỉnh riêng tiêu đề thứ, số ngày dương và số ngày âm. Màu thứ Bảy, Chủ nhật và ngày ngoài tháng được ưu tiên hơn màu chữ thông thường. Màu nền của ngày hôm nay cũng có thể thay đổi.
- Nhấn **Chọn ảnh nền…** để chọn ảnh PNG, JPEG hoặc BMP riêng cho từng tab. Ảnh tối đa 32 MB và 50 triệu điểm ảnh. Ứng dụng lưu bản sao có cạnh dài tối đa 1.200 điểm ảnh. Có thể di chuyển hoặc xóa ảnh gốc sau khi lưu.
- Xem thay đổi ở khung bên phải. **Đặt lại mục đang chọn** khôi phục kiểu chữ hoặc màu của một mục. **Ảnh mặc định** khôi phục riêng ảnh nền của tab. **Khôi phục mặc định** đặt lại cả hai tab và loại lịch. Nhấn **Lưu** để áp dụng hoặc **Hủy** để bỏ thay đổi.

Ứng dụng lưu lựa chọn và cả hai ảnh nền trong `%LocalAppData%\LunarCalendar\settings.json` và đọc lại khi mở. Tệp này độc lập với dữ liệu sự kiện. **Lịch → Thoát** đóng ứng dụng.

Nếu một cửa sổ khác đã lưu cài đặt, hãy mở lại ứng dụng để dùng bản mới nhất trước khi chỉnh tiếp. Nếu ứng dụng báo không đọc được tệp cài đặt, tệp gốc sẽ được giữ nguyên. Để bắt đầu lại với cài đặt mặc định, đóng ứng dụng rồi đổi tên `settings.json` để giữ một bản sao trước khi mở lại.

### Quản lý sự kiện

Để dùng thử, chọn **Sự kiện → Nhập sự kiện…** và mở [Examples/SuKienMau.json](Examples/SuKienMau.json) trong thư mục ứng dụng. Tệp gồm Quốc khánh, Lễ Tạ ơn, Tết Nguyên Đán và ăn chay ngày rằm, tính từ năm 2020. Các sự kiện chỉ được thêm khi bạn nhập tệp.

Mở **Sự kiện → Sự kiện dương lịch…** hoặc **Sự kiện → Sự kiện âm lịch…**, chọn **Thêm**, nhập tên và ngày bắt đầu. Chọn cách lặp, kiểm tra tối đa 5 lần xuất hiện trong **Xem trước** rồi nhấn **Lưu**. Mỗi dòng xem trước hiển thị ngày dương (DL) và ngày âm (ÂL) tương ứng. Với sự kiện đã kết thúc, ứng dụng hiển thị các lần xuất hiện tính từ ngày bắt đầu.

| Ví dụ | Loại lịch | Lặp lại | Cách đặt |
|---|---|---|---|
| Quốc khánh | Dương | Hằng năm | Theo ngày, ngày 2 tháng 9 |
| Lễ Tạ ơn | Dương | Hằng năm | Theo thứ trong tháng, Thứ năm, Lần 4, tháng 11 |
| Họp nhóm | Dương | Hằng tuần | Chọn ngày bắt đầu đúng thứ muốn họp |
| Tết Nguyên Đán | Âm | Hằng năm | Ngày 1 tháng 1, chỉ tháng thường |
| Giỗ ông bà | Âm | Hằng năm | Chọn ngày, tháng giỗ và cách xử lý tháng nhuận theo gia đình |
| Ăn chay ngày rằm | Âm | Hằng tháng | Ngày 15, cả tháng thường và tháng nhuận |
| Giao thừa | Âm | Hằng năm | Ngày cuối năm |

- **Ngày bắt đầu** là mốc sớm nhất có thể diễn ra sự kiện. Với lịch âm, nhập ngày âm và đánh dấu **Nhuận** nếu chính ngày bắt đầu thuộc tháng nhuận. Ngày kết thúc tùy chọn luôn nhập theo dương lịch và được tính trọn ngày.
- **Tháng nhuận** có bốn lựa chọn. Có thể chọn chỉ tháng thường, cả hai tháng, chỉ tháng nhuận, hoặc ưu tiên tháng nhuận và dùng tháng thường khi không có tháng nhuận tương ứng. Mặc định lặp hằng tháng tính cả hai. Lặp hằng năm mặc định chỉ tính tháng thường, trừ khi ngày bắt đầu nằm trong tháng nhuận thì ưu tiên tháng nhuận.
- **Nếu thiếu ngày**, có thể dùng ngày cuối tháng hoặc bỏ qua lần đó. Ví dụ ngày 30 âm lịch có thể chuyển về ngày 29 trong tháng thiếu. Với quy tắc theo thứ, nếu tháng đó không có lần thứ 5 thì sự kiện được bỏ qua. Chọn **Cuối cùng** nếu muốn lần cuối bất kể số tuần.
- **Lịch ngày** có nút thêm nhanh và danh sách sự kiện. Nhấp đúp vào tên để chỉnh sửa. Trong **Lịch tháng**, rê chuột lên ô có chấm màu để xem tên, nhấp đúp để xem danh sách hoặc nhấp chuột phải để thêm sự kiện hay chuyển đến lịch ngày. Dấu cộng sau 3 chấm cho biết còn sự kiện khác.
- Trong cửa sổ quản lý, tìm theo tên hoặc ghi chú, lọc theo trạng thái, nhấp tiêu đề cột để sắp xếp. **Sửa**, **Tắt** và **Xóa** áp dụng cho toàn bộ chuỗi lặp. **Nhân bản** tạo sự kiện độc lập. Sự kiện cả ngày được đánh dấu trong ứng dụng, chưa có thông báo Windows.

### Lưu và khôi phục dữ liệu

Sự kiện được lưu trên máy theo tài khoản Windows trong `%LocalAppData%\LunarCalendar\events.json`. Tệp chứa cả ghi chú dưới dạng văn bản, hãy cân nhắc khi chia sẻ. Khi cập nhật, ứng dụng giữ phiên bản trước trong `events.backup.json`. Nếu tệp chính hỏng, ứng dụng có thể khôi phục từ bản sao sau khi bạn đồng ý và giữ riêng tệp lỗi.

Dùng **Sự kiện → Xuất sự kiện…** để sao lưu cả hai lịch vào một tệp JSON. **Nhập sự kiện…** nhận tệp đã xuất từ ứng dụng, bỏ qua bản ghi giống hệt và hủy toàn bộ lần nhập nếu cùng mã nhưng khác nội dung. Nếu cửa sổ khác vừa thay đổi dữ liệu, chọn **Tải lại dữ liệu** trước khi chỉnh sửa tiếp.

### Biên dịch và kiểm tra

Ứng dụng và bộ kiểm tra sử dụng .NET 10 LTS. Để chạy bản phát hành phụ thuộc vào .NET, hãy cài .NET 10 Desktop Runtime cho Windows. Để biên dịch và kiểm tra, hãy dùng .NET SDK 10 hoặc mới hơn.

```powershell
dotnet build LunarCalendar.csproj -c Release
dotnet test LunarCalendar.sln -c Release
```

Bộ kiểm tra dùng NUnit và được tích hợp vào Test Explorer của Visual Studio. Các gói NuGet cần thiết sẽ được khôi phục khi chạy lần đầu. Xem [hướng dẫn kiểm tra](tests/README.md) để chạy từng nhóm kiểm tra hoặc xuất báo cáo độ bao phủ mã.

### Phạm vi ngày tháng

Ngày dương lịch dùng lịch Gregory cho toàn bộ năm 1–9999, thống nhất với `DateTime`, thứ trong tuần và thao tác chuyển ngày của giao diện. Các ngày trước tháng 10/1582 cũng dùng quy tắc Gregory, không tự chuyển sang lịch Julius.

Năm âm lịch 0 được dùng cho những ngày đầu năm dương lịch 1. Các ngày âm lịch ngoài phạm vi biểu diễn của `DateTime` vẫn có thể có thông tin tháng, nhưng không thể chuyển thành `SolarDate`. Giao diện giới hạn lựa chọn ở các ngày có thể biểu diễn. Ngày không hợp lệ và tháng nhuận không tồn tại sẽ bị từ chối.

Phép tính âm lịch dùng công thức thiên văn gần đúng. Khi thời điểm trăng mới ở sát nửa đêm, chênh lệch vài phút giữa các dự báo có thể làm ngày đầu tháng lệch một ngày. Ví dụ, [Đài Thiên văn Hồng Kông](https://www.hko.gov.hk/en/gts/time/conversion.htm) lưu ý trường hợp tháng 9/2057 và tháng 8/2097 ở múi giờ UTC+8.

Các kiểm tra ở những năm cách xa hiện tại xác nhận tính nhất quán của phép chuyển đổi. Độ chính xác thiên văn và lịch sử ở những năm đó chưa được kiểm chứng.


