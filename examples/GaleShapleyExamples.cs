using System;
using System.Collections.Generic;

// Gale-Shapley stable marriage algorithm.
//
// Given n men and n women, each with a strict ranking of the other side,
// the algorithm finds a stable matching: one with no "blocking pair"
// (a man and woman who are not matched to each other but would both
// prefer each other over their current partners).
//
// Men propose in rounds: each free man proposes to the highest-ranked
// woman he has not yet proposed to. A woman keeps the best proposal she
// has received so far and rejects the rest; a rejected man proposes to
// his next choice. The process ends when everyone is matched, and the
// result is stable (and man-optimal among all stable matchings).
public class GaleShapleyExamples
{
    public static void Main()
    {
        string[] men = { "Ali", "Bilal", "Chen", "Dan" };
        string[] women = { "Wafa", "Xenia", "Yasmin", "Zara" };

        // menPrefs[m] = women indices in order of preference (best first).
        int[][] menPrefs =
        {
            new[] { 0, 2, 1, 3 }, // Ali:   Wafa, Yasmin, Xenia, Zara
            new[] { 2, 0, 3, 1 }, // Bilal: Yasmin, Wafa, Zara, Xenia
            new[] { 0, 3, 2, 1 }, // Chen:  Wafa, Zara, Yasmin, Xenia
            new[] { 1, 2, 0, 3 }, // Dan:   Xenia, Yasmin, Wafa, Zara
        };

        // womenPrefs[w] = men indices in order of preference (best first).
        int[][] womenPrefs =
        {
            new[] { 2, 1, 0, 3 }, // Wafa:   Chen, Bilal, Ali, Dan
            new[] { 3, 0, 1, 2 }, // Xenia:  Dan, Ali, Bilal, Chen
            new[] { 0, 3, 1, 2 }, // Yasmin: Ali, Dan, Bilal, Chen
            new[] { 2, 3, 0, 1 }, // Zara:   Chen, Dan, Ali, Bilal
        };

        int n = men.Length;

        // womenRank[w][m] = rank of man m in woman w's list (0 = best),
        // so comparing two suitors is O(1).
        int[][] womenRank = new int[n][];
        for (int w = 0; w < n; w++)
        {
            womenRank[w] = new int[n];
            for (int rank = 0; rank < n; rank++)
                womenRank[w][womenPrefs[w][rank]] = rank;
        }

        int[] partnerOfMan = new int[n];    // woman index, or -1 if free
        int[] partnerOfWoman = new int[n];  // man index, or -1 if free
        int[] nextProposal = new int[n];    // next woman each man will propose to
        for (int i = 0; i < n; i++)
        {
            partnerOfMan[i] = -1;
            partnerOfWoman[i] = -1;
        }

        var freeMen = new Queue<int>();
        for (int m = 0; m < n; m++)
            freeMen.Enqueue(m);

        while (freeMen.Count > 0)
        {
            int m = freeMen.Dequeue();
            int w = menPrefs[m][nextProposal[m]++];

            if (partnerOfWoman[w] == -1)
            {
                // Woman is free: tentatively accept.
                partnerOfMan[m] = w;
                partnerOfWoman[w] = m;
            }
            else if (womenRank[w][m] < womenRank[w][partnerOfWoman[w]])
            {
                // Woman prefers the new proposer: dump the current partner.
                int dumped = partnerOfWoman[w];
                partnerOfMan[dumped] = -1;
                freeMen.Enqueue(dumped);
                partnerOfMan[m] = w;
                partnerOfWoman[w] = m;
            }
            else
            {
                // Rejected: man stays free and will propose to his next choice.
                freeMen.Enqueue(m);
            }
        }

        Console.WriteLine("Final matching:");
        for (int m = 0; m < n; m++)
            Console.WriteLine("  " + men[m] + " - " + women[partnerOfMan[m]]);

        // Stability check: look for a blocking pair (m, w) who are not
        // matched together but both prefer each other over their partners.
        bool stable = true;
        for (int m = 0; m < n; m++)
        {
            for (int w = 0; w < n; w++)
            {
                if (partnerOfMan[m] == w)
                    continue;

                bool manPrefers = RankOf(menPrefs[m], w) < RankOf(menPrefs[m], partnerOfMan[m]);
                bool womanPrefers = womenRank[w][m] < womenRank[w][partnerOfWoman[w]];

                if (manPrefers && womanPrefers)
                {
                    stable = false;
                    Console.WriteLine("Blocking pair: " + men[m] + " and " + women[w]);
                }
            }
        }

        Console.WriteLine(stable
            ? "Stability check: stable (no blocking pair)"
            : "Stability check: NOT stable");
    }

    private static int RankOf(int[] prefs, int value)
    {
        for (int i = 0; i < prefs.Length; i++)
        {
            if (prefs[i] == value)
                return i;
        }
        return int.MaxValue;
    }
}
