![BaseFx](https://raw.githubusercontent.com/Nouwan/BaseFx/main/assets/banner.png)

# BaseFx
BaseFx is pre-1.0. The public API may change in any minor release until 1.0.0.

BaseFx is a modular framework for .net apps that helps you with the wiring while getting out of the way of your business code.

We try our best to be good .net eco system citizens and use/expose the existing .net apis where we can. 

BaseFx is made up of the following packages:

| Package                                                    | Description                                                |
|------------------------------------------------------------|------------------------------------------------------------|
| [`BaseFx.Endpoints`](src/BaseFx.Endpoints/README.md)       | Easily map asp.net minimal api endpoints                   |
| [`BaseFx.Events`](src/BaseFx.Events/README.md)             | Define (durable) events and subscribe one or more handlers |
| `BaseFx`                                                   | Utilities for the other BaseFx projects    |
| `BaseFx.CodeAnalysis`                                      | Utilities for writing source generators and analyzers      |
| [`BaseFx.CodeAnalysis.Testing`](src/BaseFx.CodeAnalysis.Testing/README.md) | Test source generators and analyzers with any test framework |

## Build

```shell
dotnet build
dotnet test
dotnet pack src/BaseFx.Endpoints -c Release
```

## License

MIT, see [LICENSE](LICENSE).