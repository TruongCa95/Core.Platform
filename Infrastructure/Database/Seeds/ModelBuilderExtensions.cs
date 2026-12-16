using Domain.Entities.Payroll;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database.Seeds
{
    public static class ModelBuilderExtensions
    {
        // Seed ids must stay constant: with random ids every scaffolded migration deleted and re-inserted these rows.
        public static void SeedKPICriteriaAndScales(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<KPICriteria>().HasData(
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000001"), Criteria = "Thầy giáo của ITS chỉ đạo, hướng dẫn học sinh có thành tích đặc biệt xuất sắc ở các cuộc thi của Trường, của Quốc gia", Point = "+40đ", Type = "plus", DisplayOrder = 1, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000002"), Criteria = "Thầy giáo có đóng góp về góp ý, ý tưởng, tham gia trực tiếp hiện thực hóa ý tưởng đạt hiệu quả vượt bậc", Point = "+40đ", Type = "plus", DisplayOrder = 2, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000003"), Criteria = "Thầy giáo có những cống hiến quên mình vì sự phát triển của Tổ chức được quản lý trực tiếp đánh giá xuất sắc / đề xuất từ quản lý trực tiếp", Point = "+40đ", Type = "plus", DisplayOrder = 3, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000004"), Criteria = "Lớp không có học sinh ở dưới điểm 9 trong các bài kiểm tra, điểm thi học kỳ trên trường", Point = "+25đ", Type = "plus", DisplayOrder = 4, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000005"), Criteria = "Phụ huynh ý kiến khen / giới thiệu thêm học sinh cho lớp / trung tâm", Point = "+15đ", Type = "plus", DisplayOrder = 5, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000006"), Criteria = "Đi dạy đầy đủ 100% các buổi dạy được phân công trong tháng", Point = "+5đ", Type = "plus", DisplayOrder = 6, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000007"), Criteria = "Lớp không có học sinh ở dưới điểm 8 trong các bài kiểm tra", Point = "+10đ", Type = "plus", DisplayOrder = 7, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000008"), Criteria = "Lớp có trên 80% học sinh điểm thi trên 8", Point = "+10đ", Type = "plus", DisplayOrder = 8, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000009"), Criteria = "Lớp có 1 hoặc 2 học sinh có điểm kiểm tra / thi từ 7 đến < 8 điểm", Point = "-5đ", Type = "minus", DisplayOrder = 9, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000010"), Criteria = "Lớp có 3 hoặc 4 học sinh có điểm kiểm tra / thi từ 7 đến < 8 điểm", Point = "-10đ", Type = "minus", DisplayOrder = 10, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000011"), Criteria = "Từ chối dạy những buổi theo lịch đã đăng ký", Point = "-10đ", Type = "minus", DisplayOrder = 11, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000012"), Criteria = "Lớp có 5 hoặc 6 bạn học sinh có điểm kiểm tra / thi từ 7 đến < 8 điểm", Point = "-15đ", Type = "minus", DisplayOrder = 12, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000013"), Criteria = "Lớp có 1 hoặc 2 học sinh có điểm kiểm tra / thi từ 6 đến < 7 điểm", Point = "-10đ", Type = "minus", DisplayOrder = 13, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000014"), Criteria = "Lớp có 3 hoặc 4 học sinh có điểm kiểm tra / thi từ 6 đến < 7 điểm", Point = "-15đ", Type = "minus", DisplayOrder = 14, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000015"), Criteria = "Lớp có 5 hoặc 6 bạn học sinh có điểm kiểm tra / thi từ 6 đến < 7 điểm", Point = "-20đ", Type = "minus", DisplayOrder = 15, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPICriteria { Id = new Guid("00000000-0000-0000-0000-000000000016"), Criteria = "Lớp có bạn học sinh có điểm kiểm tra / thi < 6 điểm", Point = "-40đ", Type = "minus", DisplayOrder = 16, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) }
            );

            modelBuilder.Entity<KPIScale>().HasData(
                new KPIScale { Id = new Guid("00000000-0000-0000-0000-000000000101"), Grade = "Ki A*", Score = "140đ", Factor = 1.4m, Description = "Xuất sắc vượt bậc", DisplayOrder = 1, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPIScale { Id = new Guid("00000000-0000-0000-0000-000000000102"), Grade = "Ki A", Score = "125đ", Factor = 1.25m, Description = "Xuất sắc", DisplayOrder = 2, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPIScale { Id = new Guid("00000000-0000-0000-0000-000000000103"), Grade = "Ki B+", Score = "110đ", Factor = 1.1m, Description = "Khá giỏi", DisplayOrder = 3, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPIScale { Id = new Guid("00000000-0000-0000-0000-000000000104"), Grade = "Ki B", Score = "100đ", Factor = 1.0m, Description = "Đạt chuẩn (Mặc định)", DisplayOrder = 4, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPIScale { Id = new Guid("00000000-0000-0000-0000-000000000105"), Grade = "Ki C+", Score = "90đ", Factor = 0.9m, Description = "Cần cố gắng", DisplayOrder = 5, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPIScale { Id = new Guid("00000000-0000-0000-0000-000000000106"), Grade = "Ki C", Score = "80đ", Factor = 0.8m, Description = "Chưa đạt", DisplayOrder = 6, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) },
                new KPIScale { Id = new Guid("00000000-0000-0000-0000-000000000107"), Grade = "Ki D", Score = "60đ", Factor = 0.65m, Description = "Vi phạm / Kém", DisplayOrder = 7, IsActive = true, CreatedDate = new DateTime(2026, 1, 1), UpdatedDate = new DateTime(2026, 1, 1) }
            );
        }

        /// <summary>The contract type every teacher has until assigned another, with the 2% that was hard-coded before.</summary>
        public static readonly Guid DefaultTaxContractTypeId = new("00000000-0000-0000-0000-00000000a001");

        public static void SeedDefaultTax(this ModelBuilder modelBuilder)
        {
            var seeded = new DateTime(2026, 12, 15);
            modelBuilder.Entity<TaxContractType>().HasData(new TaxContractType
            {
                Id = DefaultTaxContractTypeId, Code = "DEFAULT", Name = "Mặc định", IsDefault = true, DisplayOrder = 0,
                Description = "Áp dụng cho giáo viên chưa được gán loại hợp đồng.",
                IsActive = true, CreatedDate = seeded, UpdatedDate = seeded
            });
            modelBuilder.Entity<TaxRule>().HasData(new TaxRule
            {
                Id = new Guid("00000000-0000-0000-0000-00000000a101"), ContractTypeId = DefaultTaxContractTypeId,
                EffectiveYear = 2000, EffectiveMonth = 1, Method = TaxMethod.Flat, Rate = 0.02m, BracketsJson = "[]",
                Note = "Tỷ lệ 2% trước đây được ghi cứng trong code.", IsActive = true, CreatedDate = seeded, UpdatedDate = seeded
            });
        }
    }
}
