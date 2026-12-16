using Domain.Repositories;
using MediatR;
using Modules.Classroom.Contracts;

namespace Modules.Student.Application.EventHandlers
{
    /// <summary>The class's new teacher becomes the teacher of its active enrolments. Only stages the change; the class change's unit of work saves it.</summary>
    public sealed class SetEnrolmentTeacher : INotificationHandler<ClassroomTeacherChanged>
    {
        private readonly IUnitOfWork _unitOfWork;

        public SetEnrolmentTeacher(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(ClassroomTeacherChanged notification, CancellationToken cancellationToken)
        {
            var enrolments = await _unitOfWork.StudentClasses.GetListByConditionAsync(x => x.IsActive && x.ClassId == notification.ClassroomId);
            foreach (var enrolment in enrolments)
            {
                enrolment.TeacherId = notification.TeacherId;
                await _unitOfWork.StudentClasses.UpdateAsync(enrolment);
            }
        }
    }
}
