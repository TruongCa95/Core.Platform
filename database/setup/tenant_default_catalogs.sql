-- OPTIONAL starting catalogs for ONE tenant: KPI criteria, KPI scale, and a default tax contract type (flat 2%).
--
-- What: inserts, for the tenant set below, the same starting values the API used to create on its own (TenantDefaults,
--       removed 2026-12-22). Each table is filled only when the tenant has no row in it yet, so existing catalogs are
--       never changed or duplicated.
-- Why:  nothing is seeded by code any more (user decision 2026-12-22: everything is configured per tenant and stored in
--       the database). Run this script if the tenant wants these values as a start; otherwise set the catalogs up by
--       hand on the screens "KPI" and "Thuế". Without any tax rule, the tax calculation still uses its built-in
--       fallback (flat 2%, TaxPlan.Fallback).
-- Where: the business database (`timesheet`), after the migrations. Any environment.
-- Re-runnable: yes (each block checks the tenant has no row in that table).
-- How to verify: the last SELECT shows the row counts of the tenant (16 criteria, 7 scale grades, 1 tax type, 1 rule
--       when it started empty).

USE `timesheet`;

SET @tenant_id := '<TENANT_ID>';   -- tenants.id of the tenant to set up
SET @now := UTC_TIMESTAMP(6);

START TRANSACTION;

-- KPI criteria
INSERT INTO `KPICriterias` (`Id`, `TenantId`, `Criteria`, `Point`, `Type`, `DisplayOrder`, `IsActive`, `CreatedBy`, `UpdatedBy`, `CreatedDate`, `UpdatedDate`)
SELECT UUID(), @tenant_id, d.Criteria, d.Point, d.Type, d.DisplayOrder, 1, 'setup-script', 'setup-script', @now, @now
FROM (
  SELECT 'Thầy giáo của ITS chỉ đạo, hướng dẫn học sinh có thành tích đặc biệt xuất sắc ở các cuộc thi của Trường, của Quốc gia' AS Criteria, '+40đ' AS Point, 'plus' AS Type, 1 AS DisplayOrder
  UNION ALL SELECT 'Thầy giáo có đóng góp về góp ý, ý tưởng, tham gia trực tiếp hiện thực hóa ý tưởng đạt hiệu quả vượt bậc', '+40đ', 'plus', 2
  UNION ALL SELECT 'Thầy giáo có những cống hiến quên mình vì sự phát triển của Tổ chức được quản lý trực tiếp đánh giá xuất sắc / đề xuất từ quản lý trực tiếp', '+40đ', 'plus', 3
  UNION ALL SELECT 'Lớp không có học sinh ở dưới điểm 9 trong các bài kiểm tra, điểm thi học kỳ trên trường', '+25đ', 'plus', 4
  UNION ALL SELECT 'Phụ huynh ý kiến khen / giới thiệu thêm học sinh cho lớp / trung tâm', '+15đ', 'plus', 5
  UNION ALL SELECT 'Đi dạy đầy đủ 100% các buổi dạy được phân công trong tháng', '+5đ', 'plus', 6
  UNION ALL SELECT 'Lớp không có học sinh ở dưới điểm 8 trong các bài kiểm tra', '+10đ', 'plus', 7
  UNION ALL SELECT 'Lớp có trên 80% học sinh điểm thi trên 8', '+10đ', 'plus', 8
  UNION ALL SELECT 'Lớp có 1 hoặc 2 học sinh có điểm kiểm tra / thi từ 7 đến < 8 điểm', '-5đ', 'minus', 9
  UNION ALL SELECT 'Lớp có 3 hoặc 4 học sinh có điểm kiểm tra / thi từ 7 đến < 8 điểm', '-10đ', 'minus', 10
  UNION ALL SELECT 'Từ chối dạy những buổi theo lịch đã đăng ký', '-10đ', 'minus', 11
  UNION ALL SELECT 'Lớp có 5 hoặc 6 bạn học sinh có điểm kiểm tra / thi từ 7 đến < 8 điểm', '-15đ', 'minus', 12
  UNION ALL SELECT 'Lớp có 1 hoặc 2 học sinh có điểm kiểm tra / thi từ 6 đến < 7 điểm', '-10đ', 'minus', 13
  UNION ALL SELECT 'Lớp có 3 hoặc 4 học sinh có điểm kiểm tra / thi từ 6 đến < 7 điểm', '-15đ', 'minus', 14
  UNION ALL SELECT 'Lớp có 5 hoặc 6 bạn học sinh có điểm kiểm tra / thi từ 6 đến < 7 điểm', '-20đ', 'minus', 15
  UNION ALL SELECT 'Lớp có bạn học sinh có điểm kiểm tra / thi < 6 điểm', '-40đ', 'minus', 16
) d
WHERE NOT EXISTS (SELECT 1 FROM `KPICriterias` WHERE `TenantId` = @tenant_id);

