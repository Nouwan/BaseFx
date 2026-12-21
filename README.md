# Plugboard
Plugboard is pre-1.0. The public API may change in any minor release until 1.0.0.

Plugboard is a modular framework for .net apps that helps you with the wiring while getting out of the way of your business code.

We try our best to be good .net eco system citizens and use/expose the existing .net apis where we can. 

Plugboard is made up of the following packages:

| Package                                                    | Description                                                |
|------------------------------------------------------------|------------------------------------------------------------|
| [`Plugboard.Endpoints`](src/Plugboard.Endpoints/README.md) | Easily map asp.net minimal api endpoints                   |
| [`Plugboard.Events`](src/Plugboard.Events/README.md)       | Define (durable) events and subscribe one or more handlers |
| `Plugboard`                                                | Utilities for the other plugboard projects    |
| `Plugboard.CodeAnalysis`                                   | Utilities for writing source generators and analyzers      |

## Build

```shell
dotnet build
dotnet test
dotnet pack src/Plugboard.Endpoints -c Release
```

## License

MIT, see [LICENSE](LICENSE).