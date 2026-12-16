-- Chọn kết nối .\SQLEXPRESS, xác thực Windows. F5 để xem lại sau khi bấm Lưu.
USE [SmartRent];
GO
SET NOCOUNT ON;

-- Thay NULL bằng mã cụ thể, ví dụ N'G101', để theo dõi một phòng.
DECLARE @room_code nvarchar(128) = NULL;
SELECT TOP (40) id, property_name, floor_name, code, name, status,
       monthly_rent, deposit, tenant_name, created_at, updated_at
FROM dbo.v_room_list
WHERE @room_code IS NULL OR code = @room_code
ORDER BY updated_at DESC, id DESC;

-- Xem cả thao tác xóa hoặc thay đổi giá có lý do.
SELECT TOP (40) id, actor, action, entity_kind, entity_id, entity_label,
       description, [before], [after], reason, created_at, updated_at
FROM dbo.v_latest_changes ORDER BY id DESC;

SELECT TOP (20) id, code, full_name, phone, email, created_at, updated_at
FROM dbo.tenants ORDER BY updated_at DESC, id DESC;

SELECT TOP (20) id, code, property_id, tenant_id, room_id, status, created_at, updated_at
FROM dbo.contracts ORDER BY updated_at DESC, id DESC;

SELECT TOP (20) id, room_id, period, kind, previous_value, current_value, status, created_at, updated_at
FROM dbo.readings ORDER BY updated_at DESC, id DESC;

-- Số tiền đã thu và còn nợ tính theo phân bổ các phiếu thu còn hiệu lực.
SELECT TOP (30) p.code AS receipt, p.amount, p.status, i.code AS invoice, i.room_code,
       i.full_name, i.total, i.paid, i.outstanding, p.created_at, p.updated_at
FROM dbo.v_payment_allocations p JOIN dbo.v_invoice_balances i ON i.id = p.invoice_id
ORDER BY p.updated_at DESC, p.payment_id DESC;

-- Phiên bản giá của từng cơ sở, bao gồm lịch áp dụng trong tương lai.
SELECT property_id, effective_from, invoice_day, is_cancelled,
       JSON_VALUE(prices, '$.ElectricityPrice') AS electricity_price,
       JSON_VALUE(prices, '$.WaterPrice') AS water_price, created_at, updated_at
FROM dbo.tariffs ORDER BY updated_at DESC, id DESC;

-- Giá riêng để trống khi phòng tự động dùng bảng giá cơ sở.
SELECT property_id, code, inherit_tariff,
       JSON_VALUE(custom_tariff, '$.ElectricityPrice') AS custom_electricity_price,
       JSON_VALUE(custom_tariff, '$.WaterPrice') AS custom_water_price, created_at, updated_at
FROM dbo.rooms WHERE @room_code IS NULL OR code = @room_code
ORDER BY updated_at DESC, id DESC;

SELECT TOP (20) id, code, [date], direction, category_id, amount, description, is_voided, created_at, updated_at
FROM dbo.cash_entries ORDER BY updated_at DESC, id DESC;

SELECT TOP (20) id, code, title, status, priority, room_id, created_at, updated_at
FROM dbo.tickets ORDER BY updated_at DESC, id DESC;
GO
