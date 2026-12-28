# Transformer Architecture

The Transformer (Vaswani et al., 2017, "Attention Is All You Need") is the
architecture behind modern language models. It drops recurrence and convolution
entirely: every position talks to every other position through self-attention (see
the attention mechanism note), so a whole sequence is processed in parallel during
training. Token embeddings plus positional encodings go in; stacks of identical
blocks refine them.

## How It Works

Each block has two sub-layers, each wrapped in a residual connection and layer
normalization. First, multi-head self-attention mixes information across
positions. Second, a position-wise feed-forward network (two linear layers with a
nonlinearity, usually expanding to 4x the model width) transforms each position
independently. The original model has an encoder stack (bidirectional attention,
reads the input) and a decoder stack (masked self-attention so position i cannot
see future tokens, plus cross-attention to the encoder output). Decoder-only
models like GPT keep just the masked stack; encoder-only models like BERT keep
just the encoder. A final linear layer maps the last hidden state to vocabulary
logits, and softmax turns them into next-token probabilities.

## Worked Example

Count parameters in one encoder block with model width d = 512 and feed-forward
width 2048, ignoring biases and norm parameters:

- Attention has four d x d matrices (query, key, value, output): 4 x 512 x 512 =
  1,048,576 parameters.
- The feed-forward network has two matrices, 512 x 2048 and 2048 x 512: 2 x 512 x
  2048 = 2,097,152 parameters — twice the attention cost.
- One block totals 3,145,728 parameters; the original 6-block encoder stack is
  about 18,874,368, before embeddings.

So in a typical block the feed-forward layers, not attention, hold most of the
weights — a useful fact when estimating model size or memory.

```csharp
// Parameter count of one Transformer block (biases ignored).
static long BlockParameters(int dModel, int dFeedForward)
{
    long attention = 4L * dModel * dModel;        // Q, K, V, output
    long feedForward = 2L * dModel * dFeedForward; // up and down
    return attention + feedForward;
}

// BlockParameters(512, 2048) -> 3,145,728
// 6 blocks                   -> 18,874,368
```

## Complexity and Pitfalls

Self-attention costs O(n^2 x d) time and O(n^2) attention-matrix memory for
sequence length n, which is why long contexts are expensive and why flash
attention and sliding-window variants exist. Pitfalls: forgetting the causal mask
in a decoder leaks future tokens and inflates training scores; omitting positional
information makes the model order-blind; and quoting parameter counts without
embeddings understates small models, where the vocabulary embedding can dominate.

## Key Takeaways

- A block = multi-head attention + feed-forward network, each with a residual
  connection and layer normalization.
- Encoder, decoder, and decoder-only stacks are the same block with different
  masking and cross-attention.
- At d = 512, one block is about 3.15M parameters, two-thirds of them in the feed-
  forward layers.
- Attention's O(n^2) cost in sequence length is the main scaling limit.
