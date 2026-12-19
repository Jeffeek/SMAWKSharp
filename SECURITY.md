# Security Policy

## Supported versions

Security fixes go to the latest minor release line. Older lines and prereleases do not get fixes; upgrade to the latest release instead.

| Version | Supported |
|---|---|
| latest 0.x | Yes |
| prereleases | No |

## Reporting a vulnerability

Please do not open a public issue, discussion or pull request for a security problem.

Report it privately through GitHub: [open a draft security advisory](https://github.com/Jeffeek/SMAWKSharp/security/advisories/new) (Security tab, then **Report a vulnerability**).

Please include:

- the SMAWKSharp version, .NET version and operating system;
- what an attacker controls (matrix dimensions, the cost callback, the comparer);
- a minimal reproduction;
- the impact you observed (crash, hang, out-of-range access, memory growth).

You can expect an acknowledgement within 7 days. Once the problem is confirmed, a fix is released as a patch version and a GitHub security advisory is published, crediting you unless you prefer otherwise.

## Scope

These count as vulnerabilities:

- Valid arguments (non-negative sizes, sufficiently long spans) that make a method throw anything other than the documented `ArgumentException` or one of its subclasses (`ArgumentNullException`, `ArgumentOutOfRangeException`), or read or write out of range.
- Dimensions that cause unbounded allocation or arithmetic overflow without an `OverflowException`.
- Anything in the build or release pipeline that could put tampered code into the published NuGet package.

These are documented limitations, not vulnerabilities:

- A matrix that is not totally monotone gives an undefined result. Use the `Monge` validators to check your cost function.
- A cost callback that throws, is slow, or returns inconsistent values for the same cell.
