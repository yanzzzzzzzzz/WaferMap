# yentsaidev.WaferMap

A wafer map control for WinForms and WPF that lets operators click dies and mark them with bin codes (OK / NG / ...).

> 🚧 Work in progress — not yet published.

## Packages

| Package | Description |
|---|---|
| `yentsaidev.WaferMap.Core` | UI-independent model: bins, geometry, coordinates, undo/redo, JSON, statistics |
| `yentsaidev.WaferMap.Rendering.Skia` | Shared SkiaSharp renderer *(planned)* |
| `yentsaidev.WaferMap.WinForms` | WinForms control *(planned)* |
| `yentsaidev.WaferMap.WPF` | WPF control with MVVM binding *(planned)* |

Targets: .NET Framework 4.8 and .NET 10 (Windows).

## Development

```bash
dotnet build
dotnet test
dotnet format --verify-no-changes
```

- Specification: [docs/SPEC.md](docs/SPEC.md)
- Code style is enforced by lint (`.editorconfig`, .NET analyzers, StyleCop); any violation fails the build.

## License

[MIT](LICENSE)
