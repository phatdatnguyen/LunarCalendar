Lunar Calendar
=====

### *Tác giả:* Đạt Nguyễn

### Giới thiệu
Đây là phần mềm dùng để chuyển đổi giữa ngày âm lịch và ngày dương lịch theo lịch Việt Nam, bao gồm lịch ngày và lịch tháng.

![Main window](/Images/MainWindow.png)

Tải về tại [trang release](https://github.com/phatdatnguyen/LunarCalendar/releases/).

### Biên dịch và kiểm tra

Trên Windows, dùng .NET SDK 9 hoặc mới hơn và .NET 9 Windows Desktop Runtime:

```powershell
dotnet build LunarCalendar.csproj -c Release
dotnet test LunarCalendar.sln -c Release
```

Bộ kiểm tra dùng NUnit và được tích hợp vào Test Explorer của Visual Studio. Các gói NuGet cần thiết sẽ được khôi phục khi chạy lần đầu. Xem [hướng dẫn kiểm tra](tests/README.md) để chạy từng nhóm kiểm tra hoặc xuất báo cáo độ bao phủ mã.

### Phạm vi ngày tháng

Ngày dương lịch dùng lịch Gregory cho toàn bộ năm 1–9999, thống nhất với `DateTime`, thứ trong tuần và thao tác chuyển ngày của giao diện. Các ngày trước tháng 10/1582 cũng dùng quy tắc Gregory, không tự chuyển sang lịch Julius.

Năm âm lịch 0 được dùng cho những ngày đầu năm dương lịch 1. Các ngày âm lịch ngoài phạm vi biểu diễn của `DateTime` vẫn có thể có thông tin tháng, nhưng không thể chuyển thành `SolarDate`. Giao diện giới hạn lựa chọn ở các ngày có thể biểu diễn. Ngày không hợp lệ và tháng nhuận không tồn tại sẽ bị từ chối.

Các kiểm tra ở năm rất xa xác nhận tính nhất quán của phép chuyển đổi; chúng không xác nhận độ chính xác thiên văn hoặc lịch sử của công thức âm lịch tại những năm đó.


