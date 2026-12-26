CREATE OR ALTER VIEW dbo.v_room_list AS
SELECT r.id, p.name AS property_name, f.name AS floor_name, r.code, r.name, r.status, r.monthly_rent, r.deposit,
       t.full_name AS tenant_name, o.check_in_date, r.created_at, r.updated_at
FROM dbo.rooms r JOIN dbo.properties p ON p.id = r.property_id
LEFT JOIN dbo.floors f ON f.id = r.floor_id
LEFT JOIN dbo.occupancies o ON o.room_id = r.id AND o.status = 'Active'
LEFT JOIN dbo.tenants t ON t.id = o.tenant_id;
GO
CREATE OR ALTER VIEW dbo.v_invoice_items AS
SELECT i.id AS invoice_id, i.code, j.*, i.created_at, i.updated_at
FROM dbo.invoices i CROSS APPLY OPENJSON(i.items) WITH (
    kind nvarchar(60) '$.Kind', description nvarchar(500) '$.Description', quantity decimal(20,4) '$.Quantity',
    unit nvarchar(50) '$.Unit', unit_price decimal(20,4) '$.UnitPrice', amount decimal(20,4) '$.Amount',
    detail nvarchar(max) '$.Detail', price_source nvarchar(500) '$.PriceSource') j;
GO
CREATE OR ALTER VIEW dbo.v_payment_allocations AS
SELECT p.id AS payment_id, p.code, p.status, p.received_at, j.invoice_id, j.amount, p.created_at, p.updated_at
FROM dbo.payments p CROSS APPLY OPENJSON(p.allocations)
WITH (invoice_id int '$.InvoiceId', amount decimal(20,4) '$.Amount') j;
GO
CREATE OR ALTER VIEW dbo.v_invoice_balances AS
SELECT i.id, i.code, i.period, r.code AS room_code, t.full_name, i.status, i.due_date,
       s.total, COALESCE(a.paid,0) AS paid,
       CASE WHEN i.status = 'Issued' AND s.total > COALESCE(a.paid,0) THEN s.total-COALESCE(a.paid,0) ELSE 0 END AS outstanding,
       i.created_at, i.updated_at
FROM dbo.invoices i JOIN dbo.rooms r ON r.id=i.room_id JOIN dbo.tenants t ON t.id=i.tenant_id
OUTER APPLY (SELECT SUM(amount) AS subtotal FROM dbo.v_invoice_items WHERE invoice_id=i.id) b
OUTER APPLY (SELECT SUM(amount) AS adjustments FROM OPENJSON(i.adjustments) WITH(amount decimal(20,4) '$.Amount')) c
CROSS APPLY (SELECT COALESCE(b.subtotal,0)+COALESCE(c.adjustments,0) AS net) n
CROSS APPLY (SELECT CASE WHEN n.net<0 THEN 0 ELSE n.net END AS total) s
OUTER APPLY (SELECT SUM(amount) AS paid FROM dbo.v_payment_allocations WHERE invoice_id=i.id AND status='Completed') a;
GO
CREATE OR ALTER VIEW dbo.v_contract_versions AS
SELECT c.id AS contract_id, c.code, c.room_id, c.tenant_id, j.*, c.created_at, c.updated_at
FROM dbo.contracts c CROSS APPLY OPENJSON(c.versions) WITH (
    version_no int '$.VersionNo', kind nvarchar(60) '$.Kind', effective_from date '$.EffectiveFrom',
    start_date date '$.StartDate', end_date date '$.EndDate', monthly_rent decimal(20,4) '$.MonthlyRent',
    deposit decimal(20,4) '$.Deposit', payment_day int '$.PaymentDay') j;
GO
CREATE OR ALTER VIEW dbo.v_latest_changes AS
SELECT id, actor, action, entity_kind, entity_id, entity_label, description, [before], [after], reason, created_at, updated_at
FROM dbo.audit_entries;
GO
CREATE OR ALTER VIEW dbo.v_website_rooms AS
SELECT r.id AS room_id, r.code, r.name, p.id AS property_id, p.name AS property_name,
       CONCAT_WS(', ', NULLIF(p.address_line,''), NULLIF(p.ward,''), NULLIF(p.province,'')) AS address, p.hotline_phone,
       f.name AS floor_name, r.type, r.area, r.capacity, r.monthly_rent, r.deposit, r.status,
       CAST(CASE WHEN r.status = 'Available' AND h.held = 0 THEN 1 ELSE 0 END AS bit) AS is_available,
       r.description, r.amenities, r.custom_amenities, c.id AS cover_photo_id, n.photo_count, r.updated_at
FROM dbo.rooms r JOIN dbo.properties p ON p.id = r.property_id
LEFT JOIN dbo.floors f ON f.id = r.floor_id
LEFT JOIN dbo.room_photos c ON c.room_id = r.id AND c.is_cover = 1
CROSS APPLY (SELECT COUNT(*) AS photo_count FROM dbo.room_photos WHERE room_id = r.id) n
CROSS APPLY (SELECT COUNT(*) AS held FROM dbo.reservations WHERE room_id = r.id AND status = 'Active') h
WHERE r.status <> 'Hidden' AND p.status = 'Active';
GO
CREATE OR ALTER VIEW dbo.v_website_room_photos AS
SELECT i.id AS photo_id, i.room_id, i.sort_order, i.is_cover, i.content_type, i.width, i.height,
       i.thumbnail, i.content, i.updated_at
FROM dbo.room_photos i JOIN dbo.v_website_rooms r ON r.room_id = i.room_id;