-- KPI scale
INSERT INTO `KPIScales` (`Id`, `TenantId`, `Grade`, `Score`, `Factor`, `Description`, `DisplayOrder`, `IsActive`, `CreatedBy`, `UpdatedBy`, `CreatedDate`, `UpdatedDate`)
SELECT UUID(), @tenant_id, d.Grade, d.Score, d.Factor, d.Description, d.DisplayOrder, 1, 'setup-script', 'setup-script', @now, @now
FROM (
  SELECT 'Ki A*' AS Grade, '140đ' AS Score, 1.4 AS Factor, 'Xuất sắc vượt bậc' AS Description, 1 AS DisplayOrder
  UNION ALL SELECT 'Ki A', '125đ', 1.25, 'Xuất sắc', 2
  UNION ALL SELECT 'Ki B+', '110đ', 1.1, 'Khá giỏi', 3
  UNION ALL SELECT 'Ki B', '100đ', 1.0, 'Đạt chuẩn (Mặc định)', 4
  UNION ALL SELECT 'Ki C+', '90đ', 0.9, 'Cần cố gắng', 5
  UNION ALL SELECT 'Ki C', '80đ', 0.8, 'Chưa đạt', 6
  UNION ALL SELECT 'Ki D', '60đ', 0.65, 'Vi phạm / Kém', 7
) d
WHERE NOT EXISTS (SELECT 1 FROM `KPIScales` WHERE `TenantId` = @tenant_id);

-- Default tax contract type (what a teacher without a tax profile gets) and its flat 2% rule
SET @has_tax := (SELECT COUNT(*) FROM `TaxContractTypes` WHERE `TenantId` = @tenant_id);
SET @tax_type_id := UUID();

INSERT INTO `TaxContractTypes` (`Id`, `TenantId`, `Code`, `Name`, `Description`, `IsDefault`, `DisplayOrder`, `IsActive`, `CreatedBy`, `UpdatedBy`, `CreatedDate`, `UpdatedDate`)
SELECT @tax_type_id, @tenant_id, 'DEFAULT', 'Mặc định', 'Áp dụng cho giáo viên chưa được gán loại hợp đồng.', 1, 0, 1,
       'setup-script', 'setup-script', @now, @now
FROM DUAL WHERE @has_tax = 0;

INSERT INTO `TaxRules` (`Id`, `TenantId`, `ContractTypeId`, `EffectiveYear`, `EffectiveMonth`, `Method`, `Rate`, `Threshold`,
                        `PersonalDeduction`, `DependentDeduction`, `BracketsJson`, `Note`, `IsActive`, `CreatedBy`, `UpdatedBy`, `CreatedDate`, `UpdatedDate`)
SELECT UUID(), @tenant_id, @tax_type_id, 2000, 1, 0 /* Flat */, 0.02, NULL, 0, 0, '[]', 'Tỷ lệ 2% trước đây được ghi cứng trong code.', 1,
       'setup-script', 'setup-script', @now, @now
FROM DUAL WHERE @has_tax = 0;

-- Check before committing, then COMMIT (or ROLLBACK).
SELECT
  (SELECT COUNT(*) FROM `KPICriterias` WHERE `TenantId` = @tenant_id) AS kpi_criteria,
  (SELECT COUNT(*) FROM `KPIScales` WHERE `TenantId` = @tenant_id) AS kpi_scale_grades,
  (SELECT COUNT(*) FROM `TaxContractTypes` WHERE `TenantId` = @tenant_id) AS tax_contract_types,
  (SELECT COUNT(*) FROM `TaxRules` WHERE `TenantId` = @tenant_id) AS tax_rules;

COMMIT;
