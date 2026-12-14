namespace Modules.Payroll.Contracts
{
    public class SalaryDTO
    {
        public Guid Id { get; set; }
        public decimal Money { get; set; }
        public int Level { get; set; }
        public int NumberOfStudent { get; set; }
    }
}
