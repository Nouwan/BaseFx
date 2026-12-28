using BaseFx.CodeAnalysis.Testing;
using BaseFx.Endpoints.Generator;
using JetBrains.Annotations;
using NUnit.Framework;

namespace BaseFx.Endpoints.Tests;

[TestFixture]
internal sealed class EndpointAnalyzerTests
{
    [Test]
    public Task Analyze_WithValidEndpointsAndGroup_ShouldReportNothing() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        [EndpointGroup]
        public static class TodoGroup
        {
            public static RouteGroupBuilder CreateGroup(IEndpointRouteBuilder app) => null!;

            [MapEndpoint(typeof(TodoGroup))]
            public static void MapList(IEndpointRouteBuilder group) { }
        }

        public sealed class GetTodoEndpoint
        {
            [MapEndpoint(typeof(TodoGroup))]
            public static void Map(IEndpointRouteBuilder app) { }
        }

        public abstract class HealthEndpoint
        {
            [MapEndpoint]
            internal static void Map(IEndpointRouteBuilder app) { }
        }
        """);

    [Test]
    public Task Analyze_WithInstanceMapEndpoint_ShouldReportBFX101() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        public sealed class BrokenEndpoint
        {
            [MapEndpoint]
            public void {|BFX101:Map|}(IEndpointRouteBuilder app) { }
        }
        """);

    [Test]
    public Task Analyze_WithPrivateMapEndpoint_ShouldReportBFX101() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        public static class BrokenEndpoint
        {
            [MapEndpoint]
            private static void {|BFX101:Map|}(IEndpointRouteBuilder app) { }
        }
        """);

    [Test]
    public Task Analyze_WithWrongParameterType_ShouldReportBFX101() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        public static class BrokenEndpoint
        {
            [MapEndpoint]
            public static void {|BFX101:Map|}(RouteGroupBuilder app) { }
        }
        """);

    [Test]
    public Task Analyze_WithNonVoidMapEndpoint_ShouldReportBFX101() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        public static class BrokenEndpoint
        {
            [MapEndpoint]
            public static IEndpointRouteBuilder {|BFX101:Map|}(IEndpointRouteBuilder app) => app;
        }
        """);

    [Test]
    public Task Analyze_WithGenericMapEndpoint_ShouldReportBFX101() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        public static class BrokenEndpoint
        {
            [MapEndpoint]
            public static void {|BFX101:Map|}<T>(IEndpointRouteBuilder app) { }
        }
        """);

    [Test]
    public Task Analyze_WithGroupMissingCreateGroup_ShouldReportBFX102() => Analyze("""
        using BaseFx.Endpoints;

        [EndpointGroup]
        public static class {|BFX102:TodoGroup|} { }
        """);

    [Test]
    public Task Analyze_WithVoidCreateGroup_ShouldReportBFX102() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        [EndpointGroup]
        public static class {|BFX102:TodoGroup|}
        {
            public static void CreateGroup(IEndpointRouteBuilder app) { }
        }
        """);

    [Test]
    public Task Analyze_WithLegacyConfigure_ShouldReportBFX102() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        [EndpointGroup]
        public static class {|BFX102:TodoGroup|}
        {
            public static void Configure(RouteGroupBuilder group) { }
        }
        """);

    [Test]
    public Task Analyze_WithUnmarkedGroupType_ShouldReportBFX103() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        public static class NotAGroup
        {
            public static RouteGroupBuilder CreateGroup(IEndpointRouteBuilder app) => null!;
        }

        public static class OrphanEndpoint
        {
            [{|BFX103:MapEndpoint(typeof(NotAGroup))|}]
            public static void Map(IEndpointRouteBuilder app) { }
        }
        """);

    [Test]
    public Task Analyze_WithMapEndpointInGenericType_ShouldReportBFX104() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        public static class GenericEndpoint<T>
        {
            [MapEndpoint]
            public static void {|BFX104:Map|}(IEndpointRouteBuilder app) { }
        }
        """);

    [Test]
    public Task Analyze_WithMapEndpointNestedInGenericType_ShouldReportBFX104() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        public static class Outer<T>
        {
            public static class Inner
            {
                [MapEndpoint]
                public static void {|BFX104:Map|}(IEndpointRouteBuilder app) { }
            }
        }
        """);

    [Test]
    public Task Analyze_WithInstanceMapEndpointInGenericType_ShouldReportBoth() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        public class Broken<T>
        {
            [MapEndpoint]
            public void {|BFX101,BFX104:Map|}(IEndpointRouteBuilder app) { }
        }
        """);

    [Test]
    public Task Analyze_WithAbstractGroup_ShouldReportNothing() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        [EndpointGroup]
        public abstract class AbstractGroup
        {
            public static RouteGroupBuilder CreateGroup(IEndpointRouteBuilder app) => null!;
        }
        """);

    [Test]
    public Task Analyze_WithGenericGroup_ShouldReportBFX104() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        [EndpointGroup]
        public static class {|BFX104:GenericGroup|}<T>
        {
            public static RouteGroupBuilder CreateGroup(IEndpointRouteBuilder app) => null!;
        }
        """);

    [Test]
    public Task Analyze_WithGroupNestedInGenericType_ShouldReportBFX104() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        public static class Outer<T>
        {
            [EndpointGroup]
            public static class {|BFX104:NestedGroup|}
            {
                public static RouteGroupBuilder CreateGroup(IEndpointRouteBuilder app) => null!;
            }
        }
        """);

    [Test]
    public Task Analyze_WithDuplicateGroupNames_ShouldReportBFX105() => Analyze("""
        using BaseFx.Endpoints;
        using Microsoft.AspNetCore.Routing;

        namespace Features.Todos
        {
            [EndpointGroup]
            public static class {|BFX105:TodoGroup|}
            {
                public static RouteGroupBuilder CreateGroup(IEndpointRouteBuilder app) => null!;
            }
        }

        namespace Features.Other
        {
            [EndpointGroup]
            public static class {|BFX105:TodoGroup|}
            {
                public static RouteGroupBuilder CreateGroup(IEndpointRouteBuilder app) => null!;
            }
        }
        """);

    [AssertionMethod]
    private static Task Analyze(string source) =>
        RoslynAssert.DiagnosticsAsync<EndpointAnalyzer>(source);
}