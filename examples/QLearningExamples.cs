// Q-learning on a 1D grid: states 0..4, start at 0, goal at 4.
// Actions: 0 = Left, 1 = Right. Entering the goal pays +1 and ends the
// episode; every other step pays 0. Update: Q(s,a) += alpha * (r + gamma *
// max Q(s',.) - Q(s,a)), with the bootstrap term dropped at the terminal.
using System;

class QLearningExamples
{
    static void Main()
    {
        const int states = 5, left = 0, right = 1, goal = 4;
        const double alpha = 0.5, gamma = 0.9;
        var q = new double[states, 2];

        // Deterministic episodes: always move Right from state 0, so the
        // value of the goal propagates one state backwards per episode.
        for (int episode = 1; episode <= 12; episode++)
        {
            int s = 0;
            while (s != goal)
            {
                int next = Math.Min(goal, s + 1);
                double reward = next == goal ? 1.0 : 0.0;
                double target = reward +
                    (next == goal ? 0.0 : gamma * Math.Max(q[next, left], q[next, right]));
                q[s, right] += alpha * (target - q[s, right]);
                s = next;
            }
            if (episode == 1 || episode == 12)
                Console.WriteLine($"after episode {episode}: " +
                    $"Q[0,R]={q[0, right]:F4} Q[1,R]={q[1, right]:F4} " +
                    $"Q[2,R]={q[2, right]:F4} Q[3,R]={q[3, right]:F4}");
        }

        // Greedy policy from the start state.
        Console.Write("greedy path: 0");
        int state = 0;
        while (state != goal)
        {
            int action = q[state, right] >= q[state, left] ? right : left;
            state = action == right ? Math.Min(goal, state + 1) : Math.Max(0, state - 1);
            Console.Write($" -> {state}");
        }
        Console.WriteLine();
    }
}
