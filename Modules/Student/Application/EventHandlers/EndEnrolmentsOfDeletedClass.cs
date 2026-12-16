using Domain.Repositories;
using MediatR;
using Modules.Classroom.Contracts;

namespace Modules.Student.Application.EventHandlers
{
    /// <summary>Students are no longer linked to a class that was removed. Only stages the change; the class change's unit of work saves it.</summary>
    public sealed class EndEnrolmentsOfDeletedClass : INotificationHandler<ClassroomDeleted>
    {
        private readonly IUnitOfWork _unitOfWork;

        public EndEnrolmentsOfDeletedClass(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(ClassroomDeleted notification, CancellationToken cancellationToken)
        {
            var enrolments = await _unitOfWork.StudentClasses.GetListByConditionAsync(x => x.IsActive && x.ClassId == notification.ClassroomId);
            foreach (var enrolment in enrolments)
            {
                enrolment.IsActive = false;
                enrolment.UpdatedDate = DateTime.UtcNow;
                await _unitOfWork.StudentClasses.UpdateAsync(enrolment);
            }
        }
    }
}
