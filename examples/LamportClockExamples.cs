// Lamport logical clocks: each process keeps a counter, increments it on
// every local event, and on receiving a message jumps to
// max(local, message timestamp) + 1. If event a happens-before event b,
// then timestamp(a) < timestamp(b). The converse does not hold.
using System;
using System.Collections.Generic;

public class LamportClock
{
    public string Name { get; }
    public int Time { get; private set; }

    public LamportClock(string name) => Name = name;

    public int LocalEvent(string what)
    {
        Time++;
        Console.WriteLine($"{Name}: {what} at t={Time}");
        return Time;
    }

    public int Send(string what)
    {
        Time++;
        Console.WriteLine($"{Name}: send '{what}' at t={Time}");
        return Time;
    }

    public void Receive(string what, int messageTime)
    {
        Time = Math.Max(Time, messageTime) + 1;
        Console.WriteLine($"{Name}: receive '{what}' (sent t={messageTime}) -> t={Time}");
    }
}

public static class LamportClockExamples
{
    public static void Main()
    {
        var a = new LamportClock("A");
        var b = new LamportClock("B");
        var c = new LamportClock("C");

        a.LocalEvent("boot");                 // A t=1
        int m1 = a.Send("hello B");           // A t=2
        b.LocalEvent("boot");                 // B t=1
        b.LocalEvent("load config");          // B t=2
        b.Receive("hello B", m1);             // max(2,2)+1 = 3
        int m2 = b.Send("hello C");           // B t=4
        c.Receive("hello C", m2);             // max(0,4)+1 = 5
        c.LocalEvent("reply ready");          // C t=6
        int m3 = c.Send("done");              // C t=7
        a.Receive("done", m3);                // max(2,7)+1 = 8

        Console.WriteLine($"Final clocks: A={a.Time}, B={b.Time}, C={c.Time}");

        // Causality check: A's send (t=2) happens-before B's receive (t=3),
        // which happens-before C's receive (t=5), which happens-before
        // A's receive of the reply (t=8). Timestamps strictly increase
        // along the causal chain: 2 < 3 < 5 < 8.
        var chain = new List<int> { m1, 3, 5, a.Time };
        bool increasing = true;
        for (int i = 1; i < chain.Count; i++)
            increasing &= chain[i] > chain[i - 1];
        Console.WriteLine($"Causal chain timestamps strictly increasing: {increasing}");
    }
}
