using System.Collections.Concurrent;
using System.Globalization;
using DeskBox.Helpers;
using DeskBox.Models;

namespace DeskBox.Services;

public sealed record CustomWidgetWeatherSnapshot
{
    public static CustomWidgetWeatherSnapshot Empty { get; } = new();

    public bool HasData { get; init; }
    public string City { get; init; } = string.Empty;
    public double Temperature { get; init; }
    public double ApparentTemperature { get; init; }
    public double HighTemperature { get; init; }
    public double LowTemperature { get; init; }
    public double Humidity { get; init; }
    public double WindSpeedKmh { get; init; }
    public double PrecipitationProbability { get; init; }
    public double UvIndex { get; init; }
    public int WeatherCode { get; init; }
    public bool IsDay { get; init; } = true;
    public string Sunrise { get; init; } = string.Empty;
    public string Sunset { get; init; } = string.Empty;
    public string UpdatedAtText { get; init; } = string.Empty;
    public string Status { get; init; } = "idle";
    public string? ErrorMessage { get; init; }
    public IReadOnlyList<CustomWidgetRecord> ForecastRecords { get; init; } = [];

    public string ResolveToken(string path, string? cultureName = null)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        string c = string.IsNullOrWhiteSpace(cultureName)
            ? LocalizationService.ResolveAmbientCultureName()
            : cultureName;

        if (!HasData)
        {
            return path.Trim() switch
            {
                "status" => Status,
                "error" => ErrorMessage ?? string.Empty,
                "city" or "location" => string.IsNullOrWhiteSpace(City)
                    ? LocalizationService.TranslateForCulture(c, "CustomWidget.Weather.Locating")
                    : City,
                "icon" or "emoji" => "⛅",
                "glyph" => "\uE753",
                _ => "--"
            };
        }

        string tempInt = Math.Round(Temperature).ToString("0", CultureInfo.InvariantCulture);
        string feelsInt = Math.Round(ApparentTemperature).ToString("0", CultureInfo.InvariantCulture);
        string highInt = Math.Round(HighTemperature).ToString("0", CultureInfo.InvariantCulture);
        string lowInt = Math.Round(LowTemperature).ToString("0", CultureInfo.InvariantCulture);
        string condText = CustomWidgetWeatherSource.FormatWmoCondition(WeatherCode, IsDay, c);

        return path.Trim() switch
        {
            "city" or "location" or "name" => City,
            "temp" or "temperature" => tempInt,
            "tempExact" => Temperature.ToString("0.0", CultureInfo.InvariantCulture),
            "tempText" => $"{tempInt}°C",
            "feelsLike" or "apparentTemp" => feelsInt,
            "feelsLikeText" => $"{feelsInt}°C",
            "high" or "maxTemp" or "tempMax" => highInt,
            "low" or "minTemp" or "tempMin" => lowInt,
            "range" or "rangeText" => $"{lowInt}° ~ {highInt}°",
            "condition" or "summary" or "weather" or "weatherText" or "desc" => condText,
            "icon" or "emoji" => CustomWidgetWeatherSource.ResolveWeatherEmoji(WeatherCode, IsDay),
            "glyph" => CustomWidgetWeatherSource.ResolveWeatherGlyph(WeatherCode, IsDay),
            "humidity" => string.Create(CultureInfo.InvariantCulture, $"{Math.Round(Humidity):0}%"),
            "humidityValue" => Math.Round(Humidity).ToString("0", CultureInfo.InvariantCulture),
            "wind" or "windText" => string.Create(CultureInfo.InvariantCulture, $"{WindSpeedKmh:0.#} km/h"),
            "windSpeed" => WindSpeedKmh.ToString("0.#", CultureInfo.InvariantCulture),
            "precip" or "precipProb" or "rainProb" => string.Create(CultureInfo.InvariantCulture, $"{Math.Round(PrecipitationProbability):0}%"),
            "uv" or "uvIndex" => UvIndex.ToString("0.#", CultureInfo.InvariantCulture),
            "sunrise" => Sunrise,
            "sunset" => Sunset,
            "updatedAt" => UpdatedAtText,
            "status" => Status,
            "error" => ErrorMessage ?? string.Empty,
            _ => string.Empty
        };
    }
}

/// <summary>
/// Weather capability for custom widgets. Weather retrieval was removed from
/// this fork, so the source is kept as a compile-time shim that always reports
/// an unavailable snapshot and never performs any network or geolocation work.
/// </summary>
public sealed class CustomWidgetWeatherSource
{
    public static CustomWidgetWeatherSource Shared { get; } = new();

    public CustomWidgetWeatherSource()
    {
    }

    public Task<CustomWidgetWeatherSnapshot> FetchSnapshotAsync(
        string? requestedCity,
        string? cultureName = null,
        bool forceRefresh = false,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string culture = string.IsNullOrWhiteSpace(cultureName)
            ? LocalizationService.ResolveAmbientCultureName()
            : cultureName;

        return Task.FromResult(new CustomWidgetWeatherSnapshot
        {
            HasData = false,
            City = requestedCity?.Trim() ?? string.Empty,
            Status = "error",
            ErrorMessage = LocalizationService.TranslateForCulture(
                culture,
                "CustomWidget.Weather.Unavailable")
        });
    }

    public static string ResolveWeatherEmoji(int wmoCode, bool isDay) => wmoCode switch
    {
        0 => isDay ? "☀️" : "🌙",
        1 or 2 => isDay ? "⛅" : "☁️",
        3 => "☁️",
        45 or 48 => "🌫️",
        51 or 53 or 55 or 56 or 57 => "🌦️",
        61 or 63 or 65 or 66 or 67 or 80 or 81 or 82 => "🌧️",
        71 or 73 or 75 or 77 or 85 or 86 => "❄️",
        95 or 96 or 99 => "⛈️",
        _ => "⛅"
    };

    public static string ResolveWeatherGlyph(int wmoCode, bool isDay) =>
        ResolveWeatherGlyph(wmoCode, isDay, WindowsCompatibilityService.IsWindows11OrLater);

    public static string ResolveWeatherGlyph(int wmoCode, bool isDay, bool isWindows11OrLater) => wmoCode switch
    {
        0 => isDay ? "\uE706" : "\uE708",
        1 or 2 or 3 => "\uE753",
        _ => "\uE753"
    };

    private static readonly int[] KnownWmoCodes =
    [
        0, 1, 2, 3, 45, 48, 51, 53, 55, 56, 57, 61, 63, 65, 66, 67,
        71, 73, 75, 77, 80, 81, 82, 85, 86, 95, 96, 99
    ];

    public static string FormatWmoCondition(int wmoCode, bool isDay, string? cultureName)
    {
        // Reuses the Weather.Condition.{code} catalog shared with the glance
        // weather widget (all 13 locales, pinned by WeatherCodeMapperLocalizationTests).
        if (!KnownWmoCodes.Contains(wmoCode))
        {
            return LocalizationService.TranslateForCulture(cultureName, "Weather.Condition.2");
        }

        if (wmoCode == 0 && !isDay)
        {
            return LocalizationService.TranslateForCulture(cultureName, "Weather.Condition.0.Night");
        }

        return LocalizationService.TranslateForCulture(cultureName, $"Weather.Condition.{wmoCode}");
    }
}
