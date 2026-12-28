# BaseFx.CodeAnalysis.Testing

BaseFx.CodeAnalysis.Testing helps you test Roslyn analyzers and source generators. 
When a check fails, a `RoslynAssertException` is thrown explaining the failure.

## Requirements

- .NET 10 or higher

## Install

```shell
dotnet add package BaseFx.CodeAnalysis.Testing
```

## Test an analyzer

Mark the code that the analyzer should report as `{|ID:code|}`. Code without markers should report nothing:

```csharp
using BaseFx.CodeAnalysis.Testing;

[Test]
public Task Analyze_WithLowercaseClass_ShouldReport() =>
    RoslynAssert.DiagnosticsAsync<TypeNameAnalyzer>("public class {|T1:orderLine|};");
```

Separate the ids with a comma when the same code is reported more than once: `{|T1,T2:orderLine|}`.

Rules that are off by default are turned on in the test.

## Test a source generator

Pass the source and the files you expect. Pass no files when nothing should be generated:

```csharp
using BaseFx.CodeAnalysis.Testing;

[Test]
public void Generate_WithPartialClass_ShouldGenerate() =>
    RoslynAssert.GeneratedFiles<PartialGenerator>(
        "public partial class Order;",
        new GeneratedFile("Order.g.cs", """
            partial class Order
            {
            }
            """));
```

This also checks that the source and the generated files compile without warnings, and that the generator reuses its
output after an unrelated edit. Without that, it redoes its work while you type and slows down the IDE.

When the generator reports diagnostics, mark them in the source the same way as for an analyzer.

## Options

A test compiles your source as a small project of its own. Use `RoslynAssertOptions` to describe that project:

```csharp
var options = new RoslynAssertOptions
{
    BuildProperties = { ["RootNamespace"] = "Shop" }
};

await RoslynAssert.DiagnosticsAsync<EndpointAnalyzer>(source, options);
RoslynAssert.GeneratedFiles<EndpointGenerator>(source, options, new GeneratedFile("EndpointRegistration.g.cs", expected));
```

| Option                   | Description                                                                                             |
|--------------------------|---------------------------------------------------------------------------------------------------------|
| `AdditionalSources`      | More C# files in the same project                                                                       |
| `AdditionalFiles`        | Files that are not C#, such as `new AdditionalFile("orders.json", "[]")`                                |
| `BuildProperties`        | MSBuild properties that the analyzer or generator reads                                                 |
| `ParseOptions`           | C# version, preprocessor symbols and compiler features, such as interceptors                            |
| `RequireCacheableOutput` | On by default. Set to `false` for output that changes with every edit to the file, such as interceptors |

The source can use everything your test project references.

## Interceptors

Interceptors have to be enabled for the namespace they are generated in:

```csharp
var options = new RoslynAssertOptions
{
    ParseOptions = CSharpParseOptions.Default.WithFeatures([new("InterceptorsNamespaces", "Shop.Generated")]),
    RequireCacheableOutput = false
};
```

## Limitations

- Code fixes can't be tested
- The source can't be compiled against another .NET version than the one the tests run on
- Diagnostics in `AdditionalSources` and `AdditionalFiles`, or without a location, can't be marked, so they fail the test

## Inspiration

The `RoslynAssert` API is inspired by [Gu.Roslyn.Asserts](https://github.com/GuOrg/Gu.Roslyn.Asserts).
