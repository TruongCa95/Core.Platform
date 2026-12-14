using System.Globalization;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Timesheet.Contracts;
using Modules.Payroll.Contracts;

namespace Modules.Timesheet.Application.Queries.GetListTimesheet
{
    public class GetListTimesheetQueryHandler : IRequestHandler<GetListTimesheetQuery, PagedTimesheetResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private const decimal TaxRate = 0.02m;
        private readonly ICalculationSalaryService _calculationSalaryService;

        public GetListTimesheetQueryHandler(IUnitOfWork unitOfWork, ICalculationSalaryService calculationSalaryService)
        {
            _unitOfWork = unitOfWork;
            _calculationSalaryService = calculationSalaryService;
        }

        public async Task<PagedTimesheetResult> Handle(GetListTimesheetQuery request, CancellationToken cancellationToken)
        {
            // TODO: Role check for non-full access users commented out for future implementation
            var targetTeacherId = (!request.IsFullAccess)
                ? request.CurrentUserId
                : (request.SelectedTeacherId);

            var page = request.Page <= 0 ? 1 : request.Page;
            var pageSize = request.PageSize <= 0 ? 20 : request.PageSize;

            // The month filter is an English abbreviation ("Jan", "feb"...). Resolve it once so the
            // filter is translated to SQL instead of being evaluated in memory.
            int? reqMonthNumber = null;
            if (!string.IsNullOrEmpty(request.Month))
            {
                var idx = Array.FindIndex(
                    CultureInfo.InvariantCulture.DateTimeFormat.AbbreviatedMonthNames,
                    m => m.Equals(request.Month, StringComparison.OrdinalIgnoreCase));
                if (idx < 0 || idx > 11)
                {
                    // An unknown month name never matched anything before either.
                    return EmptyResult(page, pageSize);
                }
                reqMonthNumber = idx + 1;
            }

            var baseQuery =
                from r in _unitOfWork.ClassRoomTimeSheets.GetAll()
                where r.TimeSheetId != null
                join ts in _unitOfWork.TimeSheets.GetAll() on r.TimeSheetId equals ts.Id
                join cls in _unitOfWork.Classrooms.GetAll() on r.ClassRoomId equals cls.Id
                select new { r, ts, cls };

            if (targetTeacherId.HasValue && targetTeacherId.Value != Guid.Empty)
            {
                var teacherId = targetTeacherId.Value;
                // A recorded substitute wins over the class's own teacher.
                baseQuery = baseQuery.Where(x => (x.r.TeacherId ?? x.cls.TeacherId) == teacherId);
            }

            if (request.Year.HasValue)
            {
                // Range comparison keeps the filter index-friendly.
                var yearStart = new DateTime(request.Year.Value, 1, 1);
                var yearEnd = yearStart.AddYears(1);
                baseQuery = baseQuery.Where(x => x.ts.Date >= yearStart && x.ts.Date < yearEnd);
            }

            if (reqMonthNumber.HasValue)
            {
                var monthNumber = reqMonthNumber.Value;
                baseQuery = baseQuery.Where(x => x.ts.Date.Month == monthNumber);
            }

            // 1) Which months exist (tiny result) -> paginate on months instead of on every row.
            var allMonths = await baseQuery
                .Select(x => new { x.ts.Date.Year, x.ts.Date.Month })
                .Distinct()
                .ToListAsync(cancellationToken);

            var orderedMonths = allMonths
                .OrderByDescending(x => x.Year)
                .ThenByDescending(x => x.Month)
                .ToList();

            var totalCount = orderedMonths.Count;
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            var pageMonths = orderedMonths.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            if (pageMonths.Count == 0)
            {
                return new PagedTimesheetResult
                {
                    Results = new List<TimesheetResult>(),
                    Page = page,
                    PageSize = pageSize,
                    TotalCount = totalCount,
                    TotalPages = totalPages
                };
            }

            // 2) Load rows only for the months on this page. The page is a contiguous slice of the
            //    existing months, so every row inside the date range belongs to one of them.
            var newest = pageMonths[0];
            var oldest = pageMonths[^1];
            var rangeStart = new DateTime(oldest.Year, oldest.Month, 1);
            var rangeEnd = new DateTime(newest.Year, newest.Month, 1).AddMonths(1);

            var rows = await baseQuery
                .Where(x => x.ts.Date >= rangeStart && x.ts.Date < rangeEnd)
                .Select(x => new
                {
                    TimesheetId = x.ts.Id,
                    ClassroomId = x.cls.Id,
                    x.ts.Description,
                    x.ts.Date,
                    x.r.NumberOfStudent,
                    Level = x.r.Level ?? x.cls.Level,
                    x.cls.ClassCode,
                    x.cls.Allowance,
                    SessionTeacherId = x.r.TeacherId,
                    ClassTeacherId = x.cls.TeacherId
                })
                .ToListAsync(cancellationToken);

            // 3) Reviews in a single extra query.
            var timesheetIds = rows.Select(x => x.TimesheetId).Distinct().ToList();
            var reviewRows = timesheetIds.Count == 0
                ? new List<ReviewRow>()
                : await _unitOfWork.TimesheetReviews.GetAll()
                    .Where(r => timesheetIds.Contains(r.TimesheetId))
                    .Select(r => new ReviewRow
                    {
                        TimesheetId = r.TimesheetId,
                        StudentId = r.StudentId,
                        Name = r.Student != null ? r.Student.Name : string.Empty,
                        Review = r.Review,
                        Progress = r.Progress
                    })
                    .ToListAsync(cancellationToken);

            var reviewsByTimesheet = reviewRows
                .GroupBy(r => r.TimesheetId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(r => new TimesheetReviewDTO
                    {
                        StudentId = r.StudentId,
                        Name = r.Name,
                        Review = r.Review,
                        Progress = r.Progress
                    }).ToList());

            var salaries = await _unitOfWork.Salaries.GetAll()
                .Where(s => s.IsActive)
                .ToListAsync(cancellationToken);

            var kpiYears = pageMonths.Select(m => m.Year).Distinct().ToList();
            var monthlyKpiList = await _unitOfWork.TeacherClassMonthlyKPIs.GetAll()
                .Where(k => k.IsActive && kpiYears.Contains(k.Year))
                .ToListAsync(cancellationToken);
            var monthlyKpis = monthlyKpiList
                .GroupBy(k => (k.ClassroomId, k.Year, k.Month))
                .ToDictionary(g => g.Key, g => g.First());

            var salariesByLevel = salaries
                .GroupBy(s => s.Level)
                .ToDictionary(g => g.Key, g => g.ToList());

            var resultList = rows
                .Select(t =>
                {
                    decimal amount = 0;

                    if (salariesByLevel.TryGetValue(t.Level, out var salaryList) && salaryList.Count > 0)
                    {
                        var maxStudent = salaryList.Max(s => s.NumberOfStudent);
                        var target = t.NumberOfStudent >= maxStudent ? maxStudent : t.NumberOfStudent;
                        amount = salaryList
                            .Where(s => s.NumberOfStudent == target)
                            .Select(s => s.Money)
                            .FirstOrDefault();
                    }

                    var allowance = t.Allowance;
                    return new TimeSheetDTO
                    {
                        Id = t.TimesheetId,
                        ClassroomId = t.ClassroomId,
                        Description = t.Description,
                        Classcode = t.ClassCode,
                        Date = t.Date,
                        NumberOfStudent = t.NumberOfStudent,
                        Level = (int)t.Level,
                        TeacherId = t.SessionTeacherId ?? t.ClassTeacherId,
                        ClassTeacherId = t.ClassTeacherId,
                        Salary = amount,
                        Allowance = allowance,
                        TotalSalary = amount + allowance,
                        Reviews = reviewsByTimesheet.TryGetValue(t.TimesheetId, out var revs)
                            ? revs
                            : new List<TimesheetReviewDTO>()
                    };
                })
                .OrderByDescending(x => x.Date)
                .ToList();

            var groupedResult = resultList
                .GroupBy(ts => new
                {
                    Year = ts.Date.Year,
                    MonthInt = ts.Date.Month,
                    MonthStr = ts.Date.ToString("MMM yyyy")
                })
                .Select(g =>
                {
                    var year = g.Key.Year;
                    var monthInt = g.Key.MonthInt;

                    // Calculate total teaching salary with KPI factor for each class in this month
                    decimal teachingSalaryWithKPI = 0;
                    var classGroups = g.GroupBy(x => x.ClassroomId);
                    foreach (var cg in classGroups)
                    {
                        var baseClassSalarySum = cg.Sum(x => x.Salary);
                        var kpiFactor = monthlyKpis.TryGetValue((cg.Key, year, monthInt), out var kpiRecord)
                                ? _calculationSalaryService.CalculateKi(kpiRecord.KPI)
                                : 1.0m;
                        teachingSalaryWithKPI += baseClassSalarySum * kpiFactor;

                        foreach (var entry in cg)
                        {
                            entry.KpiFactor = kpiFactor;
                            entry.Tax = (entry.Salary * kpiFactor + entry.Allowance) * TaxRate;
                        }
                    }

                    decimal allowanceTotal = g.Sum(x => x.Allowance);
                    decimal grossTotal = teachingSalaryWithKPI + allowanceTotal;
                    decimal taxforCharity = Math.Round(grossTotal * TaxRate, 2);
                    decimal netTotal = grossTotal - taxforCharity;

                    return new TimesheetResult
                    {
                        Month = g.Key.MonthStr,
                        TimeSheet = g.ToList(),
                        AllowanceTotal = allowanceTotal,
                        GrossTotal = grossTotal,
                        TaxforCharity = taxforCharity,
                        NetTotal = netTotal
                    };
                })
                .ToList();

            return new PagedTimesheetResult
            {
                Results = groupedResult,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages
            };
        }

        private static PagedTimesheetResult EmptyResult(int page, int pageSize) => new()
        {
            Results = new List<TimesheetResult>(),
            Page = page,
            PageSize = pageSize,
            TotalCount = 0,
            TotalPages = 0
        };

        private sealed class ReviewRow
        {
            public Guid TimesheetId { get; set; }
            public Guid StudentId { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Review { get; set; } = string.Empty;
            public decimal? Progress { get; set; }
        }
    }
}
