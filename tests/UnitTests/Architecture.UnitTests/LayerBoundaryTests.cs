using System.Reflection;
using BuildingBlocks.Application.Messaging;
using FluentValidation;

namespace Architecture.UnitTests;

/// <summary>
/// Rules that a code review forgets and a compiler cannot see. Each test fails when a
/// layer gets a reference it must not have, so the design cannot decay silently.
/// </summary>
public sealed class LayerBoundaryTests
{
    private static readonly Assembly[] DomainAssemblies =
    [
        typeof(TravelHub.Organization.Domain.Aggregates.Tenant).Assembly,
        typeof(TravelHub.Reservation.Domain.Aggregates.Reservation).Assembly,
        typeof(TravelHub.Wallet.Domain.Aggregates.Wallet).Assembly,
    ];

    private static readonly Assembly[] ApplicationAssemblies =
    [
        typeof(Organization.Application.DependencyInjection).Assembly,
        typeof(Reservation.Application.DependencyInjection).Assembly,
        typeof(Wallet.Application.DependencyInjection).Assembly,
    ];

    private static readonly Assembly[] ApiAssemblies =
    [
        typeof(Organization.Api.OrganizationApiEntryPoint).Assembly,
        typeof(Reservation.Api.ReservationApiEntryPoint).Assembly,
        typeof(Wallet.Api.WalletApiEntryPoint).Assembly,
    ];

    [Fact]
    public void Given_a_domain_assembly_When_it_is_checked_Then_it_has_no_orm_or_web_reference()
    {
        var forbidden = new[] { "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql", "FluentValidation" };

        foreach (var assembly in DomainAssemblies)
        {
            var references = assembly.GetReferencedAssemblies().Select(reference => reference.Name ?? string.Empty);

            foreach (var prefix in forbidden)
            {
                Assert.DoesNotContain(references, name => name.StartsWith(prefix, StringComparison.Ordinal));
            }
        }
    }

    [Fact]
    public void Given_an_application_assembly_When_it_is_checked_Then_it_does_not_reference_infrastructure_or_api()
    {
        foreach (var assembly in ApplicationAssemblies)
        {
            var references = assembly.GetReferencedAssemblies().Select(reference => reference.Name ?? string.Empty).ToList();

            Assert.DoesNotContain(references, name => name.EndsWith(".Infrastructure", StringComparison.Ordinal));
            Assert.DoesNotContain(references, name => name.EndsWith(".Api", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Given_api_endpoints_and_contracts_When_they_are_checked_Then_no_signature_uses_a_db_context()
    {
        // The API may reference Infrastructure, because that is where the composition root lives.
        // What it must not do is pass a DbContext through an endpoint or a contract.
        foreach (var assembly in ApiAssemblies)
        {
            var httpTypes = assembly.GetTypes()
                .Where(type => (type.Namespace ?? string.Empty).Contains(".Endpoints", StringComparison.Ordinal)
                    || (type.Namespace ?? string.Empty).Contains(".Contracts", StringComparison.Ordinal))
                .ToList();

            Assert.NotEmpty(httpTypes);

            foreach (var type in httpTypes)
            {
                var memberTypes = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                    .SelectMany(method => method.GetParameters().Select(parameter => parameter.ParameterType)
                        .Append(method.ReturnType))
                    .Concat(type.GetProperties().Select(property => property.PropertyType));

                Assert.DoesNotContain(memberTypes, IsDbContext);
            }
        }
    }

    private static bool IsDbContext(Type type) =>
        type.Name.Contains("DbContext", StringComparison.Ordinal);

    [Fact]
    public void Given_application_types_When_a_handler_exists_Then_it_lives_in_the_handlers_namespace()
    {
        foreach (var assembly in ApplicationAssemblies)
        {
            var handlerTypes = assembly.GetTypes()
                .Where(type => type.GetInterfaces().Any(IsRequestHandler))
                .ToList();

            Assert.NotEmpty(handlerTypes);

            foreach (var handler in handlerTypes)
            {
                Assert.EndsWith(".Handlers", handler.Namespace ?? string.Empty, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void Given_every_command_and_query_When_it_is_checked_Then_exactly_one_handler_exists()
    {
        foreach (var assembly in ApplicationAssemblies)
        {
            var requestTypes = assembly.GetTypes()
                .Where(type => type is { IsAbstract: false, IsInterface: false }
                    && type.GetInterfaces().Any(IsRequest))
                .ToList();

            var handledRequestTypes = assembly.GetTypes()
                .Where(type => type is { IsAbstract: false, IsInterface: false })
                .SelectMany(type => type.GetInterfaces().Where(IsRequestHandler))
                .Select(handlerInterface => handlerInterface.GetGenericArguments()[0])
                .GroupBy(type => type)
                .ToDictionary(group => group.Key, group => group.Count());

            foreach (var requestType in requestTypes)
            {
                Assert.True(
                    handledRequestTypes.TryGetValue(requestType, out var count) && count == 1,
                    $"'{requestType.Name}' must have exactly one handler, found {handledRequestTypes.GetValueOrDefault(requestType)}.");
            }
        }
    }

    [Fact]
    public void Given_application_validators_When_they_are_checked_Then_they_live_in_the_validators_namespace()
    {
        foreach (var assembly in ApplicationAssemblies)
        {
            var validatorTypes = assembly.GetTypes()
                .Where(type => type is { IsAbstract: false, IsInterface: false }
                    && type.BaseType is { IsGenericType: true }
                    && type.BaseType.GetGenericTypeDefinition() == typeof(AbstractValidator<>))
                .ToList();

            Assert.NotEmpty(validatorTypes);

            foreach (var validator in validatorTypes)
            {
                Assert.EndsWith(".Validators", validator.Namespace ?? string.Empty, StringComparison.Ordinal);
            }
        }
    }

    private static bool IsRequestHandler(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IRequestHandler<,>);

    private static bool IsRequest(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IRequest<>);
}
