# FclEx.Core

The foundational package for FclEx.

## What Is Included

- Extension methods for common .NET types, including strings, collections, LINQ, reflection, IO, networking, JSON, XML, tasks, diagnostics, and random test-data generation.
- `OperationResult` and related helpers for success, failure, exceptions, elapsed time, and input/output tracking.
- `IAction<T>` pipelines for composing, mapping, retrying, and combining operations.
- Domain entity contracts such as `IHasId<T>`, soft-delete interfaces, common entity base types, entity data comparers, and entity change helpers.
- Collection implementations such as `BiDictionary`, `BPlusTreeDictionary`, `Deque`, `Heap`, ordered lists, ordered indexes, and multi-value dictionaries.
- Comparers and comparer builders, including key/member comparers, delegate comparers, enumerable comparers, bitwise and interop-marshal equality comparers, and equality-comparer builders.
- Serialization helpers for `System.Text.Json` and XML.
- Utility types for disposables, lazy values, paging, console tables, regexes, runtime checks, expression building, and source building.
- Combinatorics collections for combinations, permutations, and variations.

## Usage Notes

- This package is intentionally broad and is referenced by most other FclEx packages.
- Prefer using focused extension methods and small utility types directly rather than treating the package as an application framework.
- Several APIs backfill newer .NET conveniences on older target frameworks.

### Concurrent file transfers

The `CopyToAsync` and `MoveTo` overloads that accept `FileTransferOptions` coordinate
non-overwriting transfers by candidate destination path within the process. Copies and
moves share the same locks, including when auto-renaming reaches a path requested
directly by another transfer. Different paths in the same directory can proceed independently.
Copying to a temporary file happens outside the destination lock.
Copies wait asynchronously for the destination lock and can cancel that wait; moves
wait synchronously. Both use the same per-path `AsyncLock`.

Path matching follows the package's operating-system convention: case-insensitive on
Windows and case-sensitive elsewhere. Other processes, symbolic-link aliases, and
explicit overwrite operations are outside this coordination.

### Entity data equality

Use `EntityDataEqualityComparer` to compare entity data when deciding whether an update
is needed. This compares public readable instance fields and non-indexer properties of
the declared type, including inherited members. It compares data rather than identity
alone: the primary key and other included members all participate.

```csharp
using FclEx.Domain;

var comparer = EntityDataEqualityComparer.Create<Customer>();
var needsUpdate = !comparer.Equals(existing, incoming);

// A complete replacement for the default exclusion list.
var customComparer = EntityDataEqualityComparer.Create<Customer>(["Version"]);

public class Customer
{
    public long Id { get; set; }
    public string? Name { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }

    [EntityDataEqualityIgnore]
    public List<string>? Tags { get; set; }
}
```

A null exclusion list uses the default names `CreatedAt`, `UpdatedAt`, and `DeletedAt`.
A non-null list replaces those defaults entirely; an empty list excludes no members by
name. Names are case-sensitive and unknown names are ignored. The ignore attribute
always applies, including with an empty list. An inherited member keeps its attribute;
an overriding property must be marked again.

Comparison is shallow and uses each member's default equality comparer. Collections
and navigation properties may therefore compare by reference; ignore them or construct
a separate comparer when different rules are needed. Members declared only by runtime
subtypes are not inspected, and different runtime types compare unequal. Null compares
equal only to null. Hash codes use the included members as well.

`EntityDataEqualityComparer<T>.Instance` is cached. Null exclusions, or exclusions
set-equal to the fixed defaults, return that instance. The default names cannot be
modified. Pass a complete exclusion list to `Create` to use a different policy.
Custom comparers fix their member selection at creation and do not track changes
to the supplied list.

### Adjacent duplicate removal

Use `DistinctAdjacent` to retain the first element of each consecutive run of equal
elements, or `DistinctAdjacentBy` to compare keys while returning the original elements.
Unlike LINQ's `Distinct` / `DistinctBy`, these methods retain equal values or keys when
they are separated by a different value or key, and preserve source order.

