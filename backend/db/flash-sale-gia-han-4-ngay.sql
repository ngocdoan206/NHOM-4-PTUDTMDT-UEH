-- Bước 6b: gia hạn thêm 4 ngày cho các đợt flash sale đang chạy.
-- CHỈ CHẠY MỘT LẦN trên mỗi CSDL (LocalDB của từng máy, Somee): chạy lại sẽ cộng thêm 4 ngày nữa.
-- CSDL tạo mới sau bước này không cần chạy vì Data/Seed/products.json đã có hạn mới.
-- Cách chạy trên máy: sqlcmd -S "(localdb)\mssqllocaldb" -d "<tên CSDL trong appsettings.json>" -E -f 65001 -i flash-sale-gia-han-4-ngay.sql
SET NOCOUNT ON;

UPDATE Products
SET SaleEndAt = DATEADD(day, 4, SaleEndAt)
WHERE SaleEndAt IS NOT NULL AND SaleEndAt > GETDATE();

SELECT Sku, Name, SalePrice, SaleEndAt
FROM Products
WHERE SaleEndAt IS NOT NULL AND SaleEndAt > GETDATE()
ORDER BY SaleEndAt, Sku;
