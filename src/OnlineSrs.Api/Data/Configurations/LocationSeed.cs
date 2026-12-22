namespace OnlineSrs.Api.Data.Configurations;

/// <summary>
/// Representative regions and zones. Deliverable 2 says the full list comes from the official
/// list of the country, so more rows can be added later with a new migration. Ids are fixed
/// and must not be reordered, because existing databases refer to them.
/// </summary>
internal static class LocationSeed
{
    private static readonly (byte Id, string Name, string[] Zones)[] Data =
    [
        (1, "Addis Ababa", ["Arada", "Bole", "Kirkos", "Yeka", "Lideta"]),
        (2, "Afar", ["Awsi (Zone 1)", "Kilbati (Zone 2)", "Gabi (Zone 3)"]),
        (3, "Amhara", ["North Gondar", "South Gondar", "West Gojjam", "East Gojjam", "North Wollo", "South Wollo", "North Shewa"]),
        (4, "Benishangul-Gumuz", ["Assosa", "Kamashi", "Metekel"]),
        (5, "Central Ethiopia", ["Gurage", "Hadiya", "Kembata Tembaro", "Silte"]),
        (6, "Dire Dawa", ["Dire Dawa Urban", "Dire Dawa Rural"]),
        (7, "Gambela", ["Agnuak", "Majang", "Nuer"]),
        (8, "Harari", ["Harar", "Harari Rural"]),
        (9, "Oromia", ["East Hararghe", "West Hararghe", "Arsi", "Bale", "East Shewa", "West Shewa", "North Shewa", "Jimma", "Illubabor", "East Wollega", "West Wollega", "Borena", "Guji"]),
        (10, "Sidama", ["Hawassa", "Sidama"]),
        (11, "Somali", ["Sitti", "Fafan", "Jarar", "Nogob", "Shabelle", "Korahe"]),
        (12, "South Ethiopia", ["Gamo", "Gofa", "Wolayita", "Konso", "South Omo", "Gedeo"]),
        (13, "South West Ethiopia Peoples", ["Kaffa", "Sheka", "Bench Sheko", "West Omo", "Dawro"]),
        (14, "Tigray", ["Central", "Eastern", "North Western", "Southern", "South Eastern", "Western", "Mekelle"]),
    ];

    public static IEnumerable<(byte Id, string Name)> Regions => Data.Select(r => (r.Id, r.Name));

    public static IEnumerable<(short Id, byte RegionId, string Name)> Zones
    {
        get
        {
            short id = 0;
            foreach (var region in Data)
            {
                foreach (var zone in region.Zones)
                {
                    yield return (++id, region.Id, zone);
                }
            }
        }
    }
}
