using MassTransit;

namespace ApprovalService.Infrastructure.Messaging.Filters;

public class CorrelationIdLogFilter<T> : IFilter<ConsumeContext<T>> where T : class
{
    public async Task Send(ConsumeContext<T> context, IPipe<ConsumeContext<T>> next)
    {
        var correlationId = context.CorrelationId?.ToString("D") ?? Guid.NewGuid().ToString("D");

        using (Serilog.Context.LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next.Send(context);
        }
    }

    public void Probe(ProbeContext context)
    {
        context.CreateFilterScope("correlationId-log");
    }
}
