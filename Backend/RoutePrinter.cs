using System.Text;

namespace Backend;

public static class RoutePrinter
{
     private readonly record struct Group(string Location, List<Stop> Stops);

    public static string Build(RoutePlanner planner, List<Stop> route, CityMap city, int packageCount, string start)
    {
        var output = new StringBuilder();
        output.AppendLine($"Posición inicial: {start}");
        output.AppendLine($"Paquetes: {packageCount} Ubicaciones: {city.Graph.VertexCount} Calles: {city.StreetCount} ({city.OneWayCount} de un solo sentido)");
        output.AppendLine();

        long total = 0;
        string current = start;
        int number = 1;

        foreach (var group in GroupByLocation(route))
        {
            string actions = DescribeActions(group.Stops);

            if (group.Location == current)
            {
                output.AppendLine($"{number}. En {current}: {actions}.");
            }
            else
            {
                var path = planner.PathBetween(current, group.Location);
                int meters = planner.DistanceBetween(current, group.Location);
                total += meters;

                output.AppendLine($"{number}. Ir de {current} a {group.Location} ({meters} m): {actions}.");
                output.AppendLine($"   Camino: {string.Join(" -> ", path)}");
                current = group.Location;
            }

            number++;
        }

        output.AppendLine();
        output.AppendLine("Todos los paquetes fueron recogidos y entregados.");
        output.AppendLine($"Recorrido total: {total / 1000.0:F2} km");
        return output.ToString();
    }

    private static List<Group> GroupByLocation(List<Stop> route)
    {
        var groups = new List<Group>();
        foreach (var stop in route)
        {
            if (groups.Count > 0 && groups[^1].Location == stop.Location)
                groups[^1].Stops.Add(stop);
            else
                groups.Add(new Group(stop.Location, new List<Stop> { stop }));
        }
        return groups;
    }

    private static string DescribeActions(List<Stop> stops)
    {
        var deliveries = stops.Where(s => s.Kind == StopKind.Delivery).Select(s => s.PackageId).Order().ToList();
        var pickups = stops.Where(s => s.Kind == StopKind.Pickup).Select(s => s.PackageId).Order().ToList();

        var parts = new List<string>();
        if (deliveries.Count > 0) parts.Add($"entregar {Packages(deliveries)}");
        if (pickups.Count > 0) parts.Add($"recoger {Packages(pickups)}");
        return string.Join(" y ", parts);
    }

    private static string Packages(List<int> ids)
    {
        if (ids.Count == 1)
            return $"paquete {ids[0]}";

        var head = string.Join(", ", ids.Take(ids.Count - 1));
        return $"paquetes {head} y {ids[^1]}";
    }
}