```csharp
using FclEx.Extensions;

new[] { 1, 1, 2, 2, 2, 1 }.DistinctAdjacent(); // [1, 2, 1]
new[] { "one", "two", "four", "five", "six" }
    .DistinctAdjacentBy(item => item.Length); // ["one", "four", "six"]
new[] { "a", "A", "b", "a" }
    .DistinctAdjacent(StringComparer.OrdinalIgnoreCase); // ["a", "b", "a"]
```

Both methods validate required arguments immediately, but enumerate lazily using
constant additional space. Each enumeration makes one pass over the source;
`DistinctAdjacentBy` selects a key exactly once per visited element. An omitted or null
comparer uses the default equality comparer for the element or key type.

### Adjacent run counting

`CountAdjacent` returns `(Item, Count)` for each consecutive run of equal elements,
retaining the first original element. `CountAdjacentBy` selects keys and returns
`(Key, Count)` for each consecutive run of equal keys, retaining the first selected key.
Equal values or keys separated by a different value or key are counted separately.

```csharp
new[] { 1, 1, 2, 2, 2, 1 }.CountAdjacent(); // [(1, 2), (2, 3), (1, 1)]
new[] { "one", "two", "four", "five", "six" }
    .CountAdjacentBy(item => item.Length); // [(3, 2), (4, 2), (3, 1)]
```

These methods validate required arguments immediately and enumerate lazily in one pass
using constant additional space. Each run is yielded only after its end is found, so
enumeration reads the first element of the next run before returning the current run.
Key selection occurs once per visited element. A run exceeding `int.MaxValue` throws
`OverflowException`; an unbounded equal run cannot yield a completed result.
Omitted or null comparers use the default element or key equality comparer.

### String delimiters

Use `IsSquareBracketed` / `TrimSquareBrackets`, `IsParenthesized` / `TrimParentheses`,
`IsCurlyBracketed` / `TrimCurlyBrackets`, and `IsAngleBracketed` / `TrimAngleBrackets`
for brackets. Quotes use `IsDoubleQuoted` / `TrimDoubleQuotes`,
`IsSingleQuoted` / `TrimSingleQuotes`, and `IsBacktickQuoted` / `TrimBackticks`.
Slash pairs use `IsSlashDelimited` / `TrimSlashes` and
`IsBackslashDelimited` / `TrimBackslashes`.

These methods require a non-null string and check only its first and last characters.
Trimming removes exactly one matching outer pair, preserves inner content and whitespace,
and returns the original string when no matching pair is present. A bare pair encloses an
empty string. Nesting and escape sequences are not parsed.

```csharp
"(value)".IsParenthesized();     // true
"((value))".TrimParentheses();   // "(value)"
"/value/".TrimSlashes();         // "value"
" value ".TrimDoubleQuotes();   // " value "
```

Use the corresponding `WrapWith...` methods to add a new pair:
`WrapWithSquareBrackets`, `WrapWithParentheses`, `WrapWithCurlyBrackets`,
`WrapWithAngleBrackets`, `WrapWithDoubleQuotes`, `WrapWithSingleQuotes`,
`WrapWithBackticks`, `WrapWithSlashes`, and `WrapWithBackslashes`.
These methods always add a pair, preserve content without escaping it, and reject null
with `ArgumentNullException`. Empty strings produce a bare pair.

```csharp
"value".WrapWithParentheses();   // "(value)"
"(value)".WrapWithParentheses(); // "((value))"
"".WrapWithSquareBrackets();    // "[]"
```

For custom delimiters, use `IsWrappedWith`, `WrapWith`, `TrimWrapper`, and
`EnsureWrappedWith`. Each has `string` and `char` overloads. Omitting `close` (or passing
null) uses `open` on both ends; closing brackets are not inferred. String delimiters
must be non-null and non-empty and are matched using `StringComparison.Ordinal`.
Matching requires both complete delimiters without overlap.

