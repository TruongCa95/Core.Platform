namespace Domain.Enums
{
    /// <summary>What an amount added to a teacher's monthly pay is. The kind decides the sign; the amount is always positive.</summary>
    public enum PayrollAdjustmentKind
    {
        /// <summary>Thưởng (e.g. thưởng nóng): adds.</summary>
        Bonus = 1,

        /// <summary>Phạt: subtracts.</summary>
        Penalty = 2,

        /// <summary>Bù thêm (e.g. an earlier month was underpaid): adds.</summary>
        AddBack = 3,

        /// <summary>Trừ lại (e.g. an earlier month was overpaid): subtracts.</summary>
        Deduction = 4,
    }
}
