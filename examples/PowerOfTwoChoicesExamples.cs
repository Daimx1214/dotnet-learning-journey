// Power of two choices: to place each job, sample two servers at random
// and put the job on the less loaded one. This tiny bit of choice drops
// the maximum load dramatically versus picking one server at random.
// A small LCG keeps the simulation identical on every run and runtime.
using System;

public static class PowerOfTwoChoicesExamples
{
    private static uint _state;

    private static int NextInt(int bound)
    {
        // Numerical Recipes LCG constants.
        _state = _state * 1664525u + 1013904223u;
        return (int)((_state >> 8) % (uint)bound);
    }

    private static int MaxLoad(int[] loads)
    {
        int max = 0;
        foreach (int load in loads) max = Math.Max(max, load);
        return max;
    }

    public static void Main()
    {
        const int servers = 100;
        const int jobs = 10000; // average load = 100 per server

        // Strategy 1: one random choice.
        _state = 42u;
        var randomLoads = new int[servers];
        for (int job = 0; job < jobs; job++)
            randomLoads[NextInt(servers)]++;

        // Strategy 2: power of two choices (same seed, fair comparison).
        _state = 42u;
        var twoChoiceLoads = new int[servers];
        for (int job = 0; job < jobs; job++)
        {
            int first = NextInt(servers);
            int second = NextInt(servers);
            int chosen = twoChoiceLoads[first] <= twoChoiceLoads[second] ? first : second;
            twoChoiceLoads[chosen]++;
        }

        Console.WriteLine($"Servers: {servers}, jobs: {jobs}, average load: {jobs / servers}");
        Console.WriteLine($"One random choice  -> max load {MaxLoad(randomLoads)}");
        Console.WriteLine($"Power of two       -> max load {MaxLoad(twoChoiceLoads)}");
        Console.WriteLine("Theory: max load falls from about ln n / ln ln n above");
        Console.WriteLine("average (one choice) to about ln ln n above average (two).");
    }
}
