namespace RehabCenter.API.Services;

/// <summary>
/// Сервис для работы с картами (Google Maps и Яндекс.Карты)
/// </summary>
public interface IMapsService
{
    Task<RouteInfo?> CalculateRouteAsync(double originLat, double originLon, double destLat, double destLon, string provider = "yandex");
    Task<RouteInfo?> CalculateRouteWithWaypointsAsync(double originLat, double originLon, List<(double lat, double lon)> waypoints, string provider = "yandex");
    Task<GeocodingResult?> GeocodeAsync(string address, string provider = "yandex");
    Task<string?> ReverseGeocodeAsync(double lat, double lon, string provider = "yandex");
}

public class MapsService : IMapsService
{
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;
    private readonly ILogger<MapsService> _logger;

    public MapsService(
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        ILogger<MapsService> logger)
    {
        _configuration = configuration;
        _httpClient = httpClientFactory.CreateClient();
        _logger = logger;
    }

    /// <summary>
    /// Рассчитывает маршрут между двумя точками
    /// </summary>
    public async Task<RouteInfo?> CalculateRouteAsync(double originLat, double originLon, double destLat, double destLon, string provider = "yandex")
    {
        if (provider.ToLower() == "yandex")
        {
            return await CalculateYandexRouteAsync(originLat, originLon, destLat, destLon);
        }
        else if (provider.ToLower() == "google")
        {
            return await CalculateGoogleRouteAsync(originLat, originLon, destLat, destLon);
        }

        throw new ArgumentException($"Неподдерживаемый провайдер карт: {provider}");
    }

    /// <summary>
    /// Рассчитывает маршрут с промежуточными точками
    /// </summary>
    public async Task<RouteInfo?> CalculateRouteWithWaypointsAsync(double originLat, double originLon, List<(double lat, double lon)> waypoints, string provider = "yandex")
    {
        if (provider.ToLower() == "yandex")
        {
            return await CalculateYandexRouteWithWaypointsAsync(originLat, originLon, waypoints);
        }
        else if (provider.ToLower() == "google")
        {
            return await CalculateGoogleRouteWithWaypointsAsync(originLat, originLon, waypoints);
        }

        throw new ArgumentException($"Неподдерживаемый провайдер карт: {provider}");
    }

    /// <summary>
    /// Геокодирование: адрес -> координаты
    /// </summary>
    public async Task<GeocodingResult?> GeocodeAsync(string address, string provider = "yandex")
    {
        if (provider.ToLower() == "yandex")
        {
            return await YandexGeocodeAsync(address);
        }
        else if (provider.ToLower() == "google")
        {
            return await GoogleGeocodeAsync(address);
        }

        throw new ArgumentException($"Неподдерживаемый провайдер карт: {provider}");
    }

    /// <summary>
    /// Обратное геокодирование: координаты -> адрес
    /// </summary>
    public async Task<string?> ReverseGeocodeAsync(double lat, double lon, string provider = "yandex")
    {
        if (provider.ToLower() == "yandex")
        {
            return await YandexReverseGeocodeAsync(lat, lon);
        }
        else if (provider.ToLower() == "google")
        {
            return await GoogleReverseGeocodeAsync(lat, lon);
        }

        throw new ArgumentException($"Неподдерживаемый провайдер карт: {provider}");
    }

    #region Yandex Maps

