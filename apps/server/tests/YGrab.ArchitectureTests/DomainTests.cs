// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Reflection;
using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static YGrab.ArchitectureTests.Production;

namespace YGrab.ArchitectureTests;

public sealed class DomainTests
{
    private static readonly Type _result = DomainAssembly.GetType(
        "YGrab.Domain.Result`1",
        throwOnError: true
    )!;

    [Fact]
    public void Domain_classes_are_immutable() =>
        Classes().That().ResideInAssembly(DomainAssembly).Should().BeImmutable().Check(Model);

    [Fact]
    public void Value_objects_are_created_through_their_factory()
    {
        var valueObjects = DomainAssembly.GetTypes().Where(HasResultFactory).ToArray();

        valueObjects.Should().NotBeEmpty();
        valueObjects
            .Where(type =>
                type.IsValueType
                || type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length > 0
            )
            .Select(type => type.FullName)
            .Should()
            .BeEmpty();
    }

    // A factory returns Result<T> of its own type, as VideoId.Create or MusicLink.Parse
    private static bool HasResultFactory(Type type) =>
        type.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Any(method =>
                method.ReturnType is { IsGenericType: true } returnType
                && returnType.GetGenericTypeDefinition() == _result
                && returnType.GetGenericArguments()[0] == type
            );
}
