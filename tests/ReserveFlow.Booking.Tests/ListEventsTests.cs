using ReserveFlow.Application.Catalog.ListEvents;
using ReserveFlow.Domain.Abstractions;

namespace ReserveFlow.Booking.Tests;

public class ListEventsTests
{
    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    [InlineData(int.MinValue, 20)]
    public async Task Handle_InvalidPagination_ReturnsValidationWithoutReading(int page, int pageSize)
    {
        var repository = new StubRepository();
        var handler = new ListEventsQueryHandler(new ListEventsQueryValidator(), repository);

        var result = await handler.Handle(new ListEventsQuery(page, pageSize), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.False(repository.Called);
    }

    [Fact]
    public async Task Handle_ValidPage_ForwardsPaginationAndCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var repository = new StubRepository();
        var handler = new ListEventsQueryHandler(new ListEventsQueryValidator(), repository);

        var result = await handler.Handle(new ListEventsQuery(2, 10), cancellation.Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Page);
        Assert.Equal(10, result.Value.PageSize);
        Assert.Equal(cancellation.Token, repository.Token);
        Assert.True(repository.Called);
        Assert.Empty(result.Value.Items);
    }

    [Theory]
    [InlineData(0, 20, 0)]
    [InlineData(21, 20, 2)]
    [InlineData(20, 20, 1)]
    [InlineData(int.MaxValue, 100, 21474837)]
    public void TotalPages_RoundsUpWithoutOverflow(int count, int size, int expected)
    {
        Assert.Equal(expected, new ListEventsResponse([], 1, size, count).TotalPages);
    }

    [Fact]
    public void DefaultQuery_UsesFirstPageWithTwentyItems()
    {
        var query = new ListEventsQuery();
        Assert.Equal(1, query.Page);
        Assert.Equal(20, query.PageSize);
    }

    private sealed class StubRepository : IEventReadRepository
    {
        public bool Called { get; private set; }
        public CancellationToken Token { get; private set; }

        public Task<ListEventsResponse> ListPublishedAsync(int page, int pageSize, CancellationToken cancellationToken)
        {
            Called = true;
            Token = cancellationToken;
            return Task.FromResult(new ListEventsResponse([], page, pageSize, 0));
        }
    }
}
