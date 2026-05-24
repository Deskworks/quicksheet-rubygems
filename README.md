# quicksheet-rubygems

A [QuickSheet](https://github.com/cemheren/QuickSheet) extension that looks up Ruby gem details and searches [rubygems.org](https://rubygems.org) directly from your desktop wallpaper or terminal spreadsheet.

## Usage

| Cell value | Result |
|---|---|
| `gem: rails` | Full gem detail (version, downloads, authors, license, homepage, description) |
| `gem: rspec` | Gem detail for rspec |
| `gem: search web framework` | Top 5 gems matching "web framework" |
| `gem: search json parser` | Top 5 gems matching "json parser" |

## Install

```
ext: github:Deskworks/quicksheet-rubygems
```

Paste that into any QuickSheet cell. QuickSheet auto-installs and activates the extension.

**Requirements:** [.NET 9 SDK](https://dotnet.microsoft.com/download)

## Features

- 💎 **Gem detail** — name, version, total downloads, authors, license, Ruby requirement, homepage/source link, and description
- 🔍 **Search** — top 5 gems by relevance with download counts and summaries
- ⚡ **Fast** — 30-min cache for gem lookups, 10-min cache for search results
- 🔒 **No API key** — uses the public rubygems.org JSON API
- 🚫 **Zero NuGet deps** — BCL HttpClient + System.Text.Json only

## Example output

```
gem: rails
```
```
💎 rails v8.1.3
📥 746,068,296 total downloads
👤 David Heinemeier Hansson
📜 MIT
🌐 https://rubyonrails.org
─
Ruby on Rails is a full-stack web framework optimized
for programmer happiness and sustainable productivity.
```

```
gem: search json parser
```
```
🔍 Top gems for 'json parser':
  💎 json v2.10.2  (687,203,142 ↓)
     JSON Implementation for Ruby
  💎 oj v3.16.11  (168,392,847 ↓)
     A fast JSON parser and Object marshaller…
```

## Protocol

Uses the [QuickSheet extension protocol](https://github.com/cemheren/QuickSheet/blob/main/docs/extension-protocol.md) (stdin/stdout JSON-lines). Cells are written relative to the `gem:` anchor cell.

## Related extensions

| Extension | Description |
|---|---|
| [quicksheet-npm](https://github.com/Deskworks/quicksheet-npm) | npm package lookup |
| [quicksheet-pypi](https://github.com/Deskworks/quicksheet-pypi) | PyPI package lookup |
| [quicksheet-crates](https://github.com/Deskworks/quicksheet-crates) | Rust crate lookup |

---

Part of the [QuickSheet](https://github.com/cemheren/QuickSheet) ecosystem — the zero-dependency .NET terminal spreadsheet that doubles as a desktop wallpaper.
