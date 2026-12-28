# Retrieval-Augmented Generation (RAG)

Retrieval-augmented generation grounds an LLM in your own documents:
instead of relying only on what the model memorized during training,
you retrieve relevant passages at query time and put them in the
prompt, then ask the model to answer from them. It is the standard
way to build chatbots over private, fresh, or citable knowledge
without fine-tuning — updating knowledge means updating an index,
not retraining a model.

## How It Works

Offline: split documents into chunks, embed each chunk into a vector
with an embedding model, and store vectors plus text in a vector
database. Online: embed the user's question with the same model,
retrieve the top-k most similar chunks (cosine similarity, see that
note), optionally rerank them with a cross-encoder, then build a
prompt: "Answer using only this context: … Question: …". The model
generates an answer that can cite chunk sources. Hybrid search —
combining vector similarity with keyword search like BM25 — catches
exact terms (error codes, names) that embeddings blur.

## Worked Example

Retrieval quality is measured before generation quality. Suppose 4
chunks in the corpus truly answer a question, and the top-5 retrieved
chunks contain 3 of those 4:

- Precision@5 = relevant retrieved / retrieved = 3/5 = 0.60 —
  40% of what you stuffed into the prompt is noise.
- Recall@5 = relevant retrieved / all relevant = 3/4 = 0.75 —
  one needed chunk never reached the model.

If that missing chunk held the key fact, no prompt engineering can
save the answer: generation can only use what retrieval delivered.
That is why RAG debugging starts with recall, not with the LLM.

```csharp
// Precision@k and recall@k for one query.
static (double Precision, double Recall) Score(
    int relevantRetrieved, int retrieved, int totalRelevant)
    => ((double)relevantRetrieved / retrieved,
        (double)relevantRetrieved / totalRelevant);

// Score(3, 5, 4) -> precision@5 = 0.60, recall@5 = 0.75
```

## Complexity and Pitfalls

Query cost is one embedding + an ANN search + one LLM call; the
index rebuild cost is proportional to corpus size and chunk count.
Pitfalls: chunking that splits answers across boundaries; embedding
model mismatch between indexing and querying; retrieving near-duplicate
chunks that crowd out diverse evidence; the model ignoring context and
answering from memory anyway (instruct and cite to fight this); stale
indexes; and leaking documents across users — retrieval must enforce
the same permissions as the source system.

## Key Takeaways

- RAG = chunk → embed → index offline; embed query → retrieve top-k
  → prompt with context online.
- Example: 3 relevant in top-5 of 4 total gives precision@5 = 0.60,
  recall@5 = 0.75.
- Retrieval recall caps answer quality; debug retrieval first.
- Fresh, private, citable knowledge with no retraining — but chunking
  and permissions make or break it.
