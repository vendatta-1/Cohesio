using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using MediatR;

namespace Cohesio.BuildingBlocks.Application.Tests.Messaging;

public sealed class MessagingContractTests
{
    [Fact]
    public void CommandAndQueryContracts_ShouldUseResultResponseTypes()
    {
        Assert.IsAssignableFrom<IRequest<Result>>(new SampleCommand());
        Assert.IsAssignableFrom<IRequest<Result<string>>>(new SampleValueCommand());
        Assert.IsAssignableFrom<IRequest<Result<string>>>(new SampleQuery());
    }

    [Fact]
    public void HandlerContracts_ShouldMatchTheirRequestAndResponseTypes()
    {
        Assert.IsAssignableFrom<IRequestHandler<SampleCommand, Result>>(new SampleCommandHandler());
        Assert.IsAssignableFrom<IRequestHandler<SampleValueCommand, Result<string>>>(new SampleValueCommandHandler());
        Assert.IsAssignableFrom<IRequestHandler<SampleQuery, Result<string>>>(new SampleQueryHandler());
    }

    private sealed record SampleCommand : ICommand;

    private sealed record SampleValueCommand : ICommand<string>;

    private sealed record SampleQuery : IQuery<string>;

    private sealed class SampleCommandHandler : ICommandHandler<SampleCommand>
    {
        public Task<Result> Handle(SampleCommand request, CancellationToken cancellationToken)
            => Task.FromResult(Result.Success());
    }

    private sealed class SampleValueCommandHandler : ICommandHandler<SampleValueCommand, string>
    {
        public Task<Result<string>> Handle(
            SampleValueCommand request,
            CancellationToken cancellationToken)
            => Task.FromResult(Result.Success("value"));
    }

    private sealed class SampleQueryHandler : IQueryHandler<SampleQuery, string>
    {
        public Task<Result<string>> Handle(SampleQuery request, CancellationToken cancellationToken)
            => Task.FromResult(Result.Success("value"));
    }
}