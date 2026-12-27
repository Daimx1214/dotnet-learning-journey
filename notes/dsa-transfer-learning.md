# Transfer Learning and Fine-Tuning

Transfer learning reuses a model pretrained on a large dataset (ImageNet
for vision, a big text corpus for language) as the starting point for a
new, usually smaller task. Early layers learn general features — edges
and textures in images, syntax and word meaning in text — that carry over
well, so the new task needs far less data and training time than training
from scratch. Fine-tuning is the act of continuing training on the new
task's data.

## How It Works

The standard recipe: take the pretrained network, replace its final
classification head with a new one sized for your classes, then train.
Two regimes: **feature extraction** freezes the pretrained body and
trains only the new head — fast, and safe with very little data.
**Fine-tuning** unfreezes some or all layers and trains end-to-end with a
much smaller learning rate than pretraining (for example 1e-5 instead of
1e-3), so useful features adapt gently instead of being destroyed. A
common schedule trains the head first with the body frozen, then
unfreezes the top layers. Lower layers (generic features) are often kept
frozen or given the smallest learning rates; upper layers (task-specific)
adapt most. The more your data resembles the pretraining data, and the
more of it you have, the more layers you can afford to fine-tune.

## Worked Example

Say a pretrained network has 11,000,000 parameters and produces a
512-dimensional feature vector. Your task has 10 classes.

- New head parameters: 512 × 10 weights + 10 biases = 5,130.
- Feature extraction trains only those 5,130 parameters, which is
  5,130 / 11,000,000 ≈ 0.047% of the model — trainable on even a few
  hundred labeled examples with little overfitting risk.
- Full fine-tuning trains all 11,000,000 parameters; with the same few
  hundred examples that would badly overfit, so it needs more data,
  augmentation, and a small learning rate.

The learning-rate gap matters: 1e-3 vs 1e-5 is a factor of 100, and
using the pretraining rate for fine-tuning typically wrecks the
pretrained features in the first few steps ("catastrophic forgetting" of
the useful representation).

```csharp
// Sketch of head replacement + selective freezing (framework-agnostic).
// body: pretrained feature extractor, output dim 512; classes = 10.
var head = new LinearLayer(inFeatures: 512, outFeatures: 10); // 5,130 params

foreach (var layer in body.Layers) layer.Trainable = false;    // freeze body
Train(head, data, learningRate: 1e-3);                         // head only

foreach (var layer in body.TopLayers(2)) layer.Trainable = true;
Train(wholeModel, data, learningRate: 1e-5);                   // gentle fine-tune
```

## Complexity and Pitfalls

Transfer learning cuts training cost enormously — feature extraction can
run in minutes on a CPU — but inference still costs the full model.
Pitfalls: fine-tuning with too high a learning rate; unfreezing
everything on a tiny dataset; forgetting that input preprocessing
(image size, normalization, tokenizer) must match pretraining; and
domain mismatch, where pretrained features barely help (for example
ImageNet features on medical scans help less than on natural photos,
though they still usually beat random initialization).

## Key Takeaways

- Reuse pretrained features; replace the head for your task's classes.
- Feature extraction freezes the body (example: 5,130 of 11M parameters,
  ≈ 0.047%, trainable) — best with little data.
- Fine-tune with a ~100× smaller learning rate (1e-5 vs 1e-3) to avoid
  destroying pretrained features.
- Match pretraining preprocessing exactly, and unfreeze gradually.
