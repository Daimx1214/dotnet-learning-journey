# Federated Learning and FedAvg

Federated learning trains one shared model across many devices or organizations without collecting their raw data in one place. Each client trains locally on its own data and sends only model updates to a server, which combines them into a new global model. The classic aggregation rule is FedAvg, a weighted average of client models where the weights are proportional to how much data each client holds.

## How It Works

- The server initializes a global model w and broadcasts it to a selected subset of clients for this round.
- Each client k trains locally for a few epochs on its n_k examples, starting from w, producing a local model w_k.
- Clients send w_k (or the update delta_k = w_k - w) back to the server; raw data never leaves the device.
- The server aggregates with FedAvg: w_new = sum_k (n_k / n) * w_k, where n = sum_k n_k over participating clients.
- Weighting by dataset size means a client with 60 percent of the data contributes 60 percent of the average, matching how a pooled-data gradient step would weight examples.
- Rounds repeat: broadcast, local training, aggregate, until validation accuracy plateaus or a round budget is exhausted.
- Secure aggregation and differential privacy can be layered on top so the server sees only the sum of updates, not any single client's update.

## Worked Example

Three clients hold 100, 300, and 600 examples, so n = 1000 and the FedAvg weights are 0.1, 0.3, and 0.6. After local training their two-parameter models are w_1 = [2.0, 4.0], w_2 = [5.0, 1.0], and w_3 = [3.0, 3.0]. The weighted average is:

- Parameter 1: 0.1*2.0 + 0.3*5.0 + 0.6*3.0 = 0.2 + 1.5 + 1.8 = 3.5
- Parameter 2: 0.1*4.0 + 0.3*1.0 + 0.6*3.0 = 0.4 + 0.3 + 1.8 = 2.5

So w_new = [3.5, 2.5]. A plain unweighted average would give [3.33, 2.67], which over-represents the smallest client: it has only 10 percent of the data but would get 33 percent of the vote. FedAvg's weighting is exactly what fixes that imbalance.

## Code Sketch

```csharp
// FedAvg: weighted average of client models by dataset size.
static double[] FedAvg(double[][] clientModels, int[] sizes)
{
    int n = sizes.Sum();
    var result = new double[clientModels[0].Length];
    for (int k = 0; k < clientModels.Length; k++)
    {
        double weight = (double)sizes[k] / n;   // 0.1, 0.3, 0.6
        for (int j = 0; j < result.Length; j++)
            result[j] += weight * clientModels[k][j];
    }
    return result; // [3.5, 2.5] for the example above
}
```

- Non-IID data is the main pitfall: if clients' data distributions differ sharply, local models drift in different directions and simple averaging can lose accuracy (client drift).
- Communication, not compute, is usually the bottleneck, so rounds use several local epochs to reduce how often full models are exchanged.
- Stragglers and dropouts mean the server typically aggregates whoever replied before a deadline, re-normalizing the weights over respondents.

## Key Takeaways

- FedAvg weights each client by its share of the data: w_new = sum_k (n_k / n) * w_k.
- Privacy improves because raw data stays on device, but model updates can still leak information, hence secure aggregation and differential privacy.
- The trade-off is statistical: heterogeneous (non-IID) client data makes convergence slower and less stable than centralized training.
- Communication cost drives design choices such as local epochs, client sampling, and update compression.
