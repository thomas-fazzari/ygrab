// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static YGrab.ArchitectureTests.Production;

namespace YGrab.ArchitectureTests;

// eng/BannedSymbols.<Project>.txt bans namespaces per project. These rules split the server by namespace
public sealed class LayerTests
{
    private const string ASP_NET_CORE = "Microsoft.AspNetCore";
    private const string SQLITE = "Microsoft.Data.Sqlite";
    private const string DAPPER = "Dapper";
    private const string TAGS = "ATL";
    private const string CSNAKES = "CSnakes";
    private const string PROCESS = "System.Diagnostics.Process";

    private static readonly string[] _layers = [API, FEATURES, INFRASTRUCTURE, CONFIGURATION];

    // The registration classes that Program calls
    private static readonly string[] _registrations =
    [
        "YGrab.Server.Infrastructure.YGrabInfrastructureServiceCollectionExtensions",
        "YGrab.Server.Infrastructure.Integrations.Python.YGrabPythonServiceCollectionExtensions",
    ];

    [Fact]
    public void Domain_depends_on_no_other_project() =>
        InAssemblies(DomainAssembly)
            .Should()
            .NotDependOnAny(Existing(InAssemblies(CliAssembly, ContractsAssembly, ServerAssembly)))
            .Check(Model);

    [Fact]
    public void Contracts_depend_on_no_other_project() =>
        InAssemblies(ContractsAssembly)
            .Should()
            .NotDependOnAny(Existing(InAssemblies(CliAssembly, DomainAssembly, ServerAssembly)))
            .Check(Model);

    [Fact]
    public void Cli_depends_only_on_the_contracts() =>
        InAssemblies(CliAssembly)
            .Should()
            .NotDependOnAny(Existing(InAssemblies(DomainAssembly, ServerAssembly)))
            .Check(Model);

    [Fact]
    public void Features_do_not_depend_on_transport_or_adapters() =>
        Types()
            .That()
            .ResideInNamespaceOrBelow(FEATURES)
            .Should()
            .NotDependOnAny(Existing(InNamespaces(API, INFRASTRUCTURE, CONTRACTS, ASP_NET_CORE)))
            .Check(Model);

    [Fact]
    public void Features_do_not_perform_io() =>
        Types()
            .That()
            .ResideInNamespaceOrBelow(FEATURES)
            .Should()
            .NotDependOnAny(
                Existing(
                    InNamespaces(
                            "System.IO",
                            "System.Net",
                            "System.Data",
                            SQLITE,
                            DAPPER,
                            TAGS,
                            CSNAKES
                        )
                        .Or()
                        .HaveFullName(PROCESS)
                )
            )
            .Check(Model);

    [Fact]
    public void Api_does_not_depend_on_adapters()
    {
        Types()
            .That()
            .ResideInNamespaceOrBelow(API)
            .Should()
            .NotDependOnAny(Existing(InNamespaces(INFRASTRUCTURE)))
            .Check(Model);
        Types()
            .That()
            .HaveFullName(PROGRAM)
            .Should()
            .NotDependOnAny(Existing(Adapters()))
            .Because("the composition root only registers the adapters")
            .Check(Model);
        Types()
            .That()
            .ResideInNamespaceOrBelow(API)
            .Or()
            .HaveFullName(PROGRAM)
            .Should()
            .NotDependOnAny(
                Existing(InNamespaces(SQLITE, DAPPER, TAGS, CSNAKES).Or().HaveFullName(PROCESS))
            )
            .Check(Model);
    }

    [Fact]
    public void Configuration_depends_on_no_layer_or_library() =>
        Types()
            .That()
            .ResideInNamespaceOrBelow(CONFIGURATION)
            .Should()
            .NotDependOnAny(
                Existing(
                    InNamespaces(
                        API,
                        FEATURES,
                        INFRASTRUCTURE,
                        ASP_NET_CORE,
                        SQLITE,
                        DAPPER,
                        TAGS,
                        CSNAKES
                    )
                )
            )
            .Check(Model);

