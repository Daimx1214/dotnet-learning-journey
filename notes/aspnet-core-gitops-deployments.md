# GitOps Deployments for ASP.NET Core

GitOps is a deployment model where the desired state of a system — which container image, how many replicas, what configuration — is declared in a Git repository, and an agent running in the cluster continuously reconciles reality toward that declaration. Git becomes the single source of truth for what should be running, and every change to production is a commit.

## Push vs Pull Deployment

In classic push-based CD, a CI pipeline builds an image and then reaches into the cluster with credentials to apply manifests (`kubectl apply` from the pipeline). The pipeline needs cluster credentials, and if someone changes the cluster by hand afterwards, nothing notices.

GitOps inverts this to pull: an agent inside the cluster (Argo CD and Flux are the two best-known) watches the Git repository, compares the declared state with the live state, and applies the difference itself. The pipeline only builds the image and updates the image tag in the Git repo; it never touches the cluster. Cluster credentials stay inside the cluster, and the agent can keep enforcing the declared state continuously, not just at deploy time.

## A Typical Flow

```
Developer merges PR ─► CI builds & pushes image  myapi:1.4.2
                    ─► CI commits tag bump to config repo
Argo CD / Flux sees commit ─► syncs cluster to match ─► myapi:1.4.2 running
```

The config repository holds Kubernetes manifests (or Helm charts / Kustomize overlays) per environment. A production change is a pull request against that repo, which means code review, approval rules, and an audit trail come from the normal Git workflow. The commit history answers "what was running last Tuesday, and who changed it?" without digging through pipeline logs.

## Drift Detection and Self-Healing

Because the agent reconciles continuously, drift — a manual `kubectl edit`, a scaled-down deployment someone forgot, a config changed during an incident — is detected as a diff between Git and cluster. Depending on configuration, the agent either reports the drift or automatically reverts it (self-healing). This is a real behavioural change for teams used to hot-fixing clusters directly: a manual fix that is not committed to Git will be undone, so the fix must go through Git, which is exactly the discipline GitOps is trying to enforce.

## Rollback Is a Git Revert

Rolling back means reverting the commit that bumped the image tag or changed the config; the agent then syncs the cluster back to the previous declared state. There is no special rollback tooling to learn, and the rollback itself is recorded in history. The caveat is the same as any rollback: if the bad version already migrated the database in a backward-incompatible way, reverting the image does not revert the data, so schema changes still need expand-and-contract discipline.

## The Secrets Problem

Git is a terrible place for plaintext secrets, yet the desired state in Git must somehow reference them. The two common answers:

| Approach | How it works |
| --- | --- |
| Sealed Secrets | Secrets are encrypted with a public key; only the in-cluster controller holds the private key and can decrypt them, so the encrypted form is safe to commit |
| External Secrets | Git holds a reference (name/path) and an operator fetches the actual value from a vault such as Azure Key Vault or AWS Secrets Manager into a Kubernetes Secret |

Either way, plaintext secret values never land in the repository. For an ASP.NET Core app, the resulting Kubernetes Secret is then consumed as environment variables or mounted files and read through the normal configuration system.

## When GitOps Fits

GitOps pays off most with Kubernetes, multiple environments, and teams that want auditable, reviewable production changes and automatic drift correction. It adds moving parts — a config repo, an agent to operate, and a mindset shift away from imperative fixes — so for a single small service on a single VM it is likely overkill. The core idea, however, is portable: declare desired state somewhere versioned, and reconcile toward it continuously.

## Environments and Promotion

A common layout keeps one directory (or branch, though directories are preferred) per environment in the config repo:

```
config-repo/
  apps/myapi/
    base/            # shared manifests or chart
    overlays/
      staging/       # image tag + staging values
      production/    # image tag + production values
```

Promotion then means copying the image tag that proved itself in staging into the production overlay via a pull request. The exact same image digest moves between environments — never a rebuild — so what was tested is literally what ships. Environment-specific values (replica counts, host names, resource limits) live in each overlay, while the application manifests stay shared, which prevents staging and production from silently drifting into different shapes.

## Key Takeaways

- GitOps stores desired state in Git; an in-cluster agent (Argo CD, Flux) pulls and reconciles, instead of CI pushing into the cluster.
- Every production change becomes a reviewed commit with a full audit history.
- Continuous reconciliation detects and can auto-revert drift from manual cluster changes.
- Rollback is `git revert`; secrets are handled via sealed secrets or external secret stores, never plaintext in Git.
