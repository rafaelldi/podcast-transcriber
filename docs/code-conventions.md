# Code conventions

## Accessibility

Prefer `internal` for implementation types and members that need assembly-wide access and are outside the public API. Use `private` when access can stay within the declaring type, and reserve `public` for the intended API surface.

## Inheritance

Prefer closed class hierarchies. Mark classes that do not need subclasses as `sealed`. When a base class has a fixed set of direct subclasses, declare it `closed`. In C# 15, `closed` limits direct inheritance to the declaring assembly. To keep the entire hierarchy closed, mark intermediate base classes `closed` and leaf classes `sealed`. [C# reference for `closed`](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/closed)

## Documentation

Write short XML documentation comments (`///`) for public API types and members and for all interfaces and their members. Use Simplified Technical English to describe the behavior callers can rely on.
