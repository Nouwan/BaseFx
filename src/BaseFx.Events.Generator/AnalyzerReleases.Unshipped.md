; Unshipped analyzer release
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

| Rule ID | Category  | Severity | Notes                                              |
|---------|-----------|----------|----------------------------------------------------|
| BFX201  | BaseFx    | Error    | Subscribe method must have a valid signature       |
| BFX203  | BaseFx    | Error    | Event names must be unique                         |
| BFX204  | BaseFx    | Error    | Event types must be non-generic and non-abstract   |
| BFX205  | BaseFx    | Error    | Event handler must have a valid signature          |