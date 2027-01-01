Lunar Calendar
=====

### *Tác giả:* Đạt Nguyễn

### Giới thiệu
Đây là phần mềm dùng để chuyển đổi giữa ngày âm lịch và ngày dương lịch theo lịch Việt Nam, bao gồm lịch ngày và lịch tháng.

![Main window](/Images/MainWindow.png)

Tải về tại [trang release](https://github.com/phatdatnguyen/LunarCalendar/releases/).

Khi nhập năm, nhấn **Enter** để áp dụng hoặc **Esc** để khôi phục năm đang chọn. Bạn có thể quay về ngày hoặc tháng hiện tại ngay cả khi chưa nhập xong năm. Nếu mở lịch tháng qua đêm, màu đánh dấu ngày hôm nay sẽ tự cập nhật mà không đổi tháng đang xem.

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


