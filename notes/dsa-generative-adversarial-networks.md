# Generative Adversarial Networks (GANs)

A Generative Adversarial Network trains two networks against each other. The generator takes random noise and produces synthetic samples, trying to make them indistinguishable from real data. The discriminator takes a sample and outputs the probability that it is real. Training is a minimax game: the discriminator maximizes its ability to tell real from fake, while the generator minimizes the discriminator's success. When training converges, the generator's samples match the data distribution and the discriminator can do no better than chance.

## How It Works

- Generator G maps a noise vector z, sampled from a simple prior such as a Gaussian, to a fake sample G(z).
- Discriminator D outputs D(x), the probability that x came from the real data.
- The objective is min over G, max over D of: E[log D(x)] for real x, plus E[log(1 - D(G(z)))] for generated samples.
- Training alternates: update D to classify real vs fake better, then update G to make D classify its fakes as real.
- For a fixed generator, the optimal discriminator is D*(x) = p_data(x) / (p_data(x) + p_g(x)), the posterior probability that x is real.
- If p_g equals p_data everywhere, D*(x) = 0.5 for all x and the game reaches its equilibrium.
- Mode collapse: the generator may produce only a few sample types that fool D, ignoring the rest of the data distribution.
- Training is notoriously unstable: if D becomes too strong, gradients to G vanish; balancing the two networks is delicate.

## Worked Example

Using the optimal discriminator formula D*(x) = p_data(x) / (p_data(x) + p_g(x)):

- At a point x where real data is dense and the generator rarely goes: p_data(x) = 0.8, p_g(x) = 0.2. Then D*(x) = 0.8 / (0.8 + 0.2) = 0.8. The discriminator is 80% confident x is real.
- Where the generator over-produces: p_data(x) = 0.2, p_g(x) = 0.8. Then D*(x) = 0.2 / (0.2 + 0.8) = 0.2, so samples there are judged mostly fake.
- Where both match: p_data(x) = p_g(x) = 0.5. Then D*(x) = 0.5 / (0.5 + 0.5) = 0.5, pure chance.
- The generator's gradient pushes p_g up where D* is high and down where D* is low, driving p_g toward p_data.

## Code Sketch

```csharp
// Optimal discriminator for fixed generator densities.
static double OptimalDiscriminator(double pData, double pGen)
{
    return pData / (pData + pGen);
}

Console.WriteLine(OptimalDiscriminator(0.8, 0.2)); // 0.8
Console.WriteLine(OptimalDiscriminator(0.2, 0.8)); // 0.2
Console.WriteLine(OptimalDiscriminator(0.5, 0.5)); // 0.5
```

- The generator is usually trained with the non-saturating loss -log D(G(z)) instead of log(1 - D(G(z))) to keep gradients strong early in training.
- Conditional GANs feed a class label or image to both networks to control what is generated.
- Variants such as WGAN change the objective to a Wasserstein distance estimate for more stable training.

- Evaluating GANs uses metrics such as FID, which compares feature statistics of real and generated images rather than pixel error.
- Spectral normalization and gradient penalties constrain the discriminator to keep training stable.
- Progressive growing trains first at low resolution and adds layers, easing the learning of fine detail.

- In practice this component is combined with the rest of the detection/segmentation stack rather than used in isolation, and its hyperparameters are tuned on a validation split.

- In practice this component is combined with the rest of the detection/segmentation stack rather than used in isolation, and its hyperparameters are tuned on a validation split.

## Key Takeaways

- GANs pit a generator against a discriminator in a minimax game.
- The optimal discriminator is p_data / (p_data + p_g); equilibrium means D = 0.5 everywhere.
- Mode collapse and vanishing gradients are the classic failure modes.
- No explicit likelihood is modeled; samples are produced by transforming noise.
