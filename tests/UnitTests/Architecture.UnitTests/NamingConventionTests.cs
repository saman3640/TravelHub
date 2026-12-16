using BuildingBlocks.Application.Messaging;

namespace Architecture.UnitTests;

/// <summary>
/// Naming rules make the code searchable. A request is a Command or a Query, and its
/// handler ends with Handler, so "find the handler of CreateTenantCommand" is one search.
/// </summary>
public sealed class NamingConventionTests
{
    private static readonly System.Reflection.Assembly[] ApplicationAssemblies =
    [
        typeof(Organization.Application.DependencyInjection).Assembly,
        typeof(Reservation.Application.DependencyInjection).Assembly,
        typeof(Wallet.Application.DependencyInjection).Assembly,
    ];

    [Fact]
    public void Given_application_requests_When_they_are_named_Then_they_end_with_Command_or_Query()
    {
        foreach (var assembly in ApplicationAssemblies)
        {
            var requestTypes = assembly.GetTypes()
                .Where(type => type is { IsAbstract: false, IsInterface: false }
                    && type.GetInterfaces().Any(IsRequest))
                .ToList();

            Assert.NotEmpty(requestTypes);

            foreach (var request in requestTypes)
            {
                var validName = request.Name.EndsWith("Command", StringComparison.Ordinal)
                    || request.Name.EndsWith("Query", StringComparison.Ordinal);

                Assert.True(validName, $"'{request.Name}' must end with Command or Query.");
            }
        }
    }

    [Fact]
    public void Given_application_handlers_When_they_are_named_Then_they_end_with_Handler()
    {
        foreach (var assembly in ApplicationAssemblies)
        {
            var handlerTypes = assembly.GetTypes()
                .Where(type => type is { IsAbstract: false, IsInterface: false }
                    && type.GetInterfaces().Any(IsRequestHandler))
                .ToList();

            Assert.NotEmpty(handlerTypes);

            foreach (var handler in handlerTypes)
            {
                Assert.True(
                    handler.Name.EndsWith("Handler", StringComparison.Ordinal),
                    $"'{handler.Name}' must end with Handler.");
            }
        }
    }

    private static bool IsRequestHandler(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IRequestHandler<,>);

    private static bool IsRequest(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IRequest<>);
}
