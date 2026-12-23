using System.Globalization;
using BuildingBlocks.Helpers;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;
using Modules.Payroll.Contracts;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Queries.GetListTimesheet
{
    public class GetListTimesheetQueryHandler : IRequestHandler<GetListTimesheetQuery, PagedTimesheetResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPayrollRates _rates;
        private readonly ITaxService _taxService;
        private readonly IClassroomQueries _classrooms;
        private readonly IPayrollPaymentQueries _payments;

        public GetListTimesheetQueryHandler(
            IUnitOfWork unitOfWork, IPayrollRates rates, ITaxService taxService, IClassroomQueries classrooms, IPayrollPaymentQueries payments)
        {
            _payments = payments;
            _unitOfWork = unitOfWork;
            _rates = rates;
            _taxService = taxService;
            _classrooms = classrooms;
        }

        public async Task<PagedTimesheetResult> Handle(GetListTimesheetQuery request, CancellationToken cancellationToken)
        {
            // Tenant-wide VIEW_ALL: the selected teacher (or everyone). VIEW_ALL held in some units only: the sessions of
            // those units' classes, without amounts, unless the caller asks for their own. Otherwise: the caller's own.
            // A caller without a user id must never fall through to "no teacher filter", which would mean everyone.
            var full = request.IsFullAccess && request.Scope.IsAll;
            var unitScope = request.ViewAllScope.Intersect(request.Scope);
            var asksForOwn = request.CurrentUserId is { } self && self != Guid.Empty && request.SelectedTeacherId == self;
            var unitMode = !full && !unitScope.IsNone && !asksForOwn;
            if (!full && !unitMode && (request.CurrentUserId is null || request.CurrentUserId == Guid.Empty))
            {
                return EmptyResult(request.Page <= 0 ? 1 : request.Page, request.PageSize <= 0 ? 20 : request.PageSize);
            }
            var targetTeacherId = full || unitMode
                ? request.SelectedTeacherId
                : request.CurrentUserId;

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

            // Classes are the Classroom module's: their details come through IClassroomQueries, not a join.
            var baseQuery =
                from r in _unitOfWork.ClassRoomTimeSheets.GetAll()
                where r.TimeSheetId != null && r.ClassRoomId != null
                join ts in _unitOfWork.TimeSheets.GetAll() on r.TimeSheetId equals ts.Id
                select new { r, ts };

            if (unitMode)
            {
                var unitClassIds = await _classrooms.GetIdsInUnitsAsync(unitScope.Units.ToList(), cancellationToken);
                baseQuery = baseQuery.Where(x => x.r.ClassRoomId != null && unitClassIds.Contains(x.r.ClassRoomId.Value));
            }

            if (targetTeacherId.HasValue && targetTeacherId.Value != Guid.Empty)
            {
                var teacherId = targetTeacherId.Value;
                // A recorded substitute wins over the class's own teacher.
                var ownClassIds = await _classrooms.GetIdsOfTeacherAsync(teacherId, cancellationToken);
                baseQuery = baseQuery.Where(x => x.r.TeacherId == teacherId || (x.r.TeacherId == null && ownClassIds.Contains(x.r.ClassRoomId!.Value)));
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

            var sessionRows = await baseQuery
                .Where(x => x.ts.Date >= rangeStart && x.ts.Date < rangeEnd)
                .Select(x => new
                {
                    TimesheetId = x.ts.Id,
                    ClassroomId = x.r.ClassRoomId!.Value,
                    x.ts.Description,
                    x.ts.Date,
                    x.r.NumberOfStudent,
                    x.r.Level,
                    SessionTeacherId = x.r.TeacherId,
                    x.ts.CompletedAt,
                })
                .ToListAsync(cancellationToken);

            var classes = (await _classrooms.GetByIdsAsync(sessionRows.Select(x => x.ClassroomId).Distinct().ToList(), cancellationToken))
                .ToDictionary(c => c.Id);
            var rows = sessionRows
                .Where(x => classes.ContainsKey(x.ClassroomId))
                .Select(x =>
                {
                    var cls = classes[x.ClassroomId];
                    return new
                    {
                        x.TimesheetId,
                        x.ClassroomId,
                        x.Description,
                        x.Date,
                        x.NumberOfStudent,
                        Level = x.Level ?? cls.Level,
                        cls.ClassCode,
                        cls.Allowance,
                        x.SessionTeacherId,
                        ClassTeacherId = cls.TeacherId,
                        x.CompletedAt,
                    };
                })
                .ToList();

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

            // Rates and KPI factors are Payroll's: the same ones the payroll report uses.
            var rates = await _rates.GetSessionRatesAsync(cancellationToken);
            var kpiYears = pageMonths.Select(m => m.Year).Distinct().ToList();
            var kpiFactors = await _rates.GetKpiFactorsAsync(kpiYears, cancellationToken);

            var resultList = rows
                .Select(t =>
                {
                    // Same rate lookup as the payroll report (MonthlyPayrollCalculator), so both show the same pay.
                    var amount = rates.For(t.Level, t.NumberOfStudent);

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
                        IsCompleted = t.CompletedAt != null,
                        CompletedAt = t.CompletedAt.AsUtc(),
                        Reviews = reviewsByTimesheet.TryGetValue(t.TimesheetId, out var revs)
                            ? revs
                            : new List<TimesheetReviewDTO>()
                    };
                })
                .OrderByDescending(x => x.Date)
                .ToList();

            // The tax rule of each teacher for each month (their contract type in force that month, else the default type).
            var taxPlans = await _taxService.ResolveAsync(
                resultList.Select(e => (e.TeacherId, e.Date.Year, e.Date.Month)), cancellationToken);

            // Approved / paid pay of these teachers and months, with its adjustments, for the month cards.
            var summaries = (await _payments.GetSummariesAsync(
                    resultList.Select(e => e.TeacherId).OfType<Guid>().Distinct().ToList(),
                    resultList.Select(e => (e.Date.Year, e.Date.Month)).Distinct().ToList(),
                    cancellationToken))
                .ToLookup(s => (s.Year, s.Month));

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

                    // KPI factor per class for the month; an entry's gross is its salary with KPI plus its allowance.
                    foreach (var cg in g.GroupBy(x => x.ClassroomId))
                    {
                        var kpiFactor = kpiFactors.TryGetValue((cg.Key, year, monthInt), out var factor) ? factor : 1.0m;
                        foreach (var entry in cg) entry.KpiFactor = kpiFactor;
                    }

                    // Only sessions confirmed as taught are paid (the same rule as the payroll report); the others are
                    // listed but earn nothing yet, so they carry no tax either.
                    var paid = g.Where(x => x.IsCompleted).ToList();
                    decimal allowanceTotal = paid.Sum(x => x.Allowance);
                    decimal grossTotal = paid.Sum(x => x.Salary * x.KpiFactor + x.Allowance);

                    // Tax is computed on each teacher's whole monthly gross (thresholds and brackets need the total),
                    // then shared out over that teacher's entries in proportion to their gross.
                    decimal taxTotal = 0;
                    var labels = new List<string>();
                    foreach (var teacherEntries in paid.GroupBy(x => x.TeacherId))
                    {
                        var plan = taxPlans.TryGetValue((teacherEntries.Key, year, monthInt), out var found) ? found : TaxPlan.Fallback;
                        var teacherGross = teacherEntries.Sum(x => x.Salary * x.KpiFactor + x.Allowance);
                        var teacherTax = plan.Compute(teacherGross);
                        taxTotal += teacherTax;
                        if (!labels.Contains(plan.Label)) labels.Add(plan.Label);
                        foreach (var entry in teacherEntries)
                        {
                            var entryGross = entry.Salary * entry.KpiFactor + entry.Allowance;
                            entry.Tax = teacherGross == 0 ? 0 : teacherTax * entryGross / teacherGross;
                        }
                    }

                    return new TimesheetResult
                    {
                        Month = g.Key.MonthStr,
                        TimeSheet = g.ToList(),
                        AllowanceTotal = allowanceTotal,
                        GrossTotal = grossTotal,
                        TaxforCharity = taxTotal,
                        TaxLabel = labels.Count == 1 ? labels[0] : "Nhiều cách tính (theo từng giáo viên)",
                        NetTotal = grossTotal - taxTotal,
                        Payments = summaries[(year, monthInt)]
                            .Where(s => g.Any(e => e.TeacherId == s.TeacherId))
                            .ToList(),
                    };
                })
                .ToList();

            if (unitMode) HideAmounts(groupedResult);

            return new PagedTimesheetResult
            {
                Results = groupedResult,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages
            };
        }

        /// <summary>
        /// D1-5: a caller who sees other teachers' sessions through a role held in some units gets no amount at all. A
        /// teacher's month spans units, so partial totals would be wrong, and pay is private.
        /// </summary>
        private void HideAmounts(IEnumerable<TimesheetResult> months)
        {
            foreach (var month in months)
            {
                month.AmountsHidden = true;
                month.AllowanceTotal = 0;
                month.GrossTotal = 0;
                month.TaxforCharity = 0;
                month.NetTotal = 0;
                month.TaxLabel = string.Empty;
                month.Payments = new();
                foreach (var session in month.TimeSheet)
                {
                    session.Salary = 0;
                    session.Allowance = 0;
                    session.TotalSalary = 0;
                    session.Tax = 0;
                    session.KpiFactor = 1.0m;
                }
            }
        }

        private PagedTimesheetResult EmptyResult(int page, int pageSize) => new()
        {
            Results = new List<TimesheetResult>(),
            Page = page,
            PageSize = pageSize,
            TotalCount = 0,
            TotalPages = 0
        };
    }
}
