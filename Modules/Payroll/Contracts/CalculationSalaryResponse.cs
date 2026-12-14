namespace Modules.Payroll.Contracts
{
    public class CalculationSalaryResponse
    {
        public Guid ClassroomId { get; set; }

        public decimal Salary {  get; set; }
    }
}
