namespace Backend;

public class RoutePlanner
{
    private const int Seed = 12345;
    private const int Restarts = 150;
    private const int PerturbationRounds = 3000;
    private readonly record struct Visit(int Loc, bool IsPickup, int Pkg);

    private readonly IReadOnlyList<Package> _packages;
    private readonly Dictionary<string, int> _index = new();
    private readonly List<string> _names = new();
    private readonly Dictionary<string, Dictionary<string, string>> _previous = new();
    private readonly int[,] _matrix;
    private readonly int _startIndex;
    private readonly int[] _pickupLoc;
    private readonly int[] _deliveryLoc;

    public RoutePlanner(Graph<string> city, IReadOnlyList<Package> packages, string start)
    {
        if (!city.ContainsVertex(start))
            throw new ValidationException($"La posición inicial '{start}' no existe en el mapa.");

        _packages = packages;

        Register(start);
        foreach (var package in packages)
        {
            Register(package.Pickup);
            Register(package.Delivery);
        }

        _startIndex = _index[start];
        _pickupLoc = packages.Select(p => _index[p.Pickup]).ToArray();
        _deliveryLoc = packages.Select(p => _index[p.Delivery]).ToArray();

        int n = _names.Count;
        _matrix = new int[n, n];
        var errors = new List<string>();
        for (int from = 0; from < n; from++)
        {
            var (distance, previous) = ShortestPaths.Dijkstra(city, _names[from]);
            _previous[_names[from]] = previous;

            for (int to = 0; to < n; to++)
            {
                if (distance.TryGetValue(_names[to], out int meters))
                    _matrix[from, to] = meters;
                else
                    errors.Add($"Desde {_names[from]} no se puede llegar a {_names[to]} respetando el sentido de las calles.");
            }
        }

        if (errors.Count > 0)
        {
            const int maxShown = 10;
            if (errors.Count > maxShown)
            {
                int hidden = errors.Count - maxShown;
                errors = errors.Take(maxShown).ToList();
                errors.Add($"... y {hidden} errores más de alcanzabilidad.");
            }
            throw new ValidationException(errors);
        }
    }

    public List<Stop> Plan()
    {
        var random = new Random(Seed);

        var best = NearestNeighbor();
        LocalSearch(best, random);
        int bestCost = Cost(best);

        for (int i = 0; i < Restarts; i++)
        {
            var route = BuildByInsertion(random);
            LocalSearch(route, random);
            int cost = Cost(route);
            if (cost < bestCost)
            {
                best = route;
                bestCost = cost;
            }
        }

        var current = new List<Visit>(best);
        int currentCost = bestCost;
        for (int i = 0; i < PerturbationRounds; i++)
        {
            var candidate = new List<Visit>(current);
            Perturb(candidate, random);
            LocalSearch(candidate, random);
            int cost = Cost(candidate);
            if (cost <= currentCost)
            {
                current = candidate;
                currentCost = cost;
                if (cost < bestCost)
                {
                    best = candidate;
                    bestCost = cost;
                }
            }
        }

        return best.Select(v => new Stop(
            _names[v.Loc],
            v.IsPickup ? StopKind.Pickup : StopKind.Delivery,
            _packages[v.Pkg].Id)).ToList();
    }

    public double TotalDistance(List<Stop> route)
    {
        int current = _startIndex;
        long total = 0;
        foreach (var stop in route)
        {
            int next = _index[stop.Location];
            total += _matrix[current, next];
            current = next;
        }
        return total;
    }

    public bool IsValid(List<Stop> route)
    {
        if (route.Count != _packages.Count * 2)
            return false;

        var pickedUp = new HashSet<int>();
        var delivered = new HashSet<int>();

        foreach (var stop in route)
        {
            var package = _packages.FirstOrDefault(p => p.Id == stop.PackageId);
            if (package.Id == 0)
                return false;

            if (stop.Kind == StopKind.Pickup)
            {
                if (stop.Location != package.Pickup || !pickedUp.Add(stop.PackageId))
                    return false;
            }
            else
            {
                if (stop.Location != package.Delivery || !pickedUp.Contains(stop.PackageId) || !delivered.Add(stop.PackageId))
                    return false;
            }
        }

        return pickedUp.Count == _packages.Count && delivered.Count == _packages.Count;
    }

    public int DistanceBetween(string from, string to) => _matrix[_index[from], _index[to]];

    public List<string> PathBetween(string from, string to)
        => ShortestPaths.BuildPath(_previous[from], from, to);

    private void Register(string location)
    {
        if (_index.ContainsKey(location))
            return;
        _index[location] = _names.Count;
        _names.Add(location);
    }

    private int D(int from, int to) => _matrix[from, to];

    private int Cost(List<Visit> route)
    {
        int current = _startIndex;
        int total = 0;
        foreach (var visit in route)
        {
            total += D(current, visit.Loc);
            current = visit.Loc;
        }
        return total;
    }

    private List<Visit> NearestNeighbor()
    {
        int count = _packages.Count;
        var pickedUp = new bool[count];
        var delivered = new bool[count];
        var route = new List<Visit>();
        int current = _startIndex;

        for (int step = 0; step < count * 2; step++)
        {
            Visit? best = null;
            int bestDistance = int.MaxValue;

            for (int p = 0; p < count; p++)
            {
                Visit? candidate = null;
                if (!pickedUp[p])
                    candidate = new Visit(_pickupLoc[p], true, p);
                else if (!delivered[p])
                    candidate = new Visit(_deliveryLoc[p], false, p);

                if (candidate is { } c && D(current, c.Loc) < bestDistance)
                {
                    best = c;
                    bestDistance = D(current, c.Loc);
                }
            }

            var chosen = best!.Value;
            if (chosen.IsPickup) pickedUp[chosen.Pkg] = true; else delivered[chosen.Pkg] = true;
            route.Add(chosen);
            current = chosen.Loc;
        }

        return route;
    }

