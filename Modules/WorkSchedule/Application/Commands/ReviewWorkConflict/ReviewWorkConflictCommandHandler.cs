using BuildingBlocks.Identity;
using Domain.Entities.WorkSchedule;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.WorkSchedule.Application.Messages;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Commands.ReviewWorkConflict
{
    public sealed class ReviewWorkConflictCommandHandler : IRequestHandler<ReviewWorkConflictCommand, Unit>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkOccurrenceResolver _resolver;
        private readonly IWorkConflictFinder _finder;
        private readonly ICurrentUserService _currentUser;
        private readonly IWorkScheduleLog _log;

        public ReviewWorkConflictCommandHandler(IUnitOfWork unitOfWork, IWorkOccurrenceResolver resolver, IWorkConflictFinder finder,
            ICurrentUserService currentUser, IWorkScheduleLog log)
        {
            _unitOfWork = unitOfWork;
            _resolver = resolver;
            _finder = finder;
            _currentUser = currentUser;
            _log = log;
        }

        public async Task<Unit> Handle(ReviewWorkConflictCommand request, CancellationToken cancellationToken)
        {
            var resolved = await _resolver.ResolveAsync(request.WorkSourceKey, request.Scope, cancellationToken);
            var conflicts = await _finder.FindAsync(new[] { resolved.Session }, includeReviewed: true, cancellationToken);
            if (!conflicts.Any(c => c.Teaching.Id == request.TeachingScheduleId)) throw new KeyNotFoundException(WorkScheduleMessages.ConflictNotFound);

            var alreadyReviewed = await _unitOfWork.WorkConflictReviews.GetAll()
                .AnyAsync(r => r.WorkSourceKey == request.WorkSourceKey && r.TeachingScheduleId == request.TeachingScheduleId, cancellationToken);
            if (alreadyReviewed) return Unit.Value;

            var user = await _currentUser.GetAsync(cancellationToken);
            await _unitOfWork.WorkConflictReviews.AddAsync(new WorkConflictReview
            {
                WorkSourceKey = request.WorkSourceKey, TeachingScheduleId = request.TeachingScheduleId, OrgUnitId = resolved.Session.OrgUnitId,
                ReviewedBy = user.UserId?.ToString() ?? user.Username, ReviewedAtUtc = DateTime.UtcNow,
                Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim()
            });
            await _log.AddAsync(WorkScheduleAction.ConflictReviewed, resolved.Session.OrgUnitId, resolved.Session.EmployeeId, sourceKey: request.WorkSourceKey,
                reason: request.Note, cancellationToken: cancellationToken);
            await _unitOfWork.CompleteAsync();
            return Unit.Value;
        }
    }
}
