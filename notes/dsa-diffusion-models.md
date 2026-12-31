# Diffusion Models (DDPM)

Denoising Diffusion Probabilistic Models generate data by reversing a gradual noising process. In the forward process, a real sample x_0 is corrupted step by step with small amounts of Gaussian noise over T steps until it is essentially pure noise. A neural network is trained to undo this: given a noisy sample x_t and the timestep t, it predicts the noise that was added. Generation starts from pure Gaussian noise and applies the learned denoising step repeatedly, walking back to a clean sample.

## How It Works

- Forward step: q(x_t | x_{t-1}) = Normal(sqrt(1 - beta_t) * x_{t-1}, beta_t * I), where beta_t is a small variance from a fixed schedule.
- Writing alpha_t = 1 - beta_t and alpha-bar_t = product of alpha_1..alpha_t, the forward process has a closed form: q(x_t | x_0) = Normal(sqrt(alpha-bar_t) * x_0, (1 - alpha-bar_t) * I).
- So a noisy sample at any step can be drawn directly: x_t = sqrt(alpha-bar_t) * x_0 + sqrt(1 - alpha-bar_t) * epsilon, with epsilon ~ Normal(0, I).
- The network epsilon_theta(x_t, t) is trained with the simple loss E[ || epsilon - epsilon_theta(x_t, t) ||^2 ]: predict the exact noise that was mixed in.
- The reverse process starts from x_T ~ Normal(0, I) and iteratively removes predicted noise, adding a little fresh noise at each step except the last.
- A linear beta schedule from 0.0001 to 0.02 over T = 1000 steps is the classic DDPM choice.
- Sampling needs many network evaluations (one per step), which is the main cost compared with one-shot generators like GANs.

## Worked Example

Linear beta schedule, beta from 0.0001 to 0.02 over T = 1000 steps:

- After t = 10 steps: alpha-bar = 0.998105. The signal coefficient sqrt(alpha-bar) is about 0.999, so x_10 is still almost the original image.
- After t = 100 steps: alpha-bar = 0.897018. sqrt(alpha-bar) = 0.9471 and sqrt(1 - alpha-bar) = 0.3209, so x_100 = 0.9471 * x_0 + 0.3209 * epsilon.
- After t = 500 steps: alpha-bar = 0.078587. Only about 28% of the signal amplitude remains (sqrt(0.078587) is about 0.2803); the sample is mostly noise.
- After t = 1000 steps: alpha-bar = 0.000040, effectively zero, so x_1000 is indistinguishable from pure Gaussian noise.
- Training picks a random t per example, builds x_t with the closed form, and penalizes the squared error between true and predicted noise.

## Code Sketch

```csharp
// Alpha-bar for a linear beta schedule, and the closed-form noising.
static double[] AlphaBars(int t, double betaStart, double betaEnd)
{
    var bars = new double[t];
    double product = 1.0;
    for (int i = 0; i < t; i++)
    {
        double beta = betaStart + (betaEnd - betaStart) * i / (t - 1);
        product *= 1.0 - beta;
        bars[i] = product;
    }
    return bars;
}

var bars = AlphaBars(1000, 0.0001, 0.02);
Console.WriteLine(bars[99]);  // t=100: 0.897018...
Console.WriteLine(bars[999]); // t=1000: 0.000040...
```

- Cosine noise schedules spread the signal destruction more evenly than the linear schedule, helping sample quality.
- DDIM sampling reuses the trained model with far fewer steps by making the reverse process deterministic.
- Conditioning (text, class, image) is injected into the denoising network, which is how text-to-image models steer generation.

## Key Takeaways

- Forward diffusion gradually destroys data with Gaussian noise; generation reverses it.
- The closed form q(x_t | x_0) lets training sample any noise level in one step.
- The network learns to predict the added noise, trained with plain MSE loss.
- Quality is high but sampling is iterative and therefore slower than GANs.