    private async Task<RouteInfo?> CalculateYandexRouteAsync(double originLat, double originLon, double destLat, double destLon)
    {
        var apiKey = _configuration["Maps:YandexApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogWarning("Yandex Maps API key not configured");
            return null;
        }

        try
        {
            var url = $"https://api.routing.yandex.net/v2/route" +
                $"?apikey={apiKey}" +
                $"&waypoints={originLat},{originLon}|{destLat},{destLon}";

            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError($"Yandex routing API error: {response.StatusCode}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var routeData = System.Text.Json.JsonSerializer.Deserialize<YandexRouteResponse>(json);

            if (routeData?.Route?.Metadata?.RouteDistance != null && routeData.Route.Metadata.RouteTime != null)
            {
                return new RouteInfo
                {
                    DistanceMeters = routeData.Route.Metadata.RouteDistance.Value,
                    DurationSeconds = (int)routeData.Route.Metadata.RouteTime.Value.TotalSeconds,
                    Polyline = routeData.Route.Geometry?.Coordinates?.Select(c => new RoutePoint { Lat = c[1], Lon = c[0] }).ToList()
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Yandex routing API");
        }

        return null;
    }

    private async Task<RouteInfo?> CalculateYandexRouteWithWaypointsAsync(double originLat, double originLon, List<(double lat, double lon)> waypoints)
    {
        var apiKey = _configuration["Maps:YandexApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogWarning("Yandex Maps API key not configured");
            return null;
        }

        try
        {
            var allPoints = new List<(double lat, double lon)> { (originLat, originLon) };
            allPoints.AddRange(waypoints);

            var waypointsStr = string.Join("|", allPoints.Select(p => $"{p.lat},{p.lon}"));
            var url = $"https://api.routing.yandex.net/v2/route" +
                $"?apikey={apiKey}" +
                $"&waypoints={waypointsStr}";

            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError($"Yandex routing API error: {response.StatusCode}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var routeData = System.Text.Json.JsonSerializer.Deserialize<YandexRouteResponse>(json);

            if (routeData?.Route?.Metadata?.RouteDistance != null && routeData.Route.Metadata.RouteTime != null)
            {
                return new RouteInfo
                {
                    DistanceMeters = routeData.Route.Metadata.RouteDistance.Value,
                    DurationSeconds = (int)routeData.Route.Metadata.RouteTime.Value.TotalSeconds,
                    Polyline = routeData.Route.Geometry?.Coordinates?.Select(c => new RoutePoint { Lat = c[1], Lon = c[0] }).ToList()
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Yandex routing API with waypoints");
        }

        return null;
    }

    private async Task<GeocodingResult?> YandexGeocodeAsync(string address)
    {
        var apiKey = _configuration["Maps:YandexApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogWarning("Yandex Maps API key not configured");
            return null;
        }

        try
        {
            var url = $"https://geocode-maps.yandex.ru/1.x/?apikey={apiKey}&geocode={Uri.EscapeDataString(address)}&format=json";

            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            var geocodeData = System.Text.Json.JsonSerializer.Deserialize<YandexGeocodeResponse>(json);

            var feature = geocodeData?.Response?.GeoObjectCollection?.FeatureMember?.FirstOrDefault();
            if (feature?.GeoObject?.Point?.Pos != null)
            {
                var coords = feature.GeoObject.Point.Pos.Split(' ');
                if (coords.Length == 2 && double.TryParse(coords[1], out var lat) && double.TryParse(coords[0], out var lon))
                {
                    return new GeocodingResult
                    {
                        Latitude = lat,
                        Longitude = lon,
                        FormattedAddress = feature.GeoObject.MetaDataProperty?.GeocoderMetaData?.Text
                    };
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Yandex geocoding API");
        }

        return null;
    }

    private async Task<string?> YandexReverseGeocodeAsync(double lat, double lon)
    {
        var apiKey = _configuration["Maps:YandexApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogWarning("Yandex Maps API key not configured");
            return null;
        }

        try
        {
            var url = $"https://geocode-maps.yandex.ru/1.x/?apikey={apiKey}&geocode={lon},{lat}&format=json";

            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            var geocodeData = System.Text.Json.JsonSerializer.Deserialize<YandexGeocodeResponse>(json);

            var feature = geocodeData?.Response?.GeoObjectCollection?.FeatureMember?.FirstOrDefault();
            return feature?.GeoObject?.MetaDataProperty?.GeocoderMetaData?.Text;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Yandex reverse geocoding API");
        }

        return null;
    }

    #endregion

    #region Google Maps

    private async Task<RouteInfo?> CalculateGoogleRouteAsync(double originLat, double originLon, double destLat, double destLon)
    {
        var apiKey = _configuration["Maps:GoogleApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogWarning("Google Maps API key not configured");
            return null;
        }

        try
        {
            var url = $"https://maps.googleapis.com/maps/api/directions/json" +
                $"?origin={originLat},{originLon}" +
                $"&destination={destLat},{destLon}" +
                $"&key={apiKey}";

            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError($"Google Directions API error: {response.StatusCode}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var routeData = System.Text.Json.JsonSerializer.Deserialize<GoogleDirectionsResponse>(json);

            var route = routeData?.Routes?.FirstOrDefault();
            var leg = route?.Legs?.FirstOrDefault();

            if (leg != null)
            {
                return new RouteInfo
                {
                    DistanceMeters = leg.Distance?.Value ?? 0,
                    DurationSeconds = leg.Duration?.Value ?? 0,
                    Polyline = DecodePolyline(route?.OverviewPolyline?.Points ?? "")
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Google Directions API");
        }

        return null;
    }

    private async Task<RouteInfo?> CalculateGoogleRouteWithWaypointsAsync(double originLat, double originLon, List<(double lat, double lon)> waypoints)
    {
        var apiKey = _configuration["Maps:GoogleApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogWarning("Google Maps API key not configured");
            return null;
        }

        try
        {
            var waypointsStr = string.Join("|", waypoints.Select(w => $"{w.lat},{w.lon}"));
            var url = $"https://maps.googleapis.com/maps/api/directions/json" +
                $"?origin={originLat},{originLon}" +
                $"&destination={waypoints.Last().lat},{waypoints.Last().lon}" +
                $"&waypoints={waypointsStr}" +
                $"&key={apiKey}";

            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError($"Google Directions API error: {response.StatusCode}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var routeData = System.Text.Json.JsonSerializer.Deserialize<GoogleDirectionsResponse>(json);

            var route = routeData?.Routes?.FirstOrDefault();
            var totalDistance = route?.Legs?.Sum(l => l.Distance?.Value ?? 0) ?? 0;
            var totalDuration = route?.Legs?.Sum(l => l.Duration?.Value ?? 0) ?? 0;

            return new RouteInfo
            {
                DistanceMeters = totalDistance,
                DurationSeconds = totalDuration,
                Polyline = DecodePolyline(route?.OverviewPolyline?.Points ?? "")
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Google Directions API with waypoints");
        }

        return null;
    }

    private async Task<GeocodingResult?> GoogleGeocodeAsync(string address)
    {
        var apiKey = _configuration["Maps:GoogleApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogWarning("Google Maps API key not configured");
            return null;
        }

        try
        {
            var url = $"https://maps.googleapis.com/maps/api/geocode/json?address={Uri.EscapeDataString(address)}&key={apiKey}";

            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            var geocodeData = System.Text.Json.JsonSerializer.Deserialize<GoogleGeocodeResponse>(json);

            var result = geocodeData?.Results?.FirstOrDefault();
            if (result?.Geometry?.Location != null)
            {
                return new GeocodingResult
                {
                    Latitude = result.Geometry.Location.Lat,
                    Longitude = result.Geometry.Location.Lng,
                    FormattedAddress = result.FormattedAddress
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Google geocoding API");
        }

        return null;
    }

    private async Task<string?> GoogleReverseGeocodeAsync(double lat, double lon)
    {
        var apiKey = _configuration["Maps:GoogleApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogWarning("Google Maps API key not configured");
            return null;
        }

        try
        {
            var url = $"https://maps.googleapis.com/maps/api/geocode/json?latlng={lat},{lon}&key={apiKey}";

            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            var geocodeData = System.Text.Json.JsonSerializer.Deserialize<GoogleGeocodeResponse>(json);

            return geocodeData?.Results?.FirstOrDefault()?.FormattedAddress;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Google reverse geocoding API");
        }

        return null;
    }

    private List<RoutePoint> DecodePolyline(string encoded)
    {
        var poly = new List<RoutePoint>();
        if (string.IsNullOrEmpty(encoded))
            return poly;

        int index = 0;
        int lat = 0;
        int lng = 0;

        while (index < encoded.Length)
        {
            int b, shift = 0, result = 0;
            do
            {
                b = encoded[index++] - 63;
                result |= (b & 0x1f) << shift;
                shift += 5;
            } while (b >= 0x20);
            int dlat = ((result & 1) != 0) ? ~(result >> 1) : (result >> 1);
            lat += dlat;

            shift = 0;
            result = 0;
            do
            {
                b = encoded[index++] - 63;
                result |= (b & 0x1f) << shift;
                shift += 5;
            } while (b >= 0x20);
            int dlng = ((result & 1) != 0) ? ~(result >> 1) : (result >> 1);
            lng += dlng;

            poly.Add(new RoutePoint
            {
                Lat = lat / 1E5,
                Lon = lng / 1E5
            });
        }

        return poly;
    }

    #endregion
}

#region DTOs

public class RouteInfo
{
    public double DistanceMeters { get; set; }
    public double DistanceKm => DistanceMeters / 1000;
    public int DurationSeconds { get; set; }
    public int DurationMinutes => DurationSeconds / 60;
    public List<RoutePoint>? Polyline { get; set; }
}

public class RoutePoint
{
    public double Lat { get; set; }
    public double Lon { get; set; }
}

public class GeocodingResult
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? FormattedAddress { get; set; }
}

#endregion

#region Yandex API Response Models

internal class YandexRouteResponse
{
    [System.Text.Json.Serialization.JsonPropertyName("route")]
    public YandexRoute? Route { get; set; }
}

internal class YandexRoute
{
    [System.Text.Json.Serialization.JsonPropertyName("metadata")]
    public YandexRouteMetadata? Metadata { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("geometry")]
    public YandexRouteGeometry? Geometry { get; set; }
}

internal class YandexRouteMetadata
{
    [System.Text.Json.Serialization.JsonPropertyName("distance")]
    public double? RouteDistance { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("duration")]
    public TimeSpan? RouteTime { get; set; }
}

internal class YandexRouteGeometry
{
    [System.Text.Json.Serialization.JsonPropertyName("coordinates")]
    public double[][]? Coordinates { get; set; }
}

internal class YandexGeocodeResponse
{
    [System.Text.Json.Serialization.JsonPropertyName("response")]
    public YandexGeocodeResponseData? Response { get; set; }
}

internal class YandexGeocodeResponseData
{
    [System.Text.Json.Serialization.JsonPropertyName("GeoObjectCollection")]
    public YandexGeoObjectCollection? GeoObjectCollection { get; set; }
}

internal class YandexGeoObjectCollection
{
    [System.Text.Json.Serialization.JsonPropertyName("featureMember")]
    public List<YandexFeatureMember>? FeatureMember { get; set; }
}

internal class YandexFeatureMember
{
    [System.Text.Json.Serialization.JsonPropertyName("GeoObject")]
    public YandexGeoObject? GeoObject { get; set; }
}

internal class YandexGeoObject
{
    [System.Text.Json.Serialization.JsonPropertyName("Point")]
    public YandexPoint? Point { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("metaDataProperty")]
    public YandexMetaDataProperty? MetaDataProperty { get; set; }
}

internal class YandexPoint
{
    [System.Text.Json.Serialization.JsonPropertyName("pos")]
    public string? Pos { get; set; }
}

internal class YandexMetaDataProperty
{
    [System.Text.Json.Serialization.JsonPropertyName("GeocoderMetaData")]
    public YandexGeocoderMetaData? GeocoderMetaData { get; set; }
}

internal class YandexGeocoderMetaData
{
    [System.Text.Json.Serialization.JsonPropertyName("text")]
    public string? Text { get; set; }
}

#endregion

#region Google API Response Models

internal class GoogleDirectionsResponse
{
    [System.Text.Json.Serialization.JsonPropertyName("routes")]
    public List<GoogleRoute>? Routes { get; set; }
}

internal class GoogleRoute
{
    [System.Text.Json.Serialization.JsonPropertyName("legs")]
    public List<GoogleLeg>? Legs { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("overview_polyline")]
    public GooglePolyline? OverviewPolyline { get; set; }
}

internal class GoogleLeg
{
    [System.Text.Json.Serialization.JsonPropertyName("distance")]
    public GoogleValue? Distance { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("duration")]
    public GoogleValue? Duration { get; set; }
}

internal class GoogleValue
{
    [System.Text.Json.Serialization.JsonPropertyName("value")]
    public int Value { get; set; }
}

internal class GooglePolyline
{
    [System.Text.Json.Serialization.JsonPropertyName("points")]
    public string? Points { get; set; }
}

internal class GoogleGeocodeResponse
{
    [System.Text.Json.Serialization.JsonPropertyName("results")]
    public List<GoogleGeocodeResult>? Results { get; set; }
}

internal class GoogleGeocodeResult
{
    [System.Text.Json.Serialization.JsonPropertyName("formatted_address")]
    public string? FormattedAddress { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("geometry")]
    public GoogleGeometry? Geometry { get; set; }
}

internal class GoogleGeometry
{
    [System.Text.Json.Serialization.JsonPropertyName("location")]
    public GoogleLocation? Location { get; set; }
}

internal class GoogleLocation
{
    [System.Text.Json.Serialization.JsonPropertyName("lat")]
    public double Lat { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("lng")]
    public double Lng { get; set; }
}

#endregion






