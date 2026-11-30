namespace Backend;

public static class ShortestPaths
{
    public static (Dictionary<string, int> Distance, Dictionary<string, string> Previous)
        Dijkstra(Graph<string> graph, string source)
    {
        var distance = new Dictionary<string, int> { [source] = 0 };
        var previous = new Dictionary<string, string>();
        var queue = new PriorityQueue<string, int>();
        queue.Enqueue(source, 0);

        while (queue.TryDequeue(out var current, out var currentDistance))
        {
            if (currentDistance > distance[current])
                continue;

            foreach (var edge in graph.Neighbors(current))
            {
                int candidate = currentDistance + edge.Weight;
                if (!distance.TryGetValue(edge.To, out int known) || candidate < known)
                {
                    distance[edge.To] = candidate;
                    previous[edge.To] = current;
                    queue.Enqueue(edge.To, candidate);
                }
            }
        }

        return (distance, previous);
    }

    public static List<string> BuildPath(Dictionary<string, string> previous, string source, string target)
    {
        var path = new List<string> { target };
        var current = target;
        while (current != source)
        {
            current = previous[current];
            path.Add(current);
        }
        path.Reverse();
        return path;
    }
}
