using System.Globalization;

namespace Backend;

public static class PackageFile
{
    public static List<Package> Load(string path, Graph<string> city)
    {
        if (!File.Exists(path))
            throw new ValidationException($"No se encontró el archivo de paquetes: {path}");

        var errors = new List<string>();
        var pickups = new Dictionary<int, string>();
        var deliveries = new Dictionary<int, string>();

        var lines = File.ReadAllLines(path);
        for (int i = 0; i < lines.Length; i++)
        {
            int lineNumber = i + 1;
            var line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            var fields = line.Split(',', StringSplitOptions.TrimEntries);
            if (fields.Length != 3)
            {
                errors.Add($"{path}, línea {lineNumber}: se esperaban 3 campos (ubicación,acción,paquete) y hay {fields.Length}.");
                continue;
            }

            var (location, action, idText) = (fields[0], fields[1], fields[2]);
            bool lineIsValid = true;

            if (!city.ContainsVertex(location))
            {
                errors.Add($"{path}, línea {lineNumber}: la ubicación '{location}' no existe en el mapa.");
                lineIsValid = false;
            }

            bool isPickup = action.Equals("Pickup", StringComparison.OrdinalIgnoreCase);
            bool isDelivery = action.Equals("Delivery", StringComparison.OrdinalIgnoreCase);
            if (!isPickup && !isDelivery)
            {
                errors.Add($"{path}, línea {lineNumber}: la acción '{action}' no es Pickup ni Delivery.");
                lineIsValid = false;
            }

            if (!int.TryParse(idText, NumberStyles.None, CultureInfo.InvariantCulture, out int id) || id <= 0)
            {
                errors.Add($"{path}, línea {lineNumber}: el número de paquete '{idText}' no es un entero mayor que 0.");
                lineIsValid = false;
            }

            if (!lineIsValid)
                continue;

            var target = isPickup ? pickups : deliveries;
            if (!target.TryAdd(id, location))
                errors.Add($"{path}, línea {lineNumber}: el paquete {id} tiene dos {(isPickup ? "recogidas" : "entregas")}.");
        }

        foreach (var id in pickups.Keys.Union(deliveries.Keys).Order())
        {
            if (!pickups.ContainsKey(id))
                errors.Add($"{path}: al paquete {id} le falta la recogida.");
            if (!deliveries.ContainsKey(id))
                errors.Add($"{path}: al paquete {id} le falta la entrega.");
        }

        if (errors.Count == 0 && pickups.Count == 0)
            errors.Add($"{path}: no hay tareas.");

        if (errors.Count > 0)
            throw new ValidationException(errors);

        return pickups.Keys.Order()
            .Select(id => new Package(id, pickups[id], deliveries[id]))
            .ToList();
    }
}