    [Fact]
    public void Server_types_live_in_a_layer() =>
        ServerAssembly
            .GetTypes()
            .Where(type =>
                type.Namespace?.StartsWith("YGrab.Server", StringComparison.Ordinal) == true
                && !IsGenerated(type)
                && !_layers.Any(layer => IsInOrBelow(type.Namespace, layer))
            )
            .Select(type => type.FullName)
            .Should()
            .BeEmpty();

    [Fact]
    public void Infrastructure_does_not_depend_on_clients() =>
        Types()
            .That()
            .ResideInNamespaceOrBelow(INFRASTRUCTURE)
            .Should()
            .NotDependOnAny(Existing(InNamespaces(API, CONTRACTS, ASP_NET_CORE)))
            .Check(Model);

    [Fact]
    public void Only_the_python_adapter_uses_csnakes() =>
        Types()
            .That()
            .HaveFullNameStartingWith("YGrab.")
            .And()
            .DoNotResideInNamespaceOrBelow(PYTHON)
            .Or()
            .HaveFullName(PROGRAM)
            .Should()
            .NotDependOnAny(Existing(InNamespaces(CSNAKES)))
            .Check(Model);

    [Fact]
    public void Python_does_not_depend_on_other_adapters()
    {
        Types()
            .That()
            .ResideInNamespaceOrBelow(PYTHON)
            .Should()
            .NotDependOnAny(Existing(OtherAdapters()))
            .Check(Model);
        Types()
            .That()
            .ResideInNamespaceOrBelow(PYTHON)
            .Should()
            .NotDependOnAny(Existing(InNamespaces(SQLITE, DAPPER, TAGS).Or().HaveFullName(PROCESS)))
            .Check(Model);
    }

    [Fact]
    public void Other_adapters_do_not_depend_on_the_python_adapter() =>
        OtherAdapters()
            .Should()
            .NotDependOnAny(Existing(Types().That().ResideInNamespaceOrBelow(PYTHON)))
            .Check(Model);

    // A handler called without ISender skips the pipeline behaviors. The generated Mediator code
    // lives outside the YGrab namespaces
    [Fact]
    public void Adapters_send_messages_through_the_mediator() =>
        Types()
            .That()
            .ResideInNamespaceOrBelow(ROOT)
            .And()
            .DoNotResideInNamespaceOrBelow(FEATURES)
            .Or()
            .HaveFullName(PROGRAM)
            .Should()
            .NotDependOnAny(
                Existing(
                    Types()
                        .That()
                        .ImplementInterface(CommandHandlerInterface)
                        .Or()
                        .ImplementInterface(QueryHandlerInterface)
                )
            )
            .AndShould()
            .NotDependOnAny(
                Existing(
                    Types(includeReferenced: true)
                        .That()
                        .Are(CommandHandlerInterface, QueryHandlerInterface)
                )
            )
            .Check(Model);

    private static GivenTypesConjunction Adapters()
    {
        var adapters = Types().That().ResideInNamespaceOrBelow(INFRASTRUCTURE);
        foreach (var registration in _registrations)
            adapters = adapters.And().DoNotHaveFullName(registration);

        return adapters;
    }

    // The CSnakes bindings, the code of other generators and the compiler-generated types
    private static bool IsGenerated(Type type) =>
        type.FullName!.Contains('<', StringComparison.Ordinal)
        || type.IsDefined(typeof(GeneratedCodeAttribute), inherit: false)
        || type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false);

    private static bool IsInOrBelow(string name, string layer) =>
        string.Equals(name, layer, StringComparison.Ordinal)
        || name.StartsWith(layer + ".", StringComparison.Ordinal);

    private static GivenTypesConjunction OtherAdapters() =>
        Types()
            .That()
            .ResideInNamespaceOrBelow(INFRASTRUCTURE)
            .And()
            .DoNotResideInNamespaceOrBelow(PYTHON);
}
