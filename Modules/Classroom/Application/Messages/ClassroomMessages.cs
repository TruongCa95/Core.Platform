namespace Modules.Classroom.Application.Messages
{
    /// <summary>User-facing texts of the Classroom module.</summary>
    public static class ClassroomMessages
    {
        public const string IdRequired = "Classroom id is required.";
        public const string CodeRequired = "Class code is required.";
        public const string CodeTooLong = "Class code cannot exceed 50 characters.";
        public const string NameRequired = "Class name is required.";
        public const string NameTooLong = "Class name cannot exceed 100 characters.";
        public const string LocationRequired = "Location is required.";
        public const string LocationTooLong = "Location cannot exceed 100 characters.";
        public const string StudentsPositive = "Number of students must be greater than 0.";
        public const string LevelInvalid = "Invalid level.";
        public const string StatusInvalid = "Invalid status.";
        public const string ClassOutsideUnits = "Lớp thuộc đơn vị mà bạn không được phân quyền.";

        public const string OrgUnitRequired = "Hãy chọn đơn vị (trung tâm, phòng ban...) quản lý lớp.";
        public const string DeliveryModeInvalid = "Hình thức dạy không hợp lệ.";
        public const string NotFound = "Không tìm thấy lớp.";
    }
}