    private List<Visit> BuildByInsertion(Random random)
    {
        var order = Enumerable.Range(0, _packages.Count).ToArray();
        Shuffle(order, random);

        var route = new List<Visit>();
        foreach (int p in order)
        {
            var (_, pickupGap, deliveryGap) = BestInsertion(route, p);
            InsertPackage(route, p, pickupGap, deliveryGap);
        }
        return route;
    }

    private int InsertionDelta(List<Visit> route, int gap, int location)
    {
        int before = gap == 0 ? _startIndex : route[gap - 1].Loc;
        if (gap == route.Count)
            return D(before, location);

        int after = route[gap].Loc;
        return D(before, location) + D(location, after) - D(before, after);
    }

    private (int Delta, int PickupGap, int DeliveryGap) BestInsertion(List<Visit> route, int package)
    {
        int m = route.Count;
        int pickup = _pickupLoc[package];
        int delivery = _deliveryLoc[package];

        var pickupCost = new int[m + 1];
        var deliveryCost = new int[m + 1];
        for (int g = 0; g <= m; g++)
        {
            pickupCost[g] = InsertionDelta(route, g, pickup);
            deliveryCost[g] = InsertionDelta(route, g, delivery);
        }

        int bestDelta = int.MaxValue, bestPickup = 0, bestDelivery = 0;
        for (int i = 0; i <= m; i++)
        {
            for (int j = i; j <= m; j++)
            {
                int delta;
                if (i == j)
                {
                    int before = i == 0 ? _startIndex : route[i - 1].Loc;
                    delta = D(before, pickup) + D(pickup, delivery);
                    if (i < m)
                    {
                        int after = route[i].Loc;
                        delta += D(delivery, after) - D(before, after);
                    }
                }
                else
                {
                    delta = pickupCost[i] + deliveryCost[j];
                }

                if (delta < bestDelta)
                {
                    bestDelta = delta;
                    bestPickup = i;
                    bestDelivery = j;
                }
            }
        }

        return (bestDelta, bestPickup, bestDelivery);
    }

    private void InsertPackage(List<Visit> route, int package, int pickupGap, int deliveryGap)
    {
        route.Insert(deliveryGap, new Visit(_deliveryLoc[package], false, package));
        route.Insert(pickupGap, new Visit(_pickupLoc[package], true, package));
    }

    private void LocalSearch(List<Visit> route, Random random)
    {
        bool improved;
        do
        {
            improved = RelocatePackages(route, random);
            improved |= MoveSingleStops(route);
        }
        while (improved);
    }
    private bool RelocatePackages(List<Visit> route, Random random)
    {
        bool improved = false;
        int cost = Cost(route);
        var order = Enumerable.Range(0, _packages.Count).ToArray();
        Shuffle(order, random);

        foreach (int p in order)
        {
            var saved = new List<Visit>(route);
            route.RemoveAll(v => v.Pkg == p);
            int without = Cost(route);
            var (delta, pickupGap, deliveryGap) = BestInsertion(route, p);

            if (without + delta < cost)
            {
                InsertPackage(route, p, pickupGap, deliveryGap);
                cost = without + delta;
                improved = true;
            }
            else
            {
                route.Clear();
                route.AddRange(saved);
            }
        }

        return improved;
    }
    private bool MoveSingleStops(List<Visit> route)
    {
        bool improved = false;
        int cost = Cost(route);

        for (int s = 0; s < route.Count; s++)
        {
            var saved = new List<Visit>(route);
            var moved = route[s];
            route.RemoveAt(s);
            int without = Cost(route);

            int partner = route.FindIndex(v => v.Pkg == moved.Pkg);
            int firstGap = moved.IsPickup ? 0 : partner + 1;
            int lastGap = moved.IsPickup ? partner : route.Count;

            int bestDelta = int.MaxValue, bestGap = firstGap;
            for (int g = firstGap; g <= lastGap; g++)
            {
                int delta = InsertionDelta(route, g, moved.Loc);
                if (delta < bestDelta)
                {
                    bestDelta = delta;
                    bestGap = g;
                }
            }

            if (without + bestDelta < cost)
            {
                route.Insert(bestGap, moved);
                cost = without + bestDelta;
                improved = true;
            }
            else
            {
                route.Clear();
                route.AddRange(saved);
            }
        }

        return improved;
    }

    /// <summary>Removes 2 to 5 random packages and reinserts them (random order, best places).</summary>
    private void Perturb(List<Visit> route, Random random)
    {
        var all = Enumerable.Range(0, _packages.Count).ToArray();
        Shuffle(all, random);
        int count = random.Next(2, 6);
        var chosen = all.Take(count).ToArray();

        route.RemoveAll(v => chosen.Contains(v.Pkg));
        foreach (int p in chosen)
        {
            var (_, pickupGap, deliveryGap) = BestInsertion(route, p);
            InsertPackage(route, p, pickupGap, deliveryGap);
        }
    }

    private static void Shuffle(int[] items, Random random)
    {
        for (int i = items.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
