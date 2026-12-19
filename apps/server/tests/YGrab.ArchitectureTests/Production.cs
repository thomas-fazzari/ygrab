// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Reflection;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using Mediator;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using ArchLoader = ArchUnitNET.Loader.ArchLoader;
using ArchModel = ArchUnitNET.Domain.Architecture;

namespace YGrab.ArchitectureTests;

/// <summary>The production assemblies, their namespaces and the shared rule helpers.</summary>
internal static class Production
{
    public const string ROOT = "YGrab";
    public const string API = "YGrab.Server.Api";
    public const string FEATURES = "YGrab.Server.Features";
    public const string CQRS = "YGrab.Server.Features.Cqrs";
    public const string INFRASTRUCTURE = "YGrab.Server.Infrastructure";
    public const string PYTHON = "YGrab.Server.Infrastructure.Integrations.Python";
    public const string CONFIGURATION = "YGrab.Server.Configuration";
    public const string CONTRACTS = "YGrab.Contracts";
    public const string PROGRAM = "Program";

    public static readonly Assembly CliAssembly = Assembly.Load("ygrab");
    public static readonly Assembly ContractsAssembly = Assembly.Load("YGrab.Contracts");
    public static readonly Assembly DomainAssembly = Assembly.Load("YGrab.Domain");
    public static readonly Assembly ServerAssembly = Assembly.Load("YGrab.Server");

    public static readonly ArchModel Model = new ArchLoader()
        .LoadAssemblies(CliAssembly, ContractsAssembly, DomainAssembly, ServerAssembly)
        .Build();

    // Skips the CSnakes bindings, the code of other generators and the compiler-generated types
    public static readonly IReadOnlyList<Type> DeclaredTypes =
    [
        .. new[] { CliAssembly, ContractsAssembly, DomainAssembly, ServerAssembly }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type =>
                type.Namespace?.StartsWith("YGrab.", StringComparison.Ordinal) == true
                && !type.FullName!.Contains('<', StringComparison.Ordinal)
            ),
    ];

    public static readonly Type CommandHandlerInterface = typeof(ICommandHandler<,>);
    public static readonly Type QueryHandlerInterface = typeof(IQueryHandler<,>);
    public static readonly Type CommandInterface = typeof(ICommand<>);
    public static readonly Type QueryInterface = typeof(IQuery<>);
    public static readonly Type MessageInterface = typeof(IMessage);
    public static readonly Type Failure = ServerType($"{CQRS}.Failure");

    /// <summary>The <c>YGrab.Server.Features.Module.Slice</c> namespaces that declare a type.</summary>
    public static readonly IReadOnlyList<string> Slices =
    [
        .. DeclaredTypes
            .Select(type => SliceOf(type.Namespace!))
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal),
    ];

    public static string? SliceOf(string name)
    {
        if (!name.StartsWith(FEATURES + ".", StringComparison.Ordinal))
            return null;

        var segments = name.Split('.');
        var depth = FEATURES.Split('.').Length + 2;
        return segments.Length < depth ? null : string.Join('.', segments[..depth]);
    }

    public static string BaseName(Type type) => type.Name.Split('`')[0];

    public static bool Implements(Type type, Type contract) =>
        type is { IsInterface: false, IsAbstract: false }
        && type.GetInterfaces()
            .Any(implemented =>
                implemented == contract
                || (implemented.IsGenericType && implemented.GetGenericTypeDefinition() == contract)
            );

    /// <summary>The types in the namespaces and below, including the referenced library types.</summary>
    /// <remarks>Fails when a namespace has no type, so a misspelled namespace cannot narrow a rule.</remarks>
    public static GivenTypesConjunction InNamespaces(params IReadOnlyList<string> namespaces)
    {
        foreach (var name in namespaces)
        {
            Types(true)
                .That()
                .ResideInNamespaceOrBelow(name)
                .GetObjects(Model)
                .Should()
                .NotBeEmpty("{0} must match a type", name);
        }

        var types = Types(true).That().ResideInNamespaceOrBelow(namespaces[0]);
        foreach (var name in namespaces.Skip(1))
            types = types.Or().ResideInNamespaceOrBelow(name);

        return types;
    }

    public static GivenTypesConjunction InAssemblies(params IReadOnlyList<Assembly> assemblies)
    {
        var types = Types().That().ResideInAssembly(assemblies[0]);
        foreach (var assembly in assemblies.Skip(1))
            types = types.Or().ResideInAssembly(assembly);

        return types;
    }

    /// <summary>Fails when a forbidden set is empty, since a rule against no types always passes.</summary>
    /// <remarks>ArchUnitNET already fails a rule whose subject is empty.</remarks>
    public static GivenTypesConjunction Existing(GivenTypesConjunction types)
    {
        types
            .GetObjects(Model)
            .Should()
            .NotBeEmpty("a rule against {0} passes for want of targets", types.Description);
        return types;
    }

    private static Type ServerType(string name) =>
        ServerAssembly.GetType(name, throwOnError: true)!;
}
