using System.Globalization;

namespace Backend;

public record CityMap(Graph<string> Graph, int StreetCount, int OneWayCount);

public static class CityFile
{
    public static CityMap Load(string path)
    {
        if (!File.Exists(path))
            throw new ValidationException($"No se encontró el archivo del mapa: {path}");

        var errors = new List<string>();
        var graph = new Graph<string>();
        var streets = new HashSet<(string, string)>();
        int oneWayCount = 0;

        var lines = File.ReadAllLines(path);
        for (int i = 0; i < lines.Length; i++)
        {
            int lineNumber = i + 1;
            var line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            var fields = line.Split(',', StringSplitOptions.TrimEntries);
            if (fields.Length != 4)
            {
                errors.Add($"{path}, línea {lineNumber}: se esperaban 4 campos (desde,hasta,distancia,sentido) y hay {fields.Length}.");
                continue;
            }

            var (from, to, distanceText, direction) = (fields[0], fields[1], fields[2], fields[3]);

            if (from.Length == 0 || to.Length == 0)
            {
                errors.Add($"{path}, línea {lineNumber}: el nombre de una ubicación está vacío.");
                continue;
            }

            if (from == to)
            {
                errors.Add($"{path}, línea {lineNumber}: la calle va de {from} a sí misma.");
                continue;
            }

            if (!int.TryParse(distanceText, NumberStyles.None, CultureInfo.InvariantCulture, out int distance) || distance <= 0)
            {
                errors.Add($"{path}, línea {lineNumber}: la distancia '{distanceText}' no es un número positivo.");
                continue;
            }

            bool twoWay = direction.Equals("TwoWay", StringComparison.OrdinalIgnoreCase);
            bool oneWay = direction.Equals("OneWay", StringComparison.OrdinalIgnoreCase);
            if (!twoWay && !oneWay)
            {
                errors.Add($"{path}, línea {lineNumber}: el sentido '{direction}' no es TwoWay ni OneWay.");
                continue;
            }

            var key = string.CompareOrdinal(from, to) < 0 ? (from, to) : (to, from);
            if (!streets.Add(key))
            {
                errors.Add($"{path}, línea {lineNumber}: la calle entre {from} y {to} aparece repetida.");
                continue;
            }

            graph.AddEdge(from, to, distance);
            if (twoWay)
                graph.AddEdge(to, from, distance);
            else
                oneWayCount++;
        }

        if (errors.Count > 0)
            throw new ValidationException(errors);

        return new CityMap(graph, streets.Count, oneWayCount);
    }
}
