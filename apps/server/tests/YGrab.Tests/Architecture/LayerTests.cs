// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Reflection;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using YGrab.Domain;
using YGrab.Engine;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using ArchModel = ArchUnitNET.Domain.Architecture;

namespace YGrab.Tests.Architecture;

// eng/BannedSymbols.<Layer>.txt enforces the namespaces. These rules cover the assemblies and what an analyzer cannot see
public sealed class LayerTests
{
    private const string DEEZER_NAMESPACE = "YGrab.Infrastructure.Deezer";

    private static readonly Assembly _cli = Assembly.Load("ygrab");
    private static readonly Assembly _contracts = Assembly.Load("YGrab.Contracts");
    private static readonly Assembly _domain = Assembly.Load("YGrab.Domain");
    private static readonly Assembly _engine = Assembly.Load("YGrab.Engine");
    private static readonly Assembly _infrastructure = Assembly.Load("YGrab.Infrastructure");
    private static readonly Assembly _python = Assembly.Load("YGrab.Infrastructure.Python");
    private static readonly Assembly _host = Assembly.Load("YGrab.Host");

    private static readonly ArchModel _model = new ArchLoader()
        .LoadAssemblies(_cli, _contracts, _domain, _engine, _infrastructure, _python, _host)
        .Build();

    [Fact]
    public void Domain_depends_on_no_other_project() =>
        AssemblyTypes(_domain)
            .Should()
            .NotDependOnAny(
                AssemblyTypes(_cli, _contracts, _engine, _infrastructure, _python, _host)
            )
            .Check(_model);

    [Fact]
    public void Engine_depends_only_on_the_domain() =>
        AssemblyTypes(_engine)
            .Should()
            .NotDependOnAny(AssemblyTypes(_cli, _contracts, _infrastructure, _python, _host))
            .Check(_model);

    [Fact]
    public void Infrastructure_depends_on_neither_the_python_adapter_nor_the_clients() =>
        AssemblyTypes(_infrastructure)
            .Should()
            .NotDependOnAny(AssemblyTypes(_cli, _contracts, _python, _host))
            .Check(_model);

    [Fact]
    public void Python_adapter_depends_on_neither_the_infrastructure_nor_the_clients() =>
        AssemblyTypes(_python)
            .Should()
            .NotDependOnAny(AssemblyTypes(_cli, _contracts, _infrastructure, _host))
            .Check(_model);

    [Fact]
    public void Contracts_depend_on_no_other_project() =>
        AssemblyTypes(_contracts)
            .Should()
            .NotDependOnAny(AssemblyTypes(_cli, _domain, _engine, _infrastructure, _python, _host))
            .Check(_model);

    [Fact]
    public void Cli_depends_only_on_the_contracts() =>
        AssemblyTypes(_cli)
            .Should()
            .NotDependOnAny(AssemblyTypes(_domain, _engine, _infrastructure, _python, _host))
            .Check(_model);

    [Fact]
    public void Host_only_registers_the_infrastructure() =>
        AssemblyTypes(_host)
            .Should()
            .NotDependOnAny(
                Types()
                    .That()
                    .ResideInAssembly(_infrastructure)
                    .Or()
                    .ResideInAssembly(_python)
                    .And()
                    .DoNotHaveNameEndingWith("Extensions")
            )
            .Check(_model);

    [Fact]
    public void Nothing_outside_the_infrastructure_uses_the_deezer_namespace() =>
        Types()
            .That()
            .DoNotResideInAssembly(_infrastructure)
            .Should()
            .NotDependOnAny(Types().That().ResideInNamespace(DEEZER_NAMESPACE))
            .Check(_model);

    [Fact]
    public void Engine_handlers_implement_the_handler_interface() =>
        Classes()
            .That()
            .ResideInAssembly(_engine)
            .And()
            .HaveNameEndingWith("Handler")
            .Should()
            .ImplementInterface(typeof(IRequestHandler<,>))
            .AndShould()
            .BeInternal()
            .Check(_model);

    [Fact]
    public void Engine_requests_and_outcomes_are_public() =>
        Types()
            .That()
            .HaveNameEndingWith("Request")
            .Or()
            .HaveNameEndingWith("Outcome")
            .And()
            .ResideInAssembly(_engine)
            .Should()
            .BePublic()
            .Check(_model);

    [Fact]
    public void Use_cases_never_reference_the_nested_types_of_another_use_case()
    {
        var useCases = _engine.GetTypes().Where(IsUseCase).ToArray();
        foreach (var useCase in useCases)
        {
            var others = useCases
                .Where(other => other != useCase)
                .SelectMany(other => NestedTypes(other).Prepend(other));
            Types()
                .That()
                .Are(ModelTypes(NestedTypes(useCase).Prepend(useCase)))
                .Should()
                .NotDependOnAny(Types().That().Are(ModelTypes(others)))
                .Because(useCase.Name)
                .Check(_model);
        }
    }

    [Fact]
    public void Infrastructure_and_host_use_handler_interfaces_not_handler_classes() =>
        Types()
            .That()
            .ResideInAssembly(_infrastructure)
            .Or()
            .ResideInAssembly(_python)
            .Or()
            .ResideInAssembly(_host)
            .Should()
            .NotDependOnAny(
                Classes().That().ResideInAssembly(_engine).And().HaveNameEndingWith("Handler")
            )
            .Check(_model);

    [Fact]
    public void Domain_classes_are_immutable() =>
        Classes().That().ResideInAssembly(_domain).Should().BeImmutable().Check(_model);

    [Fact]
    public void Value_objects_are_created_through_their_factory() =>
        _domain
            .GetTypes()
            .Where(type =>
                HasResultFactory(type)
                && (
                    type.IsValueType
                    || type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length > 0
                )
            )
            .Select(type => type.FullName)
            .Should()
            .BeEmpty();

    // A factory returns Result<T> of its own type, as VideoId.Create or MusicLink.Parse
    private static bool HasResultFactory(System.Type type) =>
        type.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Any(method =>
                method.ReturnType is { IsGenericType: true } returnType
                && returnType.GetGenericTypeDefinition() == typeof(Result<>)
                && returnType.GetGenericArguments()[0] == type
            );

    // A static class that declares a nested Handler (StartJob for example)
    private static bool IsUseCase(System.Type type) =>
        type is { IsAbstract: true, IsSealed: true, IsNested: false }
        && type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)
            .Any(nested =>
                nested
                    .GetInterfaces()
                    .Any(contract =>
                        contract.IsGenericType
                        && contract.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)
                    )
            );

    private static IEnumerable<System.Type> NestedTypes(System.Type type) =>
        type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)
            .SelectMany(nested => NestedTypes(nested).Prepend(nested));

    private static IEnumerable<ArchUnitNET.Domain.IType> ModelTypes(IEnumerable<System.Type> types)
    {
        var names = types.Select(type => type.FullName).ToHashSet(StringComparer.Ordinal);
        return _model.Types.Where(type => names.Contains(type.FullName));
    }

    private static GivenTypesConjunction AssemblyTypes(params Assembly[] assemblies)
    {
        var types = Types().That().ResideInAssembly(assemblies[0]);
        foreach (var assembly in assemblies.Skip(1))
        {
            types = types.Or().ResideInAssembly(assembly);
        }

        return types;
    }
}
