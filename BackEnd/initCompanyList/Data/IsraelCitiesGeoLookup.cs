namespace InitCompanyList.Data;

/// <summary>
/// Static lookup of normalized Israeli high-tech hub city names to their geographic coordinates.
/// The AI enrichment step is restricted to only return cities from this dictionary's keys,
/// which are then mapped to coordinates for the final <c>CompanyLocation</c> output.
/// </summary>
public static class IsraelCitiesGeoLookup
{
    public static readonly IReadOnlyDictionary<string, (double Lat, double Lng)> Cities =
        new Dictionary<string, (double Lat, double Lng)>(StringComparer.OrdinalIgnoreCase)
        {
            ["Tel Aviv"] = (32.0853, 34.7818),
            ["Herzliya"] = (32.1624, 34.8447),
            ["Petah Tikva"] = (32.0840, 34.8878),
            ["Ramat Gan"] = (32.0684, 34.8248),
            ["Ra'anana"] = (32.1848, 34.8713),
            ["Kfar Saba"] = (32.1782, 34.9076),
            ["Hod HaSharon"] = (32.1500, 34.8833),
            ["Bnei Brak"] = (32.0849, 34.8352),
            ["Givatayim"] = (32.0722, 34.8125),
            ["Holon"] = (32.0158, 34.7874),
            ["Rishon LeZion"] = (31.9730, 34.7925),
            ["Rehovot"] = (31.8928, 34.8113),
            ["Ness Ziona"] = (31.9293, 34.7987),
            ["Modi'in"] = (31.8903, 35.0104),
            ["Lod"] = (31.9514, 34.8953),
            ["Airport City"] = (31.9961, 34.9189),
            ["Netanya"] = (32.3215, 34.8532),
            ["Caesarea"] = (32.5189, 34.9045),
            ["Yokneam"] = (32.6594, 35.1100),
            ["Haifa"] = (32.7940, 34.9896),
            ["Karmiel"] = (32.9199, 35.3050),
            ["Migdal HaEmek"] = (32.6764, 35.2406),
            ["Nazareth"] = (32.6996, 35.3035),
            ["Jerusalem"] = (31.7683, 35.2137),
            ["Beit Shemesh"] = (31.7470, 34.9881),
            ["Ashdod"] = (31.8044, 34.6553),
            ["Ashkelon"] = (31.6688, 34.5743),
            ["Beer Sheva"] = (31.2530, 34.7915),
            ["Omer"] = (31.2647, 34.8475),
            ["Sderot"] = (31.5250, 34.5969),
            ["Kiryat Gat"] = (31.6111, 34.7642),
            ["Eilat"] = (29.5577, 34.9519)
        };
}
