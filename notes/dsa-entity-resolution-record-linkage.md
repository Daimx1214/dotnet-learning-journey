# Entity Resolution and Record Linkage

Entity resolution (record linkage) decides which records from one or more datasets refer to the same real-world entity, such as the same customer appearing in two systems with slightly different names and addresses. Comparing every pair of records is quadratic and quickly infeasible, so practical pipelines first generate candidate pairs cheaply, then score only those pairs. Quality is measured with precision, recall, and F1 over the predicted matches.

## How It Works

- Standardize fields first: lowercase names, normalize phone formats, parse addresses into components.
- Blocking groups records by a cheap key (e.g. postal code or first letters of surname) so only records sharing a block are compared.
- For each candidate pair, compute comparison features: string similarity (Jaro-Winkler, Levenshtein), exact matches on IDs, date differences.
- A classifier or rule set converts features into a match score; pairs above a threshold are declared matches.
- Transitive closure clusters matched pairs into entities, so if A matches B and B matches C, all three form one entity.
- Precision = TP / (TP + FP) measures how many predicted matches are real; recall = TP / (TP + FN) measures how many real matches were found.
- Blocking sets a recall ceiling: a true match split across different blocks can never be recovered by the scorer.

## Worked Example

With n = 10,000 records, all-pairs comparison needs n*(n-1)/2 = 49,995,000 pairs, roughly 50 million. Blocking into 50 blocks of 200 records each reduces this to 50 * (200*199/2) = 50 * 19,900 = 995,000 candidate pairs, a 98.01 percent reduction in comparisons. Suppose the scorer then predicts matches with TP = 850 true matches found, FP = 50 false matches, and FN = 150 true matches missed. Precision = 850 / 900 = 0.9444, recall = 850 / 1000 = 0.8500, and F1 = 2 * 0.9444 * 0.8500 / (0.9444 + 0.8500) = 0.8947. So about 94 percent of predicted matches are correct, but 15 percent of real duplicates slip through, which suggests loosening the threshold or improving blocking if recall matters more than precision.

## Code Sketch

```csharp
// Candidate pair counts: naive vs blocked.
static long AllPairs(long n) => n * (n - 1) / 2;
// AllPairs(10000) = 49,995,000
// 50 blocks of 200: 50 * AllPairs(200) = 995,000

static (double Precision, double Recall, double F1) Metrics(
    int tp, int fp, int fn)
{
    double p = (double)tp / (tp + fp);   // 0.9444
    double r = (double)tp / (tp + fn);   // 0.8500
    double f1 = 2 * p * r / (p + r);     // 0.8947
    return (p, r, f1);
}
```

- Skewed blocks hurt: one giant block (e.g. missing postal code) can dominate runtime, so cap block size or use multiple blocking passes with different keys.
- Transitive closure can chain errors: one false match can merge two large clusters into a single wrong entity.
- Labeled match data is scarce, so unsupervised Fellegi-Sunter weights or active learning for pair labeling are common alternatives.

## Key Takeaways

- Blocking turns a quadratic all-pairs problem into a manageable candidate set, cutting comparisons by about 98 percent in the example.
- Precision, recall, and F1 over matched pairs are the core quality metrics, and the threshold trades precision against recall.
- Comparison features plus a scorer decide matches; transitive closure builds entities from pairs.
- Recall is capped by blocking quality, so multiple complementary blocking keys are standard practice.
