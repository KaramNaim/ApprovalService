namespace ApprovalService.Domain.Enums;

public enum ApprovalEntityType
{
    BulkPayout = 0,
    WalletAdjustment = 1,
    ManualReversal = 2,
    FloatAdjustment = 3,
    SettlementOverride = 4
}
