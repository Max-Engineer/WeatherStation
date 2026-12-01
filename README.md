# Weather Station App

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![.NET MAUI](https://img.shields.io/badge/.NET%20MAUI-Windows%20%7C%20Android-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-14-239120)
![Architecture](https://img.shields.io/badge/Architecture-MVVM-0A66C2)
![API](https://img.shields.io/badge/API-Open--Meteo-F97316)
![Storage](https://img.shields.io/badge/Storage-JSON-6B7280)
![Status](https://img.shields.io/badge/Status-Complete-brightgreen)

A cross-platform weather app built with .NET MAUI (.NET 10) for **Windows and Android**, using the free [Open-Meteo](https://open-meteo.com/) forecast API (no API key needed).

A cross-platform weather app built with .NET MAUI (.NET 10) for **Windows and Android**, using the free [Open-Meteo](https://open-meteo.com/) forecast API (no API key needed).

Year 2 project for Cross Platform Application Development, BSc in Computing in Software Development, ATU Galway.

## Features

- **Forecast:** current conditions and a 7-day forecast (highs, lows, rain chance, wind) with weather icons, a favourite star, and a refresh button. Pull-to-refresh works on touch screens.
- **Locations:** 12 built-in Irish and international cities, searchable, with Favourites and Recently viewed sections.
- **Compare:** two locations side by side with an "at a glance" summary and a day-by-day table.
- **Planner:** create activities with a date, location, notes and an outdoor/indoor choice. Each activity shows the forecast for its day and is flagged if rain, strong wind or thunderstorms are likely. Activities can be edited, marked done and deleted.
- **Settings:** temperature unit, wind speed unit, theme (system, light or dark), animations on/off, default location, forecast refresh interval, and a profile photo chosen with the file picker.

## Weather data and credit

Weather data by [Open-Meteo.com](https://open-meteo.com/), licensed under CC BY 4.0. The credit and link appear in the app.
To respect the free API's limits, forecasts are cached together with the time they were retrieved, and a saved forecast newer than the chosen refresh interval is reused instead of calling the API again.

## How it is built

- **MVVM:** each page has a view model (`INotifyPropertyChanged` through a small `BaseViewModel`) and uses compiled bindings. No MVVM library or Community Toolkit is used.
- **Dependency injection:** services are registered in `MauiProgram.cs` and injected into view models and pages.
- **Async everywhere:** API calls and file access are asynchronous, so the interface never freezes.
- **Data flow for a forecast:** page, view model, `ForecastRepository` (checks the saved copy first, then the API, then falls back to the saved copy with a warning), `WeatherService` (HTTP and JSON), `ForecastCache`.

```
WeatherStation/
  Models/       data classes (locations, forecasts, settings, activities)
  Services/     API, JSON storage, cache, repository, settings, favourites, planner, profile photo
  ViewModels/   one view model per page, plus BaseViewModel
  Views/        pages and reusable cards (XAML and code-behind)
  Helpers/      formatting, weather codes, activity advice, small utilities
  Behaviors/    FadeInBehavior (fade-in animation)
  Resources/    icons, images, fonts, styles
```

## Saved data

Everything is stored as JSON in the app data folder (`FileSystem.AppDataDirectory`):

| Data | Contents |
|---|---|
| `settings.json` | Units, theme, animations, default location, refresh interval, profile photo file name |
| `userdata.json` | Favourites, recently viewed locations, last selected location |
| `planner.json` | Planned activities |
| Forecast cache | Last forecast for each location viewed, with the time it was retrieved |
| `avatar_*.jpg/png/…` | The chosen profile photo (a copy, so it survives if the original is moved) |

A missing file (first run) or a damaged file is handled by falling back to defaults, so the app never crashes on bad saved data.

## Error handling

- API failures show a message; a saved copy is used if one exists.
- Missing or null API fields display as `--` instead of failing.
- Damaged JSON files are replaced by defaults.
- Cancelled file pickers, unsupported file types and oversized images show a message.
- Page start-up work is wrapped so an unexpected error is logged rather than closing the app.

## Running the project

1. Install Visual Studio with the **.NET MAUI** workload and the **.NET 10 SDK**.
2. Open `WeatherStation.slnx`.
3. Choose **Windows Machine** or an **Android Emulator** and press F5.

An internet connection is needed for the first forecast of each location; after that, saved copies work offline.

## Testing

Tested on:

- Windows: [fill in, e.g. Windows 11, window sizes from phone-narrow to full screen]
- Android: [fill in, e.g. Pixel 7 emulator, API level 35, plus largest system font size]

Checked: all pages and navigation, both unit settings, light/dark/system themes, offline use with saved forecasts, damaged and missing JSON files, cancelled and invalid photo choices, and narrow and wide window sizes.

## Known limitations

- 12 fixed locations (no GPS or location search).
- Forecasts cover 7 days, so planned activities further ahead show "no forecast yet".
- The photo feature is a single profile photo, not one per location.
- Tested on Windows and Android only.

---

## Author
**Maksym Zhelezniakov** - https://github.com/Max-Engineer