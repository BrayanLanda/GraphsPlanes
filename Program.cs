using Backend;

try
{
    string cityPath, packagesPath, start;

    if (args.Length >= 3)
    {
        (cityPath, packagesPath, start) = (args[0], args[1], args[2]);
    }
    else
    {
        Console.Write("Ruta del archivo del mapa: ");
        cityPath = Console.ReadLine()?.Trim() ?? "";
        Console.Write("Ruta del archivo de paquetes: ");
        packagesPath = Console.ReadLine()?.Trim() ?? "";
        Console.Write("Posición inicial: ");
        start = Console.ReadLine()?.Trim() ?? "";
    }

    var city = CityFile.Load(cityPath);
    var packages = PackageFile.Load(packagesPath, city.Graph);
    var planner = new RoutePlanner(city.Graph, packages, start);

    var route = planner.Plan();
    if (!planner.IsValid(route))
        throw new InvalidOperationException("La ruta calculada no es válida.");

    Console.Write(RoutePrinter.Build(planner, route, city, packages.Count, start));
    return 0;
}
catch (ValidationException exception)
{
    Console.WriteLine("Se encontraron errores en los datos:");
    foreach (var error in exception.Errors)
        Console.WriteLine($"  - {error}");
    return 1;
}
