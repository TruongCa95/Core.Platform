using MediatR;

namespace Modules.Payroll.Application.Commands.UpsertTaxContractType
{
    /// <summary>Adds a contract type (no Id) or changes one. Making it default moves the flag from the current default.</summary>
    public class UpsertTaxContractTypeCommand : IRequest<Guid>
    {
        public Guid? Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsDefault { get; set; }
        public int DisplayOrder { get; set; }
    }
}
