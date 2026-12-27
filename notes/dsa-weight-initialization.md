# Weight Initialization (Xavier and He)

How a network's weights are initialized decides whether signals survive
the trip through many layers. If weights are too large, activations and
gradients explode layer by layer; too small, and they vanish toward zero.
Xavier (Glorot) and He (Kaiming) initialization choose the weight variance
from the layer's fan-in and fan-out so that activation variance stays
roughly constant across layers at the start of training.

## How It Works

For a layer with fan_in inputs and fan_out outputs, **Xavier
initialization** samples weights with variance 2 / (fan_in + fan_out)
(normal form), or uniformly from [−√(6/(fan_in+fan_out)),
+√(6/(fan_in+fan_out))]. It assumes roughly linear activations like tanh
or sigmoid, balancing forward and backward signal variance. **He
initialization** uses variance 2 / fan_in (uniform bound √(6/fan_in)).
The extra factor accounts for ReLU zeroing about half its inputs, which
halves the variance; doubling the weight variance compensates. Rule of
thumb: Xavier for tanh/sigmoid, He for ReLU and its variants. Biases are
usually initialized to zero.

## Worked Example

Take a layer with fan_in = 100 and fan_out = 50.

- Xavier: variance = 2 / (100 + 50) = 2/150 ≈ 0.01333, so the standard
  deviation is √0.01333 ≈ 0.1155. The uniform bound is √(6/150) =
  √0.04 = 0.20, i.e. weights in [−0.20, 0.20].
- He: variance = 2 / 100 = 0.02, standard deviation √0.02 ≈ 0.1414, and
  uniform bound √(6/100) = √0.06 ≈ 0.2449, i.e. [−0.2449, 0.2449].

He weights are larger, as expected, because ReLU will discard roughly
half the signal. To see why scale matters: if each layer multiplied
activation variance by, say, 1.5, after 20 layers variance grows by
1.5²⁰ ≈ 3325 — an explosion. Correct initialization aims for a
multiplier near 1 per layer, so depth does not destroy the signal before
training even starts.

```csharp
// He initialization for a weight matrix (ReLU networks).
static double[,] HeInit(int fanIn, int fanOut, Random rng)
{
    double std = Math.Sqrt(2.0 / fanIn);        // He std; Xavier: sqrt(2.0/(fanIn+fanOut))
    var w = new double[fanOut, fanIn];
    for (int i = 0; i < fanOut; i++)
        for (int j = 0; j < fanIn; j++)
        {
            // Box-Muller transform for a standard normal sample.
            double u1 = 1.0 - rng.NextDouble(), u2 = rng.NextDouble();
            double z = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
            w[i, j] = z * std;
        }
    return w;
}
```

## Complexity and Pitfalls

Initialization is a one-time O(parameters) cost. Pitfalls: initializing
all weights to the same value (or zero) makes neurons in a layer
identical — they receive identical gradients and never differentiate, so
randomness is essential. Using Xavier with ReLU slowly shrinks signals;
using He with tanh over-amplifies them. Very deep plain networks may
still need residual connections or normalization; initialization alone
does not solve vanishing gradients in, for example, deep sigmoid stacks.

## Key Takeaways

- Xavier: variance 2/(fan_in+fan_out), for tanh/sigmoid activations.
- He: variance 2/fan_in, for ReLU, compensating for zeroed activations.
- Example (100→50): Xavier std ≈ 0.1155, He std ≈ 0.1414.
- The goal is variance multiplier ≈ 1 per layer; identical or zero
  weights break symmetry learning entirely.
