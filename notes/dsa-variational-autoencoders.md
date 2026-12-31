# Variational Autoencoders (VAE)

A variational autoencoder is a generative model that learns a smooth latent space for data. Instead of encoding an input `x` to one fixed point, the encoder outputs a probability distribution over latent vectors `z`, usually a Gaussian. Sampling from that distribution and decoding it should reconstruct `x`, while the latent space stays regular enough that new samples from the prior decode into plausible new data.

## How It Works

- The encoder network outputs two vectors for each input: a mean `mu` and a log-variance (or standard deviation `sigma`) for every latent dimension.
- A latent sample is drawn as `z ~ N(mu, sigma^2)`, so similar inputs map to overlapping regions rather than isolated points.
- Sampling is not differentiable, so training uses the reparameterization trick: draw `epsilon ~ N(0, 1)` from a fixed distribution and set `z = mu + sigma * epsilon`. Gradients then flow through `mu` and `sigma`, while the randomness sits in `epsilon`.
- The decoder maps `z` back to a reconstruction of `x`, for example pixel probabilities for an image.
- Training maximises the evidence lower bound (ELBO): `ELBO = E[log p(x | z)] - KL(q(z | x) || p(z))`. The first term rewards accurate reconstruction; the second keeps the encoder distribution close to the prior `p(z) = N(0, I)`.
- Equivalently, the loss minimised in code is reconstruction loss plus the KL divergence.
- For a Gaussian encoder and standard normal prior, the KL term has a closed form per dimension: `KL = 0.5 * (mu^2 + sigma^2 - 1 - log(sigma^2))`, summed over latent dimensions.
- At generation time the encoder is discarded: sample `z ~ N(0, I)` and decode it.

A common practical variant predicts `log(sigma^2)` instead of `sigma` directly, because the log-variance can be any real number and `sigma = exp(0.5 * log_var)` is then always positive.

## Worked Example

Take one latent dimension with `mu = 0.5` and `sigma = 0.8`.

- `mu^2 = 0.25` and `sigma^2 = 0.64`.
- `log(sigma^2) = log(0.64) = -0.4463` (natural log).
- `KL = 0.5 * (0.25 + 0.64 - 1 - (-0.4463)) = 0.5 * 0.3363 = 0.1681` nats.
- If the sampled noise is `epsilon = 0.3`, the latent sample is `z = 0.5 + 0.8 * 0.3 = 0.74`.
- Suppose the decoder gives this input a reconstruction log-likelihood of `-1.85`. Then `ELBO = -1.85 - 0.1681 = -2.0181`, and the loss to minimise for this dimension's share is `2.0181`.
- Sanity check: if `mu = 0` and `sigma = 1`, the encoder exactly matches the prior and the KL term is `0.5 * (0 + 1 - 1 - log(1)) = 0`.

The KL term is small here because `mu = 0.5, sigma = 0.8` is already fairly close to the prior. Pushing `mu` far from zero or shrinking `sigma` towards zero would raise it quickly.

## Code Sketch

```csharp
// One latent dimension: sample with the reparameterization trick
// and compute the closed-form KL against N(0, 1).
double mu = 0.5, sigma = 0.8, epsilon = 0.3;

double z = mu + sigma * epsilon;                    // 0.74
double kl = 0.5 * (mu * mu + sigma * sigma
                   - 1.0 - Math.Log(sigma * sigma)); // 0.1681

double reconLogLik = -1.85;
double elbo = reconLogLik - kl;                      // -2.0181
double loss = -elbo;                                 // minimise this
Console.WriteLine($"z={z:F2} KL={kl:F4} ELBO={elbo:F4}");
```

In a real model these operations run element-wise over the whole latent vector, `epsilon` is drawn fresh each forward pass, and the reconstruction term matches the data type (binary cross-entropy for pixels in `[0, 1]`, mean squared error for continuous values, and so on).

## Key Takeaways

- A VAE encoder outputs a distribution (`mu`, `sigma`), not a single code, which is what makes the latent space smooth and sampleable.
- The reparameterization trick `z = mu + sigma * epsilon` makes sampling differentiable.
- The ELBO balances reconstruction quality against staying close to the `N(0, I)` prior; the KL part is closed-form for Gaussians.
- Generation needs only the decoder plus samples from the prior.
