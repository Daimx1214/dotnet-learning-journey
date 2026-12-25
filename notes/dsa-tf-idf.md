# TF-IDF

TF-IDF scores how important a word is to a document within a collection. A
word that appears often in this document but rarely across the collection is
probably a keyword; a word like "the" that appears everywhere says nothing.
The score powered classic search engines and still serves as a strong baseline
for document classification, clustering, and keyword extraction before
reaching for embeddings. Each document becomes a sparse vector of TF-IDF
weights over the vocabulary, ready for cosine similarity.

## How It Works

The score multiplies two factors. Term frequency TF measures local importance,
commonly the count of the term divided by the document length (variants use
raw counts or 1 + log(count) to damp repetition). Inverse document frequency
IDF measures global rarity: IDF = ln(N / df), where N is the number of
documents and df is how many documents contain the term. A term in every
document gets IDF = ln(1) = 0 and contributes nothing, exactly as desired for
stop words. Smoothed variants such as ln((1 + N) / (1 + df)) + 1 avoid zero
or negative values and are what scikit-learn uses by default. TF-IDF =
TF × IDF, computed per term per document.

## Worked Example

Take three documents: D1 = "cat dog cat", D2 = "dog bird",
D3 = "cat fish fish fish". Document frequencies: cat appears in 2 documents,
dog in 2, bird in 1, fish in 1, with N = 3. So IDF(cat) = IDF(dog)
= ln(3/2) ≈ 0.405, while IDF(bird) = IDF(fish) = ln(3/1) ≈ 1.099. In D1,
"cat" has TF = 2/3 ≈ 0.667, giving TF-IDF ≈ 0.667 × 0.405 ≈ 0.270; "dog" has
TF = 1/3, giving about 0.135. In D3, "fish" has TF = 3/4 = 0.75 and the high
IDF, so its score is 0.75 × 1.099 ≈ 0.824, the largest in the corpus: fish is
both frequent in D3 and rare elsewhere, a perfect keyword. In D2, "bird"
scores 0.5 × 1.099 ≈ 0.549. Notice "cat" in D3 only scores
0.25 × 0.405 ≈ 0.101, because it is a minor part of that document.

```csharp
// TF-IDF weights for one document, given document frequencies df
// and total document count n. tf = count / document length.
static Dictionary<string, double> TfIdf(
    string[] document, Dictionary<string, int> df, int n)
{
    var result = new Dictionary<string, double>();
    foreach (var group in document.GroupBy(w => w))
    {
        double tf = (double)group.Count() / document.Length;
        double idf = Math.Log((double)n / df[group.Key]);
        result[group.Key] = tf * idf;
    }
    return result;
}
// D1 = [cat, dog, cat], df: cat 2, dog 2, bird 1, fish 1, n = 3
// gives cat ≈ 0.270, dog ≈ 0.135
```

## Complexity and Pitfalls

Building the model is O(total tokens) to count document frequencies, and each
document vector is sparse, storing only its own terms. Pitfalls: TF-IDF is a
bag of words, so word order and meaning vanish; "dog bites man" and "man bites
dog" score identically, and synonyms like "car" and "automobile" never match.
Very common terms can get negative IDF in the unsmoothed formula if df > N is
impossible but df = N gives 0, so smoothing matters in small corpora. Long
documents also need length normalization, usually by L2-normalizing the final
vector before comparing documents. Rare typos get huge IDF, so vocabulary
pruning (minimum document frequency) is standard.

## Key Takeaways

- TF-IDF = (term share of the document) × ln(N / df): locally frequent and
  globally rare words score highest.
- In the example, "fish" in D3 scores ≈ 0.824, while "cat" in D1 scores
  ≈ 0.270 and ubiquitous words would score 0.
- Document vectors of TF-IDF weights plus cosine similarity give a solid
  search and classification baseline.
- It ignores word order and synonyms; embeddings are the next step when
  meaning matters.
