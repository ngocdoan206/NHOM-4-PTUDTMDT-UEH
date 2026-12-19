# Kịch bản kiểm thử đồng thời: điểm thành viên

Chạy tay vì bộ test hiện có không dựng được SQL Server (chỉ có test hàm thuần). Mỗi kịch bản mở hai tab trình duyệt, bấm gần như cùng lúc, rồi kiểm tra bằng câu lệnh SQL bên dưới. Dùng cơ sở dữ liệu local, không chạy trên bản Somee.

## 1. Đổi điểm song song

- Chuẩn bị: khách có 1.000 điểm dùng được (admin cộng ở `/Admin/Diem`, dùng tài khoản admin khác khách).
- Làm: ở hai tab `/ThanhVien`, cùng nhập 600 điểm, bấm Xác nhận ở hai tab sát nhau.
- Kỳ vọng: chỉ một lần thành công, lần kia báo không đủ điểm. Không có lô nào âm; số mã chưa dùng tối đa 3; số lần đổi trong tháng tối đa 5.

```sql
SELECT SUM(ConLai) AS TongConLai, MIN(ConLai) AS NhoNhat FROM LoyaltyTransactions WHERE UserId = '<id khách>';
SELECT COUNT(*) AS LanDoiThangNay FROM LoyaltyTransactions WHERE UserId = '<id khách>' AND Type = 2 AND CreatedAt >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1);
```

## 2. Hoàn tất một đơn hai lần

- Làm: mở hai tab chi tiết cùng một đơn đang ở bước cuối, bấm Hoàn tất ở cả hai tab sát nhau.
- Kỳ vọng: điểm chỉ được cộng một lần.

```sql
SELECT COUNT(*) AS SoDongCong FROM LoyaltyTransactions WHERE OrderId = <id đơn> AND Type = 1;   -- phải bằng 1
```

## 3. Thu hồi song song

- Làm: ở hai tab chi tiết cùng đơn đã hoàn tất, nhập lý do và bấm "Ghi nhận trả hàng/hoàn tiền và thu hồi điểm" (để trống số tiền) ở cả hai tab sát nhau.
- Kỳ vọng: một lần thành công, lần kia báo đã thu hồi hết. Tổng tiền trả lại không vượt tiền tính điểm của đơn.

```sql
SELECT SUM(SoTienTinhDiem) AS Tong FROM LoyaltyTransactions WHERE OrderId = <id đơn> AND Type IN (1, 4);   -- không âm, bằng 0 khi trả cả đơn
```

## 4. Một mã điểm dùng ở hai đơn cùng lúc

- Chuẩn bị: khách có hai đơn nháp (hai giỏ lần lượt) và một mã điểm chưa dùng.
- Làm: ở hai tab Đặt hàng, nhập cùng mã, bấm Đặt hàng sát nhau (có thể thử bằng một tab thanh toán VNPay đang giữ chỗ).
- Kỳ vọng: chỉ một đơn có mã.

```sql
SELECT UsedCount, UsageLimit FROM Vouchers WHERE Code = '<mã>';        -- UsedCount = 1
SELECT COUNT(*) FROM Orders WHERE VoucherId = <id mã> AND Status <> 7;  -- bằng 1
```
