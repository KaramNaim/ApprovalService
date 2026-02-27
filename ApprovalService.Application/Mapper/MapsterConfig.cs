using Mapster;
using ApprovalService.Application.DTO;
using ApprovalService.Domain.Models;

namespace ApprovalService.Application.Mapper;

public class MapsterConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<ApprovalRequest, ApprovalRequestDetailsModel>()
            .Map(dest => dest.Decisions, src => src.Decisions);

        config.NewConfig<ApprovalDecision, ApprovalDecisionModel>();

        config.NewConfig<ApprovalRequest, PendingApprovalModel>()
            .Map(dest => dest.CurrentApprovalCount,
                 src => src.Decisions.Count(d => d.Decision == Domain.Enums.DecisionType.Approved));

        config.NewConfig<ApprovalRequest, ApprovalRequestSSRModel>()
            .Map(dest => dest.EntityType, src => src.EntityType.ToString())
            .Map(dest => dest.Status, src => src.Status.ToString())
            .Map(dest => dest.Mode, src => src.Mode.ToString());

        config.NewConfig<ApprovalAuditLog, ApprovalHistoryModel>();

        config.NewConfig<ApprovalPolicy, ApprovalPolicyDetailsModel>();
        config.NewConfig<CreateApprovalPolicyModel, ApprovalPolicy>();
    }
}
