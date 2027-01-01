# Latent Dirichlet Allocation

Latent Dirichlet Allocation (LDA) is a probabilistic topic model that discovers themes in a collection of documents without any labels. It assumes each document mixes a few topics, and each topic is a probability distribution over words, so a sports article might be 70% "sports" topic and 30% "business" topic. LDA is a classic baseline for exploring large text corpora, and its generative story makes the outputs easy to interpret and reuse as features.

## How It Works

- Fix the number of topics K in advance; choosing K is a modeling decision, checked with coherence scores or held-out likelihood.
- Each topic k has a word distribution phi_k over the vocabulary, drawn from a Dirichlet prior with concentration beta.
- Each document d has a topic mixture theta_d, drawn from a Dirichlet prior with concentration alpha; small alpha gives sparse mixtures.
- To generate a word, pick a topic z from theta_d, then pick the word from phi_z; repeat for every word position.
- Inference reverses this: given the observed words, estimate theta and phi, commonly with collapsed Gibbs sampling or variational Bayes.
- Gibbs sampling repeatedly reassigns each word's topic based on how common that topic is in the document and how common the word is in the topic.
- The bag-of-words assumption ignores word order, which keeps inference tractable but loses syntax and negation.
- Outputs are used for document clustering, recommendation, search expansion, and as topic features for downstream classifiers.

## Worked Example

Suppose K = 3 topics, alpha = 1, and a 10-word document currently has topic counts [6, 3, 1]. The posterior mean of theta is (count + alpha) / (N + K*alpha), giving [(6+1)/13, (3+1)/13, (1+1)/13] = [0.538, 0.308, 0.154], which sums to 1.0. On the word side, if the word "ball" appears 8 times in topic 1, that topic has 40 words total, the vocabulary has V = 100 words, and beta = 0.1, then phi for "ball" in topic 1 is (8 + 0.1) / (40 + 100*0.1) = 8.1 / 50 = 0.162. As a quality check, an average per-word log-likelihood of -2.3 corresponds to perplexity e^2.3 = about 9.97, roughly "choosing among 10 equally likely words".

## Code Sketch

```csharp
// Posterior mean of a document's topic mixture (Dirichlet smoothing)
double[] ThetaPosterior(int[] topicCounts, double alpha)
{
    int n = topicCounts.Sum();
    int k = topicCounts.Length;
    return topicCounts
        .Select(c => (c + alpha) / (n + k * alpha))
        .ToArray();
}
// ThetaPosterior([6,3,1], alpha: 1) == [0.538, 0.308, 0.154] approx

// Word probability within a topic, same smoothing idea with beta
double Phi(int wordInTopic, int topicTotal, int vocab, double beta)
    => (wordInTopic + beta) / (topicTotal + vocab * beta);
// Phi(8, 40, 100, 0.1) == 0.162
```

- Preprocessing dominates results: stopword removal, minimum document frequency, and phrase detection matter more than small alpha or beta tweaks.
- Perplexity and human interpretability often disagree; a model with better held-out likelihood can have less coherent topics, so inspect top words per topic before shipping.

## Key Takeaways

- LDA models documents as mixtures of topics and topics as distributions over words, with Dirichlet priors on both.
- Inference (Gibbs or variational) estimates those distributions from word co-occurrence alone.
- Alpha controls topic sparsity per document; beta controls word sparsity per topic.
- It remains a fast, interpretable baseline for corpus exploration and topic features.
