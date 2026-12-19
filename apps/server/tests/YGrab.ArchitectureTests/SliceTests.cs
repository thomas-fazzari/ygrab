// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.RegularExpressions;
using ArchUnitNET.Fluent.Slices;
using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static YGrab.ArchitectureTests.Production;

namespace YGrab.ArchitectureTests;

public sealed class SliceTests
{
    private const string SOLUTION_FILE = "YGrab.slnx";
    private const string PORTS = "Ports";
    private const string HANDLER = "Handler";
    private const string COMMAND = "Command";
    private const string QUERY = "Query";
    private const string OUTCOME = "Outcome";
    private const string ERRORS = "Errors";

    private static readonly string[] _sliceFiles =
    [
        .. new[] { COMMAND, QUERY, HANDLER, OUTCOME, ERRORS }.Select(FileName),
    ];

    [Fact]
    public void Slice_layout_matches_the_request()
    {
        var slices = SliceDirectories().Select(directory => new Slice(directory)).ToArray();

        slices.Select(slice => slice.Namespace).Should().BeEquivalentTo(Slices);
        FeatureTypes(CommandHandlerInterface)
            .Concat(FeatureTypes(QueryHandlerInterface))
            .Should()
            .BeEquivalentTo(slices.Select(slice => slice.TypeName(HANDLER)));
        FeatureTypes(MessageInterface)
            .Should()
            .BeEquivalentTo(slices.Select(slice => slice.TypeName(slice.Kind)));
        slices.SelectMany(slice => slice.Errors()).Should().BeEmpty();
    }

    [Fact]
    public void Slices_do_not_depend_on_each_other()
    {
        Slices.Should().HaveCountGreaterThan(1);
        foreach (var slice in Slices)
        {
            Types()
                .That()
                .ResideInNamespaceOrBelow(slice)
                .Should()
                .NotDependOnAny(InNamespaces([.. Slices.Except([slice], StringComparer.Ordinal)]))
                .Check(Model);
        }

        var shared = Types().That().ResideInNamespaceOrBelow(FEATURES);
        foreach (var slice in Slices)
            shared = shared.And().DoNotResideInNamespaceOrBelow(slice);

        shared
            .Should()
            .NotDependOnAny(InNamespaces(Slices))
            .Because("slices build on the module code and never the reverse")
            .Check(Model);
    }

    // Types at the root of the features are shared and belong to no module
    [Fact]
    public void Feature_modules_do_not_depend_on_each_other_in_a_cycle() =>
        SliceRuleDefinition
            .Slices()
            .Matching(FEATURES + ".(*)..")
            .Should()
            .BeFreeOfCycles()
            .Check(Model);

    [Fact]
    public void Handlers_implement_the_handler_interface() =>
        Classes()
            .That()
            .ResideInNamespaceOrBelow(FEATURES)
            .And()
            .HaveNameEndingWith(HANDLER)
            .Should()
            .ImplementInterface(CommandHandlerInterface)
            .OrShould()
            .ImplementInterface(QueryHandlerInterface)
            .AndShould()
            .BeInternal()
            .Check(Model);

    [Fact]
    public void Slice_contracts_are_internal() =>
        InNamespaces(Slices)
            .And()
            .HaveNameMatching($"({COMMAND}|{QUERY}|{OUTCOME})$")
            .Should()
            .BeInternal()
            .Check(Model);

    private static IEnumerable<string> FeatureTypes(Type contract) =>
        DeclaredTypes
            .Where(type =>
                type.Namespace!.StartsWith(FEATURES + ".", StringComparison.Ordinal)
                && !type.IsGenericTypeDefinition
                && Implements(type, contract)
            )
            .Select(type => type.FullName!);

