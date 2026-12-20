<!--
SPDX-FileCopyrightText: 2026 Roman Ondráček <Roman.Ondracek@vutbr.cz>

SPDX-License-Identifier: MIT
-->
# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html). The version numbers are
independent of the upstream [VQF](https://github.com/dlaidig/vqf) versions; each release states the ported upstream
version.

## [Unreleased]
### Changed
- **Breaking:** the namespace and assembly are renamed from `Vqf` to `VqfNet`, as a namespace differing from the `VQF`
  class only in case cannot be used from case-insensitive languages such as Visual Basic.
- Invalid time constants are reported with the name of the actual argument (`tauAcc`, or `parameters` with the name of
  the invalid `VQFParams` property in the message) instead of `tau`.
- **Breaking:** the parameters are passed after the sampling times: `new VQF(ts, parameters)` and
  `new VQF(gyrTs, accTs, magTs, parameters)`, where `accTs`/`magTs` are nullable (null instead of -1 to use `gyrTs`).
- **Breaking:** `SetBiasEstimate` takes a nullable `sigma` (null instead of -1 to keep the covariance).
- **Breaking:** `RelativeRestDeviations` returns a `RestDeviations` struct instead of a tuple.
- **Breaking:** `VQF` is sealed, and `VQFState` and `VQFCoefficients` can no longer be created directly (use
  `GetState()` and `GetCoefficients()`).
- Invalid parameters (`VQFParams`), sampling times and setter arguments (e.g. NaN or infinity) are rejected with an
  `ArgumentOutOfRangeException` instead of silently producing NaN outputs.
- `UpdateBatch` has an overload without magnetometer data instead of an optional argument.
- `OfflineVQF.Run` without magnetometer data no longer allocates buffers for the magnetometer-based outputs.
- Documented units, exceptions and thread safety.
- The NuGet package has an icon, copyright and release notes.

### Added
- `VQFParams` constructor with named arguments, usable from C# versions before 9 (e.g. .NET Framework projects).
- `VQFBatchResult.HasMagnetometer`, which also tells the compiler that the 9D outputs are not null.

## [0.1.0] - 2026-12-20
Ported upstream version: VQF 2.1.2

### Added
- Pure C# implementation of the full and offline version of VQF 2.1.2 (.NET Standard 2.0 and .NET 10), originally
  proposed in [dlaidig/vqf#42](https://github.com/dlaidig/vqf/pull/42).

[Unreleased]: https://github.com/CESA-VUT-swimming/VQF.NET/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/CESA-VUT-swimming/VQF.NET/releases/tag/v0.1.0
