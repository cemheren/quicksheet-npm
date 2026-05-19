# quicksheet-npm

[![QuickSheet Extension](https://img.shields.io/badge/QuickSheet-Extension-blue)](https://github.com/cemheren/QuickSheet)

A [QuickSheet](https://github.com/cemheren/QuickSheet) extension that shows **npm package info** directly in your spreadsheet cells — version, weekly downloads, license, author, and last publish date.

## Usage

Type in any cell using the `npm:` prefix:

```
npm: react
npm: @types/node
npm: react,vue,lodash
```

**Single package** — shows a 2-column info card:

| Field    | Value                                              |
|----------|----------------------------------------------------|
| Package  | react                                              |
| Version  | 19.2.6                                             |
| Wkly DL  | 133.3M/wk                                          |
| License  | MIT                                                |
| Author   |                                                    |
| Updated  | 2026-05-06                                         |
| React is a JavaScript library for building... |

**Multi-package** — shows a comparison table (up to 20 packages):

| Package | Version | Wkly DL | License |
|---------|---------|---------|---------|
| react   | 19.2.6  | 133.3M  | MIT     |
| vue     | 3.5.13  | 5.4M    | MIT     |
| lodash  | 4.17.21 | 54.8M   | MIT     |

## Install

```
ext: github:Deskworks/quicksheet-npm
```

Requires [QuickSheet](https://github.com/cemheren/QuickSheet) and the [.NET 9 SDK](https://dotnet.microsoft.com/download).

## Features

- 📦 Single package detail view (version, downloads, license, author, date, description)
- 📊 Multi-package comparison table (comma-separated)
- 🔢 Formatted download counts (133.3M, 54.8k, etc.)
- ⚡ 30-minute cache — no repeated API calls
- 🔑 No API key required — uses the public [npmjs.org registry](https://registry.npmjs.org/) and [downloads API](https://api.npmjs.org/)
- 🚫 Zero NuGet dependencies

## Data sources

- Package metadata: `https://registry.npmjs.org/{package}`
- Weekly downloads: `https://api.npmjs.org/downloads/point/last-week/{package}`

Both are free, unauthenticated, public APIs.

## Part of the QuickSheet extension ecosystem

See the [full extension directory](https://github.com/cemheren/QuickSheet#extensions) for 50+ other extensions.