    // Ports holds the interfaces of a module, which the infrastructure implements
    private static IEnumerable<string> SliceDirectories() =>
        Directory
            .GetDirectories(Path.Combine(ServerSourceDirectory(), "Features"))
            .SelectMany(Directory.GetDirectories)
            .Where(directory =>
                !string.Equals(Path.GetFileName(directory), PORTS, StringComparison.Ordinal)
            );

    private static string ServerSourceDirectory()
    {
        for (
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            directory is not null;
            directory = directory.Parent
        )
        {
            if (File.Exists(Path.Combine(directory.FullName, SOLUTION_FILE)))
                return Path.Combine(directory.FullName, "src", "YGrab.Server");
        }

        throw new DirectoryNotFoundException(
            $"No {SOLUTION_FILE} above {AppContext.BaseDirectory}"
        );
    }

    private static string FileName(string kind) => kind + ".cs";

    private sealed class Slice(string directory)
    {
        private readonly string _name = Path.GetFileName(directory);

        private readonly string[] _files =
        [
            .. Directory
                .EnumerateFileSystemEntries(directory)
                .Select(Path.GetFileName)
                .OfType<string>(),
        ];

        public string Namespace { get; } =
            $"{FEATURES}.{Path.GetFileName(Path.GetDirectoryName(directory))}.{Path.GetFileName(directory)}";

        public string Kind => Has(QUERY) ? QUERY : COMMAND;

        public string TypeName(string kind) => $"{Namespace}.{_name}{kind}";

        public IEnumerable<string> Errors()
        {
            foreach (var file in _files.Except(_sliceFiles, StringComparer.Ordinal))
                yield return $"{Namespace} has {file}";

            if (Has(COMMAND) == Has(QUERY))
                yield return $"{Namespace} needs either {FileName(COMMAND)} or {FileName(QUERY)}";

            foreach (var kind in new[] { HANDLER, Kind, OUTCOME }.Where(Expects))
            {
                if (!Declares(kind, _name + kind))
                    yield return $"{FileName(kind)} of {Namespace} declares no {_name}{kind}";
            }

            foreach (var failure in Failures().Where(failure => !Declares(ERRORS, failure)))
                yield return $"{FileName(ERRORS)} of {Namespace} declares no {failure}";

            if (!string.Equals(HandledRequest(), TypeName(Kind), StringComparison.Ordinal))
                yield return $"{_name}{HANDLER} does not handle {TypeName(Kind)}";

            var contract = Has(QUERY) ? QueryInterface : CommandInterface;
            var request = ServerAssembly.GetType(TypeName(Kind));
            if (request is null || !Implements(request, contract))
                yield return $"{TypeName(Kind)} does not implement {contract.Name}";
        }

        private bool Has(string kind) => _files.Contains(FileName(kind), StringComparer.Ordinal);

        private bool Expects(string kind) =>
            Has(kind) || ServerAssembly.GetType(TypeName(kind)) is not null;

        private IEnumerable<string> Failures() =>
            DeclaredTypes
                .Where(type =>
                    string.Equals(type.Namespace, Namespace, StringComparison.Ordinal)
                    && type.IsAssignableTo(Failure)
                )
                .Select(type => type.Name);

        private Type HandlerInterface =>
            Has(QUERY) ? QueryHandlerInterface : CommandHandlerInterface;

        private string? HandledRequest() =>
            ServerAssembly
                .GetType(TypeName(HANDLER))
                ?.GetInterfaces()
                .Where(contract =>
                    contract.IsGenericType
                    && contract.GetGenericTypeDefinition() == HandlerInterface
                )
                .Select(contract => contract.GetGenericArguments()[0].FullName)
                .SingleOrDefault();

        private bool Declares(string kind, string typeName)
        {
            var path = Path.Combine(directory, FileName(kind));
            return File.Exists(path)
                && Regex.IsMatch(
                    File.ReadAllText(path),
                    $@"\b(class|record|struct|union)\s+{Regex.Escape(typeName)}\b",
                    RegexOptions.NonBacktracking
                );
        }
    }
}