`EnsureWrappedWith` returns the original string if it already has the specified outer
pair; otherwise, it adds one pair. The same behavior is available through
`EnsureSquareBracketed`, `EnsureParenthesized`,
`EnsureCurlyBracketed`, `EnsureAngleBracketed`,
`EnsureDoubleQuoted`, `EnsureSingleQuoted`,
`EnsureBacktickQuoted`, `EnsureSlashDelimited`, and `EnsureBackslashDelimited`.

```csharp
"value".WrapWith("/*", "*/");              // "/*value*/"
"/*/".IsWrappedWith("/*", "*/");           // false: overlapping delimiters
"/**/".TrimWrapper("/*", "*/");            // ""
"value".EnsureWrappedWith('(', ')');        // "(value)"
"(value)".EnsureParenthesized();   // "(value)"
```

All methods in this family reject a null source with `ArgumentNullException`, including
the existing specific check and trim methods, which previously threw `NullReferenceException`.
The string overloads reject a null `open` with `ArgumentNullException` and empty delimiters
with `ArgumentException`. The existing specific methods delegate to these general methods.

### URI building and component encoding

Use `UriCreator` to parse, edit, and assemble absolute or relative URIs by component. `Scheme`, `UserName`, `Password`, `Host`, `Path`, and `Fragment` store text in URI form: assigning them percent-encodes characters that RFC 3986 disallows in that component while preserving existing percent-encoded octets. `Query` (`UriParams`) stores decoded key-value pairs (supporting duplicate keys) and encodes them during rendering. `Build()` emits the authority (`//userinfo@host:port`) only when `Host` is non-empty, so authority-less URIs such as `magnet:?xt=...`, `mailto:...`, and `urn:...` keep their empty or opaque path without inserting a leading `/`. `ToString()` returns the escaped URI form (`AbsoluteUri` for absolute URIs, `OriginalString` for relative references).

```csharp
using FclEx.Utils;

var magnet = new UriCreator("magnet", null, null)
    .AddQueryParam("xt", "urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a")
    .AddQueryParam("dn", "Ubuntu 24.04")
    .AddQueryParam("tr", "udp://tracker.example.com:80/announce");

string uriText = magnet.ToString();
// magnet:?xt=urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a&dn=Ubuntu%2024.04&tr=udp://tracker.example.com:80/announce
```

Use `UriComponentEncoder` directly when percent-encoding standalone URI components according to RFC 3986 (`UriComponentKind.UserName`, `Password`, `PathSegment`, `Path`, `Query`, `QueryParameter`, or `Fragment`). `Encode` treats `%` as data and encodes it as `%25`, while `EscapeDisallowed` preserves existing `%HH` sequences so it is idempotent on already-escaped URI text. Both encode spaces as `%20` and emit uppercase UTF-8 hex octets.

### Runtime storage helpers

`FieldInfos` and `PropertyInfos.JsonTypeInfoResolver.Empty` cache descriptors for runtime internals.
`UnsafeAccessors` exposes writable field references on .NET 8 and later. These APIs bypass validation,
may invalidate cached state, and depend on the exact runtime field layout. Prefer the focused extension
methods when direct mutation is unnecessary. `IPAddress.AddressNumbers()` exposes IPv6 segments;
IPv4 returns an empty view on modern .NET and eight zero segments on .NET Framework. The
`netstandard2.0` reflection path throws if the running runtime stores a null IPv4 segment array.

The descriptor entries in `FieldInfos` are now lazy properties instead of static readonly fields;
recompile consumers when upgrading. Replace `PropertyInfos.JsonTypeInfoResolver_Empty` with
`PropertyInfos.JsonTypeInfoResolver.Empty`. The named parameter for `SetStackTrace` is now `stackTrace`.
